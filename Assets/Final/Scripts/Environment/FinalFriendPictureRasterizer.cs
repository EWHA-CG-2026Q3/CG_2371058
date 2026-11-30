using UnityEngine;
namespace FinalProject.Environment
{
    /// <summary>S06 방식: 픽셀 중심의 barycentric 좌표로 삼각형 내부를 판정한다.</summary>
    public static class FinalFriendPictureRasterizer
    {
        const int W=384,H=256;
        static Color32[] pixels;
        static System.Random random;
        static readonly Color ink=new Color(.23f,.20f,.19f),cream=new Color(.99f,.98f,.94f),blue=new Color(.455f,.643f,.725f),pink=new Color(.96f,.64f,.68f);
        public static Texture2D Create()
        {
            random=new System.Random(2371058);pixels=new Color32[W*H];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(.99f,.96f,.87f);
            // 반듯한 배경 대신 색연필로 그은 듯한 짧은 풀 선들.
            for(int x=20;x<370;x+=17){Line(new Vector2(x,25+Jitter()),new Vector2(x+3,35+Jitter()*2),2,new Color(.52f,.69f,.38f));}
            Friend(105,false);Friend(280,true);
            // 작은 꽃: 줄기, 잎, 다섯 장 꽃잎도 삼각형으로 채운다.
            Tri(new Vector2(190,40),new Vector2(196,40),new Vector2(196,106),new Color(.39f,.57f,.31f));Tri(new Vector2(190,40),new Vector2(196,106),new Vector2(190,106),new Color(.39f,.57f,.31f));
            Tri(new Vector2(193,64),new Vector2(174,79),new Vector2(193,73),new Color(.39f,.57f,.31f));
            for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;RoughOval(193+Mathf.Cos(a)*12,112+Mathf.Sin(a)*12,9+Jitter(),10+Jitter(),pink,false);}RoughOval(193,112,7,8,new Color(1,.79f,.33f),false);
            var texture=new Texture2D(W,H,TextureFormat.RGB24,false);texture.name="Final_TwoFriends_TriangleRaster";texture.SetPixels32(pixels);texture.Apply();pixels=null;return texture;
        }
        static void Friend(float x,bool cat)
        {
            RoughOval(x-3,72,27,31,cream,true);
            Line(new Vector2(x-14,49),new Vector2(x-22,32),3,ink);Line(new Vector2(x+9,48),new Vector2(x+20,35),2.7f,ink);
            Line(new Vector2(x-26,81),new Vector2(x-43,71),2.5f,ink);Line(new Vector2(x+23,80),new Vector2(x+39,91),3,ink);
            if(cat){Tri(new Vector2(x-43,169),new Vector2(x-38,211),new Vector2(x-11,178),blue);Tri(new Vector2(x+43,165),new Vector2(x+35,205),new Vector2(x+13,179),blue);}
            else{RoughOval(x-30,183,12,15,cream,true);RoughOval(x+30,188,15,13,cream,true);}
            RoughOval(x,137,54,48,cream,true);
            if(cat){Tri(new Vector2(x-50,157),new Vector2(x-31,179),new Vector2(x+2,181),blue);Tri(new Vector2(x-50,157),new Vector2(x+2,181),new Vector2(x-5,165),blue);Tri(new Vector2(x+50,155),new Vector2(x+34,175),new Vector2(x+2,181),blue);}
            RoughOval(x-21,143,3,4,ink,false);RoughOval(x+23,138,3.7f,3,ink,false);
            RoughOval(x-36,123,9,5,pink,false);RoughOval(x+39,119,8,6,pink,false);
            Line(new Vector2(x-11,121),new Vector2(x-5,115),2.4f,ink);Line(new Vector2(x-5,115),new Vector2(x,120),2.7f,ink);Line(new Vector2(x,120),new Vector2(x+5,114),2.5f,ink);Line(new Vector2(x+5,114),new Vector2(x+12,120),2.2f,ink);
        }
        static float Jitter()=>(float)(random.NextDouble()*4-2);
        static void RoughOval(float x,float y,float rx,float ry,Color color,bool outline){var p=new Vector2[13];for(int i=0;i<p.Length;i++){float a=i*2*Mathf.PI/p.Length;p[i]=new Vector2(x+rx*Mathf.Cos(a)+Jitter(),y+ry*Mathf.Sin(a)+Jitter());}for(int i=0;i<p.Length;i++){var a=p[i];var b=p[(i+1)%p.Length];Tri(new Vector2(x,y),a,b,color);if(outline)Line(a,b,2.1f+Mathf.Abs(Jitter())*.35f,ink);}}
        static void Oval(float x,float y,float rx,float ry,Color c,int sides){for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides,b=(i+1)*2*Mathf.PI/sides;Tri(new Vector2(x,y),new Vector2(x+rx*Mathf.Cos(a),y+ry*Mathf.Sin(a)),new Vector2(x+rx*Mathf.Cos(b),y+ry*Mathf.Sin(b)),c);}}
        static void Line(Vector2 a,Vector2 b,float width,Color c){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Tri(a+n,a-n,b+n,c);Tri(a-n,b-n,b+n,c);}
        static void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            float denom=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);if(Mathf.Abs(denom)<.0001f)return;
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x)))),x1=Mathf.Min(W-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
            int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y)))),y1=Mathf.Min(H-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){var p=new Vector2(x+.5f,y+.5f);float u=((b.y-c.y)*(p.x-c.x)+(c.x-b.x)*(p.y-c.y))/denom;float v=((c.y-a.y)*(p.x-c.x)+(a.x-c.x)*(p.y-c.y))/denom;if(u>=0&&v>=0&&1-u-v>=0)pixels[y*W+x]=color;}
        }
    }
}
