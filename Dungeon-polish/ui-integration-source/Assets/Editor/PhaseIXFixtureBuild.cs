using System.IO;
using UnityEditor;
using UnityEngine;

// Phase IX: the Ancient Key (definition, pickup, icon). Built from primitives; a modelled key can replace the prefab later.
//   Unity -batchmode -executeMethod PhaseIXFixtureBuild.Build
public static class PhaseIXFixtureBuild
{
    const string Dir="Assets/Resources/Loadout/";
    static GameObject Part(Transform parent,PrimitiveType shape,Vector3 at,Vector3 size,Vector3 euler,Material m)
    {
        var o=GameObject.CreatePrimitive(shape);
        o.transform.SetParent(parent,false);o.transform.localPosition=at;o.transform.localScale=size;o.transform.localEulerAngles=euler;
        o.GetComponent<Renderer>().sharedMaterial=m;
        Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static void Icon(string path)
    {
        const int n=96;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
        var clear=new Color(0,0,0,0);var brass=new Color(.86f,.68f,.27f,1);var dark=new Color(.45f,.33f,.1f,1);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=x-n*.5f,v=y-n*.5f;
            // Drawn along the diagonal: bow at the lower left, bit at the upper right.
            float a=(u+v)*.7071f,b=(v-u)*.7071f;
            float ring=Mathf.Abs(new Vector2(a+26,b).magnitude-11);
            bool bow=ring<4.5f,shaft=a>-16 && a<34 && Mathf.Abs(b)<3.2f,bit=(a>20 && a<25 || a>29 && a<34) && b<0 && b>-13;
            bool edge=ring>3.2f && ring<4.5f || shaft && Mathf.Abs(b)>2.2f;
            t.SetPixel(x,y,bow||shaft||bit?(edge?dark:brass):clear);
        }
        t.Apply();
        File.WriteAllBytes(path,t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }
    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        Icon(Dir+"AncientKeyIcon.png");
        AssetDatabase.Refresh();
        var icon=(TextureImporter)AssetImporter.GetAtPath(Dir+"AncientKeyIcon.png");
        icon.alphaIsTransparency=true;icon.mipmapEnabled=false;icon.SaveAndReimport();
        var path=Dir+"AncientKey.asset";
        var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,path);}
        d.id="ancient_key";d.displayName="Ancient Key";d.rarity="Uncommon";
        d.description="A heavy brass key, green in the wards. Somewhere below there is a lock it still fits; it will not come out again.";
        d.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"AncientKeyIcon.png");
        d.category=ItemKind.Quest;d.slot=GearSlot.None;d.weight=.3f;d.value=5;d.stackLimit=3;
        var brass=Resources.Load<Material>("Hunt/Brass");
        var root=new GameObject("AncientKeyPickup");
        Part(root.transform,PrimitiveType.Cylinder,Vector3.zero,new Vector3(.03f,.11f,.03f),new Vector3(0,0,90),brass);
        Part(root.transform,PrimitiveType.Sphere,new Vector3(-.14f,0,0),new Vector3(.1f,.1f,.025f),Vector3.zero,brass);
        Part(root.transform,PrimitiveType.Cube,new Vector3(.08f,-.03f,0),new Vector3(.02f,.06f,.02f),Vector3.zero,brass);
        Part(root.transform,PrimitiveType.Cube,new Vector3(.11f,-.025f,0),new Vector3(.02f,.05f,.02f),Vector3.zero,brass);
        root.AddComponent<BoxCollider>().size=new Vector3(.34f,.12f,.06f);
        root.AddComponent<Rigidbody>().mass=.3f;
        root.AddComponent<LootItem>().SetData(d.Create());
        d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+"AncientKeyPickup.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"IXBUILD key id={d.id} pickup={(d.worldPrefab?d.worldPrefab.name:"-")} icon={(d.icon?d.icon.width:0)}");
        Debug.Log("IXBUILD results 1 checks, "+(d.worldPrefab && d.icon?0:1)+" failures");
        EditorApplication.Exit(d.worldPrefab && d.icon?0:1);
    }
}
