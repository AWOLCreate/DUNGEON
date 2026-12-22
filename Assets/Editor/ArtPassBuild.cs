using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Art pass: turns the Blender output under Art/ArtPass into game assets. Run after the Blender scripts:
//   -executeMethod ArtPassBuild.Make
// Sets texture import options, makes one URP Lit material per surface in Resources/Art/Materials, and points
// every model in Resources/<Set>/Models at those materials by name. Safe to run again.
public static class ArtPassBuild
{
    const string Tex="Assets/Resources/Art/Textures/",Mats="Assets/Resources/Art/Materials/";
    static readonly string[] Sets={"Camp","Core"};

    // name, texture (null for a flat colour), tint, smoothness, emission (black for none), double sided
    static readonly (string name,string tex,Color tint,float gloss,Color glow,bool both)[] Surfaces=
    {
        ("Wood","Wood",Color.white,.18f,Color.black,false),
        ("DarkWood","DarkWood",Color.white,.15f,Color.black,false),
        ("Bark","Bark",Color.white,.08f,Color.black,false),
        ("Stone","Stone",Color.white,.12f,Color.black,false),
        ("CarvedStone","CarvedStone",Color.white,.22f,Color.black,false),
        ("Canvas","Canvas",Color.white,.08f,Color.black,true),
        ("RedCloth","RedCloth",Color.white,.1f,Color.black,true),
        ("Iron","Iron",Color.white,.55f,Color.black,false),
        ("Brass","Brass",Color.white,.62f,Color.black,false),
        ("Straw","Straw",Color.white,.06f,Color.black,false),
        ("Rope","Rope",Color.white,.05f,Color.black,false),
        ("Parchment","Parchment",Color.white,.1f,Color.black,false),
        ("Leather","Leather",Color.white,.3f,Color.black,false),
        ("BlueLeather","BlueLeather",Color.white,.3f,Color.black,false),
        ("Ash","Ash",Color.white,.04f,new Color(.18f,.05f,.01f),false),
        ("Ground","Ground",Color.white,.1f,Color.black,false),
        ("Ember",null,new Color(1,.42f,.1f),.2f,new Color(1,.38f,.08f)*3.2f,false),
        ("FlameCore",null,new Color(1,.85f,.45f),.2f,new Color(1,.78f,.35f)*4.5f,false),
        ("Crystal",null,new Color(.55f,.78f,1),.9f,new Color(.4f,.65f,1)*1.6f,false),
    };

    public static void Make()
    {
        Directory.CreateDirectory(Mats);
        AssetDatabase.Refresh();
        foreach(var path in Directory.GetFiles(Tex,"*.png"))
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            bool normal=path.EndsWith("_N.png");
            ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            ti.sRGBTexture=!normal;
            ti.wrapMode=TextureWrapMode.Repeat;
            ti.anisoLevel=4;
            ti.maxTextureSize=512;
            ti.mipmapEnabled=true;
            ti.textureCompression=TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        int made=0;
        foreach(var s in Surfaces)
        {
            var path=Mats+s.name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(lit);AssetDatabase.CreateAsset(m,path);}
            m.shader=lit;
            m.SetColor("_BaseColor",s.tint);
            m.SetFloat("_Smoothness",s.gloss);
            m.SetFloat("_Metallic",s.name is "Iron" or "Brass"?.75f:0);
            if(s.tex!=null)
            {
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+s.tex+".png"));
                var n=AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+s.tex+"_N.png");
                if(n){m.SetTexture("_BumpMap",n);m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");}
            }
            if(s.glow.maxColorComponent>0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",s.glow);
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            m.SetFloat("_Cull",s.both?0:2);
            m.doubleSidedGI=s.both;
            EditorUtility.SetDirty(m);made++;
        }
        // The camp ground is one 28 x 24 m box: repeat its texture every 4 m.
        var ground=AssetDatabase.LoadAssetAtPath<Material>(Mats+"Ground.mat");
        ground.SetTextureScale("_BaseMap",new Vector2(7,6));
        AssetDatabase.SaveAssets();

        int models=0;
        foreach(var set in Sets)
        foreach(var path in Directory.GetFiles($"Assets/Resources/{set}/Models","*.fbx"))
        {
            var p=path.Replace('\\','/');
            var mi=(ModelImporter)AssetImporter.GetAtPath(p);
            mi.importAnimation=false;mi.importCameras=false;mi.importLights=false;mi.importBlendShapes=false;
            mi.animationType=ModelImporterAnimationType.None;
            mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            mi.addCollider=false;mi.isReadable=false;
            mi.importNormals=ModelImporterNormals.Import;
            mi.importTangents=ModelImporterTangents.CalculateMikk;
            mi.SaveAndReimport();
            foreach(var r in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(x=>x.name).Distinct().ToList())
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(Mats+r+".mat");
                if(m)mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),r),m);
                else Debug.LogWarning($"ART {p} uses {r}, which has no material");
            }
            mi.SaveAndReimport();
            models++;
        }
        Guide();
        AssetDatabase.SaveAssets();
        Debug.Log($"ART materials {made}, models {models}");
        if(Application.isBatchMode)EditorApplication.Exit(made>0?0:1);
    }

    // The guide marker and the stop icons: white on clear, tinted in code, seen from far away, so with mipmaps.
    static void Guide()
    {
        foreach(var path in Directory.GetFiles("Assets/Resources/UI/Guide","*.png"))
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
            ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;
            ti.alphaIsTransparency=true;ti.npotScale=TextureImporterNPOTScale.None;
            ti.mipmapEnabled=true;ti.filterMode=FilterMode.Trilinear;ti.wrapMode=TextureWrapMode.Clamp;
            ti.textureCompression=TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }
}
