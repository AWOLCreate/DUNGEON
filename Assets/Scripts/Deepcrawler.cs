using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Phase X milestone 13 (section 43): the Deepcrawler's own habits on top of the shared brain.
// It hangs from validated perches (see CrawlPerch) and moves only along what those checked: across a continuous
// ceiling between perches of one network, up and down the seam on the wall, and on the floor by the navmesh.
// Prey (a player, or a creature small enough to carry off) that walks under a perch is dropped on, but never without
// warning: a hiss and a scrabble overhead and grit pattering down a full second before it lets go.
// Prey that stays near without passing under is followed across the ceiling, and in the end it climbs down to hunt.
// On the ground it lashes, sweeps its body round, snaps three times in a flurry, and curls up when hurt.
// Badly hurt, it runs for the nearest seam and climbs back out of reach.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Deepcrawler : MonoBehaviour
{
    public enum Phase { Hanging, Crawling, Warning, Dropping, Ground, Climbing, Retreating }
    public Phase Now {get;private set;}=Phase.Ground;
    public CrawlPerch Perch {get;private set;}
    public int Network {get;private set;}=-1;
    public int Warnings {get;private set;}
    public int Drops {get;private set;}
    public int Crawls {get;private set;}
    public int Climbs {get;private set;}
    public int Descents {get;private set;}
    public int Retreats {get;private set;}
    public int FlurryStages {get;private set;}
    public float WarnedAt {get;private set;}=-1;
    public float LandedAt {get;private set;}=-1;
    public Component Prey {get;private set;}
    [Tooltip("Seconds of warning between the hiss overhead and the drop.")]
    public float warning=1.05f;
    [Tooltip("Seconds it stays up and still after retreating hurt, before it hunts again.")]
    public float rest=25;
    public float strikeZone=2.6f,watch=10,patience=10,climbSpeed=2.6f,crawlSpeed=3,retreatAt=.35f;
    MonsterBrain brain;
    MonsterStrike descend,curl,flurry;
    float restUntil=-1,curlWeight,watchedSince=-1,quietSince=-1,nextLook,nextGrit,dropStart;
    int flurryAttempt=-1,flurryStage;
    bool ready,retreated;
    readonly List<(Vector3 at,Quaternion rot,float seconds)> legs=new();
    int leg;float legStart;Vector3 legFrom;Quaternion legRot;
    string legMotion;
    CrawlPerch target;
    NavMeshPath path;int corner;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in new[]{(StatusKind.Poisoned,.3f),(StatusKind.Frostbite,1.4f)})
            if(!list.Any(r=>r.tribe==Tribe.Deepcrawler && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Deepcrawler,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake()
    {
        brain=GetComponent<MonsterBrain>();
        var own=Instantiate(brain.data);own.name=brain.data.name;brain.data=own;
        descend=own.attacks.FirstOrDefault(a=>a.id=="Descend");
        curl=own.attacks.FirstOrDefault(a=>a.id=="Curl");
        flurry=own.attacks.FirstOrDefault(a=>a.id=="Flurry");
        if(descend!=null)descend.weight=0;
        curlWeight=curl?.weight??0;
    }
    void Init()
    {
        if(brain.Motion==null || brain.Life==null)return;
        ready=true;
        var home=CrawlPerch.All.Where(p=>p).OrderBy(p=>(p.Foot-transform.position).sqrMagnitude).FirstOrDefault();
        if(home && (home.Foot-transform.position).sqrMagnitude<12*12){Network=home.network;Hang(home);}
    }
    IEnumerable<CrawlPerch> Perches=>CrawlPerch.All.Where(p=>p && p.network==Network);
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    public void Hang(CrawlPerch p)
    {
        Perch=p;Now=Phase.Hanging;
        brain.enabled=false;
        transform.SetPositionAndRotation(p.Ceiling,Quaternion.LookRotation(p.Normal,Vector3.down));
        brain.Rehome(p.Foot);
        Physics.SyncTransforms();
        watchedSince=-1;
    }
    // Everything it would drop on: players, and creatures it preys on.
    IEnumerable<(Component who,Health life)> Quarry()
    {
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
            if(p.TryGetComponent<Health>(out var h) && !h.IsDead)yield return (p,h);
        foreach(var m in MonsterBrain.All)
            if(m && m!=brain && m.data && m.Life!=null && !m.Life.IsDead && KinTuning.Live.Of(Tribe.Deepcrawler,m.data.tribe)==Relation.Predator)yield return (m,m.Life);
    }
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(brain.Life.IsDead)
        {
            if(Now is Phase.Hanging or Phase.Crawling or Phase.Warning or Phase.Climbing)Fall();
            else if(Now==Phase.Dropping)Dropping();
            return;
        }
        switch(Now)
        {
            case Phase.Hanging:Hanging();break;
            case Phase.Crawling:
            case Phase.Climbing:Follow();break;
            case Phase.Warning:Warn();break;
            case Phase.Dropping:Dropping();break;
            case Phase.Retreating:Retreat();break;
            case Phase.Ground:Ground();break;
        }
    }
    void Hanging()
    {
        brain.Motion.Play("Hang",-1);
        if(Time.time<nextLook || Time.time<restUntil)return;
        nextLook=Time.time+.2f;
        var all=Quarry().ToList();
        // Something right under it: warn, then drop.
        var under=all.Where(q=>Flat(q.who.transform.position-Perch.Foot)<strikeZone && Mathf.Abs(q.who.transform.position.y-Perch.Foot.y)<1.5f)
            .OrderBy(q=>Flat(q.who.transform.position-Perch.Foot)).FirstOrDefault();
        if(under.who){BeginWarning(under.who);return;}
        // Something near: follow it across the ceiling to a better perch, and in the end climb down after it.
        float From(Component c)=>Perches.Min(p=>Flat(c.transform.position-p.Foot));
        var near=all.Where(q=>From(q.who)<watch && Mathf.Abs(q.who.transform.position.y-Perch.Foot.y)<2)
            .OrderBy(q=>From(q.who)).FirstOrDefault();
        if(!near.who){watchedSince=-1;return;}
        if(watchedSince<0)watchedSince=Time.time;
        var best=Perches.OrderBy(p=>Flat(near.who.transform.position-p.Foot)).First();
        if(best!=Perch && Flat(near.who.transform.position-best.Foot)<Flat(near.who.transform.position-Perch.Foot)-2){Crawl(best);return;}
        if(Time.time-watchedSince>patience && near.who is PlayerAttack){Prey=near.who;ClimbDown();}
    }
    void Crawl(CrawlPerch to)
    {
        Crawls++;Now=Phase.Crawling;target=to;
        legs.Clear();
        var dir=Vector3.ProjectOnPlane(to.Ceiling-Perch.Ceiling,Vector3.up);
        var rot=Quaternion.LookRotation(dir.sqrMagnitude>.01f?dir.normalized:Perch.Normal,Vector3.down);
        legs.Add((Perch.Ceiling,rot,.25f));
        legs.Add((to.Ceiling,rot,(to.Ceiling-Perch.Ceiling).magnitude/crawlSpeed));
        legs.Add((to.Ceiling,Quaternion.LookRotation(to.Normal,Vector3.down),.3f));
        Begin("Walk");
    }
    void BeginWarning(Component who)
    {
        Prey=who;Now=Phase.Warning;Warnings++;WarnedAt=Time.time;
        AudioCuePlayer.Play("DeepcrawlerWarn",Perch.Ceiling,Bus.Combat,.75f,false,20);
        Stimulus.Emit(Perch.Ceiling,transform,NoiseKind.Voice,40);
    }
    void Warn()
    {
        float p=(Time.time-WarnedAt)/warning;
        brain.Motion.Play("Drop",Mathf.Clamp01(p)*.3f);
        if(Time.time>=nextGrit)
        {
            nextGrit=Time.time+.12f;
            HuntCue.Burst(Perch.Ceiling-Vector3.up*.2f+Random.insideUnitSphere*.4f,new Color(.5f,.46f,.4f),5,Vector3.down*2.5f);
        }
        if(p<1)return;
        Drops++;Now=Phase.Dropping;dropStart=Time.time;
        legFrom=transform.position;legRot=transform.rotation;
    }
    void Fall(){Now=Phase.Dropping;dropStart=Time.time;legFrom=transform.position;legRot=transform.rotation;}
    void Dropping()
    {
        float t=Time.time-dropStart;
        var foot=Perch?Perch.Foot:legFrom-Vector3.up*3;
        float y=legFrom.y-7*t*t;
        var face=Prey?Vector3.ProjectOnPlane(Prey.transform.position-foot,Vector3.up):Vector3.zero;
        var up=Quaternion.LookRotation(face.sqrMagnitude>.01f?face.normalized:transform.forward.y>.9f?Vector3.forward:Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized,Vector3.up);
        float fall=Mathf.Max(.01f,legFrom.y-foot.y);
        transform.SetPositionAndRotation(new Vector3(foot.x,Mathf.Max(foot.y,y),foot.z),Quaternion.Slerp(legRot,up,Mathf.Clamp01((legFrom.y-y)/fall*1.6f)));
        if(!brain.Life.IsDead)brain.Motion.Play("Drop",.3f+.7f*Mathf.Clamp01(t*3));
        if(y>foot.y)return;
        Physics.SyncTransforms();
        LandedAt=Time.time;
        Tremor.Emit(foot,22,transform);
        if(brain.Life.IsDead){Now=Phase.Ground;brain.enabled=true;return;}
        Land();
    }
    void Land()
    {
        Now=Phase.Ground;quietSince=-1;
        brain.enabled=true;
        if(descend!=null)descend.weight=10;
        descendUntil=Time.time+2.2f;
        var life=Prey?Prey.GetComponent<Health>():null;
        if(life && !life.IsDead)brain.Quarry(life,Prey.transform.position);
    }
    float descendUntil;
    int descendAttempt=-1;
    void Ground()
    {
        if(descend!=null && Time.time>descendUntil)descend.weight=0;
        if(descend!=null && brain.Strike==descend && brain.attempts!=descendAttempt){descendAttempt=brain.attempts;Descents++;}
        if(curl!=null)curl.weight=brain.Life.HealthPercent<.5f?curlWeight*5:curlWeight;
        Flurry();
        // Badly hurt: back up the nearest seam, out of reach.
        if(!retreated && brain.Life.HealthPercent<=retreatAt && Network>=0 && !brain.Committed){StartRetreat();return;}
        if(Network<0)return;
        // Nothing left to hunt: back to the nearest seam and up.
        bool calm=!brain.Target && brain.State is HuntState.Idle or HuntState.Patrol or HuntState.Return;
        if(!calm){quietSince=-1;return;}
        if(quietSince<0)quietSince=Time.time;
        var home=Perches.OrderBy(p=>(p.Foot-transform.position).sqrMagnitude).FirstOrDefault();
        if(!home)return;
        if(Time.time-quietSince>4 && (brain.Origin-home.Foot).sqrMagnitude>.04f)brain.Station(home.Foot);
        if(Time.time-quietSince>4 && Flat(transform.position-home.Foot)<.9f)ClimbUp(home);
    }
    // Two more snaps after the first in a flurry, each its own blow.
    void Flurry()
    {
        if(flurry==null || brain.Strike!=flurry || brain.State!=HuntState.Active){if(brain.Strike!=flurry)flurryAttempt=-1;return;}
        if(flurryAttempt!=brain.attempts){flurryAttempt=brain.attempts;flurryStage=1;}
        float t=brain.AttackTime-flurry.startup;
        if(flurryStage>=3 || t<flurry.active*.38f*flurryStage)return;
        flurryStage++;
        var who=brain.Target;
        if(!who || who.IsDead)return;
        var to=who.transform.position-transform.position;
        if(Flat(to)>brain.Size+1.5f || Vector3.Angle(transform.forward,Vector3.ProjectOnPlane(to,Vector3.up))>70 || !brain.Clear(who.transform.position+Vector3.up*.8f,who.transform))return;
        if(!who.GetComponent<PlayerAttack>() && !brain.Feud)return;
        FlurryStages++;
        who.ReceiveHit(new CombatImpact(transform,who.transform.position+Vector3.up*.9f,"Flurry","Pierce",flurry.damage,.15f,1,flurry,to.normalized,BodyPart.Body,1));
        if(!AudioCuePlayer.Has("DeepcrawlerFlurryHit"))AudioCuePlayer.Play("Flurry",transform.position+Vector3.up*.4f,Bus.Attacks,.35f);
    }
    void StartRetreat()
    {
        var home=Perches.OrderBy(p=>(p.Foot-transform.position).sqrMagnitude).FirstOrDefault();
        if(!home)return;
        path=new NavMeshPath();
        if(!NavMesh.SamplePosition(transform.position,out var a,1.5f,NavMesh.AllAreas) || !NavMesh.CalculatePath(a.position,home.Foot,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return;
        retreated=true;Retreats++;Now=Phase.Retreating;target=home;corner=1;
        brain.enabled=false;
        AudioCuePlayer.Play("DeepcrawlerHurt",transform.position,Bus.World,.6f);
    }
    void Retreat()
    {
        brain.Motion.Play("Run",-1,1.2f);
        if(corner>=path.corners.Length){ClimbUp(target);return;}
        var c=path.corners[corner];
        var to=c-transform.position;
        float step=brain.data.speed*1.15f*Time.deltaTime;
        var flat=Vector3.ProjectOnPlane(to,Vector3.up);
        if(flat.sqrMagnitude>.0001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),720*Time.deltaTime);
        if(to.magnitude<=step){transform.position=c;corner++;}
        else transform.position+=to.normalized*step;
    }
    // Up the seam: to the wall, up it, over onto the ceiling, along to the perch.
    void ClimbUp(CrawlPerch p)
    {
        Climbs++;Now=Phase.Climbing;target=p;
        brain.enabled=false;
        legs.Clear();
        var n=p.Normal;var h=p.Height;
        var stand=p.WallBase+n*.7f;
        legs.Add((stand,Quaternion.LookRotation(-n),Flat(stand-transform.position)/4+.2f));
        legs.Add((p.WallBase+n*.3f+Vector3.up*.2f,Quaternion.LookRotation(Vector3.up,n),.35f));
        legs.Add((p.WallBase+n*.3f+Vector3.up*(h-.6f),Quaternion.LookRotation(Vector3.up,n),(h-.8f)/climbSpeed));
        legs.Add((new Vector3(p.WallBase.x,p.Ceiling.y,p.WallBase.z)+n*.6f,Quaternion.LookRotation(n,Vector3.down),.4f));
        legs.Add((p.Ceiling,Quaternion.LookRotation(n,Vector3.down),(p.Ceiling-p.WallBase).magnitude/crawlSpeed));
        Begin("Climb");
        AudioCuePlayer.Play("Climb",p.WallBase+Vector3.up*1.5f,Bus.World,.55f);
    }
    // Down the seam to hunt on foot, in plain sight.
    void ClimbDown()
    {
        Climbs++;Now=Phase.Climbing;target=null;
        var p=Perch;var n=p.Normal;var h=p.Height;
        legs.Clear();
        legs.Add((new Vector3(p.WallBase.x,p.Ceiling.y,p.WallBase.z)+n*.6f,Quaternion.LookRotation(-n,Vector3.down),(p.Ceiling-p.WallBase).magnitude/crawlSpeed));
        legs.Add((p.WallBase+n*.3f+Vector3.up*(h-.6f),Quaternion.LookRotation(Vector3.down,n),.4f));
        legs.Add((p.WallBase+n*.3f+Vector3.up*.2f,Quaternion.LookRotation(Vector3.down,n),(h-.8f)/climbSpeed));
        legs.Add((p.WallBase+n*.8f,Quaternion.LookRotation(n),.35f));
        Begin("Climb");
        AudioCuePlayer.Play("Climb",p.WallBase+Vector3.up*(h-1),Bus.World,.55f);
    }
    void Begin(string motion){leg=0;legStart=Time.time;legFrom=transform.position;legRot=transform.rotation;legMotion=motion;}
    void Follow()
    {
        brain.Motion.Play(legMotion,-1);
        var l=legs[leg];
        float t=l.seconds<=0?1:Mathf.Clamp01((Time.time-legStart)/l.seconds);
        transform.SetPositionAndRotation(Vector3.Lerp(legFrom,l.at,t),Quaternion.Slerp(legRot,l.rot,t));
        if(t<1)return;
        leg++;legStart=Time.time;legFrom=transform.position;legRot=transform.rotation;
        if(leg<legs.Count)return;
        Physics.SyncTransforms();
        if(target){Hang(target);if(retreated && Retreats>0 && restUntil<0)restUntil=Time.time+rest;return;}
        // Climbed down: on the floor and hunting.
        Now=Phase.Ground;quietSince=-1;
        brain.enabled=true;
        var life=Prey?Prey.GetComponent<Health>():null;
        if(life && !life.IsDead)brain.Quarry(life,Prey.transform.position);
    }
}
