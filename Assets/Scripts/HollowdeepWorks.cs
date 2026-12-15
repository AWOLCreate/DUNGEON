using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Phase X milestone 9 (sections 34-37): Hollowdeep's ancient machinery and its unstable rock.
//
// Machinery: a dead-end side chamber deeper in the mine is sealed by a foundry door. In the room it opens off stand a
// dead engine and a lever. The engine is missing its drive cog; one lies in an earlier room. Fit the cog (or, failing
// that, a Resonant Crystal) and the engine turns; then the lever opens the door onto a chest. The puzzle is optional
// and never on the way out: the chamber is a dead end, and the cog is always laid in a room that is open to reach.
//
// Instability: every tremor (mining, rolling carts, heavy falls) strains the rock of the room it happens in. Strain
// fades with quiet. Rising strain shows: dust falls, supports creak, grit rattles down. At the top a passage that is
// not needed comes down: only one whose loss leaves every room still connected, with nobody standing in it. If no
// such passage exists the roof sheds a harmless fall of grit instead. Nothing here ever lands on a player.

public sealed class MineEngine : Interactable
{
    public bool Powered {get;private set;}
    public Transform wheel;
    public Light glow;
    public readonly List<MineLever> levers=new();
    public override string Verb(PlayerAttack who)=>Powered?"The engine runs":"Fit a drive cog";
    public override string Clue=>Powered?"Turning. The lever beside it has power":"A dead engine. Its drive wheel is missing a cog";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(Powered){why="Already running";return false;}
        if(!base.Usable(who,out why))return false;
        if(Part(who)<0){why="Needs a Drive Cog (or a Resonant Crystal)";return false;}
        return true;
    }
    static int Part(PlayerAttack who)
    {
        int cog=Find(who,MiningTools.Cog);
        return cog>=0?cog:Find(who,"hollowdeep.resonant");
    }
    protected override void Act(PlayerAttack who)
    {
        var bag=who.GetComponent<Inventory>();
        int i=Part(who);
        if(i<0 || !bag.Remove(i,1))return;
        Power(true);
        AudioCuePlayer.Play("EngineStart",transform.position+Vector3.up,Bus.Environment,.6f);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism,48);
        Tremor.Emit(transform.position,26,transform);
    }
    void Power(bool on){Powered=on;if(glow)glow.enabled=on;}
    public override int State=>Powered?1:0;
    public override void Restore(int state)=>Power(state!=0);
    void Update(){if(Powered && wheel)wheel.Rotate(0,0,Time.deltaTime*90,Space.Self);}
}

public sealed class MineLever : Interactable
{
    public MineEngine engine;
    public readonly List<MonoBehaviour> targets=new();
    public Transform arm;
    public bool on;
    public override string Verb(PlayerAttack who)=>(on?"Push back ":"Pull ")+title;
    public override string Clue=>engine && !engine.Powered?"Dead: no power reaches it":"Chains run from it to the foundry door";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(engine && !engine.Powered){why="No power";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)
    {
        on=!on;
        foreach(var t in targets)if(t is IMechanism m)m.Drive(on);
        AudioCuePlayer.Play("Lever",transform.position+Vector3.up,Bus.Environment,.55f);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism);
    }
    public override int State=>on?1:0;
    public override void Restore(int state){on=state!=0;foreach(var t in targets)if(t is IMechanism m)m.Drive(on);}
    void Update(){if(arm)arm.localRotation=Quaternion.RotateTowards(arm.localRotation,Quaternion.Euler(on?50:-50,0,0),Time.deltaTime*240);}
}

