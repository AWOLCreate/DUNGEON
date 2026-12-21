using System.Collections.Generic;
using UnityEngine;

// The game over cutaway's 2D frames (December 21, 2026; Art/GameOverCutaway/ART_DIRECTION.md). GameOver.cs runs the clock
// and the 3D stage. This file only draws.
//   Before the stage, "Ember Silhouette" (direction B): shot 1 shows the party walking out of the guild hall in cut-paper
//   layers with parallax. In shot 2 the blade, headsman and face panels slam in over black.
//   At the cut, the "Arcana cut-in" (direction D): the last frame shown is tinted lapis and cracks into glass. A slanted
//   black band with a red top edge slams across it carrying GAME OVER, and the Game Over screen is built in the same look.
// Only the principles are borrowed: all art, type and words are the game's own.
// Everything goes through UiGuild's two backends (IMGUI in the game, GL into a render texture in a batch trial), so a
// trial photographs exactly what the player sees. Every motion is a pure function of time, so a picture can be taken at
// any moment.
public static class GameOverCutaway
{
    public const float Shot1=1.8f,Shot2=1.5f,Length=Shot1+Shot2;
    public static readonly Color Torch=UiGuild.Hex(0xE86E28),Night=UiGuild.Hex(0x0E1426),Deep=UiGuild.Hex(0x06103E),Lapis=UiGuild.Hex(0x1555F5),
        Red=UiGuild.Hex(0xD61E2E),Cyan=UiGuild.Hex(0x8FDCFF),Wall=UiGuild.Hex(0x3D7BFF);

    // ---- art ----------------------------------------------------------------------------------------------------------
    public static readonly string[] Layers={"s1_sky","s1_hills","s1_hall","s1_glow","s1_party","s2_blade","s2_headsman","s2_face"};
    static readonly Dictionary<string,Texture2D> art=new();
    public static Texture2D Tex(string name)
    {
        if(!art.TryGetValue(name,out var t) || !t){t=Resources.Load<Texture2D>("GameOverCutaway/"+name);art[name]=t;}
        return t;
    }
    public static int Preload(){int n=0;foreach(var l in Layers)if(Tex(l))n++;return n;}
    public static void Release(){foreach(var t in art.Values)if(t)Resources.UnloadAsset(t);art.Clear();}

    // ---- motion -------------------------------------------------------------------------------------------------------
    // A slam: 0 to 1 in `seconds` (about five frames), passing 1 by a small overshoot and settling. Below 0 before it starts.
    public static float Slam(float t,float seconds=.09f)
    {
        if(t<=0)return t<0?-1:0;
        float x=Mathf.Clamp01(t/seconds)-1;const float c1=1.9f,c3=c1+1;
        return 1+c3*x*x*x+c1*x*x;
    }
    static Rect Cover(float W,float H,float aspect=16f/9f)
    {
        float w=W,h=W/aspect;if(h<H){h=H;w=H*aspect;}
        return new Rect((W-w)*.5f,(H-h)*.5f,w,h);
    }
    static void Layer(string name,Rect cover,float scale,Vector2 shift,float alpha=1)
    {
        var t=Tex(name);if(!t)return;
        var c=cover.center;float w=cover.width*scale,h=cover.height*scale;
        UiGuild.Draw(new Rect(c.x-w*.5f+shift.x,c.y-h*.5f+shift.y,w,h),t,new Rect(0,0,1,1),new Color(1,1,1,alpha));
    }

    // ---- shot 1: the walk out ------------------------------------------------------------------------------------------
    static readonly (string name,float depth)[] Planes={("s1_sky",.12f),("s1_hills",.32f),("s1_hall",.58f),("s1_glow",.58f),("s1_party",1f)};
    public static void DrawShot1(float t,float W,float H)
    {
        float u=H/1080f,k=Mathf.Clamp01(t/Shot1);
        UiGuild.Fill(new Rect(0,0,W,H),Night);
        var cv=Cover(W,H);
        // A slow push: every plane grows and drifts left, the nearer ones more (parallax).
        foreach(var (name,d) in Planes)
            Layer(name,cv,1.02f+.055f*d*k,new Vector2(-36*u*d*k,-5*u*d*k),name=="s1_glow"?.82f+.18f*Mathf.PerlinNoise(t*6,.3f):1);
        // Letterbox bars close in over the first frames, an ember hairline on the lower one.
        float bar=Mathf.Round(H*.105f*UiGuild.EaseOut(Mathf.Clamp01(t/.12f)));
        UiGuild.Fill(new Rect(0,0,W,bar),Color.black);
        UiGuild.Fill(new Rect(0,H-bar,W,bar),Color.black);
        UiGuild.Fill(new Rect(0,H-bar,W,Mathf.Max(1,Mathf.Round(2*u))),UiGuild.A(Torch,.85f));
        float s=Slam(t-.25f,.11f);
        if(s>=0)
        {
            float size=Mathf.Round(30*u);
            UiGuild.Text(W*.5f+(1-s)*160*u,H-bar*.5f-size*.62f,"You leave the guild with the quota unpaid.",size,UiGuild.Bone,false,0);
        }
    }

