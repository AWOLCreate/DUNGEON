using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 22: builds the equipment sets (EquipmentSets) as items in Resources/Loadout/Sets: a helm,
// a chest piece, gauntlets and boots each, with a worn model, a pickup and an icon. The geometry is original and
// built here from simple solids, so each set reads by its silhouette and materials:
//   Sovereign     blackened steel plate, brass trim, a thin azure seam, a crested helm and broad pauldrons.
//   Hollowdeep    riveted iron over dark leather, blue crystal catalysts set in the chest, brow and cuffs.
//   Tidewarden    fluted sea-green bronze, silver edges, rose glass and a black pearl (Drowned Cathedral).
//   Hollow Hunter close-fitting hide, bone toggles, a hood-like cowl, no plate at all.
// Run: EquipmentSetBuild.Build
public static class EquipmentSetBuild
{
    const string Dir="Assets/Resources/Loadout/Sets/";
    enum Shape{Box,Ball,Rod}
    struct Part{public Shape shape;public Vector3 at,size,turn;public string mat;}
    static Part P(Shape s,string mat,Vector3 at,Vector3 size,Vector3 turn=default)=>new(){shape=s,at=at,size=size,turn=turn,mat=mat};
    static readonly Dictionary<string,(string hex,float metal,float smooth,float glow)> Paints=new()
    {
        {"SetBlackSteel",("2b2d33",.8f,.55f,0)},{"SetBrass",("b98a3a",.8f,.5f,0)},{"SetAzure",("3f8fe6",0,.8f,1.1f)},
        {"SetIron",("5d5f63",.7f,.35f,0)},{"SetLeather",("3b2a1e",0,.2f,0)},{"SetCrystal",("62b6ff",.1f,.9f,1.6f)},
        {"SetHide",("4a3a2a",0,.15f,0)},{"SetBone",("d8ccb0",0,.3f,0)},{"SetHound",("26211c",0,.25f,0)},{"SetVoid",("0b0b0d",0,.1f,0)},
        {"SetVerdigris",("3d7566",.65f,.45f,0)},{"SetSeaSilver",("a7b0ab",.85f,.55f,0)},{"SetRose",("d4486a",0,.92f,.7f)},{"SetPearl",("14151f",.35f,.95f,0)},{"SetKelp",("1f302b",0,.3f,0)},
    };
    static Material Paint(string key)
    {
        string path=Dir+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        var p=Paints[key];
        ColorUtility.TryParseHtmlString("#"+p.hex,out var tint);
        m.color=tint;m.SetFloat("_Metallic",p.metal);m.SetFloat("_Smoothness",p.smooth);
        if(p.glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*p.glow);}
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Model(string name,IEnumerable<Part> parts)
    {
        var root=new GameObject(name);
        foreach(var p in parts)
        {
            var g=GameObject.CreatePrimitive(p.shape==Shape.Box?PrimitiveType.Cube:p.shape==Shape.Ball?PrimitiveType.Sphere:PrimitiveType.Cylinder);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name=p.mat.Substring(3);
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=p.at;g.transform.localEulerAngles=p.turn;
            // A cylinder primitive is 2 m tall: a rod's length is given as its height.
            g.transform.localScale=p.shape==Shape.Rod?new Vector3(p.size.x,p.size.y*.5f,p.size.z):p.size;
            g.GetComponent<MeshRenderer>().sharedMaterial=Paint(p.mat);
        }
        return root;
    }
    // --- The pieces. Chest pieces: y 0 is the shoulder line, +z the front. Helms: y 0 is the head bone. -----------
    static IEnumerable<Part> Chest(string set)
    {
        switch(set)
        {
            case "sovereign":
                yield return P(Shape.Box,"SetBlackSteel",new(0,-.25f,0),new(.38f,.5f,.26f));
                yield return P(Shape.Box,"SetBlackSteel",new(0,-.2f,.1f),new(.3f,.32f,.1f),new(8,0,0));
                yield return P(Shape.Box,"SetAzure",new(0,-.2f,.152f),new(.018f,.28f,.01f),new(8,0,0));
                yield return P(Shape.Box,"SetBrass",new(0,-.47f,0),new(.4f,.05f,.28f));
                yield return P(Shape.Box,"SetBrass",new(0,.03f,0),new(.2f,.05f,.24f));
                for(int s=-1;s<=1;s+=2)
                {
                    yield return P(Shape.Ball,"SetBlackSteel",new(.22f*s,-.01f,0),new(.2f,.14f,.22f));
                    yield return P(Shape.Box,"SetBlackSteel",new(.25f*s,-.06f,0),new(.12f,.04f,.22f),new(0,0,-28*s));
                    yield return P(Shape.Box,"SetBrass",new(.29f*s,-.1f,0),new(.08f,.02f,.22f),new(0,0,-34*s));
                }
                break;
            case "hollowdeep":
                yield return P(Shape.Box,"SetLeather",new(0,-.26f,0),new(.36f,.5f,.25f));
                yield return P(Shape.Box,"SetIron",new(0,-.16f,.1f),new(.32f,.16f,.08f));
                yield return P(Shape.Box,"SetIron",new(0,-.36f,.1f),new(.3f,.12f,.08f));
                yield return P(Shape.Ball,"SetCrystal",new(0,-.17f,.15f),new(.07f,.09f,.05f));
                for(int s=-1;s<=1;s+=2)
                {
                    yield return P(Shape.Box,"SetIron",new(.2f*s,-.02f,0),new(.14f,.06f,.24f),new(0,0,-18*s));
                    yield return P(Shape.Ball,"SetIron",new(.1f*s,-.16f,.15f),new(.025f,.025f,.02f));
                    yield return P(Shape.Ball,"SetCrystal",new(.12f*s,-.36f,.15f),new(.04f,.05f,.03f));
                }
                yield return P(Shape.Box,"SetLeather",new(0,-.49f,0),new(.38f,.04f,.27f));
                break;
            default:
                yield return P(Shape.Box,"SetHide",new(0,-.26f,0),new(.34f,.5f,.23f));
                yield return P(Shape.Box,"SetHound",new(0,-.04f,0),new(.4f,.08f,.27f));
                yield return P(Shape.Box,"SetHound",new(.06f,-.25f,.12f),new(.05f,.52f,.01f),new(0,0,-32));
                for(int k=0;k<3;k++)yield return P(Shape.Rod,"SetBone",new(-.04f,-.12f-k*.1f,.125f),new(.02f,.06f,.02f),new(0,0,90));
                yield return P(Shape.Box,"SetHound",new(0,-.46f,0),new(.36f,.05f,.25f));
                break;
        }
    }
    static IEnumerable<Part> Head(string set)
    {
        switch(set)
        {
            case "sovereign":
                yield return P(Shape.Ball,"SetBlackSteel",new(0,.11f,0),new(.25f,.28f,.28f));
                yield return P(Shape.Box,"SetVoid",new(0,.1f,.13f),new(.16f,.025f,.03f));
                yield return P(Shape.Box,"SetBrass",new(0,.25f,0),new(.03f,.06f,.26f));
                yield return P(Shape.Box,"SetAzure",new(0,.282f,0),new(.012f,.01f,.2f));
                yield return P(Shape.Box,"SetBlackSteel",new(0,-.01f,.02f),new(.24f,.06f,.26f));
                break;
            case "hollowdeep":
                yield return P(Shape.Ball,"SetIron",new(0,.13f,0),new(.25f,.22f,.27f));
                yield return P(Shape.Box,"SetIron",new(0,.07f,.06f),new(.27f,.03f,.24f));
                yield return P(Shape.Ball,"SetCrystal",new(0,.16f,.125f),new(.05f,.06f,.03f));
                yield return P(Shape.Box,"SetLeather",new(0,.03f,-.05f),new(.24f,.12f,.16f));
                break;
            default:
                yield return P(Shape.Ball,"SetHide",new(0,.12f,-.02f),new(.27f,.29f,.3f));
                yield return P(Shape.Box,"SetVoid",new(0,.08f,.12f),new(.17f,.16f,.04f));
                yield return P(Shape.Box,"SetHound",new(0,-.03f,0),new(.28f,.06f,.26f));
                yield return P(Shape.Rod,"SetBone",new(0,-.03f,.135f),new(.015f,.05f,.015f),new(0,0,90));
                break;
        }
    }
    static IEnumerable<Part> Hands(string set)
    {
        string shell=set=="sovereign"?"SetBlackSteel":set=="hollowdeep"?"SetIron":set=="tidewarden"?"SetVerdigris":"SetHide";
        string trim=set=="sovereign"?"SetBrass":set=="hollowdeep"?"SetCrystal":"SetBone";
        for(int s=-1;s<=1;s+=2)
        {
            yield return P(Shape.Rod,shell,new(.1f*s,.08f,0),new(.085f,.12f,.085f));
            yield return P(Shape.Box,shell,new(.1f*s,-.03f,.01f),new(.08f,.1f,.045f));
            yield return P(Shape.Rod,trim,new(.1f*s,.14f,0),new(.092f,.015f,.092f));
        }
    }
    static IEnumerable<Part> Feet(string set)
    {
        string shell=set=="sovereign"?"SetBlackSteel":set=="hollowdeep"?"SetLeather":set=="tidewarden"?"SetVerdigris":"SetHide";
        string trim=set=="sovereign"?"SetBrass":set=="hollowdeep"?"SetIron":"SetHound";
        for(int s=-1;s<=1;s+=2)
        {
            yield return P(Shape.Rod,shell,new(.1f*s,.14f,0),new(.1f,.24f,.1f));
            yield return P(Shape.Box,shell,new(.1f*s,.03f,.05f),new(.1f,.07f,.2f));
            yield return P(Shape.Rod,trim,new(.1f*s,.25f,0),new(.11f,.025f,.11f));
            if(set=="hollowdeep")yield return P(Shape.Ball,"SetCrystal",new(.1f*s,.18f,.052f),new(.03f,.04f,.02f));
        }
    }
    // name, description, defence, weight, value, durability, arcane
    static readonly Dictionary<(string,GearSlot),(string,string,float,float,int,int,float)> Stats=new()
    {
        {("sovereign",GearSlot.Head),("Sovereign Helm","A crested royal helm of blackened steel. Heavy; narrows what you hear.",.04f,3,110,160,0)},
        {("sovereign",GearSlot.Chest),("Sovereign Cuirass","Blackened plate with gold edging and a thin azure seam down the breast.",.12f,8,190,200,0)},
        {("sovereign",GearSlot.Hands),("Sovereign Gauntlets","Plated gauntlets with brass cuffs.",.03f,2,90,150,0)},
        {("sovereign",GearSlot.Feet),("Sovereign Sabatons","Plated boots with brass bands.",.03f,3,90,150,0)},
        {("hollowdeep",GearSlot.Head),("Deepforged Cap","An iron mining cap with a crystal set in the brow.",.03f,2,90,130,.03f)},
        {("hollowdeep",GearSlot.Chest),("Deepforged Harness","Riveted iron bands over dark leather; blue crystals hum at the breast.",.08f,5,170,160,.05f)},
        {("hollowdeep",GearSlot.Hands),("Deepforged Gloves","Iron-backed gloves with crystal cuffs.",.02f,1.5f,80,120,0)},
        {("hollowdeep",GearSlot.Feet),("Deepforged Boots","Heavy leather boots with iron toes.",.02f,2.5f,80,120,0)},
        {("tidewarden",GearSlot.Head),("Tidewarden Helm","A helm cast as one scallop, a fin at each ear and rose glass at the brow.",.04f,2.5f,120,150,.02f)},
        {("tidewarden",GearSlot.Chest),("Tidewarden Cuirass","Fluted sea-green bronze over mail; a black pearl where the flutes meet.",.1f,6.5f,210,190,.04f)},
        {("tidewarden",GearSlot.Hands),("Tidewarden Gauntlets","Bronze gauntlets with rose glass in the cuffs.",.03f,1.8f,95,140,0)},
        {("tidewarden",GearSlot.Feet),("Tidewarden Sabatons","Fluted greaves and sabatons, drained at the heel.",.03f,2.8f,95,140,0)},
        {("hollowhunter",GearSlot.Head),("Hunter's Cowl","A hide cowl that hides the face and keeps the hearing.",.02f,.8f,70,90,0)},
        {("hollowhunter",GearSlot.Chest),("Hunter's Harness","Close hide armour, hound-leather straps, bone toggles.",.05f,3,130,110,0)},
        {("hollowhunter",GearSlot.Hands),("Hunter's Grips","Soft hide gloves with bone studs.",.01f,.5f,60,80,0)},
        {("hollowhunter",GearSlot.Feet),("Hunter's Treads","Soft-soled hide boots.",.02f,1,60,90,0)},
    };
    static Texture2D Icon(string key,GameObject model)
    {
        var show=Object.Instantiate(model,new Vector3(500,500,500),Quaternion.Euler(10,200,0));
        var bounds=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        var cam=new GameObject("Icon camera").AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=bounds.extents.magnitude*.78f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
        cam.transform.position=bounds.center-Vector3.forward*5;cam.nearClipPlane=.1f;cam.farClipPlane=20;
        var sun=new GameObject("Icon light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.8f;sun.transform.rotation=Quaternion.Euler(35,25,0);
        var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32);
        cam.targetTexture=rt;cam.Render();
        var last=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,128,128),0,0);
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
        var px=tex.GetPixels32();var corner=px[0];
        for(int i=0;i<px.Length;i++)
        {
            bool empty=px[i].a<8 || Mathf.Abs(px[i].r-corner.r)+Mathf.Abs(px[i].g-corner.g)+Mathf.Abs(px[i].b-corner.b)<6;
            if(empty)px[i]=new Color32(0,0,0,0);else px[i].a=255;
        }
        tex.SetPixels32(px);tex.Apply();
        Object.DestroyImmediate(show);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(sun.gameObject);
        var old=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+key+"Icon.asset");
        if(old){EditorUtility.CopySerialized(tex,old);return old;}
        AssetDatabase.CreateAsset(tex,Dir+key+"Icon.asset");
        return tex;
    }
    public static void Build()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Loadout/Sets"))AssetDatabase.CreateFolder("Assets/Resources/Loadout","Sets");
        int made=0;
        // -set <id>: that one alone; the others are left as they are.
        var args=System.Environment.GetCommandLineArgs();int only=System.Array.IndexOf(args,"-set");var sets=EquipmentSets.All.Where(s=>only<0 || s.id==args[only+1]).ToArray();
        foreach(var key in Paints.Keys)if(!AssetDatabase.LoadAssetAtPath<Material>(Dir+key+".mat"))Paint(key);
        foreach(var set in sets)
        foreach(var slot in new[]{GearSlot.Head,GearSlot.Chest,GearSlot.Hands,GearSlot.Feet})
        {
            var (name,text,defence,weight,value,durability,arcane)=Stats[(set.id,slot)];
            string key=set.name.Replace(" ","")+slot;
            var parts=slot==GearSlot.Head?Head(set.id):slot==GearSlot.Chest?Chest(set.id):slot==GearSlot.Hands?Hands(set.id):Feet(set.id);
            var model=Model(key+"Model",parts);
            var held=PrefabUtility.SaveAsPrefabAsset(model,Dir+key+"Model.prefab");
            string path=Dir+key+".asset";
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if(!d){d=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(d,path);}
            d.id="dungeon.set."+set.id+"."+slot.ToString().ToLower();d.displayName=name;d.description=text;d.rarity="Rare";
            d.category=ItemKind.Armor;d.slot=slot;d.set=set.id;d.stackLimit=1;d.equippedModel=held;
            d.defense=defence;d.weight=weight;d.value=value;d.durability=durability;d.arcane=arcane;d.divine=0;d.blockBonus=0;
            d.moveset=null;d.weapon=WeaponClass.None;d.damage=d.bonusDamage=0;d.gripOffset=Vector3.zero;d.gripEuler=Vector3.zero;d.gripRoll=0;
            d.icon=Icon(key,held);
            // Pickup: the same model lying on the ground.
            var pick=new GameObject(key+"Pickup");
            var show=Object.Instantiate(model,pick.transform);show.name="Model";
            var rb=show.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            show.transform.localPosition=-rb.center;
            var box=pick.AddComponent<BoxCollider>();box.size=rb.size;
            pick.AddComponent<Rigidbody>().mass=Mathf.Max(.5f,d.weight);
            pick.AddComponent<LootItem>().SetData(d.Create());
            d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(pick,Dir+key+"Pickup.prefab");
            EditorUtility.SetDirty(d);
            Object.DestroyImmediate(pick);Object.DestroyImmediate(model);
            made++;
        }
        AssetDatabase.SaveAssets();
        SpecialArmourBuild.Fit();      // the pieces modelled on the body go over these blocks
        Debug.Log("SET built "+made+" pieces");
        if(made!=sets.Length*4)throw new System.Exception("set pieces missing");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
