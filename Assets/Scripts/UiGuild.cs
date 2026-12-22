using System.Collections.Generic;
using UnityEngine;

// DUNGEON's shared graphic language, "the guild seal" (Documentation/UI/BRIEF.md, DECISIONS.md): the swatches, the two
// lettering weights, the authored marks (Assets/Resources/UI/Guild, drawn by Art/UI/guild_marks.py) and the drawing calls
// every overhauled surface is built from. Presentation only: nothing here reads or changes gameplay.
// Two backends, as HudPaint has: the game's IMGUI pass, and a render texture (GL quads and the dynamic font) so a trial can
// paint the same surface to an image in batch mode, where IMGUI is not drawn. Sizes are in screen pixels; a surface asks
// Unit() for its scale and lays itself out, so lettering is never drawn through a scaled matrix (it stays crisp).
public static partial class UiGuild
{
    // ---- swatches (UI only; never a grade over the world) -------------------------------------------------------------
    public static readonly Color Ink=Hex(0x10121C),Bone=Hex(0xFFF0CF),Lapis=Hex(0x1555F5),Sun=Hex(0xFFCC12),Silver=Hex(0xC4CCDC),
        Malachite=Hex(0x51E2A0),Ember=Hex(0xFF8966),
        Well=Hex(0x1D2233),WellHot=Hex(0x2B3350);   // derived from Ink: the floor of a slot, and the same under the pointer
    public static Color Hex(int rgb,float a=1)=>new(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
    public static Color A(Color c,float a)=>new(c.r,c.g,c.b,c.a*a);

    // ---- the presentation clock and motion ------------------------------------------------------------------------------
    // Unscaled: a menu moves the same while the settings menu holds the game's time at zero. Gameplay clocks are not touched.
    public static float Now=>fixedNow>=0?fixedNow:Time.unscaledTime;
    static float fixedNow=-1;
    // A trial freezes the clock to photograph a moment of a motion.
    public static void FreezeClock(float at){fixedNow=at;}
    public static void ThawClock(){fixedNow=-1;}
    public static bool ReducedMotion=>GameSettings.ReducedMotion;
    public const float OpenTime=.16f,CloseTime=.11f,FocusTime=.09f,StampTime=.22f,PressTime=.07f;
    // 0..1 progress of a motion begun at t0; reduced motion finishes a movement at once (a fade keeps a third of its time).
    public static float Go(float t0,float seconds,bool fade=false)
    {
        if(ReducedMotion)seconds=fade?seconds*.35f:0;
        return seconds<=0?1:Mathf.Clamp01((Now-t0)/seconds);
    }
    public static float EaseOut(float t){t=1-Mathf.Clamp01(t);return 1-t*t*t;}
    // A focus mark that travels between rows instead of jumping (70-110 ms).
    public struct Glide
    {
        Rect from,to;float at;bool set;
        public Rect To(Rect target)
        {
            if(!set || ReducedMotion){from=to=target;set=true;at=-9;return target;}
            if(target!=to){from=Current;to=target;at=Now;}
            return Current;
        }
        Rect Current{get{float k=EaseOut(Go(at,FocusTime));return new Rect(Mathf.Lerp(from.x,to.x,k),Mathf.Lerp(from.y,to.y,k),Mathf.Lerp(from.width,to.width,k),Mathf.Lerp(from.height,to.height,k));}}
        public void Reset(){set=false;}
    }

    // ---- scale ------------------------------------------------------------------------------------------------------
    // One unit is one pixel of the 1920 x 1080 reference canvas, grown by the player's text size and held back so that a
    // layout `needs` units wide still fits the screen (large text on a narrow window reflows instead of clipping).
    public static float Unit(float screenW,float screenH,float needs=0)
    {
        float u=screenH/1080f*GameSettings.Scale;
        if(needs>0)u=Mathf.Min(u,screenW/needs);
        return Mathf.Max(.5f,u);
    }
    public static Rect Snap(Rect r)=>new(Mathf.Round(r.x),Mathf.Round(r.y),Mathf.Round(r.width),Mathf.Round(r.height));

    // ---- backends -----------------------------------------------------------------------------------------------------
    static bool offscreen;
    // Every colour drawn is multiplied by this (a surface fading in or out); Dry measures a layout without drawing or
    // clicking; Passive draws but answers no click (a surface on its way out).
    public static float Alpha=1;
    public static bool Dry,Passive;
    static Matrix4x4 matrix=Matrix4x4.identity;
    static Material flat,inked;
    public static bool Offscreen=>offscreen;
    public static void Begin(RenderTexture target)
    {
        offscreen=true;matrix=Matrix4x4.identity;
        RenderTexture.active=target;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,target.width,target.height,0);
        if(!flat)flat=Blend(new Material(Shader.Find("Hidden/Internal-Colored")));
        if(!inked)inked=Blend(new Material(Shader.Find("Sprites/Default")));
    }
    static Material Blend(Material m)
    {
        m.hideFlags=HideFlags.HideAndDontSave;
        m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_Cull",0);m.SetInt("_ZWrite",0);m.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);
        return m;
    }
    public static void End(){if(!offscreen)return;GL.PopMatrix();offscreen=false;matrix=Matrix4x4.identity;pointer=null;}
    static Color Lin(Color c)=>QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.GammaToLinearSpace(c.r),Mathf.GammaToLinearSpace(c.g),Mathf.GammaToLinearSpace(c.b),c.a):c;
    static void Corner(float x,float y){var p=matrix.MultiplyPoint3x4(new Vector3(x,y,0));GL.Vertex3(p.x,p.y,0);}
    public static Matrix4x4 Matrix{get=>offscreen?matrix:GUI.matrix;set{if(offscreen)matrix=value;else GUI.matrix=value;}}
    // Unity's own calls turn about the pivot as if the page were not itself scaled: on a scaled page (the skill page, a small
    // window) the painted marks slid away from what they mark. Here the turn comes first and the page's scale after it.
    static void About(Vector2 pivot,Quaternion turn,Vector3 size)
    {
        var page=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;Vector3 at=GUIUtility.GUIToScreenPoint(pivot);
        GUI.matrix=page*Matrix4x4.TRS(at,turn,size)*Matrix4x4.TRS(-at,Quaternion.identity,Vector3.one);
    }
    public static void Rotate(float degrees,Vector2 pivot)
    {
        if(!offscreen){About(pivot,Quaternion.Euler(0,0,degrees),Vector3.one);return;}
        matrix=matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.TRS(-pivot,Quaternion.identity,Vector3.one);
    }
    public static void Scale(float by,Vector2 pivot)
    {
        if(!offscreen){About(pivot,Quaternion.identity,new Vector3(by,by,1));return;}
        matrix=matrix*Matrix4x4.TRS(pivot,Quaternion.identity,Vector3.one)*Matrix4x4.Scale(new Vector3(by,by,1))*Matrix4x4.TRS(-pivot,Quaternion.identity,Vector3.one);
    }

    // A picture that shows nothing (every pixel clear) is no picture: the caller draws the unknown mark and the name instead.
    static readonly Dictionary<Texture,bool> blanks=new();
    public static bool Blank(Texture t)
    {
        if(!t)return true;
        if(blanks.TryGetValue(t,out bool b))return b;
        if(t is Texture2D flat && flat.isReadable)
        {
            try{var px=flat.GetPixels32();b=true;for(int i=0;i<px.Length;i+=3)if(px[i].a>10){b=false;break;}}
            catch(System.Exception){b=false;}
        }
        return blanks[t]=b;
    }
    public static Texture Picture(ItemDefinition def)=>def && !Blank(def.icon)?def.icon:null;
    // ---- marks ----------------------------------------------------------------------------------------------------------
    static readonly Dictionary<string,Texture2D> marks=new();
    public static int MissingMarks {get;private set;}
    public static Texture2D Mark(string name)
    {
        if(marks.TryGetValue(name,out var t) && t)return t;
        t=Resources.Load<Texture2D>("UI/Guild/"+name);
        if(!t){MissingMarks++;Debug.LogWarning("UiGuild: no mark named "+name);t=Texture2D.whiteTexture;}
        return marks[name]=t;
    }
    public static void Fill(Rect r,Color c)=>Draw(r,Texture2D.whiteTexture,new Rect(0,0,1,1),c);
    public static void Draw(Rect r,string mark,Color c,bool flipX=false,bool flipY=false)=>
        Draw(r,Mark(mark),new Rect(flipX?1:0,flipY?1:0,flipX?-1:1,flipY?-1:1),c);
    public static void Draw(Rect r,Texture tex,Rect uv,Color c)
    {
        c.a*=Alpha;
        if(Dry || c.a<=0 || r.width<=0 || r.height<=0 || !tex)return;
        if(!offscreen)
        {
            if(Event.current==null || Event.current.type!=EventType.Repaint)return;
            var old=GUI.color;GUI.color=c;
            GUI.DrawTextureWithTexCoords(r,tex,uv,true);
            GUI.color=old;
            return;
        }
        if(tex==Texture2D.whiteTexture)
        {
            flat.SetPass(0);
            GL.Begin(GL.QUADS);GL.Color(Lin(c));
            Corner(r.x,r.y);Corner(r.xMax,r.y);Corner(r.xMax,r.yMax);Corner(r.x,r.yMax);
            GL.End();
            return;
        }
        inked.mainTexture=tex;inked.SetPass(0);
        GL.Begin(GL.QUADS);GL.Color(Lin(c));
        // IMGUI's texture coordinates have v up; the page has y down.
        GL.TexCoord2(uv.x,uv.yMax);Corner(r.x,r.y);
        GL.TexCoord2(uv.xMax,uv.yMax);Corner(r.xMax,r.y);
        GL.TexCoord2(uv.xMax,uv.y);Corner(r.xMax,r.yMax);
        GL.TexCoord2(uv.x,uv.y);Corner(r.x,r.yMax);
        GL.End();
    }
    // A nine-slice: `cut` is the corner's size in the texture (pixels), `corner` its size on screen. The decorative mask
    // scales by its stable centre; the corners are never stretched.
    public static void Sliced(Rect r,string mark,float cut,float corner,Color c)
    {
        var t=Mark(mark);
        r=Snap(r);corner=Mathf.Round(Mathf.Min(corner,Mathf.Min(r.width,r.height)*.5f));
        float u=cut/t.width,v=cut/t.height;
        float[] xs={r.x,r.x+corner,r.xMax-corner,r.xMax},us={0,u,1-u,1};
        float[] ys={r.y,r.y+corner,r.yMax-corner,r.yMax},vs={1,1-v,v,0};
        for(int j=0;j<3;j++)
            for(int i=0;i<3;i++)
                Draw(new Rect(xs[i],ys[j],xs[i+1]-xs[i],ys[j+1]-ys[j]),t,new Rect(us[i],vs[j+1],us[i+1]-us[i],vs[j]-vs[j+1]),c);
    }
    // A three-slice stroke: painted ends keep their shape, the flat centre takes the length.
    public static void Stroke(Rect r,string mark,float capLeft,float capRight,Color c)
    {
        var t=Mark(mark);
        float k=r.height/t.height,l=Mathf.Round(capLeft*k),rr=Mathf.Round(capRight*k);
        if(l+rr>r.width){float f=r.width/(l+rr);l*=f;rr*=f;}
        float ul=capLeft/t.width,ur=capRight/t.width;
        Draw(new Rect(r.x,r.y,l,r.height),t,new Rect(0,0,ul,1),c);
        // The centre laps a pixel over each cap: under a tilt the three quads would otherwise show a hairline between them.
        Draw(new Rect(r.x+l-1,r.y,r.width-l-rr+2,r.height),t,new Rect(ul,0,1-ul-ur,1),c);
        Draw(new Rect(r.xMax-rr,r.y,rr,r.height),t,new Rect(1-ur,0,ur,1),c);
    }

    // ---- lettering ------------------------------------------------------------------------------------------------------
    // The project carries no serif of its own (only TextMesh Pro's sample faces). Until a licensed face is added (DECISIONS.md)
    // the lettering asks the system for a sturdy book face with lining figures, in order; Unity falls back to its default.
    static readonly string[] Faces={"Palatino Linotype","Book Antiqua","Georgia","Times New Roman"};
    static Font face;
    public static Font Face{get{if(!face){face=Font.CreateDynamicFontFromOSFont(Faces,32);face.hideFlags=HideFlags.HideAndDontSave;}return face;}}
    static readonly Dictionary<int,GUIStyle> styles=new();
    static GUIStyle Style(int size,bool bold)
    {
        int k=size*2+(bold?1:0);
        if(!styles.TryGetValue(k,out var s) || s.font!=Face)
            styles[k]=s=new GUIStyle{font=Face,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=TextAnchor.UpperLeft,wordWrap=false,clipping=TextClipping.Overflow,richText=false};
        return s;
    }
    public static float Width(string text,float size,bool bold=false)
    {
        if(string.IsNullOrEmpty(text))return 0;
        int px=Mathf.Max(6,Mathf.RoundToInt(size));var st=bold?FontStyle.Bold:FontStyle.Normal;
        Face.RequestCharactersInTexture(text,px,st);
        float sum=0;foreach(char ch in text)if(Face.GetCharacterInfo(ch,out var ci,px,st))sum+=ci.advance;
        return sum;
    }
    public static float LineHeight(float size)=>Mathf.Round(size*1.24f);
    static readonly List<string> broken=new();
    // The lines a text takes in a column (its own line breaks kept, words wrapped). Shared by both backends, so a layout
    // measured in a trial is the layout the player sees.
    public static List<string> Lines(string text,float size,bool bold,float width,int most=99)
    {
        broken.Clear();
        if(string.IsNullOrEmpty(text))return broken;
        foreach(var part in text.Split('\n'))
        {
            string line="";
            foreach(var word in part.Split(' '))
            {
                string tried=line.Length==0?word:line+" "+word;
                if(line.Length>0 && Width(tried,size,bold)>width){broken.Add(line);line=word;}else line=tried;
            }
            broken.Add(line);
        }
        if(broken.Count>most)
        {
            broken.RemoveRange(most,broken.Count-most);
            broken[most-1]=Fit(broken[most-1]+" ...",size,bold,width);
        }
        return broken;
    }
    // A single line cut to a width, ending in an ellipsis when it had to be cut.
    public static string Fit(string text,float size,bool bold,float width)
    {
        if(string.IsNullOrEmpty(text) || Width(text,size,bold)<=width)return text??"";
        const string dots="...";
        bool had=text.EndsWith(" "+dots);if(had)text=text.Substring(0,text.Length-4);
        int n=text.Length;
        while(n>1 && Width(text.Substring(0,n).TrimEnd()+dots,size,bold)>width)n--;
        return text.Substring(0,n).TrimEnd()+dots;
    }
    // One line. Anchor: -1 left, 0 centred, 1 right, about x. Returns the width drawn.
    public static float Text(float x,float y,string text,float size,Color c,bool bold=false,int anchor=-1)
    {
        if(string.IsNullOrEmpty(text))return 0;
        c.a*=Alpha;
        if(Dry || c.a<=0)return Width(text,Mathf.Max(6,Mathf.RoundToInt(size)),bold);
        int px=Mathf.Max(6,Mathf.RoundToInt(size));
        float w=Width(text,px,bold);
        x=Mathf.Round(anchor<0?x:anchor==0?x-w*.5f:x-w);y=Mathf.Round(y);
        if(!offscreen)
        {
            if(Event.current==null || Event.current.type!=EventType.Repaint)return w;
            // In the player a label's colour is linearised on its way to a frame that is not re-encoded (reds go blood red, bone
            // goes yellow); textures tinted through GUI.color are not. Said in gamma here so it arrives as the swatch.
            var s=Style(px,bold);s.normal.textColor=QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.LinearToGammaSpace(c.r),Mathf.LinearToGammaSpace(c.g),Mathf.LinearToGammaSpace(c.b),c.a):c;
            // An IMGUI label sits about a seventh of its size higher than the same glyphs laid by hand: brought down to match.
            y+=Mathf.Round(px*.15f);
            var old=GUI.color;GUI.color=Color.white;
            GUI.Label(new Rect(x,y,w+4,px*1.4f),text,s);
            GUI.color=old;
            return w;
        }
        var st=bold?FontStyle.Bold:FontStyle.Normal;
        Face.RequestCharactersInTexture(text,px,st);
        float baseline=y+Mathf.Round(px*.98f);
        Face.material.SetPass(0);
        GL.Begin(GL.QUADS);GL.Color(Lin(c));
        foreach(char ch in text)
        {
            if(!Face.GetCharacterInfo(ch,out var ci,px,st))continue;
            float x0=x+ci.minX,x1=x+ci.maxX,y0=baseline-ci.maxY,y1=baseline-ci.minY;
            GL.TexCoord(ci.uvTopLeft);Corner(x0,y0);
            GL.TexCoord(ci.uvTopRight);Corner(x1,y0);
            GL.TexCoord(ci.uvBottomRight);Corner(x1,y1);
            GL.TexCoord(ci.uvBottomLeft);Corner(x0,y1);
            x+=ci.advance;
        }
        GL.End();
        return w;
    }
    // A wrapped block; returns the height it took.
    public static float Block(Rect r,string text,float size,Color c,bool bold=false,int most=99)
    {
        var lines=Lines(text,size,bold,r.width,most);
        float lh=LineHeight(size);
        for(int i=0;i<lines.Count;i++)Text(r.x,r.y+i*lh,lines[i],size,c,bold);
        return lines.Count*lh;
    }
    public static int LineCount(string text,float size,bool bold,float width)=>Lines(text,size,bold,width).Count;
    // Lettering over the open world: a feathered local ink shadow behind it (never a box).
    public static float TextOverWorld(float x,float y,string text,float size,Color c,bool bold=false,int anchor=-1)
    {
        float w=Width(text,size,bold),left=anchor<0?x:anchor==0?x-w*.5f:x-w;
        Sliced(new Rect(left-size*.7f,y-size*.35f,w+size*1.4f,size*1.95f),"shadow",40,size*.9f,A(Ink,.62f));
        return Text(x,y,text,size,c,bold,anchor);
    }

    // ---- pointer --------------------------------------------------------------------------------------------------------
    static Vector2? pointer;
    // A trial or a capture places the pointer where there is no mouse to read.
    public static void StagePointer(Vector2? at){pointer=at;}
    public static bool Staged=>pointer.HasValue;
    public static Vector2 Pointer=>pointer??(Event.current!=null && !offscreen?Event.current.mousePosition:new Vector2(-9999,-9999));
    public static bool Over(Rect r)=>r.Contains(Pointer);
    static int hot;static float hotAt=-9;
    public static bool Held(int id)=>hot==id && id!=0;
    // 0..1: how far a pressed control is squeezed (it springs back when released).
    public static float Squeeze(int id)=>Held(id)?EaseOut(Go(hotAt,PressTime)):0;
    // A press that began and ended on the same control: one click, one result. The first frame of the press already
    // shows (Held); the command runs on release, so the click that closes a menu cannot also swing the weapon.
    public static bool Click(int id,Rect r)
    {
        var e=Event.current;
        if(offscreen || e==null || Dry || Passive)return false;
        if(e.type==EventType.MouseDown && e.button==0 && r.Contains(Pointer)){hot=id;hotAt=Now;e.Use();return false;}
        if(e.rawType==EventType.MouseUp && e.button==0 && hot==id)
        {
            hot=0;
            if(r.Contains(Pointer)){e.Use();return true;}
        }
        return false;
    }
    // Called once at the end of a surface's pass: a release anywhere lets go of whatever was pressed.
    public static void Release(){var e=Event.current;if(e!=null && e.rawType==EventType.MouseUp)hot=0;}
}