    // ---- shot 2: the blade, the headsman, the face ---------------------------------------------------------------------
    public static readonly float[] PanelAt={.04f,.29f,.54f};
    static readonly (string name,float at,Vector2 from)[] Panels={("s2_blade",PanelAt[0],new Vector2(-1,0)),("s2_headsman",PanelAt[1],new Vector2(0,1)),("s2_face",PanelAt[2],new Vector2(1,0))};
    public static void DrawShot2(float t,float W,float H)
    {
        float u=H/1080f;
        UiGuild.Fill(new Rect(0,0,W,H),Color.black);
        var cv=Cover(W,H);
        // A landing shakes the frame a few pixels for a tenth of a second (none with reduced motion).
        Vector2 shake=Vector2.zero;
        if(!UiGuild.ReducedMotion)
            foreach(var p in Panels)
            {
                float since=t-p.at-.09f;
                if(since>=0 && since<.12f){float f=(1-since/.12f)*7*u;shake+=new Vector2(Mathf.Sin(since*157+p.at*40)*f,Mathf.Cos(since*131+p.at*20)*f);}
            }
        float push=1.015f+.02f*Mathf.Clamp01(t/Shot2);
        foreach(var p in Panels)
        {
            float k=Slam(t-p.at);
            if(k<0)continue;
            var off=Vector2.Scale(p.from*(1-k),new Vector2(W*.8f,H*1.05f));
            Layer(p.name,cv,push,off+shake);
        }
    }

