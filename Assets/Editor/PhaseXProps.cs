using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestones 3 and 7: brings the Hollowdeep props and the mineral library into the project.
//   x-run PhaseXProps.ImportProps   (needs Art/PhaseX/Hollowdeep/HollowProps.fbx from props.py)
public static class PhaseXProps
{
    const string Kit="Assets/Resources/World/Hollowdeep/";
    const string PropDir=Kit+"Props/";
    const string MinDir=Kit+"Minerals/";
    static readonly string[] Pickups={"Nugget","Gem","Fragment"};
    // Colours: HollowdeepArt.Palette (Art/PhaseX/Hollowdeep/palette.json), the one source with kit.py and props.py.
    static readonly HashSet<string> Glowing=new(){"LampGlow","Molten","Crystal","Rune"};
    static readonly HashSet<string> Metal=new(){"Wrought","Copper","Vein"};
    static Shader Lit=>Shader.Find("Universal Render Pipeline/Lit");
    internal static Material Paint(string name,string folder=null,Color? tint=null,bool? glow=null)
    {
        folder??=Kit;
        var path=folder+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Lit);AssetDatabase.CreateAsset(m,path);}
        // Hollowdeep's own surfaces come from the one palette (Art/PhaseX/Hollowdeep/palette.json) with their textures.
        if(!tint.HasValue && glow==null && HollowdeepArt.Known(name)){HollowdeepArt.Dress(m,name);return m;}
        var c=tint??HollowdeepArt.ColorOf(name);
        m.SetColor("_BaseColor",c);m.enableInstancing=true;
        bool metal=Metal.Contains(name) || tint.HasValue && !(glow??false);
        m.SetFloat("_Smoothness",metal?.45f:Glowing.Contains(name)?.6f:.12f);
        m.SetFloat("_Metallic",metal?.6f:0);
        if(glow??Glowing.Contains(name)){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*(name=="Molten"?3:2));m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
        else m.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);return m;
    }
    internal static void Folder(string parent,string child){if(!AssetDatabase.IsValidFolder(parent+"/"+child))AssetDatabase.CreateFolder(parent,child);}
    static T Asset<T>(string path) where T:ScriptableObject
    {
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static Dictionary<string,MeshFilter> Source()
    {
        var src=new[]{"Art/PhaseX/Hollowdeep/HollowProps.fbx","../Art/PhaseX/Hollowdeep/HollowProps.fbx"}.FirstOrDefault(File.Exists);
        if(src==null)throw new FileNotFoundException("HollowProps.fbx: run Art/PhaseX/Hollowdeep/props.py");
        Folder("Assets/Resources/World","Hollowdeep");Folder("Assets/Resources/World/Hollowdeep","Props");Folder("Assets/Resources/World/Hollowdeep","Minerals");
        File.Copy(src,PropDir+"HollowProps.fbx",true);
        AssetDatabase.ImportAsset(PropDir+"HollowProps.fbx",ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(PropDir+"HollowProps.fbx");
        if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(PropDir+"HollowProps.fbx");
        return model.GetComponentsInChildren<MeshFilter>().ToDictionary(m=>m.name);
    }
    // Material names per sub-mesh come from the blend through the FBX import.
    static string[] Slots(MeshFilter f)
    {
        var r=f.GetComponent<MeshRenderer>();
        return r.sharedMaterials.Select(m=>m?m.name:"Shale").ToArray();
    }
    struct Mineral{public string id,title,shape,hex,uses,rarity;public float weight,hardness;public int value,from,to,tool,yield;public float freq;}
    static readonly Mineral[] Library={
        new(){id="copper",title="Copper Ore",shape="Nugget",hex="c06a38",weight=3,value=6,rarity="Common",from=0,to=2,tool=0,hardness=1.4f,yield=5,freq=3,uses="Smelted into fittings, wire and bronze."},
        new(){id="iron",title="Iron Ore",shape="Nugget",hex="8c6e5e",weight=4,value=8,rarity="Common",from=0,to=3,tool=0,hardness=1.8f,yield=5,freq=3,uses="The guild's smiths take any amount for blades, mail and repairs."},
        new(){id="silver",title="Silver Ore",shape="Nugget",hex="d8dde0",weight=3,value=18,rarity="Uncommon",from=1,to=3,tool=0,hardness=2,yield=4,freq=1.6f,uses="Coin, inlay and edges that bite the uncanny."},
        new(){id="azure",title="Azure Crystal",shape="Gem",hex="3fa8ff",weight=1.5f,value=26,rarity="Uncommon",from=2,to=3,tool=0,hardness=1.3f,yield=3,freq=1.8f,uses="A focus for arcane work and long-burning lanterns."},
        new(){id="gold",title="Gold Ore",shape="Nugget",hex="e8b840",weight=3.5f,value=34,rarity="Rare",from=2,to=5,tool=1,hardness=2.4f,yield=3,freq=.9f,uses="Worth carrying out for its value alone."},
        new(){id="deepstone",title="Deepstone",shape="Nugget",hex="4a3f66",weight=5,value=22,rarity="Uncommon",from=3,to=5,tool=1,hardness=2.8f,yield=4,freq=1.3f,uses="Dense stone for heavy armour, anvils and foundations."},
        new(){id="ember",title="Emberstone",shape="Gem",hex="ff6a1a",weight=2,value=40,rarity="Rare",from=4,to=5,tool=1,hardness=2.2f,yield=3,freq=1,uses="Holds heat. Fuels forges and fire enchantments."},
        new(){id="hollowsteel",title="Hollowsteel Ore",shape="Nugget",hex="9fb8d0",weight=4.5f,value=55,rarity="Rare",from=4,to=5,tool=2,hardness=3.2f,yield=3,freq=.8f,uses="The miners' own metal: light, very hard, and the core of Hollowdeep gear."},
        new(){id="resonant",title="Resonant Crystal",shape="Gem",hex="c08aff",weight=1.5f,value=70,rarity="Epic",from=3,to=5,tool=1,hardness=1.9f,yield=2,freq=.5f,uses="Rings when struck. Used in enchanting and to wake ancient machinery."},
        new(){id="alloy",title="Ancient Alloy Fragment",shape="Fragment",hex="6ff0e0",weight=2.5f,value=90,rarity="Epic",from=5,to=5,tool=2,hardness=3.6f,yield=2,freq=.6f,uses="Metal from the structure below. Nobody alive can make it."}};

    public static void ImportProps()
    {
        int count=0,errors=0;
        void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
        try
        {
            var meshes=Source();
            var biome=AssetDatabase.LoadAssetAtPath<BiomeDefinition>("Assets/Resources/World/HollowdeepBiome.asset");
            var kit=biome.kit.Where(k=>k).ToDictionary(k=>k.name);
            var props=new List<GameObject>();
            foreach(var (name,f) in meshes)
            {
                if(Pickups.Contains(name) || name.EndsWith("_LOD1"))continue;
                var o=new GameObject(name);
                o.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                o.AddComponent<MeshRenderer>().sharedMaterials=Slots(f).Select(s=>Paint(s)).ToArray();
                if(meshes.TryGetValue(name+"_LOD1",out var far))HollowdeepArt.AddLod(o,far.sharedMesh,Slots(far).Select(s=>Paint(s)).ToArray());
                HollowdeepArt.Remade(o);
                var prefab=PrefabUtility.SaveAsPrefabAsset(o,PropDir+name+".prefab");
                Object.DestroyImmediate(o);
                props.Add(prefab);kit[name]=prefab;
            }
            biome.kit=kit.Values.OrderBy(k=>k.name).ToArray();
            // Minerals: item, pickup, icon and deposit configuration.
            var minerals=new List<MineralDefinition>();
            foreach(var m in Library)
            {
                ColorUtility.TryParseHtmlString("#"+m.hex,out var c);
                var item=Asset<ItemDefinition>(MinDir+m.id+"Item.asset");
                item.id="hollowdeep."+m.id;item.displayName=m.title;item.category=ItemKind.Material;item.rarity=m.rarity;
                item.weight=m.weight;item.value=m.value;item.stackLimit=10;item.description=m.uses;
                var f=meshes[m.shape];
                var root=new GameObject(m.title);
                root.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                var ren=root.AddComponent<MeshRenderer>();
                bool glow=m.shape!="Nugget" || m.id=="ember";
                ren.sharedMaterials=Slots(f).Select(s=>s is "Vein" or "Crystal" or "Rune"?Paint("Mineral_"+m.id,MinDir,c,glow && s!="Vein"):Paint(s)).ToArray();
                var bounds=f.sharedMesh.bounds;
                var box=root.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.12f);
                var rb=root.AddComponent<Rigidbody>();rb.mass=Mathf.Max(.3f,m.weight*.45f);rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.angularDamping=3;
                root.AddComponent<LootItem>().SetData(item.Create());
                item.icon=Icon(root,m.id);
                item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,MinDir+m.id+".prefab");
                Object.DestroyImmediate(root);
                EditorUtility.SetDirty(item);
                var def=Asset<MineralDefinition>(MinDir+m.id+".asset");
                def.id=m.id;def.title=m.title;def.uses=m.uses;def.item=item;def.fromBand=m.from;def.toBand=m.to;def.tool=m.tool;
                def.hardness=m.hardness;def.yield=m.yield;def.frequency=m.freq;def.vein=c;def.crystal=m.shape=="Gem";
                minerals.Add(def);
            }
            var byId=minerals.ToDictionary(x=>x.id);
            biome.spoils=new[]{"copper","iron","silver","azure","gold","alloy"}.Select(i=>byId[i].item).ToArray();
            // Until Hollowdeep's own families exist (milestones 10-13) its residents are Kista's.
            if(biome.residents==null || biome.residents.Length<3)
                biome.residents=new[]{"Scavenger","Hound","Brute"}.Select(s=>AssetDatabase.LoadAssetAtPath<MonsterDefinition>("Assets/Resources/Hunt/"+s+".asset")).ToArray();
            ColorUtility.TryParseHtmlString("#ffb04a",out var amber);ColorUtility.TryParseHtmlString("#ff7a1c",out var forge);ColorUtility.TryParseHtmlString("#fff0d0",out var white);
            biome.flames=new[]{amber,forge,white};
            EditorUtility.SetDirty(biome);
            AssetDatabase.SaveAssets();
            Ok(props.Count==22,$"22 dressing and machinery props imported ({props.Count})");
            Ok(new[]{"Rail","Cart","Ladder","LiftCage","Lode","Furnace","Gear","LeverBase","LeverArm","Crystal","Monolith","Plank","Scaffold"}.All(k=>biome.kit.Any(p=>p.name==k)),"the Hollowdeep kit carries every prop the builder and the machinery ask for");
            Ok(biome.kit.All(k=>k.GetComponent<MeshRenderer>().sharedMaterials.All(x=>x && x.shader==Lit && x.GetColor("_BaseColor")!=Color.magenta)),"every kit piece has palette-coloured URP Lit materials");
            Ok(MineralDefinition.Library.Length==10,$"the ten minerals of section 26 exist ({MineralDefinition.Library.Length})");
            Ok(minerals.All(x=>x.item && x.item.worldPrefab && x.item.icon && x.item.weight>0 && x.item.value>0 && x.uses.Length>10),"each mineral has a pickup, icon, weight, value and uses");
            Ok(minerals.Where(x=>x.item.rarity is "Rare" or "Epic").All(x=>x.fromBand>=2),"rare and epic minerals form only from the Crystal Hollows down");
            Ok(Enumerable.Range(0,6).All(b=>MineralDefinition.Roll(new System.Random(b),b).mineral),"every depth band has a mineral to roll");
            Ok(biome.spoils.Length>=6 && biome.residents.Length>=3 && biome.residents.All(r=>r) && biome.flames.Length>=3,"Hollowdeep has the spoils, residents and flames the builder indexes");
        }
        catch(System.Exception e){Debug.Log("X FAIL exception "+e);errors++;}
        Debug.Log($"X results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    // A 128 px inventory icon rendered from the pickup itself.
    internal static Texture2D Icon(GameObject subject,string id,string dir=MinDir)
    {
        var place=new Vector3(0,-4000,0);
        var copy=Object.Instantiate(subject,place,Quaternion.Euler(-18,30,0));
        var rig=new GameObject("Icon rig");
        var cam=rig.AddComponent<Camera>();cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0,0,0,0);
        var b=copy.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;});
        cam.orthographicSize=Mathf.Max(b.extents.x,b.extents.y,b.extents.z)*1.15f;
        cam.transform.position=b.center+Vector3.back*4;cam.nearClipPlane=.1f;cam.farClipPlane=10;
        var sun=new GameObject("Icon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(40,-30,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        var last=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        foreach(var m in copy.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials))ShaderUtil.CompilePass(m,0,true);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,128,128),0,0);tex.Apply();}
        finally{ShaderUtil.allowAsyncCompilation=async;RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(rig);Object.DestroyImmediate(sun.gameObject);Object.DestroyImmediate(copy);}
        var path=dir+id+"Icon.png";
        File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
