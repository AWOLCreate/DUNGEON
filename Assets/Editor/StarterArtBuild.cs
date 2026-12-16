using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Progression spec Part VIII: makes the starter weapons' held models and icons from Art/PhaseXII/starter_arms.py's
// StarterArms.fbx. Each piece becomes Assets/Resources/Starter/<Name>Model.prefab (mesh and materials, no collider:
// the hand holds it) and <Name>Icon.asset. Item data and pickups are Agent 2's (StarterArmoryBuild), which point at these.
//   -executeMethod StarterArtBuild.Arms
public static class StarterArtBuild
{
    public const string Dir="Assets/Resources/Starter/";
    public static readonly string[] Pieces={"IronSword","IronBroadsword","IronLongsword","IronGreatsword","IronShortsword","IronKatana","IronScimitar","IronRapier","IronDagger","IronSabre","IronBattleaxe","IronGreataxe","IronWarhammer","IronMace","IronSpear","IronHalberd","IronGlaive","WoodenBow","ApprenticeStaff","PilgrimsScepter","WoodenShield","IronArrow"};
    // name: colour, metallic, smoothness. Plain worked iron, blackened fittings, oak and ash, leather and cord.
    static readonly Dictionary<string,(string hex,float metal,float smooth)> Paints=new()
    {
        {"StarterIron",("8a8d92",.75f,.5f)},{"StarterDarkIron",("4d4f54",.6f,.38f)},{"StarterOak",("5c4128",0,.25f)},{"StarterAsh",("8f7150",0,.3f)},
        {"StarterLeather",("4a2f20",0,.22f)},{"StarterCord",("a89a7c",0,.1f)},{"StarterPlank",("6e5034",0,.22f)},{"StarterStone",("6f7f86",.1f,.6f)},{"StarterBronze",("86683f",.7f,.45f)},
    };
    public static Material Paint(string name)
    {
        name=name.Split(' ')[0].Split('.')[0];
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        if(Paints.TryGetValue(name,out var p))
        {
            ColorUtility.TryParseHtmlString("#"+p.hex,out var c);
            m.SetColor("_BaseColor",c);m.color=c;m.SetFloat("_Metallic",p.metal);m.SetFloat("_Smoothness",p.smooth);
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    public static void Arms()
    {
        AssetDatabase.Refresh();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"StarterArms.fbx");
        if(!kit)throw new Exception("StarterArms.fbx missing");
        int made=0;
        foreach(var key in Pieces)
        {
            var mesh=kit.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name==key);
            if(!mesh){Debug.LogError("STARTER missing "+key);continue;}
            var model=new GameObject(key+"Model");
            model.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            model.AddComponent<MeshRenderer>().sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>Paint(m.name)).ToArray();
            var bb=mesh.sharedMesh.bounds;
            Debug.Log($"STARTER {key} bounds centre {bb.center.ToString("F3")} size {bb.size.ToString("F3")} tris {mesh.sharedMesh.triangles.Length/3}");
            var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
            Icon(key,held);
            Object.DestroyImmediate(model);
            made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"STARTER arms built {made} of {Pieces.Length}");
        if(Application.isBatchMode)EditorApplication.Exit(made==Pieces.Length?0:1);
    }
    public static Texture2D Icon(string key,GameObject model,int size=128)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(0,205,-35));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.y)*1.08f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,size,size),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        var px=tex.GetPixels32();var corner=px[0];
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else px[i].a=255;
        }
        tex.SetPixels32(px);tex.Apply();
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var path=Dir+key+"Icon.asset";
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,path);
        return tex;
    }
}

