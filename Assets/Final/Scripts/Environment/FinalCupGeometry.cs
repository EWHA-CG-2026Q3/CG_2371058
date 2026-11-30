using System.Collections.Generic;
using UnityEngine;
namespace FinalProject.Environment
{
    public static class FinalCupGeometry
    {
        // S23의 네 모서리 보간: 둘레의 16개 구간마다 작은 bilinear patch를 연결한다.
        public static Vector3 Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u,float v)
            =>(1-u)*(1-v)*a+u*(1-v)*b+(1-u)*v*c+u*v*d;
        public static Mesh Create()
        {
            const int sides=16,segments=2;
            // 바깥 바닥 → 외벽 → 입구 테두리 → 내벽 → 안쪽 바닥 → 아랫면.
            var profile=new[]{new Vector2(.073f,0),new Vector2(.085f,.018f),new Vector2(.113f,.153f),new Vector2(.115f,.169f),new Vector2(.097f,.169f),new Vector2(.072f,.035f),new Vector2(0,.035f),new Vector2(0,0),new Vector2(.073f,0)};
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int ring=0;ring<profile.Length-1;ring++)for(int side=0;side<sides;side++)
            {
                float a0=side*2*Mathf.PI/sides,a1=(side+1)*2*Mathf.PI/sides;
                Vector3 a=Point(profile[ring],a0),b=Point(profile[ring],a1),c=Point(profile[ring+1],a0),d=Point(profile[ring+1],a1);
                int first=vertices.Count;
                for(int j=0;j<=segments;j++)for(int i=0;i<=segments;i++){float u=i/(float)segments,v=j/(float)segments;vertices.Add(Patch(a,b,c,d,u,v));uv.Add(new Vector2((side+u)/sides,(ring+v)/(profile.Length-1)));}
                for(int j=0;j<segments;j++)for(int i=0;i<segments;i++){int x=first+j*(segments+1)+i,y=x+segments+1;Triangle(vertices,triangles,x,y,x+1);Triangle(vertices,triangles,x+1,y,y+1);}
            }
            var mesh=new Mesh{name="Final_Cup_BilinearPatch"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Vector3 Point(Vector2 p,float a)=>new Vector3(p.x*Mathf.Cos(a),p.y,p.x*Mathf.Sin(a));
        static void Triangle(List<Vector3> v,List<int> t,int a,int b,int c){if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).sqrMagnitude<1e-15f)return;t.Add(a);t.Add(b);t.Add(c);}
    }
}
