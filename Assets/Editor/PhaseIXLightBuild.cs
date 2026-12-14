using UnityEngine;
using UnityEditor;
using System.IO;

// Phase IX: turns the Blender exports in Art/PhaseIX/Light into items: definitions, held models, things that lie on the floor.
// Run in batch: -executeMethod PhaseIXLightBuild.Build
public static class PhaseIXLightBuild
{
    const string Dir="Assets/Resources/Loadout/";
    // Imported materials do not use this project's shader. Every surface gets one of ours, with the colour Blender gave it.
    static Material Surface(Material source,string name,Color glow,bool shines)
    {
        var path=Dir+name+".mat";
        var basis=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Brass.mat");
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(basis);AssetDatabase.CreateAsset(m,path);}
        m.shader=basis.shader;
        var tint=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.gray;
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",tint);
        if(m.HasProperty("_Color"))m.SetColor("_Color",tint);
        if(shines)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor",glow);
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Model(string key,Transform parent,Vector3 at,Color glow)
    {
        var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+key+".fbx");
        var o=(GameObject)Object.Instantiate(fbx,parent);
        o.name="Model";
        o.transform.localPosition=at;
        foreach(var r in o.GetComponentsInChildren<Renderer>())
        {
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
                if(mats[i])
                {
                    string tag=mats[i].name.Split(' ','.')[0];
                    mats[i]=Surface(mats[i],"Light"+tag,glow,tag=="Pane" || tag=="Glow");
                }
            r.sharedMaterials=mats;
        }
        return o;
    }
    static LightSource Source(GameObject root,LightKind kind,Vector3 flame,bool lit)
    {
        var point=new GameObject("Flame point").transform;
        point.SetParent(root.transform,false);
        point.localPosition=flame;
        var s=root.AddComponent<LightSource>();
        s.kind=kind;s.flamePoint=point;s.startLit=lit;
        return s;
    }
    // top: where the light sits, in metres above the model's middle. grip: where the hand closes, likewise.
    static void Make(string key,string label,string text,LightKind kind,ItemKind category,GearSlot slot,float weight,int value,int stack,float top,float grip,Vector3 size,bool held,bool litOnFloor,bool thrown)
    {
        foreach(var ext in new[]{".fbx",".png"})
        {
            var from=Path.Combine(Application.dataPath,"../../Art/PhaseIX/Light/"+key+ext);
            File.Copy(from,Dir+key+(ext==".png"?"Icon":"")+ext,true);
        }
        AssetDatabase.Refresh();
        var icon=(TextureImporter)AssetImporter.GetAtPath(Dir+key+"Icon.png");
        icon.alphaIsTransparency=true;icon.mipmapEnabled=false;icon.SaveAndReimport();
        var glow=LightTuning.Live.For(kind).color*1.6f;
        var path=Dir+key+".asset";
        var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,path);}
        d.id=key.ToLowerInvariant();d.displayName=label;d.description=text;d.rarity="Common";
        d.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.png");
        d.category=category;d.slot=slot;d.weight=weight;d.value=value;d.stackLimit=stack;d.light=kind;d.thrown=thrown;
        d.gripOffset=new Vector3(-.029f,.082f,.003f);d.gripEuler=new Vector3(77,180,0);d.gripRoll=0;
        if(held)
        {
            var hand=new GameObject(key+"Held");
            Model(key,hand.transform,Vector3.up*-grip,glow);
            Source(hand,kind,Vector3.up*(top-grip),true);
            d.equippedModel=PrefabUtility.SaveAsPrefabAsset(hand,Dir+key+"Held.prefab");
            Object.DestroyImmediate(hand);
        }
        var root=new GameObject(key+"Pickup");
        Model(key,root.transform,Vector3.zero,glow);
        root.AddComponent<BoxCollider>().size=size;
        root.AddComponent<Rigidbody>().mass=Mathf.Max(.2f,weight);
        Source(root,kind,Vector3.up*top,litOnFloor);
        root.AddComponent<LootItem>().SetData(d.Create());
        d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+"Pickup.prefab");
        Object.DestroyImmediate(root);
        EditorUtility.SetDirty(d);
        foreach(var r in d.worldPrefab.GetComponentsInChildren<Renderer>())Debug.Log($"LIGHTBUILD {key} mesh {r.name} rot {r.transform.rotation.eulerAngles} bounds {r.bounds.size} mats {string.Join(",",System.Array.ConvertAll(r.sharedMaterials,m=>m.name+":"+m.shader.name))}");
        Debug.Log($"LIGHTBUILD {key} held={(d.equippedModel?d.equippedModel.name:"-")} pickup={d.worldPrefab.name} icon={(d.icon?d.icon.width:0)}");
    }
    public static void Build()
    {
        Make("Torch","Pitch Torch","A stave wrapped in pitch-soaked cloth. Carried in the off hand; it burns where it is dropped.",
            LightKind.Torch,ItemKind.Light,GearSlot.OffHand,1.2f,8,1,.24f,-.20f,new Vector3(.1f,.58f,.1f),true,false,false);
        Make("Lantern","Horn Lantern","An iron lantern with horn panes. Steadier and further-reaching than a torch, and heavier. Set it down to light a room.",
            LightKind.Lantern,ItemKind.Light,GearSlot.OffHand,2.5f,30,1,0,.17f,new Vector3(.16f,.34f,.16f),true,true,false);
        Make("Glowstone","Glowstone","A caged crystal that wakes when thrown and shines for a minute and a half.",
            LightKind.Glowstone,ItemKind.Consumable,GearSlot.None,.3f,12,5,0,0,new Vector3(.06f,.1f,.06f),false,false,true);
        AssetDatabase.SaveAssets();
    }
}