    // ---- the cut-in: the last frame, shattered ---------------------------------------------------------------------------
    // The frame as the player last saw it, two-tone lapis: dark parts deep lapis, light ones guild lapis, the brightest pale.
    public static Texture2D Duotone(RenderTexture src)
    {
        if(!src)return null;
        const int w=1280,h=720;
        var tmp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        Graphics.Blit(src,tmp);
        var was=RenderTexture.active;RenderTexture.active=tmp;
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false,false){name="Game over frame",wrapMode=TextureWrapMode.Clamp};
        tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
        RenderTexture.active=was;RenderTexture.ReleaseTemporary(tmp);
        var lut=new Color32[256];
        Color pale=UiGuild.Hex(0xB9D6FF);
        for(int i=0;i<256;i++)
        {
            float l=Mathf.Pow(Mathf.Clamp01(i/255f*2.6f),.85f);
            lut[i]=l<.78f?Color.Lerp(Deep,Lapis,l/.78f):Color.Lerp(Lapis,pale,(l-.78f)/.22f);
        }
        var px=tex.GetPixels32();
        for(int i=0;i<px.Length;i++){var p=px[i];px[i]=lut[(77*p.r+150*p.g+29*p.b)>>8];}
        tex.SetPixels32(px);tex.Apply(false,false);
        return tex;
    }

    public sealed class Shatter
    {
        public readonly Texture2D frame;
        struct Shard{public Vector2[] p;public Vector2 c,dir;public float gap,spin,delay;public bool fly;}
        readonly List<Shard> shards=new();
        public int Count=>shards.Count;
        static Material glass,lines;
        // Cracks radiate from a point a little left of and above the centre (where the blades hang), in rings. The innermost
        // shards fly out; the rest crack open a little and stay, black between them.
        public Shatter(Texture2D frame)
        {
            this.frame=frame;
            var rnd=new System.Random(1914);float R()=>(float)rnd.NextDouble();
            var hit=new Vector2(930,455);
            const int rays=13;
            float[] rings={0,95,270,560,2600};
            var ang=new float[rays];for(int i=0;i<rays;i++)ang[i]=(i+(R()-.5f)*.55f)*Mathf.PI*2/rays+.21f;
            var pts=new Vector2[rings.Length,rays];
            for(int r=0;r<rings.Length;r++)for(int i=0;i<rays;i++)
                pts[r,i]=hit+new Vector2(Mathf.Cos(ang[i]),Mathf.Sin(ang[i]))*rings[r]*(r==0||r==rings.Length-1?1:1+(R()-.5f)*.35f);
            for(int r=0;r<rings.Length-1;r++)
                for(int i=0;i<rays;i++)
                {
                    int j=(i+1)%rays;
                    Vector2 a=pts[r,i],b=pts[r,j],c=pts[r+1,j],d=pts[r+1,i];
                    if(r==0){Add(new[]{a,c,d},r,hit,R);continue;}
                    // The middle rings break once more along a diagonal.
                    if(r<3 && R()<.6f){Add(new[]{a,b,c},r,hit,R);Add(new[]{a,c,d},r,hit,R);}
                    else Add(new[]{a,b,c,d},r,hit,R);
                }
        }
        void Add(Vector2[] p,int ring,Vector2 hit,System.Func<float> R)
        {
            var c=Vector2.zero;foreach(var q in p)c+=q;c/=p.Length;
            var s=new Shard{p=p,c=c,dir=(c-hit).normalized,gap=7+ring*5+R()*9,spin=(R()-.5f)*(ring==0?0:5)};
            s.fly=ring==0 || (ring==1 && R()<.55f) || (ring==2 && R()<.2f);
            if(s.fly){s.delay=R()*.05f;s.spin=(R()-.5f)*40;}
            shards.Add(s);
        }
        static Color Lin(Color c)=>QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.GammaToLinearSpace(c.r),Mathf.GammaToLinearSpace(c.g),Mathf.GammaToLinearSpace(c.b),c.a):c;
        static Material Make(string shader)
        {
            var m=new Material(Shader.Find(shader)){hideFlags=HideFlags.HideAndDontSave};
            m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_Cull",0);m.SetInt("_ZWrite",0);m.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);
            return m;
        }
        Vector2 Place(in Shard s,Vector2 p,float t,out float alpha)
        {
            float k=t-s.delay;alpha=1;
            if(k<0)return p;
            float crack=Mathf.Max(0,Slam(k,.08f));
            var off=s.dir*(s.gap*crack+12*k);
            float rot=s.spin*crack+s.spin*.25f*k;
            if(s.fly){off+=s.dir*(650*k+1500*k*k);rot+=s.spin*6*k;alpha=1-Mathf.Clamp01((k-.12f)/.22f);}
            float rad=rot*Mathf.Deg2Rad,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
            var d=p-s.c;
            return s.c+new Vector2(d.x*cs-d.y*sn,d.x*sn+d.y*cs)+off;
        }
        // t: seconds since the cut. bright: how much of the frame shows (the screen dims it under its lettering).
        public void Draw(float t,float W,float H,float bright)
        {
            if(!frame)return;
            if(!UiGuild.Offscreen && (Event.current==null || Event.current.type!=EventType.Repaint))return;
            glass??=Make("Sprites/Default");lines??=Make("Hidden/Internal-Colored");
            if(!UiGuild.Offscreen){GL.PushMatrix();GL.LoadPixelMatrix(0,W,H,0);}
            float sx=W/1920f,sy=H/1080f;
            glass.mainTexture=frame;glass.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            foreach(var s in shards)
            {
                var q=new Vector2[s.p.Length];float a=1;
                for(int i=0;i<q.Length;i++)q[i]=Place(s,s.p[i],t,out a);
                if(a<=0)continue;
                GL.Color(Lin(new Color(bright,bright,bright,a)));
                for(int i=1;i+1<q.Length;i++)
                    foreach(int n in new[]{0,i,i+1})
                    {
                        GL.TexCoord2(s.p[n].x/1920f,1-s.p[n].y/1080f);
                        GL.Vertex3(q[n].x*sx,q[n].y*sy,0);
                    }
            }
            GL.End();
            // A pale glint along every crack, strongest at the moment of the break.
            lines.SetPass(0);
            GL.Begin(GL.LINES);
            float glint=Mathf.Lerp(.75f,.22f,Mathf.Clamp01(t/.3f))*bright;
            foreach(var s in shards)
            {
                var q=new Vector2[s.p.Length];float a=1;
                for(int i=0;i<q.Length;i++)q[i]=Place(s,s.p[i],t,out a);
                if(a<=0)continue;
                GL.Color(Lin(UiGuild.A(UiGuild.Bone,glint*a)));
                for(int i=0;i<q.Length;i++){var p0=q[i];var p1=q[(i+1)%q.Length];GL.Vertex3(p0.x*sx,p0.y*sy,0);GL.Vertex3(p1.x*sx,p1.y*sy,0);}
            }
            GL.End();
            if(!UiGuild.Offscreen)GL.PopMatrix();
        }
    }

    // ---- heavy slanted lettering ----------------------------------------------------------------------------------------
    // A heavy sans from the system (none ships with the project), slanted by a shear rather than an italic face, so every
    // fallback slants the same in both backends.
    static readonly string[] HeavyFaces={"Segoe UI Black","Arial Black","Franklin Gothic Heavy","Impact","Arial"};
    static Font heavy;
    static Font Heavy{get{if(!heavy){heavy=Font.CreateDynamicFontFromOSFont(HeavyFaces,64);heavy.hideFlags=HideFlags.HideAndDontSave;}return heavy;}}
    static readonly Dictionary<int,GUIStyle> styles=new();
    public const float Lean=-.2f;
    public static float HeavyWidth(string text,float size)
    {
        int px=Mathf.Max(6,Mathf.RoundToInt(size));
        Heavy.RequestCharactersInTexture(text,px);
        float sum=0;foreach(char ch in text)if(Heavy.GetCharacterInfo(ch,out var ci,px))sum+=ci.advance;
        return sum;
    }
    // One line, slanted about its own baseline. Anchor: -1 left, 0 centred, 1 right. y is the top of the line, as UiGuild.Text.
    public static void HeavyText(float x,float y,string text,float size,Color c,int anchor=0,float lean=Lean)
    {
        if(string.IsNullOrEmpty(text) || c.a*UiGuild.Alpha<=0)return;
        c.a*=UiGuild.Alpha;
        int px=Mathf.Max(6,Mathf.RoundToInt(size));
        float w=HeavyWidth(text,px);
        x=Mathf.Round(anchor<0?x:anchor==0?x-w*.5f:x-w);y=Mathf.Round(y);
        float baseline=y+Mathf.Round(px*.98f);
        var keep=UiGuild.Matrix;
        var shear=Matrix4x4.identity;shear.m01=lean;
        UiGuild.Matrix=keep*Matrix4x4.Translate(new Vector3(0,baseline,0))*shear*Matrix4x4.Translate(new Vector3(0,-baseline,0));
        if(!UiGuild.Offscreen)
        {
            if(Event.current!=null && Event.current.type==EventType.Repaint)
            {
                if(!styles.TryGetValue(px,out var s) || s.font!=Heavy)
                    styles[px]=s=new GUIStyle{font=Heavy,fontSize=px,alignment=TextAnchor.UpperLeft,wordWrap=false,clipping=TextClipping.Overflow,richText=false};
                s.normal.textColor=QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.LinearToGammaSpace(c.r),Mathf.LinearToGammaSpace(c.g),Mathf.LinearToGammaSpace(c.b),c.a):c;
                var old=GUI.color;GUI.color=Color.white;
                GUI.Label(new Rect(x,y+Mathf.Round(px*.15f),w+px,px*1.5f),text,s);
                GUI.color=old;
            }
        }
        else
        {
            Heavy.RequestCharactersInTexture(text,px);
            Heavy.material.SetPass(0);
            var m=UiGuild.Matrix;
            GL.Begin(GL.QUADS);
            GL.Color(QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.GammaToLinearSpace(c.r),Mathf.GammaToLinearSpace(c.g),Mathf.GammaToLinearSpace(c.b),c.a):c);
            void V(float vx,float vy){var p=m.MultiplyPoint3x4(new Vector3(vx,vy,0));GL.Vertex3(p.x,p.y,0);}
            foreach(char ch in text)
            {
                if(!Heavy.GetCharacterInfo(ch,out var ci,px))continue;
                float x0=x+ci.minX,x1=x+ci.maxX,y0=baseline-ci.maxY,y1=baseline-ci.minY;
                GL.TexCoord(ci.uvTopLeft);V(x0,y0);
                GL.TexCoord(ci.uvTopRight);V(x1,y0);
                GL.TexCoord(ci.uvBottomRight);V(x1,y1);
                GL.TexCoord(ci.uvBottomLeft);V(x0,y1);
                x+=ci.advance;
            }
            GL.End();
        }
        UiGuild.Matrix=keep;
    }

    // ---- the band and the screen -----------------------------------------------------------------------------------------
    public const float Tilt=-5f;
    public static float BandY(float H)=>H*.41f;
    // The wall: GAME OVER repeated in faint lapis rows behind the band, each row drifting the other way from the last.
    public static void DrawWall(float t,float W,float H)
    {
        float u=H/1080f,size=Mathf.Round(118*u);
        const string word="GAME OVER    ";
        float step=HeavyWidth(word,size);if(step<=0)return;
        var keep=UiGuild.Matrix;
        UiGuild.Rotate(Tilt,new Vector2(W*.5f,BandY(H)));
        for(int row=-3;row<=5;row++)
        {
            float y=BandY(H)+row*size*1.08f-size*.62f;
            if(row==0)continue; // under the band
            float drift=(row%2==0?1:-1)*t*42*u;
            float x0=-W*.3f+Mathf.Repeat(drift+row*step*.37f,step)-step;
            for(float x=x0;x<W*1.3f;x+=step)HeavyText(x,y,word,size,UiGuild.A(Wall,.1f),-1);
        }
        UiGuild.Matrix=keep;
    }
    // t: seconds since the band started. The band slams across from the left; GAME OVER lands a beat later, scaled down
    // onto it; the line beneath slams in from the right.
    public static void DrawBand(float t,float W,float H,string line)
    {
        if(t<0)return;
        float u=H/1080f,cy=BandY(H),half=Mathf.Round(84*u);
        var keep=UiGuild.Matrix;
        UiGuild.Rotate(Tilt,new Vector2(W*.5f,cy));
        float k=Slam(t,.1f),x0=(1-k)*-W*1.4f;
        var band=new Rect(-W*.4f+x0,cy-half,W*1.8f,half*2);
        UiGuild.Fill(band,Color.black);
        UiGuild.Fill(new Rect(band.x,band.y-Mathf.Round(8*u),band.width,Mathf.Round(8*u)),Red);
        UiGuild.Fill(new Rect(band.x,band.yMax,band.width,Mathf.Max(2,Mathf.Round(4*u))),UiGuild.Bone);
        float kt=Slam(t-.06f,.1f);
        if(kt>=0)
        {
            float size=Mathf.Round(156*u);
            var inner=UiGuild.Matrix;
            UiGuild.Scale(1.45f-.45f*kt,new Vector2(W*.5f,cy));
            HeavyText(W*.5f,cy-size*.66f,"GAME OVER",size,UiGuild.Bone,0);
            UiGuild.Matrix=inner;
        }
        float kl=Slam(t-.14f,.09f);
        if(kl>=0 && !string.IsNullOrEmpty(line))
        {
            float size=Mathf.Round(40*u);
            HeavyText(W*.5f+170*u+(1-kl)*W*.7f,cy+half+Mathf.Round(16*u),line,size,Cyan,0);
        }
        UiGuild.Matrix=keep;
    }
    // A slanted plate for a choice (a parallelogram leaning with the lettering).
    public static void Plate(Rect r,bool hot,bool live,string label)
    {
        var keep=UiGuild.Matrix;
        var shear=Matrix4x4.identity;shear.m01=Lean;
        float mid=r.center.y;
        UiGuild.Matrix=keep*Matrix4x4.Translate(new Vector3(0,mid,0))*shear*Matrix4x4.Translate(new Vector3(0,-mid,0));
        float e=Mathf.Max(2,Mathf.Round(r.height*.06f));
        UiGuild.Fill(r,hot && live?Red:Color.black);
        UiGuild.Fill(new Rect(r.x,r.y,r.width,e),hot && live?UiGuild.Bone:Lapis);
        UiGuild.Fill(new Rect(r.x,r.yMax-e,r.width,e),hot && live?UiGuild.Bone:Lapis);
        UiGuild.Matrix=keep;
        float size=Mathf.Round(r.height*.42f);
        HeavyText(r.center.x,r.center.y-size*.66f,label,size,live?UiGuild.Bone:UiGuild.A(UiGuild.Bone,.45f),0);
    }
}
