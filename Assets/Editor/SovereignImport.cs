using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Brings the Last Sovereign into the project after Art/Sovereign/export.py has written him (Sovereign.fbx, Shade.fbx,
// the small surfaces Royal_*.png and Authored.json): materials, the prefab he is drawn from, the figure of light, his blows' timings, the
// book of moves, his clips and the baked poses a player build needs. Safe to run again: numbers tuned by hand in
// Regent.asset (damage, push, posture) and Moves.asset (actions, pace) are kept; timings follow the clips.
//   Unity -batchmode -executeMethod SovereignImport.Refresh
public static class SovereignImport
{
    const string Home="Assets/Resources/Kista/",Deep=Home+"Sovereign/",Fbx=Home+"Sovereign.fbx",ShadeFbx=Deep+"Shade.fbx";
    [Serializable] sealed class Sheet{public RoyalClip[] clips;}

    [MenuItem("DUNGEON/Animation/Refresh Sovereign clips")]
    public static void Refresh()
    {
        bool ok=false;
        try{Run();ok=true;}
        catch(Exception e){Debug.LogException(e);}
        if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
    }
    internal static void Run()
    {
        var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Deep+"Authored.json"));
        Model(Fbx,true);Model(ShadeFbx,false);
        var paint=Looks();
        foreach(string tune in new[]{"Regent_0.wav","Unbound_0.wav"})
        {
            AssetDatabase.ImportAsset(Deep+tune);
            var a=(AudioImporter)AssetImporter.GetAtPath(Deep+tune);var how=a.defaultSampleSettings;
            how.loadType=AudioClipLoadType.CompressedInMemory;how.compressionFormat=AudioCompressionFormat.Vorbis;how.quality=.7f;a.defaultSampleSettings=how;a.SaveAndReimport();
        }
        Light();
        var body=Body(paint);
        Shade(body);
        Phantom();
        var def=AssetDatabase.LoadAssetAtPath<MonsterDefinition>(Home+"Regent.asset");
        def.prefab=body;
        var clips=AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToList();
        string Short(AnimationClip c)=>c.name.Split('|')[^1];
        // Idle first: a body stands in it before anything else is asked of it.
        def.clips=clips.OrderBy(c=>Array.FindIndex(sheet.clips,x=>x.name==Short(c))).ToArray();
        var lost=sheet.clips.Where(c=>clips.All(k=>Short(k)!=c.name)).Select(c=>c.name).ToList();
        if(lost.Count>0)throw new Exception("Clips missing from the model: "+string.Join(", ",lost));
        Blows(def,sheet.clips);
        EditorUtility.SetDirty(def);
        Book(sheet.clips,def);
        AssetDatabase.SaveAssets();
        MonsterPoseBake.Bake("Kista/Regent");
        AssetDatabase.SaveAssets();
        Debug.Log("SOVEREIGN IMPORT done: "+def.clips.Length+" clips, "+paint.Count+" materials, "+def.attacks.Length+" blows");
    }
    static void Model(string path,bool moves)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var m=(ModelImporter)AssetImporter.GetAtPath(path);
        m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;m.animationType=ModelImporterAnimationType.Generic;
        m.importAnimation=moves;m.importCameras=m.importLights=false;m.optimizeGameObjects=false;
        if(moves){m.clipAnimations=Array.Empty<ModelImporterClipAnimation>();m.animationCompression=ModelImporterAnimationCompression.Off;}
        m.SaveAndReimport();
    }
    static Texture2D Picture(string name,bool normal=false)
    {
        string path=Deep+name+".png";AssetDatabase.ImportAsset(path);
        var t=(TextureImporter)AssetImporter.GetAtPath(path);var kind=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        if(t.textureType!=kind || t.sRGBTexture || t.anisoLevel!=8)
        {
            // Masks, not colours: every channel is read as it was written.
            t.textureType=kind;t.sRGBTexture=false;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;t.maxTextureSize=1024;t.mipmapEnabled=true;t.anisoLevel=8;t.wrapMode=TextureWrapMode.Repeat;
            t.textureCompression=TextureImporterCompression.CompressedHQ;t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Asset(string name,string shader)
    {
        string path=Deep+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var s=Shader.Find(shader);if(!s)throw new Exception("No shader "+shader);
        if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,path);}
        m.shader=s;EditorUtility.SetDirty(m);
        return m;
    }
    // ---- What he is made of. The names are those of the model (Art/Sovereign/forge.py); what each number does is written in
    // the shader (Assets/Resources/Shaders/Royal.shader). Metals are given as what they mirror, in linear light.
    enum Kind{Metal,Mail,Cloth,Gem}
    static Material Royal(string name,Kind kind,(float r,float g,float b) c,float metallic,float smooth,string map,Vector2 tile,float relief,params (string key,float v)[] more)
    {
        var m=Asset("Royal "+name,"Dungeon/Royal");
        foreach(Kind k in Enum.GetValues(typeof(Kind)))if(k==kind)m.EnableKeyword("_ROYAL_"+k.ToString().ToUpper());else m.DisableKeyword("_ROYAL_"+k.ToString().ToUpper());
        m.SetFloat("_Royal",(int)kind);m.SetColor("_BaseColor",new Color(c.r,c.g,c.b).gamma);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);
        m.SetTexture("_Map",Picture(map));m.SetTexture("_BumpMap",map=="Royal_Crystal"?null:Picture(map+"_N",true));m.SetVector("_Tile",new Vector4(tile.x,tile.y,1,0));m.SetFloat("_BumpScale",relief);
        foreach(var (key,v) in more){if(!m.HasProperty(key))throw new Exception("No "+key+" on "+name);m.SetFloat(key,v);}
        return m;
    }
    static Material With(this Material m,string key,float r,float g,float b,bool light=false){var c=new Color(r,g,b);m.SetColor(key,light?c:c.gamma);return m;}
    static Dictionary<string,Material> Looks()
    {
        var d=new Dictionary<string,Material>();
        void Add(Material m)=>d[m.name]=m;
        Vector2 T(float x,float y=0)=>new(x,y>0?y:x);
        // Plate and mail are drawn from inside as well (_Cull 0): whoever stands under his raised arm looks up into the shoulder.
        // Blued steel: dark, clean and deep, with bare metal only where an edge has been rubbed.
        Add(Royal("Steel",Kind.Metal,(.040f,.066f,.150f),1,.78f,"Royal_Forge",T(.9f),.40f,("_Cull",0),("_Calm",1),("_Coat",.5f),("_Worn",.85f),("_WornSmooth",.66f),("_Tarnish",.55f),("_Scratch",.8f),("_Vary",.10f)).With("_WornColor",.42f,.45f,.50f).With("_TarnishColor",.016f,.018f,.026f).With("_DustColor",.060f,.054f,.048f));
        Add(Royal("Dark",Kind.Metal,(.045f,.052f,.072f),1,.52f,"Royal_Forge",T(.8f),.5f,("_Cull",0),("_Calm",1),("_Worn",.6f),("_WornSmooth",.55f),("_Tarnish",.6f),("_Scratch",.5f),("_Vary",.12f)).With("_WornColor",.26f,.28f,.31f).With("_TarnishColor",.012f,.012f,.014f).With("_DustColor",.055f,.050f,.045f));
        // Old gold, still polished on everything that stands proud; brown only down in the grooves.
        Add(Royal("Gold",Kind.Metal,(.78f,.420f,.112f),1,.74f,"Royal_Forge",T(.7f),.30f,("_Cull",0),("_Calm",1),("_Warm",.8f),("_Worn",.5f),("_WornSmooth",.84f),("_Tarnish",.92f),("_Scratch",.35f),("_Vary",.08f)).With("_WornColor",.98f,.64f,.24f).With("_TarnishColor",.075f,.040f,.014f).With("_DustColor",.070f,.058f,.045f));
        Add(Royal("Mail",Kind.Mail,(.150f,.158f,.178f),1,.62f,"Royal_Mail",T(.27f),1,("_Cull",0),("_Hall",1.2f)).With("_DustColor",.050f,.046f,.040f));
        Add(Royal("Leather",Kind.Metal,(.030f,.017f,.011f),0,.46f,"Royal_Leather",T(.15f),.55f,("_Worn",.55f),("_WornSmooth",.5f),("_Tarnish",.5f),("_Scratch",0),("_Vary",.2f)).With("_WornColor",.11f,.062f,.036f).With("_TarnishColor",.006f,.004f,.003f).With("_DustColor",.075f,.065f,.052f));
        Add(Royal("Cloth",Kind.Cloth,(.150f,.0055f,.0060f),0,.22f,"Royal_Weave",T(.30f),.9f,("_Worn",.45f)).With("_WornColor",.19f,.055f,.040f).With("_SheenColor",.60f,.050f,.045f).With("_DustColor",.105f,.088f,.070f));
        Add(Royal("Lining",Kind.Cloth,(.030f,.0060f,.0085f),0,.40f,"Royal_Weave",T(.22f),.6f,("_Worn",1)).With("_WornColor",.085f,.032f,.026f).With("_SheenColor",.12f,.020f,.028f).With("_DustColor",.095f,.080f,.064f));
        // Couched gold thread: the weave's own relief at the size of a cord.
        Add(Royal("Thread",Kind.Metal,(.60f,.315f,.080f),.92f,.52f,"Royal_Weave",T(.10f),1,("_Warm",.7f),("_Worn",.25f),("_WornSmooth",.45f),("_Tarnish",.9f),("_Scratch",0),("_Vary",.1f)).With("_WornColor",.55f,.36f,.17f).With("_TarnishColor",.060f,.028f,.012f).With("_DustColor",.095f,.078f,.058f));
        Add(Royal("Visor",Kind.Metal,(.0016f,.0019f,.0026f),1,.22f,"Royal_Forge",T(.8f),0,("_Worn",0),("_Tarnish",0),("_Scratch",0),("_Hall",.12f)));
        Add(Royal("Blade",Kind.Metal,(.50f,.54f,.60f),1,.80f,"Royal_Blade",T(.5f),.45f,("_Calm",.4f),("_Worn",.9f),("_WornSmooth",.88f),("_Tarnish",.75f),("_Scratch",.8f),("_Vary",0)).With("_WornColor",.80f,.84f,.90f).With("_TarnishColor",.040f,.042f,.050f));
        // The small stones of crown, hilt and belt; the great one in his breast, with a depth of its own; and what is left of it.
        Add(Royal("Gem",Kind.Gem,(.030f,.200f,.820f),0,.94f,"Royal_Crystal",T(1),0));
        Add(Royal("Heart",Kind.Gem,(.012f,.215f,.900f),0,.94f,"Royal_Crystal",T(1),0,("_Inner",1)).With("_EmissionColor",.55f,2.2f,6.4f,true));
        Add(Royal("Ember",Kind.Gem,(.030f,.300f,.950f),0,.94f,"Royal_Crystal",T(1),0,("_Inner",1),("_Lit",1)).With("_EmissionColor",.60f,2.5f,7.2f,true));
        var gaze=Asset("Royal Gaze","Universal Render Pipeline/Lit");gaze.SetColor("_BaseColor",new Color(.3112f,.632f,1).gamma);gaze.SetFloat("_Metallic",0);gaze.SetFloat("_Smoothness",.6f);
        gaze.SetColor("_EmissionColor",new Color(2.6f,5.4f,8.5f));gaze.EnableKeyword("_EMISSION");gaze.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;Add(gaze);
        var fire=Asset("Royal Fire","Dungeon/Royal Flame");fire.SetTexture("_Map",Picture("Royal_Crystal"));fire.SetVector("_Shape",new Vector4(1.25f,1,1.05f,.40f));fire.SetColor("_Core",new(.70f,1.9f,3.4f));fire.SetColor("_Body",new(.055f,.36f,1.75f));fire.SetColor("_Rim",new(.012f,.055f,.70f));fire.SetVector("_Ends",new Vector4(.70f,.98f,3.34f,3.42f));Add(fire);
        return d;
    }
    static void Additive(Material m,Color c)
    {
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",2);m.SetFloat("_SrcBlend",1);m.SetFloat("_DstBlend",1);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);
        m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;m.SetColor("_BaseColor",c);
    }
    // The three materials of his light: a veil that adds to what is behind it, the broken sapphire, and a tongue of flame.
    static void Light()
    {
        Additive(Asset("Veil","Universal Render Pipeline/Unlit"),new Color(.25f,.55f,1));
        var shard=Asset("Shard","Universal Render Pipeline/Lit");
        shard.SetColor("_BaseColor",new Color(.05f,.2f,.6f));shard.SetFloat("_Metallic",.3f);shard.SetFloat("_Smoothness",.85f);
        shard.SetColor("_EmissionColor",new Color(.25f,.75f,2f));shard.EnableKeyword("_EMISSION");
        string path=Deep+"Tongue.png";
        if(!File.Exists(path))
        {
            const int n=128;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                // Round at the foot, drawn to a point at the top, softer outside than in.
                float v=(y+.5f)/n,u=(x+.5f)/n*2-1,w=.62f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Clamp01(v),.62f)),1.15f);
                float d=w>.001f?Mathf.Clamp01(1-Mathf.Abs(u)/w):0;d=d*d*(3-2*d);
                t.SetPixel(x,y,new Color(d,d,d,d));
            }
            File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
            var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.SaveAndReimport();
        }
        var flame=Asset("Flame","Universal Render Pipeline/Particles/Unlit");
        Additive(flame,new Color(1.6f,1.6f,1.6f));flame.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        var shade=Asset("Shade","Dungeon/DangerRim");
        shade.SetColor("_Color",new Color(.3f,.55f,1));shade.SetFloat("_Intensity",0);shade.SetFloat("_Power",1.9f);shade.SetFloat("_Fill",.09f);
    }
    static GameObject Body(Dictionary<string,Material> paint)
    {
        var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
        PrefabUtility.UnpackPrefabInstance(o,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        o.name="Armour";
        Debug.Log($"SOVEREIGN root scale {o.transform.localScale} turn {o.transform.localEulerAngles} children {string.Join(", ",o.transform.Cast<Transform>().Select(t=>t.name))}");
        foreach(var r in o.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>paint.TryGetValue(r.name switch{"Sapphire"=>"Royal Heart","Ember"=>"Royal Ember",_=>m.name},out var p)?p:throw new Exception(r.name+" wears an unknown material "+m.name)).ToArray();
            if(r is SkinnedMeshRenderer s)s.updateWhenOffscreen=true;
            if(r.name is "Socket" or "Ember" or "Edge")r.enabled=false;
            if(r.name is "Ember" or "Edge" or "Gaze")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log($"SOVEREIGN part {r.name} {(r is SkinnedMeshRenderer k?k.sharedMesh.triangles.Length/3:0)} tris, {r.sharedMaterials.Length} materials, {r.bounds}");
        }
        foreach(var a in o.GetComponentsInChildren<Animator>())Object.DestroyImmediate(a);
        Rigid(o,"Sapphire","Core");Rigid(o,"Ember","Core");
        string[] Both(params string[] n)=>n.SelectMany(k=>new[]{k+"L",k+"R"}).ToArray();
        Weave(o,"Cape","Chest",17,23,.095f,false,new[]{"Chest","Spine","Root","Mask","Sword"}.Concat(Both("Pauld","Arm","Elbow","Fore","Cuff","Hand","Tasset","Thigh","Knee","Shin","Foot")).ToArray(),c=>{});
        Weave(o,"Cloth","Root",5,13,.05f,true,new[]{"Root"}.Concat(Both("Fore","Cuff","Hand","Tasset","Thigh","Knee","Shin","Foot")).ToArray(),c=>{c.train=1;c.sail=1.3f;c.drag=.55f;c.draught=.7f;c.storm=1.3f;c.carried=.85f;});
        var made=PrefabUtility.SaveAsPrefabAsset(o,Home+"Armour.prefab");
        Object.DestroyImmediate(o);
        return made;
    }
    // A stone moves with one bone and nothing else. As a plain mesh in a frame of its own (x across him, y up, z out of his
    // breast) its shader can look into it.
    static void Rigid(GameObject o,string name,string bone)
    {
        var skin=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name==name);var old=skin.sharedMesh;int b=Array.FindIndex(skin.bones,t=>t.name==bone);
        if(b<0)throw new Exception(name+" does not hang on "+bone);
        var parent=skin.bones[b];var g=new GameObject(name);g.transform.SetParent(parent,false);
        // The mesh was drawn with its height along Z and facing -Y; at rest the stone's own frame stands upright in it.
        g.transform.localRotation=old.bindposes[b].rotation*Quaternion.LookRotation(Vector3.down,Vector3.forward);
        var l=g.transform.lossyScale;g.transform.localScale=new Vector3(1/l.x,1/l.y,1/l.z);
        var to=g.transform.worldToLocalMatrix*parent.localToWorldMatrix*old.bindposes[b];
        var mesh=new Mesh{name=name};mesh.SetVertices(old.vertices.Select(v=>to.MultiplyPoint3x4(v)).ToList());mesh.SetNormals(old.normals.Select(n=>to.MultiplyVector(n).normalized).ToList());
        mesh.SetTangents(old.tangents.Select(t=>{var d=to.MultiplyVector(t).normalized;return new Vector4(d.x,d.y,d.z,t.w);}).ToList());mesh.SetUVs(0,old.uv);mesh.SetUVs(1,old.uv2);mesh.SetColors(old.colors);
        mesh.subMeshCount=1;mesh.SetTriangles(old.triangles,0);mesh.RecalculateBounds();
        string path=Deep+name+".asset";var kept=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(kept){EditorUtility.CopySerialized(mesh,kept);mesh=kept;}else AssetDatabase.CreateAsset(mesh,path);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=skin.sharedMaterials[0];r.enabled=skin.enabled;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log($"SOVEREIGN stone {name} {mesh.triangles.Length/3} tris, {mesh.bounds}");
        Object.DestroyImmediate(skin.gameObject);
    }
    // The front of the mail skirt, in three strips from the belt to its hem, with what each point of it hangs on.
    static void Lap(SovereignCape c,SkinnedMeshRenderer plate,Matrix4x4 upright)
    {
        var mesh=plate.sharedMesh;int mail=Array.FindIndex(plate.sharedMaterials,m=>m.name=="Royal Mail");var v=mesh.vertices;var w=mesh.boneWeights;
        var front=mesh.GetIndices(mail).Distinct().Select(i=>(i,p:upright.MultiplyPoint3x4(v[i]))).Where(k=>k.p.z>.2f && Mathf.Abs(k.p.x)<.36f && k.p.y<3.06f && k.p.y>2.1f).ToArray();
        float low=front.Min(k=>k.p.y);var at=new List<Vector3>();var on=new List<Vector3>();
        for(int r=0;r<7;r++)foreach(float x in new[]{-.25f,0,.25f})
        {
            float y=Mathf.Lerp(3.02f,low+.01f,r/6f);var near=front.OrderBy(k=>(k.p.x-x)*(k.p.x-x)+(k.p.y-y)*(k.p.y-y)*2-k.p.z*.02f).First();var g=w[near.i];
            float On(string bone){int b=Array.FindIndex(plate.bones,t=>t.name==bone);return(g.boneIndex0==b?g.weight0:0)+(g.boneIndex1==b?g.weight1:0)+(g.boneIndex2==b?g.weight2:0)+(g.boneIndex3==b?g.weight3:0);}
            float tl=On("TassetL")*.5f,tr=On("TassetR")*.5f;var s=new Vector3(On("Root")+tl+tr,On("ThighL")+tl,On("ThighR")+tr);at.Add(near.p);on.Add(s/(s.x+s.y+s.z));
        }
        c.skirt=at.ToArray();c.skirtOn=on.ToArray();
        Debug.Log($"SOVEREIGN skirt {low:F2} to {at.Max(p=>p.y):F2} m, front {at.Min(p=>p.z):F2} to {at.Max(p=>p.z):F2}, hem on {on[^2]}");
    }
    // His cloth, live (SovereignCape): a net of points laid over the authored mesh, and each vertex given to the four points
    // round it. The prefab wears the mesh on its bones; the game puts the live one on when he is set in his hall.
    static void Weave(GameObject o,string name,string hung,int across,int down,float near,bool fore,string[] solids,Action<SovereignCape> feel)
    {
        const int held=2;
        var all=o.GetComponentsInChildren<SkinnedMeshRenderer>(true);var skin=all.First(r=>r.name==name);var plate=all.First(r=>r.name=="Harness");var blade=all.First(r=>r.name=="Greatsword");
        Matrix4x4 Bound(string bone)
        {
            foreach(var r in new[]{plate,blade}){int i=Array.FindIndex(r.bones,t=>t.name==bone);if(i>=0)return r.sharedMesh.bindposes[i].inverse;}
            throw new Exception("No bone "+bone);
        }
        // The mesh was drawn with its height along Z and in hundredths; the net is laid upright, in metres.
        var up=((Vector3)Bound("Mask").GetColumn(3)-(Vector3)Bound("Root").GetColumn(3)).normalized;
        var upright=Matrix4x4.Scale(Vector3.one*plate.bones[0].lossyScale.x)*Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.forward,Vector3.up));
        if(up.z<.95f || skin.transform.localToWorldMatrix!=plate.transform.localToWorldMatrix)throw new Exception("The cloth is not in the frame it expects: up "+up);
        var file=AssetDatabase.LoadAssetAtPath<TextAsset>(Deep+"Body.bytes");var form=new SovereignBody(file);
        foreach(var part in form.Parts)
        {
            var stands=(Vector3)(upright*Bound(part.name)).GetColumn(3);
            if((stands-part.head).magnitude>.004f)throw new Exception($"{part.name} stands at {stands}, and its solid at {part.head}");
        }
        var mesh=Object.Instantiate(skin.sharedMesh);mesh.name=name;
        var v=mesh.vertices.Select(p=>upright.MultiplyPoint3x4(p)).ToArray();float top=v.Max(p=>p.y),low=v.Min(p=>p.y);
        // How wide the cloth is at each height.
        const int bands=44;var min=new float[bands];var max=new float[bands];
        for(int k=0;k<bands;k++)
        {
            float y=Mathf.Lerp(top,low,k/(bands-1f));var by=v.Where(p=>Mathf.Abs(p.y-y)<(fore?.09f:.16f)).ToArray();
            min[k]=by.Min(p=>p.x);max[k]=by.Max(p=>p.x);
        }
        (float a,float b) Width(float y){float k=(top-y)/(top-low)*(bands-1);int i=Mathf.Clamp((int)k,0,bands-2);float t=Mathf.Clamp01(k-i);return(Mathf.Lerp(min[i],min[i+1],t),Mathf.Lerp(max[i],max[i+1],t));}
        var node=new Vector3[across*down];
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            float y=Mathf.Lerp(top,low,r/(down-1f));var w=Width(y);float x=Mathf.Lerp(w.a,w.b,c/(across-1f)),sum=0,z=0;
            foreach(var p in v){float d=(p.x-x)*(p.x-x)+(p.y-y)*(p.y-y),g=Mathf.Exp(-d/(2*near*near));if(g<1e-4f)g=1e-12f/(1+d);sum+=g;z+=g*p.z;}
            node[r*across+c]=new Vector3(x,y,z/sum);
        }
        var turn=new Quaternion[node.Length];var binds=new Matrix4x4[node.Length];
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            int i=r*across+c;
            turn[i]=SovereignCape.Frame(node[r*across+Mathf.Min(across-1,c+1)]-node[r*across+Mathf.Max(0,c-1)],node[Mathf.Max(0,r-1)*across+c]-node[Mathf.Min(down-1,r+1)*across+c]);
            binds[i]=Matrix4x4.TRS(node[i],turn[i],Vector3.one).inverse*upright;
        }
        var weights=new BoneWeight[v.Length];var deep=new float[node.Length];
        for(int n=0;n<v.Length;n++)
        {
            var w=Width(v[n].y);
            float u=Mathf.Clamp01((v[n].x-w.a)/Mathf.Max(.01f,w.b-w.a))*(across-1),t=Mathf.Clamp01((top-v[n].y)/(top-low))*(down-1);
            int c=Mathf.Min((int)u,across-2),r=Mathf.Min((int)t,down-2);u-=c;t-=r;
            // Eased from point to point, so that the sheet bends smoothly through them and shows no net.
            u=u*u*(3-2*u);t=t*t*(3-2*t);
            var g=weights[n]=new BoneWeight{boneIndex0=r*across+c,boneIndex1=r*across+c+1,boneIndex2=(r+1)*across+c,boneIndex3=(r+1)*across+c+1,
                weight0=(1-u)*(1-t),weight1=u*(1-t),weight2=(1-u)*t,weight3=u*t};
            // How far the folds and the lining stand in from the net, towards him.
            foreach(var (k,s) in new[]{(g.boneIndex0,g.weight0),(g.boneIndex1,g.weight1),(g.boneIndex2,g.weight2),(g.boneIndex3,g.weight3)})
                if(s>.2f)deep[k]=Mathf.Max(deep[k],Vector3.Dot(v[n]-node[k],turn[k]*(fore?Vector3.back:Vector3.forward)));
        }
        mesh.bindposes=binds;mesh.boneWeights=weights;
        string path=Deep+name+".asset";var kept=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(kept){EditorUtility.CopySerialized(mesh,kept);mesh=kept;}else AssetDatabase.CreateAsset(mesh,path);
        var plates=solids.Where(s=>s!="Sword").Select(form.Find).ToArray();var room=node.Select(p=>plates.Min(s=>form.At(s,p))).ToArray();
        var cape=skin.gameObject.AddComponent<SovereignCape>();cape.across=across;cape.down=down;cape.held=held;cape.hung=hung;cape.fore=fore;cape.live=mesh;cape.rest=node;cape.turn=turn;
        cape.clear=node.Select((_,i)=>Mathf.Clamp(Mathf.Min(deep[i]+.014f,room[i]),.012f,.18f)).ToArray();
        cape.hanger=upright*Bound(hung);cape.body=file;cape.solids=solids;cape.seats=solids.Select(s=>upright*Bound(s)).ToArray();feel(cape);
        if(fore)Lap(cape,plate,upright);
        Debug.Log($"SOVEREIGN cloth {name}: {v.Length} vertices on {node.Length} points, {top-low:F2} m long, {max[0]-min[0]:F2} to {max[bands-1]-min[bands-1]:F2} m wide; folds {deep.Max():F3} deep, kept {cape.clear.Min():F3} to {cape.clear.Max():F3} off {solids.Length} plates (at rest {room.Skip(across*held).Min():F3})");
    }
    // The figure of light: his bones, three meshes, and an empty place wherever his own body has something this has not, so
    // the same baked poses move it.
    static void Shade(GameObject body)
    {
        var root=new GameObject("Shade");
        var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShadeFbx));
        PrefabUtility.UnpackPrefabInstance(o,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        o.name="Figure";o.transform.SetParent(root.transform,false);
        foreach(var a in o.GetComponentsInChildren<Animator>())Object.DestroyImmediate(a);
        var glow=AssetDatabase.LoadAssetAtPath<Material>(Deep+"Shade.mat");
        foreach(var r in o.GetComponentsInChildren<Renderer>(true))
        {
            r.name=r.name=="Shade"?"King mesh":r.name=="Guard"?"Guard mesh":"Lance mesh";
            r.sharedMaterials=new[]{glow};r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            if(r is SkinnedMeshRenderer s)s.updateWhenOffscreen=true;
        }
        foreach(var t in body.GetComponentsInChildren<Transform>(true))
        {
            string path=AnimationUtility.CalculateTransformPath(t,body.transform);
            if(path=="" || o.transform.Find(path))continue;
            int cut=path.LastIndexOf('/');
            var parent=cut<0?o.transform:o.transform.Find(path[..cut]);
            var gap=new GameObject(t.name).transform;gap.SetParent(parent,false);gap.SetLocalPositionAndRotation(t.localPosition,t.localRotation);gap.localScale=t.localScale;
        }
        PrefabUtility.SaveAsPrefabAsset(root,Deep+"Shade.prefab");
        Object.DestroyImmediate(root);
    }

    // His greatsword as his dead guard carries it (FallenBlade): the point at the origin, the hilt up, 3.3 m high. First the steel
    // with the signs in it, painted for RoyalSpectre.shader, then the fire along its edges for RoyalFlame.shader.
    public static void Ghost()
    {
        bool ok=false;
        try{Phantom();AssetDatabase.SaveAssets();ok=true;}
        catch(Exception e){Debug.LogException(e);}
        if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
    }
    static void Phantom()
    {
        const float High=3.3f;
        var o=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
        var tip=o.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Tip");var skins=o.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var at=new List<Vector3>();var up=new List<Vector3>();var uv=new List<Vector2>();var ink=new List<Color>();var parts=new[]{new List<int>(),new List<int>()};
        var frame=Matrix4x4.identity;float grow=1;
        foreach(string name in new[]{"Greatsword","Edge"})
        {
            var skin=skins.First(r=>r.name==name);var m=skin.sharedMesh;int b=Array.FindIndex(skin.bones,t=>t.name=="Sword");var v=m.vertices.Select(p=>m.bindposes[b].MultiplyPoint3x4(p)).ToArray();var n=m.normals.Select(p=>m.bindposes[b].MultiplyVector(p).normalized).ToArray();
            if(name=="Greatsword")
            {
                // Along the blade to its point; across it, the way the guard reaches furthest.
                Vector3 along=skin.bones[b].InverseTransformPoint(tip.position).normalized;float far=v.Max(p=>Vector3.Dot(p,along)),near=v.Min(p=>Vector3.Dot(p,along));
                var axis=v.Select(p=>p-along*Vector3.Dot(p,along)).OrderByDescending(p=>p.sqrMagnitude).First();axis=(axis-along*Vector3.Dot(axis,along)).normalized;
                var through=Vector3.Cross(axis,-along);grow=High/(far-near);
                frame=new Matrix4x4(axis,-along,through,new Vector4(0,0,0,1)).transpose;frame=Matrix4x4.Scale(Vector3.one*grow)*Matrix4x4.Translate(Vector3.up*far)*frame;
                Debug.Log($"SOVEREIGN phantom {far-near:0.00} m long, drawn at {grow:0.00}");
            }
            for(int s=0;s<m.subMeshCount;s++)
            {
                string what=skin.sharedMaterials[s].name;bool fire=what.Contains("Fire"),sign=name=="Edge" && !fire;var map=new Dictionary<int,int>();
                foreach(int i in m.GetTriangles(s))
                {
                    if(!map.TryGetValue(i,out int k))
                    {
                        map[i]=k=at.Count;at.Add(frame.MultiplyPoint3x4(v[i]));up.Add(frame.MultiplyVector(n[i]).normalized);uv.Add(m.uv.Length>0?m.uv[i]:Vector2.zero);
                        var c=m.colors.Length>0?m.colors[i]:Color.black;ink.Add(fire?c:sign?new Color(0,1,0,1):new Color(c.r,0,0,1));
                    }
                    parts[fire?1:0].Add(k);
                }
            }
        }
        Object.DestroyImmediate(o);
        var mesh=new Mesh{name="Phantom",indexFormat=at.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
        mesh.SetVertices(at);mesh.SetNormals(up);mesh.SetUVs(0,uv);mesh.SetColors(ink);mesh.subMeshCount=2;mesh.SetTriangles(parts[0],0);mesh.SetTriangles(parts[1],1);mesh.RecalculateBounds();MeshUtility.SetMeshCompression(mesh,ModelImporterMeshCompression.Off);
        string path=Deep+"Phantom.asset";var kept=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(kept){EditorUtility.CopySerialized(mesh,kept);mesh=kept;}else AssetDatabase.CreateAsset(mesh,path);
        Debug.Log($"SOVEREIGN phantom {parts[0].Count/3} + {parts[1].Count/3} tris, {at.Count} points, {mesh.bounds}");
    }

    // ---- His blows: how long each part lasts comes from the clip that carries it.
    static void Blows(MonsterDefinition def,RoyalClip[] clips)
    {
        var old=def.attacks.ToDictionary(a=>a.id);
        MonsterStrike B(string id,string clip,int damage,float reach,float radius,float stagger,float push,float clash,float armor,float armorFrom,bool guard)
        {
            var c=clip==null?null:clips.First(x=>x.name==clip);
            if(!old.TryGetValue(id,out var a))a=new MonsterStrike{id=id};
            bool fresh=!Tuned(def);
            if(fresh || a.damage==0)
            {
                a.damage=damage;a.reach=reach;a.radius=radius;a.stagger=stagger;a.push=push;a.clash=clash;a.armor=armor;a.armorFrom=armorFrom;
                a.blockable=guard;a.defense=guard?Defense.Either:Defense.None;
            }
            a.startup=c?.startup??0;a.active=c?.active??0;a.recovery=c?.recovery??0;
            return a;
        }
        def.attacks=new[]
        {
            B("Reap","Reap",20,4.1f,0,1,2.4f,2,0,.35f,true),
            B("Return","Return",18,4.1f,0,1,2.4f,2,0,.35f,true),
            B("Advance","AdvanceCut",24,4.1f,0,.8f,3,2.6f,34,.35f,true),
            B("Thronebreaker","Thronebreaker",30,12,1.2f,1,2,0,50,.35f,false),
            B("Counter","Counter",26,4.1f,0,1,3,2.6f,40,.2f,true),
            B("Crownfall1","Crownfall1",22,4.1f,0,.7f,2,2,0,.35f,true),
            B("Crownfall2","Crownfall2",16,4.1f,0,.5f,1.5f,2,30,.2f,true),
            B("Crownfall3","Crownfall3",34,4.1f,0,1,3,0,55,.2f,false),
            B("Descent","Descent",36,2.2f,0,1,3.5f,0,60,.3f,false),
            B("DescentWave",null,14,7,0,.6f,6.5f,0,0,.35f,true),
            B("Fall","FallA",26,2,0,1,3,0,55,.25f,false),
            B("FallWave",null,12,5.2f,0,.5f,5,0,0,.35f,true),
            B("FallLast","FallC",34,2.4f,0,1,4,0,70,.2f,false),
            B("FallLastWave",null,16,8,0,.7f,7,0,0,.35f,true),
            B("WaveHigh","WaveHigh",18,22,1.6f,.6f,2,0,0,.35f,true),
            B("WaveLow","WaveLow",16,22,1.8f,.8f,2,0,0,.35f,false),
            B("WaveRise","WaveRise",20,22,1.1f,.6f,2,0,0,.35f,true),
            B("Blades","Summon",22,1.3f,0,.7f,3,0,0,.35f,false),
            B("Procession","Procession1",20,4.1f,0,.7f,2.5f,2.2f,30,.3f,true),
            B("Thrust","Procession3",26,4.1f,0,.9f,4,2.6f,45,.3f,true),
            B("Coronation","Channel",20,18,0,.6f,4,0,90,0,false),
            B("Echo","Salute",18,15,.9f,.6f,3,0,0,.35f,true),
            B("Shatter","Shatter",24,1.5f,0,.8f,3,0,50,.3f,false),
            // What grows out of the others.
            B("Reverse","Reverse",18,4.1f,0,.8f,2,2,20,.3f,true),
            B("Execute","Execute",32,4.1f,0,1,3,0,50,.2f,false),
            B("Judge","Judge",32,4.1f,0,1,3,0,50,.2f,false),
            B("Backhand","Backhand",22,4.1f,0,.9f,2.6f,2.4f,25,.35f,true),
            B("Shove","Shove",8,2.35f,0,.8f,6,0,40,0,true),
            B("Riposte","Riposte",26,4.1f,0,1,3.2f,2.6f,30,.45f,true),
            B("DragCut","DragCut",22,4.1f,0,.8f,3,2.4f,25,.35f,true),
            B("Tear","Tear",24,4.1f,0,.8f,3,2.4f,35,.2f,true),
            B("StumbleCut","StumbleCut",24,4.1f,0,.9f,3,2.4f,20,.4f,true),
            B("FloatCut","FloatCut",18,4.1f,0,.7f,2,2,25,.3f,true),
            B("FloatFall","FloatFall",20,4.1f,0,.8f,2.4f,2.2f,25,.3f,true),
            B("FalseCrown","FalseCrown",24,4.1f,0,.9f,2.6f,2.4f,30,.3f,true),
            B("Beckon","Beckon",16,15,.9f,.6f,3,0,0,.4f,true),
        };
    }
    static bool Tuned(MonsterDefinition def)=>def.attacks.Any(a=>a.id=="Thrust");

    // ---- The book of moves: laid out once, then only what the clips say is refreshed.
    static void Book(RoyalClip[] clips,MonsterDefinition def)
    {
        string path=Deep+"Moves.asset";
        var book=AssetDatabase.LoadAssetAtPath<SovereignMoves>(path);
        if(!book){book=ScriptableObject.CreateInstance<SovereignMoves>();AssetDatabase.CreateAsset(book,path);}
        // Laid out again only when the layout itself is a newer one; after that the Inspector owns the numbers.
        if(book.actions.Length==0 || book.laid<Layout){book.actions=Actions();book.links=Links();book.laid=Layout;}
        var o=Object.Instantiate(def.prefab);
        try
        {
            var tip=o.GetComponentsInChildren<Transform>().First(t=>t.name=="Tip");
            foreach(var c in clips)
            {
                if(c.startup<=0)continue;
                def.clips.First(k=>k.name.Split('|')[^1]==c.name).SampleAnimation(o,c.startup+(c.lift>0?c.active:0));
                c.plant=o.transform.InverseTransformPoint(tip.position);
                Debug.Log($"SOVEREIGN plant {c.name} {c.plant:F2}");
            }
        }
        finally{Object.DestroyImmediate(o);}
        Listen(clips,def);
        book.clips=clips;
        EditorUtility.SetDirty(book);
    }
    // When the blade is at its fastest in each clip, and when its point meets the floor: his sounds are laid on these moments.
    static void Listen(RoyalClip[] clips,MonsterDefinition def)
    {
        const float dt=1/120f;var o=Object.Instantiate(def.prefab);
        try
        {
            var all=o.GetComponentsInChildren<Transform>();Transform J(string n)=>all.First(t=>t.name==n);
            Transform tip=J("Tip"),hand=J("HandR");
            foreach(var c in clips)
            {
                var clip=def.clips.First(k=>k.name.Split('|')[^1]==c.name);int n=Mathf.CeilToInt(c.length/dt)+1;
                var at=new Vector3[n];var axis=new Vector3[n];
                for(int i=0;i<n;i++){clip.SampleAnimation(o,Mathf.Min(c.length,i*dt));at[i]=o.transform.InverseTransformPoint(tip.position);axis[i]=(at[i]-o.transform.InverseTransformPoint(hand.position)).normalized;}
                var v=new float[n];var along=new float[n];
                for(int i=2;i<n-2;i++){var d=(at[i+2]-at[i-2])/(4*dt);v[i]=d.magnitude;along[i]=v[i]>.1f?Mathf.Abs(Vector3.Dot(d.normalized,axis[i])):0;}
                var found=new List<RoyalHeard>();
                if(!c.loop)
                {
                    for(int i=3;i<n-3;i++)
                    {
                        if(v[i]<8 || v[i]<v[i-1] || v[i]<=v[i+1])continue;
                        // One cut is one sound: a second peak counts only when the blade has slowed by a third between them.
                        var last=found.Count>0?found[^1]:null;float least=99;
                        if(last!=null)for(int k=Mathf.RoundToInt(last.at/dt);k<i;k++)least=Mathf.Min(least,v[k]);
                        if(last==null || least<.67f*Mathf.Min(last.force,v[i]) && i*dt-last.at>.16f)found.Add(new RoyalHeard{at=i*dt,force=v[i],thrust=along[i]});
                        else if(v[i]>last.force){last.at=i*dt;last.force=v[i];last.thrust=along[i];}
                    }
                    for(int i=3;i<n-1;i++)
                    {
                        float fell=(at[i].y-at[i-3].y)/(3*dt);
                        if(at[i].y<.14f && at[i-1].y>=.14f && fell<-3)found.Add(new RoyalHeard{at=i*dt,force=-fell,floor=true});
                    }
                }
                c.heard=found.OrderBy(h=>h.at).ToArray();
                Debug.Log($"SOVEREIGN heard {c.name} ({c.startup:0.00} {c.active:0.00} {c.length:0.00}): "+string.Join(", ",c.heard.Select(h=>h.floor?$"floor {h.at:0.00} at {h.force:0}":$"{(h.thrust>.75f?"thrust":"cut")} {h.at:0.00} at {h.force:0}")));
            }
        }
        finally{Object.DestroyImmediate(o);}
    }
    // Only this, when nothing else of him has changed.
    public static void Hear()
    {
        bool ok=false;
        try
        {
            var book=AssetDatabase.LoadAssetAtPath<SovereignMoves>(Deep+"Moves.asset");var def=AssetDatabase.LoadAssetAtPath<MonsterDefinition>(Home+"Regent.asset");
            Listen(book.clips,def);EditorUtility.SetDirty(book);AssetDatabase.SaveAssets();
            // Where his body meets the floor in the clips that let him fall or rise.
            var o=Object.Instantiate(def.prefab);
            foreach(string name in new[]{"Rise","Kneel","Awaken","Break","Recover","Death","Recoil","Execute","Judge","Echo","Shatter","Coronation"})
            {
                var clip=def.clips.FirstOrDefault(k=>k.name.Split('|')[^1]==name);if(!clip)continue;var s=new System.Text.StringBuilder("SOVEREIGN low "+name+" (Root, ShinL, ShinR, HandL, HandR, FootL, FootR, Mask, Tip): ");
                for(float t=0;t<=clip.length;t+=.1f){clip.SampleAnimation(o,t);s.Append($"{t:0.0}:"+string.Join(" ",new[]{"Root","ShinL","ShinR","HandL","HandR","FootL","FootR","Mask","Tip"}.Select(b=>o.GetComponentsInChildren<Transform>().First(x=>x.name==b).position.y.ToString("0.00")))+" | ");}
                Debug.Log(s.ToString());
            }
            Object.DestroyImmediate(o);ok=true;
        }
        catch(Exception e){Debug.LogException(e);}
        if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
    }
    const int Layout=7;
    static RoyalBeat S(string strike,string clip,RoyalMotion motion=RoyalMotion.Stand,float track=120,float lockAt=0,RoyalParry parried=RoyalParry.Recoil,float pressure=1,float stretch=1,float punish=0,bool retarget=false,float trackFrom=0)
        =>new(){strike=strike,clip=clip,motion=motion,track=track,lockAt=lockAt,parried=parried,pressure=pressure,stretch=stretch,punish=punish,retarget=retarget,trackFrom=trackFrom};
    // How the movements run into one another. 'at' is the second of the clip where its blow has spent itself: the pose the
    // next clip was authored from (Art/Sovereign/moves.py).
    static RoyalLink[] Links()
    {
        const RoyalOutcome miss=RoyalOutcome.Missed,hit=RoyalOutcome.Struck,held=RoyalOutcome.Blocked,turned=RoyalOutcome.Parried,any=RoyalOutcome.Any;
        static RoyalBeat Reverse()=>S("Reverse","Reverse",RoyalMotion.Stand,150,.42f,RoyalParry.Recoil,1.1f,1.5f,1);
        static RoyalBeat Execute()=>S("Execute","Execute",RoyalMotion.Stand,95,.86f,stretch:1.6f,punish:2);
        static RoyalBeat Judge()=>S("Judge","Judge",RoyalMotion.Stand,120,1.08f,stretch:1.8f,punish:2);
        static RoyalBeat Backhand()=>S("Backhand","Backhand",RoyalMotion.Stand,150,.62f,RoyalParry.Recoil,1.2f,1.5f,1);
        static RoyalBeat Shove()=>S("Shove","Shove",RoyalMotion.Shove,120,.55f,RoyalParry.Continue,1,1.6f,.7f);
        static RoyalBeat Riposte()=>S("Riposte","Riposte",RoyalMotion.Stand,130,.95f,RoyalParry.Recoil,1.4f,1.7f,1.1f);
        // The same answer when the blow that was turned was going the other way.
        static RoyalBeat Backward()=>S("Riposte","RiposteL",RoyalMotion.Stand,130,.95f,RoyalParry.Recoil,1.4f,1.7f,1.1f);
        static RoyalBeat Drag()=>S("DragCut","DragCut",RoyalMotion.Stand,140,.90f,RoyalParry.Recoil,1.2f,1.9f,1);
        static RoyalBeat Tear()=>S("Tear","Tear",RoyalMotion.Stand,190,.62f,RoyalParry.Recoil,1.2f,1.9f,1);
        // Out of the upright grip: his hands take the hilt the right way round first.
        static RoyalBeat TearUp()=>S("Tear","TearUp",RoyalMotion.Stand,190,.62f,RoyalParry.Recoil,1.2f,1.9f,1);
        static RoyalBeat Stumble()=>S("StumbleCut","StumbleCut",RoyalMotion.Stand,420,.82f,RoyalParry.Recoil,1.3f,1.2f,1.1f,trackFrom:.42f);
        static RoyalBeat FloatCut()=>S("FloatCut","FloatCut",RoyalMotion.Stand,190,.58f,RoyalParry.Recoil,1.1f,1.8f,.9f);
        static RoyalBeat FloatFall()=>S("FloatFall","FloatFall",RoyalMotion.Stand,190,.62f,RoyalParry.Recoil,1.1f,1.7f,.9f);
        static RoyalBeat False()=>S("FalseCrown","FalseCrown",RoyalMotion.Stand,170,.96f,RoyalParry.Recoil,1.2f,1.8f,1);
        static RoyalBeat Beckon()=>S("Beckon","Beckon",RoyalMotion.Cast,110,.5f,punish:.9f);
        static RoyalLink L(string after,RoyalOutcome on,int phase,float at,float near,float far,float weight,RoyalBeat beat,float blend=.12f,bool caught=false)
            =>new(){after=after,on=on,phase=phase,at=at,near=near,far=far,weight=weight,blend=blend,caught=caught,beats=new[]{beat}};
        var all=new List<RoyalLink>
        {
            // A level cut that ends on his left: the wrists roll and it comes back up, or the weight of it takes him round.
            L("Reap",miss,0,1.12f,0,5,1.3f,Reverse()),L("Reap",miss,0,1.12f,0,4.4f,.9f,Backhand()),L("Reap",hit,0,1.12f,0,4.6f,.5f,Reverse()),L("Reap",hit,2,1.12f,0,4.4f,.5f,Backhand()),L("Reap",held,2,1.12f,0,5,.7f,Reverse()),L("Crownfall1",hit,2,.96f,0,5,.6f,Reverse(),.24f),
            L("Crownfall1",miss,0,.96f,0,5,.8f,Reverse(),.24f),L("Crownfall1",miss,0,.96f,0,4.2f,.5f,Backhand(),.24f),
            L("Counter",miss,0,1.22f,0,4.6f,.7f,Backhand(),.24f),L("Counter",miss,0,1.22f,0,5,.7f,Reverse(),.24f),
            L("Riposte",miss,0,1.52f,0,5,.7f,Reverse()),
            // What rises ends over his shoulder, and the other hand is already on its way to the hilt.
            L("Reverse",any,0,.95f,0,5.2f,2.2f,Execute(),.12f),L("AdvanceCut",any,0,.66f,0,5,1.1f,Execute(),.38f),
            L("DragCut",miss,2,1.48f,0,5,.9f,Execute(),.38f),L("Tear",miss,2,1.20f,0,5,.9f,Judge(),.38f),L("TearUp",miss,2,1.20f,0,5,.9f,Judge(),.38f),
            // The overhead found stone. Enthroned he pays for it, and only then drags it on after whoever walked away.
            L("Execute",miss,1,2.72f,3.3f,8,2,Drag(),.2f),L("Crownfall3",miss,1,2.75f,3.3f,8,2,Drag(),.2f),
            // Steel on a raised guard: he leans on it.
            L("Shove",any,1,.98f,0,5,.8f,S("Reap","Reap",RoyalMotion.Stand,140,.54f,RoyalParry.Rewind,1.1f,1.9f,.6f),.22f),
            // The thrust found nobody.
            L("Procession3",miss,0,1.0f,0,9,2.2f,Stumble(),.1f),
            // Unbound: the light catches what his arm would have had to stop.
            L("Reap",any,2,1.12f,0,6,1.1f,FloatCut(),.12f,true),L("Crownfall1",any,2,.96f,0,6,.8f,FloatCut(),.28f,true),L("Riposte",any,2,1.52f,0,6,1.2f,FloatCut(),.12f,true),
            L("Backhand",any,2,1.30f,0,6,1.6f,FloatCut(),.12f,true),L("StumbleCut",any,2,1.36f,0,6,1.1f,FloatCut(),.12f,true),L("FalseCrown",any,2,1.52f,0,6,1,FloatCut(),.12f,true),
            L("FloatFall",any,2,1.12f,0,6,1,FloatCut(),.28f,true),L("Counter",any,2,1.22f,0,6,1.2f,FloatCut(),.28f,true),
            L("Return",any,2,.60f,0,6,1.7f,FloatFall(),.12f,true),L("Crownfall2",any,2,.62f,0,6,1,FloatFall(),.14f,true),L("FloatCut",any,2,1.08f,0,6,1.3f,FloatFall(),.12f,true),
            L("Shove",any,2,.98f,0,6,1.4f,FloatFall(),.2f,true),
            L("Reverse",any,2,.95f,0,5.5f,1.3f,False()),L("Reverse",any,2,.95f,0,5.5f,1.2f,Judge()),
            L("Execute",miss,2,1.86f,0,8,1.6f,Tear(),.14f,true),L("Judge",miss,2,2.08f,0,8,1.6f,Tear(),.14f,true),L("Crownfall3",miss,2,2.25f,0,8,1.6f,Tear(),.14f,true),L("Thronebreaker",any,2,2.4f,0,9,1.6f,TearUp(),.2f,true),
            // The arm comes back slowly; the other hand has work to do.
            L("Reap",any,2,1.12f,2.6f,9,.35f,Beckon(),.32f),L("Backhand",any,2,1.32f,2.6f,9,.6f,Beckon(),.32f),L("FloatCut",any,2,1.08f,2.6f,9,.5f,S("Beckon","BeckonR",RoyalMotion.Cast,110,.5f,punish:.9f),.2f),L("FloatFall",any,2,1.14f,2.6f,9,.7f,Beckon(),.32f),L("StumbleCut",any,2,1.38f,2.6f,9,.6f,Beckon(),.32f),
        };
        foreach(var clip in new[]{"Reap","Return","Crownfall1","Crownfall2","AdvanceCut","Counter","Backhand","Reverse","FloatCut","FloatFall","FalseCrown","Tear","TearUp"})all.Add(L(clip,held,0,0,0,3.6f,.65f,Shove(),clip=="FloatCut"?.32f:.26f));
        foreach(var clip in new[]{"Return","AdvanceCut","Counter","Crownfall1","Crownfall2","Reverse","Backhand","DragCut","Tear","TearUp","StumbleCut","FloatCut","FloatFall","FalseCrown","Procession3"})all.Add(L(clip,turned,0,0,0,5,.8f,clip is "Return" or "Crownfall2" or "FloatCut" or "Reverse"?Backward():Riposte(),.28f));
        return all.ToArray();
    }
    static RoyalAction[] Actions()
    {
        static RoyalAction A(string id,string title,int phase,float near,float far,float cooldown,float weight,float rest,params RoyalBeat[] beats)
            =>new(){id=id,title=title,phase=phase,near=near,far=far,cooldown=cooldown,weight=weight,rest=rest,beats=beats};
        var reprisal=A("Reprisal","Royal Reprisal",1,0,4.6f,11,.6f,.6f,S("","Reprisal",RoyalMotion.Stance,80,.9f));
        var counter=A("Counter","Royal Reprisal",0,0,6,0,0,.5f,S("Counter","Counter",RoyalMotion.Stand,110,.6f,RoyalParry.Recoil,1.4f,1.6f,1));
        var descent=A("Descent","Sovereign's Descent",1,5.5f,14,13,.9f,.5f,S("Descent","Descent",RoyalMotion.Leap,150,.66f,punish:1.9f));
        var fall=A("Fall","Falling Kingdom",2,3.5f,15,20,1,.5f,
            S("Fall","FallA",RoyalMotion.Leap,170,.46f),S("Fall","FallB",RoyalMotion.Leap,200,.46f,retarget:true),S("FallLast","FallC",RoyalMotion.Leap,200,.62f,punish:2.2f,retarget:true));
        fall.major=true;
        var azure=A("Azure","Azure Judgment",2,4,18,7,1,.4f,S("WaveHigh","WaveHigh",RoyalMotion.Cast,130,.7f,punish:.8f));
        var pair=A("AzurePair","Azure Judgment",2,4,18,10,1.1f,.5f,S("WaveHigh","WaveHigh",RoyalMotion.Cast,130,.7f),S("WaveLow","WaveLow",RoyalMotion.Cast,130,.7f,punish:.9f));pair.after="Azure";
        var three=A("AzureThree","Azure Judgment",2,4,18,12,1.2f,.6f,S("WaveHigh","WaveHigh",RoyalMotion.Cast,130,.7f),S("WaveLow","WaveLow",RoyalMotion.Cast,130,.7f),S("WaveRise","WaveRise",RoyalMotion.Cast,130,.7f,punish:.9f));three.after="AzurePair";three.below=.35f;
        var blades=A("Blades","Blades of the Fallen",2,2.5f,18,20,.9f,.3f,S("Blades","Summon",RoyalMotion.Cast,90,1));blades.major=true;
        var echo=A("Echo","Echoes of Kista",2,3,18,22,.85f,.4f,S("Echo","Salute",RoyalMotion.Cast,60,.8f,punish:.8f));echo.major=true;
        var crown=A("Coronation","The Final Coronation",2,0,16,30,1.2f,.6f,S("Coronation","Channel",RoyalMotion.Channel,60,1.2f,punish:2));crown.major=crown.ultimate=true;crown.below=.25f;crown.angle=180;
        var shatter=A("Shatter","Shattered Throne",2,0,16,24,.85f,.6f,S("Shatter","Shatter",RoyalMotion.Cast,60,.9f,punish:1.8f));shatter.major=true;shatter.angle=70;
        return new[]
        {
            A("Decree","Royal Decree",0,0,5.6f,4,1.2f,.5f,S("Reap","Reap",RoyalMotion.Stand,120,.54f,RoyalParry.Rewind,1.1f,1.7f),S("Return","Return",RoyalMotion.Stand,45,.08f,RoyalParry.Recoil,1.1f,1.6f,1)),
            A("Advance","King's Advance",0,5,15,8,1.1f,.5f,S("","AdvanceDrag",RoyalMotion.Drag,110,1.6f),S("","AdvanceRun",RoyalMotion.Rush,0),S("Advance","AdvanceCut",RoyalMotion.Stand,0,0,RoyalParry.Recoil,1.2f,1,1.2f)),
            A("Thronebreaker","Thronebreaker",0,4,11,10,.9f,.5f,S("Thronebreaker","Thronebreaker",RoyalMotion.Fracture,95,.8f,punish:1.3f)),
            reprisal,counter,
            A("Crownfall","Crownfall Combination",0,0,5.4f,8,1,.6f,
                S("Crownfall1","Crownfall1",RoyalMotion.Stand,115,.54f,RoyalParry.Continue,.9f,1.5f),S("Crownfall2","Crownfall2",RoyalMotion.Stand,110,.24f,RoyalParry.Continue,.9f),S("Crownfall3","Crownfall3",RoyalMotion.Stand,90,1.14f,punish:1.6f,stretch:1.5f)),
            descent,fall,azure,pair,three,blades,
            A("Procession","Phantom Procession",2,2,11,10,1.1f,.4f,
                S("Procession","Procession1",RoyalMotion.Stand,170,.42f,RoyalParry.Continue,.9f,1.4f),S("","Procession2",RoyalMotion.Feint,260,.3f),S("Thrust","Procession3",RoyalMotion.Stand,200,.66f,RoyalParry.Recoil,1.4f,1.4f,1.3f)),
            echo,crown,shatter,
        };
    }
}
