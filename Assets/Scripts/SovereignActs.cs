using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// What each kind of beat does while it plays. Every contact is judged from the blade itself (hand to point, swept from
// the last frame to this one) or from a hazard that shows where it is; each body is struck once per beat at most.
public sealed partial class KistaSovereign
{
    readonly HashSet<Health> struck=new();
    LandingMark marked;
    Vector3 priorHand,priorTip,launch,stand;
    float stepScale,launchY,runLeft,spark;
    int released;
    bool cutting,stepped;
    // Where the point of the sword comes down, the floor he leaves from, and what the last landing did to his target.
    public Vector3 Landing {get;private set;}
    public string LastLanding {get;internal set;}="";
    public bool Airborne=>air>.05f;
    public int Sparks {get;private set;}
    public int Counters {get;private set;}
    public int Afterimages {get;private set;}
    public ThroneFracture Fracture {get;private set;}
    public LandingMark Telegraph=>marked;

    // True once for each numbered moment of the beat.
    bool Moment(int index,float at){if(released>=index || Age<at)return false;released=index;return true;}
    void Prepare(RoyalBeat beat)
    {
        Nearest=99;
        switch(beat.motion)
        {
            case RoyalMotion.Drag:Sparks=0;break;
            case RoyalMotion.Rush:
            {
                // One straight line, chosen as he starts to run: as far as they stood, less his reach, and never past cover.
                float want=target?Flat(target.transform.position-transform.position).magnitude-book.rushStop:6;
                runLeft=Mathf.Clamp(want,.4f,book.rushLane);
                break;
            }
            case RoyalMotion.Leap:LastLanding="";launch=transform.position;break;
        }
    }
    bool Halted(RoyalBeat coming)=>coming.motion==RoyalMotion.Leap && !Landable(coming,out _,out _);

    // ---- From one movement to the next.
    readonly List<RoyalBeat> line=new();
    readonly HashSet<RoyalLink> used=new();
    int blows;float settle;
    // What became of the blow he is making, how many he has made without a pause, and what last carried him on.
    public RoyalOutcome Outcome {get;private set;}
    public int Blows=>blows;
    public int Linked {get;private set;}
    public int Catches {get;private set;}
    public RoyalLink Last {get;private set;}
    // Trials only: whether he flows while he is a puppet, and the clip he must go on to if he can.
    [System.NonSerialized] public bool Flow;
    [System.NonSerialized] public string Onward="";
    bool Follow(RoyalBeat beat)
    {
        if(Attack==null)return false;
        var clip=book.Clip(beat.clip);
        return Link(beat,ClipTime(clip,Mathf.Max(0,Age-Time.deltaTime)),ClipTime(clip,Age));
    }
    // Weighs what could grow out of this moment against letting the blow end as it was begun.
    bool Link(RoyalBeat beat,float from,float to)
    {
        if(Puppet && !Flow || awaiting || !target || target.IsDead || DungeonParty.Guest)return false;
        bool now=to<=0;
        int most=Stage==2?book.stringTwo:book.stringOne;
        var way=Flat(target.transform.position-transform.position);float distance=way.magnitude,sum=0;
        bool Open(RoyalLink l)=>l.after==beat.clip && (l.phase==0 || l.phase==Stage) && (now?l.at<=0:l.at>from && l.at<=to)
            && (l.on==Outcome || !now && l.on==RoyalOutcome.Any) && distance>=l.near && distance<=l.far && !used.Contains(l)
            && blows+l.beats.Count(b=>b.strike!="")<=most && (Onward=="" || l.beats[0].clip==Onward)
            // One answer to steel, and one order to the dead, in a string.
            && !line.Take(Beat+1).Any(b=>b.clip==l.beats[0].clip) && (l.beats[0].motion!=RoyalMotion.Cast || RoyalHazard.Count==0)
            && Mathf.Abs(target.transform.position.y-transform.position.y)<1.6f;
        foreach(var l in book.links)if(Open(l))sum+=l.weight;
        if(sum<=0)return false;
        float roll=Random.value*(sum+(Onward!=""?0:Stage==2?book.restraintTwo:book.restraintOne));
        foreach(var l in book.links)
        {
            if(!Open(l) || (roll-=l.weight)>0)continue;
            Go(l);return true;
        }
        return false;
    }
    void Go(RoyalLink l)
    {
        used.Add(l);Last=l;Linked++;
        line.RemoveRange(Beat+1,line.Count-Beat-1);line.AddRange(l.beats);
        openUntil=0;settle=l.blend;
        if(l.caught){Catches++;light.Catch();}
        StartBeat(Beat+1);
        // It takes light with the turn of the blade, not before it.
        if(l.caught)Expect("KingCatch",.12f,.8f,Spot.Guard,Bus.Attacks,40);
    }
    RoyalVoice grind;
    // The shoulder behind the locked blades: whoever is still standing against it is driven back.
    bool Shove()
    {
        light.Blade(0);
        if(Moment(1,.02f)){grind=RoyalVoice.Say("KingAnswer",motion.Point("Guard"),.6f,Bus.Combat,40);HuntCue.Burst(motion.Point("Guard"),new(1,.75f,.4f),8);}
        if(Moment(2,Attack.startup*.45f))HuntCue.Burst(motion.Point("Guard"),new(1,.75f,.4f),5);
        if(Moment(3,Attack.startup))grind.Leave(.2f);
        if(!Active)return true;
        var beat=Now;
        foreach(var body in RoyalHazard.Party().ToList())
        {
            var to=Flat(body.transform.position-transform.position);
            if(struck.Contains(body) || to.magnitude>book.shoveReach || Vector3.Angle(transform.forward,to)>58 || !Clear(body.transform.position+Vector3.up,body))continue;
            struck.Add(body);RoyalVoice.Say("KingArmor",body.transform.position+Vector3.up*1.2f,.85f,Bus.Combat,30);Dust(transform.position,6,.4f);
            Deal(body,body.transform.position+Vector3.up,transform.forward);
            if(Act==null || Now!=beat || Attack==null)return false;
        }
        return true;
    }
    // One blow delivered, and what became of it.
    void Deal(Health body,Vector3 at,Vector3 travel)
    {
        int before=body.CurrentHealth;var beat=Now;
        var fighter=body.GetComponent<CombatController>();
        body.ReceiveHit(new CombatImpact(transform,at,Attack.id,"Sovereign",Attack.damage,Attack.stagger,Attack.push,Attack,travel));
        if(Act==null || Now!=beat || rewinding || Attack==null || Outcome==RoyalOutcome.Parried)return;
        if(fighter && fighter.BlockedAt==Time.time){if(body==target || Outcome==RoyalOutcome.Missed)Outcome=RoyalOutcome.Blocked;}
        else if(body.CurrentHealth<before && (body==target || Outcome==RoyalOutcome.Missed))Outcome=RoyalOutcome.Struck;
        if(body.CurrentHealth<before)Still(.05f);
    }

