using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// EcologyCheck, second half: scent tracking and bounded conflict (CombatLab), and the living dungeon (DungeonScene).
public static partial class EcologyCheck
{
    // ================================================================================================ Section 33: scent
    static IEnumerable<object> ScentTrials(Vector3 arena)
    {
        Clear();yield return null;
        var eco=EcologyTuning.Live;
        bool statusWas=StatusTuning.Live.enabled,kinWas=KinTuning.Live.enabled;
        StatusTuning.Live.enabled=true;KinTuning.Live.enabled=false;
        SenseTuning.Live.hearing=true;
        // Nothing here can be seen: the whole court is one smoke cloud. Whatever finds anything finds it by nose or ear.
        AbilityCaster.Veil(arena,400,900);
        var goals=new List<(MonsterBrain who,Vector3 at,int id)>();
        Action<MonsterBrain,Vector3,int> log=(w,at,i)=>{if(goals.Count==0 || goals[^1].who!=w || goals[^1].id!=i || i<0 && goals[^1].at!=at)goals.Add((w,at,i));};
        int signs=0;Action<MonsterBrain> sign=_=>signs++;
        MonsterBrain.TrailGoal+=log;MonsterBrain.TrackSign+=sign;
        var status=StatusBearer.Of(p);int me=hp.GetInstanceID();
        Vector3 At(float x,float z)=>new(x,arena.y,z);

        // ---- 1. A bleeding player lays a trail, bandages, and leaves another way. A Hound comes on the trail afterwards.
        Vector3 a=At(-18,-20),b=At(-18,-6),c0=At(-6,-6),d=At(16,-21);
        Put(a,0);yield return null;
        hp.ConfigureState(9000,9000,false);
        status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);
        foreach(var _ in Walk(b,4))yield return null;
        foreach(var _ in Walk(c0,4))yield return null;
        int laid=ScentLedger.All.Count(r=>r.owner==me && r.kind==ScentKind.Blood);
        // The real dressing: a bandage from the pack, the deliberate action, the wound closed.
        bag.AddItem(Professions.Item(Professions.Bandage).Create(1));
        var dress=BandageAction.Of(c);
        bool dressing=dress.Begin(Professions.Bandage,out var said);
        for(float until=Time.time+InjuryTuning.Live.bandageSeconds+2;Time.time<until && (dress.Busy || status.Has(StatusKind.Bleeding));)yield return null;
        bool closed=!status.Has(StatusKind.Bleeding);
        if(!closed)status.Clear(StatusKind.Bleeding);
        foreach(var _ in Walk(d,5))yield return null;
        int after=ScentLedger.All.Count(r=>r.owner==me && r.kind==ScentKind.Blood);
        var mine=ScentLedger.All.Where(r=>r.owner==me).ToDictionary(r=>r.id,r=>r);
        var lastRec=mine.Values.OrderBy(r=>r.time).Last();
        Ok(laid>=12 && after==laid && closed,$"a bleeding player lays {laid} scent records over 26 m; bandaged ({(dressing?"dressing completed":"dressing refused: "+said)}), 28 m more adds {after-laid}");
        goals.Clear();signs=0;
        var houndA=Spawn("Hound",At(-15,-22),0);var houndB=Spawn("Hound",At(-13,-23),0);
        yield return null;
        float nearest=float.MaxValue;bool everTarget=false;float startAt=Time.time;
        for(float until=Time.time+70;Time.time<until && !(houndA.TrailsLost>=1 && houndB.TrailsLost>=1 && !houndA.Tracking && !houndB.Tracking);)
        {
            nearest=Mathf.Min(nearest,Mathf.Min(Flat(houndA.transform.position,p.transform.position),Flat(houndB.transform.position,p.transform.position)));
            everTarget|=houndA.Target || houndB.Target;
            yield return null;
        }
        var walked=goals.Where(g=>g.who==houndA && g.id>=0).ToList();
        var casts=goals.Where(g=>g.who==houndA && g.id<0).ToList();
        bool fromRecords=walked.Count>0 && walked.All(g=>mine.TryGetValue(g.id,out var r) && (r.position-g.at).sqrMagnitude<.0001f);
        bool forward=true;for(int i=1;i<walked.Count;i++)forward&=mine[walked[i].id].time>=mine[walked[i-1].id].time;
        bool castNear=casts.All(g=>Flat(g.at,lastRec.position)<=eco.castRadius+2.5f);
        Data($"SCENT follow: hound A found {houndA.TrailsFound}, sniffs {houndA.Sniffs}, record goals {walked.Count} of {mine.Count} records, casts {casts.Count}, lost {houndA.TrailsLost} after {Time.time-startAt:0.0} s; ends {Flat(houndA.transform.position,lastRec.position):0.0} m from the last deposit, {Flat(houndA.transform.position,p.transform.position):0.0} m from the player; nearest it ever came to the player {nearest:0.0} m; hound B found {houndB.TrailsFound} lost {houndB.TrailsLost}; signs {signs}");
        Ok(houndA.TrailsFound>=1 && houndA.Sniffs>=3 && walked.Count>=3,$"a Hound near the trail discovers a deposit, sniffs and works along it ({houndA.Sniffs} sniffs over {walked.Count} deposits)");
        Ok(fromRecords && castNear,$"every place it walked to was a scent record's position ({walked.Count}) or a cast round the last one ({casts.Count}): never a live coordinate");
        Ok(forward,"it follows the trail from older deposits to fresher ones");
        Ok(houndB.TrailsFound>=1 && houndB.TrailOwner==houndA.TrailOwner,"pack search: its packmate takes up the same trail");
        Ok(signs>=3 && houndA.TrackSigns>=2,$"the player is told: a bay on finding the trail and snuffling while on it ({signs} signs from the pack)");
        Ok(houndA.TrailsLost==1 && !houndA.Tracking && !everTarget && Flat(houndA.transform.position,lastRec.position)<=eco.castRadius+12 && nearest>=10,
            $"the bandaged player who left another way is lost: at the last deposit it casts about, loses confidence and gives up (confidence {houndA.Confidence:0.00}, state {houndA.State}), never nearer than {nearest:0.0} m");
        // It does not take the same dead trail up again at once.
        int found=houndA.TrailsFound;
        foreach(var _ in Wait(4))yield return null;
        Ok(houndA.TrailsFound==found,"a trail it has given up is left alone for a while");

