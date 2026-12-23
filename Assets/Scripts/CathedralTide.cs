using System.Collections.Generic;
using UnityEngine;

// The third destination, the Drowned Cathedral (spec sections 9 and 10): the sea that comes and goes in its sunken floors.
//
// The floor of every room comes from CathedralRooms, and where the water stands at an hour from the clock and the seed alone,
// so a night's growth, a resume or a reload always finds the same rooms and the same tide.
public static class CathedralPlan
{
    public const string Id="cathedral";
    public const float Clearance=.12f;   // how far below the dry floor the flood stops, and above the deepest floor the ebb does
    static readonly Dictionary<(int,int,string,float,float),CathedralShape> known=new();
    public static bool Here(KistaPlan plan)=>plan!=null && plan.destination==Id;
    // Not KistaPlan.Stream: that changes with the day, and a room must read the same on every day it stands.
    public static int Seed(KistaPlan plan,int i,int salt)=>unchecked(plan.seed*92821+i*7907+salt*104729);
    public static CathedralShape Shape(KistaPlan plan,int i)
    {
        var r=plan.rooms[i];var key=(plan.seed,i,r.module,r.width,r.length);
        if(known.TryGetValue(key,out var shape))return shape;
        if(known.Count>256)known.Clear();
        return known[key]=CathedralRooms.Make(r.module,r.width,r.length,Seed(plan,i,1));
    }
    public static bool Holds(KistaPlan plan,int i)
    {
        var s=Shape(plan,i);
        return s.chest!=null && (s.module is "Spiral Vault" or "Moat Hall" || new System.Random(Seed(plan,i,2)).NextDouble()<.45);
    }
}

// The tide by the hour of the expedition day (112 real seconds to the hour). One turn takes four hours: the ebb stands for an
// hour and a half, the flood climbs for three quarters, stands for an hour and falls for three quarters.
// The day opens on the ebb, so a party always walks in over dry basins, and no flood starts in the first hour.
public static class TideTable
{
    public const float Turn=4,Ebb=1.5f,Climb=.75f,Flood=1,Notice=.2f;
    public static float Offset(int seed)=>((seed%97+97)%97)/97f*.45f;
    static float Phase(float hour,int seed)=>Mathf.Repeat(hour-DayClock.Dawn+Offset(seed),Turn);
    // 0 the ebb, 1 the flood.
    public static float Level(float hour,int seed)
    {
        float p=Phase(hour,seed);
        if(p<Ebb)return 0;
        if(p<Ebb+Climb)return Mathf.SmoothStep(0,1,(p-Ebb)/Climb);
        if(p<Ebb+Climb+Flood)return 1;
        return Mathf.SmoothStep(1,0,(p-Ebb-Climb-Flood)/(Turn-Ebb-Climb-Flood));
    }
    // Shortly before the water starts to climb: the drowned bells ring.
    public static bool Warned(float hour,int seed){float p=Phase(hour,seed);return p>=Ebb-Notice && p<Ebb;}
    public static bool Climbing(float hour,int seed){float p=Phase(hour,seed);return p>=Ebb && p<Ebb+Climb;}
}

