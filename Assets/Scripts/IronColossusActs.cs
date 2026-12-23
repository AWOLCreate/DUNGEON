using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What the Colossus does in the fight: he chooses an action from his book (ColossusMoves), and plays its beats one after
// another. A beat is one clip with at most one blow; this file runs the beat, judges its contact from the bones, and cuts
// it short when he is stopped. His root is moved by IronColossusMotor.cs and nothing else.
//   Cold Iron: one deliberate action at a time, then rest.       Uncontained Furnace: a string of one or two burns, and
//   every string ends in its opening, with the shutters clicking open again one by one.
public sealed partial class IronColossus : IHazardOwner
{
    string IHazardOwner.HazardKind=>"Colossus";
    void IHazardOwner.Waved(Health who){RingHits++;}
    ColossusMoves book;
    BossDirector director;
    readonly List<ColossusBeat> line=new();
    readonly Dictionary<ColossusBeat,MonsterStrike> blows=new();
    readonly HashSet<Health> booted=new();
    MonsterStrike boots,ring,strike;
    ColossusBeat beat;
    int index=-1,actions,burnsSpent;
    float beatAt,prior,restUntil,farSince=-1,behindSince=-1,heading;
    bool locked,freed,opened;
    Vector3 aimedAt,priorTip,priorLead,mark,dash;
    LandingMark landing;
    ThroneFracture seam;
    // The action and beat under way, and how long into the beat he is; read by the trials.
    public ColossusAction Act {get;private set;}
    public ColossusBeat Beat=>beat;
    public int BeatIndex=>index;
    public float BeatTime=>beat==null?0:Time.time-beatAt;
    public float ClipTime=>beat==null?0:Clock(beat,BeatTime);
    public bool Hot=>Now is Phase.Uncontained;
    public bool Locked=>beat!=null && locked;
    public Vector3 Mark=>mark;
    public Vector3 Bone(string name)=>Brain.Motion.Point(name);
    public float ClipLength(string clip)=>Brain.Motion.Length(clip);
    public void PlayClip(string clip,float at,float speed=1,float blend=.1f)=>Brain.Motion.Play(clip,at,speed,blend);
    public ThroneFracture Seam=>seam;
    public LandingMark Landing=>landing;
    public int Burns {get;private set;}
    public int BurnsInString=>burnsSpent;
    public int Jams {get;private set;}
    public int Slumps {get;private set;}
    public int Strings {get;private set;}
    public int RingHits {get;private set;}
    public int BootHits {get;private set;}
    public int CapHits {get;private set;}
    // Trials: he does only what he is told, and says what he did.
    [System.NonSerialized] public bool Puppet;
    public event System.Action<string> Said;
    void Say(string what)=>Said?.Invoke(what);
    MonsterStrike Move(string id)=>System.Array.Find(Brain.data.attacks,a=>a.id==id);
    void ActsReady()
    {
        book=ColossusMoves.Live;
        director=new BossDirector{burst=2,breath=book.breath,maxHazards=99};
        foreach(var a in book.actions)if(a.weight>0)
        {
            var o=director.Add(a.id,a.phase,a.near,a.far,a.cooldown,a.weight,a.phase==1?book.rest:book.reposition.x);
            o.ultimate=a.ultimate;
        }
        boots=Move("ColossusBoots");ring=Move("ColossusRing");
        Brain.Owned=true;
        FlowReady();
        Brain.Answer=m=>{if(beat==null || m!=strike)return (true,1);bool on=Aside();return (beat.stops && !on,beat.pressure);};
    }
    // ---- Timing ----
    // Where in its clip a beat is. A held wind-up waits at one moment; everything after it comes later by as much.
    static float Clock(ColossusBeat b,float t)=>b.hold<=0 || t<=b.holdAt?t:t<b.holdAt+b.hold?b.holdAt:t-b.hold;
    static float When(ColossusBeat b,float at)=>b.hold>0 && at>=b.holdAt?at+b.hold:at;
    float LengthOf(ColossusBeat b)=>b.cut>0?b.cut:b.length>0?b.length:book.Clip(b.clip).length+b.hold;
    public float LockTime(ColossusBeat b)=>When(b,b.lockAt);
    MonsterStrike Blow(ColossusBeat b)
    {
        if(b.strike=="")return null;
        if(blows.TryGetValue(b,out var s))return s;
        // His own copy, so that a held wind-up is announced for as long as it is held.
        s=JsonUtility.FromJson<MonsterStrike>(JsonUtility.ToJson(Move(b.strike)));s.cue=Move(b.strike).cue;s.effect=Move(b.strike).effect;
        s.startup+=b.hold;s.turn=0;s.advance=0;s.cooldown=0;
        return blows[b]=s;
    }
    // ---- One frame of the fight, in either phase ----
    void Fight()
    {
        if(Brain.State is HuntState.Flinch or HuntState.Stagger){Reel();return;}
        if(reeling){reeling=false;Regain();}
        if(beat!=null){Drive();return;}
        Between();
    }
    void Watching()
    {
        if(Brain.Target)return;
        var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        if(prey)Brain.Quarry(prey,prey.transform.position);
    }
    Vector3 To(Health h)=>Flat(h.transform.position-transform.position);
    void Between()
    {
        Watching();
        var foe=Brain.Target;
        if(!foe){Stand();return;}
        float d=To(foe).magnitude;
        farSince=d>book.farFrom?farSince<0?Time.time:farSince:-1;
        behindSince=Vector3.Angle(transform.forward,To(foe))>90 && d<6?behindSince<0?Time.time:behindSince:-1;
        if(Puppet || Time.time<restUntil || DungeonParty.Guest){Stand();return;}
        if(!Still){Pursue(foe);return;}
        // The first thing the woken furnace does is the Rush, with a longer tell, once there is a lane for it.
        if(Hot && !opened)
        {
            var first=book.Action("Rush");
            if(d>=first.near && d<=first.far && Mathf.Abs(Off(foe.transform.position,first.beats[0].aim))<=first.angle && Lane(foe,first.beats[0],false))
            {opened=true;director.Note("Rush",first.cooldown);Begin(first);return;}
            Pursue(foe);return;
        }
        var pick=director.Choose(Hot?2:1,d,0,Party().Count(),o=>Fits(book.Action(o.id),foe,d),o=>Lean(o.id,foe));
        if(pick!=null){hemmed=false;faced=0;Begin(book.Action(pick.id));return;}
        Pursue(foe);
    }
    float Lean(string id,Health foe)=>id=="Rush" && farSince>=0 && Time.time-farSince>=book.farFor?book.farLean:1;
    // Degrees he would have to turn (right positive) for a blow that lands so far to his right to come down on a place.
    float Off(Vector3 place,float right)
    {
        var to=Flat(place-transform.position);float d=to.magnitude;
        return Vector3.SignedAngle(transform.forward,to,Vector3.up)-Mathf.Asin(Mathf.Clamp(right/Mathf.Max(.01f,d),-.95f,.95f))*Mathf.Rad2Deg;
    }
    // enter: carried into it from another blow, so far into its wind-up. He has that much less time to come round, and need not be facing them yet.
    bool Fits(ColossusAction a,Health foe,float d,float enter=-1)
    {
        if(a.below>0 && Brain.Life.HealthPercent>=a.below)return false;
        var first=a.beats.First(b=>b.strike!="" || b.work==ColossusWork.Dash);
        var at=foe.transform.position;
        if(enter<0 && Vector3.Angle(transform.forward,To(foe))>a.angle)return false;
        float left=first.lockAt-Mathf.Max(0,enter);
        // He has to be able to come round onto his aim before it is fixed.
        if(first.track>0 && first.work is not (ColossusWork.Dash or ColossusWork.Stomp or ColossusWork.Hook) && Mathf.Abs(Off(at,first.aim))>first.track*left+3)return false;
        switch(a.id)
        {
            case "Stomp":
                Boot(at,out var bone,out float aside,out float gap);
                // Turned onto them, it comes down as far out as it stands from him; behind him he can only slide back.
                if(Followed && gap<=book.bootRadius+book.body)return true;
                return Mathf.Abs(aside)<=first.track*left && Mathf.Abs(d-(bone=="FootL"?new Vector2(1.83f,.81f):new Vector2(1.65f,.6f)).magnitude)<=book.bootRadius+book.body;
            case "Haul":return Course(transform.forward,d-3.4f)>=d-3.6f;
            case "Rush":case "LastShift":return Lane(foe,first,true);
            case "Hook":return Passed(foe);
            case "Crosscut":return Dash(at,out var way,out _) && Course(way,5)>=4.9f && Swung(way);
            case "Vault":return Landable(at,first,out _,out _);
            case "Backdraft":return !Crowded(at) && Course(-transform.forward,4.5f)>3;
        }
        return true;
    }
    // On his right, and where a spin of the hammer can come round to them.
    bool Passed(Health foe)=>To(foe).magnitude is >2.5f and <7.6f && Vector3.SignedAngle(transform.forward,To(foe),Vector3.up) is >35 and <172;
    // The hammer goes ahead of him in a Crosscut's jump: its lane has to be clear as well.
    bool Swung(Vector3 way){var cap=transform.position+way*2+Vector3.up*1.6f;return !Brain.Masonry(cap,cap,1,way,9.2f,out _);}
    bool Followed=>behindSince>=0 && Time.time-behindSince>=book.behindFor;
    // Someone within reach of a backward jet: he does not throw himself onto them.
    bool Crowded(Vector3 but)=>Party().Any(h=>{var l=transform.InverseTransformPoint(h.transform.position);return l.z<-.5f && l.z>-book.backdraftClear-1.5f && Mathf.Abs(l.x)<4;});
    // Which boot comes down on a place: how far he would have to turn for it, and how far off it lands if he only slides back.
    void Boot(Vector3 at,out string bone,out float aside,out float gap)
    {
        float l=Off(at,-1.83f),r=Off(at,1.65f);
        bone=transform.InverseTransformPoint(at).x<0?"FootL":"FootR";aside=bone=="FootL"?l:r;
        var lands=transform.TransformPoint(bone=="FootL"?new Vector3(-1.83f,0,.81f):new Vector3(1.65f,0,.6f));
        float back=Mathf.Clamp(Vector3.Dot(at-lands,-transform.forward),0,book.slideBack);
        gap=Flat(at-(lands-transform.forward*back)).magnitude;
    }
    // Trials and the developer page.
    public bool Command(string id)
    {
        var a=book.Action(id);
        if(a==null || beat!=null || !(Now is Phase.Fighting or Phase.Uncontained) || Brain.State is HuntState.Flinch or HuntState.Stagger)return false;
        Watching();if(!Brain.Target)return false;
        Begin(a);return true;
    }
    // Whether he would begin it from where he stands, cooldowns aside.
    public bool Would(string id)
    {
        Watching();var a=book.Action(id);var foe=Brain.Target;if(a==null || !foe)return false;
        float d=To(foe).magnitude;return d>=a.near && d<=a.far && Fits(a,foe,d);
    }
    // The trials have had their own way with him: he starts choosing afresh.
    public void Restarted(){opened=true;Settling=false;restUntil=0;}
    // Tests may fix the library to one action.
    public void Only(string id){foreach(var o in director.options)o.weight=id==null?book.Action(o.id).weight:o.id==id?1:0;}

