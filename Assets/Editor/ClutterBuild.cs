using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Room dressing: paints Resources/Kista/Clutter/Clutter.fbx (Art/PhaseX/Clutter/clutter.py) and saves one prefab per piece
// beside it: mesh and materials only, no collider; what stands up throws a shadow, a mark on the floor does not.   -executeMethod ClutterBuild.Run
public static class ClutterBuild
{
    const string Dir="Assets/Resources/Kista/Clutter/";
    static readonly Dictionary<string,(string hex,float metal,float smooth,float glow)> Palette=new(){
        {"Bone",("d9cfb4",0,.3f,0)},{"Socket",("2a2420",0,.1f,0)},{"Straw",("c9a95a",0,.15f,0)},{"StrawDark",("9a8248",0,.1f,0)},
        {"Iron",("4e5258",.85f,.4f,0)},{"Wood",("6e4c2e",0,.2f,0)},{"Water",("2a3a44",0,.9f,0)},{"Wax",("e8dcc0",0,.35f,0)},
        {"Fuse",("2a2420",0,.1f,0)},{"Flame",("ffb54a",0,.5f,3)},{"Leather",("6b4a32",0,.3f,0)},{"Gold",("d6a640",.95f,.7f,0)},
        {"Steel",("9aa0a8",.9f,.6f,0)},{"ShieldPaint",("5a2a24",0,.3f,0)},{"Stone",("7b7468",0,.15f,0)},{"StoneDark",("5a554e",0,.12f,0)},
        {"Clay",("9a6a4a",0,.15f,0)},{"ClayDark",("4a3024",0,.1f,0)},{"Pewter",("8a8e90",.7f,.45f,0)},{"BookRed",("6e2222",0,.25f,0)},{"BookBrown",("5a3e26",0,.25f,0)},
        {"BookGreen",("2e4a30",0,.25f,0)},{"Parchment",("e2d2a4",0,.15f,0)},
        {"StainDark",("221d1a",0,.2f,0)},{"BloodDark",("3a0e0c",0,.55f,0)},{"Puddle",("161c20",.1f,.78f,0)},{"Moss",("34482a",0,.1f,0)},{"MossLight",("4c6236",0,.1f,0)}};
    static Material Paint(string key)
    {
        if(!Palette.TryGetValue(key,out var c))throw new System.Exception("Clutter palette has no "+key);
        string path=Dir+"Clutter"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        ColorUtility.TryParseHtmlString("#"+c.hex,out var tint);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",c.metal);m.SetFloat("_Smoothness",c.smooth);m.enableInstancing=true;
        if(c.glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*c.glow);}
        else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
        EditorUtility.SetDirty(m);return m;
    }
    public static void Run()
    {
        string fbx=Dir+"Clutter.fbx";
        AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate);
        var imp=(ModelImporter)AssetImporter.GetAtPath(fbx);
        if(imp.importAnimation || !imp.bakeAxisConversion){imp.importAnimation=false;imp.bakeAxisConversion=true;imp.SaveAndReimport();}
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if(!kit)throw new System.Exception("Clutter.fbx missing: run Art/PhaseX/Clutter/clutter.py");
        int n=0;
        foreach(var src in kit.GetComponentsInChildren<MeshFilter>())
        {
            var o=new GameObject(src.name);
            o.AddComponent<MeshFilter>().sharedMesh=src.sharedMesh;
            var r=o.AddComponent<MeshRenderer>();
            r.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>Paint(m.name.Split(' ')[0])).ToArray();
            r.shadowCastingMode=RoomClutter.Marks.Contains(src.name)?ShadowCastingMode.Off:ShadowCastingMode.On;r.lightProbeUsage=LightProbeUsage.Off;
            PrefabUtility.SaveAsPrefabAsset(o,Dir+src.name+".prefab");
            Debug.Log($"CLUTTERBUILD {src.name} {r.bounds.size}");
            Object.DestroyImmediate(o);n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("CLUTTERBUILD done "+n);
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
