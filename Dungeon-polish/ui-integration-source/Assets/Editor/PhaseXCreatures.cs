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
        {"Quartz",("7fe0d6",0,.75f,.55f)},{"Gland",("62ffe9",0,.6f,2.2f)},{"Glint",("ffb347",0,.6f,1.6f)},{"Horn",("3a3530",0,.3f,0)},
        {"Pallor",("d8cfc4",0,.3f,0)},{"Membrane",("c97c86",0,.55f,.15f)},{"Pit",("3a2a30",0,.2f,0)},{"Ivory",("e8dcc0",0,.45f,0)},{"Nail",("4a4038",0,.4f,0)},{"Milk",("eef3f2",0,.8f,.2f)},
        {"Iron",("4a4f55",.85f,.4f,0)},{"Rust",("8a4a2a",.4f,.25f,0)},{"Stone",("7b7468",0,.15f,0)},{"Fitting",("b08a3c",.9f,.55f,0)},{"Furnace",("ff6a1a",0,.5f,3)},{"Soot",("1d1a18",.3f,.1f,0)},{"Steel",("6b7079",.9f,.5f,0)},
        {"Chitin",("3b3330",.1f,.55f,0)},{"Underside",("8c7a63",0,.3f,0)},{"Mineral",("262a33",.3f,.6f,0)},{"Amber",("e0a040",0,.7f,1.2f)},{"Lamp",("5ff2d8",0,.8f,2.5f)},{"Fang",("d9ccb0",0,.5f,0)},
        // The Iron Colossus's spoils (visual review: these six were missing, so the core, plate, joint, alloy, heart and
        // ember cluster were built in the magenta fallback).
        {"ColIron",("3e4349",.85f,.38f,0)},{"ColSoot",("1f1c1a",.3f,.12f,0)},{"Hollowsteel",("5d7180",.9f,.6f,0)},
        {"Alloy",("a8b6c4",.95f,.7f,.35f)},{"Ember",("ff7a24",0,.55f,2.4f)},{"Heart",("ff5a14",0,.6f,3)}};
    // Rebuild only the materials, from the table, without reimporting the creatures.  -executeMethod PhaseXCreatures.Recolour
    public static void Recolour()
    {
        int n=0;
        foreach(var path in AssetDatabase.FindAssets("t:Material",new[]{Dir.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m || !m.name.StartsWith("Creature"))continue;
            string key=m.name.Substring("Creature".Length);
            if(!Colours.ContainsKey(key))continue;
            var before=m.GetColor("_BaseColor");
            if(before!=new Color(1,0,1,1))continue;   // only the magenta fallbacks
            var shell=new Material(m){name=key};
            Paint(shell);n++;
            Debug.Log("X recoloured "+m.name+" -> "+m.GetColor("_BaseColor"));
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"X recolour done {n}");
        EditorApplication.Exit(0);
    }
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
        id=id,flank=id is "Tailsweep" or "BodySweep",socket=socket,damage=dmg,reach=reach,minimum=minimum,startup=start,active=active,recovery=recovery,radius=radius,weight=weight,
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
            Burrower(spoils);
            Sentinel(spoils);
            Deepcrawler(spoils);
            Colossus(spoils);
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
            ("ResonantCore","hollowdeep.resonant.core","Resonant Core",ItemKind.Valuable,"Epic",1,140,2,"The glowing gland from a Crystalback's throat. It rings at the same pitch as resonant crystal seams."),
            ("BurrowerClaw","hollowdeep.burrower.claw","Burrower Claw",ItemKind.Material,"Uncommon",.6f,22,8,"A hooked digging claw. It parts packed earth like cloth, and it does the same to leather."),
            ("BurrowerHide","hollowdeep.burrower.hide","Burrower Hide",ItemKind.Material,"Common",1.2f,12,6,"Pale, tough hide that has never seen light. Supple, and it muffles sound."),
            ("SensoryFrill","hollowdeep.burrower.frill","Sensory Frill",ItemKind.Material,"Rare",.2f,45,6,"One of the pink fans a Burrower feels the rock with. Held to a wall, it still twitches at footsteps."),
            ("SentinelPlate","hollowdeep.sentinel.plate","Sentinel Plate",ItemKind.Material,"Uncommon",4,30,4,"A riveted plate off a Foundry Sentinel. The iron is older than any smithy that could forge it now."),
            ("FurnaceCore","hollowdeep.sentinel.core","Furnace Core",ItemKind.Valuable,"Epic",2,160,2,"The coal at a Sentinel's heart, still burning in its soot-black cage. Warm to hold, and it never goes out."),
            ("BrassFittings","hollowdeep.sentinel.fittings","Brass Fittings",ItemKind.Material,"Common",.5f,10,20,"Bolts, collars and pins from a Sentinel's joints. Good brass; any smith will take it."),
            ("CrawlerCarapace","hollowdeep.deepcrawler.carapace","Crawler Carapace",ItemKind.Material,"Uncommon",1.4f,24,6,"A back plate off a Deepcrawler, half shell and half stone. Light, and it turns a blade."),
            ("CrawlerMandible","hollowdeep.deepcrawler.mandible","Crawler Mandible",ItemKind.Material,"Common",.3f,10,10,"A hooked jaw. Still sharp enough to cut a careless thumb."),
            ("LampEye","hollowdeep.deepcrawler.eye","Lamp Eye",ItemKind.Valuable,"Rare",.1f,70,8,"One of a Deepcrawler's four eyes. It keeps a faint teal light for days."),
            ("ColossusCore","hollowdeep.colossus.core","Colossus Core",ItemKind.Valuable,"Legendary",6,600,1,"The Iron Colossus's furnace in its cage. It has burned since before the foundry had a name, and it is burning still."),
            ("FurnaceHeart","hollowdeep.colossus.heart","Ancient Furnace Heart",ItemKind.Valuable,"Epic",2,320,1,"A heart of slag and soot from deep inside the Colossus. Hold it and you feel it beat."),
            ("HollowsteelPlate","hollowdeep.colossus.plate","Hollowsteel Plate",ItemKind.Material,"Rare",5,90,4,"A plate of the Colossus's armour: pale steel, lighter than iron and harder than any forged since."),
            ("JointFragment","hollowdeep.colossus.joint","Mechanical Joint Fragment",ItemKind.Material,"Uncommon",1.5f,35,8,"A toothed gear from one of its great joints, the axle snapped. The teeth are still true."),
            ("EmberstoneCluster","hollowdeep.colossus.emberstone","Emberstone Cluster",ItemKind.Material,"Rare",1,60,10,"Stone that grew in the furnace's heat, ember crystals pushing through it. It stays warm for weeks."),
            ("ResonantAlloy","hollowdeep.colossus.alloy","Resonant Alloy",ItemKind.Material,"Epic",1.2f,150,6,"An ingot of the violet-sheened metal its frame was cast in. It rings like a bell when set down.")})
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
        Ok(made.Values.All(i=>i.worldPrefab && i.icon),"nineteen creature spoils with pickups and icons (Crystalback, Burrower, Sentinel, Deepcrawler and the Iron Colossus)");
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
        d.sight=11;d.fov=140;d.memory=6;d.leash=22;d.patrol=1.4f;d.turnSpeed=120;d.hearing=.9f;d.darkSight=.85f;d.peripheral=30;d.reachOut=1.4f;
        d.groundSense=1.3f;d.fleeAt=.22f;d.fleeSeconds=7;d.territory=7.5f;d.warnSeconds=2.5f;d.warnRange=6;d.caution=.15f;d.fickle=.6f;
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
            Move("Quake","FootL",26,3f,.95f,.15f,.8f,1.6f,.9f,Defense.None,0,0,35,5),
            Move("Bristle","Crystal2",10,1.8f,.6f,.3f,.55f,1.3f,.6f,Defense.Either,0,0,60,6)};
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
        root.AddComponent<GroundSense>();root.AddComponent<global::Crystalback>();root.AddComponent<CrystalRivalry>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Crystalback.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback")==d && d.prefab,"the Crystalback loads as a creature");
        string[] cues={"CrystalbackIdle","CrystalbackAlert","CrystalbackHurt","CrystalbackStun","CrystalbackDeath","CrystalbackStep","Headbutt","Charge","Tailsweep","Quake","Bristle","CrystalBreak","Graze"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
    static void Deepcrawler(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Deepcrawler/Deepcrawler.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Deepcrawler.asset");
        d.tribe=Tribe.Deepcrawler;d.title="Deepcrawler";d.hp=170;d.speed=5;d.radius=.45f;d.height=.75f;d.poise=30;d.poiseDecay=9;d.resist=.3f;d.carveSeconds=3;
        d.sight=8;d.fov=200;d.memory=5;d.leash=22;d.patrol=1.2f;d.turnSpeed=320;d.hearing=1.1f;d.darkSight=.95f;d.peripheral=50;d.reachOut=1.3f;
        d.groundSense=.6f;d.fleeAt=0;d.fleeSeconds=0;d.territory=0;d.warnSeconds=0;d.warnRange=0;d.caution=.1f;d.fickle=.3f;
        d.finishGap=1.2f;d.finishUnarmed=true;d.executable=true;d.showHealth=true;d.concurrent=1;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=CreatureAnatomy.DeepcrawlerParts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Hang","Climb","Drop","Descend","Lash","BodySweep","Flurry","Curl"};
        Ok(needed.All(names.Contains),$"Deepcrawler has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("Lash","MawTip",15,3.6f,.5f,.2f,.55f,.38f,1.3f,Defense.Either,2.4f,1.6f,0,2.5f),
            Move("BodySweep","TailTip",14,2.4f,.55f,.25f,.6f,.6f,1),
            Move("Flurry","MawTip",7,1.9f,.45f,.75f,.6f,.35f,1.1f),
            Move("Curl","Croup",4,1.2f,.3f,1.1f,.5f,1f,.4f,Defense.Either,0,0,100,6),
            Move("Descend","MawTip",24,2.8f,.15f,.25f,.75f,.9f,0,Defense.None,0,0,30,1)};
        d.attacks[3].armorFrom=0;d.attacks[3].push=2.5f;
        d.harvest=new[]{
            new Harvest{item=spoils["CrawlerMandible"],min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=spoils["CrawlerCarapace"],min=1,max=3,chance=.8f},
            new Harvest{item=spoils["LampEye"],min=1,max=2,chance=.3f}};
        var root=new GameObject("Deepcrawler");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var all=visual.GetComponentsInChildren<Transform>();
        var bones=all.Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && Enumerable.Range(0,5).All(n=>bones.Contains("Shin"+n+"L") && bones.Contains("Shin"+n+"R")),"every strike socket and all ten legs are bones");
        Vector3 B(string n)=>all.First(t=>t.name==n).position;
        float length=B("MawTip").z-B("TailTip").z,back=B("Croup").y;
        Ok(length>2.6f && length<3.6f && back>.3f && back<.6f && B("MawTip").z>0,$"a long low segmented body facing forward: {length:0.00} m jaw to tail, back {back:0.00} m up");
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=Mathf.Max(d.height,d.radius*2);cap.center=Vector3.up*cap.height*.5f;
        root.AddComponent<GroundSense>();root.AddComponent<global::Deepcrawler>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Deepcrawler.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Deepcrawler")==d && d.prefab,"the Deepcrawler loads as a creature");
        string[] cues={"DeepcrawlerIdle","DeepcrawlerAlert","DeepcrawlerHurt","DeepcrawlerStun","DeepcrawlerDeath","DeepcrawlerStep","DeepcrawlerWarn","Lash","BodySweep","Flurry","Curl","Descend","Climb"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, skitter, warning hiss, climbing and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
    // Phase X milestone 14: the Iron Colossus, Hollowdeep's boss, raised in the Eternal Foundry (IronColossus.cs).
    static void Colossus(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Colossus/Colossus.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Colossus.asset");
        // Enormous and deliberate: slow to turn, very hard to stagger, sees the whole hall.
        d.tribe=Tribe.Colossus;d.title=IronColossus.Title;d.hp=2600;d.speed=2.4f;d.radius=1.6f;d.height=6.5f;d.poise=520;d.poiseDecay=14;d.resist=.9f;d.carveSeconds=6;
        d.sight=34;d.fov=220;d.memory=40;d.leash=48;d.patrol=0;d.turnSpeed=55;d.hearing=1.4f;d.darkSight=1;d.peripheral=60;d.reachOut=1.6f;
        d.groundSense=0;d.fleeAt=0;d.fleeSeconds=0;d.territory=0;d.warnSeconds=0;d.warnRange=0;d.caution=0;d.fickle=0;
        d.finishGap=1.4f;d.finishUnarmed=false;d.executable=false;d.showHealth=false;d.concurrent=2;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=CreatureAnatomy.ColossusParts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Dormant","Stir","Rise","Breach","BreachIdle","BreachWalk","BreachRun","ColossusBarrage","ColossusEruption","ColossusCharge","ColossusRuin","ColossusDischarge","ColossusOverdrive","ColossusLastFurnace","ColossusHammer","ColossusSweep","ColossusAdvance","ColossusFaultline","ColossusAssembly","ColossusArmor"};
        Ok(needed.All(names.Contains),$"the Colossus has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("ColossusHammer","HammerTip",42,4.4f,1.75f,.25f,1.0f,1.5f,1.2f,Defense.Either,0,0,60,5),
            Move("ColossusSweep","ClawTip",30,5.2f,1.25f,.45f,1.0f,1.3f,1.1f,Defense.Either,0,0,40,5),
            Move("ColossusAdvance","ClawTip",34,10,2.6f,.4f,.6f,1.3f,.8f,Defense.Either,6,4.5f,60,10),
            Move("ColossusFaultline","HammerTip",36,7.5f,1.6f,.35f,1.0f,2.2f,.8f,Defense.None,0,2.5f,50,9),
            Move("ColossusAssembly","HammerTip",30,4.6f,3.5f,.35f,1.15f,1.6f,.7f,Defense.Either,0,0,40,12),
            Move("ColossusArmor","PlateC",6,3.2f,.6f,1.6f,.6f,2f,.5f,Defense.Either,0,0,95,10)};
        d.attacks[5].armorFrom=0;d.attacks[5].push=3;
        // The hammer throws whoever it lands on; once the advance is under way it barely turns (section 53).
        d.attacks[0].push=6;d.attacks[2].turn=6;
        // Phase II, "The Uncontained Furnace" (sections 59-67): held back (weight 0) until the Furnace Breach brings them out.
        // Each blow's defences: thermal hazards (barrage, eruption, discharge, the Last Furnace) cannot be blocked or
        // parried and are dodged or outrun; the physical ones (charge, ruin, overdrive) can be blocked and parried. All
        // carry hyperarmour against light blows. Their hazards are dealt by IronColossus, not by these contacts.
        var two=new[]{
            Move("ColossusBarrage","Core",1,22,1.0f,1.9f,.7f,.05f,1,Defense.None,0,4,70,8),
            Move("ColossusEruption","Core",1,9,2.35f,.5f,.75f,.05f,1,Defense.None,0,0,90,9),
            Move("ColossusCharge","ClawTip",40,16,.9f,1.4f,1.1f,1.4f,1,Defense.Either,14,6,80,9),
            Move("ColossusRuin","HammerTip",34,5.5f,1.85f,.3f,1.05f,1.6f,1,Defense.Either,0,0,60,10),
            Move("ColossusDischarge","Core",1,20,1.9f,1.4f,.9f,.05f,1,Defense.None,0,5,80,10),
            Move("ColossusOverdrive","ClawTip",30,4.6f,3.3f,.25f,2.45f,1.6f,1,Defense.Either,0,0,50,12),
            Move("ColossusLastFurnace","HammerTip",50,24,6.4f,.3f,1.3f,2,1,Defense.None,0,0,120,40)};
        foreach(var m in two){m.weight=0;m.armorFrom=0;}
        two[2].turn=4;two[2].push=7;two[6].turn=0;
        d.attacks=d.attacks.Concat(two).ToArray();
        d.harvest=new[]{
            new Harvest{item=spoils["ColossusCore"],min=1,max=1,chance=1,guaranteed=true},
            new Harvest{item=spoils["FurnaceHeart"],min=1,max=1,chance=1,guaranteed=true},
            new Harvest{item=spoils["HollowsteelPlate"],min=1,max=2,chance=1},
            new Harvest{item=spoils["JointFragment"],min=2,max=4,chance=1},
            new Harvest{item=spoils["EmberstoneCluster"],min=2,max=4,chance=1},
            new Harvest{item=spoils["ResonantAlloy"],min=1,max=2,chance=.6f},
            new Harvest{item=spoils["BrassFittings"],min=4,max=8,chance=1}};
        var root=new GameObject("Colossus");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var all=visual.GetComponentsInChildren<Transform>();
        var bones=all.Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && new[]{"PlateC","PlateL","PlateR","PlateB","Core","StackL","StackR"}.All(bones.Contains),"every strike socket, plate, stack and the furnace core are bones");
        Vector3 B(string n)=>all.First(t=>t.name==n).position;
        float tall=B("Head").y,reach=Mathf.Abs(B("HammerTip").x-B("ClawTip").x);
        Ok(tall>5 && tall<6.2f && reach>3.4f && B("PlateC").z>B("Core").z && B("PlateB").z<B("Core").z,$"a towering construct facing forward: cab {tall:0.00} m up, hammer and claw {reach:0.00} m apart");
        // The furnace light: banked while it sleeps, roaring once it wakes.
        var lamp=new GameObject("Furnace light").AddComponent<Light>();
        lamp.transform.SetParent(all.First(t=>t.name=="Core"),false);lamp.transform.localPosition=Vector3.zero;
        lamp.type=LightType.Point;lamp.color=new Color(1,.5f,.18f);lamp.range=12;lamp.intensity=.5f;lamp.shadows=LightShadows.None;
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=d.height;cap.center=Vector3.up*d.height*.5f;
        root.AddComponent<IronColossus>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Colossus.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Colossus")==d && d.prefab,"the Colossus loads as a creature");
        // It is the Hollowdeep's boss: a boss site accepted there raises it in place of Kista's sovereign.
        var biome=Resources.Load<BiomeDefinition>("World/HollowdeepBiome");
        biome.boss=d;EditorUtility.SetDirty(biome);
        Ok(biome.boss==d && biome.flames.Length>=3,"the Hollowdeep raises the Colossus as its boss");
        string[] cues={"ColossusIdle","ColossusAlert","ColossusHurt","ColossusStun","ColossusDeath","ColossusStep","ColossusWake","ColossusStir","ColossusHammer","ColossusSweep","ColossusAdvance","ColossusFaultline","ColossusAssembly","ColossusArmor","ColossusPlateBreak","FoundryRumble","ColossusBreach","ColossusBreachIdle","ColossusBarrage","MoltenSplash","ColossusEruption","ColossusCharge","ColossusRuin","DebrisFall","ColossusDischarge","ColossusOverdrive","ColossusLastFurnace","FurnaceWarning"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread, waking, stirring, plates, every attack and the foundry's rumble have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
    static void Sentinel(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Sentinel/Sentinel.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Sentinel.asset");
        // Slow, heavy, hard to stagger; its eye is a furnace slit and it sees in the dark as well as in light.
        d.tribe=Tribe.Sentinel;d.title="Foundry Sentinel";d.hp=360;d.speed=3.1f;d.radius=.7f;d.height=2.6f;d.poise=90;d.poiseDecay=6;d.resist=.85f;d.carveSeconds=4;
        d.sight=9;d.fov=120;d.memory=7;d.leash=20;d.patrol=0;d.turnSpeed=100;d.hearing=1.1f;d.darkSight=1;d.peripheral=20;d.reachOut=1.2f;
        d.groundSense=0;d.fleeAt=0;d.fleeSeconds=0;d.territory=0;d.warnSeconds=0;d.warnRange=0;d.caution=0;d.fickle=0;
        d.finishGap=1.4f;d.finishUnarmed=false;d.executable=true;d.showHealth=true;d.concurrent=1;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=CreatureAnatomy.SentinelParts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Dormant","Wake","Hammerfall","ArmSweep","Bulwark","Slam","Vent","Advance"};
        Ok(needed.All(names.Contains),$"Sentinel has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("Hammerfall","FistTipL",28,2.7f,1.03f,.08f,.8f,.55f,1.2f,Defense.Either,0,1.2f),
            Move("ArmSweep","FistTipR",22,2.4f,.7f,.25f,.65f,.5f,1.2f),
            Move("Bulwark","PlateC",6,1.8f,.4f,.9f,.5f,.8f,.7f,Defense.Either,0,0,95,7),
            Move("Slam","FistTipL",26,3.4f,.95f,.15f,.85f,1.8f,.9f,Defense.None,0,0,40,6),
            Move("Vent","Vent",14,2.4f,.7f,.7f,.7f,1.6f,.8f,Defense.None,0,0,0,7),
            Move("Advance","FistTipL",20,6.5f,.6f,1.2f,.8f,.6f,.8f,Defense.None,4.5f,2.5f,50,8)};
        d.attacks[2].armorFrom=0;d.attacks[2].push=3;
        d.harvest=new[]{
            new Harvest{item=spoils["BrassFittings"],min=2,max=4,chance=1,guaranteed=true},
            new Harvest{item=spoils["SentinelPlate"],min=1,max=1,chance=.6f},
            new Harvest{item=spoils["FurnaceCore"],min=1,max=1,chance=.3f}};
        var root=new GameObject("Sentinel");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var all=visual.GetComponentsInChildren<Transform>();
        var bones=all.Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && global::Sentinel.PlateBones.All(bones.Contains) && bones.Contains("Core"),"every strike socket, plate and the furnace core are bones");
        Vector3 B(string n)=>all.First(t=>t.name==n).position;
        float tall=B("Skull").y,wide=Mathf.Abs(B("FistTipL").x-B("FistTipR").x);
        Ok(tall>2.1f && tall<2.8f && wide>1.3f && B("Vent").z>B("Core").z,$"a hulking construct facing forward: head {tall:0.00} m up, fists {wide:0.00} m apart");
        // The furnace light: banked while it sleeps, bright when it wakes.
        var lamp=new GameObject("Furnace light").AddComponent<Light>();
        lamp.transform.SetParent(all.First(t=>t.name=="Core"),false);lamp.transform.localPosition=Vector3.zero;
        lamp.type=LightType.Point;lamp.color=new Color(1,.5f,.2f);lamp.range=4;lamp.intensity=.4f;lamp.shadows=LightShadows.None;
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=d.height;cap.center=Vector3.up*d.height*.5f;
        root.AddComponent<global::Sentinel>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Sentinel.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Sentinel")==d && d.prefab,"the Sentinel loads as a creature");
        string[] cues={"SentinelIdle","SentinelAlert","SentinelHurt","SentinelStun","SentinelDeath","SentinelStep","SentinelWake","Hammerfall","ArmSweep","Bulwark","Slam","Vent","Advance","PlateBreak"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread, waking, plates and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
    static void Burrower(Dictionary<string,ItemDefinition> spoils)
    {
        var path=Copy("Burrower/Burrower.fbx");
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        importer.importAnimation=true;importer.resampleCurves=true;importer.globalScale=1;importer.useFileScale=true;
        importer.SaveAndReimport();
        var d=Asset<MonsterDefinition>(Dir+"Burrower.asset");
        // Nearly blind: it sees only what is almost touching it, and hunts by what it feels through the floor.
        d.tribe=Tribe.Burrower;d.title="Burrower";d.hp=150;d.speed=5.4f;d.radius=.42f;d.height=1.25f;d.poise=26;d.poiseDecay=10;d.resist=.25f;d.carveSeconds=2.5f;
        d.sight=2.2f;d.fov=200;d.memory=3.5f;d.leash=28;d.patrol=1.6f;d.turnSpeed=300;d.hearing=.55f;d.darkSight=1;d.peripheral=60;d.reachOut=1.5f;
        d.groundSense=2.6f;d.fleeAt=.15f;d.fleeSeconds=4;d.territory=0;d.warnSeconds=0;d.warnRange=0;d.caution=.25f;d.fickle=.2f;
        d.finishGap=1.2f;d.finishUnarmed=true;d.executable=true;d.showHealth=true;d.concurrent=1;d.callRange=0;d.thief=false;d.stalk=0;d.ambush=0;
        d.parts=CreatureAnatomy.BurrowerParts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var names=d.clips.Select(c=>c.name.Split('|')[^1]).ToHashSet();
        string[] needed={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead",
            "Spring","Rake","Creep","Erupt","Maul","Burrow","Emerge"};
        Ok(needed.All(names.Contains),$"Burrower has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!names.Contains(n)))})");
        d.attacks=new[]{
            Move("Spring","MuzzleTip",16,5.5f,.7f,.3f,.65f,.4f,1.2f,Defense.Either,4.2f,2.4f,0,3.5f),
            Move("Rake","ClawR",12,1.9f,.42f,.18f,.42f,.32f,1.4f),
            Move("Creep","ClawL",9,1.8f,.4f,.45f,.5f,.5f,.8f),
            Move("Erupt","MuzzleTip",22,2.6f,.25f,.25f,.7f,.9f,0,Defense.None,0,0,30,1),
            Move("Maul","ClawL",20,2.1f,.75f,.2f,.7f,.6f,.7f,Defense.Either,0,0,20,5)};
        d.attacks[1].stagger=.5f;
        d.harvest=new[]{
            new Harvest{item=spoils["BurrowerHide"],min=1,max=2,chance=1,guaranteed=true},
            new Harvest{item=spoils["BurrowerClaw"],min=1,max=3,chance=.85f},
            new Harvest{item=spoils["SensoryFrill"],min=1,max=1,chance=.35f}};
        var root=new GameObject("Burrower");
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var bones=visual.GetComponentsInChildren<Transform>().Select(t=>t.name).ToHashSet();
        Ok(d.attacks.All(a=>bones.Contains(a.socket)) && bones.Contains("FrillL") && bones.Contains("FrillR"),"every strike socket and both frills are bones");
        Vector3 B(string n)=>visual.GetComponentsInChildren<Transform>().First(t=>t.name==n).position;
        float length=B("MuzzleTip").z-B("TailTip").z,back=B("Withers").y;
        Ok(length>2.4f && length<3.4f && back>.9f && back<1.3f && B("MuzzleTip").z>0,$"a low long digger facing forward: {length:0.00} m snout to tail, back {back:0.00} m up");
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;
        root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=d.height;cap.center=Vector3.up*d.height*.5f;
        root.AddComponent<GroundSense>();root.AddComponent<global::Burrower>();
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"Burrower.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Burrower")==d && d.prefab,"the Burrower loads as a creature");
        string[] cues={"BurrowerIdle","BurrowerAlert","BurrowerHurt","BurrowerStun","BurrowerDeath","BurrowerStep","Spring","Rake","Creep","Erupt","Maul","Dig"};
        var clips=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        Ok(cues.All(clips.Contains),"its voice, tread, digging and every attack have their own sounds ("+string.Join(",",cues.Where(c=>!clips.Contains(c)))+" missing)");
    }
}
