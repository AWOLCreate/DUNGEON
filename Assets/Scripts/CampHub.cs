using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Phase VIII+ items 101/102: the camp as a walled preparation hub with physical stations.
//   Muster Roll           choose a starting preset, then review the character sheet
//   Quartermaster's Chest inspect the pack and equipped gear
//   Campaign Tome         learned abilities and the equipped loadout
//   Training Yard         a striking dummy, and a bell that calls a live sparring partner
//   Muster Bell           ready up; the roll beside it lists the party
// The Expedition Table (ExpeditionTable.cs) and the caravan were already here.
// Every machine builds the same camp from fixed positions; sparring partners are the host's and replicate like any monster.
public enum CampPost{Muster,Quartermaster,Tome,Bell,Sparring}

public sealed class CampStation : MonoBehaviour
{
    public CampPost kind;
    public string title;
    public string GetPromptText()
    {
        var hub=CampHub.Current;
        switch(kind)
        {
            case CampPost.Muster:return CharacterSkills.Preset==StartingPreset.None
                ?$"Click  {title}\nChoose how this character starts"
                :$"Click  {title}\n{CharacterSkills.Preset}: review attributes";
            case CampPost.Quartermaster:return $"Click  {title}\nInspect pack, armour and weapons";
            case CampPost.Tome:return $"Click  {title}\nLearned abilities and equipped skills";
            case CampPost.Bell:return !DungeonParty.InParty?$"Click  {title}\nSolo: plan the expedition"
                :DungeonParty.LocalReady?$"Click  {title}\nReady. Click to withdraw":$"Click  {title}\nReady up for the expedition";
            default:return hub && hub.BoutActive?$"Click  {title}\nEnd the bout":$"Click  {title}\nCall a sparring partner: {(hub?hub.Next.ToString():"")}";
        }
    }
    public void Press(PlayerAttack player)
    {
        if(!player)return;
        bool ok=false;
        var skills=player.GetComponent<SkillsPanel>();
        var combat=player.GetComponent<CombatController>();
        switch(kind)
        {
            case CampPost.Muster:ok=skills && skills.OpenAt(1);break;
            case CampPost.Tome:ok=skills && skills.OpenAt(0);break;
            case CampPost.Quartermaster:
                var pack=player.GetComponent<InventoryPanel>();
                if(pack && combat && !combat.MenuOpen)pack.Toggle();
                ok=combat && combat.MenuOpen;break;
            case CampPost.Bell:ok=CampHub.Current && CampHub.Current.Muster();break;
            case CampPost.Sparring:ok=CampHub.Current && CampHub.Current.RequestBout();break;
        }
        AudioCuePlayer.UI(ok?"Select":"Denied");
    }
}

// Takes any blow, shows what it did, and is whole again at once.
public sealed class CampDummy : MonoBehaviour
{
    public int Hits {get;private set;}
    public int Last {get;private set;}
    public int Total {get;private set;}
    Health life;
    TextMesh tally;
    float shake;
    Transform body;
    public void Bind(TextMesh label,Transform sway)
    {
        tally=label;body=sway;
        life=GetComponent<Health>();
        life.DamageTaken+=Struck;
    }
    void Struck(int amount)
    {
        Hits++;Last=amount;Total+=amount;shake=.35f;
        if(tally)tally.text=$"Striking Dummy\nlast {Last}   /   {Hits} blows   /   {Total} total";
    }
    void Update()
    {
        if(life && life.CurrentHealth<life.maxHealth)life.RestoreFullHealth();
        if(!body)return;
        shake=Mathf.Max(0,shake-Time.deltaTime);
        body.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*38)*shake*22,0,Mathf.Cos(Time.time*31)*shake*14);
    }
}

