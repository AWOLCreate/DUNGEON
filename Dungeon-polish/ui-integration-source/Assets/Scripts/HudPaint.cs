using System.Collections.Generic;
using UnityEngine;

// The few drawing calls the ability bar needs, with two backends: the game's IMGUI pass, and a render texture (GL
// quads and the dynamic font) so the same bar code can be painted to an image where there is no screen to draw on.
public static class HudPaint
{
    public struct Ink { public int size; public bool bold, wrap; public TextAnchor anchor; public Color color; }
    static bool offscreen;
    static Matrix4x4 matrix=Matrix4x4.identity;
    static Material flat;
    static Font font;
    static readonly Dictionary<long,GUIStyle> styles=new();

    public static bool Offscreen=>offscreen;
    // Paint into a render texture, in pixels with the origin at the top left as IMGUI has it.
    public static void Begin(RenderTexture target)
    {
        offscreen=true;matrix=Matrix4x4.identity;
        RenderTexture.active=target;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,target.width,target.height,0);
        if(!flat){flat=new Material(Shader.Find("Hidden/Internal-Colored")){hideFlags=HideFlags.HideAndDontSave};
            flat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);flat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            flat.SetInt("_Cull",0);flat.SetInt("_ZWrite",0);flat.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);}
        if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
    public static void End(){if(!offscreen)return;GL.PopMatrix();offscreen=false;matrix=Matrix4x4.identity;}
    // How many lines a text takes in a column this wide, with the off-screen font (its own line breaks kept, words wrapped
    // as Label wraps them), and how wide its longest word-wrapped line is. For trials that check a layout holds its text.
    public static int Lines(string text,Ink ink,float width)=>Measure(text,ink,width).lines;
    public static (int lines,float widest) Measure(string text,Ink ink,float width)
    {
        if(string.IsNullOrEmpty(text))return (0,0);
        if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var style=ink.bold?FontStyle.Bold:FontStyle.Normal;
        font.RequestCharactersInTexture(text,ink.size,style);
        float Width(string w){float sum=0;foreach(char ch in w)if(font.GetCharacterInfo(ch,out var ci,ink.size,style))sum+=ci.advance;return sum;}
        int n=0;float widest=0;
        foreach(var part in text.Split('\n'))
        {
            string line="";
            foreach(var word in part.Split(' '))
            {
                string tried=line.Length==0?word:line+" "+word;
                if(ink.wrap && line.Length>0 && Width(tried)>width-4){n++;widest=Mathf.Max(widest,Width(line));line=word;}else line=tried;
            }
            n++;widest=Mathf.Max(widest,Width(line));
        }
        return (n,widest);
    }

    public static Matrix4x4 Matrix{get=>offscreen?matrix:GUI.matrix;set{if(offscreen)matrix=value;else GUI.matrix=value;}}
    public static void Scale(float by,Vector2 pivot)
    {
        if(!offscreen){GUIUtility.ScaleAroundPivot(Vector2.one*by,pivot);return;}
        matrix=matrix*Matrix4x4.TRS(pivot,Quaternion.identity,Vector3.one)*Matrix4x4.Scale(new Vector3(by,by,1))*Matrix4x4.TRS(-pivot,Quaternion.identity,Vector3.one);
    }
    public static void Rotate(float degrees,Vector2 pivot)
    {
        if(!offscreen){GUIUtility.RotateAroundPivot(degrees,pivot);return;}
        matrix=matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.TRS(-pivot,Quaternion.identity,Vector3.one);
    }

    public static void Box(Rect r,Color c)
    {
        if(!offscreen){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);return;}
        flat.SetPass(0);
        GL.Begin(GL.QUADS);GL.Color(Lin(c));
        Corner(r.x,r.y);Corner(r.xMax,r.y);Corner(r.xMax,r.yMax);Corner(r.x,r.yMax);
        GL.End();
    }
    static void Corner(float x,float y){var p=matrix.MultiplyPoint3x4(new Vector3(x,y,0));GL.Vertex3(p.x,p.y,0);}

    public static void Label(Rect r,string text,Ink ink)
    {
        if(string.IsNullOrEmpty(text))return;
        if(!offscreen)
        {
            long k=ink.size|(ink.bold?1L<<8:0)|(ink.wrap?1L<<9:0)|((long)ink.anchor<<10)|(Color32Bits(ink.color)<<16);
            if(!styles.TryGetValue(k,out var s))
                styles[k]=s=new GUIStyle(GUI.skin.label){fontSize=ink.size,fontStyle=ink.bold?FontStyle.Bold:FontStyle.Normal,alignment=ink.anchor,wordWrap=ink.wrap,normal={textColor=ink.color}};
            GUI.color=Color.white;
            GUI.Label(r,text,s);
            return;
        }
        var style=ink.bold?FontStyle.Bold:FontStyle.Normal;
        font.RequestCharactersInTexture(text,ink.size,style);
        float Width(string w){float sum=0;foreach(char ch in w)if(font.GetCharacterInfo(ch,out var ci,ink.size,style))sum+=ci.advance;return sum;}
        var lines=new List<string>();
        if(ink.wrap)
        {
            string line="";
            foreach(var word in text.Split(' '))
            {
                string tried=line.Length==0?word:line+" "+word;
                if(line.Length>0 && Width(tried)>r.width-4){lines.Add(line);line=word;}else line=tried;
            }
            lines.Add(line);
        }
        else lines.Add(text);
        float lineHeight=ink.size*1.18f,total=lines.Count*lineHeight;
        bool low=ink.anchor==TextAnchor.LowerCenter || ink.anchor==TextAnchor.LowerLeft,mid=ink.anchor==TextAnchor.MiddleCenter || ink.anchor==TextAnchor.MiddleLeft;
        bool centre=ink.anchor==TextAnchor.LowerCenter || ink.anchor==TextAnchor.MiddleCenter || ink.anchor==TextAnchor.UpperCenter;
        float top=low?r.yMax-total-2:mid?r.center.y-total*.5f:r.y+2;
        font.material.SetPass(0);
        GL.Begin(GL.QUADS);GL.Color(Lin(ink.color));
        for(int n=0;n<lines.Count;n++)
        {
            float x=centre?r.center.x-Width(lines[n])*.5f:r.x+3;
            float baseline=top+n*lineHeight+ink.size;
            foreach(char ch in lines[n])
            {
                if(!font.GetCharacterInfo(ch,out var ci,ink.size,style))continue;
                // Glyph metrics are y-up from the baseline; the page is y-down.
                float x0=x+ci.minX,x1=x+ci.maxX,y0=baseline-ci.maxY,y1=baseline-ci.minY;
                GL.TexCoord(ci.uvTopLeft);Corner(x0,y0);
                GL.TexCoord(ci.uvTopRight);Corner(x1,y0);
                GL.TexCoord(ci.uvBottomRight);Corner(x1,y1);
                GL.TexCoord(ci.uvBottomLeft);Corner(x0,y1);
                x+=ci.advance;
            }
        }
        GL.End();
    }
    // IMGUI colours are sRGB; a render texture in a linear project wants them linear.
    static Color Lin(Color c)=>QualitySettings.activeColorSpace==ColorSpace.Linear?new Color(Mathf.GammaToLinearSpace(c.r),Mathf.GammaToLinearSpace(c.g),Mathf.GammaToLinearSpace(c.b),c.a):c;
    static long Color32Bits(Color c){Color32 q=c;return q.r|(q.g<<8)|(q.b<<16)|((long)q.a<<24);}
}
