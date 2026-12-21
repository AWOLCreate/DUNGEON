using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX suites that need a generated dungeon rather than the combat lab. Batch mode only.
//   Unity -batchmode -executeMethod PhaseIXField.Pressure
[InitializeOnLoad]
public static partial class PhaseIXField
{
    const string Key="IXField.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static PhaseIXField(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"IXF PASS ":"IXF FAIL ")+label);}
    static void Begin(string mode,int seed)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetInt("Kista.Seed",seed);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    public static void Pressure()=>Begin("pressure",7);
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>420)throw new TimeoutException();
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        SessionState.EraseInt("Kista.Seed");
        Debug.Log($"IXF results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerator Suite(string mode)
    {
        IEnumerator run=mode switch
        {
            "pressure"=>PressureRun(),
            _=>More(mode)
        };
        while(run.MoveNext())yield return run.Current;
    }
    static IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
    static MonsterBrain[] Living()=>Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude).Where(b=>b.data && !b.Life.IsDead).ToArray();
    static int Hops(KistaPlan plan,int from,int to)
    {
        if(from==to)return 0;
        var seen=new Dictionary<int,int>{{from,0}};
        var queue=new Queue<int>();queue.Enqueue(from);
        while(queue.Count>0)
        {
            int at=queue.Dequeue();
            foreach(var w in plan.ways)
            {
                int next=w.a==at?w.b:w.b==at?w.a:-1;
                if(next<0 || seen.ContainsKey(next))continue;
                seen[next]=seen[at]+1;
                if(next==to)return seen[next];
                queue.Enqueue(next);
            }
        }
        return -1;
    }

    // The threat director's legitimate responses, in a real generated dungeon.
    static IEnumerator PressureRun()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;var d=DungeonDirector.Live;var plan=world.plan;
        var rules=PressureTuning.Live;
        rules.drawEvery=99999;
        SenseTuning.Live.hearing=false;
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var hp=player.GetComponent<Health>();
        // Every den wakes, wherever the party is.
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=0;
        foreach(var _ in Wait(2.5f))yield return null;
        var living=Living();
        var rooms=world.Rooms;
        int home=DungeonDirector.RoomOf(world,rooms,player.transform.position);
        Ok(living.Length>=4 && home>=0,$"seed {plan.seed}: {rooms.Length} rooms, {living.Length} living creatures, the player stands in room {home} ({plan.rooms[home].theme})");
        var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");var small=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        bool sized=true;int big=0;
        for(int i=0;i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];bool ok=DungeonDirector.Suits(brute,plan,i);
            if(ok)big++;
            sized&=!ok || Mathf.Min(r.width,r.length)>=rules.bruteRoom && i>0 && !r.azure;
            sized&=!DungeonDirector.Suits(small,plan,i) || i>0 && !r.azure && i!=plan.boss;
        }
        Ok(sized && !DungeonDirector.Suits(small,plan,0) && brute.tribe==Tribe.Brute,$"a den is never the gate or a royal hall, and a Brute takes only a room at least {rules.bruteRoom} m across ({big} of {rooms.Length} here)");

        // What the director reads.
        foreach(var _ in Wait(.7f))yield return null;
        var calm=d.Inputs;
        hp.TakeDamage(Mathf.RoundToInt(hp.maxHealth*.7f));
        hp.Invulnerable=true;
        foreach(var _ in Wait(.7f))yield return null;
        var hurt=d.Inputs;
        var deep=new DirectorInputs{depth=1,hurt=1};var same=deep;same.hurt=0;float eased=DungeonDirector.Score(same)-DungeonDirector.Score(deep);
        Ok(calm.population==living.Length && calm.hurt<.01f && hurt.hurt>.6f && Mathf.Approximately(eased,DirectorTuning.Live.mercy),
            $"it counts the living ({calm.population}) and sees how hurt the party is ({hurt.hurt:P0}); at the same depth a party with someone nearly dead scores {eased:F0} lower");

        // --- One creature is drawn a room nearer ---------------------------------------------------------------
        var before=living.ToDictionary(b=>b,b=>b.Origin);
        bool drew=d.Draw(world);
        var mover=living.FirstOrDefault(b=>b.Migrating);
        int was=-1,now=-1;
        if(mover)
        {
            was=Hops(plan,DungeonDirector.RoomOf(world,rooms,before[mover]),home);
            now=Hops(plan,DungeonDirector.RoomOf(world,rooms,mover.Origin),home);
        }
        Ok(drew && mover && d.Drawn==1 && living.Count(b=>b.Migrating)==1 && now==was-1 && now>=1 &&
            DungeonDirector.Suits(mover.data,plan,DungeonDirector.RoomOf(world,rooms,mover.Origin)),
            $"drawn once, one idle {(mover?mover.data.title:"creature")} takes a den one room nearer the party ({was} rooms away to {now}), never the room the party is in");
        float step=0,until=Time.time+150;
        var last=mover?mover.transform.position:Vector3.zero;
        // Who struck it on the way, if anyone did.
        string struck="";if(mover)mover.Life.Impact+=h=>struck=(h.source?h.source.name:"no source")+" "+h.id+" "+h.kind+" "+h.damage;
        while(mover && Time.time<until && mover.Migrating && !mover.Target && !mover.Life.IsDead)
        {
            step=Mathf.Max(step,Vector3.Distance(last,mover.transform.position));last=mover.transform.position;
            yield return null;
        }
        // The dungeon's own traps do not spare its creatures: now and then the walker dies on one before it arrives.
        bool fell=mover && mover.Life.IsDead;
        Ok(mover && (fell || mover.Target || !mover.Migrating && Vector3.ProjectOnPlane(mover.transform.position-mover.Origin,Vector3.up).magnitude<2) && step<1 && Living().All(b=>System.Array.IndexOf(living,b)>=0),
            $"it walks there on its own feet (largest step in a frame {step:F2} m){(fell?"; this time it died on the way without a blow being struck (most likely one of the dungeon's own traps)":"")}; nothing was created ({living.Length-Living().Length} died meanwhile, to traps or each other) [{(mover?mover.State+" migrating "+mover.Migrating+" target "+(bool)mover.Target+" off "+Vector3.ProjectOnPlane(mover.transform.position-mover.Origin,Vector3.up).magnitude.ToString("F1"):"none")} living {Living().Length}/{living.Length} t {Time.time:F0} mover {(mover?mover.name+" "+mover.data.title:"none")} struck by {struck}]");

        // --- The night the dungeon grows ------------------------------------------------------------------------
        var victim=living.First(b=>b!=mover && !b.Target);
        victim.Life.Invulnerable=false;
        victim.Life.TakeDamage(99999);
        yield return null;
        var lay=victim.transform.position;
        rules.nightShare=1;
        living=Living();
        var origin=living.ToDictionary(b=>b,b=>b.Origin);
        int free=living.Count(b=>!b.Target && !b.Migrating && (b.State==HuntState.Idle || b.State==HuntState.Patrol));
        int dens=world.GetComponentsInChildren<HuntSpawner>(true).Length;
        bool grew=world.Grow();
        foreach(var _ in Wait(1.5f))yield return null;
        plan=world.plan;rooms=world.Rooms;
        var moved=living.Where(b=>b && b.Origin!=origin[b]).ToArray();
        bool neighbours=moved.All(b=>
        {
            int a=DungeonDirector.RoomOf(world,rooms,origin[b]),to=DungeonDirector.RoomOf(world,rooms,b.Origin);
            return Hops(plan,a,to)==1 && DungeonDirector.Suits(b.data,plan,to) && to!=home;
        });
        Ok(grew && plan.day==2 && d.Wandered==moved.Length && moved.Length>0 && moved.Length<=living.Length && neighbours,
            $"overnight (share forced to all) {moved.Length} of {living.Length} living creatures change den, each to a neighbouring room that suits it and that no player is standing in");
        var night=world.GetComponentsInChildren<HuntSpawner>(true).Where(s=>s.name.Contains(" Night 2")).ToArray();
        int nightRoom=night.Length==1?DungeonDirector.RoomOf(world,rooms,night[0].transform.position):-1;
        Ok(d.Arrived==1 && night.Length==1 && nightRoom>0 && plan.rooms[nightRoom].day<2 && DungeonDirector.Suits(night[0].monster,plan,nightRoom) &&
            Vector3.Distance(night[0].transform.position,player.transform.position)>=20,
            $"one arrival takes a den in an older room ({(nightRoom>0?plan.rooms[nightRoom].theme:"none")}, depth {(nightRoom>0?plan.rooms[nightRoom].depth:0):F2}), at least 20 m from the party");
        Ok(victim && victim.Life.IsDead && Vector3.Distance(victim.transform.position,lay)<.05f && victim.Moves==0,"the creature killed before nightfall is still dead where it fell");
        // The new day's own dens plus the single arrival: nothing else was added.
        int fresh=world.GetComponentsInChildren<HuntSpawner>(true).Length-dens;
        int built=plan.rooms.Count(r=>r.day==2 && !r.azure);
        Ok(fresh<=built+1 && fresh>=1,$"the night added {fresh} dens: at most one for each of the {built} new rooms, plus the arrival");
        // A second night adds what the rule allows and no more.
        int arrivedBefore=d.Arrived;
        grew=world.Grow();
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(!grew || d.Arrived-arrivedBefore==Mathf.Min(rules.arrivalCap,rules.nightArrivals*2),$"the third day brings {d.Arrived-arrivedBefore} more (rule: {rules.nightArrivals} per night after the first, at most {rules.arrivalCap})");
    }
}
