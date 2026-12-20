using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// EcologyCheck, pass 3 (DungeonScene):
//   -executeMethod EcologyCheck.Spawn      section 49.1: room size, passages, party size and the band budget each change the population
//   -executeMethod EcologyCheck.TrapRoute  a roamer that knows a trap refuses the route past it; one that does not, does not
public static partial class EcologyCheck
{
    static IEnumerator<object> SpawnRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        int kinds=world.ResidentKinds;
        var original=EcologyTuning.Live;
        EcologyTuning Fresh(Action<SpawnRules> change){var t=Object.Instantiate(original);change?.Invoke(t.spawn);EcologyTuning.Swap(t);return t;}
        string Show(DenRules.Tally t)=>$"{t.dens} dens, {t.creatures} creatures ({t.heaviest} of the heaviest kind, {t.passages} in passages), threat {t.threat:0.#} [{t.bands}]";
        // What stands in the dungeon, against what the rules say for it.
        var dens=Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(d=>d.name.Contains("Watch") && !d.addition).ToList();
        int builtDens=dens.Count,builtCreatures=dens.Sum(d=>d.count),builtPassage=dens.Count(d=>d.name.Contains("(passage)"));
        var areas=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure).Select(i=>plan.rooms[i].width*plan.rooms[i].length).OrderBy(a=>a).ToList();
        var lengths=plan.ways.Where(w=>w.steps!=null && w.steps.Length>1).Select(DenRules.Length).OrderBy(l=>l).ToList();
        Data($"SPAWN seed {plan.seed} day {plan.day}: {plan.rooms.Count} rooms (floor areas {areas.First():0} to {areas.Last():0} m2, median {areas[areas.Count/2]:0}), {plan.ways.Count} passages ({lengths.First():0} to {lengths.Last():0} m), {kinds} kinds, party {DenRules.Party}, novice grace {NoviceGrace.Active}");
        foreach(var line in DenRules.Log)Data("SPAWN built "+line);
        var now=DenRules.Forecast(plan,kinds);
        Fresh(s=>s.enabled=false);
        var before=DenRules.Forecast(plan,kinds);
        Data($"SPAWN as built: {builtDens} dens, {builtCreatures} creatures ({builtPassage} in passages); forecast under the rules: {Show(now)}; with the rules off (the dungeon before them): {Show(before)}");
        Ok(builtDens==now.dens && builtCreatures==now.creatures && builtPassage==now.passages,$"the dungeon as built is what the rules say for it ({builtDens} dens and {builtCreatures} creatures built, {now.dens} and {now.creatures} forecast)");
        Ok(Mathf.Abs(now.creatures-before.creatures)<=Mathf.Max(2,Mathf.CeilToInt(before.creatures*.2f)) && now.heaviest>=before.heaviest-1,
            $"solo, on the default numbers, the population stays close to what it was: {before.creatures} creatures before the rules, {now.creatures} with them ({before.heaviest} and {now.heaviest} of the heaviest kind)");
        // ---- Room size.
        Fresh(s=>{s.passageChance=0;s.greatHall=float.MaxValue;s.closeChamber=0;s.budgetPerRoom=1000;});
        var flat=DenRules.Forecast(plan,kinds);
        float median=areas[areas.Count/2];
        Fresh(s=>{s.passageChance=0;s.greatHall=median;s.closeChamber=0;s.budgetPerRoom=1000;});
        var halls=DenRules.Forecast(plan,kinds);
        int atLeast=areas.Count(a=>a>=median);
        Fresh(s=>{s.passageChance=0;s.greatHall=float.MaxValue;s.closeChamber=float.MaxValue;s.budgetPerRoom=1000;});
        bool anyHeavy=flat.heaviest>0;
        var closets=DenRules.Forecast(plan,kinds);
        Data($"SPAWN room size: no size rule {Show(flat)}; every room of {median:0} m2 or more a great hall {Show(halls)}; every room a close chamber {Show(closets)}");
        Ok(halls.creatures>flat.creatures && halls.dens==flat.dens && closets.heaviest==0 && closets.dens==flat.dens && (flat.heaviest==0 || closets.threat<flat.threat) && anyHeavy,
            $"room size: counting rooms of {median:0} m2 and over as great halls adds a creature to each such den ({flat.creatures} -> {halls.creatures}; {atLeast} rooms are that large, some left empty by grace); a close chamber never holds the heaviest kind ({flat.heaviest} -> {closets.heaviest})");
        // ---- Passages.
        Fresh(s=>{s.passageChance=0;s.budgetPerRoom=1000;});
        var none=DenRules.Forecast(plan,kinds);
        Fresh(s=>{s.passageChance=1;s.budgetPerRoom=1000;});
        var every=DenRules.Forecast(plan,kinds);
        Fresh(s=>{s.passageChance=1;s.passageLength=10000;s.budgetPerRoom=1000;});
        var tooShort=DenRules.Forecast(plan,kinds);
        int eligible=plan.ways.Count(w=>w.steps!=null && w.steps.Length>1 && !w.azure && w.a!=0 && w.b!=0 && w.a!=plan.boss && w.b!=plan.boss && !plan.rooms[w.a].azure && !plan.rooms[w.b].azure && DenRules.Length(w)>=original.spawn.passageLength);
        Data($"SPAWN passages: chance 0 {Show(none)}; chance 1 {Show(every)}; chance 1 but no passage long enough {Show(tooShort)}; passages of {original.spawn.passageLength:0} m or more away from the gate and the boss: {eligible}");
        Ok(none.passages==0 && every.passages==eligible && eligible>0 && tooShort.passages==0 && every.creatures==none.creatures+eligible,
            $"passages: a long passage is habitat of its own ({eligible} long enough here: 0 dens at chance 0, {every.passages} at chance 1, none when no passage is long enough)");
        // ---- Party size.
        Fresh(null);
        var byParty=new List<DenRules.Tally>();
        foreach(int n in new[]{1,2,3,4}){DenRules.PartyOverride=n;byParty.Add(DenRules.Forecast(plan,kinds));}
        Fresh(s=>s.budgetPerRoom=1000);
        var freeParty=new List<DenRules.Tally>();
        foreach(int n in new[]{1,2,3,4}){DenRules.PartyOverride=n;freeParty.Add(DenRules.Forecast(plan,kinds));}
        DenRules.PartyOverride=0;
        Data($"SPAWN party size, default budget: solo {Show(byParty[0])}; two {Show(byParty[1])}; three {Show(byParty[2])}; four {Show(byParty[3])}");
        Data($"SPAWN party size, budget out of the way: creatures {string.Join(" / ",freeParty.Select(t=>t.creatures))} for 1 / 2 / 3 / 4 players");
        Ok(byParty[0].creatures==now.creatures && freeParty[1].creatures>freeParty[0].creatures && freeParty[2].creatures>freeParty[1].creatures && freeParty[3].creatures>freeParty[2].creatures && freeParty.All(t=>t.dens==freeParty[0].dens),
            $"party size: solo adds nothing ({byParty[0].creatures}); each further living player adds to the dens ({string.Join(" / ",freeParty.Select(t=>t.creatures))} creatures for 1 to 4 with the budget out of the way, {string.Join(" / ",byParty.Select(t=>t.creatures))} under the default budget), never more dens");
        Ok(DenRules.Party==Mathf.Max(1,LivingPlayers.Count) && LivingPlayers.Count==1,$"the party is counted from the living players ({LivingPlayers.Count} here: solo)");
        // ---- The band's threat budget.
        Fresh(s=>{s.budgetPerRoom=1000;});
        var rich=DenRules.Forecast(plan,kinds);
        Fresh(s=>{s.budgetBase=0;s.budgetPerRoom=1.5f;});
        var poor=DenRules.Forecast(plan,kinds);
        DenRules.PartyOverride=4;
        Fresh(s=>{s.budgetPerRoom=1000;});var crowd=DenRules.Forecast(plan,kinds);
        Fresh(null);var crowdCapped=DenRules.Forecast(plan,kinds);
        DenRules.PartyOverride=0;
        Data($"SPAWN band budget: no limit {Show(rich)}; 1.5 a room {Show(poor)}; a party of four with no limit {Show(crowd)}, under the default budget {Show(crowdCapped)}");
        Ok(poor.dens-poor.passages==rich.dens-rich.passages && poor.passages<=rich.passages && poor.threat<rich.threat && poor.stepped>0 && poor.heaviest<=rich.heaviest && crowdCapped.threat<=crowd.threat && crowdCapped.dens-crowdCapped.passages==crowd.dens-crowd.passages,
            $"band budget: a band that cannot afford its dens steps them down, never removes a room's den ({rich.dens-rich.passages} room dens either way; passage dens, being extras, {rich.passages} -> {poor.passages}; threat {rich.threat:0.#} -> {poor.threat:0.#} at 1.5 a room, {poor.stepped} dens stepped down; a party of four is held to {crowdCapped.threat:0.#} of the {crowd.threat:0.#} it would otherwise bring)");
        EcologyTuning.Swap(original);
    }

    static IEnumerator<object> TrapRouteRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var original=EcologyTuning.Live;var tuning=Object.Instantiate(original);EcologyTuning.Swap(tuning);
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.Destroy(m.gameObject);
        PopulationLedger.Force=SimTier.Full;
        yield return null;
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");
        // A live trap of the ruins (nobody's) on the walk between two rooms a Hound may keep, the first room preferably a dead end.
        float berth=tuning.trapBerth;
        (TrapMechanism trap,int a,int b,float gap,int ways) pick=(null,-1,-1,0,99);
        foreach(var t in TrapMechanism.All.Where(t=>t.Live && t.owner==""))
        {
            if(!TrapPaths.Footprint(t,out var centre,out _,out var size))continue;
            float reach=berth+Mathf.Max(size.x,size.z)*.5f;
            for(int a=1;a<plan.rooms.Count;a++)
                foreach(int b in RoomGraph.Neighbours(a))
                {
                    if(b==0 || !RoomGraph.Suits(houndDef,a) || !RoomGraph.Suits(houndDef,b) || !Level(RoomGraph.Position(a)))continue;
                    if(Flat(RoomGraph.Position(a),p.transform.position)<40)continue;
                    if(Along(RoomGraph.Position(a),RoomGraph.Position(b),out var way)<0)continue;
                    float near=float.MaxValue;
                    for(int i=1;i<way.Length;i++)
                    {
                        var seg=way[i]-way[i-1];float len=seg.sqrMagnitude;
                        var at=len<.0001f?way[i]:way[i-1]+seg*Mathf.Clamp01(Vector3.Dot(centre-way[i-1],seg)/len);
                        if(Mathf.Abs(at.y-centre.y)<2.5f)near=Mathf.Min(near,Flat(at,centre));
                    }
                    int ways=RoomGraph.Neighbours(a).Count(n=>n!=0 && RoomGraph.Suits(houndDef,n));
                    if(near<reach*.6f && Flat(centre,RoomGraph.Position(a))<tuning.homeGround-3 && ways<pick.ways)pick=(t,a,b,near,ways);
                }
        }
        Data($"TRAPROUTE seed {plan.seed}: traps {string.Join(", ",TrapMechanism.All.Select(t=>$"{t.id} ({t.Kind}, {(t.Live?"live":"spent")}, owner '{t.owner}')"))}");
        Ok(pick.trap,pick.trap?$"a live trap of the ruins lies on the walk between two rooms: {pick.trap.id} ({pick.trap.Kind}) on the way {plan.rooms[pick.a].id} to {plan.rooms[pick.b].id}, {pick.gap:0.0} m from the path, {Flat(pick.trap.transform.position,RoomGraph.Position(pick.a)):0} m from {plan.rooms[pick.a].id}; that room has {pick.ways} way(s) out":"no live unowned trap lies on a walk between two rooms in this seed");
        if(!pick.trap)yield break;
        var trap=pick.trap;var goal=RoomGraph.Position(pick.b);
        TrapPaths.Footprint(trap,out var floor,out _,out var span);
        tuning.Of(Tribe.Hound).roamRooms=0;                  // nothing moves until the trial says so
        var resident=Place(world,"Hound",RoomGraph.Position(pick.a));
        yield return null;yield return null;
        foreach(var _ in Wait(1))yield return null;         // its first idle frames fix its home ground
        // ---- Knowledge, row by row.
        bool homeKnows=resident.KnowsTrap(trap),homeRefuses=!resident.RouteClear(goal);
        float keep=tuning.homeGround;tuning.homeGround=0;
        bool strangerKnows=resident.KnowsTrap(trap),strangerClear=resident.RouteClear(goal);
        Ok(homeKnows && homeRefuses && !strangerKnows && strangerClear,
            $"home ground: with {trap.id} {Flat(floor,resident.Home):0} m from its first den (home ground {keep:0} m) the Hound knows it and refuses the walk to {plan.rooms[pick.b].id} ({homeKnows}, refused {homeRefuses}); with no home ground it knows nothing and would take the walk (knows {strangerKnows}, clear {strangerClear})");
        // Its own kind's work.
        string wasOwner=trap.owner;trap.owner="Hound";
        bool ownKnows=resident.KnowsTrap(trap);
        trap.owner="Scavenger";
        bool othersKnows=resident.KnowsTrap(trap);
        trap.owner=wasOwner;
        Ok(ownKnows && !othersKnows,$"its own kind's trap is known to it wherever it lies ({ownKnows}); another kind's is not ({othersKnows})");
        // Learned the hard way: one of its kind is struck (the real damage call), and the rest know.
        int learnedBefore=MonsterBrain.TrapsLearned(Tribe.Hound);
        var victim=Place(world,"Hound",RoomGraph.Position(pick.a)+Vector3.right*2);
        yield return null;
        int hitsBefore=trap.Hits;
        int dealt=victim?TrapDamage.Deal(victim.Life,1,trap,victim.Center):0;
        bool learnedKnows=resident.KnowsTrap(trap),learnedRefuses=!resident.RouteClear(goal);
        var scav=Place(world,"Scavenger",RoomGraph.Position(pick.a)+Vector3.left*2);
        yield return null;
        bool scavKnows=scav && scav.KnowsTrap(trap);
        Ok(dealt>0 && MonsterBrain.TrapsLearned(Tribe.Hound)==learnedBefore+1 && learnedKnows && learnedRefuses && !scavKnows,
            $"learned: a Hound is struck by it ({dealt} damage through TrapDamage.Deal); every Hound now knows it and refuses the walk, home ground or not ({learnedKnows}, refused {learnedRefuses}); a Scavenger, whose kind was not struck, does not ({scavKnows})");
        if(victim)Object.Destroy(victim.gameObject);if(scav)Object.Destroy(scav.gameObject);
        Object.Destroy(resident.gameObject);
        yield return null;
        // ---- And on its feet. A resident with home ground, roaming for two minutes: it never comes to the trap.
        tuning.homeGround=keep;
        tuning.Of(Tribe.Hound).roamRooms=3;tuning.Of(Tribe.Hound).roamEvery=4;tuning.Of(Tribe.Hound).packRoam=false;
        p.gameObject.SetActive(false);
        int hits0=trap.Hits,fired0=trap.Fired;
        var wary=Place(world,"Hound",RoomGraph.Position(pick.a));
        float nearest=float.MaxValue;var roomsSeen=new HashSet<int>();
        for(float until=Time.time+120;Time.time<until && wary && !wary.Life.IsDead;)
        {
            yield return null;
            nearest=Mathf.Min(nearest,Flat(wary.transform.position,floor));
            roomsSeen.Add(RoomGraph.RoomOf(wary.Origin));
        }
        int refused=wary?wary.RoutesRefused:0,roams=wary?wary.Roams:0;
        bool waryAlive=wary && !wary.Life.IsDead;
        Ok(waryAlive && refused>=1 && trap.Hits==hits0 && trap.Fired==fired0 && nearest>Mathf.Max(span.x,span.z)*.5f,
            $"a resident roaming for 120 s refuses the walk past {trap.id} {refused} time(s), roams {roams} time(s) elsewhere ({string.Join(", ",roomsSeen.Where(r=>r>=0).Select(r=>plan.rooms[r].id))}), and never comes nearer than {nearest:0.0} m to it; the trap is untouched (hits {trap.Hits-hits0}, fired {trap.Fired-fired0})");
        if(wary)Object.Destroy(wary.gameObject);
        yield return null;
        // The control: the same Hound with wariness switched off takes the walk (and the trap, being real, may take it).
        MonsterBrain.TrapWary=false;
        var blind=Place(world,"Hound",RoomGraph.Position(pick.a));
        float blindNearest=float.MaxValue;bool reached=false;
        for(float until=Time.time+150;Time.time<until && blind && !blind.Life.IsDead && !reached;)
        {
            yield return null;
            blindNearest=Mathf.Min(blindNearest,Flat(blind.transform.position,floor));
            reached=RoomGraph.RoomOf(blind.Origin)==pick.b && !blind.Migrating;
        }
        MonsterBrain.TrapWary=true;
        bool blindDead=!blind || blind.Life.IsDead;
        string control=$"control, wariness off: the same Hound from the same room comes within {blindNearest:0.0} m of the trap (hits {trap.Hits-hits0}, fired {trap.Fired-fired0}, {(blindDead?"killed":reached?"reached "+plan.rooms[pick.b].id:"still walking")}); refused {(blind?blind.RoutesRefused:0)}";
        // Only a dead end makes the control certain: with other ways out it may simply have gone another way.
        if(pick.ways==1)Ok(blindNearest<nearest && (blind==null || blind.RoutesRefused==0),control);
        else Data("TRAPROUTE "+control+$" (data only: {plan.rooms[pick.a].id} has {pick.ways} ways out)");
        p.gameObject.SetActive(true);
        EcologyTuning.Swap(original);PopulationLedger.Force=null;
    }

    // Sections 49.2/49.3: a room emptied next door draws a neighbour in, on foot, after a decent interval.
    static IEnumerator<object> VacancyRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var original=EcologyTuning.Live;var tuning=Object.Instantiate(original);EcologyTuning.Swap(tuning);
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.Destroy(m.gameObject);
        PopulationLedger.Force=SimTier.Full;
        yield return null;
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");
        tuning.Of(Tribe.Hound).roamRooms=2;tuning.Of(Tribe.Hound).roamEvery=900;tuning.Of(Tribe.Hound).packRoam=false;   // left alone it would sit for a quarter of an hour
        tuning.vacancyDelay=10;
        // A neighbour to stand in, a room to empty, and a clear walk between them (no trap it knows on the way).
        MonsterBrain keeper=null;int a=-1,b=-1;
        for(int i=1;i<plan.rooms.Count && !keeper;i++)
            foreach(int n in RoomGraph.Neighbours(i))
            {
                if(n==0 || !RoomGraph.Suits(houndDef,i) || !RoomGraph.Suits(houndDef,n) || !Level(RoomGraph.Position(i)) || !Level(RoomGraph.Position(n)))continue;
                if(Flat(RoomGraph.Position(i),p.transform.position)<45 || Flat(RoomGraph.Position(n),p.transform.position)<45)continue;
                if(Along(RoomGraph.Position(i),RoomGraph.Position(n),out _)<0)continue;
                var h=Place(world,"Hound",RoomGraph.Position(i));
                if(!h)continue;
                yield return null;yield return null;
                foreach(var _ in Wait(1))yield return null;
                if(h.RouteClear(RoomGraph.Position(n))){keeper=h;a=i;b=n;break;}
                Object.Destroy(h.gameObject);yield return null;
            }
        Ok(keeper,keeper?$"a Hound keeps {plan.rooms[a].id}; next door is {plan.rooms[b].id}, {Along(RoomGraph.Position(a),RoomGraph.Position(b),out _):0} m off by a walk clear of the traps it knows":"no pair of neighbouring rooms with a clear walk in this seed");
        if(!keeper)yield break;
        p.gameObject.SetActive(false);
        foreach(var _ in Wait(30))yield return null;
        int roamsBefore=keeper.Roams;bool stayed=RoomGraph.RoomOf(keeper.Origin)==a;
        Ok(roamsBefore==0 && stayed,$"left alone for 30 s it stays where it is (roams {roamsBefore}; its own rest is {tuning.Of(Tribe.Hound).roamEvery:0} s)");
        // The room next door loses its keeper to the player.
        p.gameObject.SetActive(true);
        var lost=Place(world,"Scavenger",RoomGraph.Position(b));
        yield return null;yield return null;
        PopulationLedger.Census(true);
        int drawn0=MonsterBrain.Drawn;
        lost.Life.Invulnerable=false;lost.Life.ReceiveHit(Blow(p.transform,lost,99999));
        yield return null;
        p.gameObject.SetActive(false);
        float t0=Time.time,arrived=-1,stride=0;var was=keeper.transform.position;float left=-1;
        for(float until=Time.time+150;Time.time<until && keeper && !keeper.Life.IsDead;)
        {
            yield return null;
            stride=Mathf.Max(stride,(keeper.transform.position-was).magnitude);was=keeper.transform.position;
            if(left<0 && keeper.Migrating)left=Time.time-t0;
            if(RoomGraph.RoomOf(keeper.Origin)==b && !keeper.Migrating && Flat(keeper.transform.position,RoomGraph.Position(b))<RoomGraph.Size(b)){arrived=Time.time-t0;break;}
        }
        p.gameObject.SetActive(true);
        Ok(MonsterBrain.Drawn>drawn0 && left>=tuning.vacancyDelay*.8f-1 && arrived>0 && stride<.7f && keeper.Roams==roamsBefore+1,
            $"the room next door is emptied by the player: the neighbour is drawn ({MonsterBrain.Drawn-drawn0}), waits its interval (sets out after {left:0.0} s; delay {tuning.vacancyDelay:0} s), and has taken the empty room {arrived:0.0} s after the death, on foot (longest step {stride:0.00} m)");
        EcologyTuning.Swap(original);PopulationLedger.Force=null;
    }
}
