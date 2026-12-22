using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase IX M6: dynamic events in a generated dungeon.
//   Unity -batchmode -executeMethod PhaseIXField.Events   (seed 7; Events2 seed 11, Events3 seed 23)
public static partial class PhaseIXField
{
    public static void Events()=>Begin("events",7);
    public static void Events2()=>Begin("events",11);
    public static void Events3()=>Begin("events",23);
    static IEnumerator EventRun()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;
        var tune=EventTuning.Live;
        tune.enabled=false;
        SenseTuning.Live.hearing=false;
        PressureTuning.Live.drawEvery=99999;
        var dens=world.GetComponentsInChildren<HuntSpawner>();
        foreach(var den in dens)den.triggerDistance=.01f;
        int nights=0,undone=0;
        void Heard(string text,string trace,LogType kind){if(text.Contains("rolled back"))undone++;}
        Application.logMessageReceived+=Heard;
        for(int night=0;night<2;night++){if(world.Grow())nights++;foreach(var _ in Wait(1.5f))yield return null;}
        foreach(var _ in Wait(1.5f))yield return null;
        var plan=world.plan;var rooms=world.Rooms;
        var ev=DungeonEvents.Live;var gloom=DungeonDarkness.Live;var director=DungeonDirector.Live;
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var body=player.GetComponent<CharacterController>();
        var life=player.GetComponent<Health>();
        life.ConfigureState(900,900,false);
        void Put(Vector3 at){body.enabled=false;player.transform.position=at+Vector3.up*.2f;body.enabled=true;Physics.SyncTransforms();}
        int Room(Vector3 at)=>DungeonDirector.RoomOf(world,rooms,at);
        var g=new List<int>[plan.rooms.Count];
        for(int i=0;i<g.Length;i++)g[i]=new();
        foreach(var w in plan.ways){g[w.a].Add(w.b);g[w.b].Add(w.a);}
        bool Whole()
        {
            var path=new NavMeshPath();
            for(int i=1;i<rooms.Length;i++)if(!NavMesh.CalculatePath(rooms[0].position,rooms[i].position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
            return true;
        }

        // --- The framework ------------------------------------------------------------------------------------
        var kinds=(DungeonEventKind[])System.Enum.GetValues(typeof(DungeonEventKind));
        Ok(kinds.Length==7 && kinds.All(k=>tune.For(k)!=null && tune.For(k).title!="" && tune.For(k).weight>0 && tune.For(k).most>0 && tune.For(k).cooldown>0) && ev && ev.Active.Count==0 && ev.History.Count==0,
            $"seed {plan.seed}, {rooms.Length} rooms: seven events, two of them the Drowned Cathedral's, are defined as data (weight, cooldown, most per expedition, duration, threat, depth, biome), and none has happened with the director switched off");
        var hunt=tune.For(DungeonEventKind.Hunt);
        Ok(!ev.Eligible(hunt,hunt.threat-1) && ev.Eligible(hunt,hunt.threat) && !ev.Eligible(new DungeonEventDefinition{kind=DungeonEventKind.Hunt,biome="nowhere"},99),
            $"an event needs its threat ({hunt.threat}) and its biome before it is considered");

        // --- The Blackout -------------------------------------------------------------------------------------
        // The player stands in an ordinary lit room a few rooms in.
        int stand=Enumerable.Range(1,rooms.Length-1).First(i=>DungeonDarkness.Eligible(plan,i) && !gloom.Dark.Contains(i) && plan.rooms[i].theme!="Treasury");
        Put(rooms[stand].position);
        foreach(var _ in Wait(.5f))yield return null;
        var embers=world.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Embers").ToArray();
        int litBefore=embers.Count(l=>l.gameObject.activeSelf);
        var blackout=tune.For(DungeonEventKind.Blackout);float keepSeconds=blackout.duration;blackout.duration=4;
        var b1=ev.Begin(DungeonEventKind.Blackout);
        yield return null;
        int litDuring=embers.Count(l=>l.gameObject.activeSelf);
        var royal=world.Flames.Where(f=>f.hue==2).Select(f=>f.at).ToArray();
        bool blueSafe=embers.Where(l=>royal.Any(p=>(p-l.transform.position).sqrMagnitude<.01f)).All(l=>l.gameObject.activeSelf);
        bool nearby=b1!=null && (b1.room==stand || g[stand].Contains(b1.room));
        bool running=ev.Running(DungeonEventKind.Blackout);
        foreach(var _ in Wait(5))yield return null;
        int litAfter=embers.Count(l=>l.gameObject.activeSelf);
        Ok(b1!=null && nearby && litDuring<litBefore && blueSafe && running && !ev.Running(DungeonEventKind.Blackout) && litAfter==litBefore && !gloom.Dark.Contains(b1.room),
            $"the Blackout takes the party's room or one beside it (room {b1?.room}, {b1?.subject} out), leaves every azure brazier burning, and after its time the fires catch again ({litBefore} lit, {litDuring} during, {litAfter} after)");
        blackout.duration=keepSeconds;

        // --- The Forgotten Passage ----------------------------------------------------------------------------
        Put(rooms[0].position);
        foreach(var _ in Wait(.3f))yield return null;
        int sealedBefore=Interactable.All.Count(t=>t is DungeonGate gt && gt.mechanismOnly && !gt.IsOpen || t is SecretCache c && !c.Found);
        var p1=ev.Begin(DungeonEventKind.Passage);
        foreach(var _ in Wait(2))yield return null;
        var opened=p1==null?null:Interactable.All.FirstOrDefault(t=>t.id==p1.subject);
        bool gave=opened is DungeonGate og && og.IsOpen || opened is SecretCache oc && oc.Found;
        float away=opened?Vector3.Distance(opened.transform.position,player.transform.position):0;
        Ok(sealedBefore==0?p1==null:p1!=null && gave && away>=tune.clear && opened.State!=0 && Whole(),
            sealedBefore==0?"with nothing sealed in this dungeon the Forgotten Passage declines to happen":
            $"the Forgotten Passage opens something that was sealed ({p1?.subject}, {away:F0} m from the party, of {sealedBefore} sealed things), out of sight, and its new state is remembered");

        // --- The Awakening ------------------------------------------------------------------------------------
        var shrines=Interactable.All.OfType<Shrine>().ToArray();
        float[] risks=shrines.Select(s=>s.risk).ToArray();
        var a1=ev.Begin(DungeonEventKind.Awakening);
        yield return null;
        var woke=a1==null?null:shrines.FirstOrDefault(s=>s.id==a1.subject);
        if(shrines.Length==0)Ok(a1==null,"with no shrine in this dungeon the Awakening declines to happen");
        else
        {
            float was=risks[System.Array.IndexOf(shrines,woke)];
            bool told=woke && woke.Awake && !woke.Spent && woke.risk>was && woke.risk<=.5f && woke.Clue.Contains("woken") && (woke.State&2)!=0 && shrines.Count(s=>s.Awake)==1;
            // It is a choice: nothing happens to the party until someone kneels, and kneeling can never kill.
            int hpBefore=life.CurrentHealth;
            Put(woke.transform.position+woke.transform.forward*1.4f);
            foreach(var _ in Wait(.3f))yield return null;
            bool untouched=life.CurrentHealth==hpBefore && woke.Outcome==0;
            bool knelt=woke.Use(player);
            yield return null;
            Ok(told && untouched && knelt && woke.Spent && woke.Outcome!=0 && !life.IsDead,
                $"the Awakening wakes one shrine ({woke.id}): it says so, its risk rises from {was:P0} to {woke.risk:P0} (never past 50%), nothing happens until someone kneels, and kneeling {(woke.Outcome>0?"gave":"took")} without killing");
        }

        // --- The Collapse -------------------------------------------------------------------------------------
        Put(rooms[0].position);
        foreach(var _ in Wait(.3f))yield return null;
        var spare=plan.ways.Where(w=>DungeonEvents.Spare(plan,w,ev.Blocked)).ToArray();
        // Removing any way that is the only way to a room must be refused by the rule itself.
        var leaf=plan.ways.FirstOrDefault(w=>g[w.b].Count==1 || g[w.a].Count==1);
        Ok(leaf==null || !DungeonEvents.Spare(plan,leaf,ev.Blocked),$"a way that is the only way into a room is never a candidate ({plan.ways.Count} ways, {spare.Length} could fall without cutting a room off)");
        var collapse=tune.For(DungeonEventKind.Collapse);float keepDepth=collapse.depth;collapse.depth=0;
        var c1=ev.Begin(DungeonEventKind.Collapse);
        foreach(var _ in Wait(1))yield return null;
        if(c1==null)
        {
            bool none=!plan.ways.Any(w=>!w.azure && DungeonEvents.Spare(plan,w,ev.Blocked) && w.a!=0 && w.b!=0 && w.a!=plan.boss && w.b!=plan.boss);
            Ok(none && ev.Rubble.Count==0 && Whole(),"no way in this dungeon can fall without cutting something off (or all of them start at the party's feet): the Collapse declines, and every room is still within reach");
        }
        else
        {
            var way=plan.ways.First(w=>w.id==c1.subject);
            var pile=ev.Rubble.FirstOrDefault();
            float near=pile?Vector3.Distance(pile.transform.position,player.transform.position):0;
            // Shut: a body cannot pass through the middle of it.
            bool wall=pile && Physics.Linecast(pile.transform.position+Vector3.up*1.2f-pile.transform.forward*3,pile.transform.position+Vector3.up*1.2f+pile.transform.forward*3,~0,QueryTriggerInteraction.Ignore);
            var again=ev.Begin(DungeonEventKind.Collapse);
            Ok(pile && ev.Blocked.Contains(way.id) && near>=tune.clear && wall && Whole() && ev.Refused==0 && again==null && way.a!=Room(player.transform.position) && way.b!=Room(player.transform.position),
                $"the Collapse blocks way {way.id} between rooms {way.a} and {way.b}, {near:F0} m from the party, with rubble a body cannot pass; every room can still be walked to from the entrance, and it happens once only");
            Put(pile.transform.position-pile.transform.forward*9);
            foreach(var _ in Wait(.8f))yield return null;
            CombatLabCheck.Capture(player.playerCamera,$"Hunt/Event_Collapse_seed{plan.seed}",pile.transform.position+Vector3.up*1.5f,50,9f);
            Put(rooms[0].position);
            bool grew=world.Grow();
            foreach(var _ in Wait(2))yield return null;
            rooms=world.Rooms;plan=world.plan;
            Ok(undone==0 && Whole(),$"with the rubble lying there the dungeon {(grew?"grew another night":"was asked to grow")} and no night was undone");
        }
        collapse.depth=keepDepth;

        // --- The Hunt -----------------------------------------------------------------------------------------
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=0;
        Put(rooms[0].position);
        foreach(var _ in Wait(3))yield return null;
        g=new List<int>[plan.rooms.Count];
        for(int i=0;i<g.Length;i++)g[i]=new();
        foreach(var w in plan.ways){g[w.a].Add(w.b);g[w.b].Add(w.a);}
        tune.huntStep=5;
        var h1=ev.Begin(DungeonEventKind.Hunt);
        if(h1==null)Ok(!Living().Any(m=>m.data.tribe!=Tribe.Scavenger && !m.Target && Hops(plan,Room(m.Origin),0)>=2),"with no Hound or Brute idle two rooms off, the Hunt declines to happen");
        else
        {
            var hunter=h1.hunter;
            int from=Hops(plan,Room(hunter.Origin),0);
            float seen=Vector3.Distance(hunter.transform.position,player.transform.position);
            float jump=0;var lastAt=hunter.transform.position;int nearest=from;
            float until=Time.time+70;
            while(Time.time<until && hunter && !hunter.Life.IsDead && !hunter.Target && nearest>0)
            {
                jump=Mathf.Max(jump,Vector3.Distance(hunter.transform.position,lastAt));lastAt=hunter.transform.position;
                nearest=Mathf.Min(nearest,Hops(plan,Room(hunter.transform.position),0));
                yield return null;
            }
            Ok(hunter.data.tribe!=Tribe.Scavenger && from>=2 && seen>=tune.clear && nearest<from && jump<.6f,
                $"the Hunt sets a {h1.subject} that was {from} rooms and {seen:F0} m away walking toward the party: it has come to {nearest} room(s) off{(hunter.Target?" and found them":"")}, on foot the whole way (largest step in a frame {jump:F2} m)");
            if(hunter)Object.Destroy(hunter.gameObject);
        }

        // --- Left to itself -----------------------------------------------------------------------------------
        // The director asks the threat director first, and leaves the dungeon alone after an event.
        foreach(var m in Living())Object.Destroy(m.gameObject);
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.enabled=false;
        yield return null;
        director.Restart();
        int had=ev.History.Count;
        float uneasy=DirectorTuning.Live.uneasy;
        DirectorTuning.Live.uneasy=9999;
        tune.quiet=0;tune.every=.5f;tune.chance=1;tune.rest=6;tune.enabled=true;
        // Fresh counts, as on a new expedition, without touching what lies in the world.
        foreach(var e in tune.events){e.most+=5;e.cooldown=0;e.threat=0;e.depth=0;e.duration=Mathf.Min(e.duration,2);}
        Put(rooms[stand].position);
        foreach(var _ in Wait(4))yield return null;
        bool held=ev.History.Count==had;
        DirectorTuning.Live.uneasy=0;
        float t0=Time.time;
        while(Time.time<t0+8 && ev.History.Count==had)yield return null;
        float first=Time.time-t0;int one=ev.History.Count-had;
        foreach(var _ in Wait(3))yield return null;
        int soon=ev.History.Count-had;
        foreach(var _ in Wait(8))yield return null;
        int later=ev.History.Count-had;
        DirectorTuning.Live.uneasy=uneasy;tune.enabled=false;
        Ok(held && one==1 && soon==1 && later>=2 && Whole(),
            $"left to itself: nothing while the threat director says the moment is wrong; then an event ({(ev.History.Count>had?ev.History[had].rule.title:"none")}) within {first:F1}s, none in the rest it is owed, and another after ({later} in all); every room still within reach");
        Application.logMessageReceived-=Heard;
        Ok(undone==0 && !life.IsDead,"no night was undone and nobody died of an event");
    }
}
