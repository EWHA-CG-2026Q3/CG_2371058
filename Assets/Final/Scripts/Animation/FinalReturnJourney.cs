using System.Collections.Generic;
using UnityEngine;
using FinalProject.Environment;

namespace FinalProject.Animation
{
    /// <summary>한 번의 밀기와 인사 → 기존 흙길 → 계단 → 빈자리. 메시/재질은 변경하지 않는다.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class FinalReturnJourney : MonoBehaviour
    {
        public FinalPushCycle pushCycle;
        public Transform emptySeat;
        public float walkingSpeed=.48f;
        public float Elapsed {get;private set;}
        public string Stage {get;private set;}
        public float EndTime {get;private set;}
        public float PavilionArrivalTime => captured ? stairEnd : float.PositiveInfinity;
        const float Depart=11.3f,TurnDuration=1.2f,StairStepDuration=.85f;
        Transform root,head; Transform[] arms,legs;
        Vector3[] restP=new Vector3[5],departP=new Vector3[5];
        Quaternion[] restQ=new Quaternion[5],departQ=new Quaternion[5];
        Transform[] parts; Vector3 departRoot;Quaternion departRotation;
        double start; bool captured;
        Route field,deck; float fieldEnd,stairEnd,deckEnd;
        readonly Vector3[] stair={new Vector3(4.6f,0,-2.51f),new Vector3(4.6f,.0648f,-2.30f),new Vector3(4.6f,.2161f,-2.10f),new Vector3(4.6f,.3644f,-1.94f),new Vector3(4.6f,.5157f,-1.77f),new Vector3(4.6f,.5572f,-1.50f)};
        void Awake(){pushCycle.drivenByJourney=true;}
        void OnEnable()
        {
            // Play 중 도메인 재로드 때도 직렬화되지 않는 Route를 새로 만든다.
            captured=false;field=deck=null;fieldEnd=stairEnd=deckEnd=0;Elapsed=EndTime=0;
            pushCycle.Initialize();root=pushCycle.chiikawa;head=root.Find("Head");
            arms=new[]{root.Find("LeftArm"),root.Find("RightArm")};legs=new[]{root.Find("LeftLeg"),root.Find("RightLeg")};
            parts=new[]{head,arms[0],arms[1],legs[0],legs[1]};
            for(int i=0;i<5;i++)pushCycle.GetRestPose(parts[i],out restP[i],out restQ[i]);
            start=Time.timeAsDouble;
        }
        void Update()
        {
            Elapsed=(float)(Time.timeAsDouble-start);
            if(Elapsed<Depart)pushCycle.Evaluate(Mathf.Min(Elapsed,10f));
            // 인사도 동일한 장면 시간을 사용하며 12초에서 되감지 않는다.
            pushCycle.phase=Elapsed;
        }
        void LateUpdate()
        {
            if(Elapsed<Depart){Stage="Push / rest / greeting";return;}
            if(!captured)CaptureDeparture();
            float t=Elapsed-Depart;
            if(t<TurnDuration)
            {
                Stage="Turn toward path";float u=Smooth(t/TurnDuration);
                root.SetPositionAndRotation(departRoot,Quaternion.Slerp(departRotation,Facing(field.Tangent(0)),u));
                for(int i=0;i<5;i++){parts[i].localPosition=Vector3.Lerp(departP[i],restP[i],u);parts[i].localRotation=Quaternion.Slerp(departQ[i],restQ[i],u);}
                // 두 발을 지면에 두면서 몸의 기울기를 세운다.
                foreach(var leg in legs){var p=leg.position;p.y=FinalRampSurface.Height(p.x,p.z)+.082f;leg.position=p;leg.rotation=Quaternion.identity;}
                return;
            }
            ResetParts();
            if(Elapsed<fieldEnd){Stage="Bezier footpath";Walk(field,TravelDistance(Elapsed-Depart-TurnDuration,field.Length),false);}
            else if(Elapsed<stairEnd){Stage="Climb stairs";Climb(Elapsed-fieldEnd);}
            else if(Elapsed<deckEnd){Stage="Walk to reserved seat";Walk(deck,TravelDistance(Elapsed-stairEnd,deck.Length),true);}
            else {Stage=Elapsed<EndTime?"Sit down":"Together / hold";Sit(Elapsed-deckEnd);}
        }
        void CaptureDeparture()
        {
            captured=true;departRoot=root.position;departRotation=root.rotation;
            for(int i=0;i<5;i++){departP[i]=parts[i].localPosition;departQ[i]=parts[i].localRotation;}
            field=new Route(false);
            field.Add(departRoot,new Vector3(-4.25f,0,-1.25f),new Vector3(-4.30f,0,-1.65f),new Vector3(-4.20f,0,-2.05f));
            // 원래 흙길의 첫 곡선 위에서 합류한다. 기존 길/꽃은 이동하지 않는다.
            field.Add(new Vector3(-4.20f,0,-2.05f),new Vector3(-4.35f,0,-3.8f),new Vector3(-1.5f,0,-4.65f),new Vector3(.8f,0,-4.1f));
            field.Add(new Vector3(.8f,0,-4.1f),new Vector3(3.1f,0,-3.9f),new Vector3(4.60f,0,-3.6f),stair[0]);
            deck=new Route(true);
            deck.Add(stair[5],new Vector3(4.6f,.5572f,-1.2f),new Vector3(5.8f,.5572f,-1.12f),new Vector3(6.52f,.5572f,-.86f));
            deck.Add(new Vector3(6.52f,.5572f,-.86f),new Vector3(6.65f,.5572f,-.72f),new Vector3(6.61f,.5572f,-.48f),new Vector3(6.61f,.5572f,-.29f));
            fieldEnd=Depart+TurnDuration+TravelDuration(field.Length);
            stairEnd=fieldEnd+(stair.Length-1)*2*StairStepDuration;
            deckEnd=stairEnd+TravelDuration(deck.Length);EndTime=deckEnd+3f;
        }
        void ResetParts(){for(int i=0;i<5;i++){parts[i].localPosition=restP[i];parts[i].localRotation=restQ[i];}}
        static float Smooth(float u){u=Mathf.Clamp01(u);return u*u*u*(10+u*(-15+6*u));}
        static Quaternion Facing(Vector3 tangent){tangent.y=0;return Quaternion.LookRotation(-tangent.normalized,Vector3.up);}
        // 양 끝 0.6초 가감속의 적분. 일정 거리 진행을 누적 길이 표로 곡선 매개변수에 대응한다.
        float TravelDuration(float length)=>length/walkingSpeed+.6f;
        float TravelDistance(float time,float length)
        {
            const float ramp=.6f;float duration=TravelDuration(length);time=Mathf.Clamp(time,0,duration);
            if(time<ramp)return walkingSpeed*(time*time/(2*ramp));
            if(time>duration-ramp){float r=duration-time;return length-walkingSpeed*r*r/(2*ramp);}
            return walkingSpeed*(time-ramp*.5f);
        }
        void Walk(Route route,float distance,bool onDeck)
        {
            var p=route.At(distance);var rot=Quaternion.Slerp(root.rotation,Facing(route.Tangent(distance)),1-Mathf.Exp(-10*Time.deltaTime));root.SetPositionAndRotation(p,rot);
            const float stride=.12f;
            for(int i=0;i<2;i++)
            {
                float cycle=distance/stride+i*.5f;int n=Mathf.FloorToInt(cycle);float u=cycle-n;
                float a=(n-i*.5f+.25f)*stride,b=a+stride;
                var pa=Foot(route,a,i);var pb=Foot(route,b,i);Vector3 foot;
                if(u<.5f)foot=pa; // 지지 발은 월드 좌표에 고정한다.
                else {float swing=(u-.5f)*2;foot=Vector3.Lerp(pa,pb,Smooth(swing));foot.y+=.027f*Mathf.Sin(Mathf.PI*swing);}
                // 시작과 끝에서는 보폭을 줄여 제자리 두 발로 정리한다.
                float weight=Mathf.Min(Mathf.Clamp01(distance/.12f),Mathf.Clamp01((route.Length-distance)/.12f));
                foot=Vector3.Lerp(Foot(route,distance,i),foot,weight);
                legs[i].SetPositionAndRotation(foot,rot);
                SwingArm(i,7f*Mathf.Sin(distance/stride*2*Mathf.PI+i*Mathf.PI)*weight);
            }
        }
        Vector3 Foot(Route r,float distance,int i)
        {
            var p=r.At(distance);var q=Facing(r.Tangent(distance));p+=q*new Vector3(restP[i+3].x,0,restP[i+3].z);
            p.y=(r.IsDeck?.5572f:FinalRampSurface.Height(p.x,p.z))+.082f;return p;
        }
        void SwingArm(int i,float angle)
        {
            var offset=Vector3.Scale(new Vector3(0,.09f,0),arms[i].localScale);var shoulder=restP[i+1]+restQ[i+1]*offset;
            arms[i].localRotation=Quaternion.AngleAxis(angle,Vector3.right)*restQ[i+1];arms[i].localPosition=shoulder-arms[i].localRotation*offset;
        }
        void Climb(float t)
        {
            int step=Mathf.Min(Mathf.FloorToInt(t/(2*StairStepDuration)),stair.Length-2);
            float phase=t/StairStepDuration-step*2;int moving=phase<1?0:1;float u=phase-moving;
            Vector3[] feet=new Vector3[2];
            for(int i=0;i<2;i++)
            {
                var a=stair[step]+new Vector3(i==0?.088f:-.088f,.082f,0);
                var b=stair[step+1]+new Vector3(i==0?.088f:-.088f,.082f,0);
                if(i<moving)feet[i]=b;else if(i>moving)feet[i]=a;
                else {
                    // 먼저 발을 단 높이 위로 들고, 수평 이동 뒤 내려놓는다. 수직 모서리를 뚫지 않는다.
                    float across=Smooth((u-.25f)/.5f);feet[i]=Vector3.Lerp(a,b,across);
                    float top=Mathf.Max(a.y,b.y)+.035f;
                    feet[i].y=u<.25f?Mathf.Lerp(a.y,top,Smooth(u/.25f)):u<.75f?top:Mathf.Lerp(top,b.y,Smooth((u-.75f)/.25f));
                }
            }
            var p=(feet[0]+feet[1])*.5f;p.y-=.082f;
            // 발 들기 높이는 몸 전체에 절반만 전달, 양발 지지 높이를 기준으로 한다.
            p.y=Mathf.Lerp(stair[step].y,stair[step+1].y,Smooth(phase/2));
            root.SetPositionAndRotation(p,Quaternion.Euler(0,180,0));
            for(int i=0;i<2;i++)legs[i].SetPositionAndRotation(feet[i],root.rotation);
        }
        void Sit(float t)
        {
            var from=deck.At(deck.Length);var to=emptySeat.position+emptySeat.rotation*new Vector3(0,.242f,-.02f);
            var q=emptySeat.rotation;float turn=Smooth(t/.6f);root.rotation=Quaternion.Slerp(Facing(deck.Tangent(deck.Length)),q,turn);
            // 작은 의자에 올라앉는 짧은 도약: 발을 접고 좌판 높이를 넘은 뒤 착지한다.
            float u=Mathf.Clamp01((t-.6f)/1.1f),across=Smooth(u),settle=Smooth((t-1.7f)/1.3f);
            var p=Vector3.Lerp(from,to,across);p.y=Mathf.Lerp(from.y,to.y,across)+.19f*Mathf.Sin(Mathf.PI*u);root.position=p;
            for(int i=0;i<2;i++){var target=restP[i+3];target.y=.125f;target.z=-.155f;legs[i].localPosition=Vector3.Lerp(restP[i+3],target,Smooth((t-.7f)/1.4f));}
            // 테이블 쪽을 보되 카메라에도 얼굴 일부가 남도록 고개만 살짝 돌린다.
            head.localRotation=restQ[0]*Quaternion.Euler(0,-15f*settle,0);
        }
        sealed class Route
        {
            public readonly bool IsDeck; readonly List<Vector3> samples=new List<Vector3>();readonly List<float> lengths=new List<float>();
            public float Length=>lengths[lengths.Count-1];
            public Route(bool deck){IsDeck=deck;}
            public void Add(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                for(int i=samples.Count==0?0:1;i<=100;i++)
                {float t=i/100f,u=1-t;var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;p.y=IsDeck?.5572f:FinalRampSurface.Height(p.x,p.z);float l=samples.Count==0?0:Length+Vector3.Distance(samples[samples.Count-1],p);samples.Add(p);lengths.Add(l);}
            }
            public Vector3 At(float distance)
            {distance=Mathf.Clamp(distance,0,Length);int low=0,high=lengths.Count-1;while(high-low>1){int mid=(low+high)/2;if(lengths[mid]<distance)low=mid;else high=mid;}return Vector3.Lerp(samples[low],samples[high],Mathf.InverseLerp(lengths[low],lengths[high],distance));}
            public Vector3 Tangent(float distance){distance=Mathf.Clamp(distance,0,Length);return (At(distance+.025f)-At(distance-.025f)).normalized;}
        }
    }
}
