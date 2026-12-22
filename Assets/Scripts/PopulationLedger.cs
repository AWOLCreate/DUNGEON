using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

// Sections 49 and 50: who lives in the dungeon, how closely each is simulated, and the reinforcement experiment.
//
// Records. Every creature that has ever been in the scene has one ActorRecord (identity, kind, group, home and current room,
// health, intent, tier, what killed it, the player damage it took, whether it was harvested). A den that has not sent its
// creatures yet is their abstract record (HuntSpawner.Pending). Records are never the source of a second actor: a creature is
// made once by its den and the record only describes it, so nothing is duplicated, healed or moved by a change of tier.
//
// Regions. A region is a depth band of the Kista plan. Its initial population is what its dens were given when their rooms
// were built; night arrivals and reinforcements are additions on the same books.
//
// API for dungeon-ambushes (sections 44-48):
//   PopulationLedger.Actors / Survivors(tribe) / Groups() / GroupAlive(group) / Group(brain)   surviving-actor records
//   PopulationLedger.NightId(world)            stable id of the night that has just passed ("<expedition>:<day>")
//   PopulationLedger.Night(world)              the once-per-night update; false when that night was already applied
//   PopulationLedger.NightApplied              event with the NightReport (survivors, casualties, groups) for that night
//   PopulationLedger.Applied(id)               whether a night id has been applied
//   PopulationLedger.Reserve(brain, by) / Release(brain, by) / ReservedBy(brain)   one squad per actor
//   PopulationLedger.Initial / Living / Pending / Dead / Region(band) / Summary()
public sealed class ActorRecord
{
    public int id;
    public string name="";
    public Tribe tribe;
    // The den it came from (0: none, e.g. a night prowler) and that den's name.
    public int group;
    public string groupName="";
    public int band,homeRoom=-1,room=-1;
    public Vector3 position,den;
    public int health,maxHealth;
    public HuntState intent;
    public SimTier tier;
    public bool dead,harvested,addition,unique;
    public float bornAt,diedAt=-1;
    public string killedBy="";
    public bool killedByCreature;
    // What ended it: "player", "creature", "trap:<kind>" or "other" (a fall, fire nobody lit), with the room it fell in.
    public string cause="",diedIn="";
    // Section 37, copied from the body's HarvestRight so it outlives the body.
    public int playerDamage,life=1;
    public string reservedBy="";
    public MonsterBrain actor;
    public bool Alive=>!dead;
}

public sealed class GroupRecord
{
    public int id;
    public string name="";
    public Tribe tribe;
    public int room=-1,band,living,dead,pending;
    public readonly List<ActorRecord> members=new();
    public bool Alive=>living+pending>0;
}

public sealed class RegionRecord
{
    public int band;
    // Creatures the region's own dens were given, creatures alive in it now, creatures its dens have yet to send.
    public int initial,living,pending,dead;
    // Added on top since the expedition began: by night and by day (today only).
    public int nightAdded,dayAdded;
    public float lastDeath=float.NegativeInfinity,lastReinforce=float.NegativeInfinity;
    public string lastVerdict="";
}

public struct NightReport
{
    public string id;
    public int day,survivors,pending,dead,killedByPlayers,killedByCreatures,groupsAlive,groupsGone,revalidated,stranded;
}