    // ---- A string ----
    void Begin(ColossusAction a)
    {
        Act=a;Strings++;actions++;burnsSpent=0;
        line.Clear();line.AddRange(a.beats);
        if(a.id=="Stomp")
        {
            Boot(Brain.Target.transform.position,out var bone,out _,out _);
            var b=a.beats.First(x=>x.strike.EndsWith(bone[^1].ToString()));line.Clear();line.Add(b);
        }
        // The first Rush after the restart: the same beat with its wind-up held.
        if(Hot && a.id=="Rush" && Settling && !Puppet){Settling=false;var slow=JsonUtility.FromJson<ColossusBeat>(JsonUtility.ToJson(line[0]));slow.holdAt=.42f;slow.hold=book.firstHold;line[0]=slow;}
        Brain.KeepTarget=true;
        index=-1;Say("action "+a.id);
        Next();
    }
    public bool Settling {get;private set;}
    // Spent, with the furnace open: venting, stuck with the cap in the floor, or folded. And the same after a Rush or a jam.
    // As he was when the frame began: a blow heavy enough to rock him still finds the furnace open.
    bool spent;
    public bool Exhausted=>Hot && (folded || beat!=null && (beat.work is ColossusWork.Vent or ColossusWork.Jam || beat.work is ColossusWork.Piston or ColossusWork.Vault && Brain.State==HuntState.Recovery));
    public bool ChargeSpent=>Hot && beat!=null && (beat.work==ColossusWork.Jam || beat.work==ColossusWork.Vent && Act!=null && (Act.id=="Rush" || Act.ultimate));
    void Next()
    {
        var was=beat;
        if(was!=null){EndBeat();if(was.work==ColossusWork.Rush)After(was);}
        if(++index>=line.Count){Finish();return;}
        Play(line[index]);
    }
    void Play(ColossusBeat b)
    {
        beat=b;beatAt=Time.time-b.enter;prior=b.enter>0?b.enter:-1;locked=freed=false;booted.Clear();strike=Blow(b);
        heading=transform.eulerAngles.y;priorTip=priorLead=Vector3.zero;mark=dash=Vector3.zero;
        if(strike!=null && !Brain.Throw(strike)){strike=null;beat=null;Cut("no quarry");return;}
        if(strike!=null)Brain.Ahead(b.enter);
        FlowBeat(b);
        if(b.work is ColossusWork.Vent or ColossusWork.Jam || b.opening>0 && b.work is ColossusWork.Piston or ColossusWork.Vault)Refuel(b);
        if(b.work==ColossusWork.Vent){release=1;pressure=0;}
        if(b.work==ColossusWork.Vent)AudioCuePlayer.Play("ColossusSteam",Brain.Motion.Point("Core"),Bus.Combat,.5f,false,40);
        Say("beat "+b.clip);
        Drive();
    }
    void EndBeat()
    {
        Burning=false;coast=Vector3.zero;
        if(strike!=null && Brain.Strike==strike)Brain.Halt();
        strike=null;beat=null;
    }
    void Finish()
    {
        EndBeat();
        // A longer string takes a longer breath.
        int more=Mathf.Max(0,flow.Blows-1);flow.End();
        Say("rest");
        bool hot=Hot;var a=Act;Act=null;index=-1;line.Clear();Brain.KeepTarget=false;opened|=hot;
        // Rest between two cold actions, longer after every second one; hot he only looks for his next line.
        restUntil=Time.time+(hot?Random.Range(book.reposition.x,book.reposition.y):(actions%2==0?book.breath:book.rest)+more*.25f);
        if(hot && fuel<8)fuel=8;
        stand=0;
    }
    // Everything that was to follow is off. Hot, he still has to breathe: the string goes to its opening.
    void Cut(string why)
    {
        Say("cut "+why);
        bool vent=Hot && burnsSpent>0;
        EndBeat();line.Clear();index=-1;
        if(vent && !Brain.Life.IsDead){line.Add(Opening());Next();return;}
        Finish();
    }
    ColossusBeat Opening()
    {
        var own=Act?.beats.LastOrDefault(b=>b.work==ColossusWork.Vent);
        return own??book.Action("Rush").beats.Last(b=>b.work==ColossusWork.Vent);
    }
    // What a Rush turns into depends on where it left them: the Hook for someone it passed on his hammer side.
    void After(ColossusBeat rush)
    {
        var foe=Brain.Target;
        bool side=foe && Passed(foe);
        if(Act.ultimate)
        {
            // Left on his claw side: straight to the pause.
            if(!side)line.RemoveAll(b=>b.work==ColossusWork.Hook);
            return;
        }
        if(burnsSpent>1 || !foe)return;
        if(side){line.Insert(index+1,book.Action("Hook").beats[0]);return;}
        var back=book.Action("Backdraft");
        if(!Puppet && director.Ready("Backdraft") && Fits(back,foe,To(foe).magnitude) && To(foe).magnitude<back.far){director.Note("Backdraft",back.cooldown);line.Insert(index+1,back.beats[0]);}
    }
    // ---- He is stopped: a break, a parry, a flinch ----
    bool reeling,folded;float reeledAt;ColossusBeat reeledFrom;
    void Reel()
    {
        if(!reeling)
        {
            reeling=true;flow.End();reeledAt=Time.time;folded=Brain.posture.Broken;reeledFrom=beat;
            Say(folded?"break":"reel");
            // The jet is out at once and nothing he had begun lands late; his weight carries him a little further.
            if(strike!=null || folded)
            {
                coast=Speed*.5f;Burning=false;strike=null;beat=null;line.Clear();index=-1;
                RoyalHazard.ClearAll();landing=null;seam=null;pulls.Clear();
            }
            if(folded && Hot){Refuel(null);}
        }
        else if(!folded && Brain.posture.Broken){folded=true;Say("break");if(Hot)Refuel(null);}
        if(coast.sqrMagnitude>.01f){Shift(coast*Time.deltaTime,false,out _);coast=Vector3.MoveTowards(coast,Vector3.zero,Time.deltaTime*50);}
        float t=Time.time-reeledAt;
        if(folded){Brain.Motion.Play("Stunned",-1,1,.3f);return;}
        string pre=Hot?"Breach":"";
        if(Brain.State==HuntState.Flinch){Brain.Motion.Play(pre+"Flinch",t/Brain.Motion.Length(pre+"Flinch"),1,.05f);return;}
        if(Brain.ReelHeavy){Brain.Motion.Play(pre+"HeavyHit",t/.6f,1,.05f);return;}
        // Parried. The rake's wrist is caught on the floor; anything else jolts him back.
        if(reeledFrom!=null && reeledFrom.work==ColossusWork.Rake)Brain.Motion.Play("ColossusRakeJam",t/Brain.Motion.Length("ColossusRakeJam"),1,.08f);
        else if(t<.8f)Brain.Motion.Play(pre+"Recoil",t/.8f,1,.06f);
        else Brain.Motion.Play(Hot?"BreachIdle":"Idle",-1,1,.3f);
    }
    // On his feet again. After a break he gets up; after a parry in the second half the string's opening still follows.
    void Regain()
    {
        coast=Vector3.zero;stand=0;
        bool harmless=beat!=null;
        if(folded)
        {
            folded=false;
            if(due)return;
            line.Clear();line.Add(Hot?hotUp:coldUp);index=-1;burnsSpent=0;Act??=book.Action(Hot?"Rush":"Hammer");Next();
            return;
        }
        if(harmless)return;
        if(Hot && Act!=null){line.Clear();line.Add(Opening());index=-1;Next();}
        else Finish();
    }
    static readonly ColossusBeat coldUp=new(){clip="Recover",work=ColossusWork.Recover},hotUp=new(){clip="BreachRecover",work=ColossusWork.Recover};

