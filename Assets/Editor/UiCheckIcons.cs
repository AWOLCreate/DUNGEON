using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// UI overhaul: item pictures made from the items' own models.
//   -executeMethod UiCheck.ItemIcons [-uiIconForce NameA,NameB] [-uiIconSheets <folder>] [-uiIconDry]
// For every ItemDefinition under Resources whose picture is missing or entirely clear (and any named with -uiIconForce:
// programmer placeholders), the item's world prefab (else its equipped model) is stood in an empty scene and photographed
// with one studio camera: three-quarter from above for compact things, laid along the diagonal for long ones. It is taken
// twice, on black and on white, so the cut-out is exact; an ink edge (the guild's #10121C) is laid round it so it holds on
// bright and dark grounds alike. Written as Assets/Resources/UI/ItemIcons/<definition>.png and set as the definition's
// icon ONLY where it was empty or forced: an existing picture is never replaced otherwise; nothing else in the definition
// is touched. Prints "UIICON results N checks, M failures", "UIICON wired <asset>" per definition and a list of what is
// still without. With -uiIconSheets it also lays every definition's picture on dark and bright at 24/32/48/64 px.
public static partial class UiCheck
{
    const string IconDir="Assets/Resources/UI/ItemIcons";
    const int IconSize=256,Super=2;