public sealed class PopulationLedger : MonoBehaviour
{
    public static PopulationLedger Live {get;private set;}
    // Trials run the clock themselves to cover minutes in seconds.
    public static Func<float> Clock=()=>Time.time;
    // Trials may pin every creature to one tier.
    public static SimTier? Force;
    public static event Action<NightReport> NightApplied;
    public static event Action<HuntSpawner,RegionRecord> Reinforced;
    static readonly List<ActorRecord> actors=new();
    static readonly Dictionary<MonsterBrain,ActorRecord> byBrain=new();
    static readonly Dictionary<int,RegionRecord> regions=new();
    static readonly HashSet<string> nights=new();
    static readonly List<Vector3> party=new();
    static readonly List<HuntSpawner> dens=new();
    static readonly List<string> verdicts=new();
    static int nextId=1,cursor,feudDeaths,otherDeaths,baselineDay;
    static float nextCensus,nextDens,nextEvaluate=-1,nextFeud;
    static KistaWorld watched;
    static string expedition="";
    public static IReadOnlyList<ActorRecord> Actors=>actors;
    public static IReadOnlyList<string> Verdicts=>verdicts;
    public static int Initial {get;private set;}
    public static int Living {get;private set;}
    public static int Pending {get;private set;}
    public static int Dead {get;private set;}
    public static int FeudDeaths=>feudDeaths;
    // Creatures lost today to the ruins themselves (traps, falls) with no player's hand in it. They spend the same daily budget
    // as deaths to other creatures: once it is gone nothing starts a feud and nothing sets out on the road until the night.
    public static int OtherDeaths=>otherDeaths;
    public static int Reinforcements {get;private set;}
    public static int Evaluations {get;private set;}
    public static int TierChanges {get;private set;}
    public static NightReport LastNight {get;private set;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Population ledger");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<PopulationLedger>();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh(){Forget();nights.Clear();Clock=()=>Time.time;Force=null;Health.Lost-=OnLost;Health.Lost+=OnLost;Carvable.CarvedOne-=OnCarved;Carvable.CarvedOne+=OnCarved;}
    // The initial figure, fixed den by den the first time each is seen (and creature by creature for one whose den is not
    // listed). It only grows, when the plan grows: a den that is later destroyed, or a census taken at another moment, cannot change it.
    static readonly Dictionary<int,int> baseline=new();
    static readonly HashSet<int> counted=new(),orphans=new();
    public static int BaselineDens=>counted.Count;
    static void Forget()
    {
        actors.Clear();byBrain.Clear();regions.Clear();dens.Clear();verdicts.Clear();baseline.Clear();counted.Clear();orphans.Clear();
        nextId=1;cursor=0;feudDeaths=0;otherDeaths=0;nextCensus=nextDens=0;nextEvaluate=-1;nextFeud=0;baselineDay=0;
        Initial=Living=Pending=Dead=Reinforcements=Evaluations=0;
    }
    void OnEnable(){if(!Live)Live=this;}

    // ---- Conflict budget (section 36) -------------------------------------------------------------------------------
    // Deaths to other creatures allowed today: a share of the initial population, never fewer than the floor.
    // Where there is no dungeon population to protect (a test floor) there is no budget.
    public static bool Budgeted=>Initial>0 && KistaWorld.Live;
    public static int CasualtyCap{get{var c=EcologyTuning.Live.conflict;return !Budgeted?int.MaxValue:Mathf.Max(c.casualtyFloor,Mathf.FloorToInt(Initial*c.casualtyShare));}}
    public static bool CasualtiesLeft=>feudDeaths+otherDeaths<CasualtyCap;
    // Encounter frequency: one new fight at a time across the dungeon.
    public static bool FeudBegins()
    {
        if(!Budgeted)return true;
        if(Time.time<nextFeud)return false;
        nextFeud=Time.time+EcologyTuning.Live.conflict.spacing;
        return true;
    }
    static void OnLost(Health body,int amount,Transform dealer)
    {
        if(!body || !body.TryGetComponent<MonsterBrain>(out var brain))return;
        brain.fullUntil=Time.time+EcologyTuning.Live.tiers.linger;
        if(body.CurrentHealth>0)return;
        var rec=Record(brain);
        if(rec==null || rec.dead)return;
        Note(rec);
        rec.dead=true;rec.diedAt=Clock();
        rec.killedBy=dealer?dealer.name:"environment";
        rec.killedByCreature=dealer && dealer.GetComponentInParent<MonsterBrain>() && !KillCredit.Owner(dealer);
        string trap=TrapDamage.Current;
        if(trap!=null){string kind="";foreach(var t in TrapMechanism.All)if(t.id==trap){kind=t.Kind;break;}rec.cause="trap:"+(kind!=""?kind:trap);rec.killedBy=trap;}
        else rec.cause=rec.killedByCreature?"creature":KillCredit.Owner(dealer)?"player":"other";
        // Nobody's blow, and a trap had already had it (the fall, the bleeding, the fire it left): the trap's, after the fact.
        if(rec.cause=="other" && !dealer && TrapDamage.Last(body,out var caught)){rec.cause="trap:"+caught.kind+" (after)";rec.killedBy=caught.trapId;}
        int room=RoomGraph.RoomOf(brain.transform.position);
        rec.diedIn=(brain.Migrating?"on the road near ":"")+(KistaWorld.Live && KistaWorld.Live.plan!=null && room>=0 && room<KistaWorld.Live.plan.rooms.Count?KistaWorld.Live.plan.rooms[room].id:"-")+" as "+brain.State;
        if(rec.killedByCreature)feudDeaths++;
        // Only what a trap did: a death with no author at all (a script, a fall in a trial) is nobody's budget.
        if(!rec.killedByCreature && rec.playerDamage==0 && rec.cause.StartsWith("trap:"))otherDeaths++;
        if(regions.TryGetValue(rec.band,out var region))region.lastDeath=rec.diedAt;
        if(!rec.unique)MonsterBrain.Vacated(room);
        // Section 37.13: who earned this body is on the save from the moment it falls.
        CreatureSave.Store(KistaWorld.Live);
    }
    static void OnCarved(Carvable body,MonsterDefinition def,List<LootItemData> got)
    {
        if(body && body.TryGetComponent<MonsterBrain>(out var brain) && byBrain.TryGetValue(brain,out var rec)){rec.harvested=true;CreatureSave.Store(KistaWorld.Live);}
    }

    // ---- Records ----------------------------------------------------------------------------------------------------
    public static ActorRecord Record(MonsterBrain brain)
    {
        if(!brain || !brain.data)return null;
        if(byBrain.TryGetValue(brain,out var rec))return rec;
        var den=brain.transform.parent?brain.transform.parent.GetComponent<HuntSpawner>():null;
        rec=new ActorRecord{id=nextId++,name=brain.name,tribe=brain.data.tribe,actor=brain,group=den?den.GetInstanceID():0,groupName=den?den.name:"",
            addition=den?den.addition:true,bornAt=Clock(),den=brain.transform.position,
            unique=brain.data.tribe is Tribe.Colossus or Tribe.SeaBishop || brain.data.tribe==Tribe.Mimic || !brain.data.executable && brain.data.hp>=500};
        rec.homeRoom=rec.room=RoomGraph.RoomOf(brain.transform.position);rec.band=RoomGraph.Band(rec.homeRoom);
        actors.Add(rec);byBrain[brain]=rec;
        Note(rec);
        return rec;
    }
    static void Note(ActorRecord rec)
    {
        var b=rec.actor;
        if(!b || !b.Life)return;
        rec.position=b.transform.position;rec.den=b.Origin;
        rec.health=b.Life.CurrentHealth;rec.maxHealth=b.Life.maxHealth;
        rec.intent=b.State;rec.tier=b.Tier;
        var right=KillCredit.Of(b.Life);
        if(right){rec.playerDamage=right.playerDamage;rec.life=right.life;}
    }
    public static IEnumerable<ActorRecord> Survivors(Tribe? tribe=null)
    {
        foreach(var a in actors)if(a.Alive && (tribe==null || a.tribe==tribe))yield return a;
    }
    public static ActorRecord Of(MonsterBrain brain)=>brain && byBrain.TryGetValue(brain,out var rec)?rec:null;
    // Dens and what is left of each: the groups a night's preparation may be planned for.
    public static List<GroupRecord> Groups()
    {
        Census(true);
        var map=new Dictionary<int,GroupRecord>();var list=new List<GroupRecord>();
        GroupRecord Get(int id,string name,Tribe tribe,int room)
        {
            if(map.TryGetValue(id,out var g))return g;
            g=new GroupRecord{id=id,name=name,tribe=tribe,room=room,band=RoomGraph.Band(room)};
            map[id]=g;list.Add(g);return g;
        }
        foreach(var den in dens)
            if(den && den.monster)Get(den.GetInstanceID(),den.name,den.monster.tribe,RoomGraph.RoomOf(den.transform.position)).pending=den.Pending;
        foreach(var a in actors)
        {
            var g=Get(a.group,a.groupName,a.tribe,a.homeRoom);
            g.members.Add(a);
            if(a.dead)g.dead++;else{g.living++;g.room=a.room;}
        }
        return list;
    }
    public static bool GroupAlive(int group)
    {
        foreach(var a in actors)if(a.group==group && a.Alive)return true;
        foreach(var den in dens)if(den && den.GetInstanceID()==group && den.Pending>0)return true;
        return false;
    }
    // Reservations: one squad (an ambush, an event) per actor.
    public static bool Reserve(MonsterBrain brain,string by)
    {
        var rec=Record(brain);
        if(rec==null || rec.dead || rec.reservedBy.Length>0 && rec.reservedBy!=by)return false;
        rec.reservedBy=by;return true;
    }
    public static void Release(MonsterBrain brain,string by){var rec=Of(brain);if(rec!=null && rec.reservedBy==by)rec.reservedBy="";}
    public static string ReservedBy(MonsterBrain brain)=>Of(brain)?.reservedBy??"";
    public static RegionRecord Region(int band)
    {
        if(!regions.TryGetValue(band,out var r)){r=new RegionRecord{band=band};regions[band]=r;}
        return r;
    }
    public static IEnumerable<RegionRecord> Regions=>regions.Values;

    // Counts everything again. Cheap enough at twice a second; the lists are reused.
    public static void Census(bool now=false)
    {
        float t=Time.time;
        if(!now && t<nextCensus)return;
        nextCensus=t+.5f;
        var world=KistaWorld.Live;
        if(world!=watched || world && world.plan!=null && world.plan.expedition!=expedition)
        {
            Forget();watched=world;expedition=world && world.plan!=null?world.plan.expedition:"";
            baselineDay=world && world.plan!=null?world.plan.day:0;
        }
        party.Clear();
        foreach(var p in LivingPlayers.Bodies)
            if(p.TryGetComponent<Health>(out var h) && !h.IsDead)party.Add(p.transform.position);
        if(now || t>=nextDens)
        {
            nextDens=t+2;
            dens.Clear();
            foreach(var den in FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))dens.Add(den);
        }
        foreach(var brain in MonsterBrain.Living)Record(brain);
        foreach(var r in regions.Values)r.initial=r.living=r.pending=r.dead=0;
        int initial=0,living=0,pending=0,dead=0;
        foreach(var den in dens)
        {
            if(!den || !den.monster)continue;
            int denBand=RoomGraph.Band(RoomGraph.RoomOf(den.transform.position));
            var region=Region(denBand);
            if(!den.addition && counted.Add(den.GetInstanceID()))baseline[denBand]=(baseline.TryGetValue(denBand,out int had)?had:0)+den.count;
            region.pending+=den.Pending;pending+=den.Pending;
        }
        foreach(var a in actors)
        {
            if(!a.dead && (!a.actor || a.actor.Life && a.actor.Life.IsDead))
            {
                // Gone without a blow we saw (cleared away by its owner at dawn, a scene change): it is no longer counted alive.
                a.dead=true;if(a.diedAt<0)a.diedAt=Clock();
                if(a.killedBy.Length==0)a.killedBy=a.actor?"unknown":"removed";
            }
            if(a.actor && !a.dead){Note(a);a.room=RoomGraph.RoomOf(a.position);}
            // A den's own creature stays on its home region's books; anything without a den belongs where it is.
            var region=Region(a.group!=0?a.band:RoomGraph.Band(a.room));
            if(a.unique)continue;
            if(a.dead){region.dead++;dead++;}
            else{region.living++;living++;}
            // A den that is gone (carved away with its parent, or never listed) still counts its creatures as initial.
            if(a.group==0 || a.addition)continue;
            if(counted.Contains(a.group) || !orphans.Add(a.id))continue;
            baseline[a.band]=(baseline.TryGetValue(a.band,out int lone)?lone:0)+1;
        }
        foreach(var kv in baseline){Region(kv.Key).initial=kv.Value;initial+=kv.Value;}
        Initial=initial;Living=living;Pending=pending;Dead=dead;
    }
    // The day's target for a region or for everything: the initial figure times the night's share.
    public static int Target(int initial,int day)=>Mathf.FloorToInt(initial*EcologyTuning.Live.replenish.Target(day)+.001f);
    static int Day(KistaWorld world)=>world && world.plan!=null?Mathf.Max(1,world.plan.day):1;
    // How many more creatures the night may add before the population passes the night's target.
    public static int NightRoom(KistaWorld world)
    {
        Census(true);
        if(Initial<=0)return int.MaxValue;
        return Mathf.Max(0,Target(Initial,Day(world))-(Living+Pending));
    }

