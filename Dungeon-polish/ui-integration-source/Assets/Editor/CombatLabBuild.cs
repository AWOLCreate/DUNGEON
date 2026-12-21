using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using Object=UnityEngine.Object;

public static class CombatLabBuild
{
    const string Dir="Assets/Resources/Loadout/";
    public const string Scene="Assets/CharacterValidation/CombatLab.unity";
    static Material iron,brass,leather,stone,teal;
    static Material ColorAsset(string name,string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};
        AssetDatabase.CreateAsset(m,Dir+name+".mat");
        return m;
    }
    static AttackDefinition Move(string key,int frames,float scale,float mobility,StrikeSource source,bool heavy=false)
    {
        var blade=source==StrikeSource.Equipped;
        return new AttackDefinition{id="dungeon."+key,clip=key,stamina=key switch { "Jab"=>5,"Cross"=>7,"Hook"=>8,"Uppercut"=>10,"Haymaker"=>16,"Cut"=>9,"ReturnCut"=>9,"Sweep"=>11,"Cleave"=>22, _=>10 },duration=frames/30f,source=source,
            damageScale=scale,movement=mobility,rotation=heavy?.25f:.65f,range=blade?1.62f:1.02f,
            radius=blade?.077f:.118f,knockback=heavy?2.3f:.45f,stagger=heavy?1.1f:.2f,
            movingBody=heavy?.94f:key=="Jab"?.42f:key=="Hook"||key=="Sweep"?.86f:.71f,
            active=new Vector2(heavy?.39f:.36f,blade?.625f:.585f),buffer=new Vector2(.18f,.86f),chain=new Vector2(.76f,.91f)};
    }
    static CombatMoveset Style(bool blade)
    {
        var m=ScriptableObject.CreateInstance<CombatMoveset>();
        var r=StrikeSource.RightHand;var l=StrikeSource.LeftHand;var b=StrikeSource.Equipped;
        m.stance=blade?"SwordReady":"BoxGuard";
        m.guard=blade?"SwordBlock":"BoxBlock";
        m.draw=blade?"Draw":"";
        m.mitigation=blade?.64f:.39f;
        m.combo=blade?new[]{Move("Cut",18,1,.43f,b),Move("ReturnCut",20,1.1f,.33f,b),Move("Sweep",22,1.26f,.39f,b)}:
            new[]{Move("Jab",11,1,.76f,l),Move("Cross",14,1.3f,.48f,r),Move("Hook",17,1.42f,.36f,l),Move("Uppercut",21,1.8f,.24f,r,true)};
        m.heavy=blade?Move("Cleave",30,1.85f,.18f,b,true):Move("Haymaker",25,2,.24f,r,true);
        AssetDatabase.CreateAsset(m,Dir+(blade?"Sword":"Boxing")+".asset");
        if(!m.Valid)throw new System.Exception("No authored clips for "+m.stance);
        return m;
    }
    static GameObject Box(string name,Vector3 pos,Vector3 size,Material mat,Transform parent=null)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        if(parent)Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static GameObject Model()
    {
        var t=new GameObject("Wayfarer").transform;
        Box("Grip",new Vector3(0,0,0),new Vector3(.047f,.225f,.05f),leather,t);
        Box("Pommel",new Vector3(0,-.127f,0),new Vector3(.068f,.059f,.07f),brass,t);
        Box("Guard",new Vector3(0,.113f,0),new Vector3(.245f,.033f,.054f),brass,t);
        Box("Inset",new Vector3(0,.12f,0),new Vector3(.069f,.064f,.069f),teal,t);
        var mesh=new Mesh{name="Wayfarer edge"};
        mesh.vertices=new[]{new Vector3(-.045f,.13f,0),new Vector3(0,.13f,.018f),new Vector3(.045f,.13f,0),new Vector3(0,.13f,-.018f),
            new Vector3(-.033f,.764f,0),new Vector3(0,.764f,.012f),new Vector3(.033f,.764f,0),new Vector3(0,.764f,-.012f),new Vector3(0,.9f,0)};
        mesh.triangles=new[]{0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7,4,5,8,5,6,8,6,7,8,7,4,8};
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh,Dir+"Edge.asset");
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=iron;
        var prefab=PrefabUtility.SaveAsPrefabAsset(t.gameObject,Dir+"Wayfarer.prefab");
        Object.DestroyImmediate(t.gameObject);
        return prefab;
    }
    static Texture2D Icon(string name,bool blade)
    {
        var texture=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++)
        {
            int u=x-y,v=x+y;
            bool edge=blade?Mathf.Abs(u)<5&&v>11&&v<117-Mathf.Abs(u)*3:Mathf.Abs(u)+Mathf.Abs(v-64)*.7f<31;
            bool gold=blade?Mathf.Abs(u)<19&&Mathf.Abs(v-39)<4:v>55&&v<63&&Mathf.Abs(u)<29;
            texture.SetPixel(x,y,gold?new Color(.99f,.74f,.32f):edge?(u>0?new Color(.35f,.62f,.69f):new Color(.74f,.94f,.98f)):Color.clear);
        }
        texture.Apply();
        AssetDatabase.CreateAsset(texture,Dir+name+"Icon.asset");
        return texture;
    }
    static GameObject MakeItem(string key,float weight,int value,CombatMoveset moves=null)
    {
        var d=ScriptableObject.CreateInstance<ItemDefinition>();
        d.id="dungeon."+key;
        d.displayName=key;d.weight=weight;d.value=value;d.icon=Icon(key,moves);
        d.description=moves?"One-handed guild sword.":"Trade goods for the guild tray.";
        d.stackLimit=moves?1:12;
        AssetDatabase.CreateAsset(d,Dir+key+".asset");
        var root=new GameObject(key);
        var box=root.AddComponent<BoxCollider>();
        if(moves)
        {
            d.category=ItemKind.Weapon;d.weapon=WeaponClass.Sword;d.slot=GearSlot.MainHand;d.damage=22;d.moveset=moves;
            d.equippedModel=Model();
            d.gripRoll=90;
            var show=Object.Instantiate(d.equippedModel,root.transform);
            show.transform.localRotation=Quaternion.Euler(0,0,-90);
            show.transform.localPosition=new Vector3(-.37f,0,0);
            box.size=new Vector3(1.09f,.252f,.098f);
        }
        else
        {
            box.size=Vector3.one*.255f;
            Box("Parcel",Vector3.zero,Vector3.one*.25f,leather,root.transform);
            Box("Band",Vector3.zero,new Vector3(.07f,.252f,.252f),brass,root.transform);
        }
        root.AddComponent<Rigidbody>();
        root.AddComponent<LootItem>().SetData(d.Create());
        d.worldPrefab=PrefabUtility.SaveAsPrefabAsset(root,Dir+key+"Pickup.prefab");
        Object.DestroyImmediate(root);EditorUtility.SetDirty(d);
        return d.worldPrefab;
    }
    static void AddWard()
    {
        var prefab=MakeItem("Ward",1,16);
        var ward=prefab.GetComponent<LootItem>().definition;
        ward.category=ItemKind.Armor;
        ward.slot=GearSlot.OffHand;
        ward.stackLimit=1;
        ward.defense=.05f;
        ward.blockBonus=.12f;
        ward.description="Off-hand charm. Improves defense and guarding.";
        PhaseVIIIShieldBuild.Apply(ward);
        EditorUtility.SetDirty(ward);
        var pickup=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        pickup.transform.position=new Vector3(2.8f,1.16f,1.8f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
    }

    static void AddPassage()
    {
        Box("Low passage",new Vector3(-10,1.76f,.5f),new Vector3(2,.18f,4),brass);
        foreach(float x in new[]{-11f,-9f})
            Box("Channel",new Vector3(x,.83f,.5f),new Vector3(.16f,1.66f,7),teal);
        Box("Slide stop",new Vector3(11,1,0),new Vector3(4,2,.35f),teal);
    }
    public static void Extend()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Isolated batch only");
        var scene=EditorSceneManager.OpenScene(Scene);
        if(GameObject.Find("Low passage"))return;
        brass=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Brass.mat");
        teal=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Verdigris.mat");
        AddPassage();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene save failed");
    }
    public static void Build()
    {
        if(!Application.isBatchMode || Directory.Exists(Dir))throw new System.Exception("Build in a fresh isolated staging project only");
        Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        Object.DestroyImmediate(Camera.main.gameObject);
        iron=ColorAsset("Steel","B2CFDE");brass=ColorAsset("Brass","EDAF51");teal=ColorAsset("Verdigris","278D8C");
        leather=ColorAsset("Hide","703C28");stone=ColorAsset("Paving","596373");
        Style(false);
        var sword=MakeItem("Wayfarer",4,45,Style(true));
        var ore=MakeItem("Ore",1,6);
        var cargo=MakeItem("Cargo",34,38);
        AddWard();
        AddPassage();
        Box("Court",Vector3.down*.5f,new Vector3(48,1,48),stone);
        var p=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerHumanoid.prefab"));
        p.transform.SetPositionAndRotation(Vector3.up*.14f,Quaternion.identity);
        p.GetComponent<Inventory>().persistRun=false;
        for(int i=0;i<3;i++)
        {
            Vector3 place=new Vector3(-2.2f+i*2.2f,0,1.8f);
            Box("Bench",place+Vector3.up*.49f,new Vector3(1.65f,.98f,.86f),teal);
            var item=(GameObject)PrefabUtility.InstantiatePrefab(i==1?sword:i==0?ore:cargo);
            item.transform.position=place+Vector3.up*1.16f;
            if(i==0)item.GetComponent<LootItem>().quantity=5;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item.GetComponent<LootItem>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
        }
        for(int i=0;i<3;i++)
        {
            var target=Box("Dummy"+i,new Vector3(i*2-2,.84f,6),new Vector3(.59f,1.68f,.5f),leather);
            target.AddComponent<Health>().maxHealth=2000;
            Box("Band",new Vector3(0,.14f,0),new Vector3(1.04f,.14f,1.04f),brass,target.transform);
        }
        Box("Wall",new Vector3(5,1,4),new Vector3(.24f,2,6),teal);
        Box("Ramp",new Vector3(-6,.46f,0),new Vector3(3,.15f,5),iron).transform.rotation=Quaternion.Euler(-13,0,0);
        for(int i=0;i<6;i++)Box("Step",new Vector3(7,.062f*i,i*.7f),new Vector3(2,.13f*(i+1),.7f),teal);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new System.Exception("Scene save failed");
        Debug.Log("COMBAT LAB BUILT");
    }
}
