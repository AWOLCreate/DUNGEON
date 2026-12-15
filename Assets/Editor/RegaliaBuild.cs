using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

// Phase VIII+ item 100: turns Regalia.fbx (Art/PhaseVI/regalia.py) into the Sovereign's reward items and pickups,
// and sets what carving his remains gives. Run: PhaseVIBuild.Regalia
public static partial class PhaseVIBuild
{
    public static void Regalia()
    {
        AssetDatabase.Refresh();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Regalia.fbx");
        if(!kit)throw new System.Exception("Regalia.fbx missing");
        var rows=new Dictionary<string,(string id,string name,string text,float weight,int value)>
        {
            {"Plate",("kista.Plate","Sovereign Armor Fragment","Three lames of the Last Sovereign's pauldron. The azure has not left the crack.",6,120)},
            {"Blade",("kista.Blade","Sovereign's Blade Fragment","The last hand and a half of the royal greatsword, snapped on a slant.",5,150)},
            {"Signet",("kista.Seal","Kista Royal Seal","The signet of the house of Kista. Whoever carries it speaks for a kingdom that is gone.",1,180)},
        };
        var made=new Dictionary<string,ItemDefinition>();
        foreach(var mesh in kit.GetComponentsInChildren<MeshFilter>())
        {
            if(!rows.TryGetValue(mesh.name,out var row))continue;
            var o=new GameObject(mesh.name);
            o.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var r=o.AddComponent<MeshRenderer>();
            // Blender renames a repeated material (Brass.001): use the kit's own material of that name.
            r.sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Dir+m.name.Split('.')[0]+".mat")??Paint(m)).ToArray();
            Debug.Log("VIII regalia "+o.name+" "+r.bounds);
            var item=Asset<ItemDefinition>("Royal"+o.name);
            item.id=row.id;item.displayName=row.name;item.description=row.text;
            item.category=ItemKind.Valuable;item.weight=row.weight;item.value=row.value;
            item.rarity="Royal";item.stackLimit=1;
            var box=o.AddComponent<BoxCollider>();box.center=r.bounds.center;box.size=r.bounds.size;
            o.AddComponent<Rigidbody>().mass=item.weight;
            o.AddComponent<LootItem>().SetData(item.Create());
            item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(o,Dir+o.name+".prefab");
            made[o.name]=item;
            Object.DestroyImmediate(o);
        }
        if(made.Count!=3)throw new System.Exception("Regalia pieces missing: "+made.Count);
        var king=Asset<MonsterDefinition>("Regent");
        king.carveSeconds=2.6f;
        king.harvest=new[]{new Harvest{item=made["Plate"],guaranteed=true},new Harvest{item=made["Blade"],guaranteed=true}};
        AssetDatabase.SaveAssets();
        Debug.Log("VIII regalia built "+string.Join(", ",made.Values.Select(i=>i.displayName)));
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