        // ---- 2. Two trails cross. The chosen one is kept through the crossing.
        Clear();yield return null;goals.Clear();
        Put(At(20,-4),0);
        var bleederA=new GameObject("Bleeder A").AddComponent<Health>();var bleederB=new GameObject("Bleeder B").AddComponent<Health>();
        bleederA.transform.position=bleederB.transform.position=Vector3.up*60;
        for(int i=0;i<=16;i++)
        {
            ScentLedger.Add(bleederA,At(-16+i*1.5f,-14),1.2f,300,ScentKind.Blood,"trial");
            ScentLedger.Add(bleederB,At(-4,-22+i*1f),.8f,300,ScentKind.Blood,"trial");
            yield return null;yield return null;
        }
        int ownerA=bleederA.GetInstanceID(),ownerB=bleederB.GetInstanceID();
        var all=ScentLedger.All.ToDictionary(r=>r.id,r=>r);
        Vector3 endA=At(8,-14),endB=At(-4,-6);
        houndA=Spawn("Hound",At(-19,-15),90);houndB=Spawn("Hound",At(-20,-17),90);
        yield return null;
        int chosen=0;bool swapped=false;
        for(float until=Time.time+70;Time.time<until && !(houndA.TrailsLost>=1 && !houndA.Tracking);)
        {
            if(houndA.Tracking){if(chosen==0)chosen=houndA.TrailOwner;swapped|=houndA.TrailOwner!=chosen;}
            yield return null;
        }
        walked=goals.Where(g=>g.who==houndA && g.id>=0).ToList();
        bool oneOwner=walked.Count>0 && walked.All(g=>all[g.id].owner==chosen);
        var endMine=chosen==ownerA?endA:endB;var endOther=chosen==ownerA?endB:endA;
        bool crossed=walked.Any(g=>Flat(g.at,At(-4,-14))<2.5f);
        Data($"SCENT crossing: chose {(chosen==ownerA?"A (the stronger)":chosen==ownerB?"B":"none")}, {walked.Count} deposits, passed the crossing {crossed}, ends {Flat(houndA.Nose.position,endMine):0.0} m from its own trail's end and {Flat(houndA.Nose.position,endOther):0.0} m from the other's");
        Ok(chosen==ownerA && oneOwner && !swapped && crossed && Flat(houndA.Nose.position,endMine)<1 && Flat(houndA.transform.position,endOther)>6,
            $"two trails crossing: it keeps the bleeder it chose through the crossing ({walked.Count} deposits, all one owner) and ends at that trail's end");
        Object.Destroy(bleederA.gameObject);Object.Destroy(bleederB.gameObject);

        // ---- 3. Stale and faint scent, other species, a distraction.
        Clear();yield return null;goals.Clear();
        var bleeder=new GameObject("Bleeder").AddComponent<Health>();bleeder.transform.position=Vector3.up*60;
        ScentLedger.Add(bleeder,At(-10,-12),.002f,300,ScentKind.Blood,"faint");
        ScentLedger.Add(bleeder,At(-9,-12),1,.3f,ScentKind.Blood,"old");
        foreach(var _ in Wait(.6f))yield return null;
        houndA=Spawn("Hound",At(-12,-14),0);
        foreach(var _ in Wait(3))yield return null;
        Ok(houndA.TrailsFound==0 && !houndA.Tracking,"a trail too faint or already expired is not taken up");
        Clear();yield return null;goals.Clear();
        for(int i=0;i<=10;i++){ScentLedger.Add(bleeder,At(-2+i*1.2f,-18),1,300,ScentKind.Blood,"trial");yield return null;}
        var scav=Spawn("Scavenger",At(-3.5f,-20),180);var brute=Spawn("Brute",At(-2,-15.5f),0);
        foreach(var _ in Wait(16))yield return null;
        int scavDeposits=goals.Where(g=>g.who==scav && g.id>=0).Select(g=>g.id).Distinct().Count();
        Ok(scav.TrailsFound>=1 && scav.Sniffs==scav.TrailsFound && scavDeposits==scav.TrailsFound && Flat(scav.transform.position,At(10,-18))>6,
            $"a Scavenger smells blood only close by and goes to look, but does not work along the trail ({scav.TrailsFound} found, {scavDeposits} deposit visited, {scav.Sniffs} sniff, gave up {scav.TrailsLost})");
        Ok(brute.TrailsFound==0 && brute.Sniffs==0,"a Brute beside the same blood has no nose for it");
        Clear();yield return null;goals.Clear();
        for(int i=0;i<=18;i++){ScentLedger.Add(bleeder,At(-18+i*1.5f,-10),1,300,ScentKind.Blood,"trial");yield return null;}
        houndA=Spawn("Hound",At(-20,-11),90);
        for(float until=Time.time+20;Time.time<until && houndA.Sniffs<3;)yield return null;
        bool onTrail=houndA.Tracking;
        var noise=houndA.transform.position+Vector3.back*5;
        Stimulus.Emit(noise+Vector3.up,null,NoiseKind.Shout);
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(onTrail && !houndA.Tracking && Flat(houndA.HeardAt,noise)<4 && (houndA.State==HuntState.Listen || houndA.State==HuntState.Investigate || houndA.State==HuntState.Search),
            $"a loud sound pulls it off the trail to look (tracking {onTrail} -> {houndA.Tracking}, state {houndA.State}): hearing takes over from scent");
        Object.Destroy(bleeder.gameObject);