    // ---- One frame of a beat ----
    void Drive()
    {
        var b=beat;
        float t=Time.time-beatAt,c=Clock(b,t),from=prior<0?-1:Clock(b,prior);
        bool first=prior<0;float was=Mathf.Max(0,from);
        // A blow the brain has put away for any reason but its end is over.
        if(strike!=null && !freed && Brain.Strike!=strike && t<strike.Duration-.001f){Cut("blow lost");return;}
        float lockAt=LockTime(b);
        if(!locked)
        {
            if(b.track>0)Aim(b,Mathf.Min(t,lockAt)-Mathf.Max(0,prior));
            if(t>=lockAt){locked=true;Fix(b);Say("lock");}
        }
        if(!Travel(b,was,c,t))return;
        float length=book.Clip(b.clip).length;
        Brain.Motion.Play(b.clip,b.length>0?Mathf.Lerp(b.from/length,1,t/b.length):c/length,1,b.blend>0?.0001f:index==0?.16f:.12f);
        // Moments, by the clip's own clock.
        bool Past(float at)=>c>=at && (from<at || first && at<=0);
        if(b.snapAt>=0 && Past(b.snapAt))Snap();
        Burning=false;
        foreach(var burn in b.burns)
        {
            if(Past(burn.start-.3f))AudioCuePlayer.Play("ColossusWhine",Brain.Motion.Point("HammerJet"),Bus.Attacks,.85f,false,30);
            if(Past(burn.start)){Fire(burn);}
            if(c>=burn.start && c<burn.end && !freed)Burning=true;
            if(Past(burn.end) && !freed)Spend(burn);
        }
        Moments(b,Past,c);
        if(!Contacts(b,c))return;
        Brain.OwnedContact();
        if(strike!=null && !freed && Brain.Strike!=strike && t<strike.Duration-.001f)return;
        prior=t;
        if(Onward(b,t))return;
        if(t>=LengthOf(b))Next();
    }
    // The aim is fixed: from here nothing the target does turns him.
    void Fix(ColossusBeat b)
    {
        heading=transform.eulerAngles.y;
        var foe=Brain.Target;aimedAt=foe?foe.transform.position:transform.position+transform.forward*8;
        if(b.work==ColossusWork.Vault)
        {
            Landable(aimedAt,b,out mark,out dash);
            landing=LandingMark.Show(this,Move(b.strike),mark,book.vaultMark,0,Move(b.strike).startup-b.lockAt,HazardTone.Crimson);
        }
        if(b.work==ColossusWork.Piston)
        {
            mark=Floored(transform.TransformPoint(new Vector3(.63f,0,3.91f)));
            landing=LandingMark.Show(this,Move(b.strike),mark,1.2f,0,1.2f-b.lockAt,HazardTone.Crimson);
        }
    }
    Vector3 Floored(Vector3 p){p.y=transform.position.y;return p;}
    // Sounds and marks that belong to one instant.
    void Moments(ColossusBeat b,System.Func<float,bool> Past,float c)
    {
        var m=Brain.Motion;
        switch(b.work)
        {
            case ColossusWork.Cap:
                if(Past(.80f))Thud("FootL",.5f);
                if(Past(1.23f))Impact(m.Point("HammerTip"),30,1);
                if(Past(1.95f) || Past(2.2f))Click("ColossusClunk",m.Point("HammerTip"),.5f);
                break;
            case ColossusWork.Sweep:
                if(Past(.5f))Click("ColossusClunk",m.Point("HammerTip"),.5f);
                if(c>.95f && c<1.6f)Grind(m.Point("HammerTip"));
                break;
            case ColossusWork.Rake:
                if(c>.8f && c<1.05f)Grind(m.Point("ClawTip"));
                if(Past(.93f))Click("ColossusScrape",m.Point("ClawTip"),.6f);
                break;
            case ColossusWork.Stomp:
                // Two clicks from the raised boot: the second is the lock.
                if(Past(.25f) || Past(.5f))Click("ColossusClick",m.Point(Move(b.strike).socket),.7f);
                if(Past(.85f))Impact(m.Point(Move(b.strike).socket),22,.8f);
                break;
            case ColossusWork.Fault:
                if(Past(.8f))Thud("FootL",.5f);
                if(Past(book.seamAt))
                {
                    var from=Floored(m.Point("HammerTip"));var way=Flat(aimedAt-from);
                    // It runs on ahead of the cap: whoever has come in under his arms is behind it.
                    if(way.sqrMagnitude<.5f)way=transform.forward;
                    way=Quaternion.Euler(0,Mathf.Clamp(Vector3.SignedAngle(transform.forward,way,Vector3.up),-35,35),0)*transform.forward;
                    seam=ThroneFracture.Run(this,Move(b.strike),from,way,book.seamSpeed,book.seamLead,HazardTone.Stone);
                    Ruptures++;Impact(from,20,.7f);
                }
                break;
            case ColossusWork.Haul:
                if(Past(.45f))Click("ColossusChain",m.Point("Chest"),.6f);
                if(Past(1f)){Thud("FootR",1);Tremor.Emit(transform.position,18,transform);}
                if(Past(1.65f) || Past(2.05f))Thud("FootL",.8f);
                break;
            case ColossusWork.Hook:
                if(Past(.3f)){Click("ColossusSlap",m.Point("ClawTip"),.8f);HuntCue.Burst(Floored(m.Point("ClawTip"))+Vector3.up*.1f,new Color(.55f,.5f,.44f),8,Vector3.up);}
                break;
            case ColossusWork.Piston:
                if(Past(1.2f))
                {
                    Impact(m.Point("HammerTip"),34,1);landing=Clear(landing);
                    ShockRing.Spread(this,ring,mark,book.ringFrom/.55f,book.ringSpeed,new HashSet<Health>(Party().Where(Brain.Struck)),false);
                }
                break;
            case ColossusWork.Dash:
                if(Past(1.15f))Thud("FootR",.7f);
                break;
            case ColossusWork.Vault:
                if(Past(2f)){Impact(m.Point("HammerTip"),40,1);landing=Clear(landing);}
                break;
            case ColossusWork.Knock:
                if(Past(.03f)){Click("ColossusKnock",m.Point("Core"),.9f);Kick(1);}
                break;
            case ColossusWork.Rush:
                if(c>1.45f && c<1.89f)Grind(m.Point("ClawTip"));
                break;
        }
    }
    static LandingMark Clear(LandingMark m){if(m && m.gameObject.activeSelf)m.Retire();return null;}
    void Click(string cue,Vector3 at,float gain)=>AudioCuePlayer.Play(cue,at,Bus.Attacks,gain,false,30);
    void Thud(string bone,float gain)
    {
        var at=Floored(Brain.Motion.Point(bone));
        AudioCuePlayer.Play("ColossusStep",at,Bus.Footfalls,gain,false,40);
        Tremor.Emit(at,8*gain,transform);
    }
    void Impact(Vector3 at,float tremor,float gain)
    {
        at=Floored(at);Tremor.Emit(at,tremor,transform);Jolt(tremor*.035f);
        AudioCuePlayer.Play("ColossusImpact",at,Bus.Combat,.85f*gain,false,15);
        for(int i=0;i<8;i++){var d=Quaternion.Euler(0,i*45,0)*Vector3.forward;HuntCue.Burst(at+d*.8f+Vector3.up*.1f,new Color(.55f,.5f,.44f),2,d*1.5f+Vector3.up*.7f);}
    }
    float grindAt;
    void Grind(Vector3 at)
    {
        if(Time.time<grindAt)return;grindAt=Time.time+.05f;
        HuntCue.Burst(at.y<transform.position.y+1.4f?Floored(at)+Vector3.up*.05f:at,new Color(1,.72f,.35f),2,Vector3.up*.5f-Speed*.05f);
    }