public sealed partial class CampHub : MonoBehaviour
{
    public static CampHub Current {get;private set;}
    // Abilities are for the dungeon, and for a live bout in the training yard.
    public static bool Sparring=>Current && (Current.BoutActive || MonsterBrain.Living.Count>0);
    public static readonly Tribe[] Partners={Tribe.Scavenger,Tribe.Hound,Tribe.Brute};
    // World layout. The caravan and the spawn are at the origin; the old 10 m plane sits inside this.
    // The small camp (CampHubSmall.cs), or the wide one as it was when its models are missing.
    public static bool Small=>CoreSet.Has("CampGate");
    public static Vector3 Centre=>Small?new(.4f,0,1.5f):new(0,0,3);
    public static Vector3 Extent=>Small?new(7.6f,0,7.2f):new(14,0,12);
    public static Vector3 YardCentre=>Small?new(-2.6f,0,4.9f):new(-9.4f,0,9.8f);
    public static Vector3 Fire=>Small?new(-2,0,-2.2f):new(-1.6f,0,7.2f);
    public const float YieldAt=.45f,SparAbove=.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install(){SceneManager.sceneLoaded-=Place;SceneManager.sceneLoaded+=Place;}
    static void Place(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="CampScene" || Current)return;
        Current=new GameObject("Camp Hub").AddComponent<CampHub>();
        if(Small)Current.BuildSmall();else Current.Build();
    }

    public readonly List<CampStation> Stations=new();
    public CampDummy Dummy {get;private set;}
    public int Walls {get;private set;}
    public bool BoutActive=>pack.Count>0;
    // Phase X 24: the training grounds bring partners from the deep.
    public Tribe Next{get{var all=CampWorks.Partners(Partners);return all[round%all.Length];}}
    public string LastBout {get;private set;}="";
    public IReadOnlyList<MonsterBrain> Pack=>pack;
    readonly List<MonsterBrain> pack=new();
    readonly Dictionary<Health,int> stake=new();
    readonly Dictionary<Color,Material> paints=new();
    readonly List<Transform> labels=new();
    int round;
    float wonAt=-1,rollAt;
    Light flame;
    TextMesh roll;
    Transform flameModel,focusModel;

    // Art pass: modelled props from Resources/Camp/Models, laid out in the same local frame as the primitives
    // below. When a model is missing the primitives are built instead, so the camp always stands.
    readonly Dictionary<string,GameObject> models=new();
    Transform Prop(Transform parent,string name,Vector3 at=default,float yaw=0,Vector3? scale=null)
    {
        if(!models.TryGetValue(name,out var src))models[name]=src=Resources.Load<GameObject>("Camp/Models/"+name);
        if(!src)return null;
        var o=Instantiate(src,parent,false).transform;
        o.name=name;o.localPosition=at;o.localRotation=Quaternion.Euler(0,yaw,0);o.localScale=scale??Vector3.one;
        return o;
    }
    // A solid primitive kept for its collider when a model stands in for its looks.
    static void Hide(Transform part){if(part)part.GetComponent<Renderer>().enabled=false;}

    Material Paint(Color c)
    {
        if(paints.TryGetValue(c,out var m))return m;
        return paints[c]=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")){color=c};
    }
    Transform Part(Transform parent,string name,PrimitiveType type,Vector3 at,Vector3 size,Color tint,Vector3 euler=default,bool solid=false)
    {
        var p=GameObject.CreatePrimitive(type);
        p.name=name;
        if(!solid)DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent,false);
        p.transform.localPosition=at;p.transform.localScale=size;p.transform.localRotation=Quaternion.Euler(euler);
        p.GetComponent<Renderer>().sharedMaterial=Paint(tint);
        return p.transform;
    }
    TextMesh Label(Transform parent,string text,float height,float size=.05f)
    {
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(parent,false);label.transform.localPosition=Vector3.up*height;
        label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=size;label.color=new Color(.95f,.9f,.8f);label.fontStyle=FontStyle.Bold;
        labels.Add(label.transform);
        return label;
    }
    Transform Station(CampPost kind,string title,Vector3 at,float yaw,Vector3 box,float labelHeight)
    {
        var root=new GameObject(title,typeof(BoxCollider));
        root.transform.SetParent(transform,false);
        root.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        var c=root.GetComponent<BoxCollider>();c.size=box;c.center=Vector3.up*box.y*.5f;
        var s=root.AddComponent<CampStation>();s.kind=kind;s.title=title;
        Stations.Add(s);
        Label(root.transform,title,labelHeight);
        return root.transform;
    }
    void Barrier(string name,Vector3 centre,Vector3 size)
    {
        var w=new GameObject(name,typeof(BoxCollider));
        w.transform.SetParent(transform,false);w.transform.position=centre;
        w.GetComponent<BoxCollider>().size=size;
        Walls++;
    }

    static readonly Color Earth=new(.24f,.2f,.15f),Wood=new(.33f,.23f,.14f),Dark=new(.2f,.14f,.09f),Canvas=new(.63f,.57f,.45f),
        Stone=new(.42f,.42f,.4f),Brass=new(.78f,.6f,.26f),Iron=new(.5f,.51f,.55f),Straw=new(.74f,.63f,.36f),Parchment=new(.86f,.8f,.64f);

    void Build()
    {
        // Ground under and around the old platform, so nobody can walk off the edge of the camp.
        var ground=Part(transform,"Ground",PrimitiveType.Cube,Centre+Vector3.down*.26f,new(Extent.x*2,.5f,Extent.z*2),Earth,default,true);
        var soil=Resources.Load<Material>("Art/Materials/Ground");
        if(soil)ground.GetComponent<Renderer>().sharedMaterial=soil;
        // The old grey platform stays as the floor's collider; the soil is drawn just below it.
        if(GameObject.Find("Plane") is {} plane && plane.TryGetComponent<Renderer>(out var pr))pr.enabled=false;
        KistaApproach.Planks();
        // Palisade: four solid walls, dressed with logs.
        float x=Extent.x-.3f,z0=Centre.z-Extent.z+.3f,z1=Centre.z+Extent.z-.3f;
        Barrier("Palisade N",new(0,1.6f,z1),new(Extent.x*2,3.2f,.6f));
        Barrier("Palisade S",new(0,1.6f,z0),new(Extent.x*2,3.2f,.6f));
        Barrier("Palisade E",new(x,1.6f,Centre.z),new(.6f,3.2f,Extent.z*2));
        Barrier("Palisade W",new(-x,1.6f,Centre.z),new(.6f,3.2f,Extent.z*2));
        var logs=new GameObject("Palisade logs").transform;logs.SetParent(transform,false);
        void Log(float px,float pz,int i)
        {
            float h=2.6f+((i*37)%7)*.07f;
            Part(logs,"Log",PrimitiveType.Cylinder,new(px,h*.5f,pz),new(.52f,h*.5f,.52f),(i&1)==0?Wood:Dark);
        }
        // A wall of 3.3 m palisade stretches, rails facing into the camp.
        void Wall(Vector3 from,Vector3 to,float yaw)
        {
            int count=Mathf.CeilToInt(Vector3.Distance(from,to)/3.3f);
            float squeeze=Vector3.Distance(from,to)/count/3.3f;
            for(int i=0;i<count;i++)Prop(logs,"Palisade",Vector3.Lerp(from,to,(i+.5f)/count),yaw,new Vector3(squeeze,1,1));
        }
        if(Prop(logs,"Palisade",new(-x,0,z0)) is {} first)
        {
            DestroyImmediate(first.gameObject);
            Wall(new(-x,0,z0),new(x,0,z0),0);
            Wall(new(-x,0,z1),new(x,0,z1),180);
            Wall(new(x,0,z0+.55f),new(x,0,z1-.55f),-90);
            Wall(new(-x,0,z0+.55f),new(-x,0,z1-.55f),90);
        }
        else
        {
            int n=0;
            for(float px=-x;px<=x;px+=.55f){Log(px,z0,n++);Log(px,z1,n++);}
            for(float pz=z0+.55f;pz<z1;pz+=.55f){Log(-x,pz,n++);Log(x,pz,n++);}
        }

        // Campfire with seats.
        var fire=new GameObject("Campfire").transform;fire.SetParent(transform,false);fire.position=Fire;
        Kindle(fire);
        for(int i=0;i<3;i++)
        {
            var seat=Quaternion.Euler(0,-60+i*120,0);
            var bench=Part(fire,"Seat",PrimitiveType.Cylinder,seat*Vector3.forward*2.3f+Vector3.up*.22f,new(.44f,.9f,.44f),Wood,new(0,-60+i*120,90),true);
            if(Prop(fire,"LogSeat",seat*Vector3.forward*2.3f,-60+i*120))Hide(bench);
        }

        // Tents along the east wall.
        Tent(new(8.6f,0,10.2f),-120);Tent(new(10.4f,0,5.4f),-90);Tent(new(8.8f,0,.6f),-62);

        // Stations.
        var muster=Station(CampPost.Muster,"Muster Roll",new(-3.6f,0,2.8f),128,new(1.7f,2,.5f),2.3f);
        if(!Prop(muster,"MusterBoard")){
        Part(muster,"Post L",PrimitiveType.Cube,new(-.72f,1,0),new(.1f,2,.1f),Wood);
        Part(muster,"Post R",PrimitiveType.Cube,new(.72f,1,0),new(.1f,2,.1f),Wood);
        Part(muster,"Board",PrimitiveType.Cube,new(0,1.32f,0),new(1.5f,1.05f,.06f),Dark);
        for(int i=0;i<3;i++)
        {
            Part(muster,"Sheet",PrimitiveType.Cube,new(-.46f+i*.46f,1.36f,-.04f),new(.38f,.7f,.012f),Parchment,new(0,0,i==1?0:i==0?3:-4));
            Part(muster,"Sheet back",PrimitiveType.Cube,new(-.46f+i*.46f,1.36f,.04f),new(.38f,.7f,.012f),Parchment,new(0,0,i==1?0:i==0?-3:4));
        }
        Part(muster,"Sword mark",PrimitiveType.Cube,new(-.46f,1.4f,-.05f),new(.04f,.42f,.01f),Iron);
        Part(muster,"Staff mark",PrimitiveType.Cube,new(0,1.4f,-.05f),new(.03f,.46f,.01f),new(.35f,.55f,.95f));
        Part(muster,"Sun mark",PrimitiveType.Cylinder,new(.46f,1.42f,-.05f),new(.2f,.005f,.2f),Brass,new(90,0,0));
        }

        var chest=Station(CampPost.Quartermaster,"Quartermaster's Chest",new(-4.6f,0,-1.8f),70,new(2.2f,1.5f,.9f),2.05f);
        if(!Prop(chest,"Quartermaster")){
        Part(chest,"Chest",PrimitiveType.Cube,new(-.45f,.29f,0),new(1.1f,.58f,.62f),Wood);
        Part(chest,"Lid",PrimitiveType.Cube,new(-.45f,.74f,.22f),new(1.14f,.1f,.66f),Dark,new(-62,0,0));
        Part(chest,"Band L",PrimitiveType.Cube,new(-.8f,.29f,0),new(.06f,.6f,.64f),Brass);
        Part(chest,"Band R",PrimitiveType.Cube,new(-.1f,.29f,0),new(.06f,.6f,.64f),Brass);
        Part(chest,"Stand",PrimitiveType.Cube,new(.7f,.85f,0),new(.08f,1.7f,.08f),Wood);
        Part(chest,"Arm",PrimitiveType.Cube,new(.7f,1.35f,0),new(.7f,.07f,.07f),Wood);
        Part(chest,"Mail",PrimitiveType.Cube,new(.7f,1.02f,0),new(.52f,.62f,.14f),Iron);
        Part(chest,"Helm",PrimitiveType.Sphere,new(.7f,1.82f,0),new(.3f,.32f,.32f),Iron);
        Part(chest,"Shield",PrimitiveType.Cylinder,new(.7f,.42f,-.2f),new(.56f,.025f,.56f),new(.45f,.3f,.18f),new(78,0,0));
        }

        var tome=Station(CampPost.Tome,"Campaign Tome",new(4.9f,0,.9f),-100,new(1.2f,1.6f,1),2.05f);
        Transform focus;
        if(Prop(tome,"Lectern") && (focusModel=focus=Prop(tome,"Focus",new(0,1.5f,.1f))))
            focus.GetComponentInChildren<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        else
        {
            Part(tome,"Plinth",PrimitiveType.Cube,new(0,.45f,0),new(.6f,.9f,.6f),Stone);
            Part(tome,"Cap",PrimitiveType.Cube,new(0,.94f,0),new(.84f,.08f,.7f),Stone,new(-14,0,0));
            Part(tome,"Book",PrimitiveType.Cube,new(0,1.02f,0),new(.68f,.06f,.46f),new(.16f,.26f,.5f),new(-14,0,0));
            Part(tome,"Pages",PrimitiveType.Cube,new(0,1.055f,.005f),new(.62f,.02f,.4f),Parchment,new(-14,0,0));
            focus=Part(tome,"Focus",PrimitiveType.Sphere,new(0,1.5f,.1f),Vector3.one*.15f,new(.45f,.75f,1));
        }
        var blue=focus.gameObject.AddComponent<Light>();
        blue.type=LightType.Point;blue.color=new Color(.45f,.7f,1);blue.range=2.6f;blue.intensity=1.1f;blue.shadows=LightShadows.None;

        var bell=Station(CampPost.Bell,"Muster Bell",new(-1.1f,0,-2.7f),90,new(1.9f,2.6f,.6f),3);
        if(!Prop(bell,"MusterBell")){
        Part(bell,"Post",PrimitiveType.Cube,new(-.6f,1.3f,0),new(.14f,2.6f,.14f),Wood);
        Part(bell,"Arm",PrimitiveType.Cube,new(-.3f,2.5f,0),new(.8f,.1f,.1f),Wood);
        Part(bell,"Bell",PrimitiveType.Sphere,new(-.05f,2.2f,0),new(.36f,.42f,.36f),Brass);
        Part(bell,"Rim",PrimitiveType.Cylinder,new(-.05f,2.03f,0),new(.44f,.04f,.44f),Brass);
        Part(bell,"Rope",PrimitiveType.Cube,new(-.05f,1.5f,0),new(.025f,.9f,.025f),Parchment);
        Part(bell,"Roll board",PrimitiveType.Cube,new(.45f,1.3f,0),new(.95f,1.1f,.06f),Dark);
        Part(bell,"Roll post",PrimitiveType.Cube,new(.45f,.4f,0),new(.1f,.8f,.1f),Wood);
        }
        roll=Label(bell,"",1.32f,.022f);
        roll.transform.localPosition=new(.45f,1.32f,0);roll.color=Parchment;roll.fontStyle=FontStyle.Normal;
        labels.Remove(roll.transform);
        rollBoard=bell;

        // Training yard in the north-west corner: a rail fence with a gate on its east side.
        var yard=new GameObject("Training Yard").transform;yard.SetParent(transform,false);
        float fx=-5.4f,fz=5.4f,gate0=8.6f,gate1=11;
        Rail(yard,new(-x+.3f,0,fz),new(fx,0,fz));
        Rail(yard,new(fx,0,fz),new(fx,0,gate0));
        Rail(yard,new(fx,0,gate1),new(fx,0,z1-.3f));
        var spar=Station(CampPost.Sparring,"Sparring Bell",new(fx+.5f,0,gate1+.5f),90,new(.7f,2,.7f),2.35f);
        if(!Prop(spar,"SparBell"))
        {
            Part(spar,"Post",PrimitiveType.Cube,new(0,.95f,0),new(.12f,1.9f,.12f),Wood);
            Part(spar,"Arm",PrimitiveType.Cube,new(0,1.84f,-.2f),new(.1f,.08f,.5f),Wood);
            Part(spar,"Bell",PrimitiveType.Sphere,new(0,1.58f,-.38f),new(.26f,.3f,.26f),Iron);
        }
        Label(yard,"Training Yard",0).transform.position=new Vector3(fx,2.9f,(gate0+gate1)*.5f);

        PutDummy(yard,new(-11.6f,0,12.4f));

        // Walkable ground for sparring partners.
        Walkable();
    }
    void Kindle(Transform fire)
    {
        Transform ember;
        if(Prop(fire,"Campfire") && (flameModel=Prop(fire,"Flame")))
        {
            ember=new GameObject("Flame").transform;ember.SetParent(fire,false);ember.localPosition=Vector3.up*.42f;
            foreach(var r in flameModel.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // A burning fire in place of the still cone, which stays as the fallback.
            if(FxFire.Kindle(fire,Vector3.up*.16f,new Color(1,.46f,.13f),1.5f))foreach(var r in flameModel.GetComponentsInChildren<Renderer>())r.enabled=false;
        }
        else
        {
            for(int i=0;i<9;i++)
            {
                var a=Quaternion.Euler(0,i*40,0)*Vector3.forward*.85f;
                Part(fire,"Stone",PrimitiveType.Sphere,a+Vector3.up*.1f,new(.42f,.3f,.36f),Stone,new(0,i*53,0));
            }
            for(int i=0;i<3;i++)Part(fire,"Brand",PrimitiveType.Cylinder,Vector3.up*.2f,new(.14f,.55f,.14f),Dark,new(74,i*60,0));
            ember=Part(fire,"Flame",PrimitiveType.Sphere,Vector3.up*.42f,new(.42f,.6f,.42f),new(1,.55f,.16f));
            var glow=new Material(ember.GetComponent<Renderer>().sharedMaterial);
            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.45f,.1f)*3);
            ember.GetComponent<Renderer>().sharedMaterial=glow;
        }
        flame=ember.gameObject.AddComponent<Light>();
        flame.type=LightType.Point;flame.color=new Color(1,.62f,.3f);flame.range=13;flame.intensity=2.4f;flame.shadows=LightShadows.None;
    }
    void PutDummy(Transform yard,Vector3 at)
    {
        var post=new GameObject("Striking Dummy",typeof(CapsuleCollider),typeof(Health));
        post.transform.SetParent(yard,false);post.transform.position=at;
        var cap=post.GetComponent<CapsuleCollider>();cap.height=1.9f;cap.radius=.34f;cap.center=Vector3.up*.95f;
        var hp=post.GetComponent<Health>();hp.maxHealth=100000;
        var sway=new GameObject("Sway").transform;sway.SetParent(post.transform,false);
        if(!Prop(post.transform,"DummyFoot") || !Prop(sway,"DummyBody"))
        {
            Part(post.transform,"Foot",PrimitiveType.Cylinder,Vector3.up*.04f,new(.9f,.04f,.9f),Dark);
            Part(sway,"Pole",PrimitiveType.Cylinder,Vector3.up*.7f,new(.12f,.7f,.12f),Wood);
            Part(sway,"Body",PrimitiveType.Capsule,Vector3.up*1.15f,new(.58f,.42f,.46f),Straw);
            Part(sway,"Arms",PrimitiveType.Cylinder,Vector3.up*1.36f,new(.1f,.62f,.1f),Wood,new(0,0,90));
            Part(sway,"Head",PrimitiveType.Sphere,Vector3.up*1.78f,Vector3.one*.32f,Straw);
            Part(sway,"Band",PrimitiveType.Cylinder,Vector3.up*1.12f,new(.6f,.02f,.48f),new(.7f,.16f,.12f));
        }
        var tally=Label(post.transform,"Striking Dummy\nstrike it to see the damage",2.35f,.035f);
        Dummy=post.AddComponent<CampDummy>();Dummy.Bind(tally,sway);
    }
    void Walkable()
    {
        var surface=gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.All;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
    }
    Transform rollBoard;
    void Tent(Vector3 at,float yaw)
    {
        var t=new GameObject("Tent",typeof(BoxCollider)).transform;
        t.SetParent(transform,false);t.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        var box=t.GetComponent<BoxCollider>();box.size=new(2.5f,1.7f,2.8f);box.center=Vector3.up*.85f;
        if(Prop(t,"Tent"))return;
        Part(t,"Cloth L",PrimitiveType.Cube,new(-.62f,.88f,0),new(.05f,2.15f,2.8f),Canvas,new(0,0,-35));
        Part(t,"Cloth R",PrimitiveType.Cube,new(.62f,.88f,0),new(.05f,2.15f,2.8f),Canvas,new(0,0,35));
        Part(t,"Ridge",PrimitiveType.Cylinder,new(0,1.76f,0),new(.07f,1.5f,.07f),Wood,new(90,0,0));
        Part(t,"Pole F",PrimitiveType.Cylinder,new(0,.88f,1.4f),new(.07f,.88f,.07f),Wood);
        Part(t,"Pole B",PrimitiveType.Cylinder,new(0,.88f,-1.4f),new(.07f,.88f,.07f),Wood);
        Part(t,"Bedroll",PrimitiveType.Cylinder,new(0,.12f,-.2f),new(.24f,.8f,.24f),new(.4f,.2f,.16f),new(90,0,0));
    }
    void Rail(Transform parent,Vector3 from,Vector3 to)
    {
        var span=to-from;float length=span.magnitude;
        var r=new GameObject("Rail",typeof(BoxCollider)).transform;
        r.SetParent(parent,false);r.SetPositionAndRotation((from+to)*.5f,Quaternion.LookRotation(span));
        r.GetComponent<BoxCollider>().size=new(.2f,2.4f,length);r.GetComponent<BoxCollider>().center=Vector3.up*1.2f;
        if(Prop(r,"FenceRail",Vector3.up*1.02f,0,new(1,1,length)))
        {
            Prop(r,"FenceRail",Vector3.up*.5f,0,new(1,1,length));
            for(float d=0;d<=length+.01f;d+=Mathf.Max(1,length/Mathf.Round(length/1.7f)))
                Prop(r,"FencePost",new(0,0,d-length*.5f));
            return;
        }
        Part(r,"Bar high",PrimitiveType.Cube,Vector3.up*1.02f,new(.08f,.1f,length),Wood);
        Part(r,"Bar low",PrimitiveType.Cube,Vector3.up*.5f,new(.08f,.1f,length),Wood);
        for(float d=0;d<=length+.01f;d+=Mathf.Max(1,length/Mathf.Round(length/1.7f)))
            Part(r,"Post",PrimitiveType.Cube,new(0,.6f,d-length*.5f),new(.14f,1.2f,.14f),Dark);
    }

    // ---- Muster: ready up, or for a lone player go straight to the map.
    public bool Muster()
    {
        if(!DungeonParty.InParty){if(!ExpeditionTable.Current)return false;ExpeditionTable.Current.Open();return ExpeditionTable.Reading;}
        bool ready=DungeonParty.ToggleReady();
        RunManager.Instance?.PostNotice(ready?"Ready. The host departs from the map table or the caravan.":"Readiness withdrawn.");
        AudioCuePlayer.Play("Toll",(Small?new Vector3(-6.2f,1.8f,-.9f):transform.position+new Vector3(-1.1f,2.2f,-2.7f)),Bus.World,.5f);
        return true;
    }

    // ---- Sparring. Bouts are the host's; a guest's bell asks the host.
    IEnumerable<Health> Fighters()=>FindObjectsByType<CombatController>(FindObjectsSortMode.None).Select(c=>c.GetComponent<Health>()).Where(h=>h);
    public bool RequestBout()
    {
        if(DungeonParty.Guest)return DungeonParty.Order("train");
        return Ring();
    }
    public bool Ring()
    {
        if(DungeonParty.Guest)return false;
        if(BoutActive){EndBout("Bout ended.");return true;}
        if(Fighters().Any(h=>h.IsDead || h.HealthPercent<SparAbove)){Say("Too hurt to spar: rest first.");return false;}
        var def=Resources.Load<MonsterDefinition>("Hunt/"+Next)??Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/"+Next);
        if(!def || !def.prefab)return false;
        var spot=YardCentre;
        if(NavMesh.SamplePosition(spot,out var hit,3,NavMesh.AllAreas))spot=hit.position;
        var partner=Instantiate(def.prefab,spot,Quaternion.Euler(0,90,0),transform).GetComponent<MonsterBrain>();
        if(!partner)return false;
        partner.name="Sparring "+Next;
        // Nothing to harvest from a sparring partner.
        partner.GetComponent<Carvable>().Barren=true;
        pack.Add(partner);
        stake.Clear();
        foreach(var h in Fighters())stake[h]=h.CurrentHealth;
        wonAt=-1;
        Say($"A {Next} answers the bell. Wounds from sparring do not last; you yield at {YieldAt:P0} health.");
        AudioCuePlayer.Play("Toll",YardCentre+Vector3.up*2,Bus.World,.45f);
        round++;
        return true;
    }
    void Say(string text){LastBout=text;RunManager.Instance?.PostNotice(text);}
    void EndBout(string why)
    {
        foreach(var m in pack)if(m)Destroy(m.gameObject);
        pack.Clear();wonAt=-1;
        // Sparring costs nothing: everyone is as they were when the bell rang.
        foreach(var (h,was) in stake)
        {
            if(!h)continue;
            if(h.IsDead)h.Revive(.01f);
            if(h.CurrentHealth<was)h.HealToAtLeastPercent(was/(float)Mathf.Max(1,h.maxHealth));
        }
        stake.Clear();
        Say(why);
    }
    void Update()
    {
        var cam=Camera.main;
        if(cam)foreach(var l in labels)if(l)l.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(l.position-cam.transform.position,Vector3.up).normalized+Vector3.forward*.0001f);
        if(cam && roll && rollBoard)
        {
            // The roll is written on whichever face of its board the viewer stands at.
            bool front=rollBoard.InverseTransformPoint(cam.transform.position).z<0;
            roll.transform.localPosition=new Vector3(.45f,1.32f,front?-.04f:.04f);
            roll.transform.localRotation=Quaternion.Euler(0,front?0:180,0);
        }
        if(flame)flame.intensity=2.2f+Mathf.PerlinNoise(Time.time*3.1f,0)*.7f;
        if(flameModel)
        {
            float lick=Mathf.PerlinNoise(Time.time*4.3f,.5f);
            flameModel.localScale=new Vector3(1+(.5f-lick)*.12f,.85f+lick*.3f,1+(lick-.5f)*.1f);
            flameModel.localRotation=Quaternion.Euler(0,Time.time*40,0);
        }
        if(focusModel)
        {
            focusModel.localRotation=Quaternion.Euler(0,Time.time*35,0);
            focusModel.localPosition=new Vector3(0,1.5f+Mathf.Sin(Time.time*1.6f)*.03f,.1f);
        }
        if(Time.time>=rollAt && roll)
        {
            rollAt=Time.time+.5f;
            roll.text="EXPEDITION ROLL\n\n"+DungeonParty.RosterText+"\n\n"+DestinationDefinition.Active?.title;
        }
        Watch();
        if(DungeonParty.Guest || !BoutActive)return;
        if(stake.Any(s=>s.Key && (s.Key.IsDead || s.Key.HealthPercent<=YieldAt))){EndBout("You yield. The bout is over and your wounds are tended.");return;}
        if(pack.All(m=>!m || m.Life.IsDead))
        {
            if(wonAt<0)wonAt=Time.time+2.2f;
            else if(Time.time>=wonAt)EndBout("Bout won. Ring the bell for the next partner.");
        }
    }
    void OnDestroy(){if(Current==this)Current=null;}
}

public sealed partial class DungeonParty
{
    public static string RewardNotice {get;private set;}="";
    static float rewardUntil;
    // The party sees the character's name. Typing another in the party panel still works for this session.
    internal static void TakeName(){if(live && CharacterSkills.Named)live.display=CharacterSkills.Name;}
    public static string DisplayName=>live?live.display:CharacterSkills.Name;
    public static bool InParty=>live && (Host || Guest);
    public static bool ToggleReady()
    {
        if(!InParty || live.scene!=Camp)return false;
        live.ready=!live.ready;
        return live.ready;
    }
    public static string RosterText=>!live?"":Host?live.Members():Guest?live.roster:Clean(live.display)+"   /   solo";
}
