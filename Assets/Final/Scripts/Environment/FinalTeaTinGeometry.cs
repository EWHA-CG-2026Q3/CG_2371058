using System.Collections.Generic;
using UnityEngine;

namespace FinalProject.Environment
{
    // 각 면마다 정점과 UV를 따로 생성하므로 법선이 모서리에서 평균되지 않는다.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FinalTeaTinGeometry : MonoBehaviour
    {
        [Range(6, 24)] public int sides = 8;
        public float radius = .105f, height = .25f;
        void OnValidate() { sides = Mathf.Clamp(sides, 6, 24); }
        public static Mesh Create(int n, float r, float h)
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var indices = new List<int>();
            // 몸통, 목, 뚜껑. 단면 높이/반지름의 변화로 단순 원통과 구별한다.
            float[] ys = {0, .04f*h, .78f*h, .82f*h, .86f*h, .96f*h, h};
            float[] rs = {.91f*r, r, r, .92f*r, 1.07f*r, 1.07f*r, .97f*r};
            for(int j=0;j<ys.Length-1;j++) for(int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n, b=2*Mathf.PI*(i+1)/n;
                int k=p.Count;
                p.Add(new Vector3(Mathf.Cos(a)*rs[j],ys[j],Mathf.Sin(a)*rs[j]));
                p.Add(new Vector3(Mathf.Cos(a)*rs[j+1],ys[j+1],Mathf.Sin(a)*rs[j+1]));
                p.Add(new Vector3(Mathf.Cos(b)*rs[j+1],ys[j+1],Mathf.Sin(b)*rs[j+1]));
                p.Add(new Vector3(Mathf.Cos(b)*rs[j],ys[j],Mathf.Sin(b)*rs[j]));
                uv.Add(new Vector2((float)i/n,ys[j]/h));uv.Add(new Vector2((float)i/n,ys[j+1]/h));
                uv.Add(new Vector2((float)(i+1)/n,ys[j+1]/h));uv.Add(new Vector2((float)(i+1)/n,ys[j]/h));
                indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            for(int cap=0;cap<2;cap++) for(int i=0;i<n;i++)
            {
                int k=p.Count; float y=cap==0?0:h, cr=cap==0?rs[0]:rs[rs.Length-1];
                float a=2*Mathf.PI*i/n,b=2*Mathf.PI*(i+1)/n;
                p.Add(new Vector3(0,y,0));p.Add(new Vector3(Mathf.Cos(a)*cr,y,Mathf.Sin(a)*cr));p.Add(new Vector3(Mathf.Cos(b)*cr,y,Mathf.Sin(b)*cr));
                uv.Add(new Vector2(.5f,.5f));uv.Add(new Vector2(.5f+.45f*Mathf.Cos(a),.5f+.45f*Mathf.Sin(a)));uv.Add(new Vector2(.5f+.45f*Mathf.Cos(b),.5f+.45f*Mathf.Sin(b)));
                indices.AddRange(cap==0?new[]{k,k+1,k+2}:new[]{k,k+2,k+1});
            }
            var mesh=new Mesh{name="TeaTin_"+n};mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
    }
}
