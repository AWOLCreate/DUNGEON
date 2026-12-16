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
        {"StarterLeather",("4a2f20",0,.22f)},
        {"ArmourLinen",("b9ab8a",0,.12f)},{"ArmourWool",("5b5446",0,.08f)},{"ArmourLeather",("6b4529",0,.3f)},{"ArmourDarkLeather",("3b281b",0,.3f)},
        {"ArmourRobe",("4d5a6e",0,.1f)},{"ArmourRobeTrim",("8b7f62",0,.15f)},{"ArmourRope",("a08f6a",0,.08f)},{"ArmourPadded",("a89a78",0,.08f)},
        {"ArmourPaddedSeam",("7d715a",0,.08f)},{"ArmourChain",("74777c",.65f,.28f)},{"ArmourPlate",("8d9095",.8f,.6f)},{"ArmourPlateEdge",("5a5c61",.7f,.5f)},
        {"ArmourIron",("4d4f54",.6f,.45f)},{"StarterCord",("a89a7c",0,.1f)},{"StarterPlank",("6e5034",0,.22f)},{"StarterStone",("6f7f86",.1f,.6f)},{"StarterBronze",("86683f",.7f,.45f)},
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
    // The armour: Art/PhaseXII/starter_armour.py's StarterArmour.fbx, modelled on the player's body. Each piece becomes
    // <Set><Slot>Model.prefab (a SkinnedMeshRenderer and an ArmorPiece naming its bones; WornArmor puts it on the
    // wearer's own bones) and <Set><Slot>Icon.asset.
    public static readonly string[] Sets={"Traveler","Apprentice","Leather","Padded","Chainmail","IronPlate"};
    public static readonly (string name,GearSlot slot)[] Slots={("Head",GearSlot.Head),("Chest",GearSlot.Chest),("Arms",GearSlot.Hands),("Legs",GearSlot.Legs),("Feet",GearSlot.Feet)};
    public static void Armour()
    {
        AssetDatabase.Refresh();
        const string path=Dir+"StarterArmour.fbx";
        var imp=(ModelImporter)AssetImporter.GetAtPath(path);
        var bodyImp=(ModelImporter)AssetImporter.GetAtPath("Assets/CharacterValidation/DungeonMotion.fbx");
        // Imported exactly as the body is, so every piece sits in the body mesh's own space.
        imp.globalScale=bodyImp.globalScale;imp.useFileScale=bodyImp.useFileScale;imp.bakeAxisConversion=bodyImp.bakeAxisConversion;
        imp.importAnimation=false;imp.animationType=ModelImporterAnimationType.Generic;imp.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        imp.importBlendShapes=false;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        imp.SaveAndReimport();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        int made=0,want=0;
        foreach(var set in Sets)foreach(var (slotName,slot) in Slots)
        {
            string key=set+slotName;
            if(slot==GearSlot.Head && set is "Traveler" or "Apprentice")continue;
            want++;
            var src=kit.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.name==key);
            if(!src){Debug.LogError("STARTER missing armour "+key);continue;}
            var model=new GameObject(key+"Model");
            var smr=model.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh=src.sharedMesh;
            smr.sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name)).ToArray();
            var piece=model.AddComponent<ArmorPiece>();
            piece.slot=slot;piece.bones=src.bones.Select(b=>b?b.name:"").ToArray();
            var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
            Object.DestroyImmediate(model);
            ArmourIcon(key,src);
            Debug.Log($"STARTER {key} tris {src.sharedMesh.triangles.Length/3} bones {piece.bones.Length} bounds {src.sharedMesh.bounds.center.ToString("F3")} {src.sharedMesh.bounds.size.ToString("F3")}");
            made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"STARTER armour built {made} of {want}");
        if(Application.isBatchMode)EditorApplication.Exit(made==want?0:1);
    }
    // An icon of the piece as it sits on the body at rest.
    static void ArmourIcon(string key,SkinnedMeshRenderer src)
    {
        var mesh=new Mesh();var show=Object.Instantiate(src.gameObject);
        var r=show.GetComponent<SkinnedMeshRenderer>();r.sharedMaterials=src.sharedMaterials.Select(m=>Paint(m.name)).ToArray();
        r.BakeMesh(mesh);
        var flat=new GameObject("icon");flat.AddComponent<MeshFilter>().sharedMesh=mesh;flat.AddComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;
        Object.DestroyImmediate(show);
        var tmp=PrefabUtility.SaveAsPrefabAsset(flat,"Assets/__icon.prefab");
        Object.DestroyImmediate(flat);
        Icon(key,tmp,128,new Vector3(0,200,0));
        AssetDatabase.DeleteAsset("Assets/__icon.prefab");
    }

    public static Texture2D Icon(string key,GameObject model,int size=128,Vector3? turn=null)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(turn??new Vector3(0,205,-35)));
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

