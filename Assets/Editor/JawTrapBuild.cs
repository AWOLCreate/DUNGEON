using System.Linq;
using UnityEditor;
using UnityEngine;

// The Jaw Trap item's own model and icon (R51D.3), replacing the caltrops placeholders it was made with.
// Art/PhaseX/Loot/jaw_trap.py writes Assets/Resources/Loot/JawTrap.fbx and Assets/Resources/Loadout/JawTrapIcon.png; this
// paints the model with the loot materials, saves Assets/Resources/Loot/JawTrapLoot.prefab and points the item at both.
// The item's id, GUID, weight and value are untouched.   -executeMethod JawTrapBuild.Run
public static class JawTrapBuild
{
    const string Fbx="Assets/Resources/Loot/JawTrap.fbx",Icon="Assets/Resources/Loadout/JawTrapIcon.png",Item="Assets/Resources/Loadout/JawTrap.asset";
    static Material Paint(string key)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/Resources/Loot/Loot{key}.mat");
        if(m)return m;
        // Rust is the jaw trap's own (the loot palette has no rusted chain).
        string path="Assets/Resources/Loot/LootRust.mat";
        m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        ColorUtility.TryParseHtmlString("#6e3a22",out var tint);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",.35f);m.SetFloat("_Smoothness",.25f);m.enableInstancing=true;
        EditorUtility.SetDirty(m);
        return m;
    }
    // A look at the pickup as Unity draws it (URP, its loot materials), on a slab under a lamp.
    static void Shot(ItemDefinition item)
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Single);
        var root=new GameObject("JawTrap look");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(root.transform);floor.transform.localScale=new Vector3(2,.1f,2);floor.transform.position=new Vector3(0,-.05f,0);
        var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Loot/LootStone.mat");if(stone)floor.GetComponent<Renderer>().sharedMaterial=stone;
        var t=(GameObject)PrefabUtility.InstantiatePrefab(item.worldPrefab);t.transform.SetParent(root.transform);
        var lamp=new GameObject("Lamp").AddComponent<Light>();lamp.transform.SetParent(root.transform);lamp.type=LightType.Directional;lamp.intensity=1.6f;lamp.transform.rotation=Quaternion.Euler(50,-30,0);
        var cam=new GameObject("Cam").AddComponent<Camera>();cam.transform.SetParent(root.transform);cam.backgroundColor=new Color(.08f,.08f,.1f);cam.clearFlags=CameraClearFlags.SolidColor;
        cam.transform.position=new Vector3(0,.42f,-.5f);cam.transform.LookAt(new Vector3(0,0,0));cam.fieldOfView=50;cam.nearClipPlane=.02f;
        var rt=new RenderTexture(800,500,24);cam.targetTexture=rt;cam.Render();
        var was=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(800,500,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,800,500),0,0);tex.Apply();RenderTexture.active=was;
        System.IO.File.WriteAllBytes("C:/Users/Titan/Documents/Dungeon-logs/JawTrapLoot.png",tex.EncodeToPNG());
        Object.DestroyImmediate(tex);rt.Release();
        Object.DestroyImmediate(root);
    }
    public static void Run()
    {
        AssetDatabase.ImportAsset(Fbx,ImportAssetOptions.ForceUpdate);
        var imp=(ModelImporter)AssetImporter.GetAtPath(Fbx);
        if(imp.importAnimation || !imp.bakeAxisConversion || imp.materialImportMode!=ModelImporterMaterialImportMode.None)
        {imp.importAnimation=false;imp.bakeAxisConversion=true;imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.SaveAndReimport();}
        AssetDatabase.ImportAsset(Icon,ImportAssetOptions.ForceUpdate);
        var ti=(TextureImporter)AssetImporter.GetAtPath(Icon);
        if(!ti.alphaIsTransparency || ti.mipmapEnabled){ti.alphaIsTransparency=true;ti.mipmapEnabled=false;ti.SaveAndReimport();}
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Item);
        if(!model || !item)throw new System.Exception("JawTrap.fbx or JawTrap.asset missing: run Art/PhaseX/Loot/jaw_trap.py");
        var src=model.GetComponentsInChildren<MeshFilter>().First();
        var slots=src.sharedMesh.subMeshCount;
        string[] keys={"Iron","BlackIron","Rust"};
        var o=new GameObject("JawTrapLoot");
        var holder=new GameObject("Model");holder.transform.SetParent(o.transform,false);
        holder.AddComponent<MeshFilter>().sharedMesh=src.sharedMesh;
        var r=holder.AddComponent<MeshRenderer>();
        r.sharedMaterials=Enumerable.Range(0,slots).Select(i=>Paint(keys[Mathf.Min(i,keys.Length-1)])).ToArray();
        var b=r.bounds;
        var box=o.AddComponent<BoxCollider>();box.center=b.center;box.size=Vector3.Max(b.size,Vector3.one*.06f);
        o.AddComponent<Rigidbody>().mass=Mathf.Max(.2f,item.weight);
        o.AddComponent<LootItem>().SetData(item.Create());
        item.worldPrefab=PrefabUtility.SaveAsPrefabAsset(o,"Assets/Resources/Loot/JawTrapLoot.prefab");
        item.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
        EditorUtility.SetDirty(item);
        Object.DestroyImmediate(o);
        AssetDatabase.SaveAssets();
        Shot(item);
        Debug.Log($"JAWTRAPBUILD model {b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} m, {slots} materials, icon {(item.icon?item.icon.width+" px":"missing")}, prefab {AssetDatabase.GetAssetPath(item.worldPrefab)}");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
