using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX M12: imports the Mimic (Art/PhaseIX/mimic.py, mimic_spoils.py, mimic_audio.py) into Resources/Mimic as a
// playable creature with its carving materials. Run: PhaseIXMimicBuild.Build
public static class PhaseIXMimicBuild
{
    const string Dir="Assets/Resources/Mimic/";
    const string Art="Art/PhaseIX/Mimic/";
    static readonly Dictionary<string,(string hex,float smooth,float glow)> paints=new()
    {
        {"Ink",("251c2b",.1f,0)},{"Ember",("fff05a",.6f,2.4f)},{"MimicGum",("7a1f2b",.55f,0)},{"MimicTongue",("a0354a",.6f,0)},
        {"MimicTooth",("eadfc4",.45f,0)},{"MimicLimb",("3d2a22",.3f,0)}
    };
    static readonly (string key,string id,string title,ItemKind kind,string rarity,float weight,int value,int stack,string text)[] items=
    {
        ("MimicFang","mimic.fang","Mimic Fang",ItemKind.Material,"Uncommon",.5f,24,9,"Teeth from under a lid that was never a lid. Still set in the gum."),
        ("MimicBark","mimic.bark","Living Bark",ItemKind.Material,"Uncommon",1.5f,20,6,"A board of a Mimic's shell. Oak to the eye and the knuckle; warm on the inside."),
        ("MimicTongue","mimic.tongue","Lure Tongue",ItemKind.Material,"Rare",.8f,60,4,"The barbed tongue a Mimic throws the length of a room. It keeps its grip long after."),
        ("MimicEye","mimic.eye","Keyhole Eye",ItemKind.Valuable,"Epic",.4f,150,2,"The eye that watched through the lock. It still follows whoever is carrying the most."),
    };
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"IXM PASS ":"IXM FAIL ")+label);}
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    // The wood, bands and lock are the very materials the dungeon's real chests are made of.
    static Material Paint(Material source)
    {
        string name=source?source.name.Split('.')[0]:"Bark";
        var real=Resources.Load<Material>("Hunt/"+name);
        if(real)return real;
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        var p=paints.TryGetValue(name,out var v)?v:(hex:"ff00ff",smooth:.2f,glow:0f);
        ColorUtility.TryParseHtmlString("#"+p.hex,out var tint);
        m.color=tint;m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",p.smooth);
        if(p.glow>0){m.SetColor("_EmissionColor",tint*p.glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;m.EnableKeyword("_EMISSION");}
        EditorUtility.SetDirty(m);
        return m;
    }
    static string Copy(string file)
    {
        var src=new[]{Art+file,"../"+Art+file}.FirstOrDefault(File.Exists);
        if(src==null)throw new FileNotFoundException(file+": run the Blender scripts in Art/PhaseIX");
        File.Copy(src,Dir+file,true);
        AssetDatabase.ImportAsset(Dir+file,ImportAssetOptions.ForceUpdate);
        return Dir+file;
    }
    static Texture2D Icon(string key,GameObject model)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(-20,205,-18));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=bounds.extents.magnitude*.85f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,128,128),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        var px=tex.GetPixels32();var corner=px[0];
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else px[i].a=255;
        }
        tex.SetPixels32(px);tex.Apply();
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.asset");
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,Dir+key+"Icon.asset");
        return tex;
    }
    static MonsterStrike Move(string id,string socket,int dmg,float reach,float start,float active,float recovery,float radius,float weight=1,
        Defense defense=Defense.Either,float advance=0,float minimum=0,float armor=0,float cooldown=-1)=>new(){
        id=id,socket=socket,damage=dmg,reach=reach,minimum=minimum,startup=start,active=active,recovery=recovery,radius=radius,weight=weight,
        defense=defense,advance=advance,armor=armor,stagger=dmg>=18?1:.4f,push=dmg*.07f,cooldown=cooldown>=0?cooldown:recovery+.4f,
        blockable=defense!=Defense.None,clash=defense==Defense.None?0:1.4f};
    public static void Build()
    {
        count=errors=0;
        try
        {
            if(!AssetDatabase.IsValidFolder("Assets/Resources/Mimic"))AssetDatabase.CreateFolder("Assets/Resources","Mimic");
            AssetDatabase.Refresh();
            var spoils=Spoils();
            Creature(spoils);
            AssetDatabase.SaveAssets();
        }
        catch(Exception e){Ok(false,"build threw "+e);}
        Debug.Log($"IXM results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static Dictionary<string,ItemDefinition> Spoils()
    {
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Copy("MimicSpoils.fbx"));
        var meshes=kit.GetComponentsInChildren<MeshFilter>().ToDictionary(m=>m.name);
        var made=new Dictionary<string,ItemDefinition>();
        foreach(var row in items)
        {
            var mesh=meshes[row.key];
            var model=new GameObject(row.key);
            model.transform.rotation=Quaternion.Inverse(kit.transform.rotation)*mesh.transform.rotation;
            model.transform.localScale=mesh.transform.lossyScale;
            model.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            model.AddComponent<MeshRenderer>().sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var d=Asset<ItemDefinition>(Dir+row.key+".asset");
            d.id=row.id;d.displayName=row.title;d.description=row.text;d.rarity=row.rarity;d.category=row.kind;
            d.weight=row.weight;d.value=row.value;d.stackLimit=row.stack;
            d.icon=Icon(row.key,model);
            var pick=new GameObject(row.key+"Pickup");
            var show=Object.Instantiate(model,pick.transform);show.name="Model";
            show.transform.localPosition=Vector3.zero;
            var rb=show.GetComponent<Renderer>().bounds;
            show.transform.localPosition=-rb.center;
            var box=pick.AddComponent<BoxCollider>();box.size=Vector3.Max(rb.size,new Vector3(.1f,.06f,.1f));
            pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
            pick.AddComponent<LootItem>().SetData(d.Create());
            d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+row.key+"Pickup.prefab");
            EditorUtility.SetDirty(d);
            Object.DestroyImmediate(pick);Object.DestroyImmediate(model);
            made[row.key]=d;
        }
        Ok(made.Count==4 && made.Values.All(i=>i.worldPrefab && i.icon),"four things carved from a Mimic, with pickups and icons");
        return made;
    }
    static void Creature(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Mimic.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Mimic.asset");
        // It does not roam: it keeps close to where it sat. It sees well in the dark it lives in.
        d.tribe=Tribe.Mimic;d.title="Mimic";d.hp=210;d.speed=4.4f;d.radius=.45f;d.height=1.15f;d.poise=30;d.poiseDecay=9;d.resist=.3f;d.carveSeconds=2.5f;
        d.sight=11;d.fov=170;d.memory=5;d.leash=13;d.patrol=0;d.turnSpeed=260;d.hearing=.9f;d.darkSight=1;d.peripheral=70;d.reachOut=1.2f;
        d.groundSense=0;d.fleeAt=0;d.fleeSeconds=0;d.territory=0;d.warnSeconds=0;d.warnRange=0;d.caution=.2f;d.fickle=.2f;
        d.finishGap=1.2f;d.finishUnarmed=true;d.executable=true;d.showHealth=true;d.concurrent=1;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=Mimic.Parts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Dormant","Shiver","Reveal","Settle","Chomp","Lash","Gulp","Crash"};
        Ok(needed.All(names.Contains),$"the Mimic has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("Chomp","LidTip",16,1.5f,.57f,.08f,.5f,.45f,1.4f),
            Move("Lash","TongueTip",12,2f,.64f,.06f,.6f,.35f,1,Defense.Either,0,1.3f,0,3),
            Move("Gulp","LidTip",30,2.3f,.9f,.08f,.65f,.55f,.5f,Defense.Either,1.2f,0,20,6),
            Move("Crash","Body",22,3.2f,.8f,.2f,.6f,1f,.7f,Defense.None,2.6f,1.6f,30,7)};
        d.harvest=new[]{
            new Harvest{item=spoils["MimicBark"],min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=spoils["MimicFang"],min=1,max=3,chance=.85f},
            new Harvest{item=spoils["MimicTongue"],min=1,max=1,chance=.4f},
            new Harvest{item=spoils["MimicEye"],min=1,max=1,chance=.15f}};
        var root=new GameObject("Mimic");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var used=visual.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Select(m=>m.name).ToHashSet();
        Ok(new[]{"Bark","Bronze","Brass"}.All(n=>used.Contains(n) && Resources.Load<Material>("Hunt/"+n)),"its wood, bands and lock are the real chests' own materials ("+string.Join(",",used)+")");
        var bones=visual.GetComponentsInChildren<Transform>().Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && new[]{"Lid","Tongue1","Tongue4","FootL","FootR","HeelL","HeelR"}.All(bones.Contains),"every strike socket, the lid, the tongue and four feet are bones");
        // Shut and settled it must have the measure of a real chest: 1.12 wide, 0.72 deep with the lock on, 0.79 tall.
        var skin=visual.GetComponentInChildren<SkinnedMeshRenderer>();
        var dormant=d.clips.First(c=>c.name.Split('|')[^1]=="Dormant");
        dormant.SampleAnimation(visual,0);
        var baked=new Mesh();skin.BakeMesh(baked);
        var pts=baked.vertices.Select(v=>visual.transform.InverseTransformPoint(skin.transform.position+skin.transform.rotation*v)).ToArray();
        Vector3 lo=pts.Aggregate(Vector3.Min),hi=pts.Aggregate(Vector3.Max);
        Object.DestroyImmediate(baked);
        Ok(Mathf.Abs(hi.x-lo.x-1.12f)<.03f && Mathf.Abs(hi.y-lo.y-.8f)<.03f && hi.z-lo.z<.78f && lo.y>-.03f && hi.z>.36f,
            $"disguised it has a chest's measure and nothing shows outside it: {hi.x-lo.x:0.00} wide, {hi.y-lo.y:0.00} tall, {hi.z-lo.z:0.00} deep, lock to the front at z {hi.z:0.00}");
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=d.height;cap.center=Vector3.up*d.height*.5f;
        var mimic=root.AddComponent<Mimic>();
        // While it is disguised it is as solid as the chest it passes for.
        var shell=new GameObject("Shell");shell.transform.SetParent(root.transform,false);
        mimic.shell=shell.AddComponent<BoxCollider>();mimic.shell.center=new Vector3(0,.39f,0);mimic.shell.size=new Vector3(1.12f,.78f,.72f);
        mimic.lure=root.AddComponent<MimicLure>();mimic.lure.owner=mimic;
        mimic.lure.title="chest";mimic.lure.holdSeconds=.9f;mimic.lure.range=2.8f;
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Mimic.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>(Mimic.Asset)==d && d.prefab && d.prefab.GetComponent<MimicLure>(),$"the Mimic loads as a creature with a chest's prompt on it (loads {(bool)Resources.Load<MonsterDefinition>(Mimic.Asset)}, prefab {(bool)d.prefab}, lure {d.prefab && d.prefab.GetComponent<MimicLure>()})");
        string[] cues={"MimicIdle","MimicAlert","MimicHurt","MimicStun","MimicDeath","MimicStep","MimicCreak","MimicReveal","MimicSettle","Chomp","Lash","Gulp","Crash"};
        var clips=Resources.LoadAll<AudioClip>("Resonance/Mimic").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread, creak, reveal and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
}
