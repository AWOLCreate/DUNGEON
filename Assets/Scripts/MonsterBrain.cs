using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random=UnityEngine.Random;

public enum HuntState { Idle, Patrol, Alert, Pursue, Investigate, Position, Prepare, Active, Recovery, Flinch, Stagger, Retreat, Return, Dead, Listen, Search, Forage, Carry, Flee, Stalk, Warn, Migrate, Ambush, Caper }

[RequireComponent(typeof(Health),typeof(CapsuleCollider),typeof(Carvable))]
public sealed partial class MonsterBrain : MonoBehaviour
{
    static readonly List<MonsterBrain> group=new();
    public MonsterDefinition data;
    public EnemyPosture posture;
    void LateUpdate(){if(!Life.IsDead)posture.Tick();}
    public GameObject visual;
    public HuntState State {get;private set;}
    public MonsterStrike Strike {get;private set;}
    public Health Target {get;private set;}
    public Health Life {get;private set;}
    public float Age=>Time.time-entered;
    public float AttackTime=>Time.time-began;
    public bool Committed=>Strike!=null;
    public bool Seen {get;private set;}
    public int contacts,attempts,parries;
    public int Clashes {get;private set;}
    public int Shrugged {get;private set;}
    // Committed blows that carry armour shrug off anything lighter than the armour once the wind-up is under way.
    public bool Armored=>Strike!=null && Strike.armor>0 && State!=HuntState.Recovery && (Joined!=null?1-(Strike.startup-AttackTime)/Joined.beat>=Strike.armorFrom:AttackTime>=Strike.startup*Strike.armorFrom);
    public Vector3 StrikeFrom=>previous;
    public Vector3 StrikeAt=>Strike!=null?motion.Point(Strike.socket):previous;
    public bool Struck(Health who)=>resolved.Contains(who);
    float heldPose,heldBreak;
    bool armorShown;
    Health overpowered;
    float carry=1;
    // Presentation only: the pose holds for a moment. Attacks in progress are never held, so their timing is untouched.
    public void Stun(float seconds)
    {
        if(CombatTuning.Live.HitStopOn && seconds>0)heldPose=Mathf.Max(heldPose,Time.time+Mathf.Min(seconds,CombatTuning.Live.stopLimit));
    }
    public bool Posing=>Time.time<heldPose;
    // A blow thrown off its line by a weapon: its damage window closes and it costs some balance.
    public void Deflected(float seconds,float pressure,Vector3 point)
    {
        if(State!=HuntState.Active)return;
        Clashes++;
        poise=0;
        if(posture.Press(pressure,point))
        {
            BrokeBy(BreakCause.Clash);
            parried=true;resume=posture.Until;immune=resume+.55f;
            Enter(HuntState.Stagger);
            return;
        }
        parried=heavy=false;
        resume=Time.time+seconds;immune=resume+.3f;
        Enter(HuntState.Flinch);
    }
    // The blow went through a weaker one: it carries on, with only part of its weight left for that target.
    public void Overpower(Health who,float share){Clashes++;overpowered=who;carry=share;}
    // Finishing strikes (eligibility, hold, release, phase cap) live in MonsterFinish.cs.
    public Vector3 Origin {get;private set;}
    public Vector3 Goal {get;private set;}
    public Vector3 Velocity {get;private set;}
    public Vector3 Desired {get;private set;}
    Vector3 Pos=>transform.position;
    Vector3 Eye=>Pos+Vector3.up*(data.aloft+data.height*.73f);
    Vector3 last,prior,previous,knock;
    float entered,began,lost,delay,poise,immune,nextScan,scanPhase,nextPath,side,stuck,resume,stop;
    bool parried,heavy,walking;
    internal MonsterMotion Motion=>motion;
    MonsterMotion motion;
    string[] feet;
    string footKey;
    float[] lastHeight,trend;
    float nextFoot,nextVoice;
    AudioSource warning;
    void StopWarning()
    {
        if(warning && warning.isPlaying && Strike!=null &&
            (warning.clip==warningClip || warning.clip==Strike.cue || warning.clip.name.StartsWith(Strike.id+"_")))warning.Stop();
        warning=null;
    }
    void Voice(string cue,float gain=.4f)
    {
        Call(cue,gain,cue=="Idle"?199:74);
        nextVoice=Time.time+6+Mathf.Repeat(GetInstanceID()*.73f,4);
    }
    // What it sets down: paws, boots, or four of the many points a crab, a spider or the Deepcrawler goes on. The Sentinel's foot turns
    // well above the floor, so it is heard from the rod below it.
    static string[] Feet(MonsterDefinition d,MonsterMotion m)=>d.Body==Tribe.Hound?new[]{"PawL","PawR","HeelL","HeelR"}:
        d.Body is Tribe.SeaBishop or Tribe.Relicback && !m.Joint("FootL")?new[]{"Toe1L","Toe2R","Toe2L","Toe1R"}:
        !m.Joint("FootL") && m.Joint("Foot2L")?m.Joint("Foot6L")?new[]{"Foot3L","Foot4R","Foot6L","Foot7R"}:new[]{"Foot0L","Foot1R","Foot2L","Foot3R"}:
        d.Body==Tribe.Sentinel && m.Joint("AnkleRodL")?new[]{"AnkleRodL","AnkleRodR"}:new[]{"FootL","FootR"};
    void Steps()
    {
        if(State==HuntState.Idle && Time.time>nextVoice)Voice("Idle",.17f);
        Wings();
        if(Owned || Committed || Life.IsDead || Velocity.sqrMagnitude<.09f)return;
        for(int i=0;i<feet.Length;i++)
        {
            // A creature without this foot (the Deepcrawler's legs are named otherwise) has no step from it.
            var joint=motion.Joint(feet[i]);if(!joint)continue;
            Vector3 foot=joint.position;
            float height=foot.y-Pos.y;
            float dy=height-lastHeight[i];
            // The great crab is heard from the last joint of its legs, a metre above the points they stand on.
            if(height<(data.Body==Tribe.SeaBishop && feet.Length>2?1.2f:.29f) && trend[i]<0 && dy>=0 && Time.time>nextFoot)
            {
                float gain=data.Body==Tribe.Brute || data.Body==Tribe.SeaBishop?.56f:data.Body==Tribe.Hound?.29f:.23f;
                AudioCuePlayer.Play(footKey,foot,Bus.Footfalls,gain,false,164);
                FxBeast.Foot(this,foot);
                nextFoot=Time.time+(feet.Length>2?.09f:.135f);
            }
            lastHeight[i]=height;trend[i]=dy;
        }
    }
    MonsterStrike priorMove;
    readonly Dictionary<MonsterStrike,float> reuse=new();
    readonly HashSet<Health> resolved=new();
    readonly Collider[] hits=new Collider[32];
    readonly RaycastHit[] groundHits=new RaycastHit[12];
    readonly RaycastHit[] obstacles=new RaycastHit[32];
    NavMeshPath path;
    // The way to the goal: corners read into a kept buffer (R49.10: path.corners made a new array every third of a second).
    readonly Vector3[] corners=new Vector3[48];
    int cornerCount;
    int corner;
    CapsuleCollider shape;
    public float Size=>data.radius;
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    void Awake()
    {
        Life=GetComponent<Health>();
        if(posture==null || posture.maximum<=0)posture=new EnemyPosture(data?(int)data.Body:0);
        Life.Died+=Die;
        Life.Impact+=React;
        shape=GetComponent<CapsuleCollider>();
        path=new NavMeshPath();
    }
    void OnEnable(){group.Add(this);Listening(true);}
    void OnDisable(){StopWarning();group.Remove(this);Strike=null;Listening(false);}
    void Start()
    {
        Origin=prior=Goal=Pos;
        // Section 34: each creature looks on its own beat, so a room full of them never all scan in the same frame.
        // It looks about it the moment it stands there (a creature set down facing someone sees him at once); from its second
        // look on, its own beat (scanPhase), so a room full of them still never all scan in the same frame.
        nextScan=0;scanPhase=Mathf.Repeat(Mathf.Abs(GetInstanceID())*.0371f,.14f);
        footKey=data.Voice+"Step";if(data.VoicePitch!=1)voicePitch*=data.VoicePitch;
        nextVoice=Time.time+2+Mathf.Repeat(GetInstanceID()*.73f,5);
        motion=new MonsterMotion(visual,data);
        feet=Feet(data,motion);lastHeight=new float[feet.Length];trend=new float[feet.Length];
        gameObject.AddComponent<MonsterVolumes>().Bind(this,motion);
        FxBeast.Watch(this);
        side=Random.value<.5f?-1:1;
        if(Life.IsDead){Die();return;}
        Enter(HuntState.Idle);
    }
    void Enter(HuntState state)
    {
        if(State==state && state!=HuntState.Idle)return;
        if(State==HuntState.Prepare)StopWarning();
        if(state==HuntState.Prepare){armorShown=false;overpowered=null;carry=1;}
        State=state;entered=Time.time;
        if(state==HuntState.Alert)Voice("Alert",.53f);
        if(state==HuntState.Dead)Voice("Death",.61f);
        if(state==HuntState.Stagger)Voice("Stun",.44f);
        if((state==HuntState.Stagger || state==HuntState.Dead || state==HuntState.Alert || state==HuntState.Pursue) && Carrying)Fumble();
        if(state!=HuntState.Forage && state!=HuntState.Carry)wanted=null;
        if(state==HuntState.Active && Strike!=null)
        {
            if(!LetGo(Strike))AudioCuePlayer.Play(data.Body==Tribe.Hound?"Hook":data.Body==Tribe.Brute?"Haymaker":"Sweep",Eye,Bus.Attacks,.43f);
        }
        if(state==HuntState.Recovery && Strike?.id=="Smash")
        {
            var at=motion.Point(Strike.socket);
            if(Struck(Strike.id)==null)AudioCuePlayer.Play("Heavy",at,Bus.Attacks,.61f);
            HuntCue.Burst(at,Color.gray,9);
        }
        if(state!=HuntState.Active && state!=HuntState.Prepare && state!=HuntState.Recovery)Strike=null;
        if(state==HuntState.Retreat || state==HuntState.Position)side=-side;
        nextPath=0;stuck=0;
    }
    void Die()
    {
        Enter(HuntState.Dead);
        Target=null;knock=Vector3.zero;
        shape.height=Size*2;shape.center=Vector3.up*Size;
        // The body comes down and the floor's dust answers it.
        if(Application.isPlaying)Fx.After(.55f,"fall",transform.position+Vector3.up*.08f,new Color(.60f,.56f,.50f),Mathf.Clamp(Size*1.6f,.6f,2.4f));
    }
    // How far the blow being thrown is drawn back, 0 to 1; -1 when none is. The bar over the creature shows it.
    public float WindUp=>Strike==null || State!=HuntState.Prepare && State!=HuntState.Active?-1:Joined!=null?Mathf.Clamp01(1-(Strike.startup-AttackTime)/Joined.beat):Mathf.Clamp01(AttackTime/Mathf.Max(.01f,Strike.startup));
    public void Parried(MonsterStrike move)
    {
        if(move!=Strike || State!=HuntState.Active)return;
        parries++;
        // An owner may say that this blow is only slowed by a perfect guard, or that one is worth more.
        var answer=Answer!=null?Answer(move):(stops:true,worth:1f);
        bool broke=posture.Press(posture.parry*answer.worth,Eye);
        if(!broke && (!answer.stops || Recoil()))return;
        parried=true;
        if(broke)BrokeBy(BreakCause.Parry);
        resume=broke?posture.Until:Time.time+move.opening;
        immune=resume+.55f;
        Enter(HuntState.Stagger);
    }
    public int Wary {get;private set;}
    public int Fooled {get;private set;}
    int watched,seenFeints;
    float reactedAt=float.NegativeInfinity,steadyUntil;
    // A wary beast gives ground when it sees a strike being wound up in reach.
    // One that backed away from a strike that never came trusts the next wind-up less.
    bool Watch(float range,Vector3 dir)
    {
        if(data.caution<=0 || !Target.TryGetComponent<CombatController>(out var foe))return false;
        if(foe.Feints!=seenFeints)
        {
            // One lesson per reaction, however many feints follow it.
            if(Time.time-reactedAt<.8f){Fooled++;reactedAt=float.NegativeInfinity;}
            seenFeints=foe.Feints;
        }
        if(State==HuntState.Retreat || State==HuntState.Caper || foe.Sequence==watched || foe.Attack==null ||
            foe.Phase!=CombatPhase.Startup && foe.Phase!=CombatPhase.Charging)return false;
        watched=foe.Sequence;
        if(Time.time<steadyUntil || range>Size+2.4f || Vector3.Angle(foe.transform.forward,-dir)>45 || Random.value>=data.caution/(1+Fooled))return false;
        Wary++;
        reactedAt=Time.time;
        steadyUntil=Time.time+data.nerve;
        delay=Mathf.Max(delay,Time.time+.5f);
        if(!Dodge(range))Enter(HuntState.Retreat);
        return true;
    }
    float threatUntil, nextWeigh;
    // Recent aggression from each player; it fades at one point a second.
    readonly Dictionary<Health,float> anger=new();
    // How much this creature wants a player. Nearer, in reach, angrier, wounded (for some) and already chosen all count;
    // a player others already press counts less, so a party shares the creatures between them.
    // Readiness to change quarry: the definition's, scaled by the species row (section 34).
    float Fickle=>data.fickle*Senses.switching;
    public static float Wounded(Health h)
    {
        if(!h)return 0;
        var seen=InjuryState.Of(h,false);
        float w=seen?(int)seen.Band/4f:0;
        if(h.TryGetComponent<StatusBearer>(out var s) && s.Has(StatusKind.Bleeding))w=Mathf.Max(w,.5f);
        return w;
    }
    public float Appeal(Health h)
    {
        if(!h || h.IsDead)return float.MinValue;
        float d=Flat(h.transform.position-Pos).magnitude,s=-d;
        float reach=Size+1.4f;
        if(d<=reach)s+=2;
        if(anger.TryGetValue(h,out var a))s+=a*Mathf.Max(.25f,Fickle);
        // Section 36: what it can see of a wound (posture, limp, blood), never the number behind it.
        s+=data.preyOnWounded*Wounded(h);
        if(h==Target)s+=3/Mathf.Max(.2f,Fickle);
        foreach(var other in group)
            if(other!=this && other.Target==h && !other.Life.IsDead)s-=1.5f;
        return s;
    }
    static int Players{get{int n=0;foreach(var p in LivingPlayers.Bodies)if(p.TryGetComponent<Health>(out var h) && !h.IsDead)n++;return n;}}
    void Choose(Health to,float hold)
    {
        Target=to;last=to.transform.position;lost=Time.time+data.memory;
        threatUntil=Time.time+hold;
    }
    // Every half second, when it is free to, the creature may turn to a player it wants clearly more.
    static readonly List<Health> angerKeys=new();
    void Weigh()
    {
        nextWeigh=Time.time+.5f;
        angerKeys.Clear();foreach(var k0 in anger.Keys)angerKeys.Add(k0);var keys=angerKeys;
        foreach(var k in keys){float v=anger[k]-.5f;if(v<=0 || !k)anger.Remove(k);else anger[k]=v;}
        if(!Target || Committed || Time.time<threatUntil || Fickle<=0)return;
        Health best=Target;float top=Appeal(Target);
        foreach(var p in LivingPlayers.Bodies)
        {
            if(!p.TryGetComponent<Health>(out var h) || h==Target || h.IsDead || !Visible(h,false))continue;
            float s=Appeal(h);
            if(s>top+1){top=s;best=h;}
        }
        if(best!=Target)Choose(best,2.5f/Mathf.Max(.2f,Fickle));
    }
    void React(CombatImpact hit)
    {
        Bitten(hit);
        if(hit.source.TryGetComponent<PlayerAttack>(out _) && hit.source.TryGetComponent<Health>(out var striker0))
        {
            anger[striker0]=Mathf.Min(12,(anger.TryGetValue(striker0,out var was)?was:0)+3+hit.damage*.1f);
            if(!Target || Target.IsDead || Players<=1)Choose(striker0,1.1f);
            else if(striker0!=Target && !Committed && Time.time>=threatUntil && Appeal(striker0)>Appeal(Target))Choose(striker0,2.5f/Mathf.Max(.2f,Fickle));
        }
        hit.source.TryGetComponent<CombatController>(out var striker);
        bool cracked=StatusBearer.Struck(this,hit);
        if(posture.Hit(hit) || cracked)
        {
            if(posture.Broken)BrokeBy(ExecutionStyles.Cause(this,hit));
            parried=true;poise=0;resume=posture.Until;immune=resume+.55f;
            Enter(HuntState.Stagger);entered=Time.time;
            Stun(CombatTuning.Live.stopBreak);
            if(striker)striker.Stop(CombatTuning.Live.stopBreak);
            return;
        }
        // Armour resists flinch, stagger and shove. Health and posture were already taken above; a break still stops the blow.
        if(Armored && hit.damage+hit.stagger*10<Strike.armor)
        {
            Shrugged++;
            AudioCuePlayer.Play("Armor",hit.point,Bus.Combat,.5f,false,40);
            HuntCue.Burst(hit.point,new Color(.72f,.76f,.84f),7);
            if(striker)striker.Notice("Armored");
            return;
        }
        if(poise+hit.damage+hit.stagger*10<=data.poise*1.9f && hit.stagger<1)Voice("Hurt");
        knock=Flat(hit.direction).normalized*hit.push*(1-data.resist);
        if(Time.time<immune || State==HuntState.Stagger)return;
        poise+=hit.damage+hit.stagger*10;
        if(poise<data.poise)return;
        heavy=poise>data.poise*1.9f || hit.stagger>=1;
        poise=0;parried=false;
        resume=Time.time+(heavy?.6f:.31f);
        immune=resume+.72f;
        Enter(heavy?HuntState.Stagger:HuntState.Flinch);
    }
    public bool Clear(Vector3 end,Transform other)
    {
        int n=Physics.RaycastNonAlloc(Eye,end-Eye,obstacles,(end-Eye).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++)
        {
            var h=obstacles[i];
            if(!h.transform.IsChildOf(transform) && !h.transform.IsChildOf(other) && !Parented<LootItem>.Has(h.collider))return false;
        }
        return true;
    }
    bool Visible(Health h,bool known)
    {
        if(!h || h.IsDead || !h.gameObject.activeInHierarchy)return false;
        var diff=h.transform.position-Pos;
        // Further than this creature could make anyone out in the best light, running: no need to weigh the light at all.
        float span=diff.magnitude;
        if(span>=2 && span>data.sight*Senses.sight*1.41f*Mathf.Max(1,SenseTuning.Live.running))return false;
        float angle=Vector3.Angle(transform.forward,Flat(diff));
        // Anything within arm's reach is noticed whatever the light; beyond that, only what the eyes can make out.
        return (diff.magnitude<2 || diff.magnitude<SightFor(h,known,angle) && (known || angle<data.fov/2+data.peripheral)) &&
            Clear(h.transform.position+Vector3.up*.84f,h.transform);
    }
    // Perception queries made by every creature since play began (sight scans, scent-ledger queries): the measured budget.
    public static int ScanCount,SmellCount;
    void Scan()
    {
        nextScan=Time.time+.14f*ScanPace+scanPhase;scanPhase=0;ScanCount++;
        long s0=Mark();Seen=Visible(Target,true);s0=Mark(14,s0);
        if(!Target)
        {
            // The player it wants most among those it can see (nearest, unless others already press them).
            float best=float.MinValue;
            foreach(var p in LivingPlayers.Bodies)
            {
                if(!p.TryGetComponent<Health>(out var h) || h.IsDead || !Visible(h,false))continue;
                float s=Appeal(h);
                if(s<=best)continue;
                best=s;Target=h;Seen=true;
            }
            if(Seen){Enter(HuntState.Alert);Call();}
        }
        s0=Mark(15,s0);if(Seen){last=Target.transform.position;lost=Time.time+data.memory;}
        if(Time.time>=nextWeigh)Weigh();
    }
    void Turn(Vector3 dir,float speed)
    {
        if(dir.sqrMagnitude>.0001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*speed);
    }
    bool Free(Vector3 dir,float distance)
    {
        if(distance<=0)return true;
        float radius=Size*.96f;
        // Check neighbours against their current transforms, not stale physics poses.
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead || Mathf.Abs(Pos.y-peer.Pos.y)>data.height)continue;
            var gap=Flat(Pos-peer.Pos);
            float limit=Size+peer.Size+.045f;
            if((gap+dir*distance).sqrMagnitude<Mathf.Min(limit*limit,gap.sqrMagnitude))return false;
        }
        int n=Physics.CapsuleCastNonAlloc(Pos+Vector3.up*(radius+.07f),Pos+Vector3.up*(data.height-radius),
            radius,dir,obstacles,distance+.015f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==obstacles.Length)return false;
        for(int i=0;i<n;i++)
        {
            var hit=obstacles[i];
            // Standing a little sunk into the floor (set down by a drop or a spawn a few centimetres low), the floor itself is not a wall.
            if(hit.distance<=0 && hit.collider.bounds.max.y<Pos.y+.3f)continue;
            // Already overlapping something solid (set down or pushed into a low prop the NavMesh does not know about): the
            // cast cannot say which way is out, so every direction read as a wall and the creature stood there for good
            // (QA 2026-12-19, GuardWarningCheck seed 1068993312: a Hound spawned into a 0.46 m box). A step that leads
            // out of the overlap is allowed; one that goes deeper is not.
            if(hit.distance<=0 && OutOf(hit.collider,dir))continue;
            if(!Parented<MonsterBrain>.Has(hit.collider) && !Parented<LootItem>.Has(hit.collider) && hit.normal.y<.64f)return false;
        }
        return true;
    }
    // True when moving along dir takes the body away from a collider it already overlaps.
    bool OutOf(Collider c,Vector3 dir)
    {
        var mid=Pos+Vector3.up*(data.height*.5f);
        bool exact=!(c is MeshCollider mc) || mc.convex;
        var near=exact?c.ClosestPoint(mid):c.bounds.center;
        var away=Flat(mid-near);
        if(away.sqrMagnitude<1e-6f)away=Flat(mid-c.bounds.center);
        return away.sqrMagnitude<1e-6f || Vector3.Dot(Flat(dir),away)>0;
    }
    void Step(Vector3 v)
    {
        float d=Mathf.Min(.32f,v.magnitude*Time.deltaTime);
        if(d<.00001f || !Free(v.normalized,d))return;
        var at=Pos+v.normalized*d;
        // A loose pickup is not a stair, nor a gap in the floor beneath it.
        int n=Physics.RaycastNonAlloc(at+Vector3.up*.27f,Vector3.down,groundHits,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;
        for(int i=0;i<n;i++)
        {
            var ground=groundHits[i];
            if(ground.distance>=best || ground.normal.y<=.65f || Parented<Health>.Has(ground.collider) || Parented<LootItem>.Has(ground.collider))continue;
            best=ground.distance;
            at=ground.point;
        }
        if(best<float.MaxValue)transform.position=at;
    }
    // Trials switch the walk-round off to show what it is for.
    public static bool PeerSlide=true;
    public static int Slides;
    public float Aloft=>data?data.aloft:0;
    void Go(Vector3 goal,float speed,bool face=true)
    {
        speed*=RageSpeedFactor;
        Goal=goal;
        if(Time.time>=nextPath)
        {
            nextPath=Time.time+.32f;
            cornerCount=0;corner=1;
            if(NavMesh.SamplePosition(Pos,out var a,1,NavMesh.AllAreas) && NavMesh.SamplePosition(goal,out var b,1.2f,NavMesh.AllAreas)
               && TrapPaths.Path(this,a.position,b.position,path))cornerCount=path.GetCornersNonAlloc(corners);
        }
        while(corner<cornerCount-1 && Flat(corners[corner]-Pos).magnitude<.32f)corner++;
        Vector3 dir=Flat((corner<cornerCount?corners[corner]:goal)-Pos);
        if(dir.magnitude<.075f)return;
        dir.Normalize();
        var way=dir;
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead)continue;
            var gap=Pos-peer.Pos;
            float near=Size+peer.Size+.48f;
            if(gap.sqrMagnitude>=near*near)continue;
            var push=Flat(gap).normalized*((near-gap.magnitude)*1.8f);
            // Going somewhere with nobody to fight, a peer standing in the way is walked round, not backed away from: the
            // part of the push that points back along the way is turned sideways (it stood still for good where the two
            // cancelled: QC220, a beaten Crystalback whose way to its new seam led past the winner).
            if(PeerSlide && !Target && Vector3.Dot(push,way)<0)
            {
                float strength=push.magnitude;push-=way*Vector3.Dot(push,way);
                push=(push.sqrMagnitude>.0004f?push.normalized:Vector3.Cross(Vector3.up,way)*side)*strength;Slides++;
            }
            dir+=push;
        }
        dir.Normalize();
        if(!Free(dir,.13f))
        {
            stuck+=Time.deltaTime;
            for(int i=1;i<=4;i++)
            {
                var alt=Quaternion.Euler(0,side*35*i,0)*dir;
                if(Free(alt,.18f)){dir=alt;break;}
                alt=Quaternion.Euler(0,-side*35*i,0)*dir;
                if(Free(alt,.18f)){dir=alt;break;}
            }
            if(stuck>1.5f){side=-side;stuck=0;nextPath=0;}
        }
        else stuck=0;
        if(face)Turn(dir,data.turnSpeed);
        Desired=dir*speed*Chill;
        Step(Desired);
    }
    // Balance (play safe): a heavy blow that reached nobody leaves its maker open, and a creature in reach takes the opening
    // at once, without its usual pause between attacks. Trials switch these off to measure the rest.
    public static bool Punishing=true,Circling=true;
    public static int Punished;
    bool Punish(float range,Vector3 dir)
    {
        if(!Punishing || Committed || !Target || !Target.TryGetComponent<CombatController>(out var foe) || !foe.OpenAfterWhiff || !Token())return false;
        if(!Clear(Target.transform.position+Vector3.up*.84f,Target.transform))return false;
        var attack=Pick(range);
        if(attack==null)return false;
        Turn(dir,data.turnSpeed*4);
        Launch(attack);Punished++;
        return true;
    }
    // Another creature of the group is close to the same target.
    bool Busy()
    {
        foreach(var other in group)
            if(other!=this && other.Target==Target && !other.Life.IsDead && Flat(other.Pos-Target.transform.position).magnitude<other.Size+3)return true;
        return false;
    }
    bool Token()
    {
        int n=0;
        foreach(var other in group)
            if(other!=this && other.Target==Target && other.Committed && ++n>=data.concurrent)return false;
        return true;
    }
    void Launch(MonsterStrike attack)
    {
        Enter(HuntState.Prepare);Fresh();Strike=priorMove=attack;attempts++;
        began=Time.time;resolved.Clear();SetOut(attack,0);reuse[attack]=began+attack.Duration+attack.cooldown*RageCooldownFactor;
        warning=SoundWindUp(attack);
        if(attack.defense==Defense.None)AudioCuePlayer.Play("Warning",Eye,Bus.Attacks,.41f,false,27);
    }
    // hand: which side of it they stand on (1 its left, -1 its right), for the blows that reach only one of them.
    MonsterStrike Pick(float range,bool flanks=false,int hand=0)
    {
        MonsterStrike choice=null;
        float total=0;
        foreach(var move in data.attacks)
        {
            if(move.flank!=flanks || hand!=0 && move.side!=0 && move.side!=hand || range<move.minimum || range>move.reach || reuse.TryGetValue(move,out float until) && until>Time.time)continue;
            if(move.advance>0 && !Free(transform.forward,Mathf.Min(move.advance,Mathf.Max(0,range-Size-.6f))))continue;
            if(!Uncluttered(move))continue;
            float w=move.weight*(move==priorMove?.14f:1);
            if(w>0 && Random.value*(total+=w)<w)choice=move;
        }
        return choice;
    }
    void Hunt()
    {
        if(State==HuntState.Return)
        {
            if(Flat(Origin-Pos).magnitude<.42f || Age>12){Enter(HuntState.Idle);nextScan=Time.time+.7f;}
            else Go(Origin,data.speed*.65f);
            return;
        }
        long h0=Mark();if(Time.time>=nextScan)Scan();h0=Mark(6,h0);
        Kin();h0=Mark();
        if(Target && (Target.IsDead || (Pos-Origin).magnitude>Leash || Time.time>lost))
        {
            Target=null;Seen=false;Calm();Enter(HuntState.Return);return;
        }
        Crumb();h0=Mark();
        if(!Target)
        {
            if(Quarrel())return;h0=Mark(9,h0);
            if(Sense()){Mark(10,h0);return;}h0=Mark(10,h0);
            if(Forage()){Mark(11,h0);return;}h0=Mark(11,h0);
            if(Roam()){Mark(12,h0);return;}h0=Mark(12,h0);
            if(State!=HuntState.Patrol && State!=HuntState.Idle)Enter(HuntState.Idle);
            // A restless dungeon wanders sooner and further; a resting one stays put longer. Nothing else about the creature changes.
            float restless=DungeonDirector.Activity;
            if(State==HuntState.Idle && Age>1.7f/restless && data.patrol>0)
            {
                var p=Random.insideUnitCircle*data.patrol*Mathf.Max(1,restless);
                if(p.magnitude<.72f)p=(p.sqrMagnitude>.0001f?p.normalized:Vector2.right)*Mathf.Min(.72f,data.patrol);
                Goal=Origin+new Vector3(p.x,0,p.y);
                if(Flat(Goal-Pos).magnitude<.34f)Goal=Origin-(Goal-Origin);
                Enter(HuntState.Patrol);
            }
            if(State==HuntState.Patrol)
            {
                if(Age>4 || Flat(Goal-Pos).magnitude<.3f)Enter(HuntState.Idle);
                else Go(Goal,data.speed*.37f);
            }
            Mark(13,h0);return;
        }
        // Once begun, an antic is finished, whether or not it still sees them.
        if(State==HuntState.Caper){var off=Flat(Target.transform.position-Pos);Caper(off.magnitude,off.normalized);return;}
        if(Lurk())return;
        // A blow that sweeps its flanks (a tail, a turning body) is for someone beside or behind it, never thrown at someone in front.
        // It needs no sight of them: what stands against its flank is felt.
        if(!Committed && Time.time>=delay && Token())
        {
            var side0=Flat(Target.transform.position-Pos);
            if(side0.magnitude<=Size+2.2f && Vector3.Angle(transform.forward,side0)>60 && Clear(Target.transform.position+Vector3.up*.84f,Target.transform))
            {
                var flank=Pick(side0.magnitude,true,Vector3.Dot(transform.right,side0)<0?1:-1);
                if(flank!=null){Launch(flank);return;}
            }
        }
        if(!Seen)
        {
            if(Scent())return;
            Trail();
            return;
        }
        scentFrom=-1;
        Vector3 diff=Flat(Target.transform.position-Pos),dir=diff.normalized;
        float range=diff.magnitude;
        bool hound=data.Body==Tribe.Hound;
        if(State==HuntState.Alert && Age<.35f){Turn(dir,data.turnSpeed);return;}
        if(Flee(diff,range))return;
        if(Guard(diff,range))return;
        if(Stalk(diff,range))return;
        if(Ambush(diff,range))return;
        Watch(range,dir);
        if(Punish(range,dir) || Caper(range,dir))return;
        if(State==HuntState.Retreat && Age<(hound?.67f:.38f))
        {
            Turn(dir,data.turnSpeed);Go(Pos+transform.right*side-dir*1.4f,data.speed*.57f,false);return;
        }
        float preferred=data.standoff>0?data.standoff:Size+(hound?2.4f:data.Body==Tribe.Brute?1.04f:.83f);
        float available=0;
        foreach(var candidate in data.attacks)
            if(candidate.weight>0 && (!reuse.TryGetValue(candidate,out var when) || Time.time>=when))
                available=Mathf.Max(available,candidate.reach);
        if(range>preferred+.23f || available>0 && range>available && Token() && State!=HuntState.Position)
        {
            if(Charge(range,dir))return;
            Enter(HuntState.Pursue);Go(Target.transform.position+Weave(range,preferred,dir),data.speed);return;
        }
        Turn(dir,data.turnSpeed);
        Enter(HuntState.Position);
        if(Time.time>=delay && Age>(hound?.36f:.06f) && Vector3.Angle(transform.forward,dir)<24 && Token()
            && Clear(Target.transform.position+Vector3.up*.84f,Target.transform))
        {
            var attack=Pick(range);
            if(attack!=null)
            {
                Launch(attack);
                return;
            }
        }
        if(available>0 && Token() && range>available-.14f)
            Go(Target.transform.position,data.speed*.48f,false);
        else if(range>Size+.66f && Age>.29f && Token())Go(Target.transform.position,data.speed*.62f,false);
        // Balance (teamwork): while a packmate keeps the target busy, a Hound works round to the target's back.
        else if(hound && Circling && Busy())Go(Target.transform.position-Flat(Target.transform.forward).normalized*preferred+transform.right*side*.3f,data.speed*.7f,false);
        else if(range<preferred || !Token() || hound)Go(Pos+transform.right*side*1.3f-dir*.16f,data.speed*.36f,false);
    }
    void Attack()
    {
        if(Continue())return;
        var m=Strike;
        float t=AttackTime,lead=Lead(m);
        if(!armorShown && Armored)
        {
            // The moment the blow can no longer be flinched out of is announced, not hidden.
            armorShown=true;
            AudioCuePlayer.Play("Armor",Eye,Bus.Attacks,.46f,false,26);
            HuntCue.Burst(Eye,new Color(.72f,.76f,.84f),12,Vector3.up*.3f);
        }
        bool travels=m.Travels;
        if(travels)
        {
            bool turns=t<m.startup && Target && !m.flank && (Joined==null || t<m.startup-.14f);
            Travel(m.way,WayTime(m,t),t<=m.startup+m.active+Time.deltaTime,!turns?0:Joined==null?m.turn:Mathf.Max(m.turn,data.turnSpeed*.5f));
        }
        if(t<m.startup)
        {
            if(travels)return;
            // In a string it comes round after them faster, until the blow is all but thrown.
            if(Target && !m.flank && (Joined==null || t<m.startup-.14f))Turn(Flat(Target.transform.position-Pos),Joined==null?m.turn:Mathf.Max(m.turn,data.turnSpeed*.5f));
            if(t>m.startup-lead)Step(transform.forward*m.advance/(lead+m.active));
        }
        else if(t<=m.startup+m.active || State==HuntState.Prepare)
        {
            Enter(HuntState.Active);
            if(!travels)Step(transform.forward*m.advance/(lead+m.active));
        }
        else if(t<m.Duration)Enter(HuntState.Recovery);
        else
        {
            bool retreat=data.Body==Tribe.Hound || data.Body==Tribe.Scavenger && attempts%2==0;
            delay=Time.time+(retreat?.71f:data.Body==Tribe.Brute?.58f:.1f)+(Blow-1)*data.breath;
            Enter(retreat?HuntState.Retreat:HuntState.Position);
        }
    }
    // Where the update allocates (section 49.10), measured in the editor on request: temper, knock step, distant, hunt, pose, steps.
    public static bool Probe;public static readonly long[] ProbeBytes=new long[16];
    static long Mark(){
#if UNITY_EDITOR
        return Probe?UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong():0;
#else
        return 0;
#endif
    }
    static long Mark(int slot,long since){
#if UNITY_EDITOR
        if(!Probe)return 0;long now=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();if(now>since)ProbeBytes[slot]+=now-since;return now;
#else
        return 0;
#endif
    }
    void Update()
    {
        if(!Life.IsDead)
        {
            long g0=Mark();TemperTick();g0=Mark(0,g0);
            Desired=Vector3.zero;
            poise=Mathf.Max(0,poise-Time.deltaTime*data.poiseDecay);
            if(Owned)OwnedUpdate();
            else{Step(knock);g0=Mark(1,g0);knock=Vector3.MoveTowards(knock,Vector3.zero,Time.deltaTime*10);
            if(Committed)Attack();
            else if(State==HuntState.Flinch || State==HuntState.Stagger)
            {
                if(Time.time>=resume && !Return())
                {
                    // Getting up from a break, it gathers itself before it strikes again.
                    if(posture.Until>0)delay=Mathf.Max(delay,Time.time+posture.respite);
                    Enter(HuntState.Position);
                }
            }
            else if(!Distant()){g0=Mark(2,g0);Hunt();g0=Mark(3,g0);}
            }
        }
        Velocity=Flat(Pos-prior)/Mathf.Max(Time.deltaTime,.0001f);prior=Pos;
        long g1=Mark();Pose();g1=Mark(4,g1);
        Steps();Mark(5,g1);
    }
    void Pose()
    {
        if(Owned && State!=HuntState.Dead)return;
        if(Committed)
        {
            if(Joined!=null)PoseLinked();else motion.Play(Strike.id,Strike.Shown(AttackTime));
            var at=motion.Point(Strike.socket);
            if(State==HuntState.Active && Target && Target.TryGetComponent<CombatController>(out var foe))
            {
                CombatController.Meet(foe,this);
                if(Strike==null){previous=at;return;}
            }
            if(State==HuntState.Active)Sweep(at);
            previous=at;
            return;
        }
        if(Posing && State!=HuntState.Dead)return;
        if(State==HuntState.Dead)
        {
            if(Age<motion.Length("Death"))motion.Play("Death",Age/motion.Length("Death"));
            else if(!shape.isTrigger)
            {
                motion.Play("Dead",1);
                shape.isTrigger=true;
                GetComponent<Carvable>().EnableCarving();
            }
            return;
        }
        if(State==HuntState.Flinch){motion.Play("Flinch",Age/.31f);return;}
        if(State==HuntState.Stagger)
        {
            float left=resume-Time.time;
            if(!parried)motion.Play("HeavyHit",Age/.6f);
            else if(Age<.34f)motion.Play("Parried",Age/.34f);
            else if(left<.26f)motion.Play("Recover",1-left/.26f);
            else motion.Play("Stunned");
            return;
        }
        if(State==HuntState.Caper){motion.Play(Antic.id,Age/Antic.seconds);return;}
        bool moving=Velocity.magnitude>.1f;
        if(walking!=moving){stop=Time.time;walking=moving;}
        if(State==HuntState.Alert || State==HuntState.Listen || State==HuntState.Warn && !moving)motion.Play("Alert");
        else if(Time.time-stop<.135f)motion.Play(moving?"Start":"Stop",(Time.time-stop)/.135f);
        else if(moving)
        {
            float ratio=Velocity.magnitude/data.speed;
            string gait=Gait(ratio,out float pace);
            motion.Play(gait,-1,Mathf.Clamp(pace>0?Velocity.magnitude/pace:Footfall(ratio),.65f,1.9f));
        }
        else if(Target && Vector3.Angle(transform.forward,Flat(last-Pos))>38)
            motion.Play(Vector3.Dot(transform.right,last-Pos)>0?"TurnRight":"TurnLeft");
        else motion.Play(Target?"Guard":"Idle");
    }
    bool debug;
    void OnGUI()
    {
        if(!Target || !Seen || Life.IsDead || !Target.TryGetComponent<CombatController>(out var player))return;
        debug=player.DebugView;
        var cam=player.GetComponent<PlayerAttack>().playerCamera;
        if(!cam || !cam.enabled)return;
        var screen=cam.WorldToScreenPoint(Pos+Vector3.up*(data.height+.16f));
        if(screen.z<.1f)return;
        float x=screen.x-78,y=Mathf.Max(50,Screen.height-screen.y);
        var saved=GUI.color;var unscaled=GUI.matrix;
        GUIUtility.ScaleAroundPivot(Vector2.one*GameSettings.HudScale,new Vector2(screen.x,y+24));
        if(data.showHealth)
        {
            GUI.Box(new Rect(x,y,156,24),data.title);
            GUI.color=new Color(.95f,.38f,.22f);
            GUI.DrawTexture(new Rect(x+4,y+21,148*Life.HealthPercent,3),Texture2D.whiteTexture);
        }
        GUI.color=saved;
        // A boss with a hall has his on the boss bar.
        if(data.tribe!=Tribe.Colossus || debug)posture.Meter(x+4,y+26,148,debug);
        // Health and posture bars only (section 22): no words over a creature. Armour is heard and seen as it sets in
        // (Attack), an unblockable wind-up glows crimson (UnblockableGlow) and an opening carries the skull (ExecutionMark).
        GUI.color=saved;
        if(debug)
        {
            var info=$"{State} > {Target.name}   HP {Life.CurrentHealth}  poise {poise:F0}/{data.poise}\n"+
                $"{Strike?.id} {AttackTime:F2}   active {Strike?.startup:F2} +{Strike?.active:F2}   CD {Mathf.Max(0,delay-Time.time):F2}\n"+
                $"v {Velocity.magnitude:F1}/{Desired.magnitude:F1}   {player.Phase} active {player.Deflecting} +{player.Deflections} -{player.Misses}";
            GUI.Box(new Rect(x-88,y+50,332,62),info);
        }
        GUI.matrix=unscaled;
    }
    void OnDrawGizmos()
    {
        if(!data || !debug)return;
        Gizmos.color=Color.cyan;
        Gizmos.DrawWireSphere(Eye,data.sight);
        foreach(int sign in new[]{-1,1})Gizmos.DrawRay(Eye,Quaternion.Euler(0,sign*data.fov/2,0)*transform.forward*data.sight);
        var start=Pos;
        for(int i=0;i<cornerCount;i++){Gizmos.DrawLine(start,corners[i]);start=corners[i];}
        if(Strike!=null){Gizmos.color=Color.red;Gizmos.DrawWireSphere(previous,Strike.radius);}
    }
    void Sweep(Vector3 end)
    {
        var m=Strike;
        int count=Physics.OverlapCapsuleNonAlloc(previous,end,m.radius,hits,m.targets,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count && Strike==m;i++)
        {
            var h=hits[i].GetComponentInParent<Health>();
            if(!h || h.IsDead || !(h.TryGetComponent<PlayerAttack>(out _) || Feud && h==Target) || resolved.Contains(h))continue;
            Vector3 p=hits[i].ClosestPoint(end);
            if(!Clear(p,h.transform) || !Clear(h.transform.position+Vector3.up*.8f,h.transform))continue;
            resolved.Add(h);contacts++;
            if(AudioCuePlayer.Enabled(0) && m.effect)Destroy(Instantiate(m.effect,p,Quaternion.identity),2);
            int weight=h==overpowered?Mathf.Max(1,Mathf.RoundToInt(m.damage*carry)):m.damage;
            weight=Mathf.Max(1,Mathf.RoundToInt(weight*StatusBearer.DealtBy(this)*RageDamageFactor));
            int whole=h.CurrentHealth;
            // A blow taken on a raised guard can chip, but only one that gets past the guard opens a wound (bleeding, poison).
            bool guarded=h.TryGetComponent<CombatController>(out var guard) && guard.Guarding;
            h.ReceiveHit(new CombatImpact(transform,p,m.id,data.tribe.ToString(),weight,m.stagger,m.push,m,end-previous));
            Touched(h,h.CurrentHealth<whole,guard && guard.BlockedAt==Time.time);
            if(h.CurrentHealth<whole && !guarded && !h.TryGetComponent<MonsterBrain>(out _))StatusBearer.Bitten(this,h);
        }
    }
}
