using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// What lives in the Drowned Cathedral. The models, textures and clips lie ready in Resources/World/Cathedral/Creatures (made by
// Art/Cathedral/Creatures); this makes creatures of them - materials, definitions, prefabs, spoils, the trident the Sea Bishop
// leaves behind, the baked poses a player build needs - and, when all of it is there, puts the cathedral on the expedition table.
//   Dungeon > Drowned Cathedral > Import everything      (batch: -executeMethod CathedralBestiary.Everything): the kit, then this
//   Dungeon > Drowned Cathedral > Import creatures       (batch: -executeMethod CathedralBestiary.Build): this alone, after the kit
// Every blow comes from Art/Cathedral/Creatures/moves.json, which the clips were made from too.
public static partial class CathedralBestiary
{
    public const string Dir="Assets/Resources/World/Cathedral/Creatures/",Moves="Art/Cathedral/Creatures/moves.json";
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"CATHEDRAL PASS ":"CATHEDRAL FAIL ")+what);}

    [MenuItem("Dungeon/Drowned Cathedral/Import everything",false,0)]
    public static void Everything(){int bad=CathedralBuild.Bring()+Bring();if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);}
    [MenuItem("Dungeon/Drowned Cathedral/Import creatures")]
    public static void Build(){int bad=Bring();if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);}
    static int Bring()
    {
        count=errors=0;painted.Clear();
        try
        {
            if(!Directory.Exists(Dir))throw new DirectoryNotFoundException(Dir+": the models are missing from this copy");
            AssetDatabase.Refresh();book=JsonUtility.FromJson<Book>(File.ReadAllText(Moves));
            var spoils=Spoils();
            // Lightest first, as every biome has them (DenRules); the room itself decides who keeps it (CathedralDens).
            var kinds=new[]{Votive(spoils),Relicback(spoils),Penitent(spoils),SluiceEel(spoils),VigilSaint(spoils)};
            // Nobody dens with this one: it is in the statues (VigilSaint.cs).
            var inside=Immured(spoils);Statues();
            var bishop=Bishop(spoils);var crab=Crab(spoils);
            AssetDatabase.SaveAssets();
            foreach(var path in MonsterPoseBake.Paths.Where(p=>p.StartsWith("World/Cathedral/")))MonsterPoseBake.Bake(path);
            Sounds();Chart(kinds,crab,bishop,spoils);Ok(inside && inside.prefab,"there is something in the Vigil Saints");
            AssetDatabase.SaveAssets();
        }
        catch(System.Exception e){Ok(false,"the import stopped: "+e);}
        Debug.Log($"CATHEDRAL creatures: {count} checks, {errors} failures");return errors;
    }

    // ---- Blows ------------------------------------------------------------------------------------------------------------
    [System.Serializable] sealed class Blow{public string id,socket,defense;public int damage;public float reach,startup,active,recovery,radius,weight,advance,minimum,armor,cooldown,push,turn;public bool free;}
    [System.Serializable] sealed class Book{public Blow[] SeaBishop,Crab,Relicback,Penitent,VigilSaint,Immured,SluiceEel,Votive;}
    static Book book;
    // free: the clip carries no contact of its own; the creature's script deals whatever it does (a wave, a column of water, a bell).
    static MonsterStrike[] Strikes(Blow[] list,bool great=false,bool natural=false)=>list.Select(b=>new MonsterStrike{
        id=b.id,socket=b.socket,damage=b.damage,reach=b.reach,minimum=b.minimum,startup=b.startup,active=b.active,recovery=b.recovery,radius=b.radius,weight=b.weight,
        defense=b.defense=="None"?Defense.None:Defense.Either,blockable=b.defense!="None",clash=b.defense=="None" || natural?0:1.4f,
        advance=b.advance,armor=b.armor,armorFrom=great?0:.35f,stagger=b.damage>=18?1:.4f,push=b.push>0?b.push:b.damage*.07f,turn=b.turn>0?b.turn:35,cooldown=b.cooldown,targets=b.free?0:~0}).ToArray();

    // ---- Surfaces -----------------------------------------------------------------------------------------------------------
    // Every sheet: whether it is thin (both faces are drawn), cut out by its alpha (hair), and how brightly its glow map burns.
    const float Cutoff=.42f;
    static readonly Dictionary<string,(bool thin,bool cut,float glow)> sheets=new(){
        {"Bishop_Flesh",(false,false,0)},{"Bishop_Tail",(true,false,0)},{"Bishop_Eye",(false,false,1.8f)},{"Bishop_Dress",(true,false,0)},{"Bishop_Hair",(true,true,0)},
        {"Crab_Shell",(true,false,1.4f)},{"Crab_Chapel",(false,false,2.4f)},{"Relicback_Shell",(true,false,1.2f)},{"Relicback_Vessel",(false,false,1.2f)},{"Penitent_Robe",(true,false,2.4f)},
        {"Immured_Flesh",(false,false,.7f)},{"Immured_Wraps",(true,false,0)},{"Immured_Relics",(false,false,1.2f)},{"Immured_Hair",(false,true,0)},{"Saint_Stone",(false,false,1)},{"Saint_Head",(false,false,1)},
        {"SluiceEel_Skin",(true,false,1.6f)},{"Votive_Glass",(true,false,1.5f)},{"Spoils_Own",(true,false,1.4f)}};
    static readonly Dictionary<string,Material> painted=new();
    static Texture2D Tex(string sheet,string map,bool cut)
    {
        var path=new[]{".jpg",".png"}.Select(e=>Dir+sheet+"_"+map+e).FirstOrDefault(File.Exists);
        if(path==null)return null;
        var t=(TextureImporter)AssetImporter.GetAtPath(path);
        var type=map=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;bool colour=map is "Color" or "Glow" or "Soil",alpha=map=="Mask" || cut && map=="Color",hair=cut && map=="Color";
        if(t.textureType!=type || t.sRGBTexture!=colour || t.maxTextureSize!=4096 || t.anisoLevel!=4 || t.textureCompression!=TextureImporterCompression.CompressedHQ || (t.alphaSource==TextureImporterAlphaSource.FromInput)!=alpha || t.mipMapsPreserveCoverage!=hair)
        {
            t.textureType=type;t.sRGBTexture=colour;t.maxTextureSize=4096;t.mipmapEnabled=true;t.anisoLevel=4;t.wrapMode=TextureWrapMode.Repeat;t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.alphaSource=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;t.alphaIsTransparency=hair;t.mipMapsPreserveCoverage=hair;t.alphaTestReferenceValue=Cutoff;
            t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Mask: red how metallic, green how much of the sky reaches it, alpha how smooth. One picture serves both of the shader's slots.
    static Material Skin(string sheet,string called=null,Color? tint=null)
    {
        called??=sheet;if(painted.TryGetValue(called,out var had))return had;if(sheet=="Immured_Lava")return Lava();
        if(!sheets.TryGetValue(sheet,out var how)){Ok(false,"no surface called "+sheet);return null;}
        var path=Dir+called+".mat";var lit=Shader.Find("Universal Render Pipeline/Lit");var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(lit);AssetDatabase.CreateAsset(m,path);}
        m.shader=lit;
        void Map(string slot,string key,Texture t){m.SetTexture(slot,t);if(t)m.EnableKeyword(key);else m.DisableKeyword(key);}
        var colour=Tex(sheet,"Color",how.cut);var mask=Tex(sheet,"Mask",false);var glow=how.glow>0?Tex(sheet,"Glow",false):null;
        m.SetTexture("_BaseMap",colour);m.SetColor("_BaseColor",tint??Color.white);
        Map("_BumpMap","_NORMALMAP",Tex(sheet,"Normal",false));m.SetFloat("_BumpScale",1);
        Map("_MetallicGlossMap","_METALLICSPECGLOSSMAP",mask);m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",0);
        Map("_OcclusionMap","_OCCLUSIONMAP",mask);m.SetFloat("_OcclusionStrength",1);
        Map("_EmissionMap","_EMISSION",glow);m.SetColor("_EmissionColor",glow?(tint??Color.white)*how.glow:Color.black);m.globalIlluminationFlags=glow?MaterialGlobalIlluminationFlags.RealtimeEmissive:MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        m.SetFloat("_Cull",how.thin?0:2);m.doubleSidedGI=how.thin;
        m.SetFloat("_AlphaClip",how.cut?1:0);m.SetFloat("_Cutoff",Cutoff);
        if(how.cut){m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;}
        else{m.DisableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","Opaque");m.renderQueue=-1;}
        if(!colour || !mask)Ok(false,called+" has no colour or no mask");
        EditorUtility.SetDirty(m);return painted[called]=m;
    }

    // ---- Assets ---------------------------------------------------------------------------------------------------------------
    // The asset as if new, in its old place: whatever pointed at it still does.
    static T Fresh<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        var blank=ScriptableObject.CreateInstance<T>();EditorUtility.CopySerialized(blank,value);Object.DestroyImmediate(blank);value.name=Path.GetFileNameWithoutExtension(path);
        EditorUtility.SetDirty(value);return value;
    }
    static GameObject Model(string file,bool moves,bool still=false)
    {
        var path=Dir+file+".fbx";var i=AssetImporter.GetAtPath(path) as ModelImporter;if(!i)throw new FileNotFoundException(path);
        i.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;i.importCameras=i.importLights=i.importBlendShapes=false;i.globalScale=1;i.useFileScale=true;
        i.animationType=moves?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;i.importAnimation=moves;
        if(moves)
        {
            i.avatarSetup=ModelImporterAvatarSetup.NoAvatar;i.resampleCurves=true;
            // A tail or a leg is ten joints long: what a curve is allowed to be off by adds up to the tip.
            i.animationCompression=ModelImporterAnimationCompression.KeyframeReduction;i.animationRotationError=.1f;i.animationPositionError=.1f;i.animationScaleError=.5f;
        }
        else i.isReadable=!still;
        i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
    static string Plain(string name)=>name.Split('.')[0];

    // ---- Spoils ----------------------------------------------------------------------------------------------------------------
    static Dictionary<string,ItemDefinition> Spoils()
    {
        var meshes=Model("Spoils",false).GetComponentsInChildren<MeshFilter>().ToDictionary(m=>Plain(m.name));
        var made=new Dictionary<string,ItemDefinition>();
        foreach(var (key,mesh,id,title,kind,rarity,weight,value,stack,text) in new[]{
            ("RoseGlass","RoseGlass","rose.glass","Shard of Rose Glass",ItemKind.Valuable,"Uncommon",.8f,34,8,"A piece of a drowned window, its lead still round it. Hold it up and the light through it is a colour nobody mixes any more."),
            ("BellBronze","BellBronze","bell.bronze","Drowned Bronze",ItemKind.Material,"Rare",5,90,4,"A piece off the rim of a great bell. Struck, it still gives the note, a long way down."),
            ("RelicCup","RelicCup","relic.cup","Drowned Ciborium",ItemKind.Valuable,"Rare",2,120,2,"A covered cup from the altar, gilt under the barnacles. Something has been living in it."),
            ("SaintHand","SaintHand","saint.hand","Marble Hand",ItemKind.Valuable,"Rare",3,75,4,"The hand of a statue, broken off at the wrist. The fingers are not as the sculptor left them."),
            ("GoldSeam","GoldSeam","saint.seam","Gilded Seam",ItemKind.Material,"Epic",.4f,130,6,"The gold a broken saint was mended with. It keeps the shape of the crack."),
            ("RelicbackClaw","RelicbackClaw","relicback.claw","Relicback Claw",ItemKind.Material,"Common",.4f,12,12,"The big claw of a hermit crab, glazed like a pot. It closes on its own when it is wet."),
            ("PenitentCandle","PenitentCandle","penitent.candle","Penitent's Candle",ItemKind.Material,"Common",.3f,10,12,"A stub of tallow that burned for years under the sea. Lit at the feet of a saint it keeps the vigil for you, for about two minutes: whatever stands there cannot move while it burns."),
            ("KnottedCord","KnottedCord","penitent.cord","Knotted Cord",ItemKind.Material,"Uncommon",.1f,26,10,"A rope girdle with a knot for every vow. The last knots were tied by somebody in a hurry."),
            ("EelSkin","EelSkin","eel.skin","Sluice Eel Skin",ItemKind.Material,"Common",.8f,14,8,"A length of black skin as slick as oil. Water has never once stayed on it."),
            ("ColdLight","ColdLight","eel.light","Cold Light",ItemKind.Valuable,"Rare",.1f,48,8,"One of the lamps from an eel's side, in its bead of jelly. It goes on shining for a week."),
            ("VotiveHeart","VotiveHeart","votive.heart","Votive Heart",ItemKind.Valuable,"Uncommon",.1f,40,8,"What burned in a votive. It is not hot and there is nothing in it."),
            ("StingingThread","StingingThread","votive.thread","Stinging Thread",ItemKind.Material,"Common",.05f,9,20,"A coil of clear thread. Handle it dry."),
            ("CrusherTip","CrusherTip","bishop.crusher","Crusher Tip",ItemKind.Material,"Rare",4,85,4,"The point of the great claw of the Walking Chapel. It broke a pier before it broke off."),
            ("BlackPearl","BlackPearl","bishop.pearl","Black Pearl",ItemKind.Valuable,"Epic",.2f,260,2,"It grew in the dark inside the crab, round something it could not get rid of."),
            ("BishopMitre","BishopMitre","bishop.mitre","The Drowned Mitre",ItemKind.Valuable,"Legendary",3,640,1,"The mitre of the Sea Bishop, shell and gold and coral. The sea made it for him; no hand did."),
            ("GildedMitre","BishopMitre","bishop.mitre.gilded","The Gilded Mitre",ItemKind.Valuable,"Legendary",3.5f,980,1,"The mitre of the bishop who was crowned in what the drowned had with them."),
            ("UndrainedPearl","BlackPearl","bishop.pearl.undrained","The Undrained Pearl",ItemKind.Valuable,"Legendary",.3f,520,1,"There is a tide in it. It is always wet, and where it is set down a little water gathers.")})
        {
            if(!meshes.TryGetValue(mesh,out var shape)){Ok(false,"no mesh for "+title);continue;}
            var root=new GameObject(title);var look=Object.Instantiate(shape.gameObject,root.transform);look.name="Model";look.transform.localPosition=Vector3.zero;
            var r=look.GetComponent<MeshRenderer>();r.sharedMaterials=r.sharedMaterials.Select(m=>key=="GildedMitre"?Skin(Plain(m.name),"GildedMitre",new Color(1,.80f,.42f)):key=="UndrainedPearl"?Skin(Plain(m.name),"UndrainedPearl",new Color(.45f,.80f,1)):Skin(Plain(m.name))).ToArray();
            var box=root.AddComponent<BoxCollider>();box.center=r.bounds.center;box.size=Vector3.Max(r.bounds.size,Vector3.one*.1f);
            var body=root.AddComponent<Rigidbody>();body.mass=Mathf.Max(.3f,weight*.5f);body.angularDamping=3;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var item=Fresh<ItemDefinition>(Dir+key+".asset");
            item.id="cathedral."+id;item.displayName=title;item.category=kind;item.rarity=rarity;item.weight=weight;item.value=value;item.stackLimit=stack;item.description=text;
            root.AddComponent<LootItem>().SetData(item.Create());item.icon=PhaseXProps.Icon(root,key,Dir);
            item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+".prefab");Object.DestroyImmediate(root);made[key]=item;
        }
        Ok(made.Count==17 && made.Values.All(i=>i.worldPrefab && i.icon),$"{made.Count} of seventeen spoils have a body and an icon");
        // His trident in flight (SeaHarpoon): the shape alone, prongs along +z.
        var prop=new GameObject("TridentProp");var spear=Object.Instantiate(meshes["TridentProp"].gameObject,prop.transform);spear.name="Model";spear.transform.localPosition=Vector3.zero;
        var steel=spear.GetComponent<MeshRenderer>();steel.sharedMaterials=steel.sharedMaterials.Select(m=>Skin(Plain(m.name))).ToArray();var size=steel.bounds;
        Ok(size.max.z>1.5f && size.size.z>size.size.x*2.5f && size.size.z>size.size.y*2.5f,$"the trident flies prongs first ({size.size.z:0.00} m long, {size.max.z:0.00} m of it ahead of his hand)");
        PrefabUtility.SaveAsPrefabAsset(prop,Dir+"TridentProp.prefab");
        if(Trident(spear) is ItemDefinition arm)made["ShepherdsTrident"]=arm;
        Object.DestroyImmediate(prop);
        return made;
    }
    // The same trident cut down to a man's reach, to carry out and fight with: the guild's spear in every way it is held and
    // swung (its grips and movesets are the spear's), longer, heavier and wet.
    static ItemDefinition Trident(GameObject source)
    {
        const string arms="Assets/Resources/Loadout/";
        var like=AssetDatabase.LoadAssetAtPath<ItemDefinition>(arms+"Spear.asset");var held=AssetDatabase.LoadAssetAtPath<GameObject>(arms+"SpearModel.prefab");
        if(!like || !held){Ok(false,"no spear to model the Shepherd's Trident on");return null;}
        // The spear's model lies along its own +y with the grip at nought. Turn the trident the same way and set its prongs where the spear's point is.
        var shape=source.GetComponent<MeshFilter>();var old=shape.sharedMesh;var point=held.GetComponent<MeshFilter>().sharedMesh.bounds;const float scale=.64f;
        var turn=Quaternion.FromToRotation(Vector3.forward,Vector3.up)*source.transform.localRotation;var by=source.transform.localScale*scale;
        var mesh=new Mesh{name="ShepherdsTrident",indexFormat=old.indexFormat};
        Vector3[] Turned(Vector3[] v,bool place)=>v.Select(p=>turn*(place?Vector3.Scale(p,by):p)).ToArray();
        var verts=Turned(old.vertices,true);float top=verts.Max(p=>p.y),lift=point.max.y+.08f-top;for(int i=0;i<verts.Length;i++)verts[i].y+=lift;
        mesh.vertices=verts;mesh.normals=Turned(old.normals,false);mesh.uv=old.uv;mesh.subMeshCount=old.subMeshCount;for(int s=0;s<old.subMeshCount;s++)mesh.SetTriangles(old.GetTriangles(s),s);
        mesh.RecalculateTangents();mesh.RecalculateBounds();
        var at=Dir+"ShepherdsTridentMesh.asset";var kept=AssetDatabase.LoadAssetAtPath<Mesh>(at);if(kept){EditorUtility.CopySerialized(mesh,kept);Object.DestroyImmediate(mesh);mesh=kept;}else AssetDatabase.CreateAsset(mesh,at);
        var model=new GameObject("ShepherdsTridentModel");model.AddComponent<MeshFilter>().sharedMesh=mesh;model.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;
        var carried=PrefabUtility.SaveAsPrefabAsset(model,Dir+"ShepherdsTridentModel.prefab");
        var path=Dir+"ShepherdsTrident.asset";var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,path);}
        EditorUtility.CopySerialized(like,d);d.name="ShepherdsTrident";
        d.id="cathedral.bishop.trident";d.displayName="The Shepherd's Trident";d.rarity="Legendary";d.equippedModel=carried;d.starterCost=-1;d.outfit="";d.set="";
        d.description="The horns of the Walking Chapel, which were never horns. It is handled as a long spear is, and reaches further. It does not dry, and what it opens goes on being cold.";
        d.damage=26;d.reach=2.9f;d.weight=6;d.value=520;d.durability=260;d.clash=1.1f;d.posture=1.15f;d.speed=.94f;d.inflicts=StatusKind.Frostbite;d.inflictChance=.18f;
        // In the hand of a pickup it lies along the floor.
        var drop=new GameObject("ShepherdsTridentPickup");var laid=Object.Instantiate(model,drop.transform);laid.name="Model";laid.transform.localRotation=Quaternion.Euler(0,0,-90);laid.transform.localPosition=Vector3.left*(mesh.bounds.center.y);
        var b=laid.GetComponent<MeshRenderer>().bounds;var box=drop.AddComponent<BoxCollider>();box.center=b.center;box.size=Vector3.Max(b.size,Vector3.one*.08f);
        var body=drop.AddComponent<Rigidbody>();body.mass=3;body.angularDamping=3;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;drop.AddComponent<LootItem>().SetData(d.Create());
        d.icon=PhaseXProps.Icon(drop,"ShepherdsTrident",Dir);d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(drop,Dir+"ShepherdsTridentPickup.prefab");EditorUtility.SetDirty(d);
        Object.DestroyImmediate(model);Object.DestroyImmediate(drop);
        Ok(mesh.bounds.size.y>2 && mesh.bounds.size.y<2.7f && Mathf.Abs(mesh.bounds.max.y-point.max.y-.08f)<.02f,$"the Shepherd's Trident is held as the spear is ({mesh.bounds.size.y:0.00} m long, its points {mesh.bounds.max.y-point.max.y:0.00} m past the spear's)");
        return d;
    }
    static Harvest Take(Dictionary<string,ItemDefinition> spoils,string key,int min,int max,float chance,bool always=false)=>new(){item=spoils.TryGetValue(key,out var i)?i:null,min=min,max=max,chance=chance,guaranteed=always};

    // ---- Bodies ------------------------------------------------------------------------------------------------------------------
    static readonly string[] ordinary={"Idle","Alert","Guard","TurnLeft","TurnRight","Start","Stop","Walk","Run","Flinch","HeavyHit","Parried","Stunned","Recover","Death","Dead"};
    static MonsterDefinition Define(string key,Tribe tribe,string title,string voice,MonsterStrike[] attacks,PartRule[] parts,string own,params string[] more)
    {
        // One that is never seen to move has no motions, only ways to stand.
        bool stands=tribe==Tribe.VigilSaint;
        Model(key,true);
        var d=Fresh<MonsterDefinition>(Dir+key+".asset");d.tribe=tribe;d.title=title;d.voice=voice;d.attacks=attacks;d.parts=parts;
        d.clips=AssetDatabase.LoadAllAssetsAtPath(Dir+key+".fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        var clips=new Dictionary<string,AnimationClip>();foreach(var c in d.clips)clips[c.name.Split('|')[^1]]=c;
        var needed=(stands?new[]{"Idle"}:ordinary).Concat(attacks.Select(a=>a.id)).Concat(own.Split(',').Where(n=>n!="")).Concat(more).ToArray();
        Ok(needed.All(clips.ContainsKey),$"{title} has every motion it plays ({d.clips.Length} clips; missing {string.Join(",",needed.Where(n=>!clips.ContainsKey(n)))})");
        // A blow may hurt only while it is seen to: the clip is as long as the numbers say.
        var off=attacks.Where(a=>clips.TryGetValue(a.id,out var c) && Mathf.Abs(c.length-a.Duration)>.07f).Select(a=>$"{a.id} {clips[a.id].length:0.00} for {a.Duration:0.00} s").ToArray();
        Ok(off.Length==0,$"{title}'s clips are as long as its blows ({attacks.Length} blows"+(off.Length>0?"; "+string.Join(", ",off):"")+")");
        return d;
    }
    // Where something is on the model as it was made: metres to its left, behind it, up.
    static Vector3 Made(float left,float back,float up)=>new(-left,up,-back);
    static void Lamp(Transform visual,Transform bone,Vector3 at,Color c,float range,float strength)
    {
        var l=new GameObject("Light").AddComponent<Light>();l.transform.position=visual.TransformPoint(at);l.transform.SetParent(bone,true);
        l.type=LightType.Point;l.color=c;l.range=range;l.intensity=strength;l.shadows=LightShadows.None;
    }
    // room: metres its hide may move beyond the box it was modelled in (a leap, a tail thrown out) and still be drawn.
    static void Raise(MonsterDefinition d,string key,string prefix,float[] guards,float room,System.Type own,System.Action<GameObject,System.Func<string,Transform>> more=null)
    {
        var root=new GameObject(key);
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+key+".fbx"),root.transform);
        PrefabUtility.UnpackPrefabInstance(visual,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);visual.name="Body";
        foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>Skin(prefix+"_"+Plain(m.name))).ToArray();
        // The box is kept in the measure of the bone it hangs on, and a rig out of Blender counts in centimetres.
        foreach(var s in visual.GetComponentsInChildren<SkinnedMeshRenderer>()){var b=s.localBounds;b.Expand(room*2/Mathf.Max(.0001f,(s.rootBone?s.rootBone:s.transform).lossyScale.x));s.localBounds=b;}
        var bones=new Dictionary<string,Transform>();foreach(var t in visual.GetComponentsInChildren<Transform>())bones[t.name]=t;
        var lost=d.attacks.Select(a=>a.socket).Concat((d.tribe==Tribe.Relicback || key=="Crab"?new[]{"Toe1L","Toe1R","Toe2L","Toe2R"}:new[]{"FootL","FootR"})).Where(n=>!bones.ContainsKey(n)).Distinct().ToArray();
        Ok(lost.Length==0,$"every socket of {d.title} is a bone ({bones.Count} bones{(lost.Length>0?"; missing "+string.Join(",",lost):"")})");
        int lines=bones.Keys.Count(n=>n.StartsWith("Sway_") && n.EndsWith("_0")),marks=Enumerable.Range(0,99).TakeWhile(i=>bones.ContainsKey($"Guard_{i}_a") && bones.ContainsKey($"Guard_{i}_b")).Count();
        if(lines>0){visual.AddComponent<TideSway>().guards=guards??new float[0];Ok((guards?.Length??0)==marks,$"{lines} lines hang from {d.title}, kept off {marks} places on its body");}
        var brain=root.AddComponent<MonsterBrain>();brain.data=d;brain.visual=visual;root.GetComponent<Health>().maxHealth=d.hp;
        var cap=root.GetComponent<CapsuleCollider>();cap.radius=d.radius;cap.height=Mathf.Max(d.height,d.radius*2);cap.center=Vector3.up*(d.aloft+cap.height*.5f);
        if(own!=null)root.AddComponent(own);
        more?.Invoke(visual,n=>bones.TryGetValue(n,out var t)?t:throw new KeyNotFoundException(d.title+" has no bone "+n));
        d.prefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+".prefab");Object.DestroyImmediate(root);EditorUtility.SetDirty(d);
        Ok(Resources.Load<MonsterDefinition>(SeaBishop.Folder+key)==d && d.prefab,$"{d.title} loads as a creature ({d.hp} health, {d.attacks.Length} blows)");
    }

    static MonsterDefinition Votive(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("Votive",Tribe.Votive,"Votive","Votive",Strikes(book.Votive,false,true),CathedralAnatomy.VotiveParts,"");
        // Adrift at the height of a face. It comes to light, slowly, and it bursts at a blow.
        d.hp=45;d.speed=1.5f;d.radius=.34f;d.height=.7f;d.aloft=1.25f;d.poise=8;d.poiseDecay=8;d.resist=.1f;d.carveSeconds=1.2f;
        d.sight=12;d.fov=300;d.memory=3;d.leash=16;d.patrol=2.4f;d.turnSpeed=120;d.hearing=.3f;d.darkSight=1;d.peripheral=60;d.reachOut=1;d.lightCuriosity=.7f;d.caution=0;d.fickle=1;
        d.finishUnarmed=false;d.executable=false;d.concurrent=2;
        d.harvest=new[]{Take(spoils,"StingingThread",1,3,1,true),Take(spoils,"VotiveHeart",1,1,.35f)};
        Raise(d,"Votive","Votive",null,.6f,typeof(Votive),(body,bone)=>{Lamp(body.transform,bone("Lamp"),body.transform.InverseTransformPoint(bone("Lamp").position),new Color(.55f,.95f,.90f),5.5f,1.5f);float up=bone("Bell").position.y;Ok(up>1 && up<2,$"it hangs {up:0.00} m up");});
        return d;
    }
    static MonsterDefinition Relicback(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("Relicback",Tribe.Relicback,"Relicback","Relicback",Strikes(book.Relicback),CathedralAnatomy.RelicbackParts,"Hide");
        d.hp=95;d.speed=2.6f;d.radius=.42f;d.height=.95f;d.poise=22;d.poiseDecay=9;d.resist=.35f;d.carveSeconds=1.8f;
        d.sight=10;d.fov=170;d.memory=5;d.leash=24;d.patrol=2;d.turnSpeed=300;d.hearing=1.1f;d.darkSight=.9f;d.peripheral=50;d.reachOut=1.3f;d.caution=.3f;d.fickle=.6f;
        // It takes what is left lying about, and it knows when it has had enough.
        d.thief=true;d.greed=12;d.fleeAt=.2f;d.fleeSeconds=5;d.finishGap=1.1f;d.finishUnarmed=true;d.executable=true;
        d.harvest=new[]{Take(spoils,"RelicbackClaw",1,2,1,true),Take(spoils,"RelicCup",1,1,.22f),Take(spoils,"RoseGlass",1,1,.25f)};
        Raise(d,"Relicback","Relicback",new[]{.3045f},.6f,typeof(Relicback),(_,bone)=>Ok(bone("ClawTipR").position.z>0 && bone("Vessel").position.y>.15f,$"it faces forward under its vessel (claw {bone("ClawTipR").position.z:0.00} m ahead)"));
        return d;
    }
    static MonsterDefinition Penitent(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("Penitent",Tribe.Penitent,"Drowned Penitent","Penitent",Strikes(book.Penitent),CathedralAnatomy.PenitentParts,"Procession,Sing,Lost");
        d.hp=110;d.speed=2.8f;d.radius=.36f;d.height=1.75f;d.poise=24;d.poiseDecay=7;d.resist=.2f;d.carveSeconds=2.2f;
        d.sight=11;d.fov=120;d.memory=5;d.leash=26;d.patrol=0;d.turnSpeed=180;d.hearing=1;d.darkSight=.8f;d.peripheral=25;d.reachOut=1;d.caution=0;d.fickle=.4f;d.callRange=14;
        d.concurrent=2;d.finishGap=1;d.finishUnarmed=true;d.executable=true;
        d.harvest=new[]{Take(spoils,"PenitentCandle",1,1,1,true),Take(spoils,"KnottedCord",1,1,.45f)};
        Raise(d,"Penitent","Penitent",new[]{.095f,.095f,.095f,.095f,.085f,.085f,.135f,.135f},.6f,typeof(Penitent),(body,bone)=>
        {
            // In the flame itself, a little up the staff from the wick; it throws its bearer's shadow, past the pan it stands on.
            var wick=bone("Flame").position;var up=(wick-bone("Staff").position).normalized;
            Lamp(body.transform,bone("Flame"),body.transform.InverseTransformPoint(wick+up*.035f),new Color(1,.72f,.36f),6,1.35f);
            Nape(body,bone);
            var candle=bone("Flame").GetComponentInChildren<Light>();candle.shadows=LightShadows.Soft;candle.shadowNearPlane=.22f;
            Ok(up.y>.5f && wick.y>1.2f && wick.y<2.4f,$"its candle is on its staff ({bone("Flame").position.y:0.00} m up, {bone("Flame").position.z:0.00} m ahead)");
        });
        return d;
    }
    // The hood was cut open at the back of the neck. A roll of the same cloth is let into the opening from the inside.
    static void Nape(GameObject body,System.Func<string,Transform> bone)
    {
        var up=body.transform.up;var back=-body.transform.forward;var at=bone("Head").position+up*.062f+back*.088f;
        var skin=body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.sharedMaterials.Any(m=>m && m.name=="Penitent_Robe"));var worn=skin.sharedMesh;
        // The cloth it is cut from: the robe's own, where it lies nearest on the back.
        var v=worn.vertices;var uv=worn.uv;int near=0;float least=float.MaxValue;var below=at-up*.20f+back*.30f;
        for(int i=0;i<v.Length;i++){float d=(skin.transform.TransformPoint(v[i])-below).sqrMagnitude;if(d<least){least=d;near=i;}}
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);Object.DestroyImmediate(ball.GetComponent<Collider>());ball.name="Nape";
        var m=Object.Instantiate(ball.GetComponent<MeshFilter>().sharedMesh);m.name="PenitentNape";m.uv=m.vertices.Select(p=>uv[near]+new Vector2(p.x,p.y+p.z*.5f)*.012f).ToArray();m.RecalculateTangents();
        string to="Assets/Resources/World/Cathedral/Creatures/PenitentNape.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(to);if(old){EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);m=old;}else AssetDatabase.CreateAsset(m,to);
        ball.GetComponent<MeshFilter>().sharedMesh=m;ball.GetComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterials.First(x=>x && x.name=="Penitent_Robe");
        ball.transform.SetPositionAndRotation(at,Quaternion.LookRotation(back,up)*Quaternion.Euler(-24,0,0));ball.transform.localScale=new Vector3(.120f,.120f,.075f);ball.transform.SetParent(bone("Head"),true);
    }
    static MonsterDefinition SluiceEel(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("SluiceEel",Tribe.SluiceEel,"Sluice Eel","SluiceEel",Strikes(book.SluiceEel,false,true),CathedralAnatomy.EelParts,"Stranded");
        d.hp=165;d.speed=4.6f;d.radius=.38f;d.height=.8f;d.poise=30;d.poiseDecay=10;d.resist=.35f;d.carveSeconds=2.4f;
        // It feels what is in the water with it and hardly sees at all.
        d.sight=6;d.fov=220;d.memory=6;d.leash=18;d.patrol=2.6f;d.turnSpeed=300;d.hearing=.5f;d.darkSight=1;d.peripheral=60;d.reachOut=1;d.groundSense=2.4f;d.caution=.2f;d.fickle=.5f;
        d.finishGap=1.1f;d.finishUnarmed=false;d.executable=false;d.concurrent=2;
        d.harvest=new[]{Take(spoils,"EelSkin",1,2,1,true),Take(spoils,"ColdLight",1,2,.4f)};
        Raise(d,"SluiceEel","SluiceEel",null,1,typeof(SluiceEel),(_,bone)=>{float length=bone("Snout").position.z-bone("Coil8").position.z;Ok(length>2 && length<4,$"it lies nose forward, {length:0.00} m from snout to tail");});
        return d;
    }
    // The second body. Nothing raises it by itself: the first one opens and he climbs out (SeaBishopMolt.cs). He carries the whole harvest.
    static MonsterDefinition Bishop(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("SeaBishop",Tribe.SeaBishop,global::SeaBishop.RisenTitle,"Bishop",Strikes(book.SeaBishop,true),CathedralAnatomy.BishopParts,"Molt");
        Great(d);d.speed=4.6f;d.radius=.6f;d.height=3.2f;d.standoff=3.2f;d.poise=420;d.turnSpeed=170;
        d.harvest=new[]{Take(spoils,"BishopMitre",1,1,1,true),Take(spoils,"BlackPearl",1,1,1,true),Take(spoils,"ShepherdsTrident",1,1,.35f),Take(spoils,"CrusherTip",1,2,1),Take(spoils,"BellBronze",2,3,1),Take(spoils,"RoseGlass",2,4,1),Take(spoils,"GoldSeam",1,2,.6f)};
        Raise(d,"SeaBishop","Bishop",new[]{.14f,.0875f,.1015f,.224f,.2345f,.1155f,.1155f,.1155f,.1155f,.189f,.189f,.224f,.301f,.301f},5,null,(_,bone)=>
        {
            float tall=bone("Head").position.y,tail=bone("Tail10").position.z;Ok(tall>2 && tall<3.4f && tail<-1.2f && bone("TineTip").position.y>1,$"he stands on his tail facing forward (head {tall:0.00} m up, tail {-tail:0.00} m behind, trident in hand)");
            Ok(new[]{"HandR","HandL","Trident","TineButt","Chest","Neck","Spine2","Hips"}.All(n=>bone(n)),"every place his fight asks for is a bone");
        });
        return d;
    }
    static MonsterDefinition Crab(Dictionary<string,ItemDefinition> spoils)
    {
        var d=Define("Crab",Tribe.SeaBishop,global::SeaBishop.Title,"Crab",Strikes(book.Crab,true),CathedralAnatomy.CrabParts,"Dormant,Stir,Rise,Topple,Toppled,Right,Molt,Husk,HuskWake,HuskRun,HuskFall");
        Great(d);d.speed=4.3f;d.radius=1.9f;d.height=3.9f;d.standoff=4;d.poise=560;d.turnSpeed=70;
        d.harvest=new[]{Take(spoils,"CrusherTip",1,2,1,true),Take(spoils,"BlackPearl",1,1,1,true),Take(spoils,"BellBronze",2,4,1)};
        Raise(d,"Crab","Crab",new[]{.95f,.30f,.30f},3.5f,typeof(SeaBishop),(body,bone)=>
        {
            // Nine candles that have never gone out.
            foreach(var c in new[]{(-.24f,.16f,3.49f),(-.10f,.07f,3.40f),(.06f,.18f,3.57f),(.24f,.08f,3.44f),(.66f,.10f,3.48f),(.86f,.18f,3.60f),(1.02f,.07f,3.38f),(1.20f,.17f,3.51f),(1.34f,.08f,3.42f)})
                Lamp(body.transform,bone("Chapel"),Made(c.Item1,c.Item2,c.Item3),new Color(1,.70f,.34f),5,.55f);
            float wide=Mathf.Abs(bone("Toe1L").position.x-bone("Toe1R").position.x);Ok(wide>3.5f && wide<8 && bone("Chapel").position.y>1.4f && bone("ClawTipR").position.z>1,$"it stands {wide:0.00} m across its legs with the chapel {bone("Chapel").position.y:0.00} m up on its back, claws forward");
            Ok(new[]{"Horn","Bell","BellMouth","ShellL","ShellR","Maw","Body"}.All(n=>bone(n)),"every place its fight asks for is a bone");
        });
        return d;
    }
    static void Great(MonsterDefinition d)
    {
        d.hp=3000;d.poiseDecay=14;d.resist=.9f;d.carveSeconds=6;d.sight=36;d.fov=240;d.memory=40;d.leash=52;d.patrol=0;d.hearing=1.4f;d.darkSight=1;d.peripheral=60;d.reachOut=1.6f;
        d.caution=0;d.fickle=.3f;d.finishGap=1.4f;d.finishUnarmed=false;d.executable=false;d.showHealth=false;d.concurrent=2;
    }

    // ---- The place ---------------------------------------------------------------------------------------------------------------
    static void Sounds()
    {
        var have=Resources.LoadAll<AudioClip>("Resonance").Select(c=>System.Text.RegularExpressions.Regex.Replace(c.name,"_\\d+$","")).ToHashSet();
        string[] Lost(params string[] want)=>want.Where(c=>!have.Contains(c)).ToArray();
        var voices=new[]{"Crab","Bishop","Relicback","Penitent","SluiceEel","VigilSaint","Immured","Votive"}.SelectMany(v=>new[]{"Idle","Alert","Hurt","Stun","Death","Step"}.Select(t=>v+t)).ToArray();
        var blows=new[]{book.SeaBishop,book.Crab,book.Relicback,book.Penitent,book.VigilSaint,book.Immured,book.SluiceEel,book.Votive}.SelectMany(b=>b).Select(b=>b.id).ToArray();
        var lost=Lost(voices.Concat(blows).Concat(new[]{"CrabWake","CrabStir","CrabBell","CrabMolt","CrabSplit","BishopRoar","BishopDraw","BishopStrike","SeaWave","Geyser","HallFlood","HallDrain","PenitentSong","RelicbackHide","RelicbackBreak","GlassBurst","CenserFall","CathedralDrip","CathedralGroan","CathedralBell","Cathedral","SaintKnock","SaintBreach","SaintShatter","SaintCrumble","SaintBlow","StatueStrike","ImmuredEmerge","HaloFly","HaloRing","LavaHiss","CandleLight","CandleGutter","CandleTake","CandleOut"}).ToArray());
        Ok(lost.Length==0,$"every voice, tread and blow has its sound (missing {string.Join(",",lost)})");
        Ok(Resources.Load<AudioClip>("World/Cathedral/Sound/Chapel_0") && Resources.Load<AudioClip>("World/Cathedral/Sound/Bishop_0"),"both halves of the fight have their music");
    }
    static void Chart(MonsterDefinition[] kinds,MonsterDefinition crab,MonsterDefinition bishop,Dictionary<string,ItemDefinition> spoils)
    {
        var place=PhaseXWorld.Cathedral();var b=place.biome;
        b.residents=kinds;b.boss=crab;
        // What lies about, poorest first: a room takes from the front of the list near the doors and from the back of it deep down.
        ItemDefinition Old(string n)=>AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Resources/Hunt/"+n+".asset");
        b.spoils=new[]{Old("Pouch"),spoils["RoseGlass"],Old("Goblet"),spoils["SaintHand"],spoils["BellBronze"],spoils["RelicCup"]};
        EditorUtility.SetDirty(b);AssetDatabase.SaveAssets();
        // Asked again now that it has all it needs.
        place=PhaseXWorld.Cathedral();AssetDatabase.SaveAssets();
        Ok(b.spoils.Length==6 && b.spoils.All(i=>i && i.worldPrefab),"six things to find in its rooms");
        Ok(b.boss==crab && bishop && bishop.prefab,"the High Altar raises the Walking Chapel, and the Sea Bishop is in it");
        Ok(b.generation.opportunity.Any(o=>o>0),"the High Altar may be found");
        Ok(place.Built==PhaseXWorld.CathedralCharted,place.Built?$"The Drowned Cathedral is on the expedition table, from guild rank {place.requiredRank}":"The Drowned Cathedral is not on the expedition table"+(b.kit.Length==0?": import the kit first":""));
    }
}
