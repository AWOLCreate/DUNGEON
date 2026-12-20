using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
        LastReport=r;pendingDay=r.day;waitFrames=0;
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
            ScavengerGroups.Clear();GoldenBait.All.RemoveAll(g=>!g);
            if(world && world.plan!=null){watchedDay=world.plan.day;AmbushLedger.Begin(world.plan.expedition);carriedSeen=DayClock.CarriedOut;}
        }
        if(!world || world.plan==null || !AmbushTuning.Live.enabled || !Authority)return;
        if(!Ready(world)){waitFrames++;if(waitFrames<90)return;}
        if(!formed){ScavengerGroups.Form(world);formed=true;Formed++;Note($"AMBUSH groups seed {world.plan.seed} day {world.plan.day}: {string.Join("; ",ScavengerGroups.All)}");}
        // (the night itself arrives through OnNight)
        if(pendingDay>=0)
        {
            if(!Ready(world) && waitFrames++<90)return;
            int day=pendingDay;pendingDay=-1;watchedDay=day;
            bool carried=DayClock.CarriedOut!=carriedSeen;carriedSeen=DayClock.CarriedOut;
            ApplyNight(world,day,carried);
            return;
        }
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
            Inspect(w,g,day);
            var means=Means(w,g,carried);
            budgets[g.id]=AmbushPlanner.Budget(means);
            Note($"AMBUSH NIGHT {g.id}: budget {budgets[g.id]} from {means}; knows {g.Known.Count()} facts ({string.Join(", ",g.Known.GroupBy(f=>f.kind).Select(k=>k.Key+" "+k.Count()))})");
            candidates.AddRange(Candidates(w,g,day,rule,means));
        }
        // Tiles another group already holds with a live encounter stay theirs.
        var holders=new Dictionary<string,string>();
        foreach(var e in AmbushLedger.Encounters)if(e.state!="Spent" && e.state!="Defeated" && e.tile!=null)holders[e.tile]=e.group;
        var accepted=AmbushPlanner.Choose(candidates,budgets,rule,Mathf.Min(tune.maxChangesPerNight,rule.changes),tune.localDanger,Reserve,holders);
        int spent=0;
        foreach(var c in accepted)
        {
            string why=Build(w,c,day);
            if(why!=""){c.accepted=false;c.reason="failed when carried out: "+why;var g=ScavengerGroups.All.First(x=>x.id==c.group);g.ClearRoles(c.note);continue;}
            spent+=c.paid;
        }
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
            c.parts.Add(("wire@"+way.id,AmbushPlanner.Wire));
            c.roles=new ScavRole[0];
            list.Add(c);
        }
        // Repairs of their own traps that were made safe.
        foreach(var t in TrapMechanism.All)
        {
            if(!t || !tiles.Contains(t.tile) || t.Live || !(t.State==TrapState.Disabled || t.State==TrapState.Triggered))continue;
            var c=new AmbushCandidate{group=g.id,kind="repair",tile=t.tile,note=$"{g.id}:repair:{t.id}",score=1.5f,site=t,evidence="their "+t.Kind+" was "+t.State};
            if(t.owner!=g.tribe.ToString())c.reason="not their trap (only a trap's own makers repair it)";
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
        var roof=anchors.Of(AnchorKind.Ceiling).FirstOrDefault(a=>tiles.Contains(a.tile));
        if(roof!=null)
        {
            var c=new AmbushCandidate{group=g.id,kind="net",tile=roof.tile,note=$"{g.id}:net:{roof.tile}",score=.5f,reason="no net mechanism in this build's trap catalogue"};
            c.parts.Add(("net@"+roof.tile,AmbushPlanner.Net));list.Add(c);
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
                if(!TrapDirector.Live)return "no trap director";
                if(!TrapDirector.Live.PlaceWire((string)c.site,g.tribe.ToString(),out var wire,out var why))return why;
                Fresh(w,wire.a,wire.b,c.note);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Wire",group=g.id,tile=c.tile,day=day,at=wire.Mid,state="Armed"});
                return "";
            }
            case "repair":
            {
                var t=(TrapMechanism)c.site;
                if(!t.Repair(g.tribe.ToString(),out var why))return why;
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Repair",group=g.id,tile=c.tile,day=day,at=t.transform.position,state=t.State.ToString(),outcome="repaired by "+g.id});
                return "";
            }
            case "alarm":
            {
                var wire=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==(string)c.site+".wire" && t.Live);
                if(!wire)return "no live line to hang the bell on";
                AlarmBell.Hang(wire,g,c.note);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="AlarmLine",group=g.id,tile=c.tile,day=day,at=wire.Mid,state="Armed"});
                return "";
            }
            case "darkcorridor":
            {
                var p=(Post)c.site;
                var hider=c.crew.FirstOrDefault(m=>m.role==ScavRole.Hider);
                if(hider==null)return "no hider";
                if(!Unwatched(p.at))return "a player is too near to prepare unseen";
                if(w.LitIn(p.room)==0)return "no lit fire to put out";
                var b=hider.brain;
                if(!b || b.Life.IsDead)
                {
                    if(!hider.den || ScavengerGroups.Unspawned(hider.den)<=0)return "no body for the hider";
                    b=hider.den.SendTo(p.at,Quaternion.LookRotation(Vector3.ProjectOnPlane(p.facing,Vector3.up).normalized));
                    if(!b)return "spawn failed";
                    hider.brain=b;
                }
                var put=w.Extinguish(p.room,2,g.id);
                if(put.Count==0)return "no lit fire to put out";
                var post=AmbushPost.Hold(b,ScavRole.Hider,c.note,p.at,p.facing);post.reach=3f;
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="DarkCorridor",group=g.id,tile=c.tile,day=day,at=p.at,state="Waiting",outcome=$"{put.Count} fires put out"});
                var rec=AmbushLedger.Find(c.note);rec.members.Add(hider.id+" Hider");
                post.Woke+=(x,why)=>{var e=AmbushLedger.Find(c.note);if(e!=null){e.state="Sprung";e.outcome+="; woke: "+why;AmbushLedger.Changed();}};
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
                var holder=new GameObject("Barricade "+c.note).transform;holder.SetParent(w.transform,true);
                for(int k=0;k<n;k++)
                {
                    var at=door+inward*.9f+side*((k-(n-1)*.5f)*1.05f);
                    if(!TrapAnchors.Support(at+Vector3.up*.5f,out float y,1,1))continue;
                    Instantiate(prefab,new Vector3(at.x,y,at.z),Quaternion.LookRotation(inward),holder).name="Crate (barricade)";
                }
                bar.used=c.note;
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note,kind="Barricade",group=g.id,tile=c.tile,day=day,at=door,state="Standing"});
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
                int to=(int)c.site;
                var den=w.Rooms[to].position;int moved=0;
                foreach(var m in g.Alive.Where(x=>x.role==ScavRole.None || x.role==ScavRole.Retreat))
                {
                    if(m.brain)
                    {
                        var from=m.brain.transform.position;
                        if(!Unwatched(from) || !Unwatched(den))continue;
                        if(!MonsterBrain.Fits(m.brain.data,den+Random.insideUnitSphere.normalized*1.5f,out var spot))continue;
                        m.brain.transform.position=spot;
                        if(m.brain.Resettle(spot)){moved++;AmbushSigns.Tracks(w.transform,from,from+(w.Rooms[to].position-from).normalized*3,c.note.GetHashCode()+moved);}
                    }
                    else if(m.den)
                    {
                        var from=m.den.transform.position;
                        m.den.transform.position=den;m.room=to;moved++;
                        AmbushSigns.Tracks(w.transform,from,from+(den-from).normalized*3,c.note.GetHashCode()+moved);
                    }
                }
                if(moved==0)return "nobody free to move unseen";
                g.dens.Clear();g.dens.Add(to);
                AmbushLedger.Add(new AmbushLedger.Encounter{id=c.note+":"+day,kind="Relocation",group=g.id,tile=c.tile,day=day,at=den,state="Moved",outcome=$"{moved} moved"});
                return "";
            }
        }
        return "no builder for "+c.kind;
    }
    static int First(IEnumerable<int> rooms){foreach(int r in rooms)return r;return -1;}
    // Fresh evidence of a new line: scuffs along it and fibres at the pegs.
    static void Fresh(KistaWorld w,Vector3 a,Vector3 b,string note)
    {
        var mid=(a+b)*.5f;var along=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;var n=Vector3.Cross(Vector3.up,along);
        AmbushSigns.Tracks(w.transform,mid+n*1.2f+Vector3.down*.2f,mid-n*1.4f+Vector3.down*.2f,note.GetHashCode());
        AmbushSigns.Fibres(w.transform,new Vector3(a.x,mid.y-.2f,a.z),note.GetHashCode()+1);
    }
}
