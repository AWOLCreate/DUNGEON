using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 23: turns Assets/Models/Appearance (Art/PhaseX/Appearance/cosmetics.py) into
// Resources/Appearance/AppearanceParts.prefab. Appearance.fbx holds the pieces that ride one bone, AppearanceSoft.fbx those that
// bend with the body, skinned to its bones as the fitted armour is (compare StarterArtBuild.Armour). Both are imported exactly as
// the body is (same scale and axes), so every piece sits in the body's model space; Appearance.bones.txt beside them lists every
// piece and its bone, or "*" for a piece that bends.
//   -executeMethod AppearanceBuild.Build
public static class AppearanceBuild
{
    const string Model="Assets/Models/Appearance/Appearance.fbx",Soft="Assets/Models/Appearance/AppearanceSoft.fbx",Bones="Assets/Models/Appearance/Appearance.bones.txt";
    const string Out="Assets/Resources/Appearance/AppearanceParts.prefab",Mats="Assets/Models/Appearance/Materials";
    static readonly (string name,string hex,float smooth)[] Palette=
        {("Hair","5a3b28",.25f),("Cloth","5d6f8a",.1f),("Trim","c9a45a",.55f),("Leather","6b4630",.3f),("Metal","9aa3ad",.6f),("Ink","262230",.7f),("EyeWhite","f4f4ef",.6f),
         ("Wear","7a5a46",.1f),("Linen","cfc4a8",.1f),("Wool","5b5446",.08f),("LeatherDark","3b281b",.3f),("Fur","8a7560",.05f)};
    public static void Build()
    {
        int code=0;
        try{Make();}
        catch(System.Exception e){Debug.LogException(e);code=1;}
        if(Application.isBatchMode)EditorApplication.Exit(code);
    }
    static void Make()
    {
        AssetDatabase.Refresh();
        var body=(ModelImporter)AssetImporter.GetAtPath("Assets/CharacterValidation/DungeonMotion.fbx");
        var im=(ModelImporter)AssetImporter.GetAtPath(Model);
        im.globalScale=body.globalScale;im.useFileScale=body.useFileScale;im.bakeAxisConversion=body.bakeAxisConversion;
        im.importAnimation=false;im.animationType=ModelImporterAnimationType.None;im.importCameras=false;im.importLights=false;
        im.isReadable=true;     // EyeRig finds the eyes and brows in Face_Drawn when it is put on
        im.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        im.SaveAndReimport();
        var bends=(ModelImporter)AssetImporter.GetAtPath(Soft);
        bends.globalScale=body.globalScale;bends.useFileScale=body.useFileScale;bends.bakeAxisConversion=body.bakeAxisConversion;
        bends.importAnimation=false;bends.animationType=ModelImporterAnimationType.Generic;bends.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        bends.importBlendShapes=false;bends.importCameras=false;bends.importLights=false;
        bends.materialImportMode=ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        bends.SaveAndReimport();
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
        // The bending pieces: each mesh with the names of the bones it is weighted to. They have no skeleton of their own here;
        // WornLook gives them the wearer's.
        int soft=0;
        foreach(var from in AssetDatabase.LoadAssetAtPath<GameObject>(Soft).GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var go=new GameObject(from.name);go.transform.SetParent(root.transform,false);
            var smr=go.AddComponent<SkinnedMeshRenderer>();smr.sharedMesh=from.sharedMesh;smr.sharedMaterials=from.sharedMaterials;
            go.AddComponent<LookPiece>().bones=from.bones.Select(b=>b?b.name:"").ToArray();
            soft++;
        }
        foreach(var r in root.GetComponentsInChildren<Renderer>())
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
        Debug.Log($"APPEARANCE built {parts.pieces.Length} pieces ({soft} of them bend with the body), {missing} missing from the model");
    }
}
