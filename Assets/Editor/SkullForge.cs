using System.IO;
using UnityEditor;
using UnityEngine;

// Section 23: the execution skull, authored procedurally because no image-generation tool was available to this pass.
// Original DUNGEON emblem: an angular bone-white skull with fierce slanted sockets, a fracture through the crown, a split
// jaw, a heavy black outline for bright backgrounds, and a broken crimson ink-brush circle with asymmetric slashes.
// Writes the 1024 x 1024 transparent master and its two separable layers, imports them as Sprites, and writes a review
// sheet of the imported (compressed, mipmapped) texture at 32/48/64/96 px on dark and bright backgrounds.
//   -executeMethod SkullForge.Run       prints "SKULL results N checks, M failures"
public static class SkullForge
{
    public const string Folder="Assets/Resources/Art/UI";
    public const string Master=Folder+"/ExecutionSkull.png", Bone=Folder+"/ExecutionSkullBone.png", Ink=Folder+"/ExecutionSkullInk.png";
    const int N=1024;
    static int count,errors;
    static void Ok(bool c,string what){count++;if(!c)errors++;Debug.Log((c?"SKULL PASS ":"SKULL FAIL ")+what);}

    static readonly Vector2[] cranium={new(282,430),new(298,318),new(362,212),new(468,162),new(566,166),new(670,212),new(730,318),new(746,432),new(716,560),new(652,614),new(372,614),new(308,560)};
    static readonly Vector2[] jaw={new(386,602),new(638,602),new(620,742),new(560,794),new(464,794),new(404,742)};
    static readonly Vector2[] eyeL={new(334,428),new(474,470),new(492,522),new(442,558),new(358,534),new(326,476)};
    static readonly Vector2[] eyeR={new(690,424),new(552,466),new(536,524),new(588,560),new(668,530),new(698,474)};
    static readonly Vector2[] nose={new(512,520),new(544,590),new(512,576),new(480,590)};
    static readonly Vector2[] crack={new(552,166),new(532,238),new(568,298),new(542,362),new(574,420),new(556,468)};

