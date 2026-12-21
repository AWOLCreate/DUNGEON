using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Brings the Last Sovereign into the project after Art/Sovereign/export.py has written him (Sovereign.fbx, Shade.fbx,
// his textures and Authored.json): materials, the prefab he is drawn from, the figure of light, his blows' timings, the
// book of moves, his clips and the baked poses a player build needs. Safe to run again: numbers tuned by hand in
// Regent.asset (damage, push, posture) and Moves.asset (actions, pace) are kept; timings follow the clips.
//   Unity -batchmode -executeMethod SovereignImport.Refresh
public static class SovereignImport
{
    const string Home="Assets/Resources/Kista/",Deep=Home+"Sovereign/",Fbx=Home+"Sovereign.fbx",ShadeFbx=Deep+"Shade.fbx";
    [Serializable] sealed class Mat{public string name,texture,normal;public float[] color,emission;public float metallic,smoothness,bump;}
    [Serializable] sealed class Sheet{public Mat[] materials;public RoyalClip[] clips;}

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
        foreach(var m in sheet.materials){Picture(m.texture,false);Picture(m.normal,true);}
        var paint=sheet.materials.ToDictionary(m=>m.name,Paint);
        foreach(string tune in new[]{"Regent_0.wav","Unbound_0.wav"})
        {
            AssetDatabase.ImportAsset(Deep+tune);
            var a=(AudioImporter)AssetImporter.GetAtPath(Deep+tune);var how=a.defaultSampleSettings;
            how.loadType=AudioClipLoadType.CompressedInMemory;how.compressionFormat=AudioCompressionFormat.Vorbis;how.quality=.7f;a.defaultSampleSettings=how;a.SaveAndReimport();
        }
        Light();
        var body=Body(paint);
        Shade(body);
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
    static void Picture(string file,bool normal)
    {
        if(string.IsNullOrEmpty(file))return;
        AssetDatabase.ImportAsset(Deep+file);
        var t=(TextureImporter)AssetImporter.GetAtPath(Deep+file);
        if((t.textureType==TextureImporterType.NormalMap)==normal && t.maxTextureSize==1024)return;
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.maxTextureSize=1024;t.mipmapEnabled=true;t.SaveAndReimport();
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
    static Material Paint(Mat a)
    {
        var m=Asset(a.name.Replace(" | "," "),"Universal Render Pipeline/Lit");
        var picture=string.IsNullOrEmpty(a.texture)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Deep+a.texture);
        var relief=string.IsNullOrEmpty(a.normal)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Deep+a.normal);
        m.SetTexture("_BaseMap",picture);
        m.SetColor("_BaseColor",picture?Color.white:new Color(a.color[0],a.color[1],a.color[2]).gamma);
        // His hall has no sky to mirror: bare metal there is black, so the steel keeps more of its own colour.
        bool blade=a.name.Contains("Blade"),steel=a.name.Contains("steel");
        if(picture)m.SetColor("_BaseColor",steel?new Color(1.9f,1.9f,2f):blade?new Color(1.25f,1.25f,1.25f):new Color(1.3f,1.3f,1.3f));
        m.SetFloat("_Metallic",a.metallic*(blade?.45f:.55f));m.SetFloat("_Smoothness",a.smoothness);
        m.SetTexture("_BumpMap",relief);m.SetFloat("_BumpScale",a.bump);
        if(relief)m.EnableKeyword("_NORMALMAP");else m.DisableKeyword("_NORMALMAP");
        var glow=new Color(a.emission[0],a.emission[1],a.emission[2]);
        bool lit=glow.maxColorComponent>.01f;
        m.SetColor("_EmissionColor",glow);
        if(lit)m.EnableKeyword("_EMISSION");else m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags=lit?MaterialGlobalIlluminationFlags.None:MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        // Cloth is one sheet thick.
        if(a.name.Contains("velvet") || a.name.Contains("brocade") || a.name.Contains("Oxblood"))m.SetFloat("_Cull",0);
        return m;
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
        var veil=AssetDatabase.LoadAssetAtPath<Material>(Deep+"Veil.mat");
        foreach(var r in o.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>paint.TryGetValue(m.name.Replace("_","|"),out var p)?p:throw new Exception(r.name+" wears an unknown material "+m.name)).ToArray();
            if(r is SkinnedMeshRenderer s)s.updateWhenOffscreen=true;
            if(r.name=="Edge")r.sharedMaterials=r.sharedMaterials.Select(_=>veil).ToArray();
            if(r.name is "Socket" or "Ember" or "Edge")r.enabled=false;
            if(r.name is "Ember" or "Edge" or "Gaze")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log($"SOVEREIGN part {r.name} {(r is SkinnedMeshRenderer k?k.sharedMesh.triangles.Length/3:0)} tris, {r.sharedMaterials.Length} materials, {r.bounds}");
        }
        foreach(var a in o.GetComponentsInChildren<Animator>())Object.DestroyImmediate(a);
        Cape(o);
        var made=PrefabUtility.SaveAsPrefabAsset(o,Home+"Armour.prefab");
        Object.DestroyImmediate(o);
        return made;
    }
    // The mantle as live cloth (SovereignCape): a net of points laid over the authored mesh, and each vertex given to the four
    // points round it.
    static void Cape(GameObject o)
    {
        const int across=11,down=15;
        var skin=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Cape");
        var plate=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r=>r.name=="Harness");
        int bone=Array.FindIndex(plate.bones,b=>b.name=="Chest"),hip=Array.FindIndex(plate.bones,b=>b.name=="Root"),head=Array.FindIndex(plate.bones,b=>b.name=="Mask");
        var poses=plate.sharedMesh.bindposes;Matrix4x4 toChest=poses[bone],chest=toChest.inverse;
        var up=((Vector3)poses[head].inverse.GetColumn(3)-(Vector3)poses[hip].inverse.GetColumn(3)).normalized;
        // The mesh was drawn with its height along Z and in hundredths; the net is laid upright, in metres.
        var upright=Matrix4x4.Scale(Vector3.one*plate.bones[bone].lossyScale.x)*Matrix4x4.Rotate(Quaternion.FromToRotation(up,Vector3.up));
        if(up.z<.95f && up.y<.95f || skin.transform.localToWorldMatrix!=plate.transform.localToWorldMatrix)throw new Exception("The mantle is not in the frame the cloth expects: up "+up);
        var mesh=Object.Instantiate(skin.sharedMesh);mesh.name="Cape";
        var v=mesh.vertices.Select(p=>upright.MultiplyPoint3x4(p)).ToArray();float top=v.Max(p=>p.y),low=v.Min(p=>p.y);
        // How wide the cloth is at each height.
        const int bands=44;var min=new float[bands];var max=new float[bands];
        for(int k=0;k<bands;k++)
        {
            float y=Mathf.Lerp(top,low,k/(bands-1f));var near=v.Where(p=>Mathf.Abs(p.y-y)<.16f).ToArray();
            min[k]=near.Min(p=>p.x);max[k]=near.Max(p=>p.x);
        }
        (float a,float b) Width(float y){float k=(top-y)/(top-low)*(bands-1);int i=Mathf.Clamp((int)k,0,bands-2);float t=Mathf.Clamp01(k-i);return(Mathf.Lerp(min[i],min[i+1],t),Mathf.Lerp(max[i],max[i+1],t));}
        var node=new Vector3[across*down];
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            float y=Mathf.Lerp(top,low,r/(down-1f));var w=Width(y);float x=Mathf.Lerp(w.a,w.b,c/(across-1f)),sum=0,z=0;
            foreach(var p in v){float g=Mathf.Exp(-((p.x-x)*(p.x-x)+(p.y-y)*(p.y-y))/(2*.11f*.11f));if(g<1e-4f)g=1e-12f/(1+(p.x-x)*(p.x-x)+(p.y-y)*(p.y-y));sum+=g;z+=g*p.z;}
            node[r*across+c]=new Vector3(x,y,z/sum);
        }
        var turn=new Quaternion[node.Length];var binds=new Matrix4x4[node.Length];
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            int i=r*across+c;
            turn[i]=SovereignCape.Frame(node[r*across+Mathf.Min(across-1,c+1)]-node[r*across+Mathf.Max(0,c-1)],node[Mathf.Max(0,r-1)*across+c]-node[Mathf.Min(down-1,r+1)*across+c]);
            binds[i]=Matrix4x4.TRS(node[i],turn[i],Vector3.one).inverse*upright;
        }
        toChest*=upright.inverse;chest=toChest.inverse;
        var weights=new BoneWeight[v.Length];
        for(int n=0;n<v.Length;n++)
        {
            var w=Width(v[n].y);
            float u=Mathf.Clamp01((v[n].x-w.a)/Mathf.Max(.01f,w.b-w.a))*(across-1),t=Mathf.Clamp01((top-v[n].y)/(top-low))*(down-1);
            int c=Mathf.Min((int)u,across-2),r=Mathf.Min((int)t,down-2);u-=c;t-=r;
            weights[n]=new BoneWeight{boneIndex0=r*across+c,boneIndex1=r*across+c+1,boneIndex2=(r+1)*across+c,boneIndex3=(r+1)*across+c+1,
                weight0=(1-u)*(1-t),weight1=u*(1-t),weight2=(1-u)*t,weight3=u*t};
        }
        mesh.bindposes=binds;mesh.boneWeights=weights;
        string path=Deep+"Cape.asset";var kept=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(kept){EditorUtility.CopySerialized(mesh,kept);mesh=kept;}else AssetDatabase.CreateAsset(mesh,path);
        skin.sharedMesh=mesh;skin.bones=Array.Empty<Transform>();
        var cape=skin.gameObject.AddComponent<SovereignCape>();cape.across=across;cape.down=down;
        cape.rest=node.Select(p=>toChest.MultiplyPoint3x4(p)).ToArray();cape.turn=turn.Select(q=>Quaternion.Inverse(chest.rotation)*q).ToArray();
        Debug.Log($"SOVEREIGN cape {v.Length} vertices on {node.Length} points, {top-low:F2} m long, {max[0]-min[0]:F2} to {max[bands-1]-min[bands-1]:F2} m wide");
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
        };
    }
    static bool Tuned(MonsterDefinition def)=>def.attacks.Any(a=>a.id=="Thrust");

    // ---- The book of moves: laid out once, then only what the clips say is refreshed.
    static void Book(RoyalClip[] clips,MonsterDefinition def)
    {
        string path=Deep+"Moves.asset";
        var book=AssetDatabase.LoadAssetAtPath<SovereignMoves>(path);
        if(!book){book=ScriptableObject.CreateInstance<SovereignMoves>();AssetDatabase.CreateAsset(book,path);}
        if(book.actions.Length==0)book.actions=Actions();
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
        book.clips=clips;
        EditorUtility.SetDirty(book);
    }
    static RoyalAction[] Actions()
    {
        static RoyalBeat S(string strike,string clip,RoyalMotion motion=RoyalMotion.Stand,float track=120,float lockAt=0,RoyalParry parried=RoyalParry.Recoil,float pressure=1,float stretch=1,float punish=0,bool retarget=false)
            =>new(){strike=strike,clip=clip,motion=motion,track=track,lockAt=lockAt,parried=parried,pressure=pressure,stretch=stretch,punish=punish,retarget=retarget};
        static RoyalAction A(string id,string title,int phase,float near,float far,float cooldown,float weight,float rest,params RoyalBeat[] beats)
            =>new(){id=id,title=title,phase=phase,near=near,far=far,cooldown=cooldown,weight=weight,rest=rest,beats=beats};
        var reprisal=A("Reprisal","Royal Reprisal",1,0,4.6f,11,.6f,.6f,S("","Reprisal",RoyalMotion.Stance,80,.9f));
        var counter=A("Counter","Royal Reprisal",0,0,6,0,0,.5f,S("Counter","Counter",RoyalMotion.Stand,110,.6f,RoyalParry.Recoil,1.4f,1.6f,1));
        var descent=A("Descent","Sovereign's Descent",1,5.5f,14,13,.9f,.5f,S("Descent","Descent",RoyalMotion.Leap,150,.6f,punish:1.9f));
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
            A("Decree","Royal Decree",0,0,5.6f,4,1.2f,.5f,S("Reap","Reap",RoyalMotion.Stand,120,.6f,RoyalParry.Rewind,1.1f,1.7f),S("Return","Return",RoyalMotion.Stand,45,.08f,RoyalParry.Recoil,1.1f,1.6f,1)),
            A("Advance","King's Advance",0,5,15,8,1.1f,.5f,S("","AdvanceDrag",RoyalMotion.Drag,110,.95f),S("","AdvanceRun",RoyalMotion.Rush,0),S("Advance","AdvanceCut",RoyalMotion.Stand,0,0,RoyalParry.Recoil,1.2f,1,1.2f)),
            A("Thronebreaker","Thronebreaker",0,4,11,10,.9f,.5f,S("Thronebreaker","Thronebreaker",RoyalMotion.Fracture,95,.8f,punish:1.3f)),
            reprisal,counter,
            A("Crownfall","Crownfall Combination",0,0,5.4f,8,1,.6f,
                S("Crownfall1","Crownfall1",RoyalMotion.Stand,115,.56f,RoyalParry.Continue,.9f,1.5f),S("Crownfall2","Crownfall2",RoyalMotion.Stand,110,.32f,RoyalParry.Continue,.9f),S("Crownfall3","Crownfall3",RoyalMotion.Stand,90,.85f,punish:1.6f,stretch:1.5f)),
            descent,fall,azure,pair,three,blades,
            A("Procession","Phantom Procession",2,2,11,10,1.1f,.4f,
                S("Procession","Procession1",RoyalMotion.Stand,170,.42f,RoyalParry.Continue,.9f,1.4f),S("","Procession2",RoyalMotion.Feint,260,.3f),S("Thrust","Procession3",RoyalMotion.Stand,200,.66f,RoyalParry.Recoil,1.4f,1.4f,1.3f)),
            echo,crown,shatter,
        };
    }
}
