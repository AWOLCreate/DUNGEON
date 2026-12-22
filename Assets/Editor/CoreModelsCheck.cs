using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// The three-stops package: every model in Art/CorePass/CORE_MANIFEST.json as Unity imported it.
//   -executeMethod CoreModelsCheck.Run   prints "CORE results N checks, M failures"
// z in the manifest is z in the game (Art/CorePass/core.py), so matching bounds also prove the axes.
public static class CoreModelsCheck
{
    [Serializable] class Entry{public string model;public float[] min,max;public int tris;public string[] materials;public string note;}
    [Serializable] class Manifest{public Entry[] models;}
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CORE FAIL "+what);}else Debug.Log("CORE ok "+what);}
    static string S(Vector3 v)=>$"({v.x:0.###}, {v.y:0.###}, {v.z:0.###})";
    static bool Near(Vector3 a,Vector3 b)=>Mathf.Abs(a.x-b.x)<=.02f && Mathf.Abs(a.y-b.y)<=.02f && Mathf.Abs(a.z-b.z)<=.02f;
    // Exact, from the vertices: renderer bounds are boxes around boxes when a part is turned.
    static Bounds Measure(GameObject o)
    {
        var b=new Bounds();bool any=false;
        foreach(var f in o.GetComponentsInChildren<MeshFilter>())
        {
            var m=f.transform.localToWorldMatrix;
            foreach(var v in f.sharedMesh.vertices){var p=m.MultiplyPoint3x4(v);if(any)b.Encapsulate(p);else{b=new Bounds(p,Vector3.zero);any=true;}}
        }
        return b;
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        count=errors=0;
        try
        {
            var all=JsonUtility.FromJson<Manifest>(File.ReadAllText("Art/CorePass/CORE_MANIFEST.json"));
            Ok(all.models.Length>=36,$"the manifest names {all.models.Length} models");
            foreach(var e in all.models)
            {
                var source=Resources.Load<GameObject>("Core/Models/"+e.model);
                if(!source){Ok(false,e.model+" does not load");continue;}
                var o=Object.Instantiate(source,Vector3.zero,source.transform.rotation);
                var b=Measure(o);
                Vector3 lo=new(e.min[0],e.min[1],e.min[2]),hi=new(e.max[0],e.max[1],e.max[2]);
                bool same=Near(b.min,lo) && Near(b.max,hi);
                bool flipped=!same && Near(b.min,new Vector3(lo.x,lo.y,-hi.z)) && Near(b.max,new Vector3(hi.x,hi.y,-lo.z));
                Ok(same,$"{e.model} is {S(b.min)} to {S(b.max)}"+(same?"":$", the manifest says {S(lo)} to {S(hi)}"+(flipped?" (MIRRORED in z)":"")));
                var mats=o.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().ToList();
                var strange=mats.Where(m=>!m || !AssetDatabase.GetAssetPath(m).StartsWith("Assets/Resources/Art/Materials/")).Select(m=>m?m.name:"none").ToList();
                Ok(strange.Count==0 && mats.Select(m=>m.name).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(e.materials.OrderBy(x=>x,StringComparer.Ordinal)),$"{e.model} wears {string.Join(" ",mats.Select(m=>m?m.name:"none"))}"+(strange.Count>0?", not the project's: "+string.Join(" ",strange):""));
                Ok(!o.GetComponentInChildren<Collider>(true),e.model+" has no collider");
                Object.DestroyImmediate(o);
            }
            foreach(var path in Directory.GetFiles("Assets/Resources/UI/Guide","*.png"))
            {
                var t=Resources.Load<Texture2D>("UI/Guide/"+Path.GetFileNameWithoutExtension(path));
                Ok(t && t.mipmapCount>1 && t.filterMode==FilterMode.Trilinear && t.wrapMode==TextureWrapMode.Clamp,$"{Path.GetFileName(path)} loads with mipmaps, trilinear, clamped");
            }
        }
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Debug.Log($"CORE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
}
