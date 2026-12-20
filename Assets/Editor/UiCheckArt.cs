using System.IO;
using UnityEditor;
using UnityEngine;

// UI overhaul: import settings for the authored guild marks (Assets/Resources/UI/Guild, drawn by Art/UI/guild_marks.py).
//   -executeMethod UiCheck.ImportArt   prints "UIART results N checks, M failures"
// White-on-clear masks tinted in code: no compression (edges stay clean), no mip chain, clamped, never resized.
// The settings are written into each .meta, so they travel with the asset; run again after adding a mark.
public static partial class UiCheck
{
    public static void ImportArt()
    {
        int n=0,bad=0;
        foreach(string path in Directory.GetFiles("Assets/Resources/UI/Guild","*.png"))
        {
            string asset=path.Replace('\\','/');
            var imp=AssetImporter.GetAtPath(asset) as TextureImporter;
            n++;
            if(!imp){bad++;Debug.LogError("UIART FAIL no importer for "+asset);continue;}
            imp.textureType=TextureImporterType.Default;
            imp.alphaIsTransparency=true;imp.alphaSource=TextureImporterAlphaSource.FromInput;
            imp.sRGBTexture=true;imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;
            imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Bilinear;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=1024;imp.isReadable=false;
            imp.SaveAndReimport();
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
            if(!t || t.mipmapCount!=1 || t.wrapMode!=TextureWrapMode.Clamp){bad++;Debug.LogError("UIART FAIL "+asset+" did not take the settings");}
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"UIART results {n} checks, {bad} failures");
        if(Application.isBatchMode)EditorApplication.Exit(bad>0 || n==0?1:0);
    }
}