    public static void ItemIcons()
    {
        int n=0,bad=0;
        var force=new HashSet<string>(Arg("-uiIconForce","").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries));
        bool dry=Environment.GetCommandLineArgs().Contains("-uiIconDry");
        string sheets=Arg("-uiIconSheets","");
        Directory.CreateDirectory(IconDir);
        var without=new List<string>();var made=new List<(ItemDefinition def,string png)>();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        // Loaded after the scene change (which unloads what was loaded before it), by path, and only what a build ships (Resources).
        var defs=AssetDatabase.FindAssets("t:ItemDefinition").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("/Resources/")).OrderBy(p=>p).Select(AssetDatabase.LoadAssetAtPath<ItemDefinition>).Where(d=>d).ToList();
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.5f,.54f);RenderSettings.fog=false;
        var key=Lamp(new Vector3(42,28,0),1.5f,new Color(1f,.97f,.9f));var fill=Lamp(new Vector3(18,-150,0),.55f,new Color(.75f,.82f,1f));
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.nearClipPlane=.05f;cam.farClipPlane=60;cam.allowHDR=false;cam.allowMSAA=false;
        try
        {
            foreach(var d in defs)
            {
                bool own=d.icon && !UiGuild.Blank(d.icon) && !AssetDatabase.GetAssetPath(d.icon).StartsWith(IconDir);
                if(own && !force.Contains(d.name))continue;
                // Worn pieces from the piece itself, upright (a pickup lays it on its side); everything else from its world prefab.
                var model=Skinned(d.equippedModel)?d.equippedModel:Shows(d.worldPrefab)?d.worldPrefab:Shows(d.equippedModel)?d.equippedModel:null;
                if(!model){without.Add(d.name+(d.icon && !UiGuild.Blank(d.icon)?" (keeps its placeholder)":""));continue;}
                n++;
                var px=Photograph(cam,model,out float cover);
                if(cover<.02f || cover>.92f){bad++;Debug.LogError($"UIICON FAIL {d.name}: the picture covers {cover:P0} of its frame");without.Add(d.name+" (render failed)");continue;}
                string png=$"{IconDir}/{d.name}.png";
                if(!dry)
                {
                    var tex=new Texture2D(IconSize,IconSize,TextureFormat.RGBA32,false);tex.SetPixels32(px);tex.Apply();
                    File.WriteAllBytes(png,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
                    made.Add((d,png));
                }
                Debug.Log($"UIICON made {d.name} from {model.name} ({cover:P0} covered){(force.Contains(d.name) && own?" replacing a placeholder":"")}");
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(key);UnityEngine.Object.DestroyImmediate(fill);}
        if(!dry)
        {
            AssetDatabase.Refresh();
            foreach(var (d,png) in made)
            {
                var imp=AssetImporter.GetAtPath(png) as TextureImporter;
                if(!imp){bad++;Debug.LogError("UIICON FAIL no importer for "+png);continue;}
                imp.textureType=TextureImporterType.Default;imp.alphaIsTransparency=true;imp.sRGBTexture=true;imp.mipmapEnabled=true;
                imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=256;imp.isReadable=false;
                imp.SaveAndReimport();
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>(png);
                if(!t){bad++;Debug.LogError("UIICON FAIL could not load "+png);continue;}
                if(d.icon!=t){d.icon=t;EditorUtility.SetDirty(d);}
                Debug.Log("UIICON wired "+AssetDatabase.GetAssetPath(d));
            }
            AssetDatabase.SaveAssets();
        }
        Debug.Log($"UIICON without a picture of their own ({without.Count}): {string.Join(", ",without)}");
        if(sheets!="")Sheets(defs,sheets);
        Debug.Log($"UIICON results {n} checks, {bad} failures");
        if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);
    }
    static GameObject Lamp(Vector3 euler,float power,Color c)
    {
        var l=new GameObject("Icon light").AddComponent<Light>();l.type=LightType.Directional;l.intensity=power;l.color=c;l.shadows=LightShadows.None;
        l.transform.rotation=Quaternion.Euler(euler);return l.gameObject;
    }
    static bool Shows(GameObject g)=>g && g.GetComponentsInChildren<Renderer>(true).Any(r=>!(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer));
    static Bounds Whole(GameObject g)
    {
        var rs=g.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)).ToArray();
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
    }
    static Bounds Around(List<Vector3> pts){var b=new Bounds(pts[0],Vector3.zero);foreach(var p in pts)b.Encapsulate(p);return b;}
    static bool Skinned(GameObject g)=>g && g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(k=>k.sharedMesh);
    static Color32[] Photograph(Camera cam,GameObject model,out float cover)
    {
        var show=(GameObject)UnityEngine.Object.Instantiate(model,Vector3.zero,Quaternion.identity);
        try
        {
            foreach(var p in show.GetComponentsInChildren<ParticleSystem>(true))p.gameObject.SetActive(false);
            foreach(var l in show.GetComponentsInChildren<Light>(true))l.enabled=false;
            // Worn pieces are skinned to a body they are only given in play (no bones here, empty bounds): shown as the plain
            // mesh in its bind pose, which is the piece as it sits on a standing figure.
            bool worn=false;
            foreach(var skin in show.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!skin.sharedMesh)continue;
                worn=true;
                var plain=new GameObject("Plain "+skin.name);plain.transform.SetParent(skin.transform,false);
                plain.transform.localRotation=Quaternion.Euler(-90,0,0);      // the meshes are kept as modelled: height along z
                plain.AddComponent<MeshFilter>().sharedMesh=skin.sharedMesh;
                plain.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                skin.enabled=false;
            }
            var b=Whole(show);
            var s=b.size;float[] a={s.x,s.y,s.z};int longest=a[0]>=a[1] && a[0]>=a[2]?0:a[1]>=a[2]?1:2;
            float second=a.Where((_,i)=>i!=longest).Max();
            // Worn pieces stand as on a figure, turned a little; long things (blades, hafts, arrows) lie along the diagonal,
            // point up; compact things are seen three-quarter from above.
            if(worn)show.transform.rotation=Quaternion.Euler(-10,0,0)*Quaternion.Euler(0,208,0);
            else if(a[longest]>Mathf.Max(.001f,second)*2.2f)
            {
                var axis=longest==0?Vector3.right:longest==1?Vector3.up:Vector3.forward;
                show.transform.rotation=Quaternion.Euler(0,0,-40)*Quaternion.Euler(0,24,0)*Quaternion.FromToRotation(axis,Vector3.up);
            }
            else show.transform.rotation=Quaternion.Euler(-24,0,0)*Quaternion.Euler(0,212,0);
            // Framed on the points of the meshes themselves (a turned box's box is loose). A pair worn far apart (gauntlets
            // on a standing figure's spread arms) would be two specks: one of the pair is shown.
            var pts=new List<Vector3>();
            foreach(var mf in show.GetComponentsInChildren<MeshFilter>())
            {
                var mr=mf.GetComponent<MeshRenderer>();if(!mr || !mr.enabled || !mf.sharedMesh)continue;
                foreach(var v in mf.sharedMesh.vertices)pts.Add(mf.transform.TransformPoint(v));
            }
            b=pts.Count>0?Around(pts):Whole(show);
            bool halved=false;
            if(worn && pts.Count>0 && b.size.x>b.size.y*2.6f){float mid=b.center.x;var half=pts.Where(p=>p.x>mid).ToList();if(half.Count>0){b=Around(half);halved=true;}}
            show.transform.position-=b.center;b=new Bounds(Vector3.zero,b.size);
            cam.orthographicSize=Mathf.Max(b.extents.x,b.extents.y)*1.12f+.002f;
            cam.transform.SetPositionAndRotation(new Vector3(0,0,-(b.extents.z+8)),Quaternion.identity);
            // Then fitted to what was actually drawn, so every picture fills its frame alike.
            if(!halved)
            {
                const int T=128;var k0=Take(cam,T,Color.black);var w0=Take(cam,T,Color.white);
                int x0=T,x1=-1,y0=T,y1=-1;
                for(int y=0;y<T;y++)for(int x=0;x<T;x++)
                {
                    Color k=k0[y*T+x],w=w0[y*T+x];
                    if(1-Mathf.Max(w.r-k.r,Mathf.Max(w.g-k.g,w.b-k.b))<.1f)continue;
                    if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y;
                }
                if(x1>=x0 && y1>=y0)
                {
                    float per=cam.orthographicSize*2/T;      // world units per pixel
                    cam.transform.position+=new Vector3(((x0+x1+1)*.5f-T*.5f)*per,((y0+y1+1)*.5f-T*.5f)*per,0);
                    cam.orthographicSize=Mathf.Max(x1-x0+1,y1-y0+1)*per*.5f*1.14f+.002f;
                }
            }
            int S=IconSize*Super;
            var onBlack=Take(cam,S,Color.black);var onWhite=Take(cam,S,Color.white);
            // Cut out: where black and white takes agree the thing is solid.
            var big=new Color[S*S];
            for(int i=0;i<big.Length;i++)
            {
                Color k=onBlack[i],w=onWhite[i];
                float al=Mathf.Clamp01(1-Mathf.Max(w.r-k.r,Mathf.Max(w.g-k.g,w.b-k.b)));
                big[i]=al>.004f?new Color(k.r/al,k.g/al,k.b/al,al):Color.clear;
            }
            // Down to size (premultiplied box), then the ink edge.
            var small=new Color[IconSize*IconSize];int solid=0;
            for(int y=0;y<IconSize;y++)for(int x=0;x<IconSize;x++)
            {
                float r=0,g=0,bl=0,al=0;
                for(int j=0;j<Super;j++)for(int i=0;i<Super;i++){var c=big[(y*Super+j)*S+x*Super+i];r+=c.r*c.a;g+=c.g*c.a;bl+=c.b*c.a;al+=c.a;}
                small[y*IconSize+x]=al>0?new Color(r/al,g/al,bl/al,al/(Super*Super)):Color.clear;
                if(al/(Super*Super)>.5f)solid++;
            }
            cover=solid/(float)small.Length;
            const int R=4;var ink=new Color(0x10/255f,0x12/255f,0x1C/255f);
            var res=new Color32[small.Length];
            for(int y=0;y<IconSize;y++)for(int x=0;x<IconSize;x++)
            {
                var c=small[y*IconSize+x];float edge=c.a;
                if(c.a<.999f)
                    for(int j=-R;j<=R;j++)for(int i=-R;i<=R;i++)
                    {
                        int xx=x+i,yy=y+j;if(xx<0 || yy<0 || xx>=IconSize || yy>=IconSize)continue;
                        float dist=Mathf.Sqrt(i*i+j*j);if(dist>R)continue;
                        float v=small[yy*IconSize+xx].a*Mathf.Clamp01(R-dist+.5f);
                        if(v>edge)edge=v;
                    }
                float outA=Mathf.Max(c.a,edge*.95f);
                if(outA<=0){res[y*IconSize+x]=new Color32(0,0,0,0);continue;}
                float under=outA-c.a;      // ink shows where the thing does not cover
                res[y*IconSize+x]=new Color((c.r*c.a+ink.r*under)/outA,(c.g*c.a+ink.g*under)/outA,(c.b*c.a+ink.b*under)/outA,outA);
            }
            return res;
        }
        finally{UnityEngine.Object.DestroyImmediate(show);}
    }
    static Color[] Take(Camera cam,int S,Color ground)
    {
        var rt=RenderTexture.GetTemporary(S,S,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var last=RenderTexture.active;
        var tex=new Texture2D(S,S,TextureFormat.RGBA32,false);
        try
        {
            cam.backgroundColor=ground;cam.targetTexture=rt;cam.Render();
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,S,S),0,0);tex.Apply();
            return tex.GetPixels();
        }
        finally{cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }

    // Every definition's picture at the sizes the interface uses, on a dark well and on bright stone, for looking at.
    static void Sheets(List<ItemDefinition> defs,string folder)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder,"icons_index.txt"),defs.Select((d,i)=>$"{i,3} row {i/20+1,2} col {i%20+1,2}  {d.name}  [{(d.icon?AssetDatabase.GetAssetPath(d.icon):"none")}]"));
        foreach(int S in new[]{24,32,48,64,96})
        {
            const int Cols=20;int cell=S+8,rows=(defs.Count+Cols-1)/Cols,W=Cols*cell,H=rows*cell;
            var sheet=new Texture2D(W,H*2,TextureFormat.RGB24,false);
            var dark=new Color(0x1D/255f,0x22/255f,0x33/255f);var bright=new Color(.86f,.83f,.74f);
            var all=new Color[W*H*2];
            for(int i=0;i<all.Length;i++)all[i]=i/W>=H?dark:bright;     // texture rows run upward: the dark block is the top half
            for(int k=0;k<defs.Count;k++)
            {
                var icon=defs[k].icon;if(!icon)continue;
                var px=Shrink(icon,S);
                int cx=k%Cols*cell+4,row=k/Cols;
                for(int half=0;half<2;half++)
                {
                    int top=half==0?H*2-1-(row*cell+4):H-1-(row*cell+4);
                    for(int y=0;y<S;y++)for(int x=0;x<S;x++)
                    {
                        var c=px[(S-1-y)*S+x];int at=(top-y)*W+cx+x;
                        all[at]=Color.Lerp(all[at],new Color(c.r,c.g,c.b,1),c.a);
                    }
                }
            }
            sheet.SetPixels(all);sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder,$"icons_{S}.png"),sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
    static Color[] Shrink(Texture icon,int S)
    {
        var rt=RenderTexture.GetTemporary(S,S,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var last=RenderTexture.active;var tex=new Texture2D(S,S,TextureFormat.RGBA32,false);
        try
        {
            RenderTexture.active=rt;GL.Clear(true,true,Color.clear);
            Graphics.Blit(icon,rt);
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,S,S),0,0);tex.Apply();
            return tex.GetPixels();
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }
}
