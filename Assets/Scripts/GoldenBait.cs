using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 45: the Golden Bait archway, the signature overnight ambush.
//
// Built by AmbushDirector from a planned site (AmbushDirector.BaitSite): a traversable doorway whose room side has a valid
// overhead hide (TrapAnchors.OverheadHide: headroom above the arch, sight of the bait spot), a climb line beside it, safe
// landing floor and a bait spot just beyond the opening. On it:
//   - a beam over the arch on the room side (something to crouch on and grip), a rope down to the climb line, claw scrapes
//     up the wall, rope fibres and scuffed tracks below (fresh evidence of the night's work);
//   - one genuine spoil from the group's territory, moved (never copied) to the bait spot, with a glint. Its identity is the
//     spoil's own name, kept in AmbushLedger; it is the same world object, so taking it takes the real thing;
//   - one or more hiders on the beam (AmbushPerch) and, when the group has the members, a flanker posted further in
//     (AmbushPost), who also acts as lookout and signals the hiders.
// While it waits it gives itself away to an attentive player: grit falls when a hider shifts its weight (its shadow moves
// with it), a foot hangs over the beam, a whisper now and then when someone is near, the scrapes and the rope.
// The drop: a hider that perceives a target (sight from the beam, or a body close enough to hear) drops when the target is
// in the landing zone, or stooping at the bait, or has just taken it, and is not watching the beam (looting overrides);
// never while distracted by a noise elsewhere. A flanker's signal removes its hesitation. Hiders let go one at a time.
// Counterplay: looking up at a hider (or lighting it, or approaching from the room side where it sits in plain view)
// exposes the setup; striking or shooting a hider knocks it down (interrupting the drop); a noise thrown elsewhere draws its
// eye; walking away leaves it waiting; taking the bait from afar tells it the game is up. Exposed, a hider with a target
// in reach drops anyway, otherwise it climbs down and its group fights or falls back, by its numbers and morale.
// Every outcome is written to AmbushLedger and the encounter is never rebuilt.
public sealed class GoldenBait : MonoBehaviour
{
    public enum Phase { Waiting, Sprung, Exposed, Defeated, Spent }
    public static readonly List<GoldenBait> All=new();
    public string id="",tile="";
    public Phase Now {get;private set;}=Phase.Waiting;
    public ScavGroup Group {get;private set;}
    public LootItem Bait {get;private set;}
    public string BaitName {get;private set;}="";
    public Vector3 BaitSpot {get;private set;}
    public Vector3 Door {get;private set;}
    public Vector3 Inward {get;private set;}
    public Vector3 ZoneCentre=>Door+Inward*1.6f;
    public readonly List<AmbushPerch> hiders=new();
    public readonly List<AmbushPost> flankers=new();   // every post of the crew: flanker, rear guard, lookout
    public readonly List<AmbushPost> rearGuards=new(),lookouts=new();
    public readonly List<string> log=new();
    public Vector3 Fallback {get;set;}
    public int Drops {get;private set;}
    public int Signals {get;private set;}
    public int LookoutSignals {get;private set;}
    public int Distractions {get;private set;}
    public int NoLanding {get;private set;}
    public int Whispers {get;private set;}
    public int Spotted {get;private set;}
    public string SpottedBy {get;private set;}="";
    public string ExposedHow {get;private set;}="";
    public bool BaitTaken {get;private set;}
    public string BaitTakenBy {get;private set;}="";
    public float LastDropAt {get;private set;}=-99;
    public ParticleSystem Dust {get;private set;}
    // Why the last waiting frame did not drop (debug; the trial prints it).
    public string Why {get;private set;}=""; 
    public AmbushDirector.BaitSite Site {get;private set;}
    readonly Dictionary<AmbushPerch,float> spotTime=new();
    float nextClue,signalledAt=-99,nearSince=-1;
    bool approached;
    int day;
    void OnEnable(){All.Add(this);Stimulus.Raised+=Heard;}
    void OnDisable(){All.Remove(this);Stimulus.Raised-=Heard;}
    void Note(string line){log.Add(line);Debug.Log("AMBUSH bait "+id+": "+line);}
    AmbushLedger.Encounter Record=>AmbushLedger.Find(id);