public sealed class CathedralTide : MonoBehaviour
{
    public sealed class Pool
    {
        public int room;public Transform floor,sheet;public Vector2 half;public float cut,surface;
        public TideSluice sluice;public TreasureChest chest;public TideBier bier;public CathedralShape shape;
        // The highest the stone round it is still wet, and what draws that.
        public float wet;public Renderer light;
        public float surge;public bool north;
        // Whoever keeps the hall may hold its water at a height of his own (SeaBishopHall): room-local, and how fast it gets there.
        public float? hold;public float rate=.1f;
        public bool Drained=>sluice && sluice.open;
        // Room-local height of the water at a tide level.
        public float At(float level)=>Mathf.Lerp(-cut+CathedralPlan.Clearance,-CathedralPlan.Clearance,level);
    }
    public static CathedralTide Live {get;private set;}
    public readonly List<Pool> Pools=new();
    public float Level {get;private set;}
    public int Bells {get;private set;}
    // What the tide opens and shuts between the rooms (CathedralWays), by the passage it stands in.
    public readonly Dictionary<string,TideGate> Gates=new();
    [Tooltip("Metres a wet wall dries each second once the water has left it.")]
    public float drying=.011f;
    [Tooltip("Metres the water in one basin rises or falls each second when its sluice is worked.")]
    public float drain=.11f;
    [Tooltip("Water shallower than this at the feet does not slow a body; at 'deep' it moves at 'wade' of its pace.")]
    public float shallow=.35f,deep=1.25f;
    [Range(.3f,1)] public float wade=.55f;
    [Tooltip("A chest under more water than this cannot be opened.")]
    public float lid=.45f;
    // Tests and photographs: hold the tide at a level (negative: off).
    public static float Force=-1;
    // Tests: the sea comes in, or does not, whatever the hour.
    public static bool? Surging;
    KistaWorld world;int built,hung;float next;bool rang;
    readonly HashSet<StatusBearer> wading=new();
    readonly List<StatusBearer> dry=new();
    readonly Dictionary<Health,Vector3> stood=new();
    static Material water,film;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Cathedral tide");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<CathedralTide>();
    }
    // A party's machines do not share the day clock or any fixture yet (DungeonFixtures), so in a party the sea stays out:
    // every player then stands in the same dungeon.
    static bool Shared=>DungeonParty.Host || DungeonParty.Guest;
    float Want()
    {
        if(Force>=0)return Mathf.Clamp01(Force);
        return Shared?0:TideTable.Level(DayClock.Hour,world.plan.seed);
    }
    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world){world=now;built=0;hung=0;Pools.Clear();Gates.Clear();rang=false;Release();}
        if(!world || !CathedralPlan.Here(world.plan))return;
        var rooms=world.Rooms;int count=Mathf.Min(rooms.Length,world.plan.rooms.Count);
        // A night whose growth was rolled back took its rooms with it.
        if(count<built)
        {
            built=count;Pools.RemoveAll(p=>p.room>=count);
            foreach(var k in new List<string>(Gates.Keys))if(!world.plan.ways.Exists(w=>w.id==k)){if(Gates[k])Destroy(Gates[k].gameObject);Gates.Remove(k);}
        }
        Level=Want();
        for(;built<count;built++)
            try{Fill(rooms[built],built);}catch(System.Exception e){Debug.LogWarning($"Tide skipped room {built}: {e.Message}");}
        if(hung!=world.plan.ways.Count && !Shared)
        {
            hung=world.plan.ways.Count;
            foreach(var g in CathedralWays.Of(world.plan)){var id=world.plan.ways[g.way].id;if(Gates.ContainsKey(id) || g.room>=count)continue;if(CathedralWays.Raise(world,g) is {} gate)Gates[id]=gate;}
        }
        bool climbs=Surging??(Force<0 && !Shared && TideTable.Climbing(DayClock.Hour,world.plan.seed));var eye=climbs?Camera.main:null;
        foreach(var p in Pools)
        {
            if(!p.floor)continue;
            float before=p.surface;
            float want=p.hold??p.At(p.Drained?0:Level);
            // The tide itself is slower than this, so only a sluice (or a jump in the clock) is ever held back by it.
            p.surface=Mathf.MoveTowards(p.surface,want,(p.hold.HasValue?p.rate:drain)*Time.deltaTime);
            if(p.sheet)p.sheet.localPosition=new Vector3(0,p.surface+.012f*Mathf.Sin(Time.time*.7f+p.room),0);
            p.wet=Mathf.Max(p.surface,p.wet-drying*Time.deltaTime);if(p.light && p.light.isVisible)Shine(p);
            if(eye && !p.hold.HasValue && !p.Drained)Surge(p,eye,before);
        }
        if(water)water.SetTextureOffset("_BaseMap",new Vector2(Time.time*.012f,Time.time*.007f));
        if(film)film.SetTextureOffset("_BaseMap",new Vector2(0,-Mathf.Repeat(Time.time*.09f,1)));
        Seep();
        if(Shared)return;
        bool warn=Force<0 && TideTable.Warned(DayClock.Hour,world.plan.seed);
        if(warn && !rang)Ring();
        rang=warn;
        if(Time.time<next)return;
        next=Time.time+.4f;
        Soak();
    }
    void Ring()
    {
        var who=DungeonParty.Local<PlayerAttack>();
        if(!who || !world.Indoors(who.transform.position))return;
        Bells++;
        AudioCuePlayer.Play("Toll",who.transform.position+Vector3.up*6,Bus.Environment,.55f);
        DayClock.Warn("Bells under the water. The tide is turning.");
    }
    // It still finds its way in: now and then a drop comes down near whoever is looking, on a pool or a wet floor.
    float nextDrop;
    void Seep()
    {
        if(Time.time<nextDrop)return;nextDrop=Time.time+Random.Range(.2f,.8f);
        var eye=Camera.main;if(!eye || !AudioCuePlayer.Enabled(0))return;
        var off=Random.insideUnitCircle*8;var from=eye.transform.position+eye.transform.forward*4+new Vector3(off.x,.4f,off.y);
        if(!Physics.Raycast(from,Vector3.down,out var hit,7,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<.9f)return;
        float depth=DepthAt(hit.point+Vector3.up*.01f);if(depth<=0 && SurfaceSound.Of(hit.collider)!="Water")return;
        var at=hit.point+Vector3.up*(depth+.03f);SeaRing.Send(at,.55f,.38f,.05f,new Color(.8f,.95f,.95f,.34f));SeaFoam.Splash(at,.05f,.12f,2);
    }
    // While the sea climbs it comes in over each basin near the eye in low rollers, from one end and then the other.
    void Surge(Pool p,Camera eye,float before)
    {
        if(Time.time<p.surge)return;p.surge=Time.time+Random.Range(6f,10f);
        if((eye.transform.position-p.floor.position).sqrMagnitude>32*32 || p.surface<-p.cut+.2f || !AudioCuePlayer.Enabled(0))return;
        p.north=!p.north;TideBore.Send(p,p.shape,Mathf.Lerp(.2f,.5f,Mathf.InverseLerp(.3f,1.4f,p.cut)),3.2f,p.north);
        AudioCuePlayer.Play("TideSurge",p.floor.TransformPoint(new Vector3(0,p.surface,0)),Bus.Environment,.5f);
    }
    static readonly int surfaceAt=Shader.PropertyToID("_Surface"),wetAt=Shader.PropertyToID("_Wet"),levelAt=Shader.PropertyToID("_Level"),middleAt=Shader.PropertyToID("_Middle");
    MaterialPropertyBlock shine;
    void Shine(Pool p)
    {
        shine??=new();shine.SetFloat(surfaceAt,p.surface);shine.SetFloat(wetAt,p.wet);shine.SetFloat(levelAt,Mathf.InverseLerp(p.At(0),p.At(1),p.surface));shine.SetFloat(middleAt,p.light.transform.localPosition.y);p.light.SetPropertyBlock(shine);
    }
    static Material lit;
    // The box over a basin that TideLight draws the wet line and the ripples in. It needs the picture's depth: without it, nothing.
    void Light(Pool p)
    {
        if(!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset look) || !look.supportsCameraDepthTexture)return;
        if(!lit){var shader=Resources.Load<Shader>("Shaders/TideLight");if(!shader)return;lit=new Material(shader){name="Tide light",hideFlags=HideFlags.DontSave};}
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);ColliderStrip.Strip(o);o.name="Tide light";o.transform.SetParent(p.floor,false);
        float low=-p.cut-.3f,high=4.2f;o.transform.localPosition=Vector3.up*((low+high)*.5f);o.transform.localScale=new Vector3(p.half.x*2+.7f,high-low,p.half.y*2+.7f);
        p.light=o.GetComponent<Renderer>();p.light.sharedMaterial=lit;p.light.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;p.light.receiveShadows=false;Shine(p);
    }
    // ---- What the water does to whoever stands in it ---------------------------------------------------------------------
    void Soak()
    {
        dry.Clear();dry.AddRange(wading);wading.Clear();
        for(int i=Health.Active.Count-1;i>=0;i--)
        {
            if(i>=Health.Active.Count)continue;
            var life=Health.Active[i];
            if(!life || life.IsDead)continue;
            float depth=DepthAt(life.transform.position);
            // What drifts over the water is not in it.
            if(depth<=.05f || life.TryGetComponent<MonsterBrain>(out var brain) && brain.Aloft>=depth)continue;
            StatusBearer.Apply(life,StatusKind.Wet);
            // Whoever walks through it leaves a wake, and may be known by it.
            var feet=life.transform.position;if(stood.TryGetValue(life,out var was) && (feet-was).sqrMagnitude is >.05f and <9)
            {
                var top=feet+Vector3.up*(depth+.03f);SeaRing.Send(top,1.3f,Mathf.Lerp(.7f,1.4f,Mathf.InverseLerp(.1f,1,depth)),.05f,new Color(.78f,.93f,.91f,.32f));
                if(depth>.25f)SeaFoam.Splash(top,.25f,.18f,3);
            }
            stood[life]=feet;
            float pace=Pace(depth);
            if(brain){if(pace<1 && !CathedralEcology.AtHome(brain))brain.Slow(pace,.6f);continue;}
            // The Tidewarden's harness was made for this.
            pace=GearEffects.Wade(life,pace);
            if(StatusBearer.Of(life,true) is {} body && body){body.SetWade(pace);wading.Add(body);}
        }
        foreach(var b in dry)if(b && !wading.Contains(b))b.SetWade(1);
        if(stood.Count>96)stood.Clear();
    }
    void Release(){foreach(var b in wading)if(b)b.SetWade(1);wading.Clear();stood.Clear();}
    void OnDisable()=>Release();
    public float Pace(float depth)=>Mathf.Lerp(1,wade,Mathf.InverseLerp(shallow,deep,depth));
    // Metres of water over a point; 0 where there is none.
    public static float DepthAt(Vector3 at)
    {
        if(!Live)return 0;
        foreach(var p in Live.Pools)
        {
            if(!p.floor)continue;
            var v=p.floor.InverseTransformPoint(at);
            if(Mathf.Abs(v.x)<p.half.x && Mathf.Abs(v.z)<p.half.y && v.y>-p.cut-.5f && v.y<p.surface)return p.surface-v.y;
        }
        return 0;
    }
    public static bool Holds(Vector3 chest)=>Live && DepthAt(chest)>Live.lid;

    // ---- Building ----------------------------------------------------------------------------------------------------------
    internal static Material Water()
    {
        if(water)return water;
        // The transparent material is an asset (CathedralBuild), so a player build keeps its shader variant.
        var asset=Resources.Load<Material>("World/Cathedral/Water");
        return water=new Material(asset?asset:Resources.Load<Material>("Hunt/Night"));
    }
    // The same water a few millimetres deep, for floors that are only wet: the stone shows through and the fires lie in it.
    internal static Material Film()
    {
        if(film)return film;
        film=new Material(Water()){name="Skin of water"};film.SetColor("_BaseColor",new Color(.24f,.38f,.38f,.5f));return film;
    }
    void Fill(Transform floor,int i)
    {
        var plan=world.plan;var r=plan.rooms[i];
        var shape=CathedralPlan.Shape(plan,i);if(!Shared && shape.module=="Fallen Belfry")ChoirBells.Hang(world,floor,i,shape);
        if(shape.cut<=0)return;
        var p=new Pool{room=i,floor=floor,cut=shape.cut,half=new Vector2(shape.hx,shape.hz),shape=shape};
        p.surface=p.At(Level);p.wet=p.surface;
        // One sheet under the whole room: it shows only where the floor is cut below it.
        var sheet=GameObject.CreatePrimitive(PrimitiveType.Plane);
        ColliderStrip.Strip(sheet);
        sheet.name="Tide";sheet.transform.SetParent(floor,false);
        sheet.transform.localScale=new Vector3(p.half.x*.2f,1,p.half.y*.2f);
        sheet.transform.localPosition=Vector3.up*p.surface;
        var skin=sheet.GetComponent<Renderer>();skin.sharedMaterial=Water();skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        p.sheet=sheet.transform;
        Pools.Add(p);Light(p);
        if(Shared)return;
        if(shape.wheel is Vector3 stand)
        {
            var o=new GameObject(r.id+".sluice");
            o.transform.SetParent(world.transform,true);
            o.transform.SetPositionAndRotation(floor.TransformPoint(stand),floor.rotation);
            p.sluice=o.AddComponent<TideSluice>();p.sluice.Raise(world,r.id+".sluice");
            DungeonFixtures.Recall(p.sluice);
            if(p.Drained)p.surface=p.At(0);
        }
        if(!CathedralPlan.Holds(plan,i)){p.bier=CathedralWays.Moor(world,p);return;}
        var box=p.chest=DungeonFixtures.Chest(world.transform,r.id+".reliquary",floor.TransformPoint(shape.chest.Value),floor.rotation*Quaternion.Euler(0,180,0));
        box.title="drowned reliquary";
        CathedralWays.Fill(box,world,i,3,3);
        DungeonFixtures.Recall(box);
    }
}