    // One frame of the beat. False when it started something else (a check, a break, the next beat).
    bool Drive(RoyalBeat beat)
    {
        var was=Mathf.Max(0,Age-Time.deltaTime);
        var clip=book.Clip(beat.clip);
        float at=ClipTime(clip,Age),from=ClipTime(clip,was);
        if(beat.motion==RoyalMotion.Rush)return Rush();
        motion.Play(beat.clip,at/clip.length,1,settle>0?settle:Beat==0?.16f:.09f);
        if(beat.motion==RoyalMotion.Leap)return Leap(beat,clip,at);
        Step(beat.clip,from,at,beat.stretch);
        if(Now==null || Now!=beat)return false;
        // The opening a committed action pays for.
        if(beat.punish>0 && Attack!=null && Age>=Attack.startup+Attack.active)openUntil=Mathf.Max(openUntil,since+Attack.Duration);
        switch(beat.motion)
        {
            case RoyalMotion.Drag:Drag();return true;
            case RoyalMotion.Stance:return Stance();
            case RoyalMotion.Shove:return Shove();
            case RoyalMotion.Fracture:Plant();return true;
            case RoyalMotion.Feint:Procession(true);return true;
            case RoyalMotion.Cast:Cast(beat,at);return Act!=null && Now==beat;
            case RoyalMotion.Channel:Channel();return true;
        }
        if(beat.clip.StartsWith("Procession"))Procession(false);
        return Cut();
    }

