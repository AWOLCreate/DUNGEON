using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 23: turns Assets/Models/Appearance/Appearance.fbx (Art/PhaseX/Appearance/cosmetics.py) into
// Resources/Appearance/AppearanceParts.prefab. The model is imported exactly as the body is (same scale and axes), so
// every piece sits in the body's model space; the bone list comes from Appearance.bones.txt beside the model.
//   -executeMethod AppearanceBuild.Build
public static class AppearanceBuild
{
    const string Model="Assets/Models/Appearance/Appearance.fbx",Bones="Assets/Models/Appearance/Appearance.bones.txt";
    const string Out="Assets/Resources/Appearance/AppearanceParts.prefab",Mats="Assets/Models/Appearance/Materials";
    static readonly (string name,string hex,float smooth)[] Palette=
        {("Hair","5a3b28",.25f),("Cloth","5d6f8a",.1f),("Trim","c9a45a",.55f),("Leather","6b4630",.3f),("Metal","9aa3ad",.6f),("Ink","262230",.7f)};
    public static void Build()
    {
        int code=0;
        try{Make();}
        catch(System.Exception e){Debug.LogException(e);code=1;}
        if(Application.isBatchMode)EditorApplication.Exit(code);
    }
    static void Make()
    {
        var body=(ModelImporter)AssetImporter.GetAtPath("Assets/CharacterValidation/DungeonMotion.fbx");
        var im=(ModelImporter)AssetImporter.GetAtPath(Model);
        im.globalScale=body.globalScale;im.useFileScale=body.useFileScale;im.bakeAxisConversion=body.bakeAxisConversion;
        im.importAnimation=false;im.animationType=ModelImporterAnimationType.None;im.importCameras=false;im.importLights=false;
        im.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        im.SaveAndReimport();
        Directory.CreateDirectory(Mats);Directory.CreateDirectory(Path.GetDirectoryName(Out));
        var clay=AssetDatabase.LoadAssetAtPath<Material>("Assets/CharacterValidation/CharacterClay.mat");
        foreach(var (name,hex,smooth) in Palette)
        {
            string path=Mats+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(clay);AssetDatabase.CreateAsset(m,path);}
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            EditorUtility.SetDirty(m);
        }
        var lines=File.ReadAllLines(Bones).Where(l=>l.Trim()!="").Select(l=>l.Trim().Split(' ')).ToArray();
        var root=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        root.name="AppearanceParts";
        var parts=root.AddComponent<AppearanceParts>();
        parts.pieces=lines.Select(l=>l[0]).ToArray();parts.bones=lines.Select(l=>l[1]).ToArray();
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>
            {
                string n=m?m.name.Split('.')[0]:"Cloth";
                var mine=AssetDatabase.LoadAssetAtPath<Material>(Mats+"/"+n+".mat");
                if(!mine)Debug.LogWarning("APPEARANCE no material for "+n);
                return mine?mine:AssetDatabase.LoadAssetAtPath<Material>(Mats+"/Cloth.mat");
            }).ToArray();
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
        }
        int missing=parts.pieces.Count(p=>!root.transform.Find(p));
        PrefabUtility.SaveAsPrefabAsset(root,Out);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"APPEARANCE built {parts.pieces.Length} pieces, {missing} missing from the model");
    }
}
