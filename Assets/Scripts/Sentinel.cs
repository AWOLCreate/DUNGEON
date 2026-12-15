using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 12 (section 42): the Foundry Sentinel's own habits on top of the shared brain.
// It stands dormant at its post beside the old machinery. It wakes when someone works the machinery it guards
// (an engine, a lever, a door, a chest within its ground), at the clang of machinery, fighting or shouting nearby,
// when struck, or when something walks right up to it. Awake, it goes to see what was touched, takes anyone near
// it as an intruder, and walks the round of what it guards. Left with nothing to find, it returns to its post and
// banks its fire again.
// Three iron plates (breast and both shoulders) take blows meant for the body. A broken breast plate bares the
// furnace: the core is its weak point. Its vent breathes fire that sets a struck player burning.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Sentinel : MonoBehaviour
{
    public const int Plates=3;
    public const string Plate="World/Hollowdeep/Creatures/SentinelPlate";
    public static readonly string[] PlateBones={"PlateC","PlateL","PlateR"};
    public bool Dormant {get;private set;}=true;
    public int Wakes {get;private set;}
    public int Rests {get;private set;}
    public int Alarms {get;private set;}
    public int Rounds {get;private set;}
    public int Burns {get;private set;}
    public int Stops {get;private set;}
    public int VentHits {get;private set;}
    public string LastAlarm {get;private set;}="";
    public Vector3 Post {get;private set;}
    public readonly List<Interactable> guarded=new();
    public readonly List<Vector3> route=new();
    public readonly bool[] broken=new bool[Plates];
    public readonly float[] damage=new float[Plates];
    public readonly List<LootItem> Shed=new();
    public float plateHealth=55,guardRadius=13,hearRadius=14,touch=2.2f,restAfter=18,wakeSeconds=1.4f;
    public int Broken=>broken.Count(b=>b);
    MonsterBrain brain;
    MonsterVolumes volumes;
    Transform[] plates;
    Light glow;
    Quaternion facing;
    readonly Dictionary<Interactable,(int uses,int state)> seen=new();
    float waking=-1,quietSince,nextPoll,nextStop,nextTouch;
    int stop,ventContacts=-1;
    bool ready;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in new[]{(StatusKind.Bleeding,0f),(StatusKind.Poisoned,0f),(StatusKind.Burning,.15f),(StatusKind.Shocked,1.5f),(StatusKind.Frostbite,1.3f)})
            if(!list.Any(r=>r.tribe==Tribe.Sentinel && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Sentinel,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake(){brain=GetComponent<MonsterBrain>();glow=GetComponentInChildren<Light>();}
    void OnEnable()=>Stimulus.Raised+=Heard;
    void OnDisable()=>Stimulus.Raised-=Heard;
    void OnDestroy(){if(brain && brain.Life!=null)brain.Life.Impact-=Hit;}
    void Init()
    {
        if(brain.Motion==null || brain.Life==null)return;
        ready=true;
        volumes=GetComponent<MonsterVolumes>();
        plates=PlateBones.Select(n=>brain.Motion.Joint(n)).ToArray();
        brain.Life.Impact+=Hit;
        Post=transform.position;facing=transform.rotation;
        Guard();
        Sleep(true);
    }
    // What it guards: the machinery and fittings on its ground, and the round it walks between them.
    public void Guard()
    {
        guarded.Clear();route.Clear();seen.Clear();
        foreach(var i in Interactable.All)
            if(i && (i.Point-Post).sqrMagnitude<guardRadius*guardRadius && (i is MineEngine || i is MineLever || i is DungeonGate || i is TreasureChest))
            {guarded.Add(i);seen[i]=(i.Uses,i.State);}
        route.Add(Post);
        foreach(var i in guarded.OrderBy(i=>Vector3.SignedAngle(Vector3.forward,i.Point-Post,Vector3.up)))
        {
            var p=i.Point+Vector3.ProjectOnPlane(Post-i.Point,Vector3.up).normalized*1.8f;
            if(UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,1.5f,UnityEngine.AI.NavMesh.AllAreas) && route.All(r=>(r-hit.position).sqrMagnitude>4))route.Add(hit.position);
        }
    }
    void Sleep(bool first=false)
    {
        Dormant=true;waking=-1;
        brain.enabled=false;
        if(!first){Rests++;transform.rotation=facing;}
        if(glow)glow.intensity=.4f;
    }
    // Wakes, turns to what woke it, and goes to look. An intruder close by is taken at once.
    public void Wake(Vector3 at,string why,Health intruder=null)
    {
        Alarms++;LastAlarm=why;quietSince=Time.time;
        if(!Dormant)
        {
            if(intruder)brain.Quarry(intruder,intruder.transform.position);else if(!brain.Target)brain.Inspect(at);
            return;
        }
        if(waking>=0)return;
        Wakes++;waking=Time.time;
        AudioCuePlayer.Play("SentinelWake",transform.position+Vector3.up*1.6f,Bus.World,.7f,false,40);
        HuntCue.Burst(transform.position+Vector3.up*2.6f+transform.forward*-.4f,new Color(.3f,.28f,.26f),14,Vector3.up*1.2f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,40);
        pending=(at,intruder);
    }
    (Vector3 at,Health who) pending;
    void Heard(NoiseEvent e)
    {
        if(!ready || brain.Life.IsDead || !e.source || e.source==transform || e.source.IsChildOf(transform))return;
        if(e.kind is not (NoiseKind.Mechanism or NoiseKind.Combat or NoiseKind.Shout))return;
        if((e.position-transform.position).sqrMagnitude>hearRadius*hearRadius)return;
        if(e.source.GetComponentInParent<MonsterBrain>() is MonsterBrain other && other.data && other.data.tribe==Tribe.Sentinel)return;
        Wake(e.position,e.kind.ToString(),Dormant?null:e.source.GetComponentInParent<PlayerAttack>()?.GetComponent<Health>());
    }
    void Hit(CombatImpact hit)
    {
        if(brain.Life.IsDead)return;
        var attacker=hit.source?hit.source.GetComponentInParent<Health>():null;
        if(Dormant || !brain.Target)Wake(hit.point,"Struck",attacker && attacker!=brain.Life?attacker:null);
        if(plates==null || hit.part==BodyPart.Gap || hit.part==BodyPart.Joint)return;
        int best=-1;float near=.75f*.75f;
        for(int i=0;i<Plates;i++)
        {
            if(broken[i] || !plates[i])continue;
            float d=(Centre(i)-hit.point).sqrMagnitude;
            if(d<near){near=d;best=i;}
        }
        if(best<0)return;
        damage[best]+=hit.damage*(hit.stagger>=1?1.5f:1);
        if(damage[best]>=plateHealth)Break(best);
    }
    public Vector3 Centre(int i)=>plates[i].position+(i==0?transform.forward*.05f:Vector3.up*.1f);
    public void Break(int i)
    {
        if(broken[i])return;
        broken[i]=true;
        var at=Centre(i);
        AudioCuePlayer.Play("PlateBreak",at,Bus.Combat,.65f,false,40);
        HuntCue.Burst(at,new Color(1,.55f,.2f),18,transform.forward*.8f+Vector3.up*.4f);
        var item=Resources.Load<ItemDefinition>(Plate);
        if(item && item.worldPrefab)
        {
            var piece=Instantiate(item.worldPrefab,at+transform.forward*.3f,Random.rotation);
            piece.name=item.id+" (shed)";
            var loot=piece.GetComponent<LootItem>();loot.SetData(item.Create());Shed.Add(loot);
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=(transform.forward+Vector3.up)*2;
        }
        // The breast plate gone bares the furnace: a new, soft region.
        if(i==0 && volumes){volumes.Track("Core",()=>brain.Motion.Point("Core")+transform.forward*.1f,.3f,BodyPart.Gap);volumes.GapsOpen=true;}
        else if(volumes){volumes.GapsOpen=true;}
        if(glow)glow.intensity=Dormant?.4f:2.4f;
    }
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(brain.Life.IsDead){if(glow)glow.intensity=Mathf.MoveTowards(glow.intensity,0,Time.deltaTime);return;}
        Poll();
        if(Dormant)
        {
            if(waking<0)
            {
                // Something walking right up to it is noticed, whatever the light.
                if(Time.time>=nextTouch)
                {
                    nextTouch=Time.time+.2f;
                    foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
                        if(p.TryGetComponent<Health>(out var h) && !h.IsDead && (p.transform.position-transform.position).sqrMagnitude<touch*touch){Wake(p.transform.position,"Touched",h);break;}
                }
                return;
            }
            if(glow)glow.intensity=Mathf.Lerp(.4f,2,(Time.time-waking)/wakeSeconds);
            if(Time.time-waking<wakeSeconds)return;
            Dormant=false;waking=-1;
            brain.enabled=true;
            if(pending.who)brain.Quarry(pending.who,pending.who.transform.position);else brain.Inspect(pending.at);
            quietSince=Time.time;
            return;
        }
        Vent();
        if(brain.Target || brain.Committed || brain.State is HuntState.Investigate or HuntState.Search or HuntState.Listen or HuntState.Alert or HuntState.Flee){quietSince=Time.time;return;}
        // On its round: each stop in turn, a pause, then the next. Then home, and rest.
        if(Time.time-quietSince>restAfter)
        {
            if((brain.Origin-Post).sqrMagnitude>.04f)brain.Station(Post);
            if(Flat(transform.position-Post)<.7f && brain.State==HuntState.Idle)Sleep();
            return;
        }
        if(route.Count>1 && Time.time>=nextStop && brain.State==HuntState.Idle)
        {
            stop=(stop+1)%route.Count;
            brain.Station(route[stop]);Stops++;
            if(stop==0)Rounds++;
            nextStop=Time.time+4;
        }
    }
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    // Someone working the machinery it guards.
    void Poll()
    {
        if(Time.time<nextPoll)return;
        nextPoll=Time.time+.25f;
        foreach(var i in guarded)
        {
            if(!i || !seen.TryGetValue(i,out var was) || (was.uses==i.Uses && was.state==i.State))continue;
            seen[i]=(i.Uses,i.State);
            var who=FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None).Select(p=>p.GetComponent<Health>()).Where(h=>h && !h.IsDead && (h.transform.position-i.Point).sqrMagnitude<5*5)
                .OrderBy(h=>(h.transform.position-i.Point).sqrMagnitude).FirstOrDefault();
            Wake(i.Point,"Tampered: "+i.title,Dormant?null:who);
            if(Dormant)pending.who=null;
        }
    }
    // The thermal vent: a player struck by it catches fire.
    void Vent()
    {
        if(brain.Strike==null || brain.Strike.id!="Vent"){ventContacts=-1;return;}
        if(ventContacts<0)ventContacts=brain.contacts;
        if(brain.contacts>ventContacts)
        {
            ventContacts=brain.contacts;VentHits++;
            if(brain.Target && StatusBearer.Apply(brain.Target,StatusKind.Burning))Burns++;
        }
        if(brain.State==HuntState.Active && Random.value<.5f)HuntCue.Burst(brain.Motion.Point("Vent")+transform.forward*.6f,new Color(1,.5f,.15f),3,transform.forward*3);
    }
    void LateUpdate()
    {
        if(!ready)return;
        if(Dormant && !brain.Life.IsDead)
        {
            if(waking<0)brain.Motion.Play("Dormant",0);
            else brain.Motion.Play("Wake",Mathf.Clamp01((Time.time-waking)/wakeSeconds));
        }
        for(int i=0;i<Plates;i++)if(broken[i] && plates[i])plates[i].localScale=Vector3.zero;
    }
}