    // ---- Contacts. Each blow is judged from the bones that carry it, swept from the last frame to this one ----
    bool Near(Health h,Vector3 a,Vector3 b,float radius)
    {
        var feet=h.transform.position;
        return RoyalHazard.Between(a,b,feet+Vector3.up*.3f,feet+Vector3.up*1.5f)<=radius+book.body;
    }
    bool Seen(Health h)=>Brain.Clear(h.transform.position+Vector3.up,h.transform);
    // How near this blow has come to his quarry, for the trials.
    public float Nearest {get;private set;}=99;
    // False when a blow was answered in a way that ended the beat.
    bool Contacts(ColossusBeat b,float c)
    {
        Boots(b,c);
        if(strike==null || freed)return true;
        var m=Brain.Motion;var tip=m.Point(strike.socket);
        if(b.inset!=0)tip-=Flat(tip-transform.position).normalized*b.inset;
        var before=priorTip==Vector3.zero?tip:priorTip;priorTip=tip;
        bool sweeping=b.work is ColossusWork.Sweep or ColossusWork.Crosscut or ColossusWork.Hook;
        if(Brain.State!=HuntState.Active){Nearest=99;return true;}
        foreach(var h in Party().ToList())
        {
            bool hit;var travel=tip-before;
            switch(b.work)
            {
                case ColossusWork.Fault:hit=false;break;
                case ColossusWork.Stomp:{var f=Floored(tip);hit=Flat(h.transform.position-f).magnitude<=book.bootRadius+book.body+.05f && h.transform.position.y-f.y<1.2f;travel=Vector3.down;break;}
                case ColossusWork.Haul:
                {
                    // The lowered forearm and shoulder: a bar across his front at the height of a man.
                    var mid=transform.position+transform.forward*2.5f+Vector3.up;var side=transform.right;
                    hit=Near(h,mid-side*2.3f,mid+side*1.2f,.6f);travel=transform.forward;break;
                }
                case ColossusWork.Vault:{var f=Floored(mark);hit=Flat(h.transform.position-f).magnitude<=book.vaultMark && h.transform.position.y-f.y<2;travel=Vector3.down;break;}
                case ColossusWork.Piston or ColossusWork.Cap:hit=Near(h,before,tip,strike.radius);travel=Vector3.down;break;
                default:hit=Near(h,before,tip,strike.radius);break;
            }
            if(h==Brain.Target){var feet=h.transform.position;Nearest=Mathf.Min(Nearest,RoyalHazard.Between(before,tip,feet+Vector3.up*.3f,feet+Vector3.up*1.5f));}
            if(hit && !Brain.Struck(h) && Seen(h))
            {
                var own=strike;var was=beat;
                if(!Brain.Land(h,h.transform.position+Vector3.up,travel,own))continue;
                CapHits++;Say("hit");
                Carried(b,h);
                if(beat!=was || Brain.Strike!=own)return false;
            }
            else if(sweeping && !Brain.Struck(h))
            {
                // The drum and the shaft only shove: out of their way, along with them.
                var a=m.Point("HammerJet");var feet=h.transform.position+Vector3.up;
                if(RoyalHazard.Between(a,tip,feet,feet+Vector3.up*.4f)<.9f+book.body)Push(h,Flat(h.transform.position-transform.position).normalized*-5*Time.deltaTime);
            }
        }
        return true;
    }
    // What a blow does to where they stand: the rake drags them in, the haul throws them back even off a guard.
    void Carried(ColossusBeat b,Health h)
    {
        if(h.IsDead)return;
        var c=h.GetComponent<CombatController>();
        if(b.work==ColossusWork.Rake && Brain.Strike==strike && !(c && c.BlockedAt==Time.time))Pull(h,-To(h).normalized*book.dragBy,.3f);
        if(b.work==ColossusWork.Haul && Brain.Strike==strike)Pull(h,transform.forward*book.throwBy,.35f);
    }
    readonly List<(Health who,Vector3 by,float from,float until)> pulls=new();
    void Pull(Health h,Vector3 by,float over)=>pulls.Add((h,by,Time.time,Time.time+over));
    void Pulls()
    {
        for(int i=pulls.Count-1;i>=0;i--)
        {
            var p=pulls[i];
            if(!p.who || p.who.IsDead || Time.time>=p.until+Time.deltaTime){pulls.RemoveAt(i);continue;}
            float all=p.until-p.from,now=Mathf.Clamp01((Time.time-p.from)/all),was=Mathf.Clamp01((Time.time-Time.deltaTime-p.from)/all);
            Push(p.who,p.by*(now*(2-now)-was*(2-was)));
        }
    }
    static void Push(Health h,Vector3 by){if(h && !h.IsDead && by.sqrMagnitude>1e-8f && h.TryGetComponent<CharacterController>(out var c) && c.enabled)c.Move(by);}
    // The boots are three metres across: whoever stands where one comes is pushed aside. Only a Rush makes that hurt.
    void Boots(ColossusBeat b,float c)
    {
        if(Brain.Motion==null)return;
        bool rushing=b!=null && b.work==ColossusWork.Rush && Speed.magnitude>3;
        foreach(var h in Party().ToList())
        {
            var at=h.transform.position;
            if(at.y-transform.position.y>2.2f)continue;
            foreach(var bone in new[]{"FootL","FootR"})
            {
                var foot=Brain.Motion.Point(bone);
                if(foot.y-transform.position.y>2.4f)continue;
                var gap=Flat(at-foot);float over=book.bootRadius+book.body-gap.magnitude;
                if(over<=0)continue;
                if(rushing && boots!=null && !Brain.Struck(h) && booted.Add(h) && Seen(h))
                {
                    BootHits++;Say("boots");
                    h.ReceiveHit(new CombatImpact(transform,at+Vector3.up,boots.id,"Colossus",boots.damage,boots.stagger,boots.push,boots,transform.forward));
                }
                var way=gap.sqrMagnitude>.01f?gap.normalized:transform.right;
                if(rushing)
                {
                    // Aside, not along: nobody is carried down the hall on his toes.
                    var across=Vector3.Cross(Vector3.up,Speed.normalized);float side=Vector3.Dot(way,across);
                    way=across*(side>=0?1:-1);
                }
                Push(h,way*Mathf.Min(over,(rushing?20:book.bootPush)*Time.deltaTime));
            }
        }
    }
}
