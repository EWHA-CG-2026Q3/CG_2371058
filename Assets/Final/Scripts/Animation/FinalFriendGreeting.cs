using UnityEngine;

namespace FinalProject.Animation
{
    /// <summary>기존 밀기 주기의 휴식 구간에만 더하는 작은 인사와 시선 반응.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FinalFriendGreeting : MonoBehaviour
    {
        public FinalPushCycle pushCycle;
        public Transform hachiware;
        public Transform chiikawa;
        [Range(0,25)] public float hachiwareHeadTurn=12f;
        [Range(0,35)] public float chiikawaHeadTurnLimit=24f;
        [Range(0,100)] public float armLift=45f;
        [Range(0,20)] public float waveAngle=16f;
        // 기존 팔 메시의 위쪽 끝을 어깨 Pivot으로 사용한다. 계층과 메시를 바꾸지 않는다.
        public Vector3 shoulderInArm=new Vector3(0,.09f,0);
        const float additionalArmLift=8f;
        const float secondArmDelay=.15f;
        Transform hHead,cHead;
        FinalReturnJourney journey;
        readonly Transform[] arms=new Transform[2];
        readonly Quaternion[] armRest=new Quaternion[2];
        readonly Vector3[] armPosition=new Vector3[2],shoulder=new Vector3[2],scaledShoulder=new Vector3[2];
        Quaternion hHeadRest,cHeadRest,hBodyRest;
        bool ready;
        public float GreetingWeight { get; private set; }
        public float ReactionWeight { get; private set; }
        public float ShoulderGap {
            get {float gap=0;if(ready)for(int i=0;i<2;i++)if(arms[i])gap=Mathf.Max(gap,Vector3.Distance(arms[i].localPosition+arms[i].localRotation*scaledShoulder[i],shoulder[i]));return gap;}
        }

        void OnEnable()
        {
            if(!pushCycle||!hachiware||!chiikawa){Debug.LogError("인사 동작의 캐릭터 또는 밀기 주기 참조가 없습니다.",this);enabled=false;return;}
            // 생성 당시 이름은 정면 화면 기준이다. -Z를 바라보는 캐릭터의 왼팔은 +X의 RightArm이다.
            hHead=hachiware.Find("Head");arms[0]=hachiware.Find("RightArm");arms[1]=hachiware.Find("LeftArm");cHead=chiikawa.Find("Head");
            if(!hHead||!arms[0]||!arms[1]||!cHead){Debug.LogError("인사 동작의 머리/양팔 부위를 찾을 수 없습니다.",this);enabled=false;return;}
            journey=Object.FindFirstObjectByType<FinalReturnJourney>();
            hHeadRest=hHead.localRotation;cHeadRest=cHead.localRotation;hBodyRest=hachiware.localRotation;
            for(int i=0;i<2;i++) {
                armRest[i]=arms[i].localRotation;armPosition[i]=arms[i].localPosition;
                scaledShoulder[i]=Vector3.Scale(shoulderInArm,arms[i].localScale);
                shoulder[i]=armPosition[i]+armRest[i]*scaledShoulder[i];
            }
            ready=true;
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*t*(10f+t*(-15f+6f*t));}
        static float Window(float t,float start,float up,float down,float end)
        {return Smooth((t-start)/(up-start))*(1f-Smooth((t-down)/(end-down)));}
        void LateUpdate()
        {
            if(!ready||!pushCycle||!pushCycle.isActiveAndEnabled)return;
            float t=pushCycle.phase;
            float look=Window(t,8f,8.55f,10.45f,11.15f);
            var greetingHead=hHeadRest*Quaternion.AngleAxis(hachiwareHeadTurn*look,Vector3.up);
            if(pushCycle.drivenByJourney&&t>10.45f)FollowFriend(greetingHead,Smooth((t-10.45f)/.85f));
            else hHead.localRotation=greetingHead;
            GreetingWeight=0;
            for(int i=0;i<2;i++) {
                float armTime=t-i*secondArmDelay;
                float weight=Window(armTime,8.2f,8.9f,10.4f,11.1f);
                float wave=0f;
                if(armTime>=8.9f&&armTime<=10.4f) {
                    float u=(armTime-8.9f)/1.5f;
                    // 사인 두 주기와 부드러운 진폭으로 시작/끝의 흔들림을 연결한다.
                    wave=waveAngle*Mathf.Sin(4f*Mathf.PI*u)*Mathf.Pow(Mathf.Sin(Mathf.PI*u),2);
                }
                // 긴 Final 장면에서는 계단을 올라 정자에 도착할 때까지 같은 시간축으로 계속 인사한다.
                if(pushCycle.drivenByJourney&&journey&&journey.pushCycle==pushCycle) {
                    float arrival=journey.PavilionArrivalTime;
                    float fadeOut=1f-Smooth((t-arrival-i*secondArmDelay)/.8f);
                    weight=Smooth((armTime-8.2f)/.7f)*fadeOut;
                    float waveTime=Mathf.Max(0,armTime-8.9f);
                    wave=waveAngle*Mathf.Sin(2f*Mathf.PI*waveTime/1.6f)*Smooth(waveTime/.5f)*fadeOut;
                }
                float side=i==0?1f:-1f;
                // 좌우를 대칭 회전해 손을 얼굴 안쪽이 아닌 바깥쪽/앞쪽으로 보낸다.
                arms[i].localRotation=Quaternion.AngleAxis(side*25f*weight,Vector3.up)*Quaternion.AngleAxis(side*((armLift+additionalArmLift)*weight-wave),Vector3.forward)*armRest[i];
                arms[i].localPosition=shoulder[i]-arms[i].localRotation*scaledShoulder[i];
                GreetingWeight=Mathf.Max(GreetingWeight,weight);
            }

            // 쉬는 자세를 충분히 보여준 뒤, 고개를 드는 동작과 함께 기존 인사를 바라본다.
            ReactionWeight=Window(t,9.5f,10f,10.3f,11.1f);
            if(ReactionWeight>0)
            {
                // FinalPushCycle.Update가 이번 프레임에 계산한 자세 위에만 더한다. 이전 프레임 회전을 누적하지 않는다.
                var direction=chiikawa.InverseTransformDirection(hachiware.position-chiikawa.position);direction.y=0;
                float turn=Vector3.SignedAngle(Vector3.back,direction,Vector3.up);
                turn=Mathf.Clamp(turn,-chiikawaHeadTurnLimit,chiikawaHeadTurnLimit);
                cHead.localRotation=cHead.localRotation*Quaternion.AngleAxis(turn*ReactionWeight,Vector3.up);
            }
        }
        void FollowFriend(Quaternion greetingHead,float weight)
        {
            // 얼굴 중심을 목표로 한다. 위치나 외형은 바꾸지 않고 저장된 기본 방향에서 계산한다.
            var direction=cHead.position-hHead.position;
            if(direction.sqrMagnitude<.0001f)return;
            var parentRotation=hachiware.parent?hachiware.parent.rotation:Quaternion.identity;
            var restWorld=parentRotation*hBodyRest;
            var local=Quaternion.Inverse(restWorld)*direction;
            float yaw=Vector3.SignedAngle(Vector3.back,new Vector3(local.x,0,local.z),Vector3.up);
            // 목 회전은 좌우 75도 이내. 옆자리까지 오면 앉은 몸 방향만 최대 40도 보조한다.
            float bodyYaw=Mathf.Clamp(yaw-Mathf.Clamp(yaw,-75f,75f),-40f,40f);
            var bodyTarget=hBodyRest*Quaternion.AngleAxis(bodyYaw*weight,Vector3.up);
            hachiware.localRotation=Quaternion.Slerp(hachiware.localRotation,bodyTarget,1-Mathf.Exp(-4f*Time.deltaTime));
            local=Quaternion.Inverse(hachiware.rotation)*direction;
            float headYaw=Mathf.Clamp(Vector3.SignedAngle(Vector3.back,new Vector3(local.x,0,local.z),Vector3.up),-75f,75f);
            float pitch=Mathf.Clamp(Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg,-12f,12f);
            var target=Quaternion.AngleAxis(headYaw,Vector3.up)*Quaternion.AngleAxis(pitch,Vector3.right);
            target=Quaternion.Slerp(greetingHead,target,weight);
            hHead.localRotation=Quaternion.Slerp(hHead.localRotation,target,1-Mathf.Exp(-7f*Time.deltaTime));
        }
        void OnDisable()
        {
            if(!ready)return;
            if(hHead)hHead.localRotation=hHeadRest;
            if(hachiware)hachiware.localRotation=hBodyRest;
            for(int i=0;i<2;i++)if(arms[i]){arms[i].localPosition=armPosition[i];arms[i].localRotation=armRest[i];}
            if(cHead)cHead.localRotation=cHeadRest;
            GreetingWeight=ReactionWeight=0;ready=false;
        }
    }
}
