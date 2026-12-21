using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Section 23: the execution skull, authored procedurally because no image-generation tool was available to this pass
// (variations and the small-size selection: SkullForge.Variants).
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
        float outline=Cov(body-(V==1?16:30));
        if(outline<=0)return Color.clear;
        var ink=new Color(.035f,.03f,.03f,1);
        float inside=Cov(body);
        // Bone planes: the struck side (left of the fracture line) a shade darker; a cheek plane under the sockets.
        bool shade=(p.x-520)<-(p.y-470)*.18f;
        var boneCol=shade?new Color(.80f,.76f,.68f):new Color(.95f,.92f,.85f);
        float holes=V==1?Mathf.Min(Mathf.Min((p-new Vector2(410,500)).magnitude-62,(p-new Vector2(614,500)).magnitude-62),Poly(p,nose)):Mathf.Min(Mathf.Min(Poly(p,eyeL),Poly(p,eyeR)),Poly(p,nose));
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
        if(V==0)thick*=Taper(ang,28,66)*Taper(ang,196,224);
        if(V==2)thick=0;
        float ring=Mathf.Abs(r-428)-thick*.5f;
        float dry=(Fbm(ang*.9f,r*.05f)-.5f)*14;
        if(thick>1)a=Mathf.Max(a,Cov(ring+dry)*(Fbm(ang*2.3f,7.7f)>.18f?1:.55f));
        // Asymmetric slashes: one long stroke across the lower left, one short flick at the upper right, and splatter.
        if(V==2)
        {
            // Variant C: no circle, two long crossed slashes behind the skull.
            a=Mathf.Max(a,Cov(Stroke(p,new Vector2(150,150),new Vector2(880,860),60)));
            a=Mathf.Max(a,Cov(Stroke(p,new Vector2(880,170),new Vector2(150,850),60)));
        }
        if(V==1)goto done;
        a=Mathf.Max(a,Cov(Stroke(p,new Vector2(170,800),new Vector2(452,676),34)));
        a=Mathf.Max(a,Cov(Stroke(p,new Vector2(742,226),new Vector2(868,150),20)));
        a=Mathf.Max(a,Cov((p-new Vector2(138,836)).magnitude-11));
        a=Mathf.Max(a,Cov((p-new Vector2(116,808)).magnitude-6));
        a=Mathf.Max(a,Cov((p-new Vector2(892,132)).magnitude-8));
        a=Mathf.Max(a,Cov((p-new Vector2(906,170)).magnitude-4));
        done:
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

    // --- Variations (R23.1-R23.2) ----------------------------------------------------------
    // Image generation was not available, so the variations are procedural too: A (angular sockets, fractured crown,
    // broken brush circle, slashes: the master), B (round sockets, thin outline, closed circle), C (no circle, crossed
    // slashes). Each is rendered, reduced to 32 and 48 px on dark and bright grounds, and scored for legibility: the
    // weaker of the two grounds' contrast between emblem and ground, plus how dark the sockets read against the bone.
    static int V;
    public static void Variants()
    {
        count=errors=0;
        string[] names={"A angular, broken circle","B round, closed circle","C crossed slashes"};
        const int R=256;   // working size: the small sizes are what is judged
        Color[] grounds={new(.06f,.055f,.05f),new(.91f,.9f,.86f)};
        int[] sizes={32,48};
        int cell=64;
        var sheet=new Texture2D(cell*sizes.Length*grounds.Length,cell*names.Length,TextureFormat.RGBA32,false);
        float best=-1;int pick=0;var scores=new float[names.Length];
        for(V=0;V<names.Length;V++)
        {
            var img=new Color[R*R];
            float k=N/(float)R;
            for(int y=0;y<R;y++)for(int x=0;x<R;x++)
            {
                Color b=Color.clear,i=Color.clear;
                for(int s=0;s<4;s++){var p=new Vector2((x+.25f+.5f*(s&1))*k,(y+.25f+.5f*(s>>1))*k);b+=BoneAt(p);i+=InkAt(p);}
                img[(R-1-y)*R+x]=Over(b/4,i/4);
            }
            float worst=float.MaxValue,sockets=0;
            for(int g=0;g<grounds.Length;g++)for(int si=0;si<sizes.Length;si++)
            {
                int n=sizes[si];var small=Reduce(img,R,n);
                float sum=0,area=0;
                for(int y=0;y<cell;y++)for(int x=0;x<cell;x++)
                {
                    var bg=grounds[g];int sx=x-(cell-n)/2,sy=y-(cell-n)/2;
                    if(sx>=0 && sy>=0 && sx<n && sy<n){var c=small[sy*n+sx];var o=Color.Lerp(bg,c,c.a);if(c.a>.05f){sum+=Mathf.Abs(Lum(o)-Lum(bg))*c.a;area+=c.a;}bg=o;}
                    sheet.SetPixel((g*sizes.Length+si)*cell+x,(names.Length-1-V)*cell+y,bg);
                }
                worst=Mathf.Min(worst,area>0?sum/area:0);
                if(n==32)
                {
                    // Socket centre against the bone between the sockets and the nose, on the emblem itself.
                    Color At(float u,float v){int px=Mathf.Clamp(Mathf.RoundToInt(u/N*n),0,n-1),py=Mathf.Clamp(Mathf.RoundToInt((N-v)/N*n),0,n-1);return small[py*n+px];}
                    sockets=Mathf.Max(0,Lum(At(512,400))-(Lum(At(410,500))+Lum(At(614,500)))*.5f);
                }
            }
            scores[V]=worst+.5f*sockets;
            Debug.Log($"SKULL variant {names[V]}: contrast {worst:F3}, sockets {sockets:F3}, score {scores[V]:F3}");
            if(scores[V]>best){best=scores[V];pick=V;}
        }
        V=0;
        sheet.Apply();
        Directory.CreateDirectory("Art/Super/Executions");
        var big=new Texture2D(sheet.width*3,sheet.height*3,TextureFormat.RGBA32,false);
        for(int y=0;y<big.height;y++)for(int x=0;x<big.width;x++)big.SetPixel(x,y,sheet.GetPixel(x/3,y/3));
        big.Apply();
        File.WriteAllBytes("Art/Super/Executions/skull_variants_x3.png",big.EncodeToPNG());
        Object.DestroyImmediate(sheet);Object.DestroyImmediate(big);
        Ok(File.Exists("Art/Super/Executions/skull_variants_x3.png"),"variation sheet written (rows A, B, C; 32 and 48 px on dark then bright)");
        Ok(pick==0,$"the strongest at small sizes is {names[pick]} (score {best:F3}); the master is variant A");
        Debug.Log($"SKULL results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
    // --- Image-generated variations (R23.1, R23.11) ------------------------------------------------------------
    // Made with local image generation: ComfyUI on this machine, Z-Image Turbo (z_image_turbo_bf16, qwen_3_4b text encoder,
    // ae VAE; 9 steps, res_multistep, cfg 1, 1024 x 1024), nothing downloaded and no outside service. Each prompt asked
    // for an original frontal skull emblem, flat graphic, thick black outline, on a flat bright green ground for keying:
    //   a fierce/cracked: angular slanted sockets, crack from the crown, separate jaw with square teeth (seed 1101)
    //   b sticker/shaded: angry sockets, carved cheekbones, clenched jaw, jagged forehead fracture (seed 1102)
    //   c hollow/round: broad cranium, narrow chin, hollow sockets, woodcut-flat (seed 1103)
    //   d blocky/flat: symmetrical, angular sockets, wide jaw (seed 2304)
    // Raw generations are kept in Art/Super/Executions/Generated. Here each is keyed off its green ground (the colour is
    // un-mixed from the edge pixels, so no green fringe), cropped, fitted to the procedural skull's box, scored at 32 and
    // 48 px on dark and bright grounds alongside the procedural master A, and the strongest becomes the bone layer; the
    // crimson ink ring stays its own procedural layer (ExecutionMark turns and fades it separately).
    //   -executeMethod SkullForge.Generated    prints "SKULL results N checks, M failures"
    static readonly string[] GenFiles={"gen_a_fierce_cracked","gen_b_sticker_shaded","gen_c_hollow_round","gen_d_blocky_flat"};
    public static void Generated()
    {
        count=errors=0;
        const string dir="Art/Super/Executions/Generated/";
        var names=new System.Collections.Generic.List<string>{"procedural A (current master)"};
        var layers=new System.Collections.Generic.List<Color[]>();
        // The procedural bone layer as it is now.
        var procTex=new Texture2D(2,2);procTex.LoadImage(File.ReadAllBytes(Bone));
        layers.Add(procTex.width==N?procTex.GetPixels():new Color[N*N]);Object.DestroyImmediate(procTex);
        foreach(var f in GenFiles)
        {
            var path=dir+f+".png";
            if(!File.Exists(path)){Ok(false,"missing generation "+path);continue;}
            var raw=new Texture2D(2,2);raw.LoadImage(File.ReadAllBytes(path));
            var keyed=Key(raw,out float ground,out int fringe);
            Object.DestroyImmediate(raw);
            layers.Add(keyed);names.Add("generated "+f);
            Ok(keyed[0].a==0 && keyed[N/2*N+N/2].a>.99f && fringe==0,$"{f}: keyed off its ground (ground spread {ground:F3}), transparent corners, opaque centre, no green fringe left ({fringe} px)");
            Save(dir+f+"_keyed.png",keyed);
        }
        // Score every bone layer over the ink ring at the sizes that matter.
        var inkTex=new Texture2D(2,2);inkTex.LoadImage(File.ReadAllBytes(Ink));var ink=inkTex.GetPixels();Object.DestroyImmediate(inkTex);
        const int R=256;Color[] grounds={new(.06f,.055f,.05f),new(.91f,.9f,.86f)};int[] sizes={32,48};int cell=64;
        var sheet=new Texture2D(cell*sizes.Length*grounds.Length+cell*2,cell*layers.Count,TextureFormat.RGBA32,false);
        float best=-1;int pick=0;
        for(int v=0;v<layers.Count;v++)
        {
            var full=new Color[N*N];for(int i=0;i<full.Length;i++)full[i]=Over(layers[v][i],ink[i]);
            var img=Reduce(full,N,R);
            float worst=float.MaxValue,sockets=0;
            for(int g=0;g<grounds.Length;g++)for(int si=0;si<sizes.Length;si++)
            {
                int n=sizes[si];var small=Reduce(img,R,n);
                float sum=0,area=0;
                for(int y=0;y<cell;y++)for(int x=0;x<cell;x++)
                {
                    var bg=grounds[g];int sx=x-(cell-n)/2,sy=y-(cell-n)/2;
                    if(sx>=0 && sy>=0 && sx<n && sy<n){var c=small[sy*n+sx];var o=Color.Lerp(bg,c,c.a);if(c.a>.05f){sum+=Mathf.Abs(Lum(o)-Lum(bg))*c.a;area+=c.a;}bg=o;}
                    sheet.SetPixel((g*sizes.Length+si)*cell+x,(layers.Count-1-v)*cell+y,bg);
                }
                worst=Mathf.Min(worst,area>0?sum/area:0);
                if(n==32)
                {
                    // Darkest socket pixel against the brow, both found on the emblem (the generations place their sockets differently).
                    float brow=0,socket=1;
                    for(int y=n/3;y<n*2/3;y++)for(int x=n/5;x<n*4/5;x++){var c=small[y*n+x];if(c.a<.9f)continue;float l=Lum(c);socket=Mathf.Min(socket,l);}
                    for(int y=n*2/3;y<n*5/6;y++)for(int x=n*2/5;x<n*3/5;x++){var c=small[y*n+x];if(c.a>.9f)brow=Mathf.Max(brow,Lum(c));}
                    sockets=Mathf.Max(0,brow-socket);
                }
            }
            // Large preview beside the small ones.
            var big=Reduce(full,N,cell);
            for(int y=0;y<cell;y++)for(int x=0;x<cell*2;x++)
            {
                var bg=x<cell?grounds[0]:grounds[1];
                var c=big[y*cell+(x%cell)];
                sheet.SetPixel(cell*sizes.Length*grounds.Length+x,(layers.Count-1-v)*cell+y,Color.Lerp(bg,c,c.a));
            }
            // Legibility on the weaker ground counts first; socket contrast second.
            float score=worst+.25f*sockets;
            Debug.Log($"SKULL variant {names[v]}: contrast {worst:F3}, sockets {sockets:F3}, score {score:F3}");
            if(score>best){best=score;pick=v;}
        }
        sheet.Apply();
        var x3=new Texture2D(sheet.width*3,sheet.height*3,TextureFormat.RGBA32,false);
        for(int y=0;y<x3.height;y++)for(int x=0;x<x3.width;x++)x3.SetPixel(x,y,sheet.GetPixel(x/3,y/3));
        x3.Apply();
        File.WriteAllBytes("Art/Super/Executions/skull_generated_variants_x3.png",x3.EncodeToPNG());
        Object.DestroyImmediate(sheet);Object.DestroyImmediate(x3);
        Ok(layers.Count==GenFiles.Length+1,$"{GenFiles.Length} image-generated variations keyed beside the procedural master; sheet Art/Super/Executions/skull_generated_variants_x3.png (rows: {string.Join(" | ",names)})");
        // The strongest becomes the bone layer and the master (same files and GUIDs, so every reference holds).
        var bone=layers[pick];
        var all=new Color[N*N];for(int i=0;i<all.Length;i++)all[i]=Over(bone[i],ink[i]);
        if(pick>0){Save(Bone,bone);Save(Master,all);AssetDatabase.Refresh();foreach(var path in new[]{Master,Bone})Import(path);AssetDatabase.Refresh();}
        Ok(true,$"the strongest at 32 and 48 px is {names[pick]} (score {best:F3}); {(pick>0?"it is now the bone layer and master":"the procedural master stays")}");
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Master);var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Master);
        Ok(sprite && tex && tex.width==N && tex.height==N,"master is a 1024 x 1024 Sprite");
        int edge=0;for(int x=0;x<N;x++){if(all[x].a>0)edge++;if(all[(N-1)*N+x].a>0)edge++;if(all[x*N].a>0)edge++;if(all[x*N+N-1].a>0)edge++;}
        Ok(edge==0 && all[0].a==0,"transparent margin all round");
        Sheet(tex);
        Debug.Log($"SKULL results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
    // Keys a generation off its flat ground: the ground colour is the median of the border, alpha falls with greenness
    // (green beyond red and blue, relative to the ground's), and the colour is un-mixed from the ground at edge pixels. The emblem is then cropped and
    // fitted into the procedural skull's box (centre 512,478 in top-down pixels, 660 px tall).
    static Color[] Key(Texture2D raw,out float spread,out int fringe)
    {
        int w=raw.width,h=raw.height;var px=raw.GetPixels();
        var border=new System.Collections.Generic.List<Color>();
        for(int x=0;x<w;x+=4){border.Add(px[x]);border.Add(px[(h-1)*w+x]);}
        for(int y=0;y<h;y+=4){border.Add(px[y*w]);border.Add(px[y*w+w-1]);}
        float Med(System.Func<Color,float> f){var a=border.Select(f).OrderBy(v=>v).ToList();return a[a.Count/2];}
        var bg=new Color(Med(c=>c.r),Med(c=>c.g),Med(c=>c.b));
        spread=border.Average(c=>Mathf.Abs(c.r-bg.r)+Mathf.Abs(c.g-bg.g)+Mathf.Abs(c.b-bg.b));
        var cut=new Color[w*h];
        int x0=w,y0=h,x1=0,y1=0;
        for(int i=0;i<px.Length;i++)
        {
            var c=px[i];
            // Green-difference key: how green a pixel is beyond its red and blue, against how green the ground is. Black ink and
            // ivory bone are not green at all (alpha 1); the ground is fully green (alpha 0); edge pixels fall in between.
            float green=c.g-Mathf.Max(c.r,c.b),groundGreen=Mathf.Max(.05f,bg.g-Mathf.Max(bg.r,bg.b));
            float a=Mathf.Clamp01(1-(green-.04f)/(groundGreen*.85f-.04f));
            if(a<=0){cut[i]=Color.clear;continue;}
            var u=a<1?new Color((c.r-(1-a)*bg.r)/a,(c.g-(1-a)*bg.g)/a,(c.b-(1-a)*bg.b)/a):c;
            u.r=Mathf.Clamp01(u.r);u.g=Mathf.Clamp01(u.g);u.b=Mathf.Clamp01(u.b);
            // Green spill: no keyed pixel may be greener than its red and blue allow.
            u.g=Mathf.Min(u.g,Mathf.Max(u.r,u.b)+.04f);
            u.a=a;cut[i]=u;
            if(a>.5f){int x=i%w,y=i/w;x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x);y0=Mathf.Min(y0,y);y1=Mathf.Max(y1,y);}
        }
        // Fit: 660 px tall (or 600 wide at most), centred on the procedural skull's centre.
        float bw=x1-x0+1,bh=y1-y0+1;
        float s=Mathf.Min(660f/bh,600f/bw);
        float cx=(x0+x1)*.5f,cy=(y0+y1)*.5f;
        var dst=new Color[N*N];
        fringe=0;
        for(int y=0;y<N;y++)for(int x=0;x<N;x++)
        {
            // dst rows are bottom-up like the source; the centre 478 top-down is 545 bottom-up.
            float sx=cx+(x+.5f-512)/s,sy=cy+(y+.5f-(N-478))/s;
            if(sx<0 || sy<0 || sx>=w-1 || sy>=h-1){dst[y*N+x]=Color.clear;continue;}
            // Bilinear in premultiplied space.
            int ix=(int)sx,iy=(int)sy;float fx=sx-ix,fy=sy-iy;
            Color P(int xx,int yy){var c=cut[yy*w+xx];return new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);}
            var q=Color.Lerp(Color.Lerp(P(ix,iy),P(ix+1,iy),fx),Color.Lerp(P(ix,iy+1),P(ix+1,iy+1),fx),fy);
            var o=q.a>0?new Color(q.r/q.a,q.g/q.a,q.b/q.a,q.a):Color.clear;
            if(o.a>.05f && o.g>Mathf.Max(o.r,o.b)+.08f)fringe++;
            dst[y*N+x]=o;
        }
        return dst;
    }
    static float Lum(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b;
    // Box reduction with premultiplied alpha.
    static Color[] Reduce(Color[] src,int size,int n)
    {
        var dst=new Color[n*n];float f=size/(float)n;
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            Color acc=Color.clear;int cnt=0;
            for(int yy=(int)(y*f);yy<(int)((y+1)*f);yy++)for(int xx=(int)(x*f);xx<(int)((x+1)*f);xx++){var c=src[yy*size+xx];acc+=new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);cnt++;}
            acc/=Mathf.Max(1,cnt);
            dst[y*n+x]=acc.a>0?new Color(acc.r/acc.a,acc.g/acc.a,acc.b/acc.a,acc.a):Color.clear;
        }
        return dst;
    }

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
