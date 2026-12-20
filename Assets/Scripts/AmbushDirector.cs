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
public sealed class AmbushDirector : MonoBehaviour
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
    void OnEnable(){Stimulus.Raised+=Heard;PopulationLedger.NightApplied+=OnNight;}
    void OnDisable(){Stimulus.Raised-=Heard;PopulationLedger.NightApplied-=OnNight;}
    // Section 47 has one authority: DungeonDirector.Overnight calls PopulationLedger.Night once per day change and raises
    // NightApplied only the first time for a night id. The night's preparation follows that event; nothing here advances a day.
    public NightReport LastReport {get;private set;}
    void OnNight(NightReport r)
    {
        if(!world || world.plan==null || r.id!=PopulationLedger.NightId(world))return;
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
        if(!Ready(world)){waitFrames++;if(waitFrames<90)return;}
        if(!formed){ScavengerGroups.Form(world);formed=true;Formed++;Note($"AMBUSH groups seed {world.plan.seed} day {world.plan.day}: {string.Join("; ",ScavengerGroups.All)}");}
        // (the night itself arrives through OnNight)
        if(pendingDay>=0)
        {
            if(!Ready(world) && waitFrames++<90)return;
            // The night is long: members still on the heels of a party that has left stand down first (their memory runs
            // out within seconds), so a stale chase never holds a member out of the night's plans.
            var hunting=ScavengerGroups.All.SelectMany(g=>g.Alive).Where(m=>m.brain && m.brain.enabled && m.brain.Target && !m.brain.Life.IsDead).ToList();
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
        foreach(var g in ScavengerGroups.All)
        {
            foreach(var m in g.members)
            {
                if(m.dead)continue;
                if(m.brain && m.brain.Life.IsDead)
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
        var at=c.site is BaitSite s?s.door:c.site is Post p?p.at:Vector3.zero;
        return g.Reserve(c.note,at,need,null,out var why,out c.crew)?"":why;
    }

    // ---- Candidates ----------------------------------------------------------------------------------------------------
    public sealed class BaitSite
    {
        public int room;public string tile;public Vector3 door,inward,side,bait,climbFoot,flankSpot,fallback;public float width;
        public TrapAnchor hide;public readonly List<Vector3> landings=new();
        public LootItem loot;public string lootFrom="";
        public List<ScavMember> crew=new();
    }
    public sealed class Post{public int room;public Vector3 at,facing;public string tile;}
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
                c.roles=new[]{ScavRole.Hider};c.optionalRoles=new[]{ScavRole.Flanker};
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
                s.crew=c.crew.Where(m=>m.role==ScavRole.Hider).Concat(c.crew.Where(m=>m.role==ScavRole.Flanker && s.flankSpot!=Vector3.zero)).ToList();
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
                rec.members.Clear();rec.members.Add(m.id+" WirePlacer");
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
                if(route!="")return "repairer: "+route+(NavMesh.SamplePosition(b.transform.position,out _,2,NavMesh.AllAreas)?" (at the trap)":" (where it stands)");
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Repair",group=g.id,tile=c.tile,day=day,at=goal,state="Walking"});
                rec.members.Clear();rec.members.Add(m.id+" repairer");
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
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="AlarmLine",group=g.id,tile=c.tile,day=day,at=wire.Mid,state="Armed"});
                    return "";
                }
                // Tonight's line is still being laid: the bell goes on it when it is strung.
                if(!pendingLines.Contains(way))return "no live line to hang the bell on";
                pendingBells[way]=(g,c.note);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="AlarmLine",group=g.id,tile=c.tile,day=day,state="Waiting",outcome="waits for tonight's line"});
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
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note+":bell",kind="AlarmLine",group=g.id,tile=mend.tile,day=day,state="Waiting",outcome="waits for the combination's line to be mended"});
                    bellOn=mend.id+" (being mended)";
                }
                else
                {
                    var wire=new AmbushCandidate{group=g.id,kind="wire",tile=newWay,note=c.note+":wire",site=newWay,crew=c.crew};
                    string fail=Build(w,wire,day);
                    if(fail!="")return "its line: "+fail;
                    pendingBells[newWay]=(g,c.note+":bell");
                    AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note+":bell",kind="AlarmLine",group=g.id,tile=newWay,day=day,state="Waiting",outcome="waits for the combination's line"});
                    bellOn=newWay+".wire (being strung)";
                }
                var net=TrapVariant.Spawn<NetTrap>(w.Rooms[s.room],id,c.tile,s.floor,s.rot,unchecked(w.plan.seed*31+day*7+s.room),g.tribe.ToString(),x=>{x.wall=s.wall-.01f;x.ceiling=s.ceiling;});
                if(!net)return "the net could not be rigged";
                TrapDirector.Live.Placed.Add(net);Physics.SyncTransforms();
                AmbushSigns.Fibres(w.transform,s.floor+s.rot*Vector3.right*(s.wall-.4f),id.GetHashCode());
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Combination",group=g.id,tile=c.tile,day=day,at=s.floor,state="Armed",outcome=dark?$"{darkNote} + net {id}":$"bell on {bellOn} + net {id}"});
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
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Net",group=g.id,tile=c.tile,day=day,at=s.floor,state=net.State.ToString(),outcome="rigged "+id});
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
                rec.members.Clear();rec.members.Add(hider.id+" Hider");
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
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="PitCover",group=g.id,tile=c.tile,day=day,at=pit.transform.position,state=pit.State.ToString()});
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
                var rec=AmbushLedger.Add(new AmbushLedger.Encounter{id=id,kind="Relocation",group=g.id,tile=c.tile,day=day,at=den,state="Walking"});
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
        if(!m.brain || m.brain.Life.IsDead)return "dead";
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
        var due=AmbushLedger.Encounters.Where(e=>e.kind=="Barricade" && e.state=="Building").ToList();
        if(due.Count==0 || FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude).Length>0)return;
        var prefab=Resources.Load<GameObject>("Breakables/Crate");
        foreach(var e in due)
        {
            var name="Barricade "+e.id;
            var old=w.transform.Find(name);
            var holder=old?old:new GameObject(name).transform;
            if(!old)holder.SetParent(w.transform,true);
            var inward=e.facing.sqrMagnitude>.01f?e.facing.normalized:Vector3.forward;var side=Vector3.Cross(Vector3.up,inward);
            int n=Mathf.Max(2,e.count);
            if(prefab && holder.childCount==0)for(int k=0;k<n;k++)
            {
                var at=e.at+inward*.9f+side*((k-(n-1)*.5f)*1.05f);
                if(!TrapAnchors.Support(at+Vector3.up*.5f,out float y,1,1))continue;
                Instantiate(prefab,new Vector3(at.x,y,at.z),Quaternion.LookRotation(inward),holder).name="Crate (barricade)";
            }
            e.state="Standing";e.outcome=holder.childCount+" crates";
            Note($"AMBUSH barricade {e.id}: {holder.childCount} crates stacked across the doorway");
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
        if(m.brain && !m.brain.Life.IsDead)return m.brain;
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