    // ---- Building ------------------------------------------------------------------------------------------------------
    public static GoldenBait Build(KistaWorld w,ScavGroup g,AmbushDirector.BaitSite s,string encounter,int day)
    {
        var o=new GameObject("Golden Bait "+encounter);o.transform.SetParent(w.transform,true);o.transform.position=s.door;
        var gb=o.AddComponent<GoldenBait>();
        gb.id=encounter;gb.tile=s.tile;gb.Group=g;gb.Site=s;gb.Door=s.door;gb.Inward=s.inward;gb.day=day;
        var up=Vector3.up;
        float beamTop=5.25f;
        // The hider crouches on the room edge of a narrow beam; the hide screens the passage edge.
        var perch=s.door+s.inward*.62f+up*beamTop;
        // The beam over the arch, wide enough to reach over the climb line.
        float span=s.width+2.4f;
        AmbushSigns.Beam(o.transform,s.door+s.inward*.45f+up*(beamTop-.13f),s.side,s.inward,span,.6f);
        float ceiling=s.room>=0 && s.room<w.plan.rooms.Count?w.plan.rooms[s.room].height:beamTop+2;
        AmbushSigns.Screen(o.transform,s.door+s.inward*.17f+up*beamTop,s.side,s.inward,s.width+.8f,Mathf.Clamp(ceiling-beamTop-.08f,.9f,1.7f));
        var climbFoot=s.climbFoot;
        float sign=Vector3.Dot(climbFoot-s.door,s.side)>=0?1:-1;
        var ropeTop=s.door+s.inward*.55f+s.side*sign*(s.width*.5f+.9f)+up*(beamTop-.2f);
        AmbushSigns.Line(o.transform,ropeTop,new Vector3(ropeTop.x,climbFoot.y+.05f,ropeTop.z));
        AmbushSigns.Fibres(o.transform,new Vector3(ropeTop.x,climbFoot.y,ropeTop.z),encounter.GetHashCode());
        AmbushSigns.Scrapes(o.transform,new Vector3(ropeTop.x,climbFoot.y,ropeTop.z)-s.inward*.4f,s.inward,beamTop,encounter.GetHashCode()+1);
        AmbushSigns.Tracks(o.transform,climbFoot,s.door+s.inward*1.4f,encounter.GetHashCode()+2);
        gb.Dust=AmbushSigns.Dust(o.transform,perch);
        // The bait: the genuine spoil, moved to the spot just beyond the opening, with a glint.
        gb.Bait=s.loot;gb.BaitName=s.loot?s.loot.name:"";
        gb.BaitSpot=s.bait;
        if(s.loot)
        {
            s.loot.transform.position=s.bait+up*.12f;
            foreach(var body in s.loot.GetComponentsInChildren<Rigidbody>()){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
            if(!s.loot.name.EndsWith("[bait]"))s.loot.name+=" [bait]";
            gb.BaitName=s.loot.name;
            Glint(s.loot.transform);
        }
        // The crew.
        foreach(var m in s.crew)
        {
            var place=m.role==ScavRole.Hider?perch:m.role==ScavRole.Guard && s.rearSpot!=Vector3.zero?s.rearSpot:m.role==ScavRole.Observer && s.lookSpot!=Vector3.zero?s.lookSpot:s.flankSpot;
            var b=gb.Body(w,m,place,m.role==ScavRole.Hider?climbFoot:default);
            if(!b)continue;
            if(m.role==ScavRole.Hider)
            {
                var spot=perch+s.side*((gb.hiders.Count%2==0?-1:1)*.7f*((gb.hiders.Count+1)/2));
                gb.hiders.Add(AmbushPerch.Post(b,gb,gb.hiders.Count==0?perch:spot,s.inward,climbFoot+s.inward*.4f,gb.Dust));
            }
            else
            {
                // Flanker and rear guard face the doorway; the lookout faces the passage it watches.
                var face=m.role==ScavRole.Observer?(s.door-s.inward*4)-place:s.door-place;
                var post=AmbushPost.Hold(b,m.role,encounter,place,face);
                if(m.role==ScavRole.Guard)gb.rearGuards.Add(post);
                if(m.role==ScavRole.Observer)gb.lookouts.Add(post);
                post.Woke+=gb.FlankerWoke;
                gb.flankers.Add(post);
            }
        }
        gb.Fallback=s.fallback;
        var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=encounter,kind="GoldenBait",group=g.id,tile=s.tile,day=day,at=s.door,bait=gb.BaitName,state="Waiting"});
        rec.members.Clear();rec.members.AddRange(s.crew.Select(m=>m.id+" "+m.role));
        // The site and posts, so a resumed expedition sets the same arch up again (AmbushDirector.Resume).
        rec.room=s.room;rec.inward=s.inward;rec.side=s.side;rec.width=s.width;rec.climbFoot=s.climbFoot;rec.flank=s.flankSpot;rec.rear=s.rearSpot;rec.look=s.lookSpot;
        rec.fallback=s.fallback;rec.baitAt=s.bait;rec.loot=s.loot?s.loot.itemName:"";rec.site=s.lootFrom;rec.landings.Clear();rec.landings.AddRange(s.landings);
        rec.places.Clear();rec.places.AddRange(s.crew.Select(m=>new AmbushLedger.Place{role=m.role.ToString(),member=m.id,spot=m.brain?m.brain.transform.position:Vector3.zero}));
        AmbushLedger.Changed();
        gb.Note($"built at {s.tile} door {s.door:F1}: bait '{gb.BaitName}' (from {s.lootFrom}), {gb.hiders.Count} hider(s), {gb.flankers.Count-gb.rearGuards.Count-gb.lookouts.Count} flanker(s), {gb.rearGuards.Count} rear guard(s), {gb.lookouts.Count} lookout(s), beam top {beamTop} m, landings {s.landings.Count}");
        return gb;
    }
    // A member's body for its post: a living body is moved there (overnight, unseen); a den place not yet filled is filled
    // here instead of at the den (the den sends one fewer), so the group never gains a creature.
    MonsterBrain Body(KistaWorld w,ScavMember m,Vector3 at,Vector3 home=default)
    {
        if(m.brain && !m.brain.Life.IsDead)
        {
            var b=m.brain;
            // A hider takes the floor under the arch as its home while it can still walk there (a home left across the
            // ruins would pull it off the chase once it is down: its leash).
            if(home!=Vector3.zero)b.Resettle(home);

            b.transform.position=at;
            return b;
        }
        if(m.brain || !m.den || !m.den.monster)return null;
        if(ScavengerGroups.Unspawned(m.den)<=0)return null;
        var spawned=m.den.SendTo(at,Quaternion.LookRotation(Inward));
        if(spawned)m.brain=spawned;
        return spawned;
    }
    static void Glint(Transform loot)
    {
        if(loot.Find("Glint"))return;
        var g=new GameObject("Glint");g.transform.SetParent(loot,false);g.transform.localPosition=Vector3.up*.25f;
        var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.82f,.4f);l.range=2.6f;l.intensity=1.4f;l.shadows=LightShadows.None;
        var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.5f;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.03f,.07f);main.maxParticles=6;main.loop=true;
        main.startColor=new Color(1,.9f,.55f);
        var em=ps.emission;em.rateOverTime=2.2f;
        var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=.18f;
        var b=Resources.Load<Material>("ExpeditionUnlit");
        if(FxFire.Glints(ps,new Color(1,.9f,.55f))){}
        else if(b){var m=new Material(b);m.color=new Color(1,.9f,.55f)*2;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
        ps.Play();
    }

    // ---- Waiting and deciding ------------------------------------------------------------------------------------------
    static List<(PlayerAttack p,Health h)> Party()
    {
        var list=new List<(PlayerAttack,Health)>();
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))
            if(p.TryGetComponent<Health>(out var h) && !h.IsDead)list.Add((p,h));
        return list;
    }
    static Transform Eye(PlayerAttack p)=>p.playerCamera?p.playerCamera.transform:p.transform;
    public bool Watching(PlayerAttack p,Vector3 at,float angle)
    {
        var eye=Eye(p);var to=at-eye.position;
        return Vector3.Angle(eye.forward,to)<=angle && TrapAnchors.Sight(eye.position,at);
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        var party=Party();
        BaitCheck(party);
        var waiting=hiders.Where(h=>h && h.Waiting && !h.Brain.Life.IsDead).ToList();
        if(Now==Phase.Waiting && hiders.Count>0 && hiders.All(h=>!h || h.Brain.Life.IsDead))Set(Phase.Defeated,"every hider dead before it dropped");
        if(waiting.Count==0)return;
        var tune=AmbushTuning.Live;
        // Walking away: someone came near, then everyone left. The setup stays as it is.
        bool near=party.Any(x=>Vector3.Distance(x.p.transform.position,Door)<12);
        if(near){approached=true;nearSince=-1;}
        else if(approached && party.All(x=>Vector3.Distance(x.p.transform.position,Door)>25)){if(nearSince<0)nearSince=Time.time;else if(Time.time-nearSince>20){approached=false;nearSince=-1;if(Record!=null){Record.avoided++;AmbushLedger.Changed();}Note("walked away from: still waiting");}}
        // Clues while someone is near.
        if(Time.time>=nextClue && party.Any(x=>Vector3.Distance(x.p.transform.position,Door)<tune.clueRange))
        {
            nextClue=Time.time+tune.clueEvery;
            var h=waiting[Random.Range(0,waiting.Count)];
            h.Grit(6);
            if(Random.value<.45f){Whispers++;AudioCuePlayer.Play(h.Brain.data.tribe+"Idle",h.Head,Bus.Voices,.09f);}
        }
        // Being spotted: per hider, per player.
        foreach(var h in waiting)
        {
            bool seen=false;string how="";
            foreach(var (p,_) in party)
            {
                var eye=Eye(p);var to=h.Head-eye.position;float d=to.magnitude;
                // The dangling foot, close and looked at: seen from below even where the hide screens the body.
                var toFoot=h.Foot-eye.position;
                if(toFoot.magnitude<8 && Vector3.Angle(eye.forward,toFoot)<=tune.spotAngle && TrapAnchors.Sight(eye.position,h.Foot)){seen=true;how="looked up at it";SpottedBy=p.name;break;}
                if(d>tune.spotRange || !TrapAnchors.Sight(eye.position,h.Head))continue;
                float ang=Vector3.Angle(eye.forward,to);
                if(ang<=tune.spotAngle){seen=true;how="looked up at it";}
                // From the room side it sits in plain view in front of whoever comes toward the arch.
                else if(ang<=(p.playerCamera?p.playerCamera.fieldOfView*.5f:30) && d<12 && Vector3.Dot(p.transform.position-Door,Inward)>2.5f){seen=true;how="in plain view from the room side";}
                else if(LightProbe.At(h.Head)>=tune.lightReveal && ang<=45){seen=true;how="lit up";}
                if(seen){SpottedBy=p.name;break;}
            }
            spotTime.TryGetValue(h,out float t);
            t=seen?t+Time.deltaTime:Mathf.Max(0,t-Time.deltaTime*.5f);
            spotTime[h]=t;
            if(t>=tune.spotSeconds){Exposed(how,null);return;}
        }
        // Lookout: a flanker that sees someone coming signals the hiders (a whisper they hear, the player may too).
        foreach(var f in flankers)
            if(f && f.Holding && f.Brain && party.Any(x=>Vector3.Distance(x.p.transform.position,f.transform.position)<(lookouts.Contains(f)?26:14) && TrapAnchors.Sight(f.transform.position+Vector3.up*1.1f,x.p.transform.position+Vector3.up*1.2f)))
            {
                if(Time.time-signalledAt>6){Signals++;if(lookouts.Contains(f))LookoutSignals++;AudioCuePlayer.Play(f.Brain.data.tribe+"Idle",f.transform.position+Vector3.up,Bus.Voices,.08f);}
                signalledAt=Time.time;
            }
        if(Time.time-LastDropAt<tune.dropStagger)return;
        // The drop.
        foreach(var h in waiting)
        {
            if(h.Distracted){Why="distracted";continue;}
            var target=Choose(h,party,out bool looting);
            if(target.h==null){Why="nobody perceived";continue;}
            float dz=Flat(target.p.transform.position-ZoneCentre).magnitude;
            bool inZone=dz<=tune.dropRadius || looting;
            if(!inZone){Why=$"target {dz:F1} m from the zone";continue;}
            bool watched=Watching(target.p,h.Head,tune.watchedAngle) || Watching(target.p,h.Foot,tune.watchedAngle);
            if(watched && !looting){Why="watched";continue;}
            if(!Landing(h,target.p,party,out var landing)){NoLanding++;Why="no landing";continue;}
            Why="drop";
            if(h.Drop(target.h,landing))
            {
                Drops++;LastDropAt=Time.time;
                Set(Phase.Sprung,$"{h.Brain.name} drops on {target.p.name} ({(looting?"looting":"in the landing zone")}{(Time.time-signalledAt<6?", signalled":"")}), landing {landing:F1}, {Flat(landing-target.p.transform.position).magnitude:F1} m from the target");
                if(Record!=null){Record.sprung++;AmbushLedger.Changed();}
                WakeFlankers("sprung",target.h);
                return;   // one at a time
            }
        }
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    (PlayerAttack p,Health h) Choose(AmbushPerch h,List<(PlayerAttack p,Health h)> party,out bool looting)
    {
        looting=false;
        (PlayerAttack,Health) best=(null,null);float nearest=float.MaxValue;
        foreach(var x in party)
        {
            var pos=x.p.transform.position;
            float d=Vector3.Distance(pos,h.Head);
            // Perceived: in sight from the beam, or close enough below to be heard.
            bool sees=d<=h.Brain.data.sight && TrapAnchors.Sight(h.Head,pos+Vector3.up*1.2f);
            if(!sees && Flat(pos-h.Perch).magnitude>4)continue;
            bool atBait=Flat(pos-BaitSpot).magnitude<1.6f || BaitTaken && Flat(pos-BaitSpot).magnitude<4;
            float score=Flat(pos-ZoneCentre).magnitude-(atBait?5:0);
            if(score<nearest){nearest=score;best=x;looting=atBait;}
        }
        return best;
    }
    // A landing for the hider: reachable by a straight fall from the beam, on supported floor with headroom, beside the
    // target's predicted position but never within landMin of anyone, and apart from another hider's landing.
    bool Landing(AmbushPerch h,PlayerAttack target,List<(PlayerAttack p,Health h)> party,out Vector3 landing)
    {
        var tune=AmbushTuning.Live;
        landing=Vector3.zero;
        var cc=target.GetComponent<CharacterController>();
        var v=cc?Flat(cc.velocity):Vector3.zero;
        var fallT=Mathf.Sqrt(2*Mathf.Max(.5f,h.Perch.y-target.transform.position.y)/Physics.gravity.magnitude)+tune.releaseTell;
        var predicted=target.transform.position+Vector3.ClampMagnitude(v*fallT,2f);
        var ahead=v.sqrMagnitude>.2f?v.normalized:Flat(target.transform.forward).normalized;
        float best=float.MaxValue;bool found=false;
        var under=new Vector3(h.Perch.x,predicted.y,h.Perch.z);
        for(int ring=0;ring<2;ring++)for(int i=0;i<12;i++)
        {
            float r=ring==0?1.35f:Mathf.Min(tune.landMax,2.1f);
            var at=predicted+Quaternion.Euler(0,i*30+ring*15,0)*Vector3.forward*r;
            if(Flat(at-under).magnitude>3.6f)continue;
            if(!TrapAnchors.Support(at+Vector3.up*.5f,out float y,1f,1.5f))continue;
            at.y=y;
            if(Mathf.Abs(y-target.transform.position.y)>.6f || !TrapAnchors.Headroom(at,.45f,1.9f))continue;
            bool clear=true;
            foreach(var (p,_) in party){var pf=Flat(p.transform.position-at).magnitude;if(pf<tune.landMin)clear=false;}
            if(Flat(predicted-at).magnitude<tune.landMin)clear=false;
            foreach(var o in hiders)if(o && o!=h && !o.Waiting && Flat(o.Landing-at).magnitude<1.3f)clear=false;
            if(!clear || !TrapAnchors.Sight(h.Edge+Vector3.up*.4f,at+Vector3.up*.5f))continue;
            // Prefer cutting the target off: in front of it, about one stride away.
            float cost=Flat(at-(predicted+ahead*1.3f)).magnitude;
            if(cost<best){best=cost;landing=at;found=true;}
        }
        return found;
    }

    // ---- Reactions ------------------------------------------------------------------------------------------------------
    void Heard(NoiseEvent e)
    {
        if(Now!=Phase.Waiting || e.source && e.source.GetComponentInParent<MonsterBrain>())return;
        var tune=AmbushTuning.Live;
        if((e.position-Door).magnitude>tune.distractRange+6)return;
        foreach(var (p,_) in Party())if(Flat(p.transform.position-e.position).magnitude<3)return;   // a player's own noise is no distraction
        bool any=false;
        foreach(var h in hiders)if(h && h.Waiting && Vector3.Distance(h.Head,e.position)<=tune.distractRange){h.Glance(e.position,tune.distractSeconds);any=true;}
        if(any){Distractions++;Note($"distracted by a {e.kind} noise at {e.position:F1}");}
    }
    void BaitCheck(List<(PlayerAttack p,Health h)> party)
    {
        if(BaitTaken || BaitName=="")return;
        bool gone=!Bait || Bait.Claimed || Flat(Bait.transform.position-BaitSpot).magnitude>1.5f;
        if(!gone)return;
        BaitTaken=true;
        var at=Bait?Bait.transform.position:BaitSpot;
        var taker=party.OrderBy(x=>Flat(x.p.transform.position-BaitSpot).magnitude).FirstOrDefault();
        bool inHand=taker.p && Flat(taker.p.transform.position-BaitSpot).magnitude<3.5f;
        BaitTakenBy=inHand?taker.p.name:taker.p?taker.p.name+" (from afar)":"unknown";
        var rec=Record;if(rec!=null){rec.baitTaken=true;rec.baitBy=BaitTakenBy;AmbushLedger.Changed();}
        Note($"bait taken by {BaitTakenBy}");
        if(Group!=null)Group.Learn("loot",BaitSpot,-1,day,"bait taken",null);
        // Taken from afar: the game is up. Taken in hand: the looter is the target (the drop loop sees it).
        if(!inHand && hiders.Any(h=>h && h.Waiting))Exposed("bait taken from afar",null);
    }
    // A hider was struck or shot while it waited.
    public void Disturbed(AmbushPerch h,Health by)
    {
        Note($"{h.Brain.name} struck while hidden{(by?" by "+by.name:"")}: it loses its grip");
        if(Now==Phase.Waiting)Exposed("hider struck",h);
    }
    public void Lost(AmbushPerch h)
    {
        var rec=Record;if(rec!=null){rec.fallen.Add(h.Brain.name);AmbushLedger.Changed();}
        if(Group!=null){Group.losses++;Group.morale=Mathf.Max(0,Group.morale-AmbushTuning.Live.lossMorale);var m=ScavengerGroups.Member(h.Brain);if(m!=null)m.dead=true;}
        Note($"{h.Brain.name} killed in phase {h.Now}");
        if(hiders.All(x=>!x || x.Brain.Life.IsDead))
        {
            Set(Now==Phase.Sprung || Now==Phase.Spent?Phase.Spent:Phase.Defeated,"no hider left");
            WakeFlankers("hiders lost");
        }
    }
    public void Released(AmbushPerch h)
    {
        if(Group!=null && (Group.Wounded || Group.morale<.5f) && Now==Phase.Exposed && Fallback!=Vector3.zero)h.Brain.Resettle(Fallback);
        else if(h.AlertQuarry())Note($"{h.Brain.name} down and going for {h.Quarry.name}");
        if(hiders.All(x=>!x || x.Now==AmbushPerch.Phase.Released || x.Brain.Life.IsDead) && (Now==Phase.Sprung || Now==Phase.Exposed))
            Set(Phase.Spent,"every hider is down and fighting");
    }
    void FlankerWoke(AmbushPost p,string why)
    {
        if(Now==Phase.Waiting && (why=="seen" || why=="reach" || why=="struck"))Exposed("flanker "+why,null);
    }
    // Woken flankers go for the player at the arch: the one dropped on, else whoever is nearest the door.
    void WakeFlankers(string why,Health target=null)
    {
        if(!target){var near=Party().OrderBy(x=>Vector3.Distance(x.p.transform.position,Door)).FirstOrDefault();if(near.h && Vector3.Distance(near.p.transform.position,Door)<25)target=near.h;}
        // Only posts still held for this setup: a flanker the group sent elsewhere since (a later night) is no longer ours to wake.
        foreach(var f in flankers)if(f && f.Encounter==id)f.Wake(why,target,target?target.transform.position:Vector3.zero);
    }
    // The setup is discovered: the group reacts to what it now knows.
    public void Exposed(string how,AmbushPerch struck)
    {
        if(Now!=Phase.Waiting)return;
        Spotted++;ExposedHow=how;
        Set(Phase.Exposed,"exposed: "+how+(SpottedBy!=""?" by "+SpottedBy:""));
        if(Record!=null){Record.spotted++;AmbushLedger.Changed();}
        if(Group!=null){Group.discovered=true;Group.discoveredAt=Time.time;AmbushLedger.Group(Group.id).discovered=true;AmbushLedger.Changed();}
        var party=Party();
        bool strong=Group==null || !Group.Wounded && Group.morale>=.5f && Group.Survivors>=1;
        foreach(var h in hiders)
        {
            if(!h || !h.Waiting || h==struck)continue;
            var target=Choose(h,party,out bool looting);
            // It drops anyway only on someone in reach who is not looking at it: stared at, it gives up the beam.
            if(strong && target.h && Flat(target.p.transform.position-ZoneCentre).magnitude<=AmbushTuning.Live.dropRadius*1.2f && !Watching(target.p,h.Head,AmbushTuning.Live.watchedAngle) && Landing(h,target.p,party,out var landing))
            {
                if(h.Drop(target.h,landing)){Drops++;LastDropAt=Time.time;Note($"{h.Brain.name} drops anyway on {target.p.name}");continue;}
            }
            if(!h.Quarry)h.Quarry=target.h?target.h:party.OrderBy(x=>Vector3.Distance(x.p.transform.position,Door)).FirstOrDefault().h;
            h.ClimbDown();
            Note($"{h.Brain.name} climbs down ({(strong?"to fight with its group":"to fall back")})");
        }
        WakeFlankers("discovered");
    }
    void Set(Phase p,string why)
    {
        if(Now==p)return;
        Now=p;Note(p+": "+why);
        var rec=Record;if(rec!=null){rec.state=p.ToString();rec.outcome=why;AmbushLedger.Changed();}
    }
}
