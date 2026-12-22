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
    // Each line is laid once by hand from the font's own glyphs into a white picture of itself, and that is what both backends
    // draw. A GUI label cannot carry this face: Unity's label text looks a system font up by family and style, does not find
    // "Segoe UI Black", and quietly draws the last text any other label drew instead (seen as doubled words on the death screen).
    static readonly Dictionary<(string,int),Texture2D> lines=new();
    static Texture2D Line(string text,int px)
    {
        if(lines.TryGetValue((text,px),out var t) && t)return t;
        if(lines.Count>=120){foreach(var old in lines.Values)if(old)Object.Destroy(old);lines.Clear();}
        int pad=Mathf.CeilToInt(px*.25f),w=Mathf.Max(1,Mathf.CeilToInt(HeavyWidth(text,px))+2*pad),h=Mathf.CeilToInt(px*1.5f);
        var was=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        Heavy.RequestCharactersInTexture(text,px);
        RenderTexture.active=rt;
        GL.PushMatrix();GL.LoadPixelMatrix(0,w,h,0);GL.Clear(true,true,Color.black);
        Heavy.material.SetPass(0);
        GL.Begin(GL.QUADS);GL.Color(Color.white);
        float at=pad,baseline=Mathf.Round(px*.98f);
        foreach(char ch in text)
        {
            if(!Heavy.GetCharacterInfo(ch,out var ci,px))continue;
            float x0=at+ci.minX,x1=at+ci.maxX,y0=baseline-ci.maxY,y1=baseline-ci.minY;
            GL.TexCoord(ci.uvTopLeft);GL.Vertex3(x0,y0,0);
            GL.TexCoord(ci.uvTopRight);GL.Vertex3(x1,y0,0);
            GL.TexCoord(ci.uvBottomRight);GL.Vertex3(x1,y1,0);
            GL.TexCoord(ci.uvBottomLeft);GL.Vertex3(x0,y1,0);
            at+=ci.advance;
        }
        GL.End();GL.PopMatrix();
        t=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Line "+text,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        t.ReadPixels(new Rect(0,0,w,h),0,0,false);
        RenderTexture.active=was;RenderTexture.ReleaseTemporary(rt);
        var pixels=t.GetPixels32();
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,pixels[i].r);
        t.SetPixels32(pixels);t.Apply(false,true);
        return lines[(text,px)]=t;
    }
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
        int px=Mathf.Max(6,Mathf.RoundToInt(size));
        float w=HeavyWidth(text,px);
        x=Mathf.Round(anchor<0?x:anchor==0?x-w*.5f:x-w);y=Mathf.Round(y);
        float baseline=y+Mathf.Round(px*.98f);
        var keep=UiGuild.Matrix;
        var shear=Matrix4x4.identity;shear.m01=lean;
        UiGuild.Matrix=keep*Matrix4x4.Translate(new Vector3(0,baseline,0))*shear*Matrix4x4.Translate(new Vector3(0,-baseline,0));
        if(UiGuild.Offscreen || Event.current!=null && Event.current.type==EventType.Repaint)
        {
            var line=Line(text,px);
            UiGuild.Draw(new Rect(x-Mathf.CeilToInt(px*.25f),y,line.width,line.height),line,new Rect(0,0,1,1),c);
        }
        UiGuild.Matrix=keep;
    }

    // ---- the band and the screen -----------------------------------------------------------------------------------------
    // The Game Over screen is laid out from measured text in a safe area, scaled by min(width/1920, height/1080), as one
    // stack: the GAME OVER band, one line of reason, the info panel (what was owed, the save note), the two choices and a
    // key hint. Nothing in the stack overlaps at any size (GameOverCheck measures it at six resolutions). The cut-in uses the
    // same band position and title size, so the band does not jump when the screen arrives.
    public const float Tilt=-5f;
    public const string Reason="The guild's quota went unpaid.",
        Note="The campaign is lost, but the company carries on. Starting over returns it to camp for a new attempt at campaign 1; the camp, standing and history are kept.",
        StartLabel="START OVER",QuitLabel="QUIT",Hint="LEFT / RIGHT  choose      ENTER  confirm";
    public sealed class ScreenLayout
    {
        public float W,H,s,bandY,bandHalf,titleSize,reasonSize,summarySize,noteSize,buttonSize,hintSize,stripe,pad;
        public Rect safe,stack,title,reason,panel,summary,note,start,quit,hint;
        public List<string> summaryLines=new(),noteLines=new();
        public string text;
        // The choices lean with the lettering: their drawn extent is wider than their rect by the shear.
        public Rect Drawn(Rect r){float g=Mathf.Abs(Lean)*r.height*.5f;return new Rect(r.x-g,r.y,r.width+2*g,r.height);}
        public (string name,Rect rect)[] Items=>new[]{("title",title),("reason",reason),("summary",summary),("note",note),("start",Drawn(start)),("quit",Drawn(quit)),("hint",hint)};
    }
    static ScreenLayout cached;
    public static ScreenLayout Measure(float W,float H,string summary)
    {
        summary??="";
        if(cached!=null && cached.W==W && cached.H==H && cached.text==summary)return cached;
        var L=new ScreenLayout{W=W,H=H,text=summary};
        float s=Mathf.Min(W/1920f,H/1080f);
        float rad=Mathf.Abs(Tilt)*Mathf.Deg2Rad,sin=Mathf.Sin(rad),cos=Mathf.Cos(rad),tan=Mathf.Tan(rad);
        var safe=new Rect(Mathf.Round(W*.05f),Mathf.Round(H*.06f),Mathf.Round(W*.9f),Mathf.Round(H*.88f));
        float cx=W*.5f;
        for(int pass=0;pass<5;pass++)
        {
            float colW=Mathf.Min(safe.width,1180*s);
            float perPx=HeavyWidth("GAME OVER",100)/100f;
            float titleSize=Mathf.Max(24,Mathf.Round(Mathf.Min(150*s,colW*.84f/Mathf.Max(.01f,perPx))));
            float tw=HeavyWidth("GAME OVER",titleSize)+titleSize*Mathf.Abs(Lean)*.74f,th=titleSize*.74f;
            float boxW=tw*cos+th*sin,boxH=tw*sin+th*cos;
            float bandHalf=Mathf.Round(Mathf.Max(th*.5f+24*s,40*s));
            float edge=Mathf.Max(2,Mathf.Round(8*s));
            float bandBlock=Mathf.Ceil(Mathf.Max(boxH,2*(bandHalf+edge)+colW*tan));
            float reasonSize=Mathf.Max(13,Mathf.Round(36*s)),reasonH=Mathf.Round(reasonSize*1.3f);
            float pad=Mathf.Round(Mathf.Max(10,26*s)),stripe=Mathf.Max(3,Mathf.Round(8*s));
            float summarySize=Mathf.Max(14,Mathf.Round(28*s)),noteSize=Mathf.Max(12,Mathf.Round(20*s));
            float inner=colW-2*pad-stripe;
            var sl=new List<string>(UiGuild.Lines(summary,summarySize,true,inner,3));
            var nl=new List<string>(UiGuild.Lines(Note,noteSize,false,inner,3));
            float sh=sl.Count*UiGuild.LineHeight(summarySize),nh=nl.Count*UiGuild.LineHeight(noteSize),between=Mathf.Round(12*s);
            float panelH=pad+sh+between+nh+pad;
            float buttonH=Mathf.Max(34,Mathf.Round(64*s)),buttonSize=Mathf.Round(buttonH*.42f);
            float startW=Mathf.Max(200*s,HeavyWidth(StartLabel,buttonSize)+70*s),quitW=Mathf.Max(200*s,HeavyWidth(QuitLabel,buttonSize)+70*s);
            float hintSize=Mathf.Max(11,Mathf.Round(17*s)),hintH=UiGuild.LineHeight(hintSize);
            float g1=Mathf.Round(16*s),g2=Mathf.Round(22*s),g3=Mathf.Round(30*s),g4=Mathf.Round(14*s);
            float total=bandBlock+g1+reasonH+g2+panelH+g3+buttonH+g4+hintH;
            if(total>safe.height && pass<4){s*=safe.height/total*.97f;continue;}
            float top=Mathf.Round(safe.y+(safe.height-total)*.5f);
            L.s=s;L.safe=safe;L.titleSize=titleSize;L.bandHalf=bandHalf;L.reasonSize=reasonSize;L.summarySize=summarySize;L.noteSize=noteSize;
            L.buttonSize=buttonSize;L.hintSize=hintSize;L.stripe=stripe;L.pad=pad;L.summaryLines=sl;L.noteLines=nl;
            L.bandY=top+bandBlock*.5f;
            L.title=new Rect(cx-boxW*.5f,L.bandY-boxH*.5f,boxW,boxH);
            float y=top+bandBlock+g1;
            float rw=HeavyWidth(Reason,reasonSize)+reasonSize*Mathf.Abs(Lean);
            L.reason=new Rect(cx-rw*.5f,y,rw,reasonH);
            y+=reasonH+g2;
            L.panel=new Rect(cx-colW*.5f,y,colW,panelH);
            L.summary=new Rect(L.panel.x+stripe+pad,y+pad,inner,sh);
            L.note=new Rect(L.panel.x+stripe+pad,y+pad+sh+between,inner,nh);
            y+=panelH+g3;
            float gap=Mathf.Round(28*s+Mathf.Abs(Lean)*buttonH),bw=startW+gap+quitW;
            L.start=new Rect(Mathf.Round(cx-bw*.5f),y,Mathf.Round(startW),buttonH);
            L.quit=new Rect(Mathf.Round(cx-bw*.5f+startW+gap),y,Mathf.Round(quitW),buttonH);
            y+=buttonH+g4;
            float hw=UiGuild.Width(Hint,hintSize);
            L.hint=new Rect(cx-hw*.5f,y,hw,hintH);
            L.stack=new Rect(cx-colW*.5f,top,colW,total);
            break;
        }
        return cached=L;
    }
    // Everything that would collide: any two items overlapping, or an item leaving the screen. Empty when clean.
    public static List<string> Problems(ScreenLayout L)
    {
        var bad=new List<string>();var items=L.Items;var screen=new Rect(0,0,L.W,L.H);
        for(int i=0;i<items.Length;i++)
        {
            var r=items[i].rect;
            if(r.xMin<0 || r.yMin<0 || r.xMax>screen.width || r.yMax>screen.height)bad.Add(items[i].name+" off screen "+r);
            for(int j=i+1;j<items.Length;j++)if(r.Overlaps(items[j].rect))bad.Add(items[i].name+" overlaps "+items[j].name);
        }
        if(!L.panel.Contains(new Vector2(L.summary.xMax,L.summary.yMax)) || !L.panel.Contains(new Vector2(L.note.xMax,L.note.yMax)))bad.Add("text outside the panel");
        return bad;
    }
    // The wall: GAME OVER repeated in faint lapis rows, drifting, kept to the margins above and below the stack (never
    // behind the lettering or the choices).
    public static void DrawWall(float t,ScreenLayout L)
    {
        float W=L.W,size=Mathf.Round(110*L.s);
        const string word="GAME OVER    ";
        float step=HeavyWidth(word,size);if(step<=0)return;
        float reach=W*.5f*Mathf.Tan(Mathf.Abs(Tilt)*Mathf.Deg2Rad)+size*.6f;
        var keep=UiGuild.Matrix;
        UiGuild.Rotate(Tilt,new Vector2(W*.5f,L.bandY));
        for(int row=-12;row<=12;row++)
        {
            float cy=L.bandY+row*size*1.1f;
            if(cy+reach>L.stack.yMin-8*L.s && cy-reach<L.stack.yMax+8*L.s)continue;
            if(cy+reach<0 || cy-reach>L.H)continue;
            float drift=(row%2==0?1:-1)*t*42*L.s;
            float x0=-W*.3f+Mathf.Repeat(drift+row*step*.37f,step)-step;
            for(float x=x0;x<W*1.3f;x+=step)HeavyText(x,cy-size*.62f,word,size,UiGuild.A(Wall,.06f),-1);
        }
        UiGuild.Matrix=keep;
    }
    // t: seconds since the band started. The band slams across from the left; GAME OVER lands a beat later, scaled down
    // onto it; the reason line slams in from the right.
    public static void DrawBand(float t,ScreenLayout L)
    {
        if(t<0)return;
        float W=L.W,s=L.s,cy=L.bandY,half=L.bandHalf,edge=Mathf.Max(2,Mathf.Round(8*s));
        var keep=UiGuild.Matrix;
        UiGuild.Rotate(Tilt,new Vector2(W*.5f,cy));
        float k=Slam(t,.1f),x0=(1-k)*-W*1.4f;
        var band=new Rect(-W*.4f+x0,cy-half,W*1.8f,half*2);
        UiGuild.Fill(band,Color.black);
        UiGuild.Fill(new Rect(band.x,band.y-edge,band.width,edge),Red);
        UiGuild.Fill(new Rect(band.x,band.yMax,band.width,Mathf.Max(2,Mathf.Round(edge*.5f))),UiGuild.Bone);
        float kt=Slam(t-.06f,.1f);
        if(kt>=0)
        {
            var inner=UiGuild.Matrix;
            UiGuild.Scale(1.45f-.45f*kt,new Vector2(W*.5f,cy));
            HeavyText(W*.5f,cy-L.titleSize*.66f,"GAME OVER",L.titleSize,UiGuild.Bone,0);
            UiGuild.Matrix=inner;
        }
        UiGuild.Matrix=keep;
        float kl=Slam(t-.14f,.09f);
        if(kl>=0)HeavyText(L.reason.center.x+(1-kl)*W*.7f,L.reason.y+Mathf.Round(L.reason.height-L.reasonSize*1.2f)*.5f,Reason,L.reasonSize,Cyan,0);
    }
    // A slanted plate for a choice (a parallelogram leaning with the lettering). Focused: red with bone edges and a marker.
    public static void Plate(Rect r,bool focus,bool live,string label,float size)
    {
        var keep=UiGuild.Matrix;
        var shear=Matrix4x4.identity;shear.m01=Lean;
        float mid=r.center.y;
        UiGuild.Matrix=keep*Matrix4x4.Translate(new Vector3(0,mid,0))*shear*Matrix4x4.Translate(new Vector3(0,-mid,0));
        bool hot=focus && live;
        float e=Mathf.Max(2,Mathf.Round(r.height*.06f));
        UiGuild.Fill(r,hot?Red:Color.black);
        UiGuild.Fill(new Rect(r.x,r.y,r.width,e),hot?UiGuild.Bone:Lapis);
        UiGuild.Fill(new Rect(r.x,r.yMax-e,r.width,e),hot?UiGuild.Bone:Lapis);
        if(hot)UiGuild.Fill(new Rect(r.x,r.y,Mathf.Max(3,Mathf.Round(r.height*.12f)),r.height),UiGuild.Bone);
        UiGuild.Matrix=keep;
        HeavyText(r.center.x,r.center.y-size*.66f,label,size,live?UiGuild.Bone:UiGuild.A(UiGuild.Bone,.45f),0);
    }
}