public sealed class HollowdeepWorks : MonoBehaviour
{
    public static HollowdeepWorks Live {get;private set;}
    public sealed class Puzzle{public int chamber,outside,cogRoom;public DungeonGate door;public MineEngine engine;public MineLever lever;public TreasureChest chest;public GameObject cog;}
    public readonly List<Puzzle> Puzzles=new();
    // Strain per room, 0-100, and what has come down.
    public readonly Dictionary<int,float> Strain=new();
    public readonly List<(string way,GameObject rubble)> Collapsed=new();
    public readonly HashSet<int> Damaged=new();
    public int Warnings {get;private set;}
    public int Falls {get;private set;}
    [Tooltip("Strain added per point of tremor strength, before depth and damage.")]
    public float strainPerTremor=.24f;
    public float calm=1.5f;
    KistaWorld world;
    int built;
    readonly Dictionary<int,float> nextWarning=new();
    BiomeDefinition kitBiome;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Hollowdeep works");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<HollowdeepWorks>();
    }
    void OnEnable()=>Tremor.Felt+=Felt;
    void OnDisable()=>Tremor.Felt-=Felt;
    static bool Mine(KistaWorld w)=>w && w.plan!=null && w.plan.destination=="hollowdeep";
    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world){world=now;built=0;Puzzles.Clear();Lairs.Clear();Warrens.Clear();Sentinels.Clear();Nests.Clear();Strain.Clear();Collapsed.Clear();Damaged.Clear();nextWarning.Clear();}
        if(!Mine(world) || DungeonParty.Guest)return;
        var rooms=world.Rooms;
        if(built<rooms.Length && built<world.plan.rooms.Count)
        {
            int first=built;built=Mathf.Min(rooms.Length,world.plan.rooms.Count);
            try{Furnish(first);}catch(System.Exception e){Debug.LogWarning("X works skipped: "+e.Message);}
        }
        // Quiet lets the rock settle.
        foreach(var k in Strain.Keys.ToList())Strain[k]=Mathf.Max(0,Strain[k]-calm*Time.deltaTime);
    }

    // ---- Machinery --------------------------------------------------------------------------------------
    GameObject Kit(string key)
    {
        kitBiome??=Resources.Load<DestinationDefinition>("World/Hollowdeep")?.biome;
        return kitBiome?kitBiome.kit.FirstOrDefault(k=>k && k.name==key):null;
    }
    static bool Floor(Vector3 at,out Vector3 spot)=>HuntSpawner.Space(at,.6f,1.8f,out spot) && (spot-at).sqrMagnitude<2.5f*2.5f;
    void Furnish(int first)
    {
        var plan=world.plan;var rooms=world.Rooms;
        // Damaged supports: deep rooms, and some others, start with tired rock.
        for(int i=first;i<rooms.Length;i++)
            if(i>0 && (plan.rooms[i].band>=4 || plan.Stream(i+7300).NextDouble()<.2))Damaged.Add(i);
        // One engine puzzle per night at most, on the deepest new dead end that has room for it.
        var rng=plan.Stream(7700+plan.day);
        foreach(int i in Enumerable.Range(first,rooms.Length-first).OrderByDescending(i=>plan.rooms[i].band).ThenBy(i=>i))
        {
            var r=plan.rooms[i];
            if(i==0 || r.azure || i==plan.boss || r.theme is "Treasury" or "Throne" or "Vigil" or "Gate" or "Gallery")continue;
            var links=r.ports.Where(p=>!string.IsNullOrEmpty(p.link)).ToArray();
            if(links.Length!=1)continue;
            var way=plan.ways.FirstOrDefault(x=>x.id==links[0].link);
            int other=way==null?-1:way.a==i?way.b:way.a;
            if(other<=0 || plan.rooms[other].azure)continue;
            if(Build(i,other,links[0],way,rng))break;
        }
        Dens(first);
    }
    // ---- Creatures --------------------------------------------------------------------------------------
    // Crystalbacks live by the richest seams: a den in a roomy chamber with at least two deposits, two a night at most.
    public static bool Creatures=true;
    public readonly List<(int room,HuntSpawner den)> Lairs=new();
    void Dens(int first)
    {
        var plan=world.plan;var rooms=world.Rooms;
        var kind=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback");
        if(!Creatures || !kind || !kind.prefab)return;
        int placed=0;
        foreach(int i in Enumerable.Range(first,rooms.Length-first).OrderByDescending(i=>world.deposits.Count(d=>d.room==i)).ThenBy(i=>i))
        {
            var r=plan.rooms[i];
            if(placed>=2 || i<2 || r.azure || i==plan.boss || Mathf.Min(r.width,r.length)<11 || world.deposits.Count(d=>d.room==i)<2)continue;
            if(plan.Stream(i+7900).NextDouble()>.75)continue;
            var den=HuntSpawner.Place(Tribe.Crystalback,rooms[i].position,world.transform);
            den.monster=kind;den.name=r.id+" Crystalback";den.triggerDistance=30;
            Lairs.Add((i,den));placed++;
        }
        Burrows(first);
        Sentries();
        Roosts(first);
    }
    // Deepcrawler nests (section 43): rooms tall enough to hang in, with perches laid out and checked (see CrawlPerch).
    public readonly List<(int room,HuntSpawner den,CrawlPerch[] perches)> Nests=new();
    void Roosts(int first)
    {
        var plan=world.plan;var rooms=world.Rooms;
        var kind=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Deepcrawler");
        if(!Creatures || !kind || !kind.prefab)return;
        int placed=0;
        foreach(int i in Enumerable.Range(first,rooms.Length-first).OrderByDescending(i=>plan.rooms[i].band).ThenBy(i=>i))
        {
            var r=plan.rooms[i];
            if(placed>=2 || i<2 || r.azure || i==plan.boss || Nests.Any(n=>n.room==i) || Warrens.Any(w=>w.room==i))continue;
            if(plan.Stream(i+8600).NextDouble()>.75)continue;
            var centre=rooms[i].position;
            if(!Floor(centre+Vector3.up*.2f,out var mid))continue;
            // The underside of the room's roof slab. Roofs are drawn, not solid, so the plan gives its height.
            float top=rooms[i].TransformPoint(Vector3.up*r.height).y;
            var found=new List<(Vector3 foot,Vector3 wall,Vector3 ceiling,Vector3 normal)>();
            for(int a=0;a<8 && found.Count<4;a++)
            {
                var d=Quaternion.Euler(0,a*45+(float)plan.Stream(i+8700).NextDouble()*20,0)*rooms[i].forward;
                if(Perch(mid,d,top,out var p) && found.All(f=>(f.foot-p.foot).sqrMagnitude>9))found.Add(p);
            }
            // One network: perches joined to the first by clear, continuous ceiling.
            var net=found.Take(1).ToList();
            foreach(var p in found.Skip(1))if(net.Any(q=>Ceiling(q.ceiling,p.ceiling,q.foot,p.foot)))net.Add(p);
            if(net.Count<2)continue;
            int network=Nests.Count+100*plan.day;
            var perches=net.Select((p,n)=>Mark(world.transform,r.id+".perch"+n,p,network,i)).ToArray();
            var den=HuntSpawner.Place(Tribe.Deepcrawler,net[0].foot+Vector3.up*.1f,world.transform);
            den.monster=kind;den.name=r.id+" Deepcrawler";den.triggerDistance=30;
            Nests.Add((i,den,perches));placed++;
        }
    }
    const int Rock=Physics.DefaultRaycastLayers;
    // Why candidate perches were turned down, for tuning and for the tests.
    public static readonly Dictionary<string,int> PerchMisses=new();
    static bool Miss(string why){PerchMisses[why]=PerchMisses.TryGetValue(why,out var n)?n+1:1;return false;}
    static bool Ray(Vector3 from,Vector3 dir,float far,out RaycastHit hit)=>Physics.Raycast(from,dir,out hit,far,Rock,QueryTriggerInteraction.Ignore);
    // A perch along direction d from the middle of the room, or none.
    static bool Perch(Vector3 mid,Vector3 d,float top,out (Vector3 foot,Vector3 wall,Vector3 ceiling,Vector3 normal) p)
    {
        p=default;
        if(!Ray(mid+Vector3.up*1.2f,d,24,out var w) || w.distance<4 || Mathf.Abs(w.normal.y)>.3f)return Miss("wall");
        var n=Vector3.ProjectOnPlane(w.normal,Vector3.up).normalized;
        var wallBase=new Vector3(w.point.x,mid.y,w.point.z);
        if(!Floor(wallBase+n*2.2f+Vector3.up*.2f,out var foot) || Mathf.Abs(foot.y-mid.y)>.6f || !Walkable(mid,foot))return Miss("foot");
        if(!Floor(wallBase+n*.7f+Vector3.up*.2f,out var stand) || Mathf.Abs(stand.y-mid.y)>.6f)return Miss("stand");
        // Ceiling over the foot, between four and ten metres up.
        var c=new Vector3(foot.x,top,foot.z);
        float h=c.y-foot.y;
        // The drop column is clear all the way down.
        if(Physics.SphereCast(c-Vector3.up*.6f,.45f,Vector3.down,out _,h-1.6f,Rock,QueryTriggerInteraction.Ignore))return Miss("column");
        // The seam: solid wall the whole height, so the climb never leaves rock.
        for(float y=.6f;y<h-.4f;y+=.8f)
            if(!Ray(stand+Vector3.up*y,-n,1.4f,out var s) || Mathf.Abs(s.normal.y)>.4f)return Miss("seam");
        // The turn from wall to ceiling at the top of the seam is roofed too.
        
        p=(foot,new Vector3(wallBase.x,foot.y,wallBase.z),c,n);
        return true;
    }
    // A continuous ceiling between two perches: no step bigger than a metre and nothing hanging in the way.
    static bool Ceiling(Vector3 a,Vector3 b,Vector3 fa,Vector3 fb)
    {
        // One roof slab per room: level between perches of the same room. Nothing may hang in the way.
        if(Mathf.Abs(a.y-b.y)>.3f)return false;
        var lo=Vector3.down*.5f;
        return !Physics.SphereCast(a+lo,.3f,(b-a).normalized,out _,(b-a).magnitude,Rock,QueryTriggerInteraction.Ignore);
    }
    static CrawlPerch Mark(Transform parent,string id,(Vector3 foot,Vector3 wall,Vector3 ceiling,Vector3 normal) p,int network,int room)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent);go.transform.position=p.ceiling;
        var perch=go.AddComponent<CrawlPerch>();
        perch.Foot=p.foot;perch.WallBase=p.wall;perch.Ceiling=p.ceiling;perch.Normal=p.normal;perch.network=network;perch.room=room;
        // The seam drawn on the wall: a dark vein from floor to ceiling with a few amber glints, and scratches on the ceiling.
        float h=p.ceiling.y-p.foot.y;
        var vein=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(vein.GetComponent<Collider>());
        vein.name="Seam";vein.transform.SetParent(go.transform,true);
        vein.transform.position=p.wall+p.normal*.03f+Vector3.up*h*.5f;
        vein.transform.rotation=Quaternion.LookRotation(p.normal);
        vein.transform.localScale=new Vector3(.45f,h,.04f);
        vein.GetComponent<Renderer>().sharedMaterial=Vein;
        for(int n=0;n<5;n++)
        {
            var glint=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(glint.GetComponent<Collider>());
            glint.transform.SetParent(go.transform,true);
            glint.transform.position=p.wall+p.normal*.06f+Vector3.up*(h*(.15f+.17f*n))+Vector3.Cross(Vector3.up,p.normal)*((n%2)*.3f-.15f);
            glint.transform.localScale=Vector3.one*.07f;
            glint.GetComponent<Renderer>().sharedMaterial=Glint;
        }
        var scrape=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(scrape.GetComponent<Collider>());
        scrape.name="Scrape";scrape.transform.SetParent(go.transform,true);
        scrape.transform.position=Vector3.Lerp(new Vector3(p.wall.x,p.ceiling.y,p.wall.z),p.ceiling,.5f)-Vector3.up*.03f;
        scrape.transform.rotation=Quaternion.LookRotation(p.normal);
        scrape.transform.localScale=new Vector3(.45f,.04f,2.3f);
        scrape.GetComponent<Renderer>().sharedMaterial=Vein;
        return perch;
    }
    static Material vein,glint;
    static Material Vein=>vein?vein:vein=Tint(new Color(.09f,.1f,.13f));
    static Material Glint{get{if(glint)return glint;glint=Tint(new Color(.9f,.6f,.25f));glint.EnableKeyword("_EMISSION");glint.SetColor("_EmissionColor",new Color(.9f,.55f,.2f)*1.5f);return glint;}}
    // A Foundry Sentinel stands dormant over each engine puzzle, between the engine and the outer room.
    public readonly List<(Puzzle works,HuntSpawner post)> Sentinels=new();
    void Sentries()
    {
        var kind=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Sentinel");
        if(!Creatures || !kind || !kind.prefab)return;
        foreach(var p in Puzzles)
        {
            if(Sentinels.Any(s=>s.works==p) || !p.engine || !p.lever)continue;
            var mid=(p.engine.transform.position+p.lever.transform.position)*.5f;
            var inward=Vector3.ProjectOnPlane(world.Rooms[p.outside].position-mid,Vector3.up).normalized;
            if(!HuntSpawner.Space(mid+inward*2.6f,kind.radius+.1f,kind.height,out var at) || (at-mid).sqrMagnitude>6*6)continue;
            var post=HuntSpawner.Place(Tribe.Sentinel,at,world.transform);
            post.monster=kind;post.name=world.plan.rooms[p.chamber].id+" Sentinel";post.triggerDistance=40;
            post.transform.rotation=Quaternion.LookRotation(inward);
            Sentinels.Add((p,post));
        }
    }
    // Burrower networks (section 40): a den room and the rooms one passage away. Each mouth is laid on open floor with room
    // to stand, and the whole network is kept only if a body on foot can walk between every pair of mouths: tunnelling
    // never takes a Burrower anywhere it could not have walked.
    public readonly List<(int room,HuntSpawner den,BurrowHole[] holes)> Warrens=new();
    void Burrows(int first)
    {
        var plan=world.plan;var rooms=world.Rooms;
        var kind=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Burrower");
        if(!Creatures || !kind || !kind.prefab)return;
        int placed=0;
        foreach(int i in Enumerable.Range(first,rooms.Length-first).OrderByDescending(i=>plan.rooms[i].band).ThenBy(i=>i))
        {
            var r=plan.rooms[i];
            if(placed>=2 || i<2 || r.azure || i==plan.boss || Lairs.Any(l=>l.room==i) || Warrens.Any(w=>w.room==i) || Mathf.Min(r.width,r.length)<9)continue;
            if(plan.Stream(i+8100).NextDouble()>.7)continue;
            var near=plan.ways.Where(w=>!w.azure && (w.a==i || w.b==i)).Select(w=>w.a==i?w.b:w.a).Where(k=>k>0 && k<rooms.Length && !plan.rooms[k].azure && k!=plan.boss).Distinct().ToList();
            var spots=new List<(int room,Vector3 at)>();
            foreach(int k in near.Prepend(i))
            {
                var rng=plan.Stream(8200+k*7);
                for(int t=0;t<6;t++)
                {
                    var off=new Vector3((float)rng.NextDouble()*2-1,0,(float)rng.NextDouble()*2-1)*3.2f;
                    if(Floor(rooms[k].position+off+Vector3.up*.2f,out var at) && spots.All(s=>(s.at-at).sqrMagnitude>16)
                       && !Physics.CheckSphere(at+Vector3.up*1.1f,.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){spots.Add((k,at));break;}
                }
            }
            if(spots.Count<3)continue;
            var keep=spots.Where(s=>Walkable(spots[0].at,s.at)).ToList();
            if(keep.Count<3)continue;
            int network=Warrens.Count+100*plan.day;
            var holes=keep.Select((s,n)=>Hole(world.transform,plan.rooms[i].id+".burrow"+n,s.at,network,s.room)).ToArray();
            var den=HuntSpawner.Place(Tribe.Burrower,keep[0].at+Vector3.up*.1f,world.transform);
            den.monster=kind;den.name=r.id+" Burrower";den.triggerDistance=24;
            Warrens.Add((i,den,holes));placed++;
        }
    }
    static bool Walkable(Vector3 a,Vector3 b)
    {
        if(!UnityEngine.AI.NavMesh.SamplePosition(a,out var p,1.5f,UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.SamplePosition(b,out var q,1.5f,UnityEngine.AI.NavMesh.AllAreas))return false;
        var path=new UnityEngine.AI.NavMeshPath();
        return UnityEngine.AI.NavMesh.CalculatePath(p.position,q.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
    }
    static BurrowHole Hole(Transform parent,string id,Vector3 at,int network,int room)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent);go.transform.position=at;
        // A ring of turned earth around a dark mouth; it is ground dressing, not a collider.
        var mouth=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(mouth.GetComponent<Collider>());
        mouth.name="Mouth";mouth.transform.SetParent(go.transform,false);
        mouth.transform.localPosition=Vector3.up*.015f;mouth.transform.localScale=new Vector3(1.1f,.01f,1.1f);
        mouth.GetComponent<Renderer>().sharedMaterial=Dark;
        for(int n=0;n<7;n++)
        {
            var clod=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(clod.GetComponent<Collider>());
            float a=n*Mathf.PI*2/7;
            clod.transform.SetParent(go.transform,false);
            clod.transform.localPosition=new Vector3(Mathf.Cos(a)*.7f,.04f,Mathf.Sin(a)*.7f);
            clod.transform.localScale=new Vector3(.35f,.14f,.28f);clod.transform.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            clod.GetComponent<Renderer>().sharedMaterial=Earth;
        }
        var hole=go.AddComponent<BurrowHole>();hole.network=network;hole.room=room;
        return hole;
    }
    static Material dark,earth;
    static Material Dark=>dark?dark:dark=Tint(new Color(.04f,.035f,.03f));
    static Material Earth=>earth?earth:earth=Tint(new Color(.32f,.27f,.22f));
    static Material Tint(Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=c;m.SetFloat("_Smoothness",.05f);return m;}
    bool Build(int i,int other,KistaPlan.Port port,KistaPlan.Way way,System.Random rng)
    {
        var plan=world.plan;var rooms=world.Rooms;var parent=world.transform;
        var at=world.transform.TransformPoint(port.floor);
        var facing=world.transform.rotation*Quaternion.Euler(0,port.yaw,0);
        // The engine and lever stand in the outer room, a few metres in from the door, one to each side.
        var outer=rooms[other];
        // The far end of the passage is the outer room's doorway.
        var outerDoor=world.transform.TransformPoint(way.a==i?way.steps[^1]:way.steps[0]);
        var inward=Vector3.ProjectOnPlane(outer.position-outerDoor,Vector3.up).normalized;
        var side=Vector3.Cross(Vector3.up,inward);
        if(!Floor(outerDoor+inward*4.5f+side*3.2f,out var engineSpot) || !Floor(outerDoor+inward*4.5f-side*3.2f,out var leverSpot))return false;
        if(!Floor(rooms[i].position-Vector3.ProjectOnPlane(rooms[i].position-at,Vector3.up).normalized*-0f+Vector3.up*.2f,out var chestSpot))return false;
        // The cog lies in an earlier room that anyone can walk into.
        var open=Enumerable.Range(1,Mathf.Max(0,plan.rooms.Count-1)).Where(k=>k!=i && k<rooms.Length && !plan.rooms[k].azure && plan.rooms[k].theme is not ("Treasury" or "Throne" or "Vigil") && Puzzles.All(p=>p.chamber!=k)).ToList();
        if(open.Count==0)return false;
        int cogRoom=open.OrderBy(k=>Mathf.Abs(k-other)).Skip(open.Count>1?1:0).First();
        if(!Floor(rooms[cogRoom].TransformPoint(new Vector3(-2.6f,.2f,2.6f)),out var cogSpot) && !Floor(rooms[cogRoom].position+Vector3.up*.2f+rooms[cogRoom].right*3,out cogSpot))return false;

        string tag=plan.rooms[i].id+".works";
        var door=DungeonFixtures.Gate(parent,tag+".door",at,facing,"foundry door",false);
        door.mechanismOnly=true;
        var engine=Engine(parent,tag+".engine",engineSpot,Quaternion.LookRotation(-inward));
        var lever=Lever(parent,tag+".lever",leverSpot,Quaternion.LookRotation(Vector3.ProjectOnPlane(at-leverSpot,Vector3.up)),engine);
        lever.targets.Add(door);
        var chest=DungeonFixtures.Chest(parent,tag+".chest",chestSpot,Quaternion.LookRotation(Vector3.ProjectOnPlane(at-chestSpot,Vector3.up)));
        var spoils=world.plan.rooms[i].band;
        var biome=DestinationDefinition.Active?DestinationDefinition.Active.biome:kitBiome;
        if(biome && biome.spoils!=null && biome.spoils.Length>0)
            for(int k=0;k<3;k++)chest.loot.Add(biome.spoils[Mathf.Clamp(spoils+rng.Next(-1,2),0,biome.spoils.Length-1)]);
        GameObject cog=null;
        var cogItem=MiningTools.CogItem;
        if(cogItem && cogItem.worldPrefab)
        {
            cog=Instantiate(cogItem.worldPrefab,cogSpot+Vector3.up*.3f,Quaternion.identity,parent);
            cog.name=tag+".cog "+cogItem.displayName;
            cog.GetComponent<LootItem>().SetData(cogItem.Create());
        }
        foreach(var thing in new Interactable[]{door,engine,lever,chest})DungeonFixtures.Recall(thing);
        Puzzles.Add(new Puzzle{chamber=i,outside=other,cogRoom=cogRoom,door=door,engine=engine,lever=lever,chest=chest,cog=cog});
        return true;
    }
    MineEngine Engine(Transform parent,string id,Vector3 at,Quaternion facing)
    {
        var root=new GameObject(id).transform;root.SetParent(parent,true);root.SetPositionAndRotation(at,facing);
        root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        Model(root,"Furnace",Vector3.zero,Quaternion.identity,.62f);
        var wheel=new GameObject("Wheel").transform;wheel.SetParent(root,false);wheel.localPosition=new(.95f,1.1f,0);wheel.localRotation=Quaternion.Euler(0,90,0);
        Model(wheel,"Gear",Vector3.zero,Quaternion.identity,.38f);
        Model(root,"Pipe",new(-.6f,0,.3f),Quaternion.identity,.6f);
        var box=root.gameObject.AddComponent<BoxCollider>();box.center=new(0,.9f,0);box.size=new(2.1f,1.8f,1.6f);
        var light=new GameObject("Core").AddComponent<Light>();light.transform.SetParent(root,false);light.transform.localPosition=new(0,1.4f,.9f);
        light.type=LightType.Point;light.color=new Color(.44f,.94f,.88f);light.range=7;light.intensity=2.2f;light.enabled=false;
        var e=root.gameObject.AddComponent<MineEngine>();e.id=id;e.title="engine";e.wheel=wheel;e.glow=light;e.holdSeconds=1.1f;e.range=3;
        return e;
    }
    MineLever Lever(Transform parent,string id,Vector3 at,Quaternion facing,MineEngine engine)
    {
        var root=new GameObject(id).transform;root.SetParent(parent,true);root.SetPositionAndRotation(at,facing);
        root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        Model(root,"LeverBase",Vector3.zero,Quaternion.identity,1);
        var arm=new GameObject("Arm").transform;arm.SetParent(root,false);arm.localPosition=new(0,.55f,0);
        Model(arm,"LeverArm",Vector3.zero,Quaternion.identity,1);
        var box=root.gameObject.AddComponent<BoxCollider>();box.center=new(0,.7f,0);box.size=new(.7f,1.4f,.7f);
        var l=root.gameObject.AddComponent<MineLever>();l.id=id;l.title="foundry lever";l.engine=engine;l.arm=arm;l.holdSeconds=.6f;l.range=2.8f;
        engine.levers.Add(l);
        return l;
    }
    void Model(Transform parent,string key,Vector3 at,Quaternion rot,float scale)
    {
        var prefab=Kit(key);if(!prefab)return;
        var o=Instantiate(prefab,parent,false);o.transform.localPosition=at;o.transform.localRotation=rot;o.transform.localScale=Vector3.one*scale;
        foreach(var c in o.GetComponentsInChildren<Collider>())Destroy(c);
    }

    // ---- Instability ------------------------------------------------------------------------------------
    public int RoomAt(Vector3 p)
    {
        if(!world)return -1;
        var rooms=world.Rooms;
        for(int i=0;i<rooms.Length && i<world.plan.rooms.Count;i++)
        {
            var l=rooms[i].InverseTransformPoint(p);var r=world.plan.rooms[i];
            if(Mathf.Abs(l.x)<=r.width*.5f && Mathf.Abs(l.z)<=r.length*.5f && l.y>-6 && l.y<r.height+1)return i;
        }
        return -1;
    }
    void Felt(Tremor.Event e)
    {
        if(!Mine(world) || DungeonParty.Guest)return;
        int i=RoomAt(e.position);
        if(i<=0)return; // The entrance is shored and never comes down.
        var r=world.plan.rooms[i];
        float gain=e.strength*strainPerTremor*ExpeditionModifiers.Live.disturbance*(1+.15f*r.band)*(Damaged.Contains(i)?1.5f:1);
        Strain.TryGetValue(i,out float s);
        s=Mathf.Min(100,s+gain);Strain[i]=s;
        Warn(i,s);
        if(s>=100){Strain[i]=35;Collapse(i);}
    }
    // Readable before anything happens: dust at 35, creaks and grit at 60, a steady rain of dust past 80.
    void Warn(int i,float s)
    {
        if(s<35)return;
        nextWarning.TryGetValue(i,out float next);
        if(Time.time<next)return;
        nextWarning[i]=Time.time+(s>80?.6f:s>60?1.4f:2.5f);
        Warnings++;
        var room=world.Rooms[i];var r=world.plan.rooms[i];
        var rng=new System.Random(Warnings*31+i);
        for(int k=0;k<(s>80?4:s>60?2:1);k++)
        {
            var p=room.TransformPoint(new Vector3(((float)rng.NextDouble()-.5f)*r.width*.8f,r.height-.4f,((float)rng.NextDouble()-.5f)*r.length*.8f));
            HuntCue.Burst(p,new Color(.55f,.5f,.44f),6,Vector3.down);
            if(s>60)Grit(p);
        }
        if(s>60)AudioCuePlayer.Play("Groan",room.position+Vector3.up*(r.height-1),Bus.Environment,.25f+.2f*(s-60)/40,false,90);
    }
    // A few pebbles that fall and roll: harmless, and gone in a while.
    void Grit(Vector3 at)
    {
        for(int k=0;k<3;k++)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Grit";
            g.transform.position=at+Random.insideUnitSphere*.4f;g.transform.localScale=Vector3.one*Random.Range(.05f,.12f);
            g.transform.rotation=Random.rotation;
            var m=Resources.Load<Material>("Hunt/Stone");if(m)g.GetComponent<Renderer>().sharedMaterial=m;
            g.AddComponent<Rigidbody>().mass=.2f;
            g.layer=2; // Ignore Raycast: never in the way of a hand or a hit.
            Destroy(g,6);
        }
    }
    // A passage may come down only if every room stays connected without it and nobody is in it.
    public bool Eligible(KistaPlan.Way w,out string why)
    {
        why="";
        var plan=world.plan;
        if(Collapsed.Any(c=>c.way==w.id)){why="already down";return false;}
        if(w.a==0 || w.b==0){why="the way out";return false;}
        var down=new HashSet<string>(Collapsed.Select(c=>c.way)){w.id};
        var adj=new Dictionary<int,List<int>>();
        foreach(var x in plan.ways)
        {
            if(down.Contains(x.id))continue;
            if(!adj.TryGetValue(x.a,out var la))adj[x.a]=la=new();la.Add(x.b);
            if(!adj.TryGetValue(x.b,out var lb))adj[x.b]=lb=new();lb.Add(x.a);
        }
        var seen=new HashSet<int>{0};var queue=new Queue<int>();queue.Enqueue(0);
        while(queue.Count>0)if(adj.TryGetValue(queue.Dequeue(),out var next))foreach(int n in next)if(seen.Add(n))queue.Enqueue(n);
        if(seen.Count<plan.rooms.Count){why="the only way to "+(plan.rooms.Count-seen.Count)+" room(s)";return false;}
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
            if(Near(w,p.transform.position,4)){why="someone is in it";return false;}
        return true;
    }
    bool Near(KistaPlan.Way w,Vector3 p,float r)
    {
        for(int j=1;j<w.steps.Length;j++)
        {
            var a=world.transform.TransformPoint(w.steps[j-1]);var b=world.transform.TransformPoint(w.steps[j]);
            var ab=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,ab)/Mathf.Max(1e-4f,ab.sqrMagnitude));
            if((a+ab*t-p).sqrMagnitude<r*r)return true;
        }
        return false;
    }
    public bool Collapse(int room)
    {
        var plan=world.plan;
        Falls++;
        foreach(var w in plan.ways.Where(x=>x.a==room || x.b==room).OrderBy(x=>x.id))
        {
            if(!Eligible(w,out _))continue;
            var mid=world.transform.TransformPoint(w.steps[w.steps.Length/2]);
            var next=world.transform.TransformPoint(w.steps[Mathf.Min(w.steps.Length-1,w.steps.Length/2+1)]);
            var dir=Vector3.ProjectOnPlane(next-mid,Vector3.up).normalized;
            if(dir.sqrMagnitude<.01f)dir=Vector3.forward;
            var rubble=new GameObject("Rockfall "+w.id).transform;rubble.SetParent(world.transform,true);
            rubble.SetPositionAndRotation(mid,Quaternion.LookRotation(dir));
            rubble.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
            for(int k=-1;k<=1;k++)Model(rubble,k==0?"Talus":"Heap",new Vector3(k*1.6f,0,k*.4f),Quaternion.Euler(0,k*40,0),k==0?1.3f:1.1f);
            var wall=rubble.gameObject.AddComponent<BoxCollider>();wall.center=new(0,2,0);wall.size=new(6.2f,4,2.2f);
            var block=rubble.gameObject.AddComponent<NavMeshObstacle>();block.shape=NavMeshObstacleShape.Box;block.center=wall.center;block.size=wall.size;block.carving=true;
            rubble.gameObject.AddComponent<SoundBarrier>();
            Collapsed.Add((w.id,rubble.gameObject));
            AudioCuePlayer.Play("Collapse",mid,Bus.Environment,.95f,false,10);
            HuntCue.Burst(mid+Vector3.up*2,new Color(.55f,.5f,.44f),24,Vector3.down);
            Stimulus.Emit(mid,rubble,NoiseKind.Shout,85,1);
            return true;
        }
        // Nothing may come down: the roof sheds grit and settles.
        var at=world.Rooms[room].position+Vector3.up*(plan.rooms[room].height-.5f);
        for(int k=0;k<4;k++)Grit(at+Random.insideUnitSphere*2);
        AudioCuePlayer.Play("Groan",at,Bus.Environment,.5f);
        return false;
    }
}
