using System;
using System.Collections.Generic;
using UnityEngine;

// The boss bar's ink: solid shapes with soft edges and heavy letters, all laid as triangles, so that one picture can be
// tilted, shaken, and cut in two along any line (letters included). Two ways out, as UiGuild has them: the game's IMGUI
// pass, and a render texture between UiGuild.Begin and End for a trial's pictures. Sizes are screen pixels, y down.
public static class BossInk
{
    // A turn, a scale and a shift.
    public struct Move
    {
        public Vector2 x,y,o;
        public static readonly Move None=new(){x=new(1,0),y=new(0,1)};
        public Vector2 On(Vector2 p)=>x*p.x+y*p.y+o;
        // Turned and scaled about a point, then shifted.
        public static Move About(Vector2 at,float degrees,float scale,Vector2 shift=default)
        {
            float r=degrees*Mathf.Deg2Rad,c=Mathf.Cos(r)*scale,s=Mathf.Sin(r)*scale;
            var m=new Move{x=new(c,s),y=new(-s,c)};
            m.o=at+shift-(m.x*at.x+m.y*at.y);
            return m;
        }
    }
    struct Dot{public Vector2 p,uv;public Color c;}
    static readonly List<Dot> laid=new();
    static readonly List<Vector3> cuts=new();
    static readonly List<Dot> kept=new(),next=new();
    static bool letters,open,shot;
    static Material flat;
    static Font face;
    // Where a shape stands within the bar, and where the bar (or this piece of it) stands on the screen.
    public static Move Local=Move.None,Piece=Move.None;
    public static float Alpha=1;
    // The box everything drawn since Begin has touched.
    public static Rect Bounds {get;private set;}
    static Vector2 low,high;
    public static Font Face{get{if(!face)face=Resources.Load<Font>("UI/BossBar/BossBarFace");return face?face:UiGuild.Face;}}

