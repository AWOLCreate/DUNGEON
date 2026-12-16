using System.Linq;
using UnityEditor;
using UnityEngine;

// Item and loot models: every valuable reads as its own thing on the floor.   -executeMethod LootModelsCheck.Run
public static class LootModelsCheck
{
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"LOOTCHECK PASS ":"LOOTCHECK FAIL ")+label);}
    public static void Run()
    {
        count=errors=0;
        var items=AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(i=>i && i.worldPrefab).ToList();
        // No two items share a world model, apart from skill shards (one crystal, tinted per ability).
        var shared=items.Where(i=>string.IsNullOrEmpty(i.teaches)).GroupBy(i=>i.worldPrefab).Where(g=>g.Count()>1).ToList();
        foreach(var g in shared)Debug.Log("LOOTCHECK shared "+g.Key.name+": "+string.Join(", ",g.Select(i=>i.displayName)));
        Ok(shared.Count==0,$"no two non-shard items share a world model ({items.Count} items, {shared.Count} shared)");
        foreach(var pair in LootModelsBuild.Models)
        {
            var item=items.FirstOrDefault(i=>i.id==pair.Key);
            Ok(item && item.worldPrefab.name==pair.Value+"Loot" && item.worldPrefab.GetComponent<LootItem>() && item.worldPrefab.GetComponent<Collider>() && item.worldPrefab.GetComponent<Rigidbody>(),
                $"{pair.Key} lies as its own {pair.Value} model with a collider, body and LootItem");
        }
        // No material in the game is the magenta 'no colour given' fallback.
        var magenta=AssetDatabase.FindAssets("t:Material",new[]{"Assets/Resources"}).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m=>m && m.HasProperty("_BaseColor") && m.GetColor("_BaseColor")==new Color(1,0,1,1)).Select(m=>m.name).ToList();
        Ok(magenta.Count==0,"no material in Resources is the magenta fallback "+string.Join(",",magenta));
        // Shards glow their ability's colour.
        var shards=items.Where(i=>!string.IsNullOrEmpty(i.teaches)).ToList();
        var tints=new System.Collections.Generic.HashSet<string>();
        int lit=0;
        foreach(var s in shards)
        {
            var o=(GameObject)PrefabUtility.InstantiatePrefab(s.worldPrefab);
            var loot=o.GetComponent<LootItem>();loot.SetData(s.Create());
            var r=o.GetComponentInChildren<Renderer>();var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);
            var c=block.GetColor("_EmissionColor");
            if(loot.Tint.HasValue && c==loot.Tint.Value*1.6f)lit++;
            tints.Add(ColorUtility.ToHtmlStringRGB(loot.Tint??Color.black));
            Object.DestroyImmediate(o);
        }
        Ok(shards.Count>0 && lit==shards.Count,$"every shard on the floor glows its ability's colour ({lit}/{shards.Count})");
        Ok(tints.Count>=5,$"shards come in at least five colours ({tints.Count})");
        var plain=items.First(i=>i.id=="hunt.Goblet");
        var g2=(GameObject)PrefabUtility.InstantiatePrefab(plain.worldPrefab);var l2=g2.GetComponent<LootItem>();l2.SetData(plain.Create());
        Ok(!l2.Tint.HasValue,"an ordinary valuable is not tinted");Object.DestroyImmediate(g2);
        Debug.Log($"LOOTCHECK {count-errors}/{errors}");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
}
