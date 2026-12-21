using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Hollowdeep finished-art pass (build queue item 5): the one palette (Art/PhaseX/Hollowdeep/palette.json, also read by
// kit.py, props.py and textures.py), textured URP Lit materials, and distance LODs for kit and prop prefabs.
public static class HollowdeepArt
{
    public const string TexDir="Assets/Resources/World/Hollowdeep/Textures/";
    [System.Serializable] public class Entry{public string hex="ff00ff",texture="";public float metres=1,metallic,smoothness=.12f,glow;}
    static Dictionary<string,Entry> palette;
    public static Dictionary<string,Entry> Palette
    {
        get
        {
            if(palette!=null)return palette;
            var path=new[]{"Art/PhaseX/Hollowdeep/palette.json","../Art/PhaseX/Hollowdeep/palette.json"}.FirstOrDefault(File.Exists);
            palette=new Dictionary<string,Entry>();
            if(path==null){Debug.LogError("HD no palette.json");return palette;}
            // JsonUtility cannot read a dictionary: each top-level entry is cut out and read on its own.
            var text=File.ReadAllText(path);
            foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,"\"([A-Za-z]+)\"\\s*:\\s*(\\{[^{}]*\\})"))
                palette[m.Groups[1].Value]=JsonUtility.FromJson<Entry>(m.Groups[2].Value);
            return palette;
        }
    }
    public static bool Known(string name)=>Palette.ContainsKey(name);
    public static Color ColorOf(string name)=>ColorUtility.TryParseHtmlString("#"+(Palette.TryGetValue(name,out var e)?e.hex:"ff00ff"),out var c)?c:Color.magenta;
    static Texture2D Tex(string file,bool normal)
    {
        var path=TexDir+file+".png";
        if(!File.Exists(path))return null;
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        if(ti && (ti.textureType!=(normal?TextureImporterType.NormalMap:TextureImporterType.Default) || ti.wrapMode!=TextureWrapMode.Repeat || ti.maxTextureSize!=512))
        {
            ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=!normal;
            ti.wrapMode=TextureWrapMode.Repeat;ti.maxTextureSize=512;ti.mipmapEnabled=true;ti.anisoLevel=4;
            ti.textureCompression=TextureImporterCompression.Compressed;ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Fills a URP Lit material from the palette. A textured entry carries its colour in the albedo map (painted from the
    // same hex by textures.py), so the base colour stays white; a flat entry takes the hex.
    public static void Dress(Material m,string name)
    {
        if(!Palette.TryGetValue(name,out var e))return;
        var c=ColorOf(name);
        var albedo=string.IsNullOrEmpty(e.texture)?null:Tex(name,false);
        var normal=albedo?Tex(name+"_N",true):null;
        m.SetTexture("_BaseMap",albedo);m.SetTexture("_MainTex",albedo);
        m.SetColor("_BaseColor",albedo?Color.white:c);
        if(normal){m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");}
        else{m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");}
        m.SetFloat("_Metallic",e.metallic);m.SetFloat("_Smoothness",e.smoothness);
        if(e.glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*e.glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
        else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
        m.enableInstancing=true;
        EditorUtility.SetDirty(m);
    }
    // Root keeps the full-detail MeshFilter/MeshRenderer (the builder reads them); a child "LOD1" holds the distance
    // mesh and a LODGroup switches between them, then culls the piece when it is a speck.
    public static void AddLod(GameObject root,Mesh far,Material[] mats)
    {
        if(!far)return;
        var child=new GameObject("LOD1");child.transform.SetParent(root.transform,false);
        child.AddComponent<MeshFilter>().sharedMesh=far;
        var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=mats;
        var group=root.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.12f,new Renderer[]{root.GetComponent<MeshRenderer>()}),new LOD(.012f,new Renderer[]{r})});
        group.fadeMode=LODFadeMode.None;
        group.RecalculateBounds();
    }
}
