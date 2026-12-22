using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-006: the guild was its stations standing on a grey plane under an open grey sky. This raises a stone hall
// round them from Kista's own kit (flagstone floor, walls, piers, a vaulted ceiling, fire cups), lit warm from
// inside, with the guildmaster's seat and two saints at the far end, a map table and bunks along the sides, and
// a great door behind the caravan bay. Nothing the stations do changes: they keep their places.
public sealed class GuildHall:MonoBehaviour
{
    // The hall's inside, in the scene's coordinates: it holds every station, the turn-in tray and the caravan.
    public const float West=-13,East=15,South=-10,North=18,Height=7;
    const float Module=4;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded+=(s,_)=>{if(s.name=="GuildScene")Raise();};
        if(SceneManager.GetActiveScene().name=="GuildScene")Raise();
    }

    public static GuildHall Live {get;private set;}

    static void Raise()
    {
        if(Live)return;
        if(!Small && !Resources.Load<GameObject>("Kista/Court"))return;
        Live=new GameObject("Guild Hall").AddComponent<GuildHall>();
        if(Small)Live.BuildSmall();else Live.Build();
    }

    Transform group;
    static Material flame;
    GameObject Piece(string key,Vector3 at,float yaw=0,float x=1,float y=1,float z=1)
    {
        var p=Resources.Load<GameObject>("Kista/"+key);
        if(!p)return null;
        var o=Instantiate(p,group,false);
        o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);o.transform.localScale=new Vector3(x,y,z);
        return o;
    }
    void Solid(Vector3 at,Vector3 size,float yaw=0)
    {
        var o=new GameObject("Hall wall",typeof(BoxCollider));
        o.transform.SetParent(group,false);o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        o.GetComponent<BoxCollider>().size=size;
    }
    void Lamp(Vector3 at,float range,float intensity)
    {
        var o=new GameObject("Hall light");o.transform.SetParent(group,false);o.transform.localPosition=at;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.range=range;l.intensity=intensity;
        l.color=new Color(1,.78f,.55f);
    }
    void Fire(Vector3 at)
    {
        Piece("FireCup",at);
        Solid(at+Vector3.up*.7f,new Vector3(.9f,1.4f,.9f));
        var o=new GameObject("Hall fire");o.transform.SetParent(group,false);o.transform.localPosition=at+Vector3.up*1.6f;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.range=11;l.intensity=7.5f;l.color=new Color(1,.62f,.3f);l.shadowNearPlane=.55f;   // as strong as a fire below, so that whoever stands by it throws a shadow
        // Flames as Kista's fires make them: small stretched spheres that rise and shrink, in a glowing unlit material.
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.66f;main.startSpeed=1.43f;main.maxParticles=40;
        main.startSize3D=true;main.startSizeX=.27f;main.startSizeY=.54f;main.startSizeZ=.25f;
        main.startRotation=new ParticleSystem.MinMaxCurve(-.4f,.4f);
        var emission=ps.emission;emission.rateOverTime=34;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=10;shape.radius=.2f;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        o.transform.localRotation=Quaternion.Euler(-90,0,0);
        var r=o.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        // In the lit hall the fire's 2.4x lift over its pale lamp colour burned to white eggs (zone review):
        // a deeper colour and a gentler lift, as the title's braziers.
        bool made=flame;
        flame=KistaWorld.Heat(ps,new Color(1,.46f,.13f),flame);
        if(!made && flame.HasProperty("_BaseColor"))flame.SetColor("_BaseColor",Color.white*1.9f);
        r.sharedMaterial=flame;
        ps.Play();
    }

    // Three stops, December 22, 2026: the guild is one shop room, 12 by 10 metres, with the counter ahead, the Smith on the
    // left and the Mystic on the right, and the wagon outside the door. Positions: Art/CorePass/LAYOUT.json, "guild".
    // The turn-in floor against the layout's 3.2 by 2.3 m: a full wagon's haul rolled off it (GuildPlaceCheck), so it is 3.84 by 2.76.
    const float Floor=1.2f;
    public static readonly Vector3 PlayerStart=new(-.5f,0,.6f);
    public static bool Small=>CoreSet.Has("GuildShop");
    public QuotaChest Chest {get;private set;}
    // The room's inside, for the light: a roof is over you here.
    public static bool Indoors(Vector3 at)=>Live && Live.small && at.x>-6.6f && at.x<5.6f && at.z>-1 && at.z<9.2f;
    bool small;
    readonly List<HubStop> stops=new();
    void BuildSmall()
    {
        group=transform;small=true;
        if(GameObject.Find("Plane") is {} plane && plane.TryGetComponent<Renderer>(out var pr))pr.enabled=false;
        KistaApproach.Planks();
        // The ground outside, in the camp's own soil. The old plane is still what is stood on.
        var soil=Resources.Load<Material>("Art/Materials/Ground");
        var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ColliderStrip.Strip(ground);
        ground.name="Guild ground";ground.transform.SetParent(group,false);
        ground.transform.localPosition=new Vector3(-.5f,-.262f,1);ground.transform.localScale=new Vector3(30,.5f,30);
        if(soil)ground.GetComponent<Renderer>().sharedMaterial=soil;
        CoreSet.Place("GuildShop",group,new Vector3(-.5f,0,4.1f));
        // Four walls with the door's gap in the south one, and the lintel over it.
        const float w=-6.5f,e=5.5f,s=-.9f,n=9.1f,h=3.6f;
        Solid(new Vector3(w-.15f,h/2,(s+n)/2),new Vector3(.3f,h,n-s+.6f));
        Solid(new Vector3(e+.15f,h/2,(s+n)/2),new Vector3(.3f,h,n-s+.6f));
        Solid(new Vector3((w+e)/2,h/2,n+.15f),new Vector3(e-w+.6f,h,.3f));
        Solid(new Vector3((w-.3f-2)/2,h/2,s-.15f),new Vector3(-2-(w-.3f),h,.3f));
        Solid(new Vector3((1+e+.3f)/2,h/2,s-.15f),new Vector3(e+.3f-1,h,.3f));
        Solid(new Vector3(-.5f,(2.7f+h)/2,s-.15f),new Vector3(3,h-2.7f,.3f));

        // The wagon outside comes as a whole: its cargo is saved relative to its zone.
        var caravan=GameObject.Find("GuildCaravan");
        if(caravan){caravan.transform.position+=new Vector3(-8.58f,0,.369f);Physics.SyncTransforms();}
        CaravanDressing.Dress();
        foreach(var b in FindObjectsByType<TravelButton>(FindObjectsSortMode.None))
        {
            CoreSet.Unseen(b);
            var at=b.transform.position;at.y=CaravanDressing.Live?CaravanDressing.Live.transform.position.y+CaravanDressing.Deck:0;
            var post=CoreSet.Place("TravelPost",group,at);
            if(!post && b.TryGetComponent<Renderer>(out var old))old.enabled=true;
        }
        Yard();

        // The turn-in floor, and the counter it faces.
        var zone=FindAnyObjectByType<SellZone>();
        if(zone)
        {
            zone.transform.position=new Vector3(-.5f,0,4.1f);zone.transform.localScale=new Vector3(3.2f*Floor,.055622f,2.3f*Floor);
            CoreSet.Unseen(zone);
            CoreSet.Place("TurnInFloor",group,new Vector3(-.5f,0,4.1f),0,new Vector3(Floor,1,Floor));
            // Its boards stand 56 mm proud: two flat boxes carry what is laid on them.
            CoreSet.Box(group,"Turn-in floor",new Vector3(-.5f,.028f,4.1f),new Vector3(2.9f*Floor,.056f,1.1f*Floor));
            CoreSet.Box(group,"Turn-in floor",new Vector3(-.5f,.028f,4.1f),new Vector3(1.9f*Floor,.056f,2*Floor));
        }
        var desk=FindAnyObjectByType<SellButton>();
        if(desk)
        {
            desk.transform.position=new Vector3(-1.22f,1.06f,7.2f);CoreSet.Unseen(desk);
            // Its face a finger's width before the counter's, so a click there is the desk's.
            var size=desk.transform.localScale;size.z=.64f;desk.transform.localScale=size;
        }
        var counter=Set(StopKind.Counter,"GuildCounter",new Vector3(-1.3f,0,7.35f),0,new Vector3(0,.53f,0),new Vector3(3.66f,1.06f,.88f),new Vector3(0,1.25f,.3f));
        Figure(counter,"FigureGuildmaster",new Vector3(-1.3f,0,8.3f),0);
        var smith=Set(StopKind.Smith,"SmithSet",new Vector3(-5.3f,0,4),-90,new Vector3(-.12f,.6f,-.22f),new Vector3(.8f,1.2f,.6f),new Vector3(0,1.1f,0));
        CoreSet.Box(smith.transform,"Hearth",new Vector3(-1.35f,.41f,.25f),new Vector3(1.2f,.82f,1.2f));
        CoreSet.Box(smith.transform,"Chimney",new Vector3(-1.35f,2.05f,.6f),new Vector3(1.1f,2.4f,.5f));
        CoreSet.Box(smith.transform,"Bench",new Vector3(1.35f,.45f,-.35f),new Vector3(1.28f,.9f,.72f));
        CoreSet.Box(smith.transform,"Barrel",new Vector3(.42f,.31f,-.55f),new Vector3(.42f,.62f,.42f));
        Figure(smith,"FigureSmith",new Vector3(-5.65f,0,4.35f),-90,smith.transform.TransformPoint(new Vector3(-.12f,1,-.3f)));
        CoreSet.Glow(smith.transform,"Hearth glow",new Vector3(-1.35f,1.15f,0),new Color(1,.46f,.16f),4.6f,2.4f,.5f);
        var mystic=Set(StopKind.Mystic,"MysticSet",new Vector3(4.5f,0,4),90,new Vector3(0,.4f,-.35f),new Vector3(1.12f,.8f,1.12f),new Vector3(0,1.1f,0));
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})CoreSet.Box(mystic.transform,"Post",new Vector3(sx*1.9f,1.35f,sz*.75f),new Vector3(.12f,2.7f,.12f));
        Figure(mystic,"FigureMystic",new Vector3(4.8f,0,4),90);
        CoreSet.Glow(mystic.transform,"Crystal glow",new Vector3(0,1.12f,-.45f),new Color(.6f,.76f,1),2.8f,1.3f);

        // The contract, as a chest that fills.
        var chest=CoreSet.Place("QuotaChest",group,new Vector3(2.6f,0,8.2f));
        if(chest)
        {
            Chest=chest.gameObject.AddComponent<QuotaChest>();
            Chest.coins=CoreSet.Place("QuotaCoins",chest,new Vector3(0,.14f,0));
            Chest.marker=CoreSet.Place("QuotaMarker",chest,new Vector3(1.12f,QuotaChest.Low,0));
            CoreSet.Box(chest,"Chest",new Vector3(0,.45f,0),new Vector3(1.76f,.9f,1.12f));
            CoreSet.Box(chest,"Measure",new Vector3(1.12f,1.15f,.1f),new Vector3(.16f,2.3f,.16f));
        }
        // A warning by the door. It is never used here.
        if(CoreSet.Place("Guillotine",group,new Vector3(4.7f,0,-2.7f),-25))
        {
            CoreSet.Place("GuillotineBlade",group,new Vector3(4.7f,2.95f,-2.7f),-25);
            CoreSet.Box(group,"Guillotine",new Vector3(4.7f,.5f,-2.7f),new Vector3(1.2f,1,2.3f),-25);
        }
        foreach(var at in new[]{new Vector3(-.5f,3.38f,1.7f),new Vector3(-3.6f,3.38f,6),new Vector3(2.6f,3.38f,6)})
        {
            CoreSet.Place("ShopLamp",group,at);
            CoreSet.Glow(group,"Shop lamp",at+Vector3.down*.7f,new Color(1,.74f,.46f),7,2.6f);
        }
        Welcome();
    }
    // Where everyone stands on arriving. Others of the party stand beside this one, to its right (DungeonParty).
    static void Welcome()
    {
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
        {
            if(p.TryGetComponent<NetworkTraveller>(out _))continue;
            p.TryGetComponent<CharacterController>(out var body);
            if(body)body.enabled=false;
            p.transform.SetPositionAndRotation(new Vector3(PlayerStart.x,p.transform.position.y,PlayerStart.z),Quaternion.identity);
            if(body)body.enabled=true;
        }
        Physics.SyncTransforms();
    }
    void Yard()
    {
        const float w=-7.5f,e=6.5f,s=-6.6f,n=-1.15f;
        CoreSet.Fence(group,new Vector3(w,0,s),new Vector3(e,0,s),0,4);
        CoreSet.Fence(group,new Vector3(w,0,s-.05f),new Vector3(w,0,n),90,2);
        CoreSet.Fence(group,new Vector3(e,0,s-.05f),new Vector3(e,0,n),-90,2);
        Solid(new Vector3((w+e)/2,1.6f,s-.1f),new Vector3(e-w+.6f,3.2f,.5f));
        Solid(new Vector3(w-.1f,1.6f,(s+n)/2),new Vector3(.5f,3.2f,n-s+.4f));
        Solid(new Vector3(e+.1f,1.6f,(s+n)/2),new Vector3(.5f,3.2f,n-s+.4f));
        // From the fence's ends to the shop's corners.
        Solid(new Vector3(w+.35f,1.6f,n),new Vector3(1,3.2f,.3f));
        Solid(new Vector3(e-.35f,1.6f,n),new Vector3(1,3.2f,.3f));
    }
    HubStop Set(StopKind kind,string model,Vector3 at,float yaw,Vector3 centre,Vector3 size,Vector3 looked)
    {
        var o=new GameObject("Stop "+kind,typeof(BoxCollider));
        o.transform.SetParent(group,false);o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var box=o.GetComponent<BoxCollider>();box.center=centre;box.size=size;
        CoreSet.Place(model,o.transform);
        var f=new GameObject("Looked at").transform;f.SetParent(o.transform,false);f.localPosition=looked;
        var stop=o.AddComponent<HubStop>();stop.kind=kind;stop.focus=f;
        stops.Add(stop);
        return stop;
    }
    // A figure belongs to its stop: looking at it is looking at the stop.
    void Figure(HubStop stop,string model,Vector3 at,float yaw,Vector3? anvil=null)
    {
        var o=CoreSet.Place(model,group,at,yaw);
        if(!o)return;
        o.SetParent(stop.transform,true);
        var life=o.gameObject.AddComponent<CoreFigure>();
        if(anvil.HasValue){life.strikes=true;life.anvil=anvil.Value;}
        var body=new GameObject("Figure",typeof(CapsuleCollider));body.transform.SetParent(stop.transform,false);body.transform.position=group.TransformPoint(at);
        var c=body.GetComponent<CapsuleCollider>();c.radius=.24f;c.height=1.75f;c.center=Vector3.up*.88f;
    }
    // The old stations are built when the scene has loaded; each becomes a service of the stop that offers it now.
    void Start()
    {
        if(!small)return;
        GuildUpgradeStationDirector.Ensure();SkillMerchantStation.Ensure();ArmourerStation.Ensure();
        ContractBoard.Ensure();ForgeAnvil.Ensure();Workbench.Ensure();
        HubStop At(StopKind k)=>stops.Find(s=>s.kind==k);
        foreach(var d in FindObjectsByType<GuildUpgradeStation>(FindObjectsSortMode.None))
            At(d.StationId==RunManager.Smith?StopKind.Smith:d.StationId=="surgeon"?StopKind.Mystic:StopKind.Counter).Adopt(d);
        At(StopKind.Counter).Adopt(FindAnyObjectByType<ContractBoard>());
        At(StopKind.Smith).Adopt(FindAnyObjectByType<ArmourerStation>());
        At(StopKind.Smith).Adopt(FindAnyObjectByType<ForgeAnvil>());
        At(StopKind.Smith).Adopt(FindAnyObjectByType<Workbench>());
        At(StopKind.Mystic).Adopt(FindAnyObjectByType<SkillMerchantStation>());
        // The last day, and the guild is still owed: the rope outside creaks, once.
        var run=RunManager.Instance;
        if(run && !DungeonParty.Guest && run.currentDay>=run.maxDays && run.GetRemainingQuotaValue()>0)Invoke(nameof(Creak),2.4f);
    }
    void Creak()=>AudioCuePlayer.Play("GoHeadsmanCreak",new Vector3(4.7f,2.6f,-2.7f),Bus.World,.34f);

    // The hall as it was before, for a build without the shop model.
    void Build()
    {
        group=transform;
        // The old ground plane stays as the floor's collider; the flagstones are drawn over it.
        var plane=GameObject.Find("Plane");
        if(plane && plane.TryGetComponent<Renderer>(out var pr))pr.enabled=false;
        KistaApproach.Planks();
        float width=East-West,depth=North-South;
        int nx=Mathf.RoundToInt(width/Module),nz=Mathf.RoundToInt(depth/Module);
        for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
                Piece("Flags",new Vector3(West+Module*(i+.5f),.005f,South+Module*(j+.5f)));
        // Ceiling: the vault's stones, seen from below.
        for(int i=0;i<nx;i++)
            for(int j=0;j<nz;j++)
                Piece("Crypt",new Vector3(West+Module*(i+.5f),Height+.25f,South+Module*(j+.5f)));
        float rise=Height/5f;
        // Four walls. The north wall's middle bay holds the guildmaster's seat; the south wall's bay behind the
        // caravan is the great door the caravan leaves by.
        for(int i=0;i<nx;i++)
        {
            float x=West+Module*(i+.5f);
            Piece("Court",new Vector3(x,0,North+.42f),0,1,rise);
            if(Mathf.Abs(x-8)<Module*.5f)Piece("Seal",new Vector3(x,0,South-.3f),180,1,rise*5/5.5f);
            else Piece("Court",new Vector3(x,0,South-.42f),180,1,rise);
        }
        for(int j=0;j<nz;j++)
        {
            float z=South+Module*(j+.5f);
            Piece("Court",new Vector3(West-.42f,0,z),-90,1,rise);
            Piece("Court",new Vector3(East+.42f,0,z),90,1,rise);
        }
        // Piers at every module joint along the walls, and at the corners.
        for(int i=0;i<=nx;i++)
        {
            float x=West+Module*i;
            Piece("Pier",new Vector3(x,0,North-.2f),0,.6f,Height/6,.6f);
            Piece("Pier",new Vector3(x,0,South+.2f),0,.6f,Height/6,.6f);
        }
        for(int j=1;j<nz;j++)
        {
            float z=South+Module*j;
            Piece("Pier",new Vector3(West+.2f,0,z),0,.6f,Height/6,.6f);
            Piece("Pier",new Vector3(East-.2f,0,z),0,.6f,Height/6,.6f);
        }
        Solid(new Vector3((West+East)/2,Height/2,North+.6f),new Vector3(width+2,Height,1.2f));
        Solid(new Vector3((West+East)/2,Height/2,South-.6f),new Vector3(width+2,Height,1.2f));
        Solid(new Vector3(West-.6f,Height/2,(North+South)/2),new Vector3(1.2f,Height,depth+2));
        Solid(new Vector3(East+.6f,Height/2,(North+South)/2),new Vector3(1.2f,Height,depth+2));
        // The far end: the guildmaster's seat between two saints, with fires before them.
        Piece("Seat",new Vector3(1,0,North-1.4f),180,.7f,.7f,.7f);
        Solid(new Vector3(1,1.2f,North-1.4f),new Vector3(1.6f,2.4f,1.4f));
        foreach(int s in new[]{-1,1})
        {
            Piece("Saint",new Vector3(1+s*5,0,North-1.2f),180,.9f,1.1f,.9f);
            Solid(new Vector3(1+s*5,1.5f,North-1.2f),new Vector3(1.6f,3,1.6f));
            Fire(new Vector3(1+s*2.6f,0,North-3.4f));
        }
        // Along the sides: the map table where expeditions are planned, bunks for those back late.
        Piece("MapTable",new Vector3(West+2.4f,0,12),90);
        Solid(new Vector3(West+2.4f,.6f,12),new Vector3(1.2f,1.2f,2));
        for(int k=0;k<3;k++)
        {
            Piece("Bunks",new Vector3(East-1.1f,0,6+k*3.2f),-90);
            Solid(new Vector3(East-1.1f,1.1f,6+k*3.2f),new Vector3(1.1f,2.3f,2.3f));
        }
        Fire(new Vector3(West+1.4f,0,-6));
        Fire(new Vector3(East-1.4f,0,-1));
        // Light from inside: warm lamps under the vault, so the hall is lit wherever the sun is.
        for(int i=0;i<3;i++)
            for(int j=0;j<3;j++)
                Lamp(new Vector3(Mathf.Lerp(West+5,East-5,i/2f),Height-1.2f,Mathf.Lerp(South+5,North-5,j/2f)),13,1.1f);
        // The open sky's light would come through nothing now; dim the sun and let the lamps carry the hall.
        foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l.type==LightType.Directional)l.intensity*=.35f;
        RenderSettings.ambientIntensity=Mathf.Min(RenderSettings.ambientIntensity,.8f);
    }
}
