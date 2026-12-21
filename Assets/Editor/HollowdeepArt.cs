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

    // Pixal3D remakes (Art/PhaseX/Hollowdeep/Pixal3D/<Name>.fbx from propfit.py, fitted to the hand-built piece's slot).
    // When one exists, the piece's prefab takes the remade mesh, its distance mesh and its own PBR material instead of the
    // hand-built ones; the importers call this for every piece, so a rerun keeps the remakes.
    public const string RemadeDir="Assets/Resources/World/Hollowdeep/Remade/";
    static string RemadeSource(string name)=>new[]{"Art/PhaseX/Hollowdeep/Pixal3D/","../Art/PhaseX/Hollowdeep/Pixal3D/"}.Select(d=>d+name+".fbx").FirstOrDefault(File.Exists);
    public static bool Remade(GameObject o)
    {
        var src=RemadeSource(o.name);
        if(src==null)return false;
        if(!AssetDatabase.IsValidFolder("Assets/Resources/World/Hollowdeep/Remade"))AssetDatabase.CreateFolder("Assets/Resources/World/Hollowdeep","Remade");
        var fbx=RemadeDir+o.name+".fbx";
        File.Copy(src,fbx,true);AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
        if(!importer.isReadable || importer.materialImportMode!=ModelImporterMaterialImportMode.None)
        {importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();}
        var meshes=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().ToArray();
        var near=meshes.FirstOrDefault(m=>m.name==o.name);var far=meshes.FirstOrDefault(m=>m.name==o.name+"_LOD1");
        if(!near){Debug.LogError("HD remade "+o.name+": no mesh in "+fbx+" ("+string.Join(",",AssetDatabase.LoadAllAssetsAtPath(fbx).Select(x=>x.GetType().Name+":"+x.name))+")");return false;}
        var path=RemadeDir+o.name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        string Map(string suffix,bool normal)=>File.Exists(RemadeDir+o.name+suffix+".png")?RemadeDir+o.name+suffix+".png":null;
        Texture2D Load(string p,bool normal,bool linear)
        {
            if(p==null)return null;
            var ti=(TextureImporter)AssetImporter.GetAtPath(p);
            if(ti && (ti.textureType!=(normal?TextureImporterType.NormalMap:TextureImporterType.Default) || ti.sRGBTexture==linear || ti.maxTextureSize!=1024))
            {ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=!linear;ti.maxTextureSize=1024;
             ti.wrapMode=TextureWrapMode.Clamp;ti.textureCompression=TextureImporterCompression.Compressed;ti.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        var albedo=Load(Map("_Base",false),false,false);var mask=Load(Map("_Mask",false),false,true);var bump=Load(Map("_Normal",true),true,true);
        m.SetTexture("_BaseMap",albedo);m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_MetallicGlossMap",mask);m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",0);
        if(mask){m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetTexture("_OcclusionMap",mask);m.SetFloat("_OcclusionStrength",1);m.EnableKeyword("_OCCLUSIONMAP");}
        if(bump){m.SetTexture("_BumpMap",bump);m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");}
        m.enableInstancing=true;EditorUtility.SetDirty(m);
        var mats=new[]{m};
        o.GetComponent<MeshFilter>().sharedMesh=near;o.GetComponent<MeshRenderer>().sharedMaterials=mats;
        var lod=o.transform.Find("LOD1");
        if(far)
        {
            if(!lod){AddLod(o,far,mats);}
            else{lod.GetComponent<MeshFilter>().sharedMesh=far;lod.GetComponent<MeshRenderer>().sharedMaterials=mats;o.GetComponent<LODGroup>().RecalculateBounds();}
        }
        Debug.Log($"HD remade {o.name}: {near.triangles.Length/3} tris, LOD1 {(far?far.triangles.Length/3:0)}, size {near.bounds.size.x:0.00} x {near.bounds.size.y:0.00} x {near.bounds.size.z:0.00}");
        return true;
    }
}
