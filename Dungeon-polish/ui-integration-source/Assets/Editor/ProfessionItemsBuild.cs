using System.IO;
using UnityEditor;
using UnityEngine;

// Builds the profession items (Professions.cs): remedies, blade venom and ancient tablets, each with a pickup and an icon,
// in Assets/Resources/Loadout/Professions. Run in the mirror: ProfessionItemsBuild.Build. Rebuilding keeps each asset's guid.
public static class ProfessionItemsBuild
{
    const string Folder="Assets/Resources/Loadout/Professions";
    enum Shape {Roll,Jar,Flask,Vial,Tablet}
    struct Spec{public string id,file,name,text;public Color tint;public Shape shape;public int value,stack;public float weight;public ItemKind kind;}
    static Spec S(string id,string file,string name,Shape shape,Color tint,int value,float weight,int stack,string text,ItemKind kind=ItemKind.Consumable)=>
        new(){id=id,file=file,name=name,shape=shape,tint=tint,value=value,weight=weight,stack=stack,text=text,kind=kind};
    static readonly Spec[] Specs={
        S(Professions.Bandage,"Bandage","Bandage",Shape.Roll,new Color(.86f,.82f,.72f),4,.1f,10,"A roll of boiled hide strips. H: stops bleeding and closes 20 health."),
        S(Professions.Salve,"Salve","Healing Salve",Shape.Jar,new Color(.55f,.7f,.4f),10,.2f,5,"A pot of rendered fat and crushed parts. H: stops bleeding and poison, closes 30 health."),
        S(Professions.Draught,"HealingDraught","Healing Draught",Shape.Flask,new Color(.85f,.15f,.15f),18,.3f,5,"Red, thick and bitter. H: restores 45 health."),
        S(Professions.Tonic,"StaminaTonic","Stamina Tonic",Shape.Flask,new Color(.3f,.75f,.25f),14,.3f,5,"Green and fizzing. H: restores 60 stamina."),
        S(Professions.Philter,"ManaPhilter","Mana Philter",Shape.Flask,new Color(.25f,.4f,.95f),22,.3f,5,"Blue, faintly glowing. H: restores 50 mana."),
        S(Professions.Antidote,"Antidote","Antidote",Shape.Vial,new Color(.85f,.8f,.3f),12,.2f,5,"Yellow and sharp. H: cures poison."),
        S(Professions.Venom,"BladeVenom","Blade Venom",Shape.Vial,new Color(.35f,.6f,.15f),16,.2f,5,"H: coats the weapon in your hand; the next 8 blows may poison."),
        S(Professions.Tablet,"AncientTablet","Ancient Tablet",Shape.Tablet,new Color(.45f,.42f,.38f),40,1.5f,1,"A slab cut with a script nobody at the guild reads. Someone with Decipher could.",ItemKind.Valuable),
        S(Professions.Translated,"TranslatedTablet","Translated Tablet",Shape.Tablet,new Color(.6f,.52f,.4f),120,1.5f,1,"An ancient tablet, read and annotated. Collectors at the guild pay well.",ItemKind.Valuable)};

    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        foreach(var s in Specs)
        {
            var mat=Material(s.file+"Mat",shader,s.tint,s.shape is Shape.Flask or Shape.Vial);
            var cork=Material("CorkMat",shader,new Color(.45f,.32f,.2f),false);
            var icon=Icon(s);
            string path=$"{Folder}/{s.file}.asset";
            var def=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if(!def){def=ScriptableObject.CreateInstance<ItemDefinition>();AssetDatabase.CreateAsset(def,path);}
            def.id=s.id;def.displayName=s.name;def.description=s.text;def.rarity="Common";def.icon=icon;def.category=s.kind;
            def.weight=s.weight;def.value=s.value;def.stackLimit=s.stack;
            def.worldPrefab=Pickup(s,def,mat,cork);
            EditorUtility.SetDirty(def);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"PROFESSIONS built {Specs.Length} items in {Folder}");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static Material Material(string name,Shader shader,Color c,bool glass)
    {
        string path=$"{Folder}/{name}.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.color=c;m.SetFloat("_Smoothness",glass?.85f:.25f);
        if(glass){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.25f);}
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Pickup(Spec s,ItemDefinition def,Material mat,Material cork)
    {
        var root=new GameObject(s.file+"Pickup");
        void Part(PrimitiveType type,Vector3 at,Vector3 size,Material m,Vector3 euler=default)
        {
            var p=GameObject.CreatePrimitive(type);Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;p.transform.localEulerAngles=euler;
            p.GetComponent<Renderer>().sharedMaterial=m;
        }
        Vector3 box;
        switch(s.shape)
        {
            case Shape.Roll:Part(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.09f,.05f,.09f),mat,new Vector3(0,0,90));box=new Vector3(.1f,.09f,.09f);break;
            case Shape.Jar:Part(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.1f,.04f,.1f),mat);Part(PrimitiveType.Cylinder,new Vector3(0,.045f,0),new Vector3(.105f,.008f,.105f),cork);box=new Vector3(.1f,.1f,.1f);break;
            case Shape.Flask:Part(PrimitiveType.Sphere,Vector3.zero,new Vector3(.11f,.11f,.11f),mat);Part(PrimitiveType.Cylinder,new Vector3(0,.075f,0),new Vector3(.035f,.03f,.035f),mat);Part(PrimitiveType.Cylinder,new Vector3(0,.11f,0),new Vector3(.04f,.012f,.04f),cork);box=new Vector3(.11f,.24f,.11f);break;
            case Shape.Vial:Part(PrimitiveType.Cylinder,Vector3.zero,new Vector3(.04f,.06f,.04f),mat);Part(PrimitiveType.Cylinder,new Vector3(0,.07f,0),new Vector3(.045f,.012f,.045f),cork);box=new Vector3(.05f,.16f,.05f);break;
            default:Part(PrimitiveType.Cube,Vector3.zero,new Vector3(.3f,.05f,.22f),mat);box=new Vector3(.3f,.05f,.22f);break;
        }
        var col=root.AddComponent<BoxCollider>();col.size=box;
        var body=root.AddComponent<Rigidbody>();body.mass=Mathf.Max(.1f,s.weight);
        var loot=root.AddComponent<LootItem>();
        loot.definition=def;loot.itemName=s.name;loot.value=loot.minValue=loot.maxValue=s.value;loot.weight=s.weight;loot.quantity=1;
        string path=$"{Folder}/{s.file}Pickup.prefab";
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
        Object.DestroyImmediate(root);
        return prefab;
    }
    // A plain icon: the item's colour in its rough shape on a dark tile.
    static Texture2D Icon(Spec s)
    {
        const int N=64;
        var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);
        var dark=new Color(.12f,.11f,.1f,1);
        for(int y=0;y<N;y++)for(int x=0;x<N;x++)
        {
            float u=(x-31.5f)/32f,v=(y-31.5f)/32f;
            bool on=s.shape switch{
                Shape.Roll=>Mathf.Abs(v)<.4f && Mathf.Abs(u)<.6f,
                Shape.Jar=>Mathf.Abs(u)<.5f && v>-.55f && v<.35f,
                Shape.Flask=>u*u+(v+.15f)*(v+.15f)<.25f || Mathf.Abs(u)<.12f && v>.2f && v<.65f,
                Shape.Vial=>Mathf.Abs(u)<.2f && v>-.6f && v<.6f,
                _=>Mathf.Abs(u)<.7f && Mathf.Abs(v)<.5f};
            bool line=s.shape==Shape.Tablet && on && (Mathf.Abs(v-.2f)<.04f || Mathf.Abs(v+.05f)<.04f || Mathf.Abs(v+.3f)<.04f) && Mathf.Abs(u)<.5f;
            tex.SetPixel(x,y,line?s.tint*.5f:on?s.tint:dark);
        }
        tex.Apply();
        string path=$"{Folder}/{s.file}Icon.png";
        File.WriteAllBytes(path,tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
