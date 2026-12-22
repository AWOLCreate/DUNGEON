using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The boss of the Drowned Cathedral, met in the High Altar. One life in two bodies.
//   The Walking Chapel  - a crab as wide as a house front, with half a chapel, its candles and the drowned bell grown into
//                         its back and a saint's face pressed up through its shell. It sleeps in the basin before the altar
//                         and looks like one more ruin until somebody walks in (SeaBishopChapel.cs).
//   The Molt            - at half its health it goes down, the shell opens along the back, and what has been inside it all
//                         along climbs out and pulls his trident from its brow (SeaBishopMolt.cs). It happens once.
//   The Sea Bishop      - a merman in orange scale and a drowned mitre. He owns the water: where it is deep he is under it,
//                         where it is drained he is a fish on a floor (SeaBishopRite.cs).
// The hall is part of the fight: eight piers stop a charge, a wave and the sound of a bell, and two wheels on the dry
// aisles let the water out for a while (SeaBishopHall.cs).
[RequireComponent(typeof(MonsterBrain))]
public sealed partial class SeaBishop : MonoBehaviour
{
    public enum Phase { Dormant, Rising, Chapel, Molting, Bishop, Fallen }
    public static SeaBishop Live {get;private set;}
    public const string Title="The Walking Chapel",Subtitle="It Kept the Altar",RisenTitle="The Sea Bishop",RisenSubtitle="Shepherd of the Drowned";
    public const string Folder="World/Cathedral/Creatures/";
    public Phase Now {get;private set;}=Phase.Dormant;
    public MonsterBrain Brain {get;private set;}
    public KistaWorld World {get;private set;}
    public Transform Hall {get;private set;}
    public Health Life=>Brain?Brain.Life:null;
    // The clip it is in, for the trials.
    public string Playing=>Brain && Brain.Motion!=null?Brain.Motion.Clip:"";
    public int Stirs {get;private set;}
    public int Turned {get;private set;}
    public int WritsSpent {get;private set;}
    public float RoseAt {get;private set;}=-1;
    public float FightAt {get;private set;}=-1;
    public float FellAt {get;private set;}=-1;
    [Tooltip("How far inside the walls counts as having entered the hall.")] public float sealMargin=1.6f;
    [Tooltip("Seconds of the rising sequence, matched to the Rise clip.")] public float rise=5;
    readonly HashSet<Health> bound=new();
    readonly List<(float at,int damage)> recent=new();
    MonsterVolumes volumes;MonsterStrike current;Transform origin;Light[] candles={};float[] candleBase={};
    float nextStir,stirUntil=-1,nextPick;int stage;bool landed,ready,pinned;Quaternion facing;
    public bool Bound(Health who)=>bound.Contains(who);
    public bool InFight=>Now is Phase.Rising or Phase.Chapel or Phase.Molting or Phase.Bishop;
    // Both bodies are one kind to everything that asks (statuses, kills, records).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var list=StatusTuning.Live.resist.ToList();
        // Shell and scale hardly bleed; he has lived in salt water long enough to shrug off poison; lightning is another matter.
        foreach(var (kind,keep) in new[]{(StatusKind.Bleeding,.5f),(StatusKind.Poisoned,.35f),(StatusKind.Burning,.7f),(StatusKind.Shocked,1.35f),(StatusKind.Frostbite,.8f)})
            if(!list.Any(r=>r.tribe==Tribe.SeaBishop && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.SeaBishop,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake()
    {
        Brain=GetComponent<MonsterBrain>();
        // Its own copies: its weights shift with the fight.
        if(Brain.data){var own=Instantiate(Brain.data);own.name=Brain.data.name;Brain.data=own;}
        origin=new GameObject("Impact").transform;origin.SetParent(transform,false);
        candles=GetComponentsInChildren<Light>(true);foreach(var l in candles)LightLife.Skip.Add(l);candleBase=candles.Select(l=>l.intensity).ToArray();
        ChapelAwake();
        Live=this;
    }
    void OnDestroy()
    {
        if(Live==this)Live=null;
        if(Life)Life.Impact-=Struck;
        LetGo();
    }
    public void Bind(KistaWorld world,Transform hall)
    {
        World=world;Hall=hall;facing=transform.rotation;
        world.HallFoe="the Walking Chapel";world.FallLine="THE SEA BISHOP HAS FALLEN";
        if(world.plan.defeated){Now=Phase.Fallen;Brain.enabled=false;gameObject.SetActive(false);return;}
        var weigh=Life.Scale;Life.Scale=(hit,amount)=>Weigh(hit,weigh!=null?weigh(hit,amount):amount);
        RaiseHall();SeaBishopMusic.Under(this);
    }
    void Sleep()
    {
        // It cannot be worn down from the doorway: until it is on its feet nothing reaches what is alive in it.
        Now=Phase.Dormant;Brain.enabled=false;Life.Invulnerable=true;nextStir=Time.time+Random.Range(4f,7f);
    }
    void Update()
    {
        if(Brain.Motion==null || !World)return;
        if(!ready)
        {
            // It goes to sleep once its brain has set itself up, so its motion and hit places exist.
            ready=true;volumes=GetComponent<MonsterVolumes>();if(volumes)volumes.reach=8.5f;
            Life.Impact+=Struck;if(crabBody && crabBody.TryGetComponent<TideSway>(out var sway))sway.Bind(crabBody);
            if(Now==Phase.Dormant)Sleep();
        }
        if(Life.IsDead && Now!=Phase.Fallen){Fall();return;}
        switch(Now)
        {
            case Phase.Dormant:Dormant();break;
            case Phase.Rising:Rising();break;
            case Phase.Chapel:Chapel();break;
            case Phase.Molting:Molting();break;
            case Phase.Bishop:Rite();break;
            case Phase.Fallen:Fallen();break;
        }
        if(InFight)Seal();
        Candles();
        recent.RemoveAll(r=>Time.time-r.at>6);
    }
    void LateUpdate()
    {
        if(!ready || Now==Phase.Fallen && Life.IsDead && Time.time-FellAt>8)return;
        Confine();ChapelLate();RiteLate();
    }
    static IEnumerable<Health> Party()=>RoyalHazard.Party();
    IEnumerable<Health> Players()=>Party().Where(h=>h && !h.IsDead);
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    float Floor(Vector3 p)=>Hall?Hall.TransformPoint(0,FloorAt(Hall.InverseTransformPoint(p)),0).y:transform.position.y;
    Vector3 Ground(Vector3 p){p.y=Floor(p);return p;}

    // ---- Asleep before the altar ----
    void Dormant()
    {
        transform.rotation=facing;
        // Now and then the ruin shifts, and the bell on it says one low note.
        if(Time.time>=nextStir && stirUntil<0)
        {
            stirUntil=Time.time+Brain.Motion.Length("Stir");Stirs++;
            AudioCuePlayer.Play("CrabStir",transform.position+Vector3.up*2,Bus.World,.5f);
            Ripple(transform.position,4.5f,.5f);
        }
        if(stirUntil>0)
        {
            Brain.Motion.Play("Stir",1-(stirUntil-Time.time)/Brain.Motion.Length("Stir"));
            if(Time.time>=stirUntil){stirUntil=-1;nextStir=Time.time+Random.Range(7f,12f);}
        }
        else Brain.Motion.Play("Dormant",-1);
        // Walking in is the challenge.
        foreach(var h in Party())if(World.InHall(h.transform.position,sealMargin)){Wake(h);break;}
    }
    public void Wake(Health by)
    {
        if(Now!=Phase.Dormant)return;
        Now=Phase.Rising;RoseAt=Time.time;stirUntil=-1;World.plan.awake=true;
        if(by)bound.Add(by);
        AudioCuePlayer.Play("CrabWake",transform.position+Vector3.up*2,Bus.Combat,.95f,false,20);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,60);
        Fill(ChapelDepth,.05f);
    }
    void Rising()
    {
        float t=Mathf.Clamp01((Time.time-RoseAt)/rise),was=Mathf.Clamp01((Time.time-Time.deltaTime-RoseAt)/rise);
        transform.rotation=facing;Brain.Motion.Play("Rise",t);
        bool Past(float at)=>t>=at && was<at;
        // The water runs off it; it finds its feet a side at a time; then both claws go up and the bell swings.
        if(Past(.10f) || Past(.24f) || Past(.38f)){SeaFoam.Splash(transform.position+transform.right*Random.Range(-2f,2f)+Vector3.up,2.4f,1.6f,34);Tremor.Emit(transform.position,14,transform);}
        if(t<.7f && Random.value<Time.deltaTime*22)SeaFoam.Splash(transform.position+Random.insideUnitSphere*2.2f+Vector3.up*2,.3f,.2f,3);
        if(Past(.78f)){Toll(false);Tremor.Emit(transform.position,40,transform);SeaFoam.Splash(transform.position,3.6f,3,60);}
        if(t<1)return;
        Now=Phase.Chapel;FightAt=Time.time;Life.Invulnerable=false;Brain.enabled=true;Seek();
    }
    void Seek()
    {
        if(Brain.Target && !Brain.Target.IsDead && World.InHall(Brain.Target.transform.position,0))return;
        var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        if(prey)Brain.Quarry(prey,prey.transform.position);
    }
    // ---- What it reaches for: the caller sets the weights, this picks among what is ready, faces them and breathes between blows ----
    MonsterStrike Move(string id)=>Brain.data.attacks.FirstOrDefault(a=>a.id==id);
    void Weight(string id,float w){if(!pinned && Move(id) is MonsterStrike m)m.weight=w;}
    // Trials and the lab may hold it to one blow.
    public void Only(string id){pinned=id!=null;foreach(var a in Brain.data.attacks)a.weight=id==null?1:a.id==id?1:0;}
    void Pick(float eager,float pause,float cone=24)
    {
        if(!Brain.Target || Brain.Committed || Time.time<nextPick)return;
        var to=Flat(Brain.Target.transform.position-transform.position);float d=to.magnitude;
        if(Vector3.Angle(transform.forward,to)>cone)return;
        MonsterStrike pick=null;float total=0;
        foreach(var m in Brain.data.attacks)
            if(m.weight>0 && d>=m.minimum && d<=m.reach && Brain.Ready(m) && Random.value*(total+=m.weight)<m.weight)pick=m;
        if(pick==null || !pinned && Random.value>Time.deltaTime*eager)return;
        if(Brain.Commit(pick))nextPick=Time.time+pick.Duration+pause;
    }
    void Deal(Health h,MonsterStrike m,Vector3 from,Vector3 point)
    {
        origin.position=from;
        h.ReceiveHit(new CombatImpact(origin,point,m.id,"SeaBishop",m.damage,m.stagger,m.push,m,Flat(point-from)));
    }
    static MonsterStrike Rule(string id,int damage,float stagger,float push,bool blockable=false)=>new(){id=id,damage=damage,stagger=stagger,push=push,blockable=blockable,defense=blockable?Defense.Either:Defense.None};

    // ---- Every blow it takes ----
    int Weigh(CombatImpact hit,int amount)
    {
        if(Now is Phase.Dormant or Phase.Rising or Phase.Molting)return 0;
        float s=Now==Phase.Chapel?ChapelWeigh(hit):Now==Phase.Bishop?RiteWeigh(hit):1;
        int dealt=Mathf.Max(1,Mathf.RoundToInt(amount*s));
        // No single blow may skip the molt.
        if(Now==Phase.Chapel)dealt=Mathf.Min(dealt,Mathf.Max(1,Life.CurrentHealth-Mathf.FloorToInt(Life.maxHealth*moltAt)+1));
        return dealt;
    }
    void Struck(CombatImpact hit)
    {
        if(Life.IsDead)return;
        // An arrow from the doors: the ruin shifts, and is a ruin again.
        if(Now==Phase.Dormant){nextStir=Mathf.Min(nextStir,Time.time);return;}
        recent.Add((Time.time,hit.damage));
        if(Now==Phase.Chapel && Life.HealthPercent<=moltAt){BeginMolt();return;}
        if(Now==Phase.Chapel)ChapelStruck(hit);
        if(Now==Phase.Bishop)RiteStruck(hit);
    }
    void Fall()
    {
        // Its brain plays the death, and may have been asleep for it: felled, or gasping on a drained floor.
        LetGo();Life.Invulnerable=false;Now=Phase.Fallen;FellAt=Time.time;if(!Brain.enabled)Brain.enabled=true;
        World.plan.defeated=true;World.plan.awake=false;bound.Clear();
        AudioCuePlayer.Play("BishopDeath",transform.position+Vector3.up*2,Bus.Combat,.95f,false,20);
        Fill(EbbDepth,.09f);if(husk)husk.Crumble(1.2f);
    }
    bool sunk;
    void Fallen()
    {
        if(sunk || Time.time-FellAt<3.1f)return;
        sunk=true;Tremor.Emit(transform.position,24,transform);SeaFoam.Splash(transform.position+Vector3.up*.2f,2.2f,1.4f,40);
    }
    // Whatever of his is still in the air or on the floor when a phase, or the fight, ends.
    void LetGo()
    {
        ClearRite();ClearChapel();foreach(var w in SeaWave.Live.ToArray())if(w)Destroy(w.gameObject);
        foreach(var m in SeaMark.Live.ToArray())if(m)Destroy(m.gameObject);
        foreach(var h in Party())if(h.TryGetComponent<CombatController>(out var c) && scene)c.MenuOpen=false;
        if(scene)Destroy(scene.gameObject);
    }
    // The candles on its back gutter while it moves and go out when it falls.
    void Candles()
    {
        for(int i=0;i<candles.Length;i++)
        {
            if(!candles[i])continue;
            float want=Now is Phase.Bishop or Phase.Fallen?0:candleBase[i]*(.8f+.35f*Mathf.PerlinNoise(Time.time*5.5f,i*7.3f));
            candles[i].intensity=Mathf.MoveTowards(candles[i].intensity,want,Time.deltaTime*(want<=0?1.2f:9));
        }
    }

    // ---- The sealed hall: whoever has stood inside stays until he falls, unless they spend a Passage Stone ----
    void Seal()
    {
        if(DungeonParty.Guest || scene)return;
        bound.RemoveWhere(h=>!h || h.IsDead);
        foreach(var h in Party())
        {
            var at=h.transform.position;
            if(World.InHall(at,sealMargin)){bound.Add(h);continue;}
            if(!bound.Contains(h) || World.InHall(at,.3f))continue;
            if(Spend(h)){bound.Remove(h);WritsSpent++;continue;}
            Put(h,World.HallClamp(at,.7f));Turned++;
            if(h.TryGetComponent<CombatController>(out var c))c.Notice("The High Altar is sealed");
        }
    }
    bool Spend(Health who)
    {
        if(!who.TryGetComponent<Inventory>(out var bag))return false;
        int index=bag.items.FindIndex(i=>i!=null && i.definition && i.definition.id==KistaSovereign.WritId && !i.equipped);
        if(index<0 || !bag.Remove(index,1))return false;
        AudioCuePlayer.Play("Decree",who.transform.position,Bus.World,.6f);
        HuntCue.Burst(who.transform.position+Vector3.up,new Color(.6f,1,.9f),14);
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("Passage Stone spent");
        return true;
    }
    static void Put(Health who,Vector3 at,Quaternion? turn=null)
    {
        var motor=who.GetComponent<CharacterController>();if(motor)motor.enabled=false;
        who.transform.position=at;if(turn is Quaternion q)who.transform.rotation=q;
        if(motor)motor.enabled=true;
        if(who.TryGetComponent<NetworkTraveller>(out var n))n.teleport++;
    }

    // ---- The boss bar, shown to whoever is in the fight ----
    void OnGUI()
    {
        if(!InFight || Now==Phase.Molting || !World)return;
        var me=DungeonParty.Local<PlayerAttack>();if(!me || !World.InHall(me.transform.position,-2))return;
        float width=Mathf.Min(Screen.width*.56f,620),x=(Screen.width-width)/2,y=22;bool risen=Now==Phase.Bishop;
        float fill=Now==Phase.Rising?Mathf.Clamp01((Time.time-RoseAt)/rise):Life.HealthPercent;
        string name=Variant!=null?Variant.name:risen?RisenTitle:Title;
        GUI.color=new Color(.80f,1,.96f);GUI.Label(new Rect(x,y,width,20),name.ToUpperInvariant()+"    /    "+(risen?RisenSubtitle:Subtitle));
        GUI.color=new Color(.04f,.07f,.08f,.9f);GUI.DrawTexture(new Rect(x,y+22,width,12),Texture2D.whiteTexture);
        GUI.color=risen?new Color(.95f,.48f,.16f):new Color(.16f,.70f,.62f);GUI.DrawTexture(new Rect(x+2,y+24,(width-4)*fill,8),Texture2D.whiteTexture);
        // Where the shell opens.
        if(!risen){GUI.color=new Color(1,1,1,.55f);GUI.DrawTexture(new Rect(x+2+(width-4)*moltAt-1,y+22,2,12),Texture2D.whiteTexture);}
        GUI.color=Color.white;
    }
    public BossVariants.Variant Variant=>TryGetComponent<BossVariant>(out var v)?v.Variant:null;
}

public sealed partial class KistaWorld
{
    public SeaBishop Bishop {get;private set;}
    partial void CreateBishop(Transform hall)
    {
        if(!biome.boss || !biome.boss.prefab)return;
        // It sleeps in the basin before the altar steps, facing the way in.
        float along=plan.rooms[plan.boss].length/2-21;var shape=CathedralPlan.Shape(plan,plan.boss);
        var body=Instantiate(biome.boss.prefab,hall.TransformPoint(0,shape.At(0,along),along),Quaternion.LookRotation(-hall.forward),transform);
        body.name=SeaBishop.Title;HallTint=new Color(.35f,1,.85f);
        Bishop=body.GetComponent<SeaBishop>();Bishop.Bind(this,hall);
        if(!plan.defeated)BossVariants.Attach(body,"cathedral",this,null,true).Wrap();
    }
}
