using System.IO;
using UnityEditor;
using System.Linq;
using UnityEngine;

// Builds the Skill Shard items: one definition per learnable ability that is not a starting ability, a shared
// crystal pickup, its mesh, material and one icon per category. Run once:  -executeMethod SkillShardBuild.Make
public static class SkillShardBuild
{
    const string Dir="Assets/Resources/Loadout/Shards/";
    public static void Make()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        var mesh=Crystal();
        AssetDatabase.CreateAsset(mesh,Dir+"ShardMesh.asset");
        var source=Resources.Load<Material>("ExpeditionUnlit");
        var ink=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        ink.color=new Color(.78f,.62f,1f)*1.6f;
        AssetDatabase.CreateAsset(ink,Dir+"ShardGlow.mat");
        var icons=new System.Collections.Generic.Dictionary<AbilityCategory,Texture2D>();
        foreach(AbilityCategory c in System.Enum.GetValues(typeof(AbilityCategory)))
        {
            var tint=c==AbilityCategory.Martial?new Color(1,.72f,.3f):c==AbilityCategory.Arcane?new Color(.62f,.6f,1):new Color(1,.93f,.6f);
            AssetDatabase.CreateAsset(icons[c]=Icon(tint),Dir+c+"ShardIcon.asset");
        }
        // The pickup: a small crystal that gives off a faint violet light. Ordinary treasure does not glow.
        var root=new GameObject("ShardPickup");
        var view=new GameObject("Crystal");
        view.transform.SetParent(root.transform,false);
        view.transform.localScale=new Vector3(.12f,.2f,.12f);
        view.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=view.AddComponent<MeshRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var glow=root.AddComponent<Light>();
        glow.type=LightType.Point;glow.color=new Color(.7f,.55f,1);glow.range=1.6f;glow.intensity=.9f;glow.shadows=LightShadows.None;
        root.AddComponent<BoxCollider>().size=new Vector3(.18f,.36f,.18f);
        root.AddComponent<Rigidbody>().mass=.3f;
        var loot=root.AddComponent<LootItem>();
        ItemDefinition first=null;
        var prefabPath=Dir+"ShardPickup.prefab";
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
        Object.DestroyImmediate(root);
        int made=0;
        foreach(var a in AbilityLibrary.All)
        {
            if(a.unavailable!=null || a.price<=0)continue;
            var d=ScriptableObject.CreateInstance<ItemDefinition>();
            d.id="dungeon.shard."+a.id;
            d.displayName=a.displayName+" Shard";
            d.description=$"A {a.category.ToString().ToLower()} Skill Shard. Carry it out of the dungeon and redeem it at the guild to learn {a.displayName}.";
            d.rarity="Rare";
            d.category=ItemKind.Valuable;
            d.icon=icons[a.category];
            d.weight=.5f;
            d.value=Mathf.RoundToInt(a.price*.35f);
            d.stackLimit=1;
            d.teaches=a.id;
            d.worldPrefab=prefab;
            AssetDatabase.CreateAsset(d,Dir+"Shard_"+a.id+".asset");
            first??=d;made++;
        }
        var edit=PrefabUtility.LoadPrefabContents(prefabPath);
        edit.GetComponent<LootItem>().SetData(first.Create());
        PrefabUtility.SaveAsPrefabAsset(edit,prefabPath);
        PrefabUtility.UnloadPrefabContents(edit);
        AssetDatabase.SaveAssets();
        Debug.Log($"SHARDS made {made} shard definitions in {Dir}");
        if(Application.isBatchMode)EditorApplication.Exit(made>0?0:1);
    }
    // Item 117: swap the generated octahedron for the modelled crystal (Art/PhaseVIII/shard.py -> Shard.fbx) and add
    // a shard for any bought ability that has none yet. Existing shard assets are left as they are.
    // Run once:  -executeMethod SkillShardBuild.Remodel
    public static void Remodel()
    {
        AssetDatabase.Refresh();
        string fbx=Dir+"Shard.fbx";
        var import=(ModelImporter)AssetImporter.GetAtPath(fbx);
        if(!import)throw new System.Exception("Shard.fbx missing");
        import.materialImportMode=ModelImporterMaterialImportMode.None;import.importAnimation=false;import.importCameras=false;import.importLights=false;
        import.importNormals=ModelImporterNormals.Calculate;import.normalSmoothingAngle=1;import.isReadable=false;
        import.SaveAndReimport();
        var mesh=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().First();
        var prefabPath=Dir+"ShardPickup.prefab";
        var edit=PrefabUtility.LoadPrefabContents(prefabPath);
        var view=edit.transform.Find("Crystal");
        view.GetComponent<MeshFilter>().sharedMesh=mesh;
        view.localScale=Vector3.one;view.localPosition=Vector3.zero;view.localRotation=Quaternion.identity;
        edit.GetComponent<BoxCollider>().size=new Vector3(.2f,.36f,.2f);
        PrefabUtility.SaveAsPrefabAsset(edit,prefabPath);
        PrefabUtility.UnloadPrefabContents(edit);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        int made=0;
        foreach(var a in AbilityLibrary.All)
        {
            string path=Dir+"Shard_"+a.id+".asset";
            if(a.unavailable!=null || a.price<=0 || AssetDatabase.LoadAssetAtPath<ItemDefinition>(path))continue;
            var d=ScriptableObject.CreateInstance<ItemDefinition>();
            d.id="dungeon.shard."+a.id;
            d.displayName=a.displayName+" Shard";
            d.description=$"A {a.category.ToString().ToLower()} Skill Shard. Carry it out of the dungeon and redeem it at the guild to learn {a.displayName}.";
            d.rarity="Rare";d.category=ItemKind.Valuable;
            d.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+a.category+"ShardIcon.asset");
            d.weight=.5f;d.value=Mathf.RoundToInt(a.price*.35f);d.stackLimit=1;d.teaches=a.id;d.worldPrefab=prefab;
            AssetDatabase.CreateAsset(d,path);made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"SHARDS remodelled: mesh {mesh.name} {mesh.vertexCount} vertices, bounds {mesh.bounds.size}, {made} new definition(s)");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    // An elongated octahedron with flat shading.
    static Mesh Crystal()
    {
        var top=new Vector3(0,1,0);var bottom=new Vector3(0,-1,0);
        var ring=new Vector3[6];
        for(int i=0;i<6;i++){float t=i*Mathf.PI/3;ring[i]=new Vector3(Mathf.Cos(t),0,Mathf.Sin(t));}
        var v=new System.Collections.Generic.List<Vector3>();var tris=new System.Collections.Generic.List<int>();
        for(int i=0;i<6;i++)
        {
            var a=ring[i];var b=ring[(i+1)%6];
            int n=v.Count;v.AddRange(new[]{top,b,a});tris.AddRange(new[]{n,n+1,n+2});
            n=v.Count;v.AddRange(new[]{bottom,a,b});tris.AddRange(new[]{n,n+1,n+2});
        }
        var mesh=new Mesh{name="Shard"};
        mesh.SetVertices(v);mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }
    static Texture2D Icon(Color tint)
    {
        var t=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++)
        {
            float u=Mathf.Abs(x-32)/14f, w=Mathf.Abs(y-32)/27f;
            bool inside=u+w<=1;
            bool facet=inside && x<32;
            t.SetPixel(x,y,!inside?Color.clear:facet?tint:Color.Lerp(tint,Color.white,.45f));
        }
        t.Apply();
        return t;
    }
}
