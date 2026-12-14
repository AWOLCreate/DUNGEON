using UnityEditor;
using UnityEngine;
using System.Linq;
using Object=UnityEngine.Object;

public static partial class PhaseIIIBuild
{
    static ItemDefinition Item(string key,string title,float weight,int price,bool treasure=false)
    {
        string path="Assets/Bestiary/"+key;
        var obj=new GameObject(title);
        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path+".fbx"),obj.transform,false);
        var r=obj.GetComponentInChildren<Renderer>();
        r.sharedMaterials=r.sharedMaterials.Select(Paint).ToArray();
        var box=obj.AddComponent<BoxCollider>();
        box.size=Vector3.Max(r.bounds.size,Vector3.one*.106f);
        box.center=r.bounds.center;
        var rb=obj.AddComponent<Rigidbody>();rb.mass=Mathf.Max(.18f,weight*.45f);
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.angularDamping=3;
        var d=Asset<ItemDefinition>(key);
        d.id="hunt."+key;d.weight=weight;d.displayName=title;d.value=price;
        d.category=treasure?ItemKind.Valuable:ItemKind.Material;
        d.stackLimit=10;d.rarity=price>=45?"Rare":price>=20?"Uncommon":"Common";
        d.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");
        if(!d.icon)throw new System.Exception("Missing icon "+key);
        obj.AddComponent<LootItem>().SetData(d.Create());
        d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(obj,Dir+key+".prefab");
        Debug.Log("III "+key+" "+box.size);
        Object.DestroyImmediate(obj);
        return d;
    }
    static Harvest Drop(ItemDefinition item,float chance=1,int max=1)=>new(){item=item,chance=chance,guaranteed=chance==1,max=max};
    public static void Proof()
    {
        First();
        var d=Asset<MonsterDefinition>("Scavenger");
        d.harvest=new[]{Drop(Item("Ear","Scavenger Ear",.3f,5)),Drop(Item("Crude","Crude Fang",.5f,8),.65f,2),
            Drop(Item("Tattered","Tattered Hide",2,12),.45f)};
        AssetDatabase.SaveAssets();
        PhaseIIITest.Proof();
    }
}