    public static bool Begin(float w,float h)
    {
        shot=UiGuild.Offscreen;
        if(!shot && (Event.current==null || Event.current.type!=EventType.Repaint))return false;
        if(!flat)
        {
            flat=new Material(Shader.Find("Hidden/Internal-Colored")){hideFlags=HideFlags.HideAndDontSave};
            flat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);flat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            flat.SetInt("_Cull",0);flat.SetInt("_ZWrite",0);flat.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);
        }
        if(!shot){GL.PushMatrix();GL.LoadPixelMatrix(0,w,h,0);}
        laid.Clear();cuts.Clear();Local=Piece=Move.None;Alpha=1;open=true;
        low=Vector2.positiveInfinity;high=Vector2.negativeInfinity;
        return true;
    }
    public static void End()
    {
        if(!open)return;
        Flush();open=false;
        if(!shot)GL.PopMatrix();
        Bounds=high.x>=low.x?Rect.MinMaxRect(low.x,low.y,high.x,high.y):default;
    }
    static void Flush()
    {
        if(laid.Count==0)return;
        if(letters)Face.material.SetPass(0);else flat.SetPass(0);
        GL.Begin(GL.TRIANGLES);
        // A render texture is encoded as it is written; the game's own frame, by the time IMGUI draws, is not.
        bool lin=shot && QualitySettings.activeColorSpace==ColorSpace.Linear;
        foreach(var d in laid)
        {
            GL.Color(lin?new Color(Mathf.GammaToLinearSpace(d.c.r),Mathf.GammaToLinearSpace(d.c.g),Mathf.GammaToLinearSpace(d.c.b),d.c.a):d.c);
            GL.TexCoord2(d.uv.x,d.uv.y);GL.Vertex3(d.p.x,d.p.y,0);
        }
        GL.End();laid.Clear();
    }
    // Only what lies on the side of the line that `side` points to is drawn, until Uncut.
    public static void Cut(Vector2 on,Vector2 side)=>cuts.Add(new Vector3(side.x,side.y,-Vector2.Dot(on,side)));
    public static int Cuts=>cuts.Count;
    public static void Uncut(int left=0){if(cuts.Count>left)cuts.RemoveRange(left,cuts.Count-left);}

    static void Three(Dot a,Dot b,Dot c,bool text)
    {
        if(text!=letters){Flush();letters=text;}
        a.p=Local.On(a.p);b.p=Local.On(b.p);c.p=Local.On(c.p);
        if(cuts.Count==0){Put(a);Put(b);Put(c);return;}
        kept.Clear();kept.Add(a);kept.Add(b);kept.Add(c);
        foreach(var k in cuts)
        {
            next.Clear();
            for(int i=0;i<kept.Count;i++)
            {
                var p=kept[i];var q=kept[(i+1)%kept.Count];
                float dp=k.x*p.p.x+k.y*p.p.y+k.z,dq=k.x*q.p.x+k.y*q.p.y+k.z;
                if(dp>=0)next.Add(p);
                if(dp>=0!=dq>=0){float t=dp/(dp-dq);next.Add(new Dot{p=Vector2.Lerp(p.p,q.p,t),uv=Vector2.Lerp(p.uv,q.uv,t),c=Color.Lerp(p.c,q.c,t)});}
            }
            kept.Clear();kept.AddRange(next);
            if(kept.Count<3)return;
        }
        for(int i=1;i+1<kept.Count;i++){Put(kept[0]);Put(kept[i]);Put(kept[i+1]);}
    }
    static void Put(Dot d)
    {
        d.p=Piece.On(d.p);d.c.a*=Alpha;
        low=Vector2.Min(low,d.p);high=Vector2.Max(high,d.p);
        laid.Add(d);
    }
    static Vector2[] inner=new Vector2[64],outer=new Vector2[64];
    // A filled shape whose every corner can be seen from `heart`. Its edge fades over about a pixel.
    public static void Shape(IReadOnlyList<Vector2> p,int n,Color c,Vector2 heart,float grow=0)
    {
        if(c.a<=0 || n<3)return;
        if(inner.Length<n){inner=new Vector2[n];outer=new Vector2[n];}
        float area=0;for(int i=0;i<n;i++){var a=p[i];var b=p[(i+1)%n];area+=a.x*b.y-b.x*a.y;}
        float turn=area>=0?1:-1;
        for(int i=0;i<n;i++)
        {
            Vector2 a=p[(i+n-1)%n],b=p[i],d=p[(i+1)%n];
            var e=(b-a).normalized;var f=(d-b).normalized;
            var m=new Vector2(e.y,-e.x)*turn;var o=new Vector2(f.y,-f.x)*turn;
            var mid=m+o;float len=mid.sqrMagnitude;
            mid=len<.02f?m:mid*(2/len);
            // A sharp corner is not drawn out into a needle.
            mid=Vector2.ClampMagnitude(mid,2.4f);
            inner[i]=b+mid*(grow-.55f);outer[i]=b+mid*(grow+.55f);
        }
        var clear=c;clear.a=0;
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            Dot ia=new(){p=inner[i],c=c},ib=new(){p=inner[j],c=c},oa=new(){p=outer[i],c=clear},ob=new(){p=outer[j],c=clear};
            Three(new Dot{p=heart,c=c},ia,ib,false);
            Three(ia,oa,ob,false);Three(ia,ob,ib,false);
        }
    }
    static readonly Vector2[] four=new Vector2[4];
    public static void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink,float grow=0)
    {
        four[0]=a;four[1]=b;four[2]=c;four[3]=d;
        Shape(four,4,ink,(a+b+c+d)*.25f,grow);
    }
    // A slanted slip: its top edge stands `lean` further to the right than its bottom edge.
    public static void Slip(Rect r,float lean,Color ink,float grow=0)=>
        Quad(new(r.x+lean,r.y),new(r.xMax+lean,r.y),new(r.xMax,r.yMax),new(r.x,r.yMax),ink,grow);

    // ---- letters: every text a frame uses is asked for first, so the font's sheet cannot change under it ----
    public static void Ask(string text,int px){if(!string.IsNullOrEmpty(text))Face.RequestCharactersInTexture(text,px);}
    public static float Wide(string text,int px)
    {
        float sum=0;foreach(char ch in text)if(Face.GetCharacterInfo(ch,out var i,px))sum+=i.advance;
        return sum;
    }
    public static float Step(char ch,int px)=>Face.GetCharacterInfo(ch,out var i,px)?i.advance:0;
    // How tall a capital stands.
    public static float Cap(int px)=>Face.GetCharacterInfo('H',out var i,px)?i.maxY:px*.8f;
    public static float Letter(char ch,int px,float x,float baseline,Color c)
    {
        if(!Face.GetCharacterInfo(ch,out var i,px))return 0;
        if(i.maxX>i.minX && c.a>0)
        {
            Dot a=new(){p=new(x+i.minX,baseline-i.maxY),uv=i.uvTopLeft,c=c},b=new(){p=new(x+i.maxX,baseline-i.maxY),uv=i.uvTopRight,c=c},
                d=new(){p=new(x+i.maxX,baseline-i.minY),uv=i.uvBottomRight,c=c},e=new(){p=new(x+i.minX,baseline-i.minY),uv=i.uvBottomLeft,c=c};
            Three(a,b,d,true);Three(a,d,e,true);
        }
        return i.advance;
    }
    public static void Line(string text,int px,float x,float baseline,Color c){foreach(char ch in text)x+=Letter(ch,px,x,baseline,c);}
}