// A sluice wheel: opened, it lets its own basin down to the ebb and holds it there until it is shut again. It can always be
// worked from the dry walk, and the grind of it carries.
public sealed class TideSluice : Interactable
{
    public bool open;
    Transform wheel;
    public override string Verb(PlayerAttack who)=>open?"Shut the sluice":"Open the sluice";
    public override string Clue=>open?"The basin runs dry while it stands open":"It would let this basin down, loudly";
    public void Raise(KistaWorld world,string key)
    {
        id=key;title="sluice";holdSeconds=1.4f;range=2.6f;
        gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        wheel=new GameObject("Wheel").transform;wheel.SetParent(transform,false);wheel.localPosition=new Vector3(0,1.15f,.16f);
        world.Part("SluiceBase",transform);world.Part("SluiceWheel",wheel);
        var box=gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.8f,0);box.size=new Vector3(.9f,1.6f,.6f);
    }
    protected override void Act(PlayerAttack who)
    {
        open=!open;
        AudioCuePlayer.Play("Lever",transform.position+Vector3.up,Bus.Environment,.6f);
        AudioCuePlayer.Play("Portcullis",transform.position+Vector3.up,Bus.Environment,.4f);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism,36);
    }
    public override int State=>open?1:0;
    public override void Restore(int state)=>open=state!=0;
    void Update(){if(wheel)wheel.localRotation=Quaternion.RotateTowards(wheel.localRotation,Quaternion.Euler(0,0,open?170:0),Time.deltaTime*120);}
}
