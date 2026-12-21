using UnityEditor;

// The game over cutaway's flat 2560 x 1440 layers (Art/GameOverCutaway/prod, copied to Resources/GameOverCutaway): drawn
// full screen, so no mipmaps, clamped edges, full size kept and high quality compression (BC7) instead of the default.
public sealed class GameOverCutawayImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.Replace('\\','/').Contains("/Resources/GameOverCutaway/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.sRGBTexture=true;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=true;
        t.mipmapEnabled=false;
        t.wrapMode=UnityEngine.TextureWrapMode.Clamp;
        t.filterMode=UnityEngine.FilterMode.Bilinear;
        t.npotScale=TextureImporterNPOTScale.None;
        t.maxTextureSize=4096;
        t.textureCompression=TextureImporterCompression.CompressedHQ;
        t.isReadable=false;
    }
}
