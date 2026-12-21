using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Build queue item 7: weapon redesign with Pixal3D. Only the model changes: every weapon keeps its item, stats, grip
// point, length and hit area (sweepStart/sweepEnd live on the item, not the mesh). Art comes from Art/Weapons
// (comfy_run.py, fit.py) into Assets/WeaponArt/<Name>/: <Name>.fbx (objects <Name> and <Name>_LOD1) and three maps.
//   sp.ps1 ... -Method WeaponRemake.List                  every held weapon model, its mesh source and length
//   sp.ps1 ... -Method WeaponRemake.Apply -Extra '-weapons','IronSword,IronDagger'
public static class WeaponRemake
{
    public const string Root="Assets/WeaponArt";
    const float Lod0=.06f,Lod1=.004f;

    static string Arg(string name)
    {
        var a=System.Environment.GetCommandLineArgs();
        int i=System.Array.IndexOf(a,name);
        return i>=0 && i+1<a.Length?a[i+1]:null;
    }

    // Held-item models: every ItemDefinition that is a weapon, a shield, or a conduit (off- or main-hand, not armour).
    public static IEnumerable<(ItemDefinition def,GameObject model)> Held()
    {
        var seen=new HashSet<GameObject>();
        foreach(var g in AssetDatabase.FindAssets("t:ItemDefinition"))
        {
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g));
            if(!d || !d.equippedModel || d.equippedModel.GetComponent<ArmorPiece>())continue;
            if(d.slot!=GearSlot.MainHand && d.slot!=GearSlot.OffHand)continue;
            if(d.light!=LightKind.None)continue;
            if(seen.Add(d.equippedModel))yield return (d,d.equippedModel);
        }
    }

    public static void List()
    {
        var rows=new List<string>{"model\tprefab\tmesh source\tmesh\tlength\tclass\tslot\titem"};
        foreach(var (d,m) in Held().OrderBy(x=>AssetDatabase.GetAssetPath(x.model)))
        {
            var mf=m.GetComponent<MeshFilter>();
            var mesh=mf?mf.sharedMesh:null;
            string src=mesh?AssetDatabase.GetAssetPath(mesh):"(children)";
            float len=mesh?mesh.bounds.size.y:m.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh?f.sharedMesh.bounds.size.y:0).DefaultIfEmpty(0).Max();
            rows.Add($"{m.name}\t{AssetDatabase.GetAssetPath(m)}\t{src}\t{(mesh?mesh.name:"-")}\t{len:0.000}\t{d.weapon}\t{d.slot}\t{d.name}");
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/WeaponList.tsv",rows);
        foreach(var r in rows)Debug.Log("WEAPONS "+r);
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }

    public static void Apply()
    {
        var names=(Arg("-weapons")??"").Split(',').Where(s=>s.Length>0).ToArray();
        int bad=0;
        foreach(var n in names){try{if(!One(n))bad++;}catch(System.Exception e){Debug.LogError("REMAKE "+n+" threw "+e);bad++;}}
        AssetDatabase.SaveAssets();
        Debug.Log($"REMAKE done {names.Length-bad} of {names.Length}");
        if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);
    }

    static T Load<T>(string p) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(p);
    // Unity objects are never null to ??: a missing component is a fake null.
    static T Get<T>(GameObject g) where T:Component{var c=g.GetComponent<T>();return c?c:g.AddComponent<T>();}

    // name: the art folder and the model prefab's name without "Model" (IronSword -> IronSwordModel.prefab).
    public static bool One(string name)
    {
        string dir=$"{Root}/{name}",fbx=$"{dir}/{name}.fbx";
        var model=Held().Select(x=>x.model).FirstOrDefault(m=>m.name==name+"Model");
        if(!model){Debug.LogError($"REMAKE {name}: no held model {name}Model");return false;}
        string prefab=AssetDatabase.GetAssetPath(model);
        var oldMesh=model.GetComponent<MeshFilter>()?.sharedMesh;
        AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceSynchronousImport);
        var mi=(ModelImporter)AssetImporter.GetAtPath(fbx);
        if(mi==null){Debug.LogError($"REMAKE {name}: no {fbx}");return false;}
        // The same import as the old weapon sheets (StarterArms.fbx, Armory.fbx): file scale, axis baked by Blender.
        mi.materialImportMode=ModelImporterMaterialImportMode.None;
        mi.useFileScale=true;mi.globalScale=1;mi.bakeAxisConversion=false;mi.isReadable=false;
        mi.importAnimation=false;mi.animationType=ModelImporterAnimationType.None;mi.addCollider=false;
        mi.importNormals=ModelImporterNormals.Import;mi.importTangents=ModelImporterTangents.CalculateMikk;
        mi.meshCompression=ModelImporterMeshCompression.Off;
        mi.SaveAndReimport();
        Texture2D Tex(string tag,bool srgb,bool normal)
        {
            string p=$"{dir}/{name}_{tag}.png";
            var ti=(TextureImporter)AssetImporter.GetAtPath(p);
            if(ti==null)return null;
            ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            ti.sRGBTexture=srgb;ti.maxTextureSize=1024;ti.mipmapEnabled=true;ti.alphaSource=TextureImporterAlphaSource.FromInput;
            ti.textureCompression=TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
            return Load<Texture2D>(p);
        }
        var baseMap=Tex("Base",true,false);var mask=Tex("Mask",false,false);var nrm=Tex("Normal",false,true);
        string mp=$"{dir}/{name}.mat";
        var mat=Load<Material>(mp);
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,mp);}
        mat.SetTexture("_BaseMap",baseMap);mat.SetColor("_BaseColor",Color.white);
        if(mask)
        {
            mat.SetTexture("_MetallicGlossMap",mask);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);mat.SetFloat("_SmoothnessTextureChannel",0);
            mat.SetTexture("_OcclusionMap",mask);mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_OcclusionStrength",1);
        }
        if(nrm){mat.SetTexture("_BumpMap",nrm);mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",1);}
        EditorUtility.SetDirty(mat);
        var meshes=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToList();
        var m0=meshes.FirstOrDefault(m=>m.name==name);var m1=meshes.FirstOrDefault(m=>m.name==name+"_LOD1");
        if(!m0||!m1){Debug.LogError($"REMAKE {name}: meshes {string.Join(",",meshes.Select(m=>m.name))}");return false;}
        if(oldMesh)
        {
            float a=oldMesh.bounds.size.y,b=m0.bounds.size.y;
            Debug.Log($"REMAKE {name}: length old {a:0.000} new {b:0.000} grip-to-tip old {oldMesh.bounds.max.y:0.000} new {m0.bounds.max.y:0.000}");
            if(Mathf.Abs(a-b)>a*.03f){Debug.LogError($"REMAKE {name}: length differs by more than 3%");return false;}
        }
        var root=PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            root.GetComponent<MeshFilter>().sharedMesh=m0;
            var r0=root.GetComponent<MeshRenderer>();r0.sharedMaterials=new[]{mat};
            var lt=root.transform.Find("LOD1");
            if(!lt){lt=new GameObject("LOD1").transform;lt.SetParent(root.transform,false);}
            var f1=Get<MeshFilter>(lt.gameObject);f1.sharedMesh=m1;
            var r1=Get<MeshRenderer>(lt.gameObject);r1.sharedMaterials=new[]{mat};
            r1.shadowCastingMode=ShadowCastingMode.On;
            lt.gameObject.layer=root.layer;
            // The held view and anyone close see LOD0; other players across a room see the cut version.
            var lg=Get<LODGroup>(root);
            lg.SetLODs(new[]{new LOD(Lod0,new Renderer[]{r0}),new LOD(Lod1,new Renderer[]{r1})});
            lg.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root,prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        Debug.Log($"REMAKE {name}: {prefab} LOD0 {m0.triangles.Length/3} tris, LOD1 {m1.triangles.Length/3} tris");
        return true;
    }
}

