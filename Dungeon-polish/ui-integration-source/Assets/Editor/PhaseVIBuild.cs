using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static partial class PhaseVIBuild
{
    const string Dir="Assets/Resources/Kista/";
    static T Asset<T>(string key) where T:ScriptableObject
    {
        string path=Dir+key+".asset";
        var value=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!value){value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}
        EditorUtility.SetDirty(value);return value;
    }
    static Material Paint(Material input)
    {
        var key=input.name;
        string path=Dir+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        string hex=key switch{
            "Slate"=>"68697a","Lime"=>"aaa590","Chisel"=>"d3c8af","Basalt"=>"403f51","Fern"=>"acbb56","Ivy"=>"627f38",
            "Azure"=>"2689ef","GoldLight"=>"ffcb49","Bark"=>"76452e","Brass"=>"cd9444","Lichen"=>"637854",
            "Ink"=>"251c2b","RedClay"=>"a14432","Chalk"=>"ffe7ad","Ember"=>"fff05a",_=>"888888"};
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.color=color;m.enableInstancing=true;m.SetFloat("_Smoothness",key=="Brass"?.46f:.16f);
        if(key=="Azure" || key=="GoldLight"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*2);}
        EditorUtility.SetDirty(m);return m;
    }
    public static void Import()
    {
        AssetDatabase.Refresh();
        var stone=(ModelImporter)AssetImporter.GetAtPath(Dir+"Masonry.fbx");
        if(!stone.isReadable){stone.isReadable=true;stone.SaveAndReimport();}
        var d=Asset<DestinationDefinition>("Ruins");
        d.preview=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Preview.png");
        var biome=d.biome=Asset<BiomeDefinition>("Fortress");
        biome.generation=Asset<GenerationProfile>("Strata");
        biome.residents=new[]{"Scavenger","Hound","Brute"}.Select(s=>Resources.Load<MonsterDefinition>("Hunt/"+s)).ToArray();
        biome.spoils=new[]{"Tattered","Pouch","Goblet","Idol","Gem","Relic"}.Select(s=>Resources.Load<ItemDefinition>("Hunt/"+s)).ToArray();
        var pieces=new List<GameObject>();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Masonry.fbx");
        foreach(var mesh in kit.GetComponentsInChildren<MeshFilter>())
        {
            var o=new GameObject(mesh.name);
            o.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var r=o.AddComponent<MeshRenderer>();
            r.sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            Debug.Log("VI kit "+o.name+" "+r.bounds);
            if(o.name=="Diadem" || o.name=="Heart")
            {
                var item=Asset<ItemDefinition>("Royal"+o.name);
                item.id="kista."+o.name;item.displayName=o.name=="Heart"?"Azure Relic":"Ancient Crown Fragment";
                item.category=ItemKind.Valuable;item.weight=o.name=="Heart"?2:4;item.value=o.name=="Heart"?100:135;
                item.rarity="Royal";item.stackLimit=1;
                var box=o.AddComponent<BoxCollider>();box.center=r.bounds.center;box.size=r.bounds.size;
                o.AddComponent<Rigidbody>().mass=item.weight;
                o.AddComponent<LootItem>().SetData(item.Create());
                item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(o,Dir+o.name+".prefab");
            }
            else pieces.Add(PrefabUtility.SaveAsPrefabAsset(o,Dir+o.name+".prefab"));
            Object.DestroyImmediate(o);
        }
        biome.kit=pieces.ToArray();
        if(biome.responses==null || biome.responses.Length!=8)biome.responses=StoneResponse.Defaults();
        var source=Dir+"Sovereign.fbx";
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(source));
        foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var king=Asset<MonsterDefinition>("Regent");
        king.title="The Last Sovereign of Kista";king.hp=520;
        king.prefab=PrefabUtility.SaveAsPrefabAsset(model,Dir+"Armour.prefab");
        Object.DestroyImmediate(model);
        king.clips=AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
        Debug.Log("VI animations "+string.Join(",",king.clips.Select(c=>c.name)));
        if(king.clips.Length<16)throw new System.Exception("Royal motions missing");
        king.attacks=new[]{Move("Reap",20,1.63f),Move("Judgment",32,2.27f),Move("Return",16,1.3f),Move("Edict",29,2.63f)};
        AssetDatabase.SaveAssets();
    }
    static MonsterStrike Move(string id,int damage,float seconds)=>new(){
        id=id,damage=damage,reach=id=="Edict"?5.6f:4.1f,stagger=1,push=2.4f,
        startup=seconds*.45f,active=seconds*.24f,recovery=seconds*.31f,
        blockable=id!="Edict",defense=id=="Edict"?Defense.None:Defense.Either};
}
