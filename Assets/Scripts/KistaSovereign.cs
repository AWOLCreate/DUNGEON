using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// The Last Sovereign of Kista, Guardian of the Forgotten Throne. What he decides and how he moves; the actions themselves
// are data (SovereignMoves), their blows are in Regent.asset, and the files beside this one hold the rest of him:
//   SovereignActs       what each kind of beat does while it plays (cuts, leaps, rushes, fractures, castings)
//   SovereignAwakening  the turn of the fight at half his health
//   SovereignLight      what glows: visor, sapphire, socket, flames, the spectral edge
//   KistaArmor          where he can be struck and what a blow is worth
//   KistaSovereignFinish, KistaFall, KistaReset, KistaSeal, KistaBanner
public sealed partial class KistaSovereign:MonoBehaviour
{
    public EnemyPosture posture=new(3);
    public Health Life {get;private set;}
    public string Phase {get;private set;}="Throne";
    // The blow he is making now, if this beat has one, and how long it has run (a hit-stop holds the clock).
    public MonsterStrike Attack {get;private set;}
    public float Age=>Time.time-since;
    public bool Active=>Attack!=null && Age>=Attack.startup && Age<Attack.startup+Attack.active;
    // The action and beat in progress.
    public RoyalAction Act {get;private set;}
    public int Beat {get;private set;}
    public RoyalBeat Now=>Act!=null && Beat<line.Count?line[Beat]:null;
    public bool Busy=>Act!=null;
    public string Playing=>motion?.Clip;
    // Open to be punished: the end of a committed action, or a break.
    public bool Opening=>Time.time<openUntil;
    public bool InStance=>Phase=="Reprisal" && Age>=book.guardFrom && Age<book.guardTo;
    public SovereignMoves Book=>book;
    public string Status=>$"next {next-Time.time:F2} target {(target?target.name:"none")} act {Act?.id} beat {Beat} phase {Phase}";
    // Trials only: when set, he does only what he is told and the director stays quiet.
    [System.NonSerialized] public bool Puppet;
    [System.NonSerialized] public BossDirector director;
    public MonsterMotion Motion=>motion;
    public SovereignLight Light=>light;

    MonsterDefinition data;
    public SovereignCape Cape {get;private set;}
    SovereignCape[] cloth;
    public SovereignMusic Music {get;private set;}
    SovereignMoves book;
    MonsterMotion motion;
    SovereignLight light;
    Transform hall;
    KistaWorld world;
    CapsuleCollider hull;
    PlayerAttack actor;
    Health target;
    GameObject figure;
    float since,next,openUntil,nextTarget,nextFlinch;
    bool invited,paid,opened,aimed;
    readonly HashSet<string> shown=new();

