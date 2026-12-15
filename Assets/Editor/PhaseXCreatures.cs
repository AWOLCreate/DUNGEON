using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestones 10-13: imports the Hollowdeep creatures from Art/PhaseX/Hollowdeep/Creatures into
// Resources/World/Hollowdeep/Creatures as playable MonsterDefinitions, with their spoils.   xw run PhaseXCreatures.Build
public static class PhaseXCreatures
{
    const string Dir="Assets/Resources/World/Hollowdeep/Creatures/";
    const string Art="Art/PhaseX/Hollowdeep/Creatures/";
    static readonly Dictionary<string,(string hex,float metal,float smooth,float glow)> Colours=new(){
        {"Basalt",("5a5560",0,.18f,0)},{"Slab",("34363f",.2f,.35f,0)},{"Pumice",("a99b8b",0,.1f,0)},
        {"Quartz",("7fe0d6",0,.75f,.55f)},{"Gland",("62ffe9",0,.6f,2.2f)},{"Glint",("ffb347",0,.6f,1.6f)},{"Horn",("3a3530",0,.3f,0)}};
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static Material Paint(Material source)
    {
        string name=source?source.name.Split('.')[0]:"Basalt";
        var c=Colours.TryGetValue(name,out var v)?v:(hex:"ff00ff",metal:0f,smooth:.2f,glow:0f);
        ColorUtility.TryParseHtmlString("#"+c.hex,out var tint);
        var m=PhaseXProps.Paint("Creature"+name,Dir,tint,c.glow>0);
        m.SetFloat("_Metallic",c.metal);m.SetFloat("_Smoothness",c.smooth);
        if(c.glow>0)m.SetColor("_EmissionColor",tint*c.glow);
        EditorUtility.SetDirty(m);
        return m;
    }
    static string Copy(string file)
    {
        var src=new[]{Art+file,"../"+Art+file}.FirstOrDefault(File.Exists);
        if(src==null)throw new FileNotFoundException(file+": run the Blender script in "+Art);
        var dst=Dir+Path.GetFileName(file);
        File.Copy(src,dst,true);
        AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceUpdate);
        return dst;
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
            PhaseXProps.Folder("Assets/Resources/World/Hollowdeep","Creatures");
            var spoils=Spoils();
            Crystalback(spoils);
            AssetDatabase.SaveAssets();
        }
        catch(System.Exception e){Ok(false,"build threw "+e);}
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static Dictionary<string,ItemDefinition> Spoils()
    {
        var path=Copy("Spoils/CreatureSpoils.fbx");
        var meshes=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshFilter>().ToDictionary(m=>m.name);
        var made=new Dictionary<string,ItemDefinition>();
        foreach(var (key,id,title,kind,rarity,weight,value,stack,text) in new[]{
            ("CrystalbackScale","hollowdeep.crystalback.scale","Crystalback Scale",ItemKind.Material,"Uncommon",1.5f,18,8,"A slab of the Crystalback's flank armour. Hard as fired stone, and far lighter than it looks."),
            ("CrystalbackHorn","hollowdeep.crystalback.horn","Crystalback Horn",ItemKind.Material,"Rare",2.5f,55,4,"The crystal horn a Crystalback charges behind. It still hums faintly when struck."),
            ("CrystalFragment","hollowdeep.crystal.fragment","Crystal Fragment",ItemKind.Material,"Common",.4f,8,20,"A cluster broken off a Crystalback's ridge: the minerals it grazed, grown back out as crystal."),
            ("ResonantCore","hollowdeep.resonant.core","Resonant Core",ItemKind.Valuable,"Epic",1,140,2,"The glowing gland from a Crystalback's throat. It rings at the same pitch as resonant crystal seams.")})
        {
            var f=meshes[key];
            var root=new GameObject(title);
            root.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
            root.AddComponent<MeshRenderer>().sharedMaterials=f.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var bounds=f.sharedMesh.bounds;
            var box=root.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.1f);
            var rb=root.AddComponent<Rigidbody>();rb.mass=Mathf.Max(.3f,weight*.5f);rb.angularDamping=3;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var item=Asset<ItemDefinition>(Dir+key+".asset");
            item.id=id;item.displayName=title;item.category=kind;item.rarity=rarity;item.weight=weight;item.value=value;item.stackLimit=stack;item.description=text;
            root.AddComponent<LootItem>().SetData(item.Create());
            item.icon=PhaseXProps.Icon(root,key,Dir);
            item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+".prefab");
            Object.DestroyImmediate(root);
            made[key]=item;
        }
        Ok(made.Values.All(i=>i.worldPrefab && i.icon),"four creature spoils with pickups and icons (scale, horn, fragment, core)");
        return made;
    }
    static void Crystalback(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Crystalback/Crystalback.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Crystalback.asset");
        d.tribe=Tribe.Crystalback;d.title="Crystalback";d.hp=280;d.speed=3.7f;d.radius=.72f;d.height=1.9f;d.poise=58;d.poiseDecay=8;d.resist=.65f;d.carveSeconds=3.5f;
        d.sight=11;d.fov=140;d.memory=6;d.leash=22;d.patrol=1.4f;d.turnSpeed=120;d.hearing=.9f;d.darkSight=.7f;d.peripheral=30;d.reachOut=1.4f;
        d.groundSense=1.3f;d.fleeAt=.22f;d.fleeSeconds=7;d.territory=7.5f;d.warnSeconds=2.5f;d.warnRange=8;d.caution=.15f;d.fickle=.6f;
        d.finishGap=1.25f;d.finishUnarmed=false;d.executable=true;d.showHealth=true;d.concurrent=1;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=CreatureAnatomy.CrystalbackParts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Headbutt","Charge","Tailsweep","Quake","Bristle","Feed"};
        Ok(needed.All(names.Contains),$"Crystalback has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("Headbutt","HornTip",18,2.3f,.55f,.2f,.5f,.36f,1.4f),
            Move("Charge","HornTip",30,8.5f,.75f,.6f,.7f,.5f,1,Defense.None,6.5f,3.6f,40,6),
            Move("Tailsweep","ClubTip",20,2.9f,.6f,.25f,.55f,.45f,1.2f),
            Move("Quake","FootL",26,3.2f,.95f,.15f,.8f,1.6f,.9f,Defense.None,0,0,35,5),
            Move("Bristle","Crystal2",10,2.4f,.6f,.3f,.55f,1.3f,.6f,Defense.Either,0,0,60,6)};
        d.attacks[4].armorFrom=0;
        d.harvest=new[]{
            new Harvest{item=spoils["CrystalbackScale"],min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=spoils["CrystalFragment"],min=1,max=3,chance=.8f},
            new Harvest{item=spoils["CrystalbackHorn"],min=1,max=1,chance=.5f},
            new Harvest{item=spoils["ResonantCore"],min=1,max=1,chance=.25f}};
        var root=new GameObject("Crystalback");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var bones=visual.GetComponentsInChildren<Transform>().Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && Enumerable.Range(0,global::Crystalback.Ridge).All(i=>bones.Contains("Crystal"+i)),"every strike socket and ridge cluster is a bone");
        Vector3 B(string n)=>visual.GetComponentsInChildren<Transform>().First(t=>t.name==n).position;
        float length=B("HornTip").z-B("ClubTip").z,ridge=B("Crystal2").y,wide=Mathf.Abs(B("ShoulderL").x-B("ShoulderR").x);
        Ok(length>3 && length<4.2f && ridge>1.3f && ridge<1.9f && B("HornTip").z>0,$"a heavy quadruped facing forward: {length:0.00} m horn to club, ridge base {ridge:0.00} m up, shoulders {wide:0.00} m apart");
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=d.height;cap.center=Vector3.up*d.height*.5f;
        root.AddComponent<GroundSense>();root.AddComponent<global::Crystalback>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Crystalback.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback")==d && d.prefab,"the Crystalback loads as a creature");
        string[] cues={"CrystalbackIdle","CrystalbackAlert","CrystalbackHurt","CrystalbackStun","CrystalbackDeath","CrystalbackStep","Headbutt","Charge","Tailsweep","Quake","Bristle","CrystalBreak","Graze"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
}