    // ---- The night (sections 47 and 49) -------------------------------------------------------------------------------
    public static string NightId(KistaWorld world)=>world && world.plan!=null?world.plan.expedition+":"+world.plan.day:"";
    public static bool Applied(string id)=>nights.Contains(id);
    // Section 47: applied night ids are saved with the ambush ledger and given back after a reload, so a reload never
    // advances the same night again.
    public static IEnumerable<string> AppliedNights=>nights;
    public static void Remember(string id){if(!string.IsNullOrEmpty(id))nights.Add(id);}
    // The once-per-night population update. Safe to call again: the same night is never applied twice.
    public static bool Night(KistaWorld world)
    {
        string id=NightId(world);
        if(id.Length==0 || !nights.Add(id))return false;
        Census(true);
        var report=new NightReport{id=id,day=Day(world),survivors=Living,pending=Pending,dead=Dead};
        foreach(var a in actors)
        {
            if(a.dead){if(a.killedByCreature)report.killedByCreatures++;else if(a.playerDamage>0)report.killedByPlayers++;continue;}
            // Section 35: routes are checked again after the plan has grown. A den the mesh no longer reaches is given up
            // for the place the creature stands; nothing is moved.
            if(!a.actor)continue;
            report.revalidated++;
            var b=a.actor;
            if(NavMesh.SamplePosition(b.transform.position,out var from,2,NavMesh.AllAreas) && NavMesh.SamplePosition(b.Origin,out var to,2,NavMesh.AllAreas))
            {
                var way=new NavMeshPath();
                if(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,way) && way.status==NavMeshPathStatus.PathComplete)continue;
            }
            report.stranded++;
            b.Strand();
        }
        foreach(var g in Groups()){if(g.Alive)report.groupsAlive++;else report.groupsGone++;}
        // A new day: the day's allowances start again. What the night added stays on the books.
        feudDeaths=0;otherDeaths=0;
        foreach(var r in regions.Values)r.dayAdded=0;
        LastNight=report;
        Debug.Log($"Population night {id}: {report.survivors} alive, {report.pending} in dens, {report.dead} dead ({report.killedByPlayers} to players, {report.killedByCreatures} to creatures), groups {report.groupsAlive} alive / {report.groupsGone} gone, routes checked {report.revalidated}, stranded {report.stranded}");
        NightApplied?.Invoke(report);
        CreatureSave.Store(world);
        return true;
    }

    // ---- Tiers (section 49) -------------------------------------------------------------------------------------------
    public static float NearestPlayer(Vector3 at)
    {
        float best=float.MaxValue;
        foreach(var p in party){float d=(p-at).sqrMagnitude;if(d<best)best=d;}
        return best==float.MaxValue?float.MaxValue:Mathf.Sqrt(best);
    }
    static SimTier TierFor(MonsterBrain b)
    {
        if(Force.HasValue)return Force.Value;
        var t=EcologyTuning.Live.tiers;
        // An encounter, a blow, a trail, something carried: full, whatever the distance.
        if(b.Target || b.Committed || b.Tracking || b.Carrying || Time.time<b.fullUntil)return SimTier.Full;
        float d=NearestPlayer(b.transform.position);
        // Moving down a tier takes a little more distance than moving up, so nothing flickers at an edge.
        float ease=t.hysteresis;
        if(d<t.full+(b.Tier>SimTier.Full?0:ease))return SimTier.Full;
        if(d<t.reduced+(b.Tier>SimTier.Reduced?0:ease))return SimTier.Reduced;
        return SimTier.Simple;
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        Census();
        var living=MonsterBrain.Living;
        int n=Mathf.Min(living.Count,EcologyTuning.Live.tiers.perFrame);
        for(int i=0;i<n;i++)
        {
            if(cursor>=living.Count)cursor=0;
            var b=living[cursor++];
            if(!b || b.Life==null || b.Life.IsDead)continue;
            var want=TierFor(b);
            if(want!=b.Tier){b.Tier=want;TierChanges++;}
        }
        var world=KistaWorld.Live;
        if(!world || world.plan==null)return;
        float clock=Clock();
        var rules=EcologyTuning.Live.replenish;
        if(nextEvaluate<0)nextEvaluate=clock+rules.evaluateEvery;
        if(clock<nextEvaluate)return;
        nextEvaluate=clock+rules.evaluateEvery;
        Evaluate(world);
    }

    // ---- Replenishment experiment (section 50) --------------------------------------------------------------------
    // One evaluation of every region. With the experiment off it only measures. Returns how many groups were sent.
    public static int Evaluate(KistaWorld world)
    {
        Census(true);
        Evaluations++;
        var rules=EcologyTuning.Live.replenish;
        int sent=0,day=Day(world);float clock=Clock();
        foreach(var region in regions.Values)
        {
            if(region.initial<=0){region.lastVerdict="no initial population";continue;}
            // Section 51D: every den site destroyed in the region takes its share off what the region is filled back up to.
            int target=Mathf.FloorToInt(Target(region.initial,day)*DenSite.Share(region.band)+.001f),have=region.living+region.pending;
            if(!rules.enabled){region.lastVerdict="experiment off";continue;}
            int cap=Mathf.FloorToInt(target*rules.livingCap+.001f);
            int budget=Mathf.CeilToInt(region.initial*rules.dayBudget)-region.dayAdded;
            int size=Mathf.Min(Mathf.Min(rules.groupMax,cap-have),Mathf.Min(budget,target-have));
            string verdict=have>=target?"at target":budget<=0?"day budget spent":clock-region.lastReinforce<rules.regionCooldown?"cooling down":
                clock-region.lastDeath<rules.clearedProtection?"recently cleared":size<rules.groupMin?"no room under the cap":"";
            if(verdict.Length==0 && !Send(world,region,size,out verdict))verdict="rejected: "+verdict;
            else if(verdict.Length==0){sent++;verdict=$"sent {size}";}
            region.lastVerdict=verdict;
            verdicts.Add($"{clock:0}s band {region.band}: {have}/{target} (initial {region.initial}) {verdict}");
            if(verdicts.Count>200)verdicts.RemoveAt(0);
        }
        return sent;
    }
    // A way in: the frontier, a room a stair leads down from, a crypt or a den.
    public static bool Entrance(KistaPlan plan,int room)
    {
        if(room==plan.last)return true;
        var r=plan.rooms[room];
        // Section 51D: a crypt or a nest that has been destroyed lets nothing more in.
        if(DenSite.Ruined(room))return false;
        if(r.theme=="Ossuary" || r.theme=="Den")return true;
        foreach(var w in plan.ways)
            if((w.a==room || w.b==room) && w.steps!=null && w.steps.Length>1 && Mathf.Abs(w.steps[0].y-w.steps[^1].y)>.5f)return true;
        return false;
    }
    // Section 50.16/50.17: why nothing may arrive at this room now, or "" when it may. One reason at a time, nearest first:
    // a player near (whichever way they face, moving or not), a safe area, a player's line of sight, a fight or a hunt in
    // the room, no clear floor (inside geometry), no complete walk from there to the gate.
    public static string Refusal(KistaWorld world,int i,out MonsterDefinition kind,out Vector3 spot)
    {
        var rules=EcologyTuning.Live.replenish;var plan=world.plan;var rooms=world.Rooms;var residents=world.biomeResidents;
        kind=null;spot=default;
        if(residents==null || residents.Length==0)return "no ordinary residents";
        var r=plan.rooms[i];var at=rooms[i].position;
        if(NearestPlayer(at)<rules.playerDistance)return "a player within "+rules.playerDistance+" m of every entrance";
        var zone=FindAnyObjectByType<CaravanZone>();
        if(zone && (at-zone.transform.position).sqrMagnitude<NightProwlers.CaravanClear*NightProwlers.CaravanClear)return "entrance by the caravan";
        // In sight of nobody: a clear line from any player's eyes rules the place out however far it is.
        foreach(var p in party)
            if(!Physics.Linecast(p+Vector3.up*1.6f,at+Vector3.up*1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return "entrance in a player's sight";
        // Not onto a fight, and not into a room something is being hunted through.
        foreach(var a in actors)
            if(a.Alive && a.actor && a.room==i && (a.actor.Target || a.actor.Committed || a.actor.Tracking))return "an encounter at the entrance";
        int rank=Mathf.Min(residents.Length-1,r.depth>.68f?2:i<3?0:1);
        if(rank==2 && NoviceGrace.Ramping)rank=1;
        while(rank>0 && !RoomGraph.Suits(residents[rank],i))rank--;
        kind=residents[rank];
        if(!HuntSpawner.Space(at,kind.radius,kind.height,out spot))return "no clear floor at the entrance";
        // The whole way from the entrance to the gate has to be walkable: nothing is sent into a sealed pocket.
        return Walkable(spot,rooms[0].position)?"":"no walkable way from the entrance";
    }
    public static int PathsChecked {get;private set;}
    public static int PathsRefused {get;private set;}
    public static bool Walkable(Vector3 from,Vector3 to)
    {
        PathsChecked++;
        var way=new NavMeshPath();
        bool ok=NavMesh.SamplePosition(from,out var a0,2,NavMesh.AllAreas) && NavMesh.SamplePosition(to,out var b0,3,NavMesh.AllAreas) &&
            NavMesh.CalculatePath(a0.position,b0.position,NavMesh.AllAreas,way) && way.status==NavMeshPathStatus.PathComplete;
        if(!ok)PathsRefused++;
        return ok;
    }
    static bool Send(KistaWorld world,RegionRecord region,int size,out string why)
    {
        var rules=EcologyTuning.Live.replenish;var plan=world.plan;var rooms=world.Rooms;var residents=world.biomeResidents;
        why="no ordinary residents";
        if(residents==null || residents.Length==0)return false;
        why="no valid entrance in the region";
        int tried=0;
        for(int i=plan.rooms.Count-1;i>0;i--)
        {
            var r=plan.rooms[i];
            if(r.band!=region.band || !RoomGraph.Suits(residents[0],i) || !Entrance(plan,i))continue;
            tried++;
            why=Refusal(world,i,out var kind,out var spot);
            if(why.Length>0)continue;
            var den=HuntSpawner.Place(kind.tribe,spot,world.transform);
            // Ordinary creatures only: never a leader, a boss or anything unique.
            den.monster=CreatureVariants.Pick(kind,r.depth,plan.day,CreatureVariants.Stream(plan.seed,plan.day,i+9000+Reinforcements),DungeonDarkness.IsDark(plan,i),true,out _);
            den.leader=null;den.count=size;den.maximum=size;den.delay=.4f;den.triggerDistance=0;den.addition=true;
            den.name=r.id+" Reinforcement "+(Reinforcements+1);
            region.dayAdded+=size;region.lastReinforce=Clock();
            Reinforcements++;
            dens.Add(den);
            Reinforced?.Invoke(den,region);
            Debug.Log($"Replenishment: {size} {kind.name} at {r.id} ({r.theme}), band {region.band}, {NearestPlayer(spot):0} m from the nearest player");
            why="";
            return true;
        }
        if(tried==0)why="no valid entrance in the region";
        return false;
    }
    // ---- Section 37.13: a saved expedition taken up again ------------------------------------------------------------
    public static void RestoreCounters(int feud,int other,IEnumerable<string> applied){feudDeaths=feud;otherDeaths=other;if(applied!=null)foreach(var n in applied)Remember(n);}
    // The record of a creature as it was saved: laid over the fresh record of its body, or kept alone when the body is gone
    // (carved and cleared away). Who hurt it, who killed it and whether it was harvested come back exactly.
    public static ActorRecord Restore(ActorRecord saved,MonsterBrain body)
    {
        ActorRecord rec;
        if(body){rec=Record(body);if(rec==null)return null;}
        else{rec=new ActorRecord{id=nextId++,name=saved.name,tribe=saved.tribe,position=saved.position,health=saved.health,maxHealth=saved.maxHealth};actors.Add(rec);}
        rec.group=saved.group;rec.groupName=saved.groupName;rec.band=saved.band;rec.homeRoom=saved.homeRoom;rec.room=saved.room;rec.den=saved.den;
        rec.addition=saved.addition;rec.unique=saved.unique;rec.dead=saved.dead;rec.harvested=saved.harvested;
        rec.killedBy=saved.killedBy;rec.killedByCreature=saved.killedByCreature;rec.cause=saved.cause;rec.diedIn=saved.diedIn;
        rec.playerDamage=saved.playerDamage;rec.life=saved.life;rec.diedAt=saved.dead?Clock():-1;
        return rec;
    }
    // The kinds a region may be reinforced with: the biome's ordinary residents.
    public static IEnumerable<Tribe> Ordinary(KistaWorld world){if(world && world.biomeResidents!=null)foreach(var r in world.biomeResidents)if(r)yield return r.tribe;}
    public static string Summary()
    {
        Census(true);
        var s=new StringBuilder();
        s.Append($"population initial {Initial}, living {Living}, in dens {Pending}, dead {Dead}, to creatures and the ruins today {feudDeaths}+{otherDeaths}/{(CasualtyCap==int.MaxValue?"-":CasualtyCap.ToString())}, reinforcements {Reinforcements}");
        foreach(var r in regions.Values)s.Append($" | band {r.band}: {r.living}+{r.pending}/{r.initial} dead {r.dead} added {r.dayAdded}");
        return s.ToString();
    }
}