    MonsterStrike Strike(string id)=>string.IsNullOrEmpty(id)?null:System.Array.Find(data.attacks,a=>a.id==id);
    static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
    static float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}

    public void Bind(KistaWorld w,Transform room,MonsterDefinition d)
    {
        // Phase X milestone 27: a variant fights with its own copy of his moves (BossVariants).
        d=BossVariants.Prepare(d,w,out var variant);
        data=d;world=w;hall=room;book=SovereignMoves.Live;
        awakeningThreshold=book.awakening;posture.duration=book.breakSeconds;
        director=Build();
        actor=DungeonParty.Local<PlayerAttack>();
        if(actor)target=actor.GetComponent<Health>();
        figure=Instantiate(d.prefab,transform,false);
        motion=new MonsterMotion(figure,d);
        Life=gameObject.AddComponent<Health>();Life.ConfigureState(d.hp,d.hp,false);
        // Polished steel is not painted red where it is struck: it flashes there (SovereignLight.Struck). And there is no man in it to cry out.
        Life.Flashes=false;Life.Cry=null;
        Life.Died+=Die;Life.Impact+=React;
        light=SovereignLight.On(figure);Life.Impact+=i=>light.Struck(i.point,i.damage);
        Remains(d);
        Shape();
        cloth=figure.GetComponentsInChildren<SovereignCape>();Cape=System.Array.Find(cloth,c=>!c.fore);
        // The hull only keeps bodies apart: narrower than his legs, so blows reach the real regions (Shape).
        Music=SovereignMusic.Under(this);
        hull=gameObject.AddComponent<CapsuleCollider>();hull.height=4.9f;hull.radius=.38f;hull.center=Vector3.up*2.45f;
        hull.enabled=false;
        Enter("Throne");
        for(int i=0;i<7;i++)motion.Play("Throne",0);
        // Already beaten in this plan (a reload): he lies where he sat, with nothing more to give.
        if(w.plan.defeated){paid=true;Fallen=true;light.Out();}
        Seat();
        foreach(var c in cloth)c.Bind(this,motion);
        Gaze=SovereignGaze.On(this,motion);
        if(!w.plan.defeated)BossVariants.Attach(gameObject,"kista",w,variant).Wrap();
    }
    void Enter(string name)
    {
        Phase=name;since=Time.time;Attack=null;Act=null;Beat=0;
        marked?.Retire();marked=null;
        struck.Clear();released=0;armorShown=false;rewinding=false;light?.Blade(0);light?.Glint(0);
    }
    void OnDestroy()
    {
        KistaWorld.RoyalSurge=0;
        if(Awakening)AudioCuePlayer.Quiet(0);
    }

    // ---- Being challenged, and rising.
    internal void Invite(PlayerAttack candidate)
    {
        if(Phase!="Throne" || !Inside(candidate.transform.position,sealMargin))return;
        invited=true;actor=candidate;target=candidate.GetComponent<Health>();
        Challenge();
    }
    public void Challenge()
    {
        if(!invited || Phase!="Throne" || world.plan.defeated || !actor.GetComponent<CombatController>().CanInteract)return;
        world.plan.awake=true;Enter("Rise");opened=false;
    }
    int cue;
    bool Mark(float at){if(Age<at || cue>=Mathf.RoundToInt(at*100))return false;cue=Mathf.RoundToInt(at*100);return true;}
    // The two lights behind his visor wake, the fingers close, he leans on the sword to stand, pulls it free, and steps off.
    void Rise()
    {
        float length=motion.Length("Rise");
        if(Age<Time.deltaTime*1.5f)cue=0;
        motion.Play("Rise",Age/length);
        light.Eyes=Mathf.SmoothStep(0,1,(Age-.12f)/.7f);
        if(Mark(.1f))AudioCuePlayer.Play("Arise",transform.position,Bus.Voices,.93f);
        if(Mark(.78f))AudioCuePlayer.Play("SovereignPlate",motion.Point("HandR"),Bus.Footfalls,.6f);
        if(Mark(1.3f)){AudioCuePlayer.Play("SovereignPlate",transform.position,Bus.Footfalls,.8f);Dust(transform.position-transform.forward*.6f+Vector3.up*2.2f,10,.7f);}
        if(Mark(1.95f))Dust(transform.position+Vector3.up*2.6f,14,.9f);
        if(Mark(2.6f))
        {
            var tip=motion.Point("Tip");
            AudioCuePlayer.Play("Scrape",tip,Bus.Attacks,.75f);
            HuntCue.Burst(new Vector3(tip.x,transform.position.y+.1f,tip.z),new(1,.62f,.25f),12,Vector3.up);
        }
        if(Mark(3.32f))Tread(1,1.3f);
        float was=Age-Time.deltaTime;
        Step("Rise",was,Age,1);
        if(Age>=length)
        {
            hull.enabled=true;Volumes.enabled=true;Enter("Idle");next=Time.time+.35f;
        }
    }
    void Tread(float gain,float dust)
    {
        AudioCuePlayer.Play("SovereignStep",transform.position,Bus.Footfalls,gain);
        Dust(transform.position,Mathf.RoundToInt(8*dust),.5f*dust);
    }
    static readonly Color Grit=new(.5f,.46f,.41f);
    static void Dust(Vector3 at,int count,float lift){HuntCue.Burst(at+Vector3.up*.08f,Grit,count,Vector3.up*lift);SovereignDust.Stir(at,Mathf.CeilToInt(count*.4f),lift);}

    // ---- Starting and running an action.
    // Starts one named action (or the action that opens with a named blow) now, as if it were his choice, facing his target.
    public void Command(string id)
    {
        var a=book.Action(id);int beat=0;
        // A blow by its own name: the action that carries it, from that beat on.
        if(a==null){a=System.Array.Find(book.actions,x=>x.beats.Any(b=>b.strike==id));if(a!=null)beat=System.Array.FindIndex(a.beats,b=>b.strike==id);}
        // One that only ever follows another: on its own, for the trials and the developer panel.
        var alone=a==null?System.Array.Find(book.links,x=>x.beats.Any(b=>b.clip==id))??System.Array.Find(book.links,x=>x.beats.Any(b=>b.strike==id)):null;
        if(alone!=null)a=new RoyalAction{id=id,title="",phase=0,rest=.5f,beats=alone.beats};
        if(a==null)return;
        var to=target?Flat(target.transform.position-transform.position):transform.forward;
        if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to);
        Begin(a,beat);
    }
    public void Unleash(string id)=>Command(id);
    public void SkipOpening()=>opened=true;
    void Begin(RoyalAction a,int beat=0)
    {
        Enter(a.id);
        line.Clear();line.AddRange(a.beats);used.Clear();blows=0;settle=0;
        Act=a;shown.Add(a.id);openUntil=0;AttackCount++;
        StartBeat(beat);
    }
    public int AttackCount {get;private set;}
    void StartBeat(int index)
    {
        Beat=index;var beat=Now;
        since=Time.time;Attack=Strike(beat.strike);struck.Clear();Outcome=RoyalOutcome.Missed;if(Attack!=null)blows++;released=0;armorShown=false;rewinding=false;
        Phase=Attack!=null?Attack.id:beat.clip;
        if(beat.motion==RoyalMotion.Stance)Phase="Reprisal";
        stepped=false;priorHand=motion.Point("HandR");priorTip=motion.Point("Tip");
        if(beat.retarget && DungeonParty.Host){var aim=director.Aim(transform.position,RoyalHazard.Party());if(aim){target=aim;actor=aim.GetComponent<PlayerAttack>()??actor;}}
        Prepare(beat);
        if(Attack!=null)AudioCuePlayer.Play(Attack.blockable?"Sweep":"Decree",transform.position,Bus.Attacks,.74f);
    }
    // Where his authored clip is after this long: each part of the blow stretches with the numbers in Regent.asset.
    float ClipTime(RoyalClip c,float age)
    {
        if(Attack==null || c.startup<=0)return Mathf.Min(age,c.length);
        float s=Attack.startup,a=Attack.active,r=Mathf.Max(.01f,Attack.recovery);
        if(age<s)return age/s*c.startup;
        if(age<s+a)return c.startup+(age-s)/Mathf.Max(.001f,a)*c.active;
        return Mathf.Lerp(c.startup+c.active,c.length,(age-s-a)/r);
    }
    float BeatLength(RoyalBeat b)=>Attack!=null?Attack.Duration:motion.Length(b.clip);
    void Run()
    {
        var beat=Now;
        if(rewinding)
        {
            // The first cut was turned aside: the blade runs back along its own path and winds into the return.
            motion.Play("Rewind",Age/motion.Length("Rewind"));
            if(Age>=motion.Length("Rewind"))Advance();
            return;
        }
        // Held for a blink where blades met.
        if(Time.time<stillUntil){since+=Time.deltaTime;return;}
        if(Age<beat.lockAt && Age>=beat.trackFrom)Track(beat.track);
        if(!Drive(beat))return;
        if(Act==null || Now!=beat || Follow(beat))return;
        if(Age>=BeatLength(beat)){settle=0;Advance();}
    }
    // The next beat of the action, or the end of it.
    void Advance()
    {
        var a=Act;
        if(a==null)return;
        if(Beat+1<line.Count && !awaiting && !Halted(line[Beat+1])){StartBeat(Beat+1);return;}
        Finish(a.rest);
    }
    void Finish(float rest)
    {
        Enter("Idle");aimed=false;
        next=Time.time+Mathf.Max(rest,director.Recovery);
    }
    void Track(float speed)
    {
        if(!target || speed<=0)return;
        var to=Flat(target.transform.position-transform.position);
        if(to.sqrMagnitude>.04f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),speed*Time.deltaTime);
    }
    // Whom he has chosen, and the turn of his helm after them.
    public Health Watched=>target;
    public SovereignGaze Gaze {get;private set;}
    float stillUntil;
    void Still(float seconds)=>stillUntil=Mathf.Max(stillUntil,Time.time+seconds);

    // ---- Answers to what is done to him.
    public void Parry(MonsterStrike move)
    {
        // Only his own blade meeting steel: a crescent turned aside in flight does not recoil on him.
        if(!cutting || move!=Attack || Act==null)return;
        Check(Now.pressure,Now.parried);
    }
    // His blade was stopped: a perfect guard, or a weapon that met it with enough weight behind it.
    void Check(float pressure,RoyalParry answer)
    {
        Checks++;
        if(posture.Add(posture.parry*pressure,motion.Point("Core"))){Break();return;}
        Outcome=RoyalOutcome.Parried;
        if(answer!=RoyalParry.Rewind && Now!=null && Link(Now,0,0))return;
        switch(answer)
        {
            case RoyalParry.Recoil:Enter("Recoil");break;
            case RoyalParry.Rewind:Still(.05f);rewinding=true;Attack=null;since=Time.time;break;
            default:Still(.12f);break;
        }
    }
    public int Checks {get;private set;}
    bool rewinding;
    void Break()
    {
        // Whatever he had begun in the hall ends with his footing.
        RoyalHazard.ClearAll();
        Enter("Break");pierced=-1;
        flurry=0;openUntil=posture.Until;
        AudioCuePlayer.Play("SovereignPlate",transform.position,Bus.Footfalls,.9f);
    }
    void React(CombatImpact impact)
    {
        if(Life.IsDead || !hull.enabled || Awakening || posture.Broken)return;
        if(InStance && Provokes(impact)){Answer(impact);return;}
        var by=impact.source?impact.source.GetComponent<CombatController>():null;
        if(by && Frontal(impact.source.position,80))
        {
            if(Time.time-flurryAt>2.2f)flurry=0;
            flurry++;flurryAt=Time.time;
        }
        if(Press(impact,by))Break();
        else if(Act!=null)Withstand(impact);
        else if((Phase=="Idle") && Time.time>nextFlinch && by && impact.damage+impact.stagger*10>=interrupt){Enter("Hit");nextFlinch=Time.time+4;}
    }
    // Posture from a blow. A heavy one while he gathers himself after a committed attack counts for more.
    bool Press(CombatImpact hit,CombatController by)
    {
        if(!by)return false;
        bool heavy=by.ComboIndex<0,late=Act!=null && Attack!=null && Age>=Attack.startup+Attack.active;
        float amount=(heavy?posture.heavy:posture.light)*by.PostureScale*(hit.pressure>0?hit.pressure:1);
        if(heavy && late)amount*=book.heavyInRecovery;
        return posture.Press(amount,hit.point);
    }
    bool Frontal(Vector3 from,float half)=>Vector3.Angle(transform.forward,Flat(from-transform.position))<half;
    int flurry;float flurryAt;

    // ---- Every frame.
    bool awaiting;
    void Update()
    {
        Seal();
        Wipe();
        if(Fallen && !Life.IsDead){motion.Play("Death",1);return;}
        if(Life.IsDead)
        {
            Fall();
            return;
        }
        Settle();
        // The first time he survives the threshold, once: the turn waits for the blow in progress and for an earned break.
        if(Stage==1 && !awaiting && Phase!="Throne" && Phase!="Rise" && Life.HealthPercent<=awakeningThreshold)awaiting=true;
        if(Awakening){Transition();return;}
        if(Life.Invulnerable)Life.Invulnerable=false;
        light.Tick(this);
        if(Phase=="Throne"){invited=false;return;}
        if(DungeonParty.Host && Act==null && Time.time>=nextTarget && (!target || target.IsDead || Stage==1))
        {
            nextTarget=Time.time+1.7f;
            actor=DungeonParty.Nearest(transform.position);
            target=actor?actor.GetComponent<Health>():null;
        }
        if(!target || target.IsDead)
        {
            // Nobody to fight: the action is dropped, not frozen.
            if(DungeonParty.Host && Act!=null){Enter("Idle");nextTarget=0;}
            if(Phase=="Idle")motion.Play(Rest,-1,1,.35f);
            if(Phase!="Break" && Phase!="Recover")return;
        }
        if(RunManager.Instance && RunManager.Instance.EnemiesTemporarilyDisabled)return;
        invited=target && Inside(target.transform.position,sealMargin);
        posture.Tick();
        ShowArmor();
        Watch();
        switch(Phase)
        {
            case "Rise":Rise();return;
            case "Break":Broken();return;
            case "Recoil":
            case "Recover":
            case "Hit":
                motion.Play(Phase,Age/motion.Length(Phase),1,.07f);
                if(Age>=motion.Length(Phase)){bool up=Phase=="Recover";Enter("Idle");aimed=false;next=Time.time+(up?posture.respite:Stage==2?.25f:.45f);}
                return;
        }
        if(Act!=null){Run();return;}
        if(awaiting){Awaken();return;}
        Roam();
    }
    string Rest=>Stage==2?"Unbound":"Idle";

    // ---- Between actions: he walks the player down, keeps his point toward them, and chooses.
    float strafe=1,strafeUntil,turned;
    void Roam()
    {
        Phase="Idle";
        if(!target){motion.Play(Rest,-1,1,.3f);return;}
        var pt=hall.InverseTransformPoint(target.transform.position);
        // Whoever is sealed in with him is his, the mouth of the doorway included.
        if(!Bound(target) && (Mathf.Abs(pt.x)>19.4f || Mathf.Abs(pt.z)>29.4f)){motion.Play(Rest,-1,1,.3f);return;}
        if(!aimed && Time.time>=next && !DungeonParty.Guest)
        {
            aimed=true;
            var party=RoyalHazard.Party().ToList();
            if(party.Count>1 && director.Aim(transform.position,party) is Health aim && aim){target=aim;actor=aim.GetComponent<PlayerAttack>()??actor;}
        }
        var delta=Flat(target.transform.position-transform.position);
        float distance=delta.magnitude,angle=distance>.05f?Vector3.SignedAngle(transform.forward,delta,Vector3.up):0;
        float rate=Stage==2?165:120;
        // Turning on the spot shows in the feet; a walk turns him as he goes.
        if(Mathf.Abs(angle)>38 || turned>Time.time && Mathf.Abs(angle)>8)
        {
            if(Mathf.Abs(angle)>38)turned=Time.time+.25f;
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),rate*Time.deltaTime);
            Gait(angle>0?"TurnR":"Turn",Time.deltaTime*(Stage==2?1.4f:1.05f));
            return;
        }
        if(distance>.2f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),rate*.75f*Time.deltaTime);
        if(Time.time>=next && !Puppet && !DungeonParty.Guest && Decide(distance))return;
        bool sees=Clear(target.transform.position+Vector3.up);
        if(distance>(Stage==2?book.standNear+.7f:book.standFar) || !sees){Approach(distance,sees);return;}
        if(distance<book.standNear*.62f){Walk(-transform.forward,book.backSpeed);return;}
        if(Time.time>=strafeUntil){strafeUntil=Time.time+Random.Range(1.1f,2.2f);strafe=Random.value<.15f?0:Random.value<.6f?1:-1;}
        if(strafe==0){motion.Play(Rest,-1,1,.3f);return;}
        Walk((transform.right*.55f+transform.forward*.45f*(distance>book.standNear?1:0))*strafe,book.sideSpeed*.71f);
    }
    Vector3 goal;float pathAt;NavMeshPath route;
    void Approach(float distance,bool sees)
    {
        if(Time.time>=pathAt)
        {
            pathAt=Time.time+.23f;route??=new NavMeshPath();
            goal=target.transform.position;
            // The next turn of the way that is not already under his feet.
            if(NavMesh.CalculatePath(transform.position,target.transform.position,NavMesh.AllAreas,route))
                foreach(var c in route.corners)if(Flat(c-transform.position).sqrMagnitude>.35f*.35f){goal=c;break;}
        }
        var to=Flat(goal-transform.position);
        if(to.sqrMagnitude<.0025f){motion.Play(Rest,-1,1,.3f);return;}
        to.Normalize();
        // Short diagonal steps on the way in, rather than one straight line.
        if(sees && distance>5 && Stage==1)to=Quaternion.Euler(0,Mathf.Sin(Time.time*1.1f)*17,0)*to;
        Walk(to,Stage==2?book.strideSpeed:book.marchSpeed);
    }
    float cycle;string gait;
    void Gait(string clip,float share)
    {
        if(gait!=clip){gait=clip;cycle=0;}
        float before=cycle;cycle=Mathf.Repeat(cycle+share,1);
        motion.Play(clip,cycle,1,.2f);
        // A heel comes down at the start of the cycle and half-way through it.
        if(cycle<before || before<.5f && cycle>=.5f)
        {
            bool step=clip=="March" || clip=="Stride";
            if(step)Tread(.8f,Stage==2?.8f:.6f);
            else AudioCuePlayer.Play("SovereignPlate",transform.position,Bus.Footfalls,.5f);
        }
    }
    static readonly (string clip,float speed,float length)[] gaits={("March",2.6f,1.2f),("Stride",4.3f,.911f),("Sidestep",1.2f,1.111f),("Backstep",1.9f,1.111f)};
    void Walk(Vector3 way,float speed)
    {
        way=Flat(way);if(way.sqrMagnitude<.001f){motion.Play(Rest,-1,1,.3f);return;}
        way.Normalize();
        float ahead=Vector3.Dot(way,transform.forward),side=Vector3.Dot(way,transform.right);
        int g=Mathf.Abs(side)>.6f && speed<2.4f?2:ahead<-.5f?3:Stage==2?1:0;
        Move(way*speed*Time.deltaTime);
        // Feet and floor agree: the clip advances by the distance covered.
        Gait(gaits[g].clip,speed*Time.deltaTime/(gaits[g].speed*gaits[g].length)*(g==2 && side<0?-1:1));
    }
    // Along the floor only: stopped by walls, by the edge of the dais, and by anyone standing in the way.
    void Move(Vector3 by)
    {
        var from=transform.position-Vector3.up*air;
        var to=from+by;
        foreach(var h in RoyalHazard.Party())
        {
            var gap=Flat(h.transform.position-to);
            if(gap.magnitude<1.05f && Vector3.Dot(gap,by)>0 && Mathf.Abs(h.transform.position.y-from.y)<2.5f)
            {
                var away=Flat(from-h.transform.position).normalized;
                by-=Vector3.Project(by,away);to=from+by;
            }
        }
        // Standing on the very edge of the floor (a lunge that ended at a pillar), every step would count as blocked: off it first.
        if(NavMesh.FindClosestEdge(from,out var near,NavMesh.AllAreas) && near.distance<.02f){var off=Flat(near.normal).normalized*.03f;from+=off;to+=off;}
        if(NavMesh.Raycast(from,to,out var edge,NavMesh.AllAreas))
        {
            // Along the wall with whatever is left of the step.
            var n=Flat(edge.normal).normalized;var left=Flat(to-edge.position);var start=edge.position+n*.02f;
            left-=n*Mathf.Min(0,Vector3.Dot(left,n));to=start+left;
            if(NavMesh.Raycast(start,to,out var second,NavMesh.AllAreas))to=second.position;
        }
        if(NavMesh.SamplePosition(to,out var ground,.9f,NavMesh.AllAreas))transform.position=ground.position+Vector3.up*air;
    }
    // How far his feet are above the floor: only while he leaps, and coming down after a leap was cut short.
    float air;
    void Settle()
    {
        if(air<=0 || Now!=null && Now.motion==RoyalMotion.Leap && !Life.IsDead)return;
        float was=air;air=Mathf.Max(0,air-14*Time.deltaTime);
        var under=transform.position-Vector3.up*was;
        if(NavMesh.SamplePosition(under,out var ground,4,NavMesh.AllAreas))under=ground.position;
        transform.position=under+Vector3.up*air;
        if(air<=0)Tread(1,2);
    }
    bool Clear(Vector3 end)=>Clear(end,target);
    bool Clear(Vector3 end,Health who)
    {
        var src=transform.position+Vector3.up*1.7f;
        return !Physics.Linecast(src,end,out var h,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || h.collider.GetComponentInParent<Health>()==who || h.collider.transform.IsChildOf(transform);
    }

    // ---- Choosing.
    BossDirector Build()
    {
        var d=new BossDirector();
        foreach(var a in book.actions)
        {
            if(a.weight<=0)continue;
            var o=d.Add(a.id,a.phase,a.near,a.far,a.cooldown,a.weight,a.rest);
            o.ultimate=a.ultimate;
        }
        return d;
    }
    bool Decide(float distance)
    {
        director.burst=Stage==2?book.burstTwo:book.burstOne;director.breath=Stage==2?book.breathTwo:book.breathOne;
        // His first answer after rising is one that can be read: a plain cut near, the dragging advance from afar.
        if(!opened)
        {
            var first=book.Action(distance>5?"Advance":"Decree");
            if(first!=null && distance<=first.far && Fits(first)){opened=true;director.Note(first.id,first.cooldown);Begin(first);return true;}
            if(distance>5)return false;
            opened=true;
        }
        var party=RoyalHazard.Party().Count();
        var o=director.Choose(Stage,distance,0,party,x=>Fits(book.Action(x.id)),x=>Lean(book.Action(x.id),distance));
        if(o==null)return false;
        Begin(book.Action(o.id));
        return true;
    }
    // Whether an action can be done from here at all: angle, sight, floor, cover, and nothing dangerous still running.
    bool Fits(RoyalAction a)
    {
        if(a==null || !target || Life.HealthPercent>a.below+.0001f)return false;
        var to=Flat(target.transform.position-transform.position);
        if(Vector3.Angle(transform.forward,to)>a.angle)return false;
        if(a.after!="" && !shown.Contains(a.after))return false;
        if(a.sight && !Clear(target.transform.position+Vector3.up))return false;
        if(a.major && RoyalHazard.Dangerous)return false;
        switch(a.beats[0].motion)
        {
            case RoyalMotion.Drag:
                // A clear, level lane all the way: no blind charges.
                return !NavMesh.Raycast(transform.position,transform.position+to,out _,NavMesh.AllAreas) && Mathf.Abs(target.transform.position.y-transform.position.y)<1.6f;
            case RoyalMotion.Leap:return Landable(a.beats[0],out _,out _);
            case RoyalMotion.Fracture:return Mathf.Abs(target.transform.position.y-transform.position.y)<1.6f;
        }
        return true;
    }
    Vector3 seenAt;float seenWhen,retreat;
    // What he makes of what he can see: a retreat, a string of blows to his front, his own last strength.
    float Lean(RoyalAction a,float distance)
    {
        float w=1;
        if(a.id=="Reprisal")w*=flurry>=3 && Time.time-flurryAt<2.5f?6:.6f;
        if(a.id=="Advance" && retreat>1.6f)w*=1.8f;
        if(Stage==2 && a.phase==0)w*=.7f;
        if(a.id=="Coronation")w*=shown.Contains("Coronation")?1:4;
        return w;
    }
    void Watch()
    {
        if(!target || Time.time<seenWhen)return;
        float dt=Time.time-seenWhen+.25f;seenWhen=Time.time+.25f;
        float before=Flat(seenAt-transform.position).magnitude,now=Flat(target.transform.position-transform.position).magnitude;
        retreat=Mathf.Lerp(retreat,(now-before)/dt,.5f);seenAt=target.transform.position;
    }
}

public sealed partial class KistaWorld
{
    public KistaSovereign King {get;private set;}
    partial void CreateKing(Transform hall)
    {
        var body=new GameObject("The Last Sovereign of Kista");
        body.transform.SetParent(transform,false);
        body.transform.SetPositionAndRotation(hall.TransformPoint(0,2,23.93f),Quaternion.LookRotation(-hall.forward));
        King=body.AddComponent<KistaSovereign>();
        King.Bind(this,hall,Resources.Load<MonsterDefinition>("Kista/Regent"));
    }
}