    // ---- The blade.
    // How near this blow has come to his target, and when in the blow (read by the trials).
    public float Nearest {get;private set;}=99;
    public float NearestAt {get;private set;}
    // How near the line of the blade has to pass to the line of a body: half a man and half a hand of steel.
    const float Edge=.6f;
    // Under his arms it is the fists and the hilt that arrive, a wider thing than the edge.
    const float Hilt=.75f,Under=1.7f;
    bool Cut()
    {
        Vector3 hand=motion.Point("HandR"),tip=motion.Point("Tip");
        bool going=Attack!=null && Active;
        light.Blade(going?1:Attack!=null && Age<Attack.startup?Mathf.Clamp01(Age/Attack.startup)*.5f:0);
        if(going)
        {
            var beat=Now;
            foreach(var body in RoyalHazard.Party().ToList())
            {
                if(struck.Contains(body))continue;
                var feet=body.transform.position;
                float near=float.MaxValue;
                for(int i=1;i<=6;i++)
                {
                    float u=i/6f;
                    near=Mathf.Min(near,RoyalHazard.Between(Vector3.Lerp(priorHand,hand,u),Vector3.Lerp(priorTip,tip,u),feet+Vector3.up*.35f,feet+Vector3.up*1.6f));
                }
                if(body==target && near<Nearest){Nearest=near;NearestAt=Age;}
                if(near>(Flat(feet-transform.position).magnitude<Under?Hilt:Edge) || !Clear(feet+Vector3.up,body))continue;
                struck.Add(body);
                var centre=feet+Vector3.up;
                var travel=tip-priorTip;
                cutting=true;
                Deal(body,centre,travel);
                cutting=false;
                // A parry may have checked him, wound him back or broken him.
                if(Act==null || Now!=beat || rewinding || Attack==null){priorHand=hand;priorTip=tip;return false;}
                // The guard held: he may lean on it instead of drawing back.
                if(Outcome==RoyalOutcome.Blocked && body==target && Link(beat,0,0))return false;
            }
            if(Attack.clash>0 && !struck.Contains(target) && CombatController.Meet(this,priorHand,priorTip,hand,tip,out float weight))
            {
                Check(weight,RoyalParry.Recoil);
                if(Act==null || Attack==null){priorHand=hand;priorTip=tip;return false;}
            }
        }
        priorHand=hand;priorTip=tip;
        return true;
    }

    // ---- Steps authored into a clip, made real on the floor.
    void Step(string clip,float from,float to,float stretch)
    {
        var steps=book.Clip(clip)?.steps;
        if(steps==null || steps.Length==0)return;
        if(!stepped)
        {
            stepped=true;
            float total=steps.Sum(s=>Mathf.Max(0,s.forward));
            stepScale=1;
            // The empty pass draws him to the length of the thrust that follows, closer or further off as it needs.
            if(target && total>.01f && Now!=null && Now.motion==RoyalMotion.Feint)
                stepScale=Mathf.Clamp((Flat(target.transform.position-transform.position).magnitude-book.thrustFrom)/total,-1.1f,1.4f);
            else if(target && total>.01f && stretch>1)
                stepScale=Mathf.Clamp((Flat(target.transform.position-transform.position).magnitude-book.standNear)/total,.35f,stretch);
        }
        var by=Vector3.zero;
        foreach(var s in steps)
        {
            float w=Ease((to-s.start)/(s.end-s.start))-Ease((from-s.start)/(s.end-s.start));
            if(w>0)by+=(transform.forward*s.forward*stepScale+transform.right*s.right)*w;
        }
        // He does not walk through the man in front of him.
        if(target)
        {
            var way=Flat(target.transform.position-transform.position);float ahead=Vector3.Dot(by,transform.forward);
            if(ahead>0 && Vector3.Angle(way,transform.forward)<50)by-=transform.forward*Mathf.Max(0,ahead-Mathf.Max(0,way.magnitude-book.bodyRoom));
        }
        if(by.sqrMagnitude>1e-8f)Move(by);
    }

