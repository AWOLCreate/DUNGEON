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

    // For fit.py: each listed model's renderers (all children, primitives included) as one OBJ in the model's own
    // space, written in Unity axes; fit.py turns it into the Blender frame. -weapons Name1,Name2 -objOut <folder>
    public static void Export()
    {
        var names=(Arg("-weapons")??"").Split(',').Where(s=>s.Length>0).ToArray();
        string dir=Arg("-objOut")??Path.GetFullPath("Logs/WeaponObj");Directory.CreateDirectory(dir);
        foreach(var n in names)
        {
            var model=Held().Select(x=>x.model).FirstOrDefault(m=>m.name==n+"Model");
            if(!model){Debug.LogError("EXPORT no "+n);continue;}
            var sb=new System.Text.StringBuilder();int baseIndex=1;
            foreach(var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!mf.sharedMesh || mf.name=="LOD1")continue;
                var r=mf.GetComponent<Renderer>();if(r && !r.enabled)continue;
                var mesh=mf.sharedMesh;
                var toRoot=model.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                var vs=mesh.vertices;
                foreach(var v in vs){var w=toRoot.MultiplyPoint3x4(v);sb.Append($"v {w.x:R} {w.y:R} {w.z:R}\n");}
                var t=mesh.triangles;
                for(int i=0;i<t.Length;i+=3)sb.Append($"f {t[i]+baseIndex} {t[i+1]+baseIndex} {t[i+2]+baseIndex}\n");
                baseIndex+=vs.Length;
            }
            File.WriteAllText(Path.Combine(dir,n+".obj"),sb.ToString());
            Debug.Log($"EXPORT {n} -> {Path.Combine(dir,n+".obj")} {baseIndex-1} verts");
        }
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
        // the old shape's box in model space: its own mesh, or for a model built from parts, every visible part together
        Bounds? oldB=null;
        foreach(var pf in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!pf.sharedMesh||pf.name=="LOD1"||pf.name=="Remade")continue;
            var pr=pf.GetComponent<MeshRenderer>();if(!pr||!pr.enabled)continue;
            var mx=model.transform.worldToLocalMatrix*pf.transform.localToWorldMatrix;var bb=pf.sharedMesh.bounds;
            for(int k=0;k<8;k++){var p=mx.MultiplyPoint3x4(bb.center+Vector3.Scale(bb.extents,new Vector3((k&1)*2-1,(k&2)-1,(k&4)/2-1)));if(oldB==null)oldB=new Bounds(p,Vector3.zero);else{var q=oldB.Value;q.Encapsulate(p);oldB=q;}}
        }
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
        if(oldB!=null)
        {
            var ob=oldB.Value;
            float a=ob.size.y,b=m0.bounds.size.y;
            Debug.Log($"REMAKE {name}: length old {a:0.000} new {b:0.000} grip-to-tip old {ob.max.y:0.000} new {m0.bounds.max.y:0.000}");
            if(Mathf.Abs(a-b)>a*.03f){Debug.LogError($"REMAKE {name}: length differs by more than 3%");return false;}
            // the grip sits on the same line: the ends along the length and the centre across it must match
            var dc=m0.bounds.center-ob.center;
            if(Mathf.Abs(ob.min.y-m0.bounds.min.y)>.02f||new Vector2(dc.x,dc.z).magnitude>.15f){Debug.LogError($"REMAKE {name}: new mesh is offset from the old one (centre {dc}, butt {m0.bounds.min.y:0.000} vs {ob.min.y:0.000})");return false;}
        }
        var root=PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            GameObject holder=root;
            if(!root.GetComponent<MeshFilter>())
            {
                // A model built from parts (primitives and pieces of other sheets): the remade mesh replaces every
                // part. Parts that are only a mesh go; anything carrying more (lights, effects) stays, unrendered.
                var t=root.transform.Find("Remade");
                if(!t){t=new GameObject("Remade").transform;t.SetParent(root.transform,false);t.gameObject.layer=root.layer;}
                holder=t.gameObject;
                foreach(var mr in root.GetComponentsInChildren<MeshRenderer>(true).Where(x=>x.gameObject!=holder && x.name!="LOD1").ToList())
                {
                    var g=mr.gameObject;
                    bool bare=g.transform.childCount==0 && g.GetComponents<Component>().All(k=>k is Transform||k is MeshFilter||k is MeshRenderer);
                    if(bare)Object.DestroyImmediate(g);else mr.enabled=false;
                }
            }
            Get<MeshFilter>(holder).sharedMesh=m0;
            var r0=Get<MeshRenderer>(holder);r0.sharedMaterials=new[]{mat};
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

    // What lies on the ground shows the model the hand holds. The remakes changed the held prefabs only, so a pickup built from
    // the old meshes is given the held prefab itself, nested as the armory's pickups have it: a later change of model reaches both.
    // The way it lies, its item and its weight stay as they were.
    //   sp.ps1 ... -Method WeaponRemake.Drops
    public static void Drops()
    {
        int checks=0,failures=0,changed=0;
        void Ok(bool ok,string what){checks++;if(!ok)failures++;Debug.Log($"DROPS {(ok?"ok  ":"FAIL")} {what}");}
        bool Remade(GameObject g)=>g.GetComponentsInChildren<MeshFilter>(true).Any(f=>f.sharedMesh && AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Root+"/"));
        foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition"))
        {
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if(!d || !d.equippedModel || !d.worldPrefab || d.slot!=GearSlot.MainHand && d.slot!=GearSlot.OffHand || !Remade(d.equippedModel))continue;
            string path=AssetDatabase.GetAssetPath(d.worldPrefab);
            if(!AssetDatabase.GetDependencies(path,false).Contains(AssetDatabase.GetAssetPath(d.equippedModel)))
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var old=root.transform.Find("Model");
                    // A plain parcel (the ward) has no model of its own: its boxes make way for one.
                    var turn=old?old.localRotation:Quaternion.Euler(0,0,-90);int layer=root.layer;
                    var gone=old?new List<GameObject>{old.gameObject}:root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.gameObject!=root).Select(r=>r.gameObject).ToList();
                    foreach(var g in gone)Object.DestroyImmediate(g);
                    var show=(GameObject)PrefabUtility.InstantiatePrefab(d.equippedModel,root.transform);
                    show.name="Model";show.layer=layer;
                    show.transform.localPosition=Vector3.zero;show.transform.localRotation=turn;
                    var seen=show.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.name!="LOD1").Select(r=>r.bounds).ToList();
                    var all=seen[0];foreach(var b in seen)all.Encapsulate(b);
                    show.transform.localPosition=root.transform.InverseTransformVector(root.transform.position-all.center);
                    var box=root.GetComponent<BoxCollider>();
                    if(box){box.center=Vector3.zero;box.size=Vector3.Max(all.size,new Vector3(.08f,.05f,.08f));}
                    PrefabUtility.SaveAsPrefabAsset(root,path);changed++;
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var now=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Ok(now && now==d.worldPrefab && now.GetComponent<LootItem>() && now.GetComponent<Rigidbody>() && now.GetComponent<Collider>(),$"{d.displayName}: still a pickup");
            var shown=now.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().enabled).Select(f=>f.sharedMesh).ToHashSet();
            var held=d.equippedModel.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().enabled).Select(f=>f.sharedMesh).ToHashSet();
            Ok(shown.SetEquals(held),$"{d.displayName}: the ground shows the held model");
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"DROPS changed {changed} pickups");
        Debug.Log($"DROPS results {checks} checks, {failures} failures");
        if(Application.isBatchMode)EditorApplication.Exit(failures>0?1:0);
    }
}
