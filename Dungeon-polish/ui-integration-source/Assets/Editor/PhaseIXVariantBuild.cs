using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX M11: turns VariantKit.fbx (Art/PhaseIX/variants.py) into what the creature variants wear and what is carved
// from them, in Resources/Variants. Run: PhaseIXVariantBuild.Build
public static class PhaseIXVariantBuild
{
    const string Dir="Assets/Resources/Variants/";
    static readonly Dictionary<string,(string hex,float metal,float smooth,float glow)> paints=new()
    {
        {"ArmIron",("4a4d55",.7f,.4f,0)},{"VarRivet",("8b8f9a",.8f,.5f,0)},{"VarCloth",("7a1f1c",0,.1f,0)},{"VarStrap",("3a2618",0,.2f,0)},
        {"VarBone",("d8cfb4",0,.3f,0)},{"VarEye",("9fe8ff",0,.6f,3)},{"VarStone",("5c6652",0,.1f,0)},{"VarLichen",("7d8a3a",0,.05f,0)},
        {"VarRune",("b46bff",0,.7f,2.4f)},{"VarPelt",("17141d",0,.15f,0)},{"VarVein",("c9953f",.8f,.5f,0)},
    };
    static readonly Dictionary<string,(string name,string text,string rarity,float weight,int value,int stack)> items=new()
    {
        {"ScrapPlate",("Scavenged Plate","A dented plate of somebody's armour, hammered to fit a smaller back. Smiths pay for the iron.","Uncommon",3,34,5)},
        {"TrickCharm",("Trickster's Charm","A brass bead on a red rag. Whoever wore it believed it turned blades. It did not.","Uncommon",.3f,46,5)},
        {"AlphaFang",("Alpha Fang","As long as a finger and rooted in gold-veined bone. Only the leader of a pack grows them.","Rare",.6f,85,5)},
        {"ShadowPelt",("Shadow Pelt","A hide that drinks the lamplight. It is hard to find again once set down in a dark room.","Rare",2,110,3)},
        {"Heartstone",("Ancient Heartstone","What a Grave Brute grows where a heart would be, after long enough under the ground. Veined with gold.","Epic",4,210,2)},
        {"CursedMarrow",("Cursed Marrow","A long bone with rune-glass grown through it. It hums in the hand.","Epic",1.5f,180,3)},
    };
    static Material Paint(Material source)
    {
        string name=source.name.Split('.')[0];
        var old=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Loadout/"+name+".mat");
        if(old)return old;
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        if(paints.TryGetValue(name,out var p) && ColorUtility.TryParseHtmlString("#"+p.hex,out var tint))
        {
            m.color=tint;m.SetFloat("_Metallic",p.metal);m.SetFloat("_Smoothness",p.smooth);
            if(p.glow>0){m.SetColor("_EmissionColor",tint*p.glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;m.EnableKeyword("_EMISSION");}
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static Texture2D Icon(string key,GameObject model)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(-20,205,-18));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=bounds.extents.magnitude*.85f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,128,128),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        var px=tex.GetPixels32();var corner=px[0];int drawn=0;
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else{px[i].a=255;drawn++;}
        }
        tex.SetPixels32(px);tex.Apply();
        Debug.Log($"IX variant icon {key} covers {drawn*100/px.Length}%");
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.asset");
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,Dir+key+"Icon.asset");
        return tex;
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"VariantKit.fbx");
        if(!kit)throw new Exception("VariantKit.fbx missing");
        int pieces=0,spoils=0;
        foreach(var mesh in kit.GetComponentsInChildren<MeshFilter>())
        {
            string key=mesh.name;
            var model=new GameObject(key);
            // The kit's own placement is kept: a worn piece stands where its creature's body stands.
            model.transform.SetPositionAndRotation(kit.transform.InverseTransformPoint(mesh.transform.position),Quaternion.Inverse(kit.transform.rotation)*mesh.transform.rotation);
            model.transform.localScale=mesh.transform.lossyScale;
            model.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var paint=model.AddComponent<MeshRenderer>();
            paint.sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var b=mesh.sharedMesh.bounds;
            Debug.Log($"IX variant {key} at {model.transform.position} turned {model.transform.eulerAngles} scale {model.transform.localScale} bounds {b.center} {b.size}");
            if(key.Contains("__"))
            {
                PrefabUtility.SaveAsPrefabAsset(model,Dir+key+".prefab");
                Object.DestroyImmediate(model);pieces++;continue;
            }
            if(!items.TryGetValue(key,out var row)){Object.DestroyImmediate(model);continue;}
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+key+".asset");
            if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,Dir+key+".asset");}
            d.id="variant."+key;d.displayName=row.name;d.description=row.text;d.rarity=row.rarity;d.category=ItemKind.Material;
            d.weight=row.weight;d.value=row.value;d.stackLimit=row.stack;
            d.icon=Icon(key,model);
            var pick=new GameObject(key+"Pickup");
            var show=Object.Instantiate(model,pick.transform);show.name="Model";
            show.transform.localRotation=Quaternion.identity;show.transform.localPosition=Vector3.zero;
            var rb=show.GetComponent<Renderer>().bounds;
            show.transform.localPosition=-rb.center;
            var box=pick.AddComponent<BoxCollider>();box.size=Vector3.Max(rb.size,new Vector3(.1f,.06f,.1f));
            pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
            pick.AddComponent<LootItem>().SetData(d.Create());
            d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+key+"Pickup.prefab");
            EditorUtility.SetDirty(d);
            Object.DestroyImmediate(pick);Object.DestroyImmediate(model);spoils++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"IX variants built {pieces} worn pieces and {spoils} carving materials");
        if(pieces!=16 || spoils!=6)throw new Exception("Variant kit pieces missing");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