    // ---- King's Advance.
    void Drag()
    {
        // The point goes down and begins to crawl along the stone.
        if(Age<.35f || Time.time<spark)return;
        spark=Time.time+Mathf.Lerp(.16f,.05f,Age/1.7f);
        Streak(3);
    }
    void Streak(int count)
    {
        Sparks++;
        var tip=motion.Point("Tip");
        HuntCue.Burst(new Vector3(tip.x,transform.position.y+.05f,tip.z),new(1,.62f,.2f),count,Vector3.up*.6f-transform.forward*.8f);
        if(Sparks==1)RoyalVoice.Say("KingTouch",tip,.55f,Bus.Attacks,50);
    }
    bool Rush()
    {
        // Slow until this moment, and then all of it: he is at full pace within two strides.
        float pace=Mathf.Lerp(.4f,1.45f,Ease(Age/.4f));
        Gait("AdvanceRun",Time.deltaTime/.556f*pace);
        float by=Mathf.Min(book.rushSpeed*pace*Time.deltaTime,runLeft);
        var before=transform.position;
        Move(transform.forward*by);
        runLeft-=by;
        if(Time.time>=spark){spark=Time.time+.03f;Streak(5);}
        if(Age-Time.deltaTime<=0 || Mathf.Repeat(Age,.28f)<Time.deltaTime)Tread(.9f,1);
        // Stopped by a wall, by cover, or by having arrived: the cut comes there.
        bool stopped=Flat(transform.position-before).magnitude<by*.3f;
        if(runLeft>.02f && !stopped && Age<2.4f)return true;
        Advance();
        return false;
    }

    // ---- Royal Reprisal. The flat of the blade across the breastplate: the first true cut to his front is bound and answered.
    bool Stance()
    {
        if(Moment(1,book.guardFrom))HuntCue.Burst(motion.Point("Guard"),new(.85f,.9f,1),5);
        light.Glint(InStance?1.4f:0);
        openUntil=Age>book.guardTo?since+motion.Length("Reprisal")+.35f:0;
        return true;
    }
    bool Provokes(CombatImpact hit)=>(hit.kind=="Sword" || hit.kind=="Box") && hit.source && hit.source.GetComponent<CombatController>()
        && Frontal(hit.source.position,book.guardArc) && Flat(hit.source.position-transform.position).magnitude<book.guardReach;
    void Answer(CombatImpact hit)
    {
        var by=hit.source.GetComponent<Health>();
        if(by){target=by;actor=hit.source.GetComponent<PlayerAttack>()??actor;}
        Counters++;flurry=0;spared=Time.time;
        RoyalVoice.Say("KingAnswer",hit.point,1,Bus.Combat,12);
        HuntCue.Burst(motion.Point("Guard"),new(.75f,.88f,1),16);
        if(hit.source.TryGetComponent<CombatController>(out var fighter))fighter.Stop(.1f);
        var counter=book.Action("Counter");
        Begin(counter);
        Still(book.bind);
    }

    // ---- Thronebreaker. The point goes into the stone harmlessly; the seam runs out ahead and the floor breaks behind it.
    void Plant()
    {
        if(!Moment(1,Attack.startup))return;
        var tip=motion.Point("Tip");
        RoyalVoice.Say("KingPlant",tip,.95f,Bus.Attacks,14);
        Dust(new Vector3(tip.x,transform.position.y,tip.z),12,.7f);
        var origin=new Vector3(tip.x,transform.position.y,tip.z);
        Fracture=ThroneFracture.Run(this,Attack,origin,transform.forward,book.seamSpeed,book.seamLead);
    }

