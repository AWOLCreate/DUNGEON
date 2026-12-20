using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Section 39: reusable prefab variants and ScriptableObject data for the section 41 traps.
//   Unity -batchmode -executeMethod TrapPrefabs.Build
// writes Assets/Resources/Traps/Variants/<kind>.asset (TrapVariantData with the starting values, only where missing, so
// tuned assets are kept) and Assets/Resources/Traps/Prefabs/TrapBase.prefab with one prefab variant of it per kind.
// A kind whose parts do not depend on the site (jaws, chest, reliquary, glyph) carries its built parts in the variant;
// the others carry the component and its data, and build their parts to fit the site when placed (TrapVariant.Spawn).
public static class TrapPrefabs
{
    const string Root="Assets/Resources/Traps",Variants=Root+"/Variants",Prefabs=Root+"/Prefabs";
    static readonly string[] Kinds={"darts","axe","crusher","boulder","debris","net","flame","gas","charge","jaws","chest","reliquary","glyph","bridge"};
    public static void Build()
    {
        int made=0,kept=0,prefabs=0,errors=0;
        try
        {
            Folder("Assets/Resources","Traps");Folder(Root,"Variants");Folder(Root,"Prefabs");
            foreach(var kind in Kinds)
            {
                string path=$"{Variants}/{kind}.asset";
                if(AssetDatabase.LoadAssetAtPath<TrapVariantData>(path)){kept++;continue;}
                var d=ScriptableObject.CreateInstance<TrapVariantData>();TrapVariantData.Defaults(kind,d);
                AssetDatabase.CreateAsset(d,path);made++;
            }
            AssetDatabase.SaveAssets();TrapVariantData.Forget();
            // The base: an empty trap root the navigation bake ignores.
            var baseGo=new GameObject("TrapBase");
            baseGo.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
            var basePrefab=PrefabUtility.SaveAsPrefabAsset(baseGo,$"{Prefabs}/TrapBase.prefab");
            Object.DestroyImmediate(baseGo);
            var types=new Dictionary<string,System.Type>{
                {"darts",typeof(DartTrap)},{"axe",typeof(SwingingAxe)},{"crusher",typeof(CrushingWalls)},{"boulder",typeof(RollingBoulder)},
                {"debris",typeof(FallingDebris)},{"net",typeof(NetTrap)},{"flame",typeof(FlameVent)},{"gas",typeof(GasVent)},
                {"charge",typeof(PowderCharge)},{"jaws",typeof(BearTrap)},{"chest",typeof(TrappedChest)},{"reliquary",typeof(TrappedChest)},{"glyph",typeof(WardGlyph)}};
            foreach(var kv in types)
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                go.name=kv.Key;
                var t=(TrapVariant)go.AddComponent(kv.Value);
                if(t is TrappedChest c)c.cursed=kv.Key=="reliquary";
                t.data=AssetDatabase.LoadAssetAtPath<TrapVariantData>($"{Variants}/{kv.Key}.asset");
                bool selfContained=kv.Key is "jaws" or "chest" or "reliquary" or "glyph";
                if(selfContained){t.Shape(new System.Random(1));t.built=true;}
                var saved=PrefabUtility.SaveAsPrefabAsset(go,$"{Prefabs}/{kv.Key}.prefab");
                Object.DestroyImmediate(go);
                bool variant=saved && PrefabUtility.GetPrefabAssetType(saved)==PrefabAssetType.Variant;
                Debug.Log($"TRAPPREFAB {kv.Key}: {(variant?"variant of TrapBase":"NOT A VARIANT")}, {(selfContained?"parts built in":"parts built on site")}, data {(t.data?t.data.name:"none")}");
                if(!variant)errors++;else prefabs++;
            }
            AssetDatabase.SaveAssets();
        }
        catch(System.Exception e){Debug.LogException(e);errors++;}
        Debug.Log($"TRAPPREFAB results {prefabs+made+kept} checks, {errors} failures ({made} data assets written, {kept} kept, {prefabs} prefab variants)");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Folder(string parent,string name){if(!AssetDatabase.IsValidFolder(parent+"/"+name))AssetDatabase.CreateFolder(parent,name);}
}
