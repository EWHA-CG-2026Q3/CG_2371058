using System.Collections.Generic;
using UnityEngine;

namespace FinalProject.Environment
{
    public static class FinalRockGeometry
    {
        public const int Rings = 48, Segments = 80;

        // 원본 로컬 정점에 한 번만 기록한다. 색은 정점 인덱스를 따라 함께 회전한다.
        public static void ApplyVertexColors(Mesh mesh)
        {
            var vertices=mesh.vertices;var bounds=mesh.bounds;var colors=new Color[vertices.Length];
            var grey=new Color(.65f,.62f,.56f);
            // 전체 구도에서도 읽히도록 대비를 높인다. 정점 COLOR는 자동 감마 변환되지 않는다.
            var dark=new Color(grey.r*.86f,grey.g*.86f,grey.b*.86f,1);
            var light=new Color(grey.r*1.10f,grey.g*1.10f,grey.b*1.10f,1);
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i]-bounds.center;
                p=new Vector3(p.x/bounds.extents.x,p.y/bounds.extents.y,p.z/bounds.extents.z);
                float wave=.6f*Mathf.Sin(3.2f*p.x+.7f)*Mathf.Cos(2.6f*p.y-.4f)+.4f*Mathf.Sin(2.8f*p.z+1.3f);
                var color=Color.Lerp(dark,light,Mathf.SmoothStep(0,1,.5f+.5f*wave));
                colors[i]=QualitySettings.activeColorSpace==ColorSpace.Linear?color.linear:color;
            }
            mesh.colors=colors;
        }

        // 저주파 방향 함수만 사용하므로 재생성해도 같은 형태이며 바늘 같은 잡음이 생기지 않는다.
        static Vector3 Shape(Vector3 n)
        {
            float r = 1 + .070f * Mathf.Sin(2.7f*n.x + .6f) * Mathf.Cos(2.2f*n.y - .3f)
                + .045f * Mathf.Sin(3.1f*n.z + 1.1f) + .025f * n.x*n.y;
            return new Vector3(n.x * .62f, n.y * .56f, n.z * .58f) * r;
        }

        public static Mesh Create()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            v.Add(Shape(Vector3.down)); uv.Add(new Vector2(.5f, 0));
            // 원형 단면을 아래에서 위까지 반복 생성한다. 이음매는 동일 인덱스를 공유한다.
            for (int ring = 1; ring < Rings; ring++)
            {
                float a = -Mathf.PI/2 + Mathf.PI*ring/Rings;
                for (int j=0;j<Segments;j++)
                {
                    float b = 2*Mathf.PI*j/Segments;
                    v.Add(Shape(new Vector3(Mathf.Cos(a)*Mathf.Cos(b), Mathf.Sin(a), Mathf.Cos(a)*Mathf.Sin(b))));
                    uv.Add(new Vector2((float)j/Segments,(float)ring/Rings));
                }
            }
            int top=v.Count; v.Add(Shape(Vector3.up)); uv.Add(new Vector2(.5f,1));
            for(int j=0;j<Segments;j++)
            {
                int next=(j+1)%Segments;
                tr.AddRange(new[]{0,1+j,1+next});
                for(int r=0;r<Rings-2;r++)
                {
                    int a=1+r*Segments+j,b=1+r*Segments+next,c=a+Segments,d=b+Segments;
                    tr.AddRange(new[]{a,c,b,b,c,d});
                }
                tr.AddRange(new[]{top,1+(Rings-2)*Segments+next,1+(Rings-2)*Segments+j});
            }
            var bounds=new Bounds(v[0],Vector3.zero); foreach(var p in v)bounds.Encapsulate(p);
            float scale=1.20f/Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            for(int i=0;i<v.Count;i++)v[i]=(v[i]-bounds.center)*scale;
            var mesh=new Mesh{name="Final_Rock_RingMesh"};
            mesh.SetVertices(v);mesh.SetTriangles(tr,0);mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();mesh.RecalculateBounds();ApplyVertexColors(mesh);return mesh;
        }
    }
}