        // ---- 4. Breaking contact without bleeding: no evidence, no pursuit. (The old crumb trail followed this path.)
        Clear();yield return null;goals.Clear();
        status.Clear(StatusKind.Bleeding);
        Put(At(-10,-20),0);yield return null;
        houndA=Spawn("Hound",At(-10,-14),180);
        yield return null;yield return null;
        houndA.Life.ReceiveHit(Blow(p.transform,houndA,1));
        foreach(var _ in Wait(1))yield return null;
        bool hunting=houndA.Target==hp;
        int steps=MonsterBrain.ScentSteps;float gaveUp=-1;float began=Time.time;
        foreach(var _ in Walk(At(4,-20),5)){if(gaveUp<0 && !houndA.Target)gaveUp=Time.time-began;yield return null;}
        foreach(var _ in Walk(At(4,-6),5)){if(gaveUp<0 && !houndA.Target)gaveUp=Time.time-began;yield return null;}

        for(float until=Time.time+25;Time.time<until;){if(gaveUp<0 && !houndA.Target)gaveUp=Time.time-began;yield return null;}
        float apart=Flat(houndA.transform.position,p.transform.position);
        Data($"SCENT contact broken: hunting {hunting}, gave up after {gaveUp:0.0} s, ends {apart:0.0} m from the player, scent steps {MonsterBrain.ScentSteps-steps}, records {ScentLedger.Count}");
        Ok(hunting && gaveUp>=0 && !houndA.Target && apart>8 && MonsterBrain.ScentSteps==steps,
            $"a player who breaks contact without bleeding is lost: the Hound searches where it last knew them and gives up ({gaveUp:0.0} s), {apart:0.0} m short, with no trail walked");
        MonsterBrain.TrailGoal-=log;MonsterBrain.TrackSign-=sign;
        StatusTuning.Live.enabled=statusWas;KinTuning.Live.enabled=kinWas;
    }

    static void ClearVeils()=>((System.Collections.IList)typeof(AbilityCaster).GetField("veils",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null)).Clear();
    // ============================================================================================ Section 36: conflict
    static IEnumerable<object> ConflictTrials(Vector3 arena)
    {
        Clear();yield return null;
        SenseTuning.Live.hearing=false;
        KinTuning.Live.enabled=true;
        var rules=KinTuning.Live.rules;
        ClearVeils();
        Put(new Vector3(21,arena.y,21),0);
        Vector3 den=new(0,arena.y,-12);
        // ---- Retreat and letting go.
        var brute=Spawn("Brute",den,0);
        var scav=Spawn("Scavenger",den+Vector3.forward*5,180);
        yield return null;yield return null;
        scav.Life.ConfigureState(300,150,false);
        bool fought=false;
        for(float until=Time.time+120;Time.time<until && scav.Yields==0 && !scav.Life.IsDead;){fought|=brute.Feud;yield return null;}
        int low=scav.Life.CurrentHealth;
        foreach(var _ in Wait(8))yield return null;
        Ok(fought && scav.Yields>=1 && !scav.Life.IsDead && brute.Spared>=1 && !brute.Feud,
            $"a trespasser brought to {low}/300 breaks off and the Brute lets it go (yields {scav.Yields}, spared {brute.Spared}, both alive: {!scav.Life.IsDead && !brute.Life.IsDead})");
        Ok(scav.Life.CurrentHealth==low || scav.Life.CurrentHealth>0 && Flat(scav.transform.position,brute.transform.position)>4,$"it gets away ({Flat(scav.transform.position,brute.transform.position):0.0} m apart, health {scav.Life.CurrentHealth})");
        // ---- Cooldown (section 36.2): after a fight both leave others alone for ConflictRules.cooldown, whoever stands near.
        {
            float rest=EcologyTuning.Live.conflict.cooldown;int feuds=brute.Feuds+scav.Feuds;float b0=brute.FeudRest,s0=scav.FeudRest;
            scav.transform.position=den+Vector3.forward*4;Physics.SyncTransforms();
            bool again=false;
            for(float until=Time.time+14;Time.time<until;){again|=brute.Feud || scav.Feud;yield return null;}
            Ok(b0>0 && s0>0 && !again && brute.Feuds+scav.Feuds==feuds,
                $"cooldown: for {rest:0} s after a fight neither starts another, though the trespasser is set down 4 m from the Brute again and left 14 s (rest left when it ended: Brute {b0:0} s, Scavenger {s0:0} s; fights begun since: {brute.Feuds+scav.Feuds-feuds})");
        }
        // ---- Pursuit limit (section 36.2): nobody follows a squabble far from its own den.
        {
            Object.Destroy(scav.gameObject);Object.Destroy(brute.gameObject);yield return null;
            var keeper=Spawn("Brute",den,0);var runner=Spawn("Scavenger",den+Vector3.forward*5,180);
            yield return null;yield return null;
            runner.Life.ConfigureState(6000,6000,false);
            for(float until=Time.time+60;Time.time<until && !keeper.Feud;)yield return null;
            bool began=keeper.Feud;int spared=keeper.Spared;
            float limit=keeper.Leash*EcologyTuning.Live.conflict.pursuitShare,furthest=0,drawn=0;
            // The trespasser is drawn steadily away, quicker than the Brute walks, until the Brute lets it go.
            var at=runner.transform.position;
            for(float until=Time.time+40;Time.time<until && keeper.Spared==spared && at.x<19;)
            {
                at+=Vector3.right*3.2f*Time.deltaTime;runner.transform.position=at;
                drawn=Flat(at,den);furthest=Mathf.Max(furthest,Flat(keeper.transform.position,den));yield return null;
            }
            for(float until=Time.time+4;Time.time<until;){runner.transform.position=at;furthest=Mathf.Max(furthest,Flat(keeper.transform.position,den));yield return null;}
            // The Brute keeps its ground (Territorial): an intruder that never hurt it is let go at the edge of that ground,
            // which is nearer than the squabble's share of its leash.
            float home=keeper.data.territory*1.15f;
            Ok(began && !keeper.Feud && furthest<=home+2.5f && drawn>home-.5f && home<limit,
                $"home range: a Brute fighting a trespasser lets it go once it has left the Brute's ground (the trespasser was drawn {drawn:0.0} m from the den; ground {keeper.data.territory:0.#} m x 1.15 = {home:0.0} m, inside the pursuit limit of {limit:0.0} m); the Brute itself went no further than {furthest:0.0} m and is no longer fighting (state {keeper.State})");
            Object.Destroy(runner.gameObject);Object.Destroy(keeper.gameObject);yield return null;
        }
        // ---- Pursuit limit (section 36.2) proper: a hunter with no ground of its own follows its prey for a share of its leash.
        {
            var rulesWas=KinTuning.Live.rules;
            KinTuning.Live.rules=new[]{new KinRule(Tribe.Hound,Tribe.Scavenger,Relation.Predator)};
            var keeper=Spawn("Hound",den,0);var runner=Spawn("Scavenger",den+Vector3.forward*5,180);
            yield return null;yield return null;
            for(float until=Time.time+60;Time.time<until && !keeper.Feud;)yield return null;
            bool began=keeper.Feud;int spared=keeper.Spared;
            // The prey neither bites back nor bleeds: what is measured is the distance alone.
            runner.Life.ConfigureState(6000,6000,false);runner.enabled=false;
            float limit=keeper.Leash*EcologyTuning.Live.conflict.pursuitShare,furthest=0,drawn=0,let=-1;
            var at=runner.transform.position;
            for(float until=Time.time+40;Time.time<until && keeper.Spared==spared && Flat(at,den)<limit+3.5f;)
            {
                at+=Vector3.right*5.5f*Time.deltaTime;runner.transform.position=at;
                drawn=Flat(at,den);furthest=Mathf.Max(furthest,Flat(keeper.transform.position,den));yield return null;
            }
            if(keeper.Spared>spared)let=drawn;
            for(float until=Time.time+4;Time.time<until;){runner.transform.position=at;furthest=Mathf.Max(furthest,Flat(keeper.transform.position,den));yield return null;}
            Ok(began && keeper.Spared>spared && !keeper.Feud && furthest<=limit+2.5f && let>limit-.5f && let<limit+3,
                $"pursuit limit: a Hound after a Scavenger lets it go once it is {let:0.0} m from the Hound's den (limit {limit:0.0} m: leash {keeper.Leash:0.#} x share {EcologyTuning.Live.conflict.pursuitShare}); the Hound itself went no further than {furthest:0.0} m and is no longer hunting it (spared {keeper.Spared-spared}, state {keeper.State}, began {began})");
            KinTuning.Live.rules=rulesWas;
            Object.Destroy(runner.gameObject);Object.Destroy(keeper.gameObject);yield return null;
        }
        // ---- Threat and group size.
        Clear();yield return null;
        KinTuning.Live.rules=new[]{new KinRule(Tribe.Scavenger,Tribe.Brute,Relation.Hostile)};
        brute=Spawn("Brute",den,0);scav=Spawn("Scavenger",den+Vector3.forward*8,180);
        foreach(var _ in Wait(4))yield return null;
        Ok(scav.Feuds==0 && scav.Declined>0 && !brute.Feud,$"one hostile Scavenger does not start a fight it would lose (60 against 220 health: declined {scav.Declined} times)");
        var gang=new List<MonsterBrain>{scav};
        for(int i=0;i<4;i++)gang.Add(Spawn("Scavenger",den+Vector3.forward*8+Vector3.right*(i-1.5f)*1.6f+Vector3.forward,180));
        bool dared=false;
        for(float until=Time.time+8;Time.time<until && !dared;){dared=gang.Any(g=>g.Feuds>0);yield return null;}
        Ok(dared,"five of them together dare it (group size counts)");
        // ---- Fearful.
        Clear();yield return null;
        KinTuning.Live.rules=new[]{new KinRule(Tribe.Scavenger,Tribe.Brute,Relation.Fearful)};
        brute=Spawn("Brute",den,0);scav=Spawn("Scavenger",den+Vector3.forward*5,180);
        yield return null;
        float gap=Flat(scav.transform.position,brute.transform.position);bool fled=false;
        for(float until=Time.time+6;Time.time<until;){fled|=scav.State==HuntState.Flee;yield return null;}
        Ok(fled && scav.Feuds==0 && Flat(scav.transform.position,brute.transform.position)>gap+2,$"a fearful creature gives ground at the sight of the other ({gap:0.0} m -> {Flat(scav.transform.position,brute.transform.position):0.0} m), hunted or not");
        // ---- Opportunistic.
        Clear();yield return null;
        KinTuning.Live.rules=new[]{new KinRule(Tribe.Scavenger,Tribe.Brute,Relation.Opportunistic)};
        brute=Spawn("Brute",den,0);
        var pack=new List<MonsterBrain>();
        for(int i=0;i<3;i++)pack.Add(Spawn("Scavenger",den+Vector3.forward*7+Vector3.right*(i-1)*1.6f,180));
        foreach(var _ in Wait(4))yield return null;
        bool held=pack.All(s=>s.Feuds==0) && pack.Any(s=>s.Declined>0);
        brute.Life.ConfigureState(220,70,false);
        bool took=false;
        for(float until=Time.time+8;Time.time<until && !took;){took=pack.Any(s=>s.Feuds>0);yield return null;}
        Ok(held && took,$"opportunists leave a healthy Brute alone ({held}) and set on one brought to 70/220 ({took})");
        KinTuning.Live.rules=rules;
    }

    // ==================================================================================== The living dungeon (World)
    static MonsterBrain Place(KistaWorld world,string tribe,Vector3 at)
    {
        var def=Resources.Load<MonsterDefinition>("Hunt/"+tribe);
        if(!HuntSpawner.Space(at,def.radius,def.height,out var spot))return null;
        return CreatureVariants.Spawn(def,spot,Quaternion.identity,world.transform);
    }
    static IEnumerator<object> WorldRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;
        hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var original=EcologyTuning.Live;
        var tuning=Object.Instantiate(original);
        EcologyTuning.Swap(tuning);
        tuning.Of(Tribe.Hound).roamEvery=5;
        var home=p.transform.position;
        Data($"WORLD seed {plan.seed} day {plan.day}: {plan.rooms.Count} rooms, {plan.ways.Count} joins, bands {string.Join(",",plan.rooms.Select(r=>r.band).Distinct().OrderBy(x=>x))}, player at {home}");
        Ok(RoomGraph.Count==plan.rooms.Count && Enumerable.Range(1,plan.rooms.Count-1).All(i=>RoomGraph.Hops(0,i)>0),$"the room graph is the generated plan: {RoomGraph.Count} rooms, every one joined to the gate");

        // ---- Section 35: a pack of Hounds roams connected rooms on the mesh; a Brute stays on its ground.
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");var bruteDef=Resources.Load<MonsterDefinition>("Hunt/Brute");
        int SuitedTerritory(int first)
        {
            var seen=new System.Collections.Generic.HashSet<int>{first};
            var todo=new System.Collections.Generic.Queue<int>();
            todo.Enqueue(first);
            while(todo.Count>0)
            {
                int room=todo.Dequeue();
                foreach(int next in RoomGraph.Neighbours(room))
                    if(!seen.Contains(next) && RoomGraph.Suits(houndDef,next) &&
                       RoomGraph.Hops(first,next)<=tuning.Of(Tribe.Hound).roamRooms)
                    {seen.Add(next);todo.Enqueue(next);}
            }
            return seen.Count;
        }
        int start=-1;
        for(int i=plan.rooms.Count-1;i>0 && start<0;i--)
            if(RoomGraph.Suits(houndDef,i) && SuitedTerritory(i)>=3 && Flat(RoomGraph.Position(i),home)>45)start=i;
        int still=-1;
        for(int i=1;i<plan.rooms.Count && still<0;i++)
            if(i!=start && RoomGraph.Suits(bruteDef,i) && Flat(RoomGraph.Position(i),home)>45 && RoomGraph.Hops(start,i)>1)still=i;
        PopulationLedger.Force=SimTier.Full;
        var h1=Place(world,"Hound",RoomGraph.Position(start));var h2=Place(world,"Hound",RoomGraph.Position(start)+Vector3.right*2);
        var guard=still>=0?Place(world,"Brute",RoomGraph.Position(still)):null;
        Ok(h1 && h2 && start>0,$"two Hounds set down in {plan.rooms[start].id} ({plan.rooms[start].theme}), {Flat(RoomGraph.Position(start),home):0} m from the player; a Brute in {(still>=0?plan.rooms[still].id:"-")}");
        yield return null;yield return null;
        bool onRoad=false;int traces=0;float nextTrace=0;
        var visited=new List<int>{start};float stride=0;Vector3 was=h1.transform.position;int reached=0;
        for(float until=Time.time+240;Time.time<until && visited.Distinct().Count()<3;)
        {
            yield return null;
            if(!h1)break;
            stride=Mathf.Max(stride,(h1.transform.position-was).magnitude);was=h1.transform.position;
            int here=RoomGraph.RoomOf(h1.transform.position);
            if(!h1.Migrating && here!=visited[^1] && RoomGraph.RoomOf(h1.Origin)==here){visited.Add(here);reached++;}
            if(Time.time>=nextTrace && h2){nextTrace=Time.time+10;foreach(var hd in new[]{h1,h2})Data($"ROAM {Time.time:0}s {(hd==h1?"h1":"h2")} id {hd.GetInstanceID()} state {hd.State} tier {hd.Tier} migrating {hd.Migrating} at {hd.transform.position} origin {hd.Origin} ({plan.rooms[RoomGraph.RoomOf(hd.Origin)].id}) gap {Flat(hd.Origin,hd.transform.position):0.0} target {(hd.Target?hd.Target.name:"-")} tracking {hd.Tracking} roams {hd.Roams} moves {hd.Moves} suspicion {hd.Suspicion:0.0}");}
            if(h1.Migrating!=onRoad && traces++<24){onRoad=h1.Migrating;Data($"ROAM trace {Time.time:0}s migrating {onRoad} state {h1.State} at {h1.transform.position} room {plan.rooms[here].id} origin {h1.Origin} ({plan.rooms[RoomGraph.RoomOf(h1.Origin)].id}) target {(h1.Target?h1.Target.name:"-")} heard {h1.Heard} roams {h1.Roams} balked {h1.Balked}; neighbours {string.Join(",",RoomGraph.Neighbours(here).Select(n=>plan.rooms[n].id+" "+Flat(RoomGraph.Position(n),h1.transform.position).ToString("0")+"m"))}");}
        }
        bool together=h2 && RoomGraph.RoomOf(h2.Origin)==RoomGraph.RoomOf(h1.Origin);
        int furthest=visited.Max(r=>RoomGraph.Hops(start,r));
        Data($"ROAM full tier: rooms {string.Join(" -> ",visited.Select(r=>plan.rooms[r].id))}, roams {h1.Roams}, longest stride in a frame {stride:0.00} m, doorways {h1.Doorways}, packmate in the same room {together}, furthest {furthest} joins from home");
        Ok(reached>=2 && visited.Distinct().Count()>=3,$"Hounds cross several connected rooms on their own ({string.Join(" -> ",visited.Select(r=>plan.rooms[r].id))})");
        Ok(stride<.7f,$"every metre is walked on the NavMesh: the longest step in one frame was {stride:0.00} m (no teleport)");
        Ok(together && h2.Roams>=1,"the pack moves together");
        Ok(furthest<=tuning.Of(Tribe.Hound).roamRooms,$"never further than its territory ({furthest} of {tuning.Of(Tribe.Hound).roamRooms} joins from its first den)");
        Ok(!guard || guard.Roams==0 && RoomGraph.RoomOf(guard.transform.position)==still,"the Brute never left its room (territorial species do not roam)");
        if(Arg("-ecoOnly","")=="roam")yield break;
        // The same travel at the simple tier.
        PopulationLedger.Force=SimTier.Simple;
        int far0=h1.FarSteps,roams0=h1.Roams,room0=RoomGraph.RoomOf(h1.Origin);stride=0;was=h1.transform.position;int health0=h1.Life.CurrentHealth;
        bool moved=false;
        for(float until=Time.time+150;Time.time<until && !moved;)
        {
            yield return null;
            stride=Mathf.Max(stride,(h1.transform.position-was).magnitude);was=h1.transform.position;
            moved=h1.Roams>roams0 && !h1.Migrating && RoomGraph.RoomOf(h1.transform.position)!=room0;
        }
        Ok(moved && h1.FarSteps>far0 && stride<.7f && h1.Tier==SimTier.Simple && h1.Life.CurrentHealth==health0,
            $"far from every player it still travels room to room, corner to corner along the mesh ({h1.FarSteps-far0} simple steps, longest {stride:0.00} m, arrived in {plan.rooms[RoomGraph.RoomOf(h1.transform.position)].id})");

        // ---- Section 36: an unattended, mixed-faction simulation. Every den wakes; nobody is there to watch.
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.triggerDistance=0;
        p.gameObject.SetActive(false);
        PopulationLedger.Force=SimTier.Full;
        tuning.Of(Tribe.Scavenger).roamEvery=12;
        foreach(var _ in Wait(4))yield return null;
        // More hunters than the day would give: three more Hounds set down beside Scavenger dens.
        int extra=0;
        foreach(var prey in MonsterBrain.Living.Where(m=>m.data.tribe==Tribe.Scavenger).Take(3).ToList())
            if(Place(world,"Hound",prey.transform.position+Vector3.right*3))extra++;
        yield return null;
        PopulationLedger.Census(true);
        int living0=PopulationLedger.Living,initial=PopulationLedger.Initial,cap=PopulationLedger.CasualtyCap;
        var kinds=MonsterBrain.Living.GroupBy(m=>m.data.tribe).Select(g=>g.Key+" "+g.Count());
        Data($"UNATTENDED start: {PopulationLedger.Summary()}; kinds {string.Join(", ",kinds)}; {extra} extra Hounds; casualty cap {cap}");
        var series=new List<string>();
        for(int t=0;t<6;t++)
        {
            foreach(var _ in Wait(30))yield return null;
            PopulationLedger.Census(true);
            series.Add($"{(t+1)*30}s {PopulationLedger.Living}");
        }
        var everyone=PopulationLedger.Actors.Where(a2=>a2.actor).Select(a2=>a2.actor).ToList();
        int feuds=everyone.Sum(m=>m.Feuds),declined=everyone.Sum(m=>m.Declined),yields=everyone.Sum(m=>m.Yields),spared=everyone.Sum(m=>m.Spared),roams=everyone.Sum(m=>m.Roams);
        int deaths=PopulationLedger.Actors.Count(a2=>a2.dead),byCreature=PopulationLedger.Actors.Count(a2=>a2.dead && a2.killedByCreature);
        Data($"UNATTENDED 180 s at full fidelity: living {living0} -> {string.Join(", ",series)}; deaths {deaths} ({byCreature} to creatures, budget {cap}); feuds {feuds}, declined {declined}, yields {yields}, spared {spared}, roams {roams}");
        Data($"DEATHS by cause: {string.Join(", ",PopulationLedger.Actors.Where(a2=>a2.dead).GroupBy(a2=>a2.cause).Select(g=>g.Key+" "+g.Count()))}; each: {string.Join("; ",PopulationLedger.Actors.Where(a2=>a2.dead).Select(a2=>$"{a2.tribe} by {a2.cause} ({a2.killedBy}) {a2.diedIn}"))}; to the ruins today {PopulationLedger.OtherDeaths}; roam routes refused for a known trap {everyone.Sum(m=>m.RoutesRefused)}; traps learned Hound {MonsterBrain.TrapsLearned(Tribe.Hound)} Scavenger {MonsterBrain.TrapsLearned(Tribe.Scavenger)} Brute {MonsterBrain.TrapsLearned(Tribe.Brute)}; novice grace {NoviceGrace.Active}; traps in the dungeon {TrapMechanism.All.Count} ({string.Join(", ",TrapMechanism.All.GroupBy(t=>t.Kind).Select(g=>g.Key+" "+g.Count()))})");
        Ok(feuds+declined>0,$"creatures of different kinds met ({feuds} fights begun, {declined} declined)");
        Ok(byCreature<=cap,$"deaths to other creatures stay inside the day's budget ({byCreature} of {cap})");
        Ok(PopulationLedger.Living>=Mathf.CeilToInt(living0*.75f),$"the dungeon is not emptied before anyone arrives: {PopulationLedger.Living} of {living0} alive after three minutes of everything awake");
        bool none=PopulationLedger.Actors.Where(a2=>a2.dead).All(a2=>a2.playerDamage==0 && !(a2.actor && a2.actor.GetComponent<Carvable>().CanCarve));
        Ok(none,$"nothing killed down there is harvestable: {deaths} bodies, none with a player's damage on it");
        // And as the game runs it: tiers by distance, with nobody near.
        PopulationLedger.Force=null;
        int before=PopulationLedger.Actors.Count(a2=>a2.dead);
        foreach(var _ in Wait(45))yield return null;
        PopulationLedger.Census(true);
        var tiers=MonsterBrain.Living.GroupBy(m=>m.Tier).Select(g=>g.Key+" "+g.Count());
        Ok(PopulationLedger.Actors.Count(a2=>a2.dead)-before<=1,$"with tiers chosen by distance and no player near ({string.Join(", ",tiers)}), 45 s more cost {PopulationLedger.Actors.Count(a2=>a2.dead)-before} lives");
        p.gameObject.SetActive(true);
        yield return null;

        // ---- Sections 49 and 50: population over time, the experiment off, then on.
        float fake=Time.time;
        PopulationLedger.Clock=()=>fake;
        PopulationLedger.Census(true);
        var deep=PopulationLedger.Regions.Where(r=>r.initial>=3).OrderByDescending(r=>r.band).FirstOrDefault();
        Ok(deep!=null,$"regions are the plan's depth bands: {string.Join(" | ",PopulationLedger.Regions.OrderBy(r=>r.band).Select(r=>$"band {r.band} initial {r.initial} living {r.living} in dens {r.pending}"))}");
        if(deep==null)yield break;
        // The player clears the deepest region to a known count: two under its target, whoever has wandered into it since
        // the day began (real blows, with the player's name on them).
        // Counted the way the census counts: a den's own on its home region's books, a stray where it stands.
        Func<ActorRecord,int> books=a2=>a2.group!=0?a2.band:RoomGraph.Band(a2.room);
        var victims=PopulationLedger.Actors.Where(a2=>a2.Alive && a2.actor && books(a2)==deep.band && !a2.unique).ToList();
        int heldThen=deep.living+deep.pending,leave=Mathf.Max(1,PopulationLedger.Target(deep.initial,plan.day)-2);
        int kill=Mathf.Clamp(heldThen-leave,1,victims.Count);
        foreach(var v in victims.Take(kill))
        {
            v.actor.Life.Invulnerable=false;
            v.actor.Life.ReceiveHit(Blow(p.transform,v.actor,99999));
        }
        yield return null;
        PopulationLedger.Census(true);
        int target=PopulationLedger.Target(deep.initial,plan.day);
        Data($"POPULATION band {deep.band}: initial {deep.initial}, target {target}, the region held {heldThen}; the player kills {kill} to leave {leave}: living {deep.living}, in dens {deep.pending}; {PopulationLedger.Summary()}");
        float killedAt=fake;
        int evals=PopulationLedger.Evaluations;
        var off=new List<string>();
        for(int step=1;step<=24;step++)
        {
            fake+=tuning.replenish.evaluateEvery;
            yield return null;yield return null;
            if(step%4==0){PopulationLedger.Census(true);off.Add($"{(fake-killedAt)/60:0}m {deep.living+deep.pending}");}
        }
        int offEnd=deep.living+deep.pending,offAll=PopulationLedger.Living+PopulationLedger.Pending;
        Data($"REPLENISH off, 30 min: band {deep.band} living+dens {string.Join(", ",off)}; whole dungeon {offAll}; evaluations {PopulationLedger.Evaluations-evals}; verdict '{deep.lastVerdict}'");
        Ok(PopulationLedger.Evaluations-evals==24,$"the population is evaluated every {tuning.replenish.evaluateEvery} s ({PopulationLedger.Evaluations-evals} evaluations in 30 min)");
        Ok(PopulationLedger.Reinforcements==0 && deep.lastVerdict=="experiment off" && !Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Any(dn=>dn.name.Contains("Reinforcement")),
            $"experiment off (the default): a cleared region stays cleared for 30 minutes ({offEnd} of {target}), nothing is added");
        // On. The same region, the same clock carried on.
        tuning.replenish.enabled=true;
        var sent=new List<(float at,int size,float playerGap,HuntSpawner den)>();
        Action<HuntSpawner,RegionRecord> noted=(dn,rg)=>{if(rg==deep)sent.Add((fake,dn.count,Flat(dn.transform.position,p.transform.position),dn));};
        PopulationLedger.Reinforced+=noted;
        var on=new List<string>();int peak=0;float switchedAt=fake;
        // A fresh kill, so the five-minute protection is seen from its start.
        var late=PopulationLedger.Actors.FirstOrDefault(a2=>a2.Alive && a2.actor && books(a2)==deep.band && !a2.unique);
        if(late!=null){late.actor.Life.Invulnerable=false;late.actor.Life.ReceiveHit(Blow(p.transform,late.actor,99999));}
        yield return null;PopulationLedger.Census(true);
        int afterLate=deep.living+deep.pending;
        Data($"REPLENISH switched on; one more kill in band {deep.band} ({(late!=null?late.tribe+(late.dead?" dead":" ALIVE"):"nobody left")}): living+dens {afterLate} of {target}");
        float lastKill=fake;
        string early="";
        for(int step=1;step<=48;step++)
        {
            fake+=tuning.replenish.evaluateEvery;
            yield return null;yield return null;yield return null;
            PopulationLedger.Census(true);
            peak=Mathf.Max(peak,deep.living+deep.pending);
            if(step==2)early=deep.lastVerdict;
            if(step%4==0)on.Add($"{(fake-switchedAt)/60:0}m {deep.living+deep.pending}");
        }
        PopulationLedger.Reinforced-=noted;
        int budget=Mathf.CeilToInt(deep.initial*tuning.replenish.dayBudget),added=sent.Sum(s=>s.size),capLiving=Mathf.FloorToInt(target*tuning.replenish.livingCap+.001f);
        Data($"REPLENISH on, 60 min: band {deep.band} living+dens {string.Join(", ",on)}; groups {string.Join(", ",sent.Select(s=>$"{s.size} at {(s.at-switchedAt)/60:0.0}m, {s.playerGap:0} m from the player"))}; added {added} of a day budget of {budget}; peak {peak}, cap {capLiving}; last verdict '{deep.lastVerdict}'");
        Data("REPLENISH verdicts: "+string.Join(" ; ",PopulationLedger.Verdicts.Skip(Math.Max(0,PopulationLedger.Verdicts.Count-6))));
        Ok(sent.Count>=1,$"experiment on: the cleared region is reinforced ({sent.Count} groups, {added} creatures)");
        Ok(early=="recently cleared" && sent.All(s=>s.at-lastKill>=tuning.replenish.clearedProtection),$"not within five minutes of a kill there (verdict after 2.5 min: '{early}'; first group {(sent.Count>0?(sent[0].at-lastKill)/60:0):0.0} min after it)");
        Ok(sent.All(s=>s.size>=1 && s.size<=3),$"groups of one to three ({string.Join(", ",sent.Select(s=>s.size))})");
        bool spaced=true;for(int i=1;i<sent.Count;i++)spaced&=sent[i].at-sent[i-1].at>=tuning.replenish.regionCooldown;
        Ok(spaced,"at least ten minutes between groups in a region");
        Ok(sent.All(s=>s.playerGap>=tuning.replenish.playerDistance),$"never within {tuning.replenish.playerDistance} m of the player (nearest {(sent.Count>0?sent.Min(s=>s.playerGap):0):0} m), at an entrance out of sight");
        Ok(added<=budget && peak<=capLiving,$"bounded: {added} added of a {budget} day budget; the region never held more than {peak} (cap {capLiving}, target {target})");
        var ordinary=PopulationLedger.Ordinary(world).ToHashSet();
        Ok(sent.All(s=>s.den && s.den.addition && !s.den.leader && s.den.monster && ordinary.Contains(s.den.monster.tribe) && !s.den.respawn),"only the biome's ordinary residents, never a leader, a boss or a den that respawns");
        Ok(peak>afterLate && offEnd<target,$"compared: off, the region stayed at {offEnd} of {target} for 30 minutes; on, it went from {afterLate} to {peak}");
        tuning.replenish.enabled=false;
        PopulationLedger.Clock=()=>Time.time;

        // ---- The night: once, by a stable id, with the survivors' records.
        PopulationLedger.Census(true);
        int deadBefore=PopulationLedger.Actors.Count(a2=>a2.dead),roomsBefore=RoomGraph.Count,livingBefore=PopulationLedger.Living;
        string dayId=PopulationLedger.NightId(world);
        var reports=new List<NightReport>();Action<NightReport> heard=r=>reports.Add(r);
        PopulationLedger.NightApplied+=heard;
        bool grew=world.Grow();
        foreach(var _ in Wait(4))yield return null;
        string nightId=PopulationLedger.NightId(world);
        bool again=PopulationLedger.Night(world);
        int nightDens=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Count(dn=>dn.addition && dn.name.Contains(" Night "));
        yield return null;
        PopulationLedger.NightApplied-=heard;
        PopulationLedger.Census(true);
        var night=PopulationLedger.LastNight;
        Data($"NIGHT {dayId} -> {nightId}: grew {grew}, rooms {roomsBefore} -> {RoomGraph.Count}, report: survivors {night.survivors}, in dens {night.pending}, dead {night.dead} ({night.killedByPlayers} to players, {night.killedByCreatures} to creatures), groups alive {night.groupsAlive} gone {night.groupsGone}, routes checked {night.revalidated}, stranded {night.stranded}; arrivals held {DungeonDirector.Live.Held}; now {PopulationLedger.Summary()}");
        Ok(grew && nightId!=dayId && PopulationLedger.Applied(nightId) && reports.Count==1 && reports[0].id==nightId,$"the night is applied once under a stable id ({nightId}); {reports.Count} report");
        Ok(!again,"asking again for the same night (a reload, a second caller) changes nothing");
        Ok(RoomGraph.Count>roomsBefore && night.revalidated>0,$"the room graph follows the overnight extension ({roomsBefore} -> {RoomGraph.Count} rooms) and {night.revalidated} routes were checked again ({night.stranded} stranded)");
        Ok(PopulationLedger.Actors.Count(a2=>a2.dead)==deadBefore && PopulationLedger.Living<=livingBefore+0,$"casualties stay casualties and nobody is duplicated: dead {deadBefore} -> {PopulationLedger.Actors.Count(a2=>a2.dead)}, living {livingBefore} -> {PopulationLedger.Living} (new dens hold {PopulationLedger.Pending})");
        int nightTarget=PopulationLedger.Target(PopulationLedger.Initial,world.plan.day),held=DungeonDirector.Live.Held,nightHave=PopulationLedger.Living+PopulationLedger.Pending;
        Ok(nightDens<=Mathf.Max(0,nightTarget-(nightHave-nightDens)) && (nightDens>0 || held>0 || nightHave>=nightTarget),
            $"the night's arrivals share the accounting: {nightDens} came, {held} held back; {nightHave} alive or in dens against a day {world.plan.day} target of {nightTarget} ({PopulationLedger.Initial} initial; the trial itself set down {extra+3} more)");
        var groups=PopulationLedger.Groups();
        Ok(groups.Count>0 && groups.Any(g=>!g.Alive) && groups.Any(g=>g.Alive) && groups.Where(g=>!g.Alive).All(g=>!PopulationLedger.GroupAlive(g.id)),
            $"group records for the night's preparation: {groups.Count(g=>g.Alive)} surviving groups, {groups.Count(g=>!g.Alive)} eliminated");
        EcologyTuning.Swap(original);
        PopulationLedger.Force=null;
    }
}
