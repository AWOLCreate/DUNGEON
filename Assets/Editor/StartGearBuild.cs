using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII+ items 106-109: turns StartGear.fbx (Art/PhaseVIII/startgear.py) into the presets' starting gear:
// item definitions, held or worn models, pickups and icons, in Resources/Loadout. Run: StartGearBuild.Build
public static class StartGearBuild
{
    const string Dir="Assets/Resources/Loadout/";
    static T Asset<T>(string key) where T:ScriptableObject
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(Dir+key+".asset");
        if(!a){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,Dir+key+".asset");}
        return a;
    }
    static Material Paint(Material source)
    {
        string path=Dir+source.name.Split('.')[0]+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        // The FBX does not carry the colours; they are the ones in startgear.py.
        var hex=new Dictionary<string,string>{{"GearOak","5b3d24"},{"GearHide","3a2618"},{"GearSteel","8b8f9a"},{"GearBrass","c9953f"},{"GearAzure","3f8fe6"},{"GearCloth","27406f"},{"GearLinen","d9d3c2"}};
        var tint=hex.TryGetValue(source.name.Split('.')[0],out var h) && ColorUtility.TryParseHtmlString("#"+h,out var parsed)?parsed:source.color;
        m.color=tint;
        bool metal=source.name.Contains("Steel") || source.name.Contains("Brass");
        m.SetFloat("_Metallic",metal?.75f:0);m.SetFloat("_Smoothness",metal?.55f:source.name.Contains("Azure")?.8f:.15f);
        if(source.name.Contains("Azure")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*1.4f);}
        EditorUtility.SetDirty(m);
        return m;
    }
    static Texture2D Icon(string key,GameObject model)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(0,205,-28));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=bounds.extents.magnitude*.78f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,128,128),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        // The clear colour does not always keep alpha; anything that still matches the corner is cut out.
        var px=tex.GetPixels32();var corner=px[0];int drawn=0;
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else{px[i].a=255;drawn++;}
        }
        tex.SetPixels32(px);tex.Apply();
        Debug.Log($"VIII gear icon {key} covers {drawn*100/px.Length}%");
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.asset");
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,Dir+key+"Icon.asset");
        return tex;
    }
    public static void Build()
    {
        AssetDatabase.Refresh();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"StartGear.fbx");
        if(!kit)throw new System.Exception("StartGear.fbx missing");
        var sword=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Wayfarer.asset");
        var made=new List<string>();
        foreach(var mesh in kit.GetComponentsInChildren<MeshFilter>())
        {
            string key=mesh.name;
            // Held or worn model: the mesh alone.
            var model=new GameObject(key+"Model");
            model.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var r=model.AddComponent<MeshRenderer>();
            r.sharedMaterials=mesh.GetComponent<MeshRenderer>().sharedMaterials.Select(Paint).ToArray();
            var b=mesh.sharedMesh.bounds;
            Debug.Log($"VIII gear {key} bounds {b.center} {b.size}");
            var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
            var d=Asset<ItemDefinition>(key);
            d.id="dungeon."+key;d.stackLimit=1;d.equippedModel=held;d.rarity="";
            d.gripOffset=sword.gripOffset;d.gripEuler=sword.gripEuler;d.gripRoll=sword.gripRoll;
            d.moveset=null;d.weapon=WeaponClass.None;d.damage=0;d.defense=d.blockBonus=d.arcane=d.divine=0;d.twoHanded=false;d.speed=1;d.reach=1.5f;d.clash=1;
            switch(key)
            {
                case "Staff":
                    d.displayName="Apprentice's Staff";d.description="An oak staff holding a blue stone. Arcane abilities are a fifth stronger while it is in hand. It strikes like a light sword.";
                    d.category=ItemKind.Weapon;d.slot=GearSlot.MainHand;d.weapon=WeaponClass.Polearm;d.moveset=sword.moveset;
                    d.damage=14;d.speed=.95f;d.reach=1.9f;d.durability=120;d.clash=.8f;d.sweepStart=.45f;d.sweepEnd=1.36f;d.arcane=.2f;d.weight=3;d.value=40;break;
                case "Mace":
                    d.displayName="Pilgrim's Mace";d.description="A flanged mace. Slower than a sword and harder to turn aside; divine abilities are a tenth stronger while it is in hand.";
                    d.category=ItemKind.Weapon;d.slot=GearSlot.MainHand;d.weapon=WeaponClass.Mace;d.moveset=sword.moveset;
                    d.damage=20;d.speed=.92f;d.reach=1.35f;d.durability=200;d.clash=1.25f;d.sweepStart=.38f;d.sweepEnd=.7f;d.divine=.1f;d.weight=5;d.value=42;break;
                case "Symbol":
                    d.displayName="Holy Symbol";d.description="A brass sunburst carried in the off hand. Divine abilities are a fifth stronger; it steadies a guard a little.";
                    d.category=ItemKind.Armor;d.slot=GearSlot.OffHand;d.blockBonus=.04f;d.divine=.2f;d.gripEuler=new Vector3(309,-322,-37);d.gripRoll=0; /* held up, its face to the front */d.durability=0;d.weight=.5f;d.value=30;break;
                case "Hauberk":
                    d.displayName="Knight's Hauberk";d.description="Breast and back plates over mail. Heavy, and turns a good part of every blow.";
                    d.category=ItemKind.Armor;d.slot=GearSlot.Chest;d.defense=.14f;d.durability=180;d.weight=9;d.value=70;d.gripOffset=new Vector3(0,-.16f,0);break;
                case "Robe":
                    d.displayName="Apprentice's Robe";d.description="A blue mantle. Light, thin protection; arcane abilities are a tenth stronger.";
                    d.category=ItemKind.Armor;d.slot=GearSlot.Chest;d.defense=.04f;d.arcane=.1f;d.durability=90;d.weight=2;d.value=40;d.gripOffset=new Vector3(0,-.16f,0);break;
                case "Vestment":
                    d.displayName="Pilgrim's Vestments";d.description="A linen tabard with a gold stole. Light protection; divine abilities are a tenth stronger.";
                    d.category=ItemKind.Armor;d.slot=GearSlot.Chest;d.defense=.06f;d.divine=.1f;d.durability=100;d.weight=2.5f;d.value=40;d.gripOffset=new Vector3(0,-.16f,0);break;
                default:Object.DestroyImmediate(model);continue;
            }
            d.icon=Icon(key,held);
            // Pickup: the same mesh lying on the ground.
            var pick=new GameObject(key+"Pickup");
            var show=Object.Instantiate(model,pick.transform);show.name="Model";
            bool tall=b.size.y>b.size.x*2 && b.size.y>b.size.z*2;
            show.transform.localRotation=tall?Quaternion.Euler(0,0,-90):Quaternion.identity;
            var rb=show.GetComponent<Renderer>().bounds;
            show.transform.localPosition=-rb.center;
            var box=pick.AddComponent<BoxCollider>();box.size=rb.size;
            pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
            pick.AddComponent<LootItem>().SetData(d.Create());
            d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+key+"Pickup.prefab");
            EditorUtility.SetDirty(d);
            Object.DestroyImmediate(pick);Object.DestroyImmediate(model);
            made.Add(d.displayName);
        }
        AssetDatabase.SaveAssets();
        SpecialArmourBuild.Fit();      // the chest pieces modelled on the body go over these
        Debug.Log("VIII gear built "+made.Count+": "+string.Join(", ",made));
        if(made.Count!=6)throw new System.Exception("Starting gear pieces missing");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
