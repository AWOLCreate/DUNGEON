using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Sections 44-48 in normal play: one authority (solo or host; network play unverified while multiplayer is on hold).
//
// By day   it keeps the thinking groups of the live ruins (ScavengerGroups): what each surviving member saw (a player in
//          sight), heard (fights, shouts, landings within its real hearing), and the deaths of its own; members pass that on
//          only within communication range and with a clear line. A wounded member takes the Retreat role. A dusk snapshot
//          of the world is kept so the night's "before" is the world as the party left it.
// By night when the ruins grow (the caravan's overnight choice, or a midnight carry-out: both call KistaWorld.Grow and
//          spend a day through RunManager), the night is applied once, under a stable night id (AmbushLedger): reloads,
//          rebuilt directors and re-entered tiles never apply it twice. Survivors walk their territory and learn what is
//          there to find (casualties, open doors, cleared rooms, their traps made safe, dropped gear); groups with no
//          survivors are eliminated and prepare nothing. Each surviving group gets a budget (AmbushPlanner.Budget) and
//          candidates drawn from its own knowledge, never from the player's actual route; AmbushPlanner.Choose accepts what
//          fits and every accepted candidate is built from existing mechanics (TrapDirector.PlaceWire / CoverPit, repairs,
//          KistaWorld.Extinguish, GoldenBait, AlarmBell, AmbushPost, breakable crates), each leaving fresh evidence. The
//          accepted and rejected candidates with their reasons, and the before/after snapshots, are logged ("AMBUSH NIGHT")
//          and kept in the ledger.
[DefaultExecutionOrder(300)]
public sealed partial class AmbushDirector : MonoBehaviour
{
    public static AmbushDirector Live {get;private set;}
    public readonly List<string> Summary=new();
    public readonly List<AmbushCandidate> LastNight=new();
    public AmbushLedger.Snapshot Dusk {get;private set;}
    public int NightsApplied {get;private set;}
    public int NightsRefused {get;private set;}
    public int Formed {get;private set;}
    KistaWorld world;
    int watchedDay,pendingDay=-1,waitFrames,carriedSeen;
    float nightAt;
    bool formed;
    float nextSample,nextDusk;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Ambush director");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<AmbushDirector>();
    }
    void OnEnable(){Stimulus.Raised+=Heard;PopulationLedger.NightApplied+=OnNight;ExpeditionSave.Saving+=OnSaving;ExpeditionSave.Resumed+=OnResumed;}
    void OnDisable(){Stimulus.Raised-=Heard;PopulationLedger.NightApplied-=OnNight;ExpeditionSave.Saving-=OnSaving;ExpeditionSave.Resumed-=OnResumed;}
    // Section 47 has one authority: DungeonDirector.Overnight calls PopulationLedger.Night once per day change and raises
    // NightApplied only the first time for a night id. The night's preparation follows that event; nothing here advances a day.
    public NightReport LastReport {get;private set;}
    void OnNight(NightReport r)
    {
        if(!world || world.plan==null || r.id!=PopulationLedger.NightId(world))return;
        // A dungeon being built again for a resume grows its saved days: those nights were applied before the save.
        if(ExpeditionSave.Resuming)return;
        LastReport=r;pendingDay=r.day;waitFrames=0;nightAt=Time.time;
        AmbushLedger.Changed();   // the night id is saved at once
    }
    void Note(string line){Summary.Add(line);if(Summary.Count>400)Summary.RemoveAt(0);Debug.Log(line);}
    static bool Authority=>!DungeonParty.Guest;

    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world)
        {
            world=now;formed=false;pendingDay=-1;waitFrames=0;Dusk=null;
            ScavengerGroups.Clear();GoldenBait.All.RemoveAll(g=>!g);pendingLines.Clear();pendingBells.Clear();followers.Clear();
            if(world && world.plan!=null){watchedDay=world.plan.day;AmbushLedger.Begin(world.plan.expedition);carriedSeen=DayClock.CarriedOut;}
        }
        if(!world || world.plan==null || !AmbushTuning.Live.enabled || !Authority)return;
        // While a resumed dungeon is still being built and its creatures laid back, nothing is learned or prepared.
        if(ExpeditionSave.Resuming)return;
        if(!Ready(world)){waitFrames++;if(waitFrames<90)return;}
        if(!formed){ScavengerGroups.Form(world);formed=true;Formed++;Note($"AMBUSH groups seed {world.plan.seed} day {world.plan.day}: {string.Join("; ",ScavengerGroups.All)}");}
        if(ResumeWaiting(world))return;
        // (the night itself arrives through OnNight)
        if(pendingDay>=0)
        {
            if(!Ready(world) && waitFrames++<90)return;
            // The night is long: members still on the heels of a party that has left stand down first (their memory runs
            // out within seconds), so a stale chase never holds a member out of the night's plans.
            var hunting=ScavengerGroups.All.SelectMany(g=>g.Alive).Where(m=>m.brain && m.brain.Life && m.brain.enabled && m.brain.Target && !m.brain.Life.IsDead).ToList();
            if(hunting.Count>0 && Time.time-nightAt<AmbushTuning.Live.standDownSeconds)return;
            if(hunting.Count>0)Note($"AMBUSH NIGHT still hunting at nightfall: {string.Join(", ",hunting.Select(m=>m.id+" -> "+m.brain.Target.name))}");
            int day=pendingDay;pendingDay=-1;watchedDay=day;
            bool carried=DayClock.CarriedOut!=carriedSeen;carriedSeen=DayClock.CarriedOut;
            ApplyNight(world,day,carried);
            return;
        }
        Follow(world);
        StackBarricades(world);
        if(Time.time>=nextSample){nextSample=Time.time+AmbushTuning.Live.sampleEvery;Sample(world);}
        if(Time.time>=nextDusk){nextDusk=Time.time+2;Dusk=Snap(world);}
    }
    // The trap director has surveyed every room (anchors exist for the newest one).
    static bool Ready(KistaWorld w)
    {
        if(!TrapTuning.Live.generate || !TrapDirector.Live)return true;
        var a=w.GetComponentInChildren<TrapAnchors>();
        return a && w.plan.rooms.Count>0 && a.anchors.Any(x=>x.tile==w.plan.rooms[^1].id);
    }

    // ---- By day: what the survivors know ---------------------------------------------------------------------------------
    int RoomOf(Vector3 at)=>world?DungeonDirector.RoomOf(world,world.Rooms,at):-1;
    void Sample(KistaWorld w)
    {
        ScavengerGroups.Form(w);   // a night's arrivals of a thinking tribe join or found a group
        int day=w.plan.day;var tune=AmbushTuning.Live;
        var party=new List<(PlayerAttack p,Health h)>();foreach(var pa in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))if(pa.TryGetComponent<Health>(out var ph) && !ph.IsDead)party.Add((pa,ph));
        foreach(var g in ScavengerGroups.All)
        {
            foreach(var m in g.members)
            {
                if(m.dead)continue;
                if(m.brain && m.brain.Life && m.brain.Life.IsDead)
                {
                    m.dead=true;g.losses++;g.morale=Mathf.Max(0,g.morale-tune.lossMorale);
                    var at=m.brain.transform.position;
                    // Its death cry: a real noise (no source, so its own kind hear it), and survivors who hear it go to look.
                    Stimulus.Emit(at+Vector3.up,null,NoiseKind.Voice,45,.6f);
                    var cry=new NoiseEvent{position=at+Vector3.up,kind=NoiseKind.Voice,intensity=45,duration=.6f,time=Time.time};
                    foreach(var o in g.Alive)if(o.brain && Stimulus.Reach(cry,o.Eye,o.brain.data.hearing)>0)g.Learn("loss",at,RoomOf(at),day,m.id,o);
                    // The nearest free survivor that heard it walks over to look at the body (not one on a post or in a fight).
                    if(tune.investigateLosses)
                    {
                        var who=g.Alive.Where(o=>o.brain && o.brain.enabled && !o.brain.Target && o.role==ScavRole.None && o.post=="" && !o.brain.GetComponent<AmbushErrand>() && Stimulus.Reach(cry,o.Eye,o.brain.data.hearing)>0)
                            .OrderBy(o=>(o.brain.transform.position-at).sqrMagnitude).FirstOrDefault();
                        if(who!=null)
                        {
                            var dead=m;var grp=g;
                            var job=AmbushErrand.Send(who.brain,at,"look at "+m.id,2,e=>
                            {
                                Investigations++;
                                grp.Learn("casualty",at,RoomOf(at),day,dead.id+" found by "+who.id,who);
                                Note($"AMBUSH investigate {grp.id}: {who.id} walked {e.Walked:F0} m to {dead.id}'s body");
                            },e=>Note($"AMBUSH investigate {grp.id}: {who.id} broke off ({e.Outcome})"));
                            if(job)Note($"AMBUSH investigate {g.id}: {who.id} sets out for {m.id}'s body ({(who.brain.transform.position-at).magnitude:F0} m)");
                        }
                    }
                    var rec=AmbushLedger.Group(g.id);rec.dead.Add(m.id);rec.alive.Remove(m.id);AmbushLedger.Changed();
                    Note($"AMBUSH loss {g.id}: {m.id} died in room {RoomOf(at)}; {g.Survivors} left, morale {g.morale:F2}");
                    continue;
                }
                if(!m.brain || !m.brain.enabled)continue;
                var b=m.brain;
                if(b.Target && b.Seen && b.Target.GetComponent<PlayerAttack>())g.Learn("seen",b.Target.transform.position,RoomOf(b.Target.transform.position),day,"player",m);
                if(Time.time-b.HeardTime<tune.sampleEvery*1.5f)g.Learn("heard",b.HeardAt,RoomOf(b.HeardAt),day,b.HeardKind.ToString(),m);
                if(m.role==ScavRole.None && m.Health01<tune.woundedAt){m.role=ScavRole.Retreat;Note($"AMBUSH {g.id}: {m.id} wounded, takes the Retreat role");}
                // Prey that limps, bleeds or walks alone is remembered where it was seen (section 46's injured prey): by its own
                // eyes only (its quarry in sight, or a player in its view cone and line of sight within its sight range), whether
                // or not it is hunting them just now (a member far from home may not give chase, but it still sees).
                foreach(var (preyPa,preyHp) in party)
                {
                    var seenAt=preyPa.transform.position;var toPrey=seenAt+Vector3.up*1.2f-m.Eye;
                    bool sees=b.Target==preyHp && b.Seen || toPrey.magnitude<=b.data.sight && Vector3.Angle(b.transform.forward,Flat(toPrey))<=b.data.fov*.5f && TrapAnchors.Sight(m.Eye,seenAt+Vector3.up*1.2f);
                    if(!sees)continue;
                    var prey=AmbushPattern.Prey(preyHp,party);
                    if(prey!="")g.Learn("prey",seenAt,RoomOf(seenAt),day,prey,m);
                }
                // A wounded member falls back to its den on foot (a coordinated retreat, not a fight to the death).
                if(m.role==ScavRole.Retreat && !m.retreating && tune.retreatWounded && g.dens.Count>0 && !b.GetComponent<AmbushErrand>() && !(b.TryGetComponent<AmbushPost>(out var ap) && ap.Holding) && !(b.TryGetComponent<AmbushPerch>(out var pc) && pc.Hidden))
                {
                    var den=g.dens.Select(d=>w.Rooms[d].position).OrderBy(d=>Flat(d-b.transform.position).magnitude).First();var member=m;var from=b.transform.position;
                    if(Flat(den-from).magnitude>4 && AmbushErrand.Way(from,den)=="")
                    {
                        var job=AmbushErrand.Send(b,den,"fall back to the den",.5f,e=>{Note($"AMBUSH retreat {g.id}: {member.id} fell back {e.Walked:F0} m to its den");},e=>{member.retreating=false;Note($"AMBUSH retreat {g.id}: {member.id} could not fall back ({e.Outcome})");});
                        if(job){job.flee=true;job.pace=tune.errandSpeed*1.4f;m.retreating=true;Note($"AMBUSH retreat {g.id}: {m.id} ({m.Health01*100:F0}% health) falls back from {from:F0} toward its den");}
                    }
                }
            }
            {var rs=w.Rooms;g.Share(x=>ScavGroup.Within(w,rs,x));}
            var gr=AmbushLedger.Group(g.id);
            gr.morale=g.morale;gr.eliminated=g.Eliminated;gr.discovered=g.discovered;
            gr.dens.Clear();gr.dens.AddRange(g.dens.Select(d=>d>=0 && d<w.plan.rooms.Count?w.plan.rooms[d].id:"?"));
            gr.alive.Clear();gr.alive.AddRange(g.Alive.Select(x=>x.id));
        }
    }
    void Heard(NoiseEvent e)
    {
        if(!world || e.intensity<60 || !(e.kind==NoiseKind.Combat || e.kind==NoiseKind.Shout || e.kind==NoiseKind.Magic || e.kind==NoiseKind.Landing))return;
        int day=world.plan.day;
        foreach(var g in ScavengerGroups.All)foreach(var m in g.Alive)
        {
            float hearing=m.brain&&m.brain.data?m.brain.data.hearing:m.den&&m.den.monster?m.den.monster.hearing:1;
            if(Stimulus.Reach(e,m.Eye,hearing)>0)g.Learn("fight",e.position,RoomOf(e.position),day,e.kind.ToString(),m);
        }
    }

    // ---- Snapshots -----------------------------------------------------------------------------------------------------
    public AmbushLedger.Snapshot Snap(KistaWorld w)
    {
        var s=new AmbushLedger.Snapshot{day=w.plan.day,rooms=w.plan.rooms.Count,ways=w.plan.ways.Count};
        if(RunManager.Instance){s.runDay=RunManager.Instance.currentDay;s.danger=RunManager.Instance.ExpeditionDangerLevel;}
        s.graph=string.Join(",",w.plan.ways.Select(x=>x.a+"-"+x.b));
        s.living=w.GetComponentsInChildren<MonsterBrain>(true).Count(b=>!b.Life.IsDead);
        s.denSlots=w.GetComponentsInChildren<HuntSpawner>(true).Sum(ScavengerGroups.Unspawned);
        s.groups=ScavengerGroups.All.Count(g=>!g.Eliminated);
        s.survivors=ScavengerGroups.All.Sum(g=>g.Survivors);
        s.budget=ScavengerGroups.All.Sum(g=>AmbushPlanner.Budget(Means(w,g,false)));
        var traps=TrapMechanism.All.Where(t=>t).ToList();
        s.traps=traps.Count;s.armed=traps.Count(t=>t.Live);s.disabled=traps.Count(t=>t.State==TrapState.Disabled || t.State==TrapState.Destroyed);
        s.trapStates=string.Join(";",traps.Select(t=>t.id+"="+t.State));
        s.loot=w.GetComponentsInChildren<LootItem>(true).Count(l=>!l.Claimed && l.gameObject.activeInHierarchy);
        return s;
    }

    // ---- By night ------------------------------------------------------------------------------------------------------
    public AmbushPlanner.Means Means(KistaWorld w,ScavGroup g,bool carried)
    {
        var terr=new HashSet<int>(g.territory);
        bool resources=w.GetComponentsInChildren<LootItem>(true).Any(l=>!l.Claimed && terr.Contains(RoomOf(l.transform.position)));
        var tiles=Tiles(w,g);
        bool infra=TrapMechanism.All.Any(t=>t && tiles.Contains(t.tile)) || (TrapAnchors.For(w)?.Of(AnchorKind.WireEndpoint).Any(a=>tiles.Contains(a.tile))??false);
        return new AmbushPlanner.Means{members=g.Survivors,access=g.territory.Count>1,resources=resources,infrastructure=infra,carriedOut=carried};
    }
    // Room ids and passage ids of a group's territory.
    static HashSet<string> Tiles(KistaWorld w,ScavGroup g)
    {
        var set=new HashSet<string>();
        foreach(int r in g.territory)if(r>=0 && r<w.plan.rooms.Count)set.Add(w.plan.rooms[r].id);
        foreach(var way in w.plan.ways)if(g.territory.Contains(way.a) || g.territory.Contains(way.b))set.Add(way.id);
        return set;
    }
    // What survivors find walking their territory at night. Only a group with survivors learns anything.
    void Inspect(KistaWorld w,ScavGroup g,int day)
    {
        var scout=g.Alive.FirstOrDefault();
        if(scout==null)return;
        var terr=new HashSet<int>(g.territory);var tiles=Tiles(w,g);
        foreach(var b in w.GetComponentsInChildren<MonsterBrain>(true))
            if(b.Life.IsDead && terr.Contains(RoomOf(b.transform.position)))g.Learn("casualty",b.transform.position,RoomOf(b.transform.position),day,b.data?b.data.tribe.ToString():"",scout);
        foreach(var gate in DungeonGate.Gates)
            if(gate && gate.IsOpen && terr.Contains(RoomOf(gate.transform.position)))g.Learn("open",gate.transform.position,RoomOf(gate.transform.position),day,gate.name,scout);
        foreach(var den in w.GetComponentsInChildren<HuntSpawner>(true))
        {
            int r=RoomOf(den.transform.position);
            if(terr.Contains(r) && ScavengerGroups.Unspawned(den)==0 && den.GetComponentsInChildren<MonsterBrain>(true).All(x=>x.Life.IsDead) && den.GetComponentsInChildren<MonsterBrain>(true).Length>0)
                g.Learn("cleared",den.transform.position,r,day,den.name,scout);
        }
        foreach(var rec in TrapLedger.All)
            if(tiles.Contains(rec.tile) && (rec.State==TrapState.Disabled || rec.State==TrapState.Destroyed || rec.State==TrapState.Triggered || rec.State==TrapState.Exposed))
                g.Learn("safe",TrapMechanism.All.FirstOrDefault(t=>t && t.id==rec.id)?.transform.position??Vector3.zero,-1,day,rec.id+" "+rec.State,scout);
        foreach(var l in w.GetComponentsInChildren<LootItem>(true))
            if(l.Loose && !l.Claimed && terr.Contains(RoomOf(l.transform.position)))g.Learn("loot",l.transform.position,RoomOf(l.transform.position),day,l.name,scout);
        // Everyone in the group hears it from the scout: they meet at the den overnight.
        foreach(var f in g.facts)foreach(var m in g.Alive)f.knownBy.Add(m.id);
    }

    public string ApplyNight(KistaWorld w,int day,bool carried)
    {
        string nightId=AmbushLedger.NightId(w.plan.expedition,day);
        if(AmbushLedger.Applied(nightId)){NightsRefused++;Note($"AMBUSH NIGHT {nightId} already applied: nothing repeated");return "already applied";}
        var tune=AmbushTuning.Live;var rule=tune.Day(day);
        var night=new AmbushLedger.Night{id=nightId,expedition=w.plan.expedition,day=day,carriedOut=carried,time=Time.time};
        night.before=Dusk??Snap(w);
        ScavengerGroups.Form(w);ScavengerGroups.Bind(w);
        Note($"AMBUSH NIGHT {nightId} seed {w.plan.seed}: {rule.label}{(carried?" (carried out at midnight: less time)":"")}");
        Note($"AMBUSH NIGHT before: {night.before}");
        if(LastReport.id==nightId)Note($"AMBUSH NIGHT population {nightId}: {LastReport.survivors} alive, {LastReport.pending} in dens, {LastReport.dead} dead ({LastReport.killedByPlayers} to players, {LastReport.killedByCreatures} to creatures), groups {LastReport.groupsAlive} alive / {LastReport.groupsGone} gone");
        var candidates=new List<AmbushCandidate>();var budgets=new Dictionary<string,int>();
        foreach(var g in ScavengerGroups.All)
        {
            if(g.Eliminated){Note($"AMBUSH NIGHT {g.id} eliminated: prepares nothing");var rec=AmbushLedger.Group(g.id);rec.eliminated=true;continue;}
            // A member whose post is over (sprung, seen through, beaten, its errand done) is free again.
            foreach(var post in g.members.Where(m=>m.post!="").Select(m=>m.post).Distinct().ToList()){var e=AmbushLedger.Find(post);if(e==null || (e.state!="Waiting" && e.state!="Laying" && e.state!="Walking"))g.ClearRoles(post);}
            Inspect(w,g,day);
            var means=Means(w,g,carried);
            budgets[g.id]=AmbushPlanner.Budget(means);
            Note($"AMBUSH NIGHT {g.id}: budget {budgets[g.id]} from {means}; knows {g.Known.Count()} facts ({string.Join(", ",g.Known.GroupBy(f=>f.kind).Select(k=>k.Key+" "+k.Count()))})");
            candidates.AddRange(Candidates(w,g,day,rule,means));
        }
        // Tiles another group already holds with a live encounter stay theirs.
        var holders=new Dictionary<string,string>();
        foreach(var e in AmbushLedger.Encounters)if(e.state!="Spent" && e.state!="Defeated" && e.tile!=null)holders[e.tile]=e.group;
        var accepted=AmbushPlanner.Choose(candidates,budgets,rule,Mathf.Min(tune.maxChangesPerNight,rule.changes),tune.localDanger,Reserve,holders,
            c=>Build(w,c,day),c=>ScavengerGroups.All.FirstOrDefault(x=>x.id==c.group)?.ClearRoles(c.note));
        int spent=accepted.Sum(c=>c.paid);
        LastNight.Clear();LastNight.AddRange(candidates);
        foreach(var c in candidates.OrderByDescending(c=>c.accepted).ThenByDescending(c=>c.score)){var line="AMBUSH NIGHT "+c;night.lines.Add(line);Note(line);}
        night.accepted=candidates.Count(c=>c.accepted);night.rejected=candidates.Count-night.accepted;night.spent=spent;
        night.after=Snap(w);
        Note($"AMBUSH NIGHT after: {night.after}");
        Note($"AMBUSH NIGHT {nightId}: {night.accepted} accepted, {night.rejected} rejected, {spent} points spent");
        AmbushLedger.Record(night);
        NightsApplied++;
        return "";
    }
    string Reserve(AmbushCandidate c,bool full)
    {
        var g=ScavengerGroups.All.FirstOrDefault(x=>x.id==c.group);
        if(g==null)return "no such group";
        if(c.roles.Length==0 && (!full || c.optionalRoles.Length==0))return "";
        var need=full?c.roles.Concat(c.optionalRoles).ToArray():c.roles;
        var at=c.site is BaitSite s?s.door:c.site is Post p?p.at:c.site is PatternSite ps?ps.zone:Vector3.zero;
        // With optional roles, as many of them as there are free members (in order: the first optional role matters most);
        // the optional parts nobody fills are dropped and not paid for.
        if(full && c.optionalRoles.Length>0)
        {
            for(int k=c.optionalRoles.Length;k>=1;k--)
                if(g.Reserve(c.note,at,c.roles.Concat(c.optionalRoles.Take(k)).ToArray(),null,out _,out c.crew))
                {
                    while(c.optional.Count>k)c.optional.RemoveAt(c.optional.Count-1);
                    c.optionalRoles=c.optionalRoles.Take(k).ToArray();
                    return "";
                }
            return "missing optional roles";
        }
        return g.Reserve(c.note,at,need,null,out var why,out c.crew)?"":why;
    }

    // ---- Candidates ----------------------------------------------------------------------------------------------------
    public sealed class BaitSite
    {
        public int room;public string tile;public Vector3 door,inward,side,bait,climbFoot,flankSpot,fallback,rearSpot,lookSpot;public float width;
        public TrapAnchor hide;public readonly List<Vector3> landings=new();
        public LootItem loot;public string lootFrom="";
        public List<ScavMember> crew=new();
    }
    public sealed class Post{public int room;public Vector3 at,facing;public string tile;}
    public sealed class PatternSite{public int room,from=-1;public Vector3 lure,cover,zone,facing;public float radius=3;public List<Vector3> spots=new();public LootItem loot;public SpikePit pit;}
    IEnumerable<AmbushCandidate> Candidates(KistaWorld w,ScavGroup g,int day,DayRule rule,AmbushPlanner.Means means)
    {
        var list=new List<AmbushCandidate>();
        var plan=w.plan;var graph=DungeonDirector.Graph(plan);var anchors=TrapAnchors.For(w);
        var known=g.Known.ToList();
        var seenRooms=new HashSet<int>(known.Where(f=>(f.kind=="seen" || f.kind=="fight" || f.kind=="heard") && f.room>=0).Select(f=>f.room));
        var lossRooms=new HashSet<int>(known.Where(f=>f.kind=="loss" || f.kind=="casualty").Select(f=>f.room));
        var deepestSeen=seenRooms.Count>0?seenRooms.Max(r=>ScavengerGroups.Hops(graph,0,r)):0;
        string ev(int r)=>seenRooms.Contains(r)?"player seen in "+plan.rooms[r].id:lossRooms.Contains(r)?"losses in "+plan.rooms[r].id:"";
        var tiles=Tiles(w,g);
        int hops0(int r)=>r==0?0:ScavengerGroups.Hops(graph,0,r);

        // Golden Bait: every traversable doorway of a territory room with a valid hide, climb line, landings and bait spot.
        foreach(int r in g.territory)
        {
            if(r<=0 || r>=plan.rooms.Count)continue;
            var room=plan.rooms[r];
            foreach(var bar in anchors.Of(AnchorKind.Barricade,room.id,false))
            {
                var door=bar.position-Vector3.up*1.25f;var inward=bar.normal.normalized;var side=Vector3.Cross(Vector3.up,inward);
                var c=new AmbushCandidate{group=g.id,kind="goldenbait",tile=room.id,note=$"{g.id}:bait:{room.id}@{door.x:F0},{door.z:F0}"};
                var site=Site(w,g,r,door,inward,side,bar.size.x,anchors,out string why);
                if(site==null){c.reason=why;c.score=0;list.Add(c);continue;}
                var port=room.ports.FirstOrDefault(p=>!string.IsNullOrEmpty(p.link) && (w.transform.TransformPoint(p.floor)-door).sqrMagnitude<1);
                var way=port!=null?plan.ways.FirstOrDefault(x=>x.id==port.link):null;
                int other=way==null?-1:way.a==r?way.b:way.a;
                float s=1;
                if(seenRooms.Contains(r))s+=3;
                if(other>=0 && seenRooms.Contains(other))s+=2;
                // On the way out: the far room is deeper than this one and the party has been seen at least that deep.
                if(other>=0 && hops0(other)>hops0(r) && deepestSeen>=hops0(other))s+=2;
                else if(other>=0 && hops0(other)<hops0(r))s+=.5f;
                s+=site.loot.TotalValue/100f;
                c.score=s;c.site=site;c.evidence=ev(r)!=""?ev(r):other>=0?ev(other):"";
                c.parts.Add(("bait@"+c.note,AmbushPlanner.Bait));c.parts.Add(("hide@"+c.note,AmbushPlanner.Hide));
                c.optional.Add(("flank@"+c.note,AmbushPlanner.Hide));
                if(site.rearSpot!=Vector3.zero)c.optional.Add(("rear@"+c.note,AmbushPlanner.Hide));
                if(site.lookSpot!=Vector3.zero)c.optional.Add(("lookout@"+c.note,AmbushPlanner.Hide));
                c.roles=new[]{ScavRole.Hider};c.optionalRoles=new[]{ScavRole.Flanker}.Concat(site.rearSpot!=Vector3.zero?new[]{ScavRole.Guard}:new ScavRole[0]).Concat(site.lookSpot!=Vector3.zero?new[]{ScavRole.Observer}:new ScavRole[0]).ToArray();
                if(seenRooms.Count==0 && known.Count(f=>f.kind=="seen")==0)c.evidence="no sighting: territory and loot only";
                // Section 44, reacting to discovery: a group whose bait was seen through trusts the trick less.
                if(g.discovered){c.score*=.3f;c.evidence+=(c.evidence==""?"":"; ")+"their last bait was seen through";}
                list.Add(c);
            }
        }
        // New wires on passages of the territory next to where the party was seen.
        foreach(var way in plan.ways)
        {
            if(!tiles.Contains(way.id) || way.azure)continue;
            if(TrapMechanism.All.Any(t=>t && t.id==way.id+".wire"))continue;
            bool near=seenRooms.Contains(way.a) || seenRooms.Contains(way.b);
            var c=new AmbushCandidate{group=g.id,kind="wire",tile=way.id,note=$"{g.id}:wire:{way.id}",score=near?2+(seenRooms.Contains(way.a)&&seenRooms.Contains(way.b)?1:0):.6f,evidence=near?ev(seenRooms.Contains(way.a)?way.a:way.b):"",site=way.id};
            // A passage that already holds a live trap is not where a member goes to work (it would walk into it).
            var held=TrapMechanism.All.FirstOrDefault(t=>t && t.tile==way.id && t.Live);
            if(held)c.reason="the passage already holds a live trap ("+held.id+")";
            c.parts.Add(("wire@"+way.id,AmbushPlanner.Wire));
            c.roles=new[]{ScavRole.WirePlacer};
            list.Add(c);
        }
        // Repairs of their own traps that were made safe.
        foreach(var t in TrapMechanism.All)
        {
            if(!t || !tiles.Contains(t.tile) || t.Live || !(t.State==TrapState.Disabled || t.State==TrapState.Triggered))continue;
            var c=new AmbushCandidate{group=g.id,kind="repair",tile=t.tile,note=$"{g.id}:repair:{t.id}",score=1.5f,site=t,evidence="their "+t.Kind+" was "+t.State};
            if(t.owner!=g.tribe.ToString())c.reason="not their trap (only a trap's own makers repair it)";
            c.roles=new[]{ScavRole.WirePlacer};
            c.parts.Add(((t is SpikePit?"pit@":"wire@")+t.tile,t is SpikePit?AmbushPlanner.Pit:AmbushPlanner.Wire));
            list.Add(c);
        }
        // An alarm on a line in the territory (a bell cord: the line itself is paid once, by whoever paid for it).
        foreach(var way in plan.ways)
        {
            if(!tiles.Contains(way.id))continue;
            var wire=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==way.id+".wire" && t.Live && !t.GetComponent<AlarmBell>());
            bool tonight=list.Any(x=>x.kind=="wire" && x.tile==way.id);
            if(!wire && !tonight)continue;
            var c=new AmbushCandidate{group=g.id,kind="alarm",tile=way.id,note=$"{g.id}:alarm:{way.id}",score=(seenRooms.Contains(way.a)||seenRooms.Contains(way.b)?1.2f:.4f)+(tonight?.05f:0),site=way.id,evidence=wire?"existing line "+wire.id:"tonight's line"};
            if(!wire)c.parts.Add(("wire@"+way.id,AmbushPlanner.Wire));
            c.parts.Add(("alarm@"+way.id,AmbushPlanner.Alarm));
            list.Add(c);
        }
        // Dark corridor: put out the fires of a room the party uses and wait in the dark.
        foreach(int r in g.territory)
        {
            if(r<=0 || r>=plan.rooms.Count || w.LitIn(r)==0 || plan.rooms[r].azure)continue;
            var room=plan.rooms[r];
            var spot=anchors.Of(AnchorKind.Cover,room.id).Concat(anchors.Of(AnchorKind.Observation,room.id)).Select(a=>a.kind==AnchorKind.Observation?a.position-Vector3.up*1.6f:a.position+(w.Rooms[r].position-a.position).normalized*1.2f)
                .Where(p=>TrapAnchors.Support(p+Vector3.up*.5f,out _,1,1.5f) && TrapAnchors.Headroom(p,.4f,1.8f)).Select(p=>{TrapAnchors.Support(p+Vector3.up*.5f,out float y,1,1.5f);return new Vector3(p.x,y,p.z);}).FirstOrDefault();
            var c=new AmbushCandidate{group=g.id,kind="darkcorridor",tile=room.id,note=$"{g.id}:dark:{room.id}",score=(seenRooms.Contains(r)?2.5f:.8f),evidence=ev(r)};
            // No surveyed cover: the corner of the room farthest from its middle and its doorways (out of the way and of the fire light).
            if(spot==Vector3.zero || !Reachable(w.Rooms[r].position,spot))spot=FloorSpots(w,r,3).OrderByDescending(x=>Flat(x-w.Rooms[r].position).magnitude).Take(12).FirstOrDefault(x=>Reachable(w.Rooms[r].position,x));
            if(spot==Vector3.zero)c.reason="no dark place to wait in";
            c.site=new Post{room=r,at=spot,facing=w.Rooms[r].position-spot,tile=room.id};
            c.parts.Add(("lights@"+room.id,AmbushPlanner.Lights));c.parts.Add(("hide@dark:"+room.id,AmbushPlanner.Hide));
            c.roles=new[]{ScavRole.Hider};
            list.Add(c);
        }
        // Barricade: a doorway of a room with another way out (an alternate route), crates that can be broken.
        foreach(int r in g.territory)
        {
            if(r<=0 || r>=plan.rooms.Count || !seenRooms.Contains(r))continue;
            var room=plan.rooms[r];
            int linked=room.ports.Count(p=>!string.IsNullOrEmpty(p.link));
            var bar=anchors.Of(AnchorKind.Barricade,room.id).FirstOrDefault(a=>a.reserved=="" && a.used=="");
            var c=new AmbushCandidate{group=g.id,kind="barricade",tile=room.id,note=$"{g.id}:barricade:{room.id}",score=1.4f,site=bar,evidence=ev(r)};
            if(bar==null)c.reason="no doorway to obstruct";
            else if(linked<2)c.reason="no alternate route (a single way in is never closed)";
            c.parts.Add(("barricade@"+room.id,AmbushPlanner.Barricade));
            list.Add(c);
        }
        // Secondary traps: an open pit's cavity covered again (resources needed); never a new pit on an arbitrary floor.
        foreach(var pit in TrapMechanism.All.OfType<SpikePit>())
        {
            if(!pit || !tiles.Contains(pit.tile) || pit.Live)continue;
            var c=new AmbushCandidate{group=g.id,kind="pit",tile=pit.tile,note=$"{g.id}:pit:{pit.id}",score=1.3f,site=pit,evidence="open cavity "+pit.id};
            if(pit.State!=TrapState.Exposed && pit.State!=TrapState.Triggered)c.reason="the cavity is not open ("+pit.State+")";
            else if(!means.resources)c.reason="no materials in the territory for a new cover";
            c.parts.Add(("pit@"+pit.tile,AmbushPlanner.Pit));
            list.Add(c);
        }
        var floor=anchors.Of(AnchorKind.Floor).FirstOrDefault(a=>tiles.Contains(a.tile) && a.used=="");
        if(floor!=null)
        {
            var c=new AmbushCandidate{group=g.id,kind="pit",tile=floor.tile,note=$"{g.id}:newpit:{floor.tile}",score=.5f,reason="no existing cavity: a new pit is never dug overnight"};
            c.parts.Add(("pit@new"+floor.tile,AmbushPlanner.Pit));list.Add(c);
        }
        // Day 5 onward: a combination in one place. A belled line on a passage into a room the party uses, and a net over
        // that room's floor: crossing the line brings the group, running on into the room brings the net down. A live line
        // of theirs is used where there is one; otherwise a wire placer strings a new one (and the bell goes on it then).
        // Counterplay: the bell, the line, and the net's rope and cleat are all visible; stepping over the line keeps it quiet.
        if(day>=AmbushTuning.Live.comboFromDay)
            foreach(int r in g.territory.Where(x=>x>0 && x<plan.rooms.Count).OrderByDescending(x=>seenRooms.Contains(x)).Take(6))
            {
                var into=plan.ways.Where(wy=>(wy.a==r || wy.b==r) && !wy.azure).OrderByDescending(wy=>tiles.Contains(wy.id)).ToList();   // a passage into their room, from inside their ground first
                var line=into.Select(wy=>TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==wy.id+".wire" && t.Live && t.owner==g.tribe.ToString() && !t.GetComponent<AlarmBell>())).FirstOrDefault(t=>t);
                var mend=line?null:into.Select(wy=>TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==wy.id+".wire" && !t.Live && t.owner==g.tribe.ToString() && (t.State==TrapState.Disabled || t.State==TrapState.Triggered) && !t.GetComponent<AlarmBell>())).FirstOrDefault(t=>t);
                string newWay=line || mend?null:into.Select(wy=>wy.id).FirstOrDefault(id=>!TrapMechanism.All.Any(t=>t && (t.id==id+".wire" || t.tile==id && t.Live)) && anchors.Of(AnchorKind.WireEndpoint,id).Any());
                // No line to be had: the other combination, a net in the dark (the room's fires put out over it).
                bool dark=!line && !mend && newWay==null && w.LitIn(r)>0;
                var spot=line || mend || newWay!=null || dark?FindNet(w,r):null;
                var c=new AmbushCandidate{group=g.id,kind="combo",tile=plan.rooms[r].id,note=$"{g.id}:combo:{plan.rooms[r].id}",score=seenRooms.Contains(r)?3.6f:1.2f,site=(spot,line,newWay,mend,dark),evidence=ev(r)};
                if(!line && !mend && newWay==null && !dark)c.reason="no line of theirs into the room for a bell, none to mend, and no free passage to string one";
                else if(spot==null)c.reason="no wall and roof to rig a net from";
                c.parts.Add(("net@"+plan.rooms[r].id,AmbushPlanner.Net));
                if(newWay!=null || mend){c.parts.Add(("wire@"+(newWay??mend.tile),AmbushPlanner.Wire));c.roles=new[]{ScavRole.WirePlacer};}
                if(dark)c.parts.Add(("lights@"+plan.rooms[r].id,AmbushPlanner.Lights));
                else c.parts.Add(("alarm@"+(line?line.tile:mend?mend.tile:newWay??"?"),AmbushPlanner.Alarm));
                list.Add(c);
            }
        // ---- Section 46's further patterns (AmbushPattern runs them once the members have walked to their places) ----
        Vector3 DoorTo(int r,string wayId){var port=plan.rooms[r].ports.FirstOrDefault(p=>p.link==wayId);return port!=null?w.transform.TransformPoint(port.floor):Vector3.zero;}
        var looseLoot=w.GetComponentsInChildren<LootItem>(false).Where(l=>l && !l.Claimed).ToList();
        LootItem LootIn(int r)=>looseLoot.Where(l=>w.RoomHolds(r,l.transform.position)).OrderByDescending(l=>l.TotalValue).FirstOrDefault();
        // False retreat: a wounded member in view in one room, waiting members just inside the next, cover beyond them.
        foreach(int r in g.territory.Where(x=>x>0 && x<plan.rooms.Count).OrderByDescending(x=>seenRooms.Contains(x)))
            foreach(var wy in plan.ways.Where(x=>(x.a==r || x.b==r) && !x.azure))
            {
                int q=wy.a==r?wy.b:wy.a;
                if(q<=0 || !g.territory.Contains(q))continue;
                var c=new AmbushCandidate{group=g.id,kind="falseretreat",tile=plan.rooms[q].id,note=$"{g.id}:falseretreat:{plan.rooms[r].id}>{plan.rooms[q].id}:d{day}",score=seenRooms.Contains(r)?2.2f:.7f,evidence=ev(r)!=""?ev(r):ev(q)};
                c.parts.Add(("bait@lure:"+plan.rooms[r].id,AmbushPlanner.Bait));c.parts.Add(("hide@"+c.note,AmbushPlanner.Hide));c.optional.Add(("hide2@"+c.note,AmbushPlanner.Hide));
                c.roles=new[]{ScavRole.Baiter,ScavRole.Hider};c.optionalRoles=new[]{ScavRole.Hider};
                var dr=DoorTo(r,wy.id);var dq=DoorTo(q,wy.id);
                var lure=FloorSpots(w,r,2).Where(x=>Flat(x-dr).magnitude>=3 && Flat(x-dr).magnitude<=7).OrderBy(x=>Flat(x-dr).magnitude).FirstOrDefault();
                // Out of the eye line of someone chasing the lure through the doorway into the room: hidden from the doorway, or
                // well to one side of the way in (a chaser looks where the lure runs, into the room).
                bool OffTheChase(Vector3 x)=>!TrapAnchors.Sight(dq+Vector3.up*1.6f,x+Vector3.up) || Vector3.Angle(Flat(x-dq),Flat(w.Rooms[q].position-dq))>=40;
                var hidden=FloorSpots(w,q,2.5f).Where(x=>Flat(x-dq).magnitude>=3.5f && Flat(x-dq).magnitude<=8 && (lure==Vector3.zero || !TrapAnchors.Sight(lure+Vector3.up*1.6f,x+Vector3.up)) && OffTheChase(x)).OrderBy(x=>Flat(x-dq).magnitude).ToList();
                var spots=new List<Vector3>();foreach(var x in hidden)if(spots.All(y=>Flat(y-x).magnitude>=2.5f)){spots.Add(x);if(spots.Count==2)break;}
                var cover=spots.Count>0?FloorSpots(w,q,2).Where(x=>Flat(x-dq).magnitude>spots.Max(y=>Flat(y-dq).magnitude)+2).OrderByDescending(x=>Flat(x-dq).magnitude).FirstOrDefault(x=>Reachable(lure,x) && AmbushErrand.Way(lure,x)==""):Vector3.zero;   // the lure's own run passes no live trap
                if(dr==Vector3.zero || dq==Vector3.zero)c.reason="no doorway between the rooms";
                else if(lure==Vector3.zero)c.reason="nowhere for the lure to stand in view";
                else if(spots.Count==0)c.reason="nowhere to wait unseen past the doorway";
                else if(cover==Vector3.zero)c.reason="no cover beyond the waiting place";
                else{var zone=spots.Aggregate(Vector3.zero,(s,x)=>s+x)/spots.Count;c.site=new PatternSite{room=q,from=r,lure=lure,cover=cover,zone=zone,spots=spots,facing=dq-zone,radius=Mathf.Max(3,spots.Count>1?Flat(spots[0]-spots[1]).magnitude*.5f+2.5f:3)};}
                list.Add(c);
            }
        // Closing jaw: a room with two ways in; a member waits beside each, both close when the party reaches the middle.
        foreach(int r in g.territory.Where(x=>x>0 && x<plan.rooms.Count).OrderByDescending(x=>seenRooms.Contains(x)))
        {
            var doors=plan.rooms[r].ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).ToList();
            var c=new AmbushCandidate{group=g.id,kind="closingjaw",tile=plan.rooms[r].id,note=$"{g.id}:closingjaw:{plan.rooms[r].id}:d{day}",score=seenRooms.Contains(r)?2f:.6f,evidence=ev(r)};
            c.parts.Add(("hide@"+c.note+":a",AmbushPlanner.Hide));c.parts.Add(("hide@"+c.note+":b",AmbushPlanner.Hide));
            c.roles=new[]{ScavRole.Flanker,ScavRole.Flanker};
            if(doors.Count<2){c.reason="the room has only one way in";list.Add(c);continue;}
            var pair=(from a in doors from b in doors where a!=b select (a,b)).OrderByDescending(x=>Flat(x.a-x.b).magnitude).First();
            var centre=w.Rooms[r].position;
            var axis=Flat(pair.b-pair.a).normalized;
            Vector3 Beside(Vector3 door)=>FloorSpots(w,r,1.5f).Where(x=>Flat(x-door).magnitude>=2 && Flat(x-door).magnitude<=5 && Vector3.Cross(axis,Flat(x-door)).magnitude>=1.2f).OrderBy(x=>Flat(x-door).magnitude).FirstOrDefault();
            var sa=Beside(pair.a);var sb=Beside(pair.b);
            if(sa==Vector3.zero || sb==Vector3.zero)c.reason="nowhere to wait beside both doorways";
            else c.site=new PatternSite{room=r,zone=centre,spots=new List<Vector3>{sa,sb},facing=Vector3.zero,radius=Mathf.Clamp(Flat(pair.a-pair.b).magnitude*.2f,2.2f,3.5f)};
            list.Add(c);
        }
        // False corpse: a member lies by the treasure of a room as if dead; its breathing gives it away.
        foreach(int r in g.territory.Where(x=>x>0 && x<plan.rooms.Count).OrderByDescending(x=>seenRooms.Contains(x)))
        {
            var loot=LootIn(r);
            var c=new AmbushCandidate{group=g.id,kind="falsecorpse",tile=plan.rooms[r].id,note=$"{g.id}:falsecorpse:{plan.rooms[r].id}:d{day}",score=(seenRooms.Contains(r)?1.8f:.8f)+(loot?loot.TotalValue/200f:0),evidence=ev(r)!=""?ev(r):"treasure in "+plan.rooms[r].id};
            c.parts.Add(("hide@"+c.note,AmbushPlanner.Hide));c.roles=new[]{ScavRole.Hider};
            var lie=loot?FloorSpots(w,r,2).Where(x=>Flat(x-loot.transform.position).magnitude>=1 && Flat(x-loot.transform.position).magnitude<=2.6f).OrderBy(x=>Flat(x-loot.transform.position).magnitude).FirstOrDefault():Vector3.zero;
            if(!loot)c.reason="no treasure lying in the room";
            else if(lie==Vector3.zero)c.reason="no floor to lie on beside the treasure";
            else c.site=new PatternSite{room=r,zone=lie,spots=new List<Vector3>{lie},facing=loot.transform.position-lie,loot=loot};
            list.Add(c);
        }
        // Loot guard: a member keeps watch over loot in the group's den (or another room of theirs).
        foreach(int r in g.dens.Concat(g.territory).Where(x=>x>0 && x<plan.rooms.Count).Distinct().Take(6))
        {
            var loot=LootIn(r);
            var c=new AmbushCandidate{group=g.id,kind="lootguard",tile=plan.rooms[r].id,note=$"{g.id}:lootguard:{plan.rooms[r].id}:d{day}",score=(g.dens.Contains(r)?1.2f:.5f)+(loot?loot.TotalValue/300f:0),evidence=(g.dens.Contains(r)?"loot in their den ":"loot in ")+plan.rooms[r].id};
            c.parts.Add(("hide@"+c.note,AmbushPlanner.Hide));c.roles=new[]{ScavRole.Guard};
            var at=loot?FloorSpots(w,r,1.5f).Where(x=>Flat(x-loot.transform.position).magnitude>=1.5f && Flat(x-loot.transform.position).magnitude<=3.5f).OrderBy(x=>Flat(x-loot.transform.position).magnitude).FirstOrDefault():Vector3.zero;
            if(!loot)c.reason="no loot to guard";
            else if(at==Vector3.zero)c.reason="nowhere to stand by the loot";
            else c.site=new PatternSite{room=r,zone=at,spots=new List<Vector3>{at},facing=w.Rooms[r].position-at,loot=loot};
            list.Add(c);
        }
        // Stalk: where injured or isolated prey was seen, a member waits and attacks only prey that is hurt or alone.
        {
            var prey=known.Where(f=>f.kind=="prey" && f.room>0 && f.room<plan.rooms.Count).OrderByDescending(f=>f.day).FirstOrDefault();
            int r=prey!=null?prey.room:-1;
            var c=new AmbushCandidate{group=g.id,kind="stalk",tile=r>0?plan.rooms[r].id:"none",note=$"{g.id}:stalk:{(r>0?plan.rooms[r].id:"none")}:d{day}",score=2.5f,evidence=prey!=null?$"prey seen {prey.about} in {plan.rooms[r].id}":""};
            c.parts.Add(("hide@"+c.note,AmbushPlanner.Hide));c.roles=new[]{ScavRole.Hider};
            if(prey==null)c.reason="no injured or isolated prey seen";
            else
            {
                var doors=plan.rooms[r].ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).ToList();
                var at=FloorSpots(w,r,3).OrderByDescending(x=>doors.Count>0?doors.Min(d=>Flat(x-d).magnitude):0).FirstOrDefault(x=>Reachable(w.Rooms[r].position,x));
                if(at==Vector3.zero)c.reason="nowhere to wait in the room";
                else c.site=new PatternSite{room=r,zone=at,spots=new List<Vector3>{at},facing=prey.at-at};
            }
            list.Add(c);
        }
        // Pitfall funnel: crates either side of a hidden pit leave the open way across it; pressure from the group pushes
        // prey onto it, and anything that does not know the pit falls in as readily.
        foreach(var pit in TrapMechanism.All.OfType<SpikePit>().Where(x=>x && (x.Live || x.State==TrapState.Exposed || x.State==TrapState.Triggered || x.State==TrapState.Disabled)))
        {
            int r=g.territory.FirstOrDefault(x=>x>0 && x<plan.rooms.Count && w.RoomHolds(x,pit.transform.position));
            if(r<=0)continue;
            var doors=plan.rooms[r].ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).ToList();
            var c=new AmbushCandidate{group=g.id,kind="funnel",tile=plan.rooms[r].id,note=$"{g.id}:funnel:{pit.id}:d{day}",score=seenRooms.Contains(r)?1.6f:.6f,evidence=(ev(r)!=""?ev(r)+"; ":"")+(pit.Discovered?"a pit the party has found, ":"a hidden pit, ")+pit.id};if(pit.Discovered)c.score*=.5f;
            c.parts.Add(("barricade@"+c.note,AmbushPlanner.Barricade));
            if(!pit.Live)c.parts.Add(("pit@"+pit.id,AmbushPlanner.Pit));   // an opened pit is covered again first (the cavity is there)
            if(doors.Count<2){c.reason="the pit's room has only one way in";list.Add(c);continue;}
            var pair=(from a in doors from b in doors where a!=b select (a,b)).OrderBy(x=>Mathf.Abs(Vector3.Cross(Flat(x.b-x.a).normalized,Flat(pit.transform.position-x.a)).magnitude)).First();
            var axis=Flat(pair.b-pair.a).normalized;var side=Vector3.Cross(Vector3.up,axis);
            float off=Vector3.Cross(axis,Flat(pit.transform.position-pair.a)).magnitude;
            float half=Mathf.Max(pit.half.x,pit.half.y);
            var crates=new List<Vector3>();
            foreach(int s in new[]{1,-1})for(int k=0;k<4;k++)
            {
                var at=pit.transform.position+side*s*(half+.75f+k*1.05f);
                if(!w.RoomHolds(r,at) || !TrapAnchors.Support(at+Vector3.up*.5f,out float y,1,1.5f) || !TrapAnchors.Headroom(new Vector3(at.x,y,at.z),.45f,1.2f))break;
                if(doors.Any(d=>Flat(d-at).magnitude<1.6f))break;
                // A Gallery's spiral stair is a way in as well (down to the lower level): no crate stands on its treads or closes its head.
                if(TrapDirector.StairKeep(w,r,at))break;
                crates.Add(new Vector3(at.x,y,at.z));
            }
            if(off>plan.rooms[r].width*.35f+1)c.reason="the pit is off the way between the doors";
            else if(crates.Count<2)c.reason="no room either side of the pit for crates";
            else c.site=new PatternSite{room=r,zone=pit.transform.position,spots=crates,facing=axis,pit=pit};
            list.Add(c);
        }
        // A net over a floor the party crosses (day 4+: a secondary trap): needs a wall to anchor it and a roof to hang it from.
        foreach(int r in g.territory.Where(x=>x>0 && x<plan.rooms.Count).OrderByDescending(x=>seenRooms.Contains(x)).Take(4))
        {
            var spot=FindNet(w,r);
            var c=new AmbushCandidate{group=g.id,kind="net",tile=plan.rooms[r].id,note=$"{g.id}:net:{plan.rooms[r].id}",score=seenRooms.Contains(r)?1.6f:.5f,site=spot,evidence=ev(r)};
            if(spot==null)c.reason="no wall and roof to rig a net from";
            c.parts.Add(("net@"+plan.rooms[r].id,AmbushPlanner.Net));list.Add(c);
        }
        // Relocation: survivors leave a den where they lost members or were found, for a room the party has not been seen in
        // (or, from day 3, toward the last sighting: more active tracking).
        if(lossRooms.Overlaps(g.dens) || seenRooms.Overlaps(g.dens))
        {
            var options=g.territory.Where(r=>r>0 && !g.dens.Contains(r) && DungeonDirector.Suits(Resources.Load<MonsterDefinition>("Hunt/"+g.tribe),plan,r)).ToList();
            // Only a den every member can walk to (the ruins' live traps they know of are not crossed on the way).
            var walkers=g.Alive.Where(m=>m.brain && m.brain.Life && !m.brain.Life.IsDead).Select(m=>m.brain.transform.position).ToList();
            options=options.Where(r=>walkers.All(at=>AmbushErrand.Way(at,w.Rooms[r].position)=="")).ToList();
            int to=-1;
            if(rule.tracking)
            {
                var last=known.Where(f=>f.kind=="seen" && f.room>=0).OrderByDescending(f=>f.time).FirstOrDefault();
                if(last!=null)to=First(options.Where(r=>r!=last.room).OrderBy(r=>ScavengerGroups.Hops(graph,r,last.room)));
            }
            if(to<0)to=First(options.Where(r=>!seenRooms.Contains(r)).OrderBy(r=>ScavengerGroups.Hops(graph,g.dens[0],r)));
            var c=new AmbushCandidate{group=g.id,kind="relocate",tile=to>=0?plan.rooms[to].id:"?",note=$"{g.id}:relocate",score=1.8f,site=to,evidence=lossRooms.Overlaps(g.dens)?"losses at the den":"party seen at the den"};
            if(to<0)c.reason="nowhere else in the territory suits it";
            list.Add(c);
        }
        return list;
    }
    BaitSite Site(KistaWorld w,ScavGroup g,int r,Vector3 door,Vector3 inward,Vector3 side,float width,TrapAnchors anchors,out string why)
    {
        why="";
        var room=w.plan.rooms[r];
        var hide=anchors.Of(AnchorKind.OverheadHide,room.id,false).OrderBy(a=>(a.position-(door+inward*.75f+Vector3.up*5.75f)).sqrMagnitude).FirstOrDefault();
        if(hide==null || (hide.position-(door+inward*.75f+Vector3.up*5.75f)).magnitude>.5f){why="no overhead hide surveyed at this arch";return null;}
        if(!hide.valid){why="overhead hide: "+hide.reason;return null;}
        if(hide.reserved!="" && hide.reserved!=g.id){why="hide reserved by "+hide.reserved;return null;}
        var bait=anchors.Of(AnchorKind.Bait,room.id,false).FirstOrDefault(a=>(a.position-(door+inward*2.2f)).magnitude<1);
        if(bait==null || !bait.valid){why="bait spot: "+(bait==null?"none":bait.reason);return null;}
        var lands=anchors.Of(AnchorKind.Landing,room.id).Where(a=>(a.position-(door+inward*1.3f)).magnitude<2.2f).ToList();
        if(lands.Count==0){why="no safe landing beside the arch";return null;}
        var climbs=anchors.Of(AnchorKind.Climb,room.id).Where(a=>Mathf.Abs(Vector3.Dot(a.position-door,side))<width*.5f+1.5f && Vector3.Dot(a.position-door,inward)<1.2f).ToList();
        if(climbs.Count==0){why="no climb line up to the hide";return null;}
        var climb=climbs[0];
        var climbFoot=climb.position-Vector3.up*2.75f;
        if(!TrapAnchors.Support(climbFoot+Vector3.up*.5f,out float cy,1,1)){why="no floor at the foot of the climb";return null;}
        climbFoot.y=cy;
        // A genuine spoil from the group's territory, nearest first: never a hoard, never one somebody stands over.
        var terr=new HashSet<int>(g.territory);
        var hoards=new HashSet<LootItem>(w.GetComponentsInChildren<HuntSpawner>(true).Where(h=>h.hoard).Select(h=>h.hoard));
        LootItem loot=null;float best=float.MaxValue;string from="";
        foreach(var l in w.GetComponentsInChildren<LootItem>(true))
        {
            if(l.Claimed || !l.gameObject.activeInHierarchy || hoards.Contains(l) || l.name.EndsWith("[bait]") || l.GetComponentInParent<MonsterBrain>())continue;
            if(l.TotalValue<AmbushTuning.Live.shinyValue)continue;
            int lr=RoomOf(l.transform.position);
            if(!terr.Contains(lr) || lr==0 || w.plan.rooms[lr].azure)continue;
            if(GoldenBait.All.Any(x=>x && x.Bait==l))continue;
            float d=(l.transform.position-door).magnitude-(lr==r?50:0)-l.TotalValue*.05f;
            if(d<best){best=d;loot=l;from=w.plan.rooms[lr].id;}
        }
        if(!loot){why="no genuine loot in the territory to bait with";return null;}
        // The flanker's post: further in, off the line from the passage, on floor that walks to the landing zone.
        Vector3 flank=Vector3.zero;
        var outside=door-inward*3+Vector3.up*1.6f;
        foreach(var o in anchors.Of(AnchorKind.Observation,room.id).OrderBy(a=>a.position.x))
        {
            var feet=o.position-Vector3.up*1.6f;
            if((feet-door).magnitude<5 || !TrapAnchors.Support(feet+Vector3.up*.5f,out float fy,1,1))continue;
            feet.y=fy;
            if(TrapAnchors.Sight(outside,feet+Vector3.up*1))continue;
            if(!TrapAnchors.Walk(feet,door+inward*1.6f,2))continue;
            flank=feet;break;
        }
        if(flank==Vector3.zero)
            foreach(int s in new[]{1,-1})
            {
                var p=door+inward*6+side*s*3;
                if(TrapAnchors.Support(p+Vector3.up*.5f,out float py,1,1.5f) && TrapAnchors.Headroom(new Vector3(p.x,py,p.z),.4f,1.8f)){flank=new Vector3(p.x,py,p.z);break;}
            }
        var site=new BaitSite{room=r,tile=room.id,door=door,inward=inward,side=side,width=width,hide=hide,bait=bait.position,climbFoot=climbFoot,flankSpot=flank,loot=loot,lootFrom=from};
        site.landings.AddRange(lands.Select(a=>a.position));
        // Rear guard: inside the room's other way in (it holds the back while the hiders drop), or the far side of the room.
        // Ranged lookout: well back in the room with a view of the passage, from where it signals the hiders.
        {
            var others=w.plan.rooms[r].ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).Where(d=>Flat(d-door).magnitude>3).ToList();
            var spots=FloorSpots(w,r,1.5f);
            var back=others.Count>0?others.OrderByDescending(d=>Flat(d-door).magnitude).First():Vector3.zero;
            site.rearSpot=back!=Vector3.zero?spots.Where(x=>Flat(x-back).magnitude>=1.5f && Flat(x-back).magnitude<=4).OrderBy(x=>Flat(x-back).magnitude).FirstOrDefault():spots.OrderByDescending(x=>Flat(x-door).magnitude).FirstOrDefault();
            var passage=door-inward*4+Vector3.up*1.2f;
            site.lookSpot=spots.Where(x=>Flat(x-door).magnitude>=8 && (flank==Vector3.zero || Flat(x-flank).magnitude>=4) && Flat(x-site.rearSpot).magnitude>=3 && TrapAnchors.Sight(x+Vector3.up*1.2f,passage)).OrderBy(x=>Flat(x-door).magnitude).FirstOrDefault();
        }
        // Fallback: the room centre of the group's first den, or this room's middle.
        int den=g.dens.FirstOrDefault(d=>d>0);
        site.fallback=den>0?w.Rooms[den].position:w.Rooms[r].position;
        return site;
    }

    // ---- Building what was accepted ------------------------------------------------------------------------------------
    static bool Unwatched(Vector3 at,float range=25)
    {
        foreach(var p in DungeonDirector.Party())if((p-at).magnitude<range)return false;
        return true;
    }
    // A cover laid again over a cavity that was open when the floor was last baked: the floor is walkable again, so the
    // navigation is rebuilt (in the background, as the trap director does when a trap changes hands).
    static void Renav(KistaWorld w){var s=w?w.GetComponentInChildren<Unity.AI.Navigation.NavMeshSurface>():null;if(s)TrapPaths.Refresh(s);}
    string Build(KistaWorld w,AmbushCandidate c,int day)
    {
        var g=ScavengerGroups.All.First(x=>x.id==c.group);
        var anchors=TrapAnchors.For(w);
        switch(c.kind)
        {
            case "goldenbait":
            {
                var s=(BaitSite)c.site;
                if(!s.loot || s.loot.Claimed)return "the bait is gone";
                if(!Unwatched(s.door))return "a player is too near to prepare unseen";
                if(!anchors.Reserve(s.hide,g.id))return "hide could not be reserved";
                s.crew=c.crew.Where(m=>m.role==ScavRole.Hider).Concat(c.crew.Where(m=>m.role==ScavRole.Flanker && s.flankSpot!=Vector3.zero || m.role==ScavRole.Guard && s.rearSpot!=Vector3.zero || m.role==ScavRole.Observer && s.lookSpot!=Vector3.zero)).ToList();
                if(s.crew.Count(m=>m.role==ScavRole.Hider)==0)return "no hider";
                string id=c.note;
                var gb=GoldenBait.Build(w,g,s,id,day);
                if(gb.hiders.Count==0){Destroy(gb.gameObject);anchors.Release(g.id);return "no body for the hider";}
                s.hide.used=id;
                if(!AmbushTuning.Live.Day(day).fallback)gb.Fallback=Vector3.zero;
                return "";
            }
            case "wire":
            {
                // A wire placer walks to the passage and strings the line there; killed or driven off on the way, nothing is laid.
                if(!TrapDirector.Live)return "no trap director";
                string way=(string)c.site;
                if(TrapMechanism.All.Any(t=>t && t.id==way+".wire" && t.State!=TrapState.Destroyed))return "a wire is already there";
                var ends=anchors.Of(AnchorKind.WireEndpoint,way).ToList();
                if(ends.Count==0)return "no valid wire site";
                var goal=ends.Aggregate(Vector3.zero,(s,a)=>s+a.position)/ends.Count;
                if(TrapAnchors.Support(goal+Vector3.up*.5f,out float gy,1,2.5f))goal.y=gy;
                var m=c.crew.FirstOrDefault(x=>x.role==ScavRole.WirePlacer);
                if(m==null)return "no wire placer";
                var b=BodyFor(m);
                if(!b)return "no body for the wire placer";
                {var route=AmbushErrand.Way(b.transform.position,goal);if(route!="")return "wire placer: "+route;}
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Wire",group=g.id,tile=c.tile,day=day,at=goal,state="Laying"});
                rec.members.Clear();rec.members.Add(m.id+" WirePlacer");rec.site=way;
                pendingLines.Add(way);
                var start=b.transform.position;
                var job=AmbushErrand.Send(b,goal,"lay a wire on "+way,2.5f,e=>
                {
                    pendingLines.Remove(way);
                    var r=AmbushLedger.Find(c.note);
                    Tripwire wire=null;string why="no trap director";
                    if(TrapDirector.Live && TrapDirector.Live.PlaceWire(way,g.tribe.ToString(),out wire,out why))
                    {
                        Fresh(w,wire.a,wire.b,c.note);
                        if(r!=null){r.state="Armed";r.at=wire.Mid;r.outcome=$"laid by {m.id} after walking {e.Walked:F0} m";}
                        if(pendingBells.TryGetValue(way,out var bell)){pendingBells.Remove(way);AlarmBell.Hang(wire,bell.g,bell.id);var br=AmbushLedger.Find(bell.id);if(br!=null){br.state="Armed";br.at=wire.Mid;}}
                        Note($"AMBUSH wire {c.note}: {m.id} walked {e.Walked:F0} m from {start:F0} and strung {wire.id}");
                    }
                    else{if(r!=null){r.state="Abandoned";r.outcome="could not string it: "+why;}Note($"AMBUSH wire {c.note}: could not string it ({why})");}
                    g.ClearRoles(c.note);AmbushLedger.Changed();
                },e=>
                {
                    pendingLines.Remove(way);
                    var r=AmbushLedger.Find(c.note);if(r!=null){r.state="Abandoned";r.outcome=e.Outcome;}
                    if(pendingBells.TryGetValue(way,out var bell)){pendingBells.Remove(way);var br=AmbushLedger.Find(bell.id);if(br!=null){br.state="Abandoned";br.outcome="its line was never laid";}}
                    g.ClearRoles(c.note);AmbushLedger.Changed();
                    Note($"AMBUSH wire {c.note}: {m.id} gave up ({e.Outcome})");
                });
                if(!job){pendingLines.Remove(way);rec.state="Abandoned";return "the wire placer could not set out";}
                AmbushLedger.Changed();
                return "";
            }
            case "repair":
            {
                // The repairer walks to the trap and resets it there.
                var t=(TrapMechanism)c.site;
                var m=c.crew.FirstOrDefault(x=>x.role==ScavRole.WirePlacer);
                if(m==null)return "no one to repair it";
                // Either end of a line, or a step to either side of it, will do to work it from.
                var goals=new List<Vector3>();
                if(t is Tripwire tw)foreach(var at in new[]{tw.Slack.transform.position,tw.Tensioned.transform.position,tw.Mid+tw.Normal,tw.Mid-tw.Normal})goals.Add(at);
                else goals.Add(t.transform.position);
                for(int k=0;k<goals.Count;k++){var gk=goals[k];if(TrapAnchors.Support(gk+Vector3.up*.5f,out float ry,1,2.5f))gk.y=ry;goals[k]=gk;}
                var b=BodyFor(m);
                if(!b)return "no body for the repairer";
                string route="";var goal=goals[0];
                foreach(var gk in goals){route=AmbushErrand.Way(b.transform.position,gk,t);if(route==""){goal=gk;break;}}
                if(route!="")return "repairer: "+route+(NavMesh.SamplePosition(b.transform.position,out _,2,NavMesh.AllAreas)?" (at the trap)":" (where it stands, "+b.transform.position.ToString("F1")+(b.GetComponent<AmbushPerch>()?", perched":"")+")");
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Repair",group=g.id,tile=c.tile,day=day,at=goal,state="Walking"});
                rec.members.Clear();rec.members.Add(m.id+" repairer");rec.site=t.id;
                var job=AmbushErrand.Send(b,goal,"repair "+t.id,2.5f,e=>
                {
                    var r=AmbushLedger.Find(c.note);
                    string why="the trap is gone";
                    if(t && t.Repair(g.tribe.ToString(),out why)){if(r!=null){r.state=t.State.ToString();r.outcome=$"repaired by {m.id} after walking {e.Walked:F0} m";}Note($"AMBUSH repair {t.id}: {m.id} walked {e.Walked:F0} m and reset it ({t.State})");
                        if(t is Tripwire rw && pendingBells.TryGetValue(rw.tile,out var bell)){pendingBells.Remove(rw.tile);AlarmBell.Hang(rw,bell.g,bell.id);var br=AmbushLedger.Find(bell.id);if(br!=null){br.state="Armed";br.at=rw.Mid;}}}
                    else if(r!=null){r.state="Abandoned";r.outcome="could not repair: "+why;}
                    g.ClearRoles(c.note);AmbushLedger.Changed();
                },e=>{var r=AmbushLedger.Find(c.note);if(r!=null){r.state="Abandoned";r.outcome=e.Outcome;}g.ClearRoles(c.note);AmbushLedger.Changed();});
                if(!job){rec.state="Abandoned";return "the repairer could not set out";}
                job.ignore=t;
                AmbushLedger.Changed();
                return "";
            }
            case "alarm":
            {
                string way=(string)c.site;
                var wire=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==way+".wire" && t.Live);
                if(wire)
                {
                    AlarmBell.Hang(wire,g,c.note);
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="AlarmLine",group=g.id,tile=c.tile,day=day,at=wire.Mid,state="Armed",site=wire.id});
                    return "";
                }
                // Tonight's line is still being laid: the bell goes on it when it is strung.
                if(!pendingLines.Contains(way))return "no live line to hang the bell on";
                pendingBells[way]=(g,c.note);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="AlarmLine",group=g.id,tile=c.tile,day=day,state="Waiting",outcome="waits for tonight's line",site=way+".wire"});
                return "";
            }
            case "falseretreat": case "closingjaw": case "falsecorpse": case "lootguard": case "stalk":
            {
                // Members walk to their places; the pattern runs once they are all there (AmbushPattern).
                var s=(PatternSite)c.site;
                if(!Unwatched(s.zone))return "a player is too near to prepare unseen";
                var kind=c.kind switch{"falseretreat"=>AmbushPattern.Kind.FalseRetreat,"closingjaw"=>AmbushPattern.Kind.ClosingJaw,"falsecorpse"=>AmbushPattern.Kind.FalseCorpse,"lootguard"=>AmbushPattern.Kind.LootGuard,_=>AmbushPattern.Kind.Stalk};
                // Who goes where: (member, role, spot, facing, the actor rather than a post).
                var places=new List<(ScavMember m,ScavRole role,Vector3 spot,Vector3 facing,bool actor)>();
                var crew=c.crew.ToList();
                if(kind==AmbushPattern.Kind.FalseRetreat)
                {
                    var lure=crew.FirstOrDefault(m=>m.role==ScavRole.Baiter);if(lure==null)return "no lure";
                    places.Add((lure,ScavRole.Baiter,s.lure,s.lure-s.cover,true));
                    var hiders=crew.Where(m=>m.role==ScavRole.Hider).ToList();if(hiders.Count==0)return "no one to wait in cover";
                    for(int k=0;k<hiders.Count && k<s.spots.Count;k++)places.Add((hiders[k],ScavRole.Hider,s.spots[k],s.facing,false));
                }
                else if(kind==AmbushPattern.Kind.ClosingJaw)
                {
                    var sides=crew.Where(m=>m.role==ScavRole.Flanker).ToList();if(sides.Count<2)return "a jaw needs two sides";
                    for(int k=0;k<2;k++)places.Add((sides[k],ScavRole.Flanker,s.spots[k],s.zone-s.spots[k],false));
                }
                else
                {
                    var role=kind==AmbushPattern.Kind.LootGuard?ScavRole.Guard:ScavRole.Hider;
                    var m=crew.FirstOrDefault(x=>x.role==role);if(m==null)return "no "+role;
                    places.Add((m,role,s.spots[0],s.facing,kind==AmbushPattern.Kind.FalseCorpse));
                }
                // Every way is checked before anyone sets out. One who cannot get there (shut in past a trap it knows) gives
                // its place to a free member who can.
                var bodies=new List<MonsterBrain>();
                for(int k=0;k<places.Count;k++)
                {
                    var pl=places[k];
                    var b=BodyFor(pl.m);
                    string route=b?AmbushErrand.Way(b.transform.position,pl.spot):"no body";
                    if(route!="")
                    {
                        var spare=g.Alive.Where(x=>x.role==ScavRole.None && x.brain && !x.brain.Life.IsDead && !x.HeldElsewhere(c.note) && places.All(q=>q.m!=x)
                            && (pl.role==ScavRole.Baiter || x.Health01>=AmbushTuning.Live.woundedAt) && AmbushErrand.Way(x.brain.transform.position,pl.spot)=="")
                            .OrderBy(x=>Flat(x.brain.transform.position-pl.spot).magnitude).FirstOrDefault();
                        if(spare==null)return pl.m.id+": "+route;
                        if(pl.m.brain)PopulationLedger.Release(pl.m.brain,c.note);
                        pl.m.role=ScavRole.None;pl.m.post="";c.crew.Remove(pl.m);
                        spare.role=pl.role;spare.post=c.note;PopulationLedger.Reserve(spare.brain,c.note);c.crew.Add(spare);
                        Note($"AMBUSH {c.kind} {c.note}: {pl.m.id} cannot get there ({route}); {spare.id} goes instead");
                        pl.m=spare;places[k]=pl;b=spare.brain;
                    }
                    bodies.Add(b);
                }
                var pat=AmbushPattern.Make(w,kind,c.note,g);
                pat.zone=s.zone;pat.radius=s.radius;pat.cover=s.cover;
                if(s.loot){pat.loot=s.loot;pat.lootAt=s.loot.transform.position;}
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind=kind.ToString(),group=g.id,tile=c.tile,day=day,at=s.zone,state="Walking"});
                rec.members.Clear();rec.members.AddRange(places.Select(x=>x.m.id+" "+x.role));
                rec.places.Clear();rec.places.AddRange(places.Select(x=>new AmbushLedger.Place{role=x.role.ToString(),member=x.m.id,spot=x.spot,facing=x.facing,actor=x.actor}));
                rec.cover=s.cover;rec.radius=s.radius;rec.room=s.room;if(s.loot){rec.loot=s.loot.itemName;rec.lootAt=s.loot.transform.position;}
                pat.pending=places.Count;
                // One who gives up on the way (caught in a fight, shut off) hands its place to a free member who can get
                // there; only when nobody can is the pattern short-handed.
                var tried=new HashSet<ScavMember>(places.Select(x=>x.m));
                void SendTo(ScavMember who,MonsterBrain body,ScavRole role,Vector3 spot,Vector3 facing,bool actor)
                {
                    var job=AmbushErrand.Send(body,spot,c.kind+" place in "+c.tile,.5f,e=>{pat.Arrive(e.Brain,role,spot,facing,actor);Note($"AMBUSH {c.kind} {c.note}: {who.id} walked {e.Walked:F0} m to its place ({role})");},
                        e=>
                        {
                            if(who.brain)PopulationLedger.Release(who.brain,c.note);
                            who.role=ScavRole.None;who.post="";
                            var spare=pat.Resolved?null:g.Alive.Where(x=>x.role==ScavRole.None && x.brain && !x.brain.Life.IsDead && !tried.Contains(x) && !x.HeldElsewhere(c.note) && !x.brain.GetComponent<AmbushErrand>()
                                && (role==ScavRole.Baiter || x.Health01>=AmbushTuning.Live.woundedAt) && AmbushErrand.Way(x.brain.transform.position,spot)=="").OrderBy(x=>Flat(x.brain.transform.position-spot).magnitude).FirstOrDefault();
                            if(spare==null){Note($"AMBUSH {c.kind} {c.note}: {who.id} gave up ({e.Outcome}); nobody free to take its place");pat.Failed(who.id+" gave up ("+e.Outcome+")");return;}
                            tried.Add(spare);spare.role=role;spare.post=c.note;PopulationLedger.Reserve(spare.brain,c.note);
                            var rec2=AmbushLedger.Find(c.note);if(rec2!=null)foreach(var pr in rec2.places)if(pr.member==who.id && pr.spot==spot)pr.member=spare.id;
                            Note($"AMBUSH {c.kind} {c.note}: {who.id} gave up ({e.Outcome}); {spare.id} goes instead");
                            SendTo(spare,spare.brain,role,spot,facing,actor);
                        });
                    if(!job)pat.Failed(who.id+" could not set out");
                }
                for(int k=0;k<places.Count;k++)
                {
                    var pl=places[k];var b=bodies[k];
                    if(Flat(b.transform.position-pl.spot).magnitude<1.5f){pat.Arrive(b,pl.role,pl.spot,pl.facing,pl.actor);continue;}
                    SendTo(pl.m,b,pl.role,pl.spot,pl.facing,pl.actor);
                }
                Note($"AMBUSH {c.kind} {c.note}: {string.Join(", ",places.Select(x=>x.m.id+" "+x.role+" to "+x.spot.ToString("F0")))}");
                AmbushLedger.Changed();
                return "";
            }
            case "funnel":
            {
                // Crates either side of the hidden pit, stacked last (like a barricade) once the night's errands are walked.
                var s=(PatternSite)c.site;
                if(!s.pit || s.pit.State==TrapState.Destroyed)return "the pit is gone";
                if(!s.pit.Live && (!TrapDirector.Live || !TrapDirector.Live.CoverPit(s.pit,g.tribe.ToString(),out var cw)))return "the pit could not be covered again";
                if(!s.pit.Live)return "the pit is still open";
                Renav(w);
                if(!Unwatched(s.zone))return "a player is too near to prepare unseen";
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Funnel",group=g.id,tile=c.tile,day=day,at=s.zone,facing=s.facing,count=s.spots.Count,spots=s.spots.ToList(),state="Building",outcome="crates either side of "+s.pit.id});
                return "";
            }
            case "combo":
            {
                var (s,line,newWay,mend,dark)=((NetSpot,Tripwire,string,Tripwire,bool))c.site;
                if(!TrapDirector.Live)return "no trap director";
                if(!line && !mend && newWay==null && !dark)return "no line for the bell";
                if(line && !line.Live)return "the line is gone";
                if(!Unwatched(s.floor))return "a player is too near to prepare unseen";
                string id=c.tile+".net2."+g.id;   // a second net may hang in a room that has one, where the spacing allows
                if(TrapMechanism.All.Any(t=>t && t.id==id))return "a net is already there";
                // The line first (a new one is walked to and strung; the bell waits for it), then the net.
                string bellOn,darkNote="";
                if(dark)
                {
                    var put=w.Extinguish(s.room,3,g.id);
                    if(put.Count==0)return "no fire left to put out";
                    bellOn="";
                    foreach(var at in put)AmbushSigns.Tracks(w.transform,at,at+(s.floor-at).normalized*2,at.GetHashCode());
                    darkNote=$"{put.Count} fires put out";
                }
                else if(line){AlarmBell.Hang(line,g,c.note);bellOn=line.id;}
                else if(mend)
                {
                    // Their own line, sprung or made safe: a member walks out, resets it, and hangs the bell on it.
                    var fix=new AmbushCandidate{group=g.id,kind="repair",tile=mend.tile,note=c.note+":mend",site=mend,crew=c.crew};
                    string fail=Build(w,fix,day);
                    if(fail!="")return "its line: "+fail;
                    pendingBells[mend.tile]=(g,c.note+":bell");
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note+":bell",kind="AlarmLine",group=g.id,tile=mend.tile,day=day,state="Waiting",outcome="waits for the combination's line to be mended",site=mend.id});
                    bellOn=mend.id+" (being mended)";
                }
                else
                {
                    var wire=new AmbushCandidate{group=g.id,kind="wire",tile=newWay,note=c.note+":wire",site=newWay,crew=c.crew};
                    string fail=Build(w,wire,day);
                    if(fail!="")return "its line: "+fail;
                    pendingBells[newWay]=(g,c.note+":bell");
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note+":bell",kind="AlarmLine",group=g.id,tile=newWay,day=day,state="Waiting",outcome="waits for the combination's line",site=newWay+".wire"});
                    bellOn=newWay+".wire (being strung)";
                }
                var net=TrapVariant.Spawn<NetTrap>(w.Rooms[s.room],id,c.tile,s.floor,s.rot,unchecked(w.plan.seed*31+day*7+s.room),g.tribe.ToString(),x=>{x.wall=s.wall-.01f;x.ceiling=s.ceiling;});
                if(!net)return "the net could not be rigged";
                TrapDirector.Live.Placed.Add(net);Physics.SyncTransforms();
                AmbushSigns.Fibres(w.transform,s.floor+s.rot*Vector3.right*(s.wall-.4f),id.GetHashCode());
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Combination",group=g.id,tile=c.tile,day=day,at=s.floor,state="Armed",outcome=dark?$"{darkNote} + net {id}":$"bell on {bellOn} + net {id}",site=id,room=s.room,rot=s.rot,wall=s.wall,ceiling=s.ceiling,count=dark?int.Parse(darkNote.Split(' ')[0]):0,loot=line?line.id:""});
                Note($"AMBUSH combo {c.note}: {(dark?darkNote:"bell on "+bellOn)}, net {id} over {s.floor:F1}");
                return "";
            }
            case "net":
            {
                var s=(NetSpot)c.site;
                if(!TrapDirector.Live)return "no trap director";
                if(!Unwatched(s.floor))return "a player is too near to prepare unseen";
                string id=c.tile+".net."+g.id;
                if(TrapMechanism.All.Any(t=>t && t.id==id))return "a net is already there";
                var net=TrapVariant.Spawn<NetTrap>(w.Rooms[s.room],id,c.tile,s.floor,s.rot,unchecked(w.plan.seed*31+day*7+s.room),g.tribe.ToString(),x=>{x.wall=s.wall-.01f;x.ceiling=s.ceiling;});
                if(!net)return "the net could not be rigged";
                TrapDirector.Live.Placed.Add(net);Physics.SyncTransforms();
                AmbushSigns.Fibres(w.transform,s.floor+s.rot*Vector3.right*(s.wall-.4f),id.GetHashCode());
                AmbushSigns.Tracks(w.transform,s.floor-s.rot*Vector3.forward*2,s.floor+s.rot*Vector3.right*(s.wall-.5f),id.GetHashCode()+1);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Net",group=g.id,tile=c.tile,day=day,at=s.floor,state=net.State.ToString(),outcome="rigged "+id,site=id,room=s.room,rot=s.rot,wall=s.wall,ceiling=s.ceiling});
                Note($"AMBUSH net {id}: rigged over {s.floor:F1} (wall {s.wall:F1} m, roof {s.ceiling:F1} m)");
                return "";
            }
            case "darkcorridor":
            {
                // The fires are put out at once (the night's work); the hider walks to its dark corner and waits there.
                var p=(Post)c.site;
                var hider=c.crew.FirstOrDefault(m=>m.role==ScavRole.Hider);
                if(hider==null)return "no hider";
                if(!Unwatched(p.at))return "a player is too near to prepare unseen";
                if(w.LitIn(p.room)==0)return "no lit fire to put out";
                var b=BodyFor(hider);
                if(!b)return "no body for the hider";
                {var route=AmbushErrand.Way(b.transform.position,p.at);if(route!="")return "hider: "+route;}
                var put=w.Extinguish(p.room,2,g.id);
                if(put.Count==0)return "no lit fire to put out";
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="DarkCorridor",group=g.id,tile=c.tile,day=day,at=p.at,state="Walking",outcome=$"{put.Count} fires put out"});
                rec.members.Clear();rec.members.Add(hider.id+" Hider");rec.room=p.room;rec.count=put.Count;rec.places.Add(new AmbushLedger.Place{role="Hider",member=hider.id,spot=p.at,facing=p.facing});
                void Post(MonsterBrain body)
                {
                    var post=AmbushPost.Hold(body,ScavRole.Hider,c.note,p.at,p.facing);post.reach=3f;
                    var e=AmbushLedger.Find(c.note);if(e!=null){e.state="Waiting";AmbushLedger.Changed();}
                    post.Woke+=(x,why)=>{var r=AmbushLedger.Find(c.note);if(r!=null){r.state="Sprung";r.outcome+="; woke: "+why;AmbushLedger.Changed();}};
                }
                if(Flat(b.transform.position-p.at).magnitude<1.5f)Post(b);
                else if(!AmbushErrand.Send(b,p.at,"wait in the dark in "+c.tile,.5f,e=>{Post(e.Brain);Note($"AMBUSH dark {c.note}: {hider.id} walked {e.Walked:F0} m to its dark corner");},
                    e=>{var r=AmbushLedger.Find(c.note);if(r!=null){r.state="Abandoned";r.outcome+="; hider gave up: "+e.Outcome;}g.ClearRoles(c.note);AmbushLedger.Changed();}))
                    Post(b);
                AmbushLedger.Changed();
                return "";
            }
            case "barricade":
            {
                var bar=(TrapAnchor)c.site;
                var prefab=Resources.Load<GameObject>("Breakables/Crate");
                if(!prefab)return "no crate to stack";
                if(!Unwatched(bar.position))return "a player is too near to prepare unseen";
                var door=bar.position-Vector3.up*1.25f;var inward=bar.normal.normalized;var side=Vector3.Cross(Vector3.up,inward);
                int n=Mathf.Max(2,Mathf.RoundToInt(bar.size.x/1.1f));
                bar.used=c.note;
                // Stacked last, by those who stay behind: the crates close the doorway only after the night's errands are
                // walked (they would block their own group's way through it). Kept in the ambush book until then, so a
                // reload while it waits still stacks it.
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Barricade",group=g.id,tile=c.tile,day=day,at=door,facing=inward,count=n,state="Building"});
                return "";
            }
            case "pit":
            {
                var pit=(SpikePit)c.site;
                if(!TrapDirector.Live)return "no trap director";
                if(!TrapDirector.Live.CoverPit(pit,g.tribe.ToString(),out var why))return why;
                Renav(w);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="PitCover",group=g.id,tile=c.tile,day=day,at=pit.transform.position,state=pit.State.ToString(),site=pit.id});
                return "";
            }
            case "relocate":
            {
                // The survivors walk to the new den (nothing is teleported); a den place not yet filled moves with the den.
                // A member out on tonight's errand (a wire placer, a repairer) follows once its job is done: the move is
                // the group's, not only of whoever happens to be idle when it is decided.
                int to=(int)c.site;
                var den=w.Rooms[to].position;int moving=0,moved=0,following=0;
                string id=c.note+":"+day;
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=id,kind="Relocation",group=g.id,tile=c.tile,day=day,at=den,state="Walking",room=to});
                var held=new List<string>();
                foreach(var m in g.Alive.ToList())
                {
                    if(m.brain)
                    {
                        var post=m.brain.GetComponent<AmbushPost>();
                        if(post && post.Holding || m.brain.GetComponent<AmbushPerch>()){held.Add(m.id+" posted ("+m.role+")");continue;}
                        bool busy=m.brain.GetComponent<AmbushErrand>() || m.role==ScavRole.WirePlacer;
                        if(busy){followers.Add(new Follower{group=g,member=m,to=to,id=id,tile=c.tile});following++;held.Add(m.id+" follows after its "+m.role+" job");continue;}
                        if(m.role!=ScavRole.None && m.role!=ScavRole.Retreat){held.Add(m.id+" "+m.role);continue;}
                        string why=Mover(w,g,m,to,id,c.tile);
                        if(why==""){moving++;continue;}
                        held.Add(m.id+" "+why);
                    }
                    else if(m.den && (m.role==ScavRole.None || m.role==ScavRole.Retreat))
                    {
                        var from=m.den.transform.position;
                        m.den.transform.position=den;m.room=to;moved++;
                        AmbushSigns.Tracks(w.transform,from,from+(den-from).normalized*3,c.note.GetHashCode()+moved);
                    }
                }
                if(moved+moving+following==0){string why="nobody free to move ("+string.Join("; ",held)+")";rec.state="Abandoned";rec.outcome=why;AmbushLedger.Changed();return why;}
                if(moving+following==0){rec.state="Moved";rec.outcome=$"{moved} den place(s) moved";}
                if(held.Count>0)Note($"AMBUSH relocate {g.id} to {c.tile}: {moving} walking, {moved} den places moved; {string.Join("; ",held)}");
                g.dens.Clear();g.dens.Add(to);
                AmbushLedger.Changed();
                return "";
            }
        }
        return "no builder for "+c.kind;
    }
    static int First(IEnumerable<int> rooms){foreach(int r in rooms)return r;return -1;}
    sealed class Follower {public ScavGroup group;public ScavMember member;public int to;public string id,tile;public float since=-1;}
    readonly List<Follower> followers=new();
    // One member's walk to its group's new den: "" when it set off, else why it stays.
    string Mover(KistaWorld w,ScavGroup g,ScavMember m,int to,string id,string tile)
    {
        if(!m.brain || !m.brain.Life || m.brain.Life.IsDead)return "dead";
        if(!m.brain.isActiveAndEnabled || m.brain.Target)return m.brain.Target?"hunting "+m.brain.Target.name:"brain off";
        var den=w.Rooms[to].position;
        // Room on the den floor: the centre, then a ring around it (level offsets: a vertical one would probe from mid-air).
        Vector3 spot=default;bool room=false;
        for(int k=0;k<12 && !room;k++){var off=k==0?Vector3.zero:Quaternion.Euler(0,k*137.5f,0)*Vector3.forward*(1.2f+.35f*k);room=MonsterBrain.Fits(m.brain.data,den+off,out spot);}
        if(!room)return "no room at the den";
        var way=AmbushErrand.Way(m.brain.transform.position,spot);
        if(way!="")return way;
        var from=m.brain.transform.position;var member=m;
        var job=AmbushErrand.Send(m.brain,spot,"move den to "+tile,.5f,e=>
        {
            member.room=to;
            e.Brain.Resettle(e.Brain.transform.position);
            AmbushSigns.Tracks(w.transform,from,from+(e.Brain.transform.position-from).normalized*3,id.GetHashCode()+member.id.GetHashCode());
            var r=AmbushLedger.Find(id);if(r!=null){r.state="Moved";r.outcome=$"{member.id} walked {e.Walked:F0} m to {tile}";r.members.Add(member.id+" moved");AmbushLedger.Changed();}
            Note($"AMBUSH relocate {g.id}: {member.id} walked {e.Walked:F0} m to {tile}");
        },e=>{Note($"AMBUSH relocate {g.id}: {member.id} gave up ({e.Outcome})");});
        return job?"":"could not set off";
    }
    // Members who were out on a job when their group moved follow it once the job is done.
    void Follow(KistaWorld w)
    {
        for(int i=followers.Count-1;i>=0;i--)
        {
            var f=followers[i];
            if(f.member.dead || !f.member.brain || f.member.brain.Life.IsDead){followers.RemoveAt(i);continue;}
            if(f.member.brain.GetComponent<AmbushErrand>())continue;
            var held=f.member.brain.GetComponent<AmbushPost>();
            if(held && held.Holding || f.member.brain.GetComponent<AmbushPerch>()){followers.RemoveAt(i);Note($"AMBUSH relocate {f.group.id}: {f.member.id} keeps its post ({f.member.role}); it rejoins its group later");continue;}
            // Just back from the job (its brain is handed back a moment later): give it a little while.
            if(f.since<0)f.since=Time.time;
            if((!f.member.brain.isActiveAndEnabled || f.member.brain.Target) && Time.time-f.since<20)continue;
            followers.RemoveAt(i);
            string why=Mover(w,f.group,f.member,f.to,f.id,f.tile);
            if(why!="")
            {
                Note($"AMBUSH relocate {f.group.id}: {f.member.id} stays after its job ({why})");
                var r=AmbushLedger.Find(f.id);if(r!=null && r.state=="Walking" && !followers.Any(x=>x.id==f.id)){r.state="Moved";r.outcome=$"den moved; {f.member.id} stays ({why})";AmbushLedger.Changed();}
            }
        }
    }
    // Barricades waiting in the book are stacked once no errand is out (see the barricade builder).
    void StackBarricades(KistaWorld w)
    {
        var due=AmbushLedger.Encounters.Where(e=>(e.kind=="Barricade" || e.kind=="Funnel") && e.state=="Building").ToList();
        if(due.Count==0 || FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude).Length>0)return;
        var prefab=Resources.Load<GameObject>("Breakables/Crate");
        foreach(var e in due)
        {
            var name=(e.kind=="Funnel"?"Funnel ":"Barricade ")+e.id;
            var old=w.transform.Find(name);
            var holder=old?old:new GameObject(name).transform;
            if(!old)holder.SetParent(w.transform,true);
            var inward=e.facing.sqrMagnitude>.01f?e.facing.normalized:Vector3.forward;var side=Vector3.Cross(Vector3.up,inward);
            int n=Mathf.Max(2,e.count);
            if(prefab && holder.childCount==0 && e.kind=="Funnel")foreach(var at in e.spots)Instantiate(prefab,at,Quaternion.LookRotation(e.facing.sqrMagnitude>.01f?e.facing:Vector3.forward),holder).name="Crate (funnel)";
            else if(prefab && holder.childCount==0)for(int k=0;k<n;k++)
            {
                var at=e.at+inward*.9f+side*((k-(n-1)*.5f)*1.05f);
                if(!TrapAnchors.Support(at+Vector3.up*.5f,out float y,1,1))continue;
                Instantiate(prefab,new Vector3(at.x,y,at.z),Quaternion.LookRotation(inward),holder).name="Crate (barricade)";
            }
            e.state="Standing";e.outcome=holder.childCount+" crates";
            Note($"AMBUSH {(e.kind=="Funnel"?"funnel":"barricade")} {e.id}: {holder.childCount} crates stacked {(e.kind=="Funnel"?"either side of the pit":"across the doorway")}");
        }
        AmbushLedger.Changed();
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    // A walkable way between two floor points (the whole way on the navigation mesh).
    static bool Reachable(Vector3 a,Vector3 b)
    {
        if(!UnityEngine.AI.NavMesh.SamplePosition(a,out var x,2,UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.SamplePosition(b,out var y,1,UnityEngine.AI.NavMesh.AllAreas))return false;
        var path=new UnityEngine.AI.NavMeshPath();
        return UnityEngine.AI.NavMesh.CalculatePath(x.position,y.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
    }
    // ---- Helpers for errands and new sites ----------------------------------------------------------------------------
    readonly HashSet<string> pendingLines=new();
    readonly Dictionary<string,(ScavGroup g,string id)> pendingBells=new();
    public int Investigations {get;private set;}
    // A member's body for an errand: its living body, or its den sends it out (one of the den's own places).
    static MonsterBrain BodyFor(ScavMember m)
    {
        if(m.brain && m.brain.Life && !m.brain.Life.IsDead)return m.brain;
        if(m.brain || !m.den || !m.den.monster || ScavengerGroups.Unspawned(m.den)<=0)return null;
        if(!HuntSpawner.Space(m.den.transform.position,m.den.monster.radius,m.den.monster.height,out var spot))return null;
        var b=m.den.SendTo(spot,m.den.transform.rotation);
        if(b)m.brain=b;
        return b;
    }
    // Standing spots on a room's floor (a grid in the room's own frame), clear of the doorways.
    static List<Vector3> FloorSpots(KistaWorld w,int r,float doorClear)
    {
        var list=new List<Vector3>();
        var room=w.Rooms[r];var pr=w.plan.rooms[r];
        var doors=pr.ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).ToList();
        float hx=pr.width*.5f-1.2f,hz=pr.length*.5f-1.2f;
        for(float x=-hx;x<=hx+.01f;x+=1.5f)for(float z=-hz;z<=hz+.01f;z+=1.5f)
        {
            var at=room.TransformPoint(new Vector3(x,0,z));
            if(!TrapAnchors.Support(at+Vector3.up*.5f,out float y,1,1.5f) || Mathf.Abs(y-room.position.y)>.4f)continue;
            var floor=new Vector3(at.x,y,at.z);
            if(doors.Any(d=>Vector3.Distance(d,floor)<doorClear) || !TrapAnchors.Headroom(floor,.4f,1.9f))continue;
            list.Add(floor);
        }
        return list;
    }
    public sealed class NetSpot{public int room;public Vector3 floor;public Quaternion rot;public float wall,ceiling;}
    // A net needs a level floor about two paces out from a wall face that runs on past the cleat, a roof it can hang
    // from, and no other trap close by. Prefers the way the party walked (near a doorway they used).
    NetSpot FindNet(KistaWorld w,int r)
    {
        var pr=w.plan.rooms[r];var room=w.Rooms[r];
        if(pr.height<4 || pr.height>9 || pr.azure)return null;
        float reach=TrapVariantData.For("net").radius+1.4f;
        var traps=TrapMechanism.All.Where(t=>t).Select(t=>t.transform.position).ToList();
        foreach(var floor in FloorSpots(w,r,2.5f).OrderBy(p=>pr.ports.Where(q=>!string.IsNullOrEmpty(q.link)).Min(q=>Vector3.Distance(w.transform.TransformPoint(q.floor),p))))
        {
            if(TrapAnchors.Protected(w,floor,TrapTuning.Live.doorClear*.6f,out _))continue;
            if(traps.Any(t=>Vector3.Distance(t,floor)<TrapTuning.Live.trapSpacing))continue;
            foreach(var dir in new[]{room.right,-room.right,room.forward,-room.forward})
            {
                if(!Physics.Raycast(floor+Vector3.up,dir,out var face,3.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || face.collider.GetComponentInParent<Health>())continue;
                float wall=Vector3.ProjectOnPlane(face.point-floor,Vector3.up).magnitude;
                if(wall<1.9f || wall>2.9f)continue;
                var rot=Quaternion.LookRotation(Vector3.Cross(dir,Vector3.up));
                var on=floor+Vector3.up+rot*Vector3.forward*reach;
                if(!Physics.Raycast(on,dir,out var face1,3.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || Mathf.Abs(Vector3.ProjectOnPlane(face1.point-floor-rot*Vector3.forward*reach,Vector3.up).magnitude-wall)>.15f)continue;
                if(Physics.Raycast(floor+Vector3.up*.3f,Vector3.up,out var roof,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && roof.point.y-floor.y<4)continue;
                return new NetSpot{room=r,floor=floor,rot=rot,wall=wall,ceiling=Mathf.Min(pr.height,9)-.1f};
            }
        }
        return null;
    }
    // Fresh evidence of a new line: scuffs along it and fibres at the pegs.
    static void Fresh(KistaWorld w,Vector3 a,Vector3 b,string note)
    {
        var mid=(a+b)*.5f;var along=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;var n=Vector3.Cross(Vector3.up,along);
        AmbushSigns.Tracks(w.transform,mid+n*1.2f+Vector3.down*.2f,mid-n*1.4f+Vector3.down*.2f,note.GetHashCode());
        AmbushSigns.Fibres(w.transform,new Vector3(a.x,mid.y-.2f,a.z),note.GetHashCode()+1);
    }
}
