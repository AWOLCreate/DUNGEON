using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Distinct loot models (visual review, item and loot models). Art/PhaseX/Loot/loot_models.py writes
// Assets/Resources/Loot/LootModels.fbx; this paints it, saves one pickup prefab per model in Assets/Resources/Loot and points
// the items that shared a model, or wore a stand-in, at their own.   -executeMethod LootModelsBuild.Run
// Item values, weights and ids are untouched: only worldPrefab changes.
public static class LootModelsBuild
{
    const string Dir="Assets/Resources/Loot/";
    // item id -> model name in the FBX
    public static readonly Dictionary<string,string> Models=new(){
        {"bossvariant.ascended","AscendantStar"},{"bossvariant.broken","SunderedCrest"},{"bossvariant.crystal","PrismHeart"},
        {"bossvariant.cursed","BlackenedSeal"},{"bossvariant.overheated","MoltenHeartstone"},{"bossvariant.crystal_shard","ColossusCrystal"},
        {"objective.cog","VaultCog"},{"objective.relic","AncientRelic"},{"objective.survey","SurveyStone"},
        {"dungeon.Caltrops","Caltrops"},{"dungeon.Lockpicks","Lockpicks"},{"dungeon.SmokeBomb","SmokeBomb"},{"dungeon.Ore","Ore"},
        {"dungeon.AncientTablet","AncientTablet"},{"dungeon.TranslatedTablet","TranslatedTablet"},{"kista.Passage","PassageStone"}};
    // palette key -> colour, metallic, smoothness, glow
    static readonly Dictionary<string,(string hex,float metal,float smooth,float glow)> Palette=new(){
        {"Leather",("6b4a32",0,.3f,0)},{"Iron",("575c63",.85f,.45f,0)},{"Brass",("b8903e",.9f,.6f,0)},{"BrassDark",("6e5426",.8f,.4f,0)},
        {"Wood",("7a5534",0,.2f,0)},{"Clay",("9a6a4a",0,.15f,0)},{"ClayDark",("5a3a28",0,.1f,0)},{"Cork",("b0905e",0,.1f,0)},
        {"Cloth",("4b5a3a",0,.1f,0)},{"Fuse",("3a3028",0,.1f,0)},{"Ember",("ff7a2a",0,.5f,3)},
        {"Rock",("6e6660",0,.15f,0)},{"Fleck",("e0b44a",.9f,.7f,.35f)},
        {"StarGlow",("fff2c0",0,.8f,2.6f)},{"StarCore",("ffd36a",0,.7f,1.6f)},{"Gold",("d6a640",.95f,.7f,0)},
        {"CrestRed",("8e2a2a",0,.35f,0)},{"CrestBlue",("2d3f7a",0,.35f,0)},{"Gem",("3fb6e0",0,.85f,.8f)},
        {"Prism",("a9e8ff",0,.95f,1.1f)},{"Silver",("c4c8ce",.95f,.7f,0)},
        {"BlackIron",("1f1d22",.7f,.35f,0)},{"Sigil",("b04aff",0,.6f,2.4f)},
        {"Basalt",("2b2522",0,.2f,0)},{"Magma",("ff4a0a",0,.5f,2.2f)},{"IceGlow",("6fc4ff",0,.85f,1.3f)},
        {"Wine",("6a1f2e",0,.4f,0)},{"Stone",("8a8378",0,.15f,0)},{"Groove",("3e3a34",0,.1f,0)},
        {"Parchment",("e6d6aa",0,.15f,0)},{"Ribbon",("8a2a2a",0,.3f,0)},{"Slate",("4a5560",0,.55f,0)},{"Rune",("7fd8ff",0,.7f,2.6f)}};
    static Material Paint(string key)
    {
        string path=Dir+"Loot"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        // a missing key is an error, not a magenta fallback
        if(!Palette.TryGetValue(key,out var c))throw new System.Exception("Loot palette has no "+key);
        ColorUtility.TryParseHtmlString("#"+c.hex,out var tint);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",c.metal);m.SetFloat("_Smoothness",c.smooth);m.enableInstancing=true;
        if(c.glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*c.glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
        else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
        EditorUtility.SetDirty(m);return m;
    }
    public static void Run()
    {
        string fbx=Dir+"LootModels.fbx";
        AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate);
        var imp=(ModelImporter)AssetImporter.GetAtPath(fbx);
        if(imp.importAnimation || !imp.bakeAxisConversion)
        {imp.importAnimation=false;imp.bakeAxisConversion=true;imp.SaveAndReimport();}
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if(!kit)throw new System.Exception("LootModels.fbx missing: run Art/PhaseX/Loot/loot_models.py");
        var items=AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(i=>i && i.id!=null && Models.ContainsKey(i.id)).ToDictionary(i=>i.id);
        int made=0;
        foreach(var pair in Models)
        {
            if(!items.TryGetValue(pair.Key,out var item))throw new System.Exception("No item "+pair.Key);
            var src=kit.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name==pair.Value);
            if(!src)throw new System.Exception("No model "+pair.Value);
            var o=new GameObject(pair.Value+"Loot");
            var holder=new GameObject("Model");holder.transform.SetParent(o.transform,false);
            holder.AddComponent<MeshFilter>().sharedMesh=src.sharedMesh;
            var r=holder.AddComponent<MeshRenderer>();
            r.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
            var b=r.bounds;
            var box=o.AddComponent<BoxCollider>();box.center=b.center;box.size=Vector3.Max(b.size,Vector3.one*.06f);
            o.AddComponent<Rigidbody>().mass=Mathf.Max(.2f,item.weight);
            o.AddComponent<LootItem>().SetData(item.Create());
            item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(o,Dir+o.name+".prefab");
            EditorUtility.SetDirty(item);made++;
            Debug.Log($"LOOTBUILD {item.id} '{item.displayName}' -> {o.name} {b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00}");
            Object.DestroyImmediate(o);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("LOOTBUILD done "+made);
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
