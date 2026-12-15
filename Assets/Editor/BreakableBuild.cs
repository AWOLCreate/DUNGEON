using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Makes Assets/Resources/Breakables/{Crate,Barrel,Urn,Jar}.prefab from the Blender models (Art/PhaseVIII/breakables.py, models in Assets/Models/Breakables).
//   Unity -batchmode -executeMethod BreakableBuild.Build
public static class BreakableBuild
{
    const string Folder="Assets/Resources/Breakables";
    // The colours of breakables.py, as the kit's materials are made.
    static readonly Dictionary<string,string> colours=new(){{"Plank","8a6142"},{"Board","6e4a32"},{"Iron","3c3d46"},{"Clay","b2643f"},{"Glaze","2f6f86"},{"Slip","d9c39a"}};
    public static void Build()
    {
        var template=Resources.Load<Material>("Kista/Slate");
        var paints=new Dictionary<string,Material>();
        foreach(var kv in colours)
        {
            string path=$"{Folder}/{kv.Key}.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(template);AssetDatabase.CreateAsset(m,path);}
            ColorUtility.TryParseHtmlString("#"+kv.Value,out var c);
            m.SetColor("_BaseColor",c);m.color=c;m.SetFloat("_Smoothness",kv.Key is "Glaze"?.45f:kv.Key=="Iron"?.3f:.12f);
            EditorUtility.SetDirty(m);paints[kv.Key]=m;
        }
        foreach(var (label,kind) in new[]{("Crate","Wood"),("Barrel","Wood"),("Urn","Clay"),("Jar","Clay")})
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Breakables/{label}.fbx");
            if(!model){Debug.LogError("Missing model "+label);continue;}
            var whole=model.transform.Find("Whole");
            var parts=model.transform.Cast<Transform>().Where(t=>t.name.StartsWith("P")).OrderBy(t=>t.name).ToArray();
            Material Paint(Material imported)=>paints.TryGetValue(imported.name.Split(' ')[0],out var m)?m:paints["Plank"];
            var root=new GameObject(label);
            root.AddComponent<MeshFilter>().sharedMesh=whole.GetComponent<MeshFilter>().sharedMesh;
            root.AddComponent<MeshRenderer>().sharedMaterials=whole.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var bounds=whole.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box=root.AddComponent<BoxCollider>();
            // Round pots stand inside a slightly narrower box, so a blow must reach the pot itself.
            float narrow=kind=="Clay"?.82f:.96f;
            box.center=bounds.center;box.size=new Vector3(bounds.size.x*narrow,bounds.size.y,bounds.size.z*narrow);
            // Left out of the baked floor; while whole it carves its own hole, which closes when it breaks.
            root.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
            var block=root.AddComponent<NavMeshObstacle>();block.shape=NavMeshObstacleShape.Box;block.center=box.center;block.size=box.size;block.carving=true;
            var prop=root.AddComponent<Breakable>();
            prop.material=kind;
            prop.lootChance=label switch{"Crate"=>.3f,"Barrel"=>.2f,"Urn"=>.25f,_=>.15f};
            prop.pieces=parts.Select(t=>t.GetComponent<MeshFilter>().sharedMesh).ToArray();
            prop.at=parts.Select(t=>whole.InverseTransformPoint(t.position)).ToArray();
            prop.turn=parts.Select(t=>Quaternion.Inverse(whole.rotation)*t.rotation).ToArray();
            prop.paint=parts.Select(t=>Paint(t.GetComponent<MeshRenderer>().sharedMaterial)).ToArray();
            PrefabUtility.SaveAsPrefabAsset(root,$"{Folder}/{label}.prefab");
            Object.DestroyImmediate(root);
            Debug.Log($"BREAKABLE {label}: {prop.pieces.Length} pieces, size {bounds.size}");
        }
        AssetDatabase.SaveAssets();
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
