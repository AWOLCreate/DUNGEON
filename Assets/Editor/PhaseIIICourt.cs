using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class PhaseIIIBuild
{
    public const string Court="Assets/CharacterValidation/HuntingGround.unity";
    static Material Stone(string name,string hex)
    {
        var path=Dir+name+".mat";
        var value=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!value){value=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(value,path);}
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        value.color=color;value.SetFloat("_Smoothness",.18f);EditorUtility.SetDirty(value);
        return value;
    }
    public const float BruteBlock=.6f;
    public static void Build()
    {
        First();
        var scav=Asset<MonsterDefinition>("Scavenger");
        scav.harvest=new[]{Drop(Item("Ear","Scavenger Ear",.3f,5)),Drop(Item("Crude","Crude Fang",.5f,8),.65f,2),
            Drop(Item("Tattered","Tattered Hide",2,12),.45f)};
        var h=Creature(Tribe.Hound,"Hollow Hound",85,5,.37f,1.08f,21,2,
            Cut("Bite","Muzzle",12,1.35f,.319f,.17f,.31f,.155f,1.3f,Defense.WeaponOnly),
            Cut("Lunge","Muzzle",20,2.95f,.5f,.276f,.424f,.19f,2,Defense.None,1.91f),
            Cut("Swipe","PawR",12,1.33f,.401f,.217f,.35f,.201f,1.52f));
        h.attacks[1].minimum=1.58f;h.attacks[1].cooldown=2.4f;h.turnSpeed=325;
        h.harvest=new[]{Drop(Item("Hollow","Hollow Fang",.8f,14)),Drop(Item("Beast","Beast Hide",4,25),.75f),
            Drop(Item("Claw","Corrupted Claw",1.2f,20),.45f,2)};
        var b=Creature(Tribe.Brute,"Grave Brute",220,2.2f,.86f,3.07f,54,2.8f,
            Cut("Crush","KnuckleR1",25,1.966f,.746f,.304f,.65f,.31f,1.5f,Defense.WeaponOnly),
            Cut("Backhand","KnuckleR1",25,1.936f,.65f,.31f,.573f,.31f,1.3f,Defense.WeaponOnly),
            Cut("Smash","KnuckleR1",40,1.83f,1.253f,.33f,.75f,.424f,1,Defense.None),
            Cut("Drive","KnuckleR1",32,2.32f,.79f,.304f,.67f,.31f,1,Defense.WeaponOnly,.48f));
        b.resist=.78f;b.turnSpeed=117;
        // What stops a man walking into it is narrower than the room it takes up (its radius: spacing, reach, how it
        // moves). At 0.86 m he stood 0.8 m of air from its belly and a light cut landed in a band of 0.10 m; at 0.6 m
        // he stands just clear of its hanging fists and the band is as wide as on the other creatures (EcologyCheck.Brute).
        {var body=PrefabUtility.LoadPrefabContents(Dir+"Brute.prefab");body.GetComponent<CapsuleCollider>().radius=BruteBlock;PrefabUtility.SaveAsPrefabAsset(body,Dir+"Brute.prefab");PrefabUtility.UnloadPrefabContents(body);}
        foreach(var attack in b.attacks){attack.opening=.7f;attack.turn=21;}
        b.harvest=new[]{Drop(Item("Horn","Brute Horn",6,45)),Drop(Item("Thick","Thick Hide",9,55),.85f),
            Drop(Item("Bone","Dense Bone",7,35),.7f,2)};
        var valuables=new[]{Item("Pouch","Gold Coin Pouch",.5f,15,true),Item("Goblet","Silver Goblet",2,30,true),
            Item("Idol","Ancient Idol",5,60,true),Item("Gem","Rough Gemstone",.3f,35,true),Item("Relic","Ornate Relic",8,90,true)};
        var shell=new GameObject("Rusted Chest");
        var chest=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Bestiary/Chest.fbx"),shell.transform,false);
        var r=chest.GetComponentInChildren<Renderer>();
        r.sharedMaterials=System.Array.ConvertAll(r.sharedMaterials,Paint);
        shell.AddComponent<BoxCollider>().size=r.bounds.size;
        var chestPrefab=PrefabUtility.SaveAsPrefabAsset(shell,Dir+"Chest.prefab");
        Object.DestroyImmediate(shell);
        AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
        Object.DestroyImmediate(Camera.main.gameObject);
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.53f,.55f,.68f);
        var sun=Object.FindAnyObjectByType<Light>();sun.intensity=1.54f;
        sun.transform.rotation=Quaternion.Euler(52,-32,0);
        var root=new GameObject("The Weighing Hall");
        var surface=root.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        root.AddComponent<HuntArena>();
        var slate=Stone("Masonry","414853");var trim=Stone("Edge","866044");
        var tiles=new[]{Stone("TileA","747575"),Stone("TileB","676b70"),Stone("TileC","6e7175")};
        void Block(Vector3 at,Vector3 size,Material color,bool solid=true)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=color.name;o.transform.SetParent(root.transform);o.transform.position=at;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=color;
            if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
        }
        Block(Vector3.down*.3f,new Vector3(24,.6f,28),slate);
        for(int i=0;i<12;i++)for(int j=0;j<14;j++)
            Block(new Vector3(i*2-11,-.04f,j*2-13),new Vector3(1.983f,.092f,1.983f),tiles[(i*97+j*13+i*j)%3],false);
        foreach(int s in new[]{-1,1})
        {
            Block(new Vector3(s*12,2,0),new Vector3(.6f,4,28),slate);
            Block(new Vector3(0,2,s*14),new Vector3(24,4,.6f),slate);
            Block(new Vector3(s*7.9f,1.62f,1),new Vector3(.6f,3.24f,14),slate);
            Block(new Vector3(s*4.23f,1.4f,7),new Vector3(7.04f,2.8f,.62f),slate);
            for(int z=-10;z<=10;z+=5)
            {
                var pos=new Vector3(s*(z==0?4.7f:7.36f),0,z);
                Block(pos+Vector3.up*2,new Vector3(1.1f,4,1.1f),slate);
                foreach(float y in new[]{.21f,3.68f})Block(pos+Vector3.up*y,new Vector3(1.35f,.42f,1.35f),trim);
                var lamp=new GameObject("Beacon").AddComponent<Light>();
                lamp.transform.position=pos+Vector3.up*2.56f-Vector3.right*s;
                lamp.range=6;lamp.intensity=6;lamp.color=s>0?new Color(.4f,.79f,1):new Color(1,.55f,.22f);
                Block(lamp.transform.position+Vector3.right*s*.25f,new Vector3(.33f,.71f,.33f),trim,false);
            }
        }
        void Place(GameObject prefab,Vector3 pos)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position=pos;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        }
        Place(chestPrefab,new Vector3(-3.1f,.36f,-8.3f));
        Block(new Vector3(0,.39f,-9.6f),new Vector3(7.8f,.78f,1.3f),slate);
        for(int i=0;i<5;i++)Place(valuables[i].worldPrefab,new Vector3(i-2,1.1f,-9.6f));
        Place(Resources.Load<GameObject>("Loadout/WayfarerPickup"),new Vector3(-1.28f,.5f,-5.02f));
        var p=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerHumanoid.prefab"));
        p.transform.SetPositionAndRotation(new Vector3(0,.14f,-6),Quaternion.identity);
        p.GetComponent<Inventory>().persistRun=false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.GetComponent<Inventory>());
        if(!EditorSceneManager.SaveScene(scene,Court))throw new System.Exception("Scene save failed");
        AssetDatabase.SaveAssets();
    }
}