    // ---- Leaps: the Sovereign's Descent and the Falling Kingdom.
    // The ground the point will strike, and where he stands to strike it: level, whole, reachable and under open air.
    bool Landable(RoyalBeat beat,out Vector3 mark,out Vector3 feet)
    {
        mark=feet=default;
        if(!target)return false;
        if(!NavMesh.SamplePosition(target.transform.position,out var g,1.5f,NavMesh.AllAreas))return false;
        mark=g.position;
        var way=Flat(mark-transform.position);
        if(way.sqrMagnitude<.25f)way=transform.forward;
        way.Normalize();
        var plant=book.Clip(beat.clip).plant;
        feet=mark-way*plant.z-Vector3.Cross(Vector3.up,way)*plant.x;
        if(!NavMesh.SamplePosition(feet,out g,.7f,NavMesh.AllAreas) || Mathf.Abs(g.position.y-mark.y)>.3f)return false;
        feet=g.position;
        for(int i=0;i<6;i++)
            if(!NavMesh.SamplePosition(mark+Quaternion.Euler(0,i*60,0)*Vector3.forward*1.3f,out g,.5f,NavMesh.AllAreas) || Mathf.Abs(g.position.y-mark.y)>.35f)return false;
        // The arc itself: nothing solid between here and there at the height he travels.
        for(int i=1;i<8;i++)
        {
            float u=i/8f;
            var at=Vector3.Lerp(transform.position,feet,u)+Vector3.up*(book.leapHeight*Arc(u)+2.6f);
            int n=Physics.OverlapSphereNonAlloc(at,.8f,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int k=0;k<n;k++)if(!near[k].GetComponentInParent<Health>() && !near[k].GetComponentInParent<CharacterController>())return false;
        }
        return true;
    }
    static readonly Collider[] near=new Collider[16];
    // Off the floor quickly, a breath at the top, and down all at once.
    static float Arc(float u)=>u<.42f?1-Mathf.Pow(1-u/.42f,2.2f):u<.66f?1:1-Mathf.Pow((u-.66f)/.34f,1.7f);
    // The Descent: launched, held up there while he gathers the blow, and dropped.
    static float Hang(float u)=>u<.34f?1-Mathf.Pow(1-u/.34f,2.2f):u<.76f?1+.05f*Mathf.Sin((u-.34f)/.42f*Mathf.PI):1-Mathf.Pow((u-.76f)/.24f,1.6f);
    static float Reach(float u)=>u<.62f?.8f*Ease(u/.62f):.8f+.2f*Mathf.InverseLerp(.62f,1,u);
    bool Leap(RoyalBeat beat,RoyalClip clip,float at)
    {
        float lift=clip.lift*Attack.startup/clip.startup;
        if(Moment(1,lift))
        {
            // From here the mark does not move again, whatever they do.
            if(!Landable(beat,out var mark,out stand))
            {
                // Nowhere to come down: he straightens instead of leaping.
                Finish(.5f);return false;
            }
            launch=transform.position;Landing=mark;
            var to=Flat(mark-launch);if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to);
            var wave=Wave();
            marked=LandingMark.Show(this,Attack,Landing,Attack.reach,wave!=null?wave.reach:0,Attack.startup-lift);
            RoyalVoice.Say("KingLeap",launch,1,Bus.Attacks,30,.1f);RoyalVoice.Say("KingMark",Landing,.4f,Bus.Attacks,45);
            Dust(launch,16,.8f);
        }
        if(released==1)
        {
            float u=Mathf.InverseLerp(lift,Attack.startup,Age);
            air=book.leapHeight*(beat.clip=="FallC"?1.55f:beat.clip=="Descent"?1:.62f)*(beat.clip=="Descent"?Hang(u):Arc(u));
            transform.position=Vector3.Lerp(launch,stand,Reach(u))+Vector3.up*air;
        }
        light.Blade(Age<Attack.startup+Attack.active?1:0);
        if(Moment(2,Attack.startup))
        {
            air=0;transform.position=stand;
            marked?.Retire();marked=null;
            Land();
            if(Act==null || Now!=beat)return false;
        }
        if(beat.punish>0 && released>=2)openUntil=Mathf.Max(openUntil,since+Attack.Duration);
        return true;
    }
    // The wave reached someone the blade did not.
    internal void Waved(Health who){if(who==target && LastLanding!="Direct")LastLanding="Wave";}
    MonsterStrike Wave()=>Strike(Attack.id+"Wave");
    void Land()
    {
        var blow=Attack;var wave=Wave();
        RoyalVoice.Say("KingLand",Landing,1,Bus.Attacks,10);if(wave!=null)RoyalVoice.Say("KingWave",Landing,.8f,Bus.Attacks,26);
        for(int i=0;i<6;i++)HuntCue.Burst(Landing+Quaternion.Euler(0,i*60,0)*Vector3.forward*.7f+Vector3.up*.1f,Grit,5,Quaternion.Euler(0,i*60,0)*Vector3.forward*1.6f+Vector3.up*.2f);
        SovereignDust.Land(Landing,Mathf.Max(2.4f,blow.reach*1.3f));
        // The point and the ground it breaks first; the wave after it, and never both on one body.
        foreach(var body in RoyalHazard.Party().ToList())
        {
            float d=Flat(body.transform.position-Landing).magnitude;
            if(d>blow.reach || Mathf.Abs(body.transform.position.y-Landing.y)>1.4f || !Clear(body.transform.position+Vector3.up,body))continue;
            struck.Add(body);
            if(body==target)LastLanding="Direct";
            body.ReceiveHit(new CombatImpact(transform,body.transform.position+Vector3.up,blow.id,"Sovereign",blow.damage,blow.stagger,blow.push,blow,Flat(body.transform.position-Landing)+Vector3.down));
        }
        if(wave!=null)ShockRing.Spread(this,wave,Landing,blow.reach,book.waveSpeed,struck,Stage==2);
    }
}