    [MenuItem("Dungeon/Forge execution skull")]
    public static void Run()
    {
        count=errors=0;
        Directory.CreateDirectory(Folder);
        var bone=new Color[N*N];var ink=new Color[N*N];var all=new Color[N*N];
        for(int y=0;y<N;y++)for(int x=0;x<N;x++)
        {
            // 2 x 2 supersampling on top of the analytic edges.
            Color b=Color.clear,k=Color.clear;
            for(int s=0;s<4;s++)
            {
                var p=new Vector2(x+.25f+.5f*(s&1),y+.25f+.5f*(s>>1));
                b+=BoneAt(p);k+=InkAt(p);
            }
            b/=4;k/=4;
            int i=(N-1-y)*N+x;   // texture rows go bottom-up; authored coordinates are top-down
            bone[i]=b;ink[i]=k;all[i]=Over(b,k);
        }
        Save(Master,all);Save(Bone,bone);Save(Ink,ink);
        AssetDatabase.Refresh();
        foreach(var path in new[]{Master,Bone,Ink})Import(path);
        AssetDatabase.Refresh();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Master);
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Master);
        Ok(sprite && tex && tex.width==N && tex.height==N,"master imported as a 1024 x 1024 Sprite");
        Ok(AssetDatabase.LoadAssetAtPath<Sprite>(Bone) && AssetDatabase.LoadAssetAtPath<Sprite>(Ink),"bone and crimson ink layers imported separately");
        // Transparent margins and a solid core.
        Ok(all[0].a==0 && all[N*N-1].a==0 && all[N/2*N+N/2].a>.99f,"corners transparent, centre opaque");
        int edge=0;for(int x=0;x<N;x++){if(all[x].a>0)edge++;if(all[(N-1)*N+x].a>0)edge++;if(all[x*N].a>0)edge++;if(all[x*N+N-1].a>0)edge++;}
        Ok(edge==0,"nothing touches the border: generous transparent margin");
        Sheet(tex);
        Debug.Log($"SKULL results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
    static void Save(string path,Color[] px)
    {
        var t=new Texture2D(N,N,TextureFormat.RGBA32,false);
        t.SetPixels(px);t.Apply();
        File.WriteAllBytes(path,t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }
    static void Import(string path)
    {
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        if(!ti)return;
        ti.textureType=TextureImporterType.Sprite;
        ti.spriteImportMode=SpriteImportMode.Single;
        ti.alphaIsTransparency=true;
        ti.mipmapEnabled=true;
        ti.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
        ti.wrapMode=TextureWrapMode.Clamp;
        ti.filterMode=FilterMode.Trilinear;
        ti.maxTextureSize=1024;
        ti.textureCompression=TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }
    static Color Over(Color top,Color under)
    {
        float a=top.a+under.a*(1-top.a);
        if(a<=0)return Color.clear;
        var c=(top*top.a+under*under.a*(1-top.a))/a;c.a=a;return c;
    }
    // --- The skull -----------------------------------------------------------------
    static float Cov(float d)=>Mathf.Clamp01(.5f-d);   // signed distance in pixels -> coverage
    static Color BoneAt(Vector2 p)
    {
        float body=Mathf.Min(Poly(p,cranium),Poly(p,jaw));
        float outline=Cov(body-30);
        if(outline<=0)return Color.clear;
        var ink=new Color(.035f,.03f,.03f,1);
        float inside=Cov(body);
        // Bone planes: the struck side (left of the fracture line) a shade darker; a cheek plane under the sockets.
        bool shade=(p.x-520)<-(p.y-470)*.18f;
        var boneCol=shade?new Color(.80f,.76f,.68f):new Color(.95f,.92f,.85f);
        float holes=Mathf.Min(Mathf.Min(Poly(p,eyeL),Poly(p,eyeR)),Poly(p,nose));
        holes=Mathf.Min(holes,Line(p,crack,9,4));
        // The jaw is split from the crown, and the teeth are cut as tapered slots.
        holes=Mathf.Min(holes,Box(p,new Vector2(512,610),new Vector2(140,7)));
        for(int t=0;t<5;t++)
        {
            float cx=448+t*32;
            holes=Mathf.Min(holes,Seg(p,new Vector2(cx,652),new Vector2(cx+(t-2)*3,736))-Mathf.Lerp(6,3,Mathf.Clamp01((p.y-652)/84)));
        }
        float bone=inside*(1-Cov(holes));
        var c=Color.Lerp(ink,boneCol,bone);
        c.a=Mathf.Max(outline,bone);
        return c;
    }
    // --- The crimson ink -------------------------------------------------------------
    static Color InkAt(Vector2 p)
    {
        var c=new Vector2(512,492);
        var d=p-c;
        float r=d.magnitude,ang=Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg;   // degrees, counter-clockwise from +x
        float a=0;
        // Broken circle: two gaps, tapered ends, thickness that swells like a loaded brush, dry-brush distress at the edges.
        float thick=Mathf.Lerp(26,58,Fbm(ang*.035f,3.1f));
        thick*=Taper(ang,28,66)*Taper(ang,196,224);
        float ring=Mathf.Abs(r-428)-thick*.5f;
        float dry=(Fbm(ang*.9f,r*.05f)-.5f)*14;
        if(thick>1)a=Mathf.Max(a,Cov(ring+dry)*(Fbm(ang*2.3f,7.7f)>.18f?1:.55f));
        // Asymmetric slashes: one long stroke across the lower left, one short flick at the upper right, and splatter.
        a=Mathf.Max(a,Cov(Stroke(p,new Vector2(170,800),new Vector2(452,676),34)));
        a=Mathf.Max(a,Cov(Stroke(p,new Vector2(742,226),new Vector2(868,150),20)));
        a=Mathf.Max(a,Cov((p-new Vector2(138,836)).magnitude-11));
        a=Mathf.Max(a,Cov((p-new Vector2(116,808)).magnitude-6));
        a=Mathf.Max(a,Cov((p-new Vector2(892,132)).magnitude-8));
        a=Mathf.Max(a,Cov((p-new Vector2(906,170)).magnitude-4));
        if(a<=0)return Color.clear;
        var col=Color.Lerp(new Color(.62f,.04f,.07f),new Color(.86f,.11f,.13f),Fbm(p.x*.01f,p.y*.01f));
        col.a=a;
        return col;
    }
    // 0 inside the gap [from,to] (degrees, -180..180), rising to 1 over 22 degrees outside it.
    static float Taper(float ang,float from,float to)
    {
        ang=Mathf.Repeat(ang,360);
        float dist=ang<from?from-ang:ang>to?ang-to:0;
        dist=Mathf.Min(dist,360-Mathf.Max(Mathf.Abs(ang-from),Mathf.Abs(ang-to)));
        return Mathf.SmoothStep(0,1,dist/22);
    }
    // A tapered brush stroke: full width in the first third, thinning to a point.
    static float Stroke(Vector2 p,Vector2 a,Vector2 b,float width)
    {
        var ab=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);
        float w=width*(t<.3f?Mathf.Lerp(.55f,1,t/.3f):Mathf.Lerp(1,0,(t-.3f)/.7f));
        float rough=(Fbm(t*9,p.y*.02f)-.5f)*8;
        return (p-(a+ab*t)).magnitude-w*.5f+rough;
    }
    // --- Distance helpers --------------------------------------------------------------
    static float Seg(Vector2 p,Vector2 a,Vector2 b){var ab=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);return (p-(a+ab*t)).magnitude;}
    static float Line(Vector2 p,Vector2[] pts,float w0,float w1)
    {
        float best=float.MaxValue;
        for(int i=0;i+1<pts.Length;i++)
        {
            float w=Mathf.Lerp(w0,w1,(i+.5f)/(pts.Length-1));
            best=Mathf.Min(best,Seg(p,pts[i],pts[i+1])-w*.5f);
        }
        return best;
    }
    static float Box(Vector2 p,Vector2 c,Vector2 half){var d=new Vector2(Mathf.Abs(p.x-c.x)-half.x,Mathf.Abs(p.y-c.y)-half.y);return new Vector2(Mathf.Max(d.x,0),Mathf.Max(d.y,0)).magnitude+Mathf.Min(Mathf.Max(d.x,d.y),0);}
    static float Poly(Vector2 p,Vector2[] v)
    {
        float d=float.MaxValue;bool inside=false;
        for(int i=0,j=v.Length-1;i<v.Length;j=i++)
        {
            d=Mathf.Min(d,Seg(p,v[j],v[i]));
            if((v[i].y>p.y)!=(v[j].y>p.y) && p.x<(v[j].x-v[i].x)*(p.y-v[i].y)/(v[j].y-v[i].y)+v[i].x)inside=!inside;
        }
        return inside?-d:d;
    }
    static float Fbm(float x,float y)=>.6f*Mathf.PerlinNoise(x+13.1f,y+7.3f)+.3f*Mathf.PerlinNoise(x*2.1f+3.7f,y*2.1f+1.9f)+.1f*Mathf.PerlinNoise(x*4.3f,y*4.3f);

    // --- Review sheet ------------------------------------------------------------------
    // The imported texture, sampled by the GPU through its mip chain at each size, over dark and bright grounds.
    static void Sheet(Texture2D tex)
    {
        if(!tex)return;
        int[] sizes={32,48,64,96};
        Color[] grounds={new(.06f,.055f,.05f),new(.91f,.9f,.86f),new(.33f,.22f,.12f)};   // dark stone, bright plaster, torchlit wood
        int cell=112,w=cell*sizes.Length,h=cell*grounds.Length;
        var sheet=new Texture2D(w,h,TextureFormat.RGBA32,false);
        for(int g=0;g<grounds.Length;g++)
            for(int s=0;s<sizes.Length;s++)
            {
                int n=sizes[s];
                var rt=RenderTexture.GetTemporary(n,n,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var prev=RenderTexture.active;
                Graphics.Blit(tex,rt);
                RenderTexture.active=rt;
                var small=new Texture2D(n,n,TextureFormat.RGBA32,false);
                small.ReadPixels(new Rect(0,0,n,n),0,0);small.Apply();
                RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
                for(int y=0;y<cell;y++)for(int x=0;x<cell;x++)
                {
                    var bg=grounds[g];
                    int sx=x-(cell-n)/2,sy=y-(cell-n)/2;
                    if(sx>=0 && sy>=0 && sx<n && sy<n){var c=small.GetPixel(sx,sy);bg=Color.Lerp(bg,new Color(c.r,c.g,c.b),c.a);}
                    sheet.SetPixel(s*cell+x,(grounds.Length-1-g)*cell+y,bg);
                }
                Object.DestroyImmediate(small);
            }
        sheet.Apply();
        Directory.CreateDirectory("Art/Super/Executions");
        File.WriteAllBytes("Art/Super/Executions/skull_sizes.png",sheet.EncodeToPNG());
        // The same sheet enlarged three times (nearest), so the small sizes can be inspected pixel by pixel.
        var big=new Texture2D(w*3,h*3,TextureFormat.RGBA32,false);
        for(int y=0;y<h*3;y++)for(int x=0;x<w*3;x++)big.SetPixel(x,y,sheet.GetPixel(x/3,y/3));
        big.Apply();
        File.WriteAllBytes("Art/Super/Executions/skull_sizes_x3.png",big.EncodeToPNG());
        Object.DestroyImmediate(sheet);Object.DestroyImmediate(big);
        Ok(File.Exists("Art/Super/Executions/skull_sizes.png"),"review sheet written (32/48/64/96 px on dark, bright and torchlit grounds)");
    }
}
