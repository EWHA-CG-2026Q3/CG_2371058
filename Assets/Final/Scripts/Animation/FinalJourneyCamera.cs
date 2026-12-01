using UnityEngine;
namespace FinalProject.Animation
{
    [DefaultExecutionOrder(400), RequireComponent(typeof(Camera))]
    public sealed class FinalJourneyCamera : MonoBehaviour
    {
        public FinalReturnJourney journey;
        public Transform chiikawa;
        public const float TableMoveDuration = 3f, TableHoldDuration = 2f;
        public float ShotEndTime => journey ? journey.EndTime + TableMoveDuration + TableHoldDuration : 0f;
        public Vector3[] controlPoints = DefaultPath();
        [ContextMenu("Reset camera path")] public void ResetPath(){controlPoints=DefaultPath();}
        static Vector3[] DefaultPath()=>new[]{
            new Vector3(1.15f,5.35f,-12.8f),new Vector3(1.1f,4.6f,-11),new Vector3(-.6f,2.9f,-7.85f),new Vector3(0,2.9f,-8),
            new Vector3(.96f,2.9f,-8.24f),new Vector3(4.6f,2.7f,-8.6f),new Vector3(6,2.8f,-8.1f),
            new Vector3(7.225f,2.8875f,-7.6625f),new Vector3(5.5f,3.1f,-6.4f),new Vector3(5.5f,3.0f,-5.2f)};
        Vector3 restPosition; Quaternion restRotation; float restFov;
        Camera cam;
        void OnEnable(){cam=GetComponent<Camera>();restPosition=transform.position;restRotation=transform.rotation;restFov=cam.fieldOfView;}
        void OnDisable(){transform.SetPositionAndRotation(restPosition,restRotation);if(cam)cam.fieldOfView=restFov;}
        public static Vector3 Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
        {float v=1-t;return v*v*v*a+3*v*v*t*b+3*v*t*t*c+t*t*t*d;}
        void LateUpdate()
        {
            if(!journey||!chiikawa||controlPoints.Length!=10)return;
            float time=journey.Elapsed, arrival=journey.PavilionArrivalTime;
            if(time<=12.5f||float.IsInfinity(arrival)){transform.SetPositionAndRotation(restPosition,restRotation);return;}
            float u=Mathf.SmoothStep(0,1,(time-12.5f)/(arrival-12.5f));
            // 첫 구간은 전체 구도에서 접근, 그 뒤에는 길 바깥쪽의 두 곡선으로 동행한다.
            float section=u<.25f?u/.25f:(u<.65f?1+(u-.25f)/.40f:2+(u-.65f)/.35f);
            int i=Mathf.Min(2,Mathf.FloorToInt(section));float t=section-i;
            var p=Bezier(controlPoints[i*3],controlPoints[i*3+1],controlPoints[i*3+2],controlPoints[i*3+3],t);
            float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(arrival,journey.EndTime,time));
            p=Vector3.Lerp(p,new Vector3(5.2f,2.8f,-4.3f),settle);
            Vector3 aim=Vector3.Lerp(chiikawa.position+Vector3.up*.80f,new Vector3(5.48f,1.55f,.30f),settle);
            // 착석이 끝난 뒤에만 식탁 소품으로 접근한다. 마지막 구도는 최소 2초, 이후에도 유지한다.
            float close=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-journey.EndTime)/TableMoveDuration));
            p=Vector3.Lerp(p,new Vector3(5.35f,2.05f,-1.65f),close);
            aim=Vector3.Lerp(aim,new Vector3(5.52f,1.30f,.22f),close);
            float blend=Mathf.SmoothStep(0,1,(time-12.5f)/5f);
            transform.SetPositionAndRotation(p,Quaternion.Slerp(restRotation,Quaternion.LookRotation(aim-p),blend));
            cam.fieldOfView=Mathf.Lerp(Mathf.Lerp(restFov,42f,blend),48f,close);
        }
    }
}
