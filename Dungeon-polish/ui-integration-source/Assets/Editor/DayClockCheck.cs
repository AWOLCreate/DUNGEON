using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// The expedition day clock, played in the dungeon.
//   -executeMethod DayClockCheck.Run    prints "CLOCK results N checks, M failures"
[InitializeOnLoad]
public static class DayClockCheck
{
    const string Key="Dungeon.DayClockCheck";
    static IEnumerator job;
    static int checks,fails;
    static DayClockCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        // A fixed world (-clockSeed N, default 212): the unseeded runs failed different checks on different layouts.
        var args=Environment.GetCommandLineArgs();int given=Array.IndexOf(args,"-clockSeed");
        SessionState.SetInt("Kista.Seed",given>=0 && given+1<args.Length?int.Parse(args[given+1]):212);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("CLOCK FAIL "+what);}else Debug.Log("CLOCK ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"CLOCK results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Until(Func<bool> done,float seconds)
    {
        for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end && !done();)yield return null;
    }
    static void Put(PlayerAttack who,Vector3 at)
    {
        var body=who.GetComponent<CharacterController>();
        if(body)body.enabled=false;
        who.transform.position=at;
        if(body)body.enabled=true;
    }
    static Vector3 Floor(Transform room)
        =>Physics.Raycast(room.position+Vector3.up*1.5f,Vector3.down,out var hit,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.point+Vector3.up*.1f:room.position+Vector3.up*.2f;
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var run=RunManager.Instance;var world=KistaWorld.Live;var who=DungeonParty.Local<PlayerAttack>();var life=who.GetComponent<Health>();
        Ok(DayClock.Reading(6)=="6:00 AM" && DayClock.Reading(13.25f)=="1:15 PM" && DayClock.Reading(12)=="12:00 PM" && DayClock.Reading(22)=="10:00 PM" && DayClock.Reading(24)=="12:00 AM" && DayClock.Reading(21.99f)=="9:55 PM",
            $"the face reads in twelve-hour time ({DayClock.Reading(6)}, {DayClock.Reading(13.25f)}, {DayClock.Reading(22)}, {DayClock.Reading(21.99f)})");
        Ok(DayClock.Running && DayClock.Hour<6.2f,$"the day starts at 6 AM in the dungeon ({DayClock.Hour:F3})");
        Ok(Mathf.Abs(DayClock.DayLength-1800)<.01f,"6 AM to 10 PM is thirty real minutes");
        // Real pace.
        DayClock.SetHour(6);
        float t0=Time.time;
        foreach(var _ in Until(()=>Time.time-t0>=3,10))yield return null;
        float passed=Time.time-t0,expected=passed*16/1800;
        Ok(Mathf.Abs(DayClock.Hour-6-expected)<.004f,$"{passed:F2} s of play moved the clock {(DayClock.Hour-6)*60:F2} game minutes (expected {expected*60:F2})");
        Ok(Mathf.Abs(DayClock.RealSecondsLeft-(1800-passed))<3,$"about {DayClock.RealSecondsLeft/60:F1} real minutes remain until 10 PM");
        // Outside and inside.
        var zone=UnityEngine.Object.FindAnyObjectByType<CaravanZone>();
        Ok(!DayClock.Underground && !world.Indoors(who.transform.position),"the player arrives outside");
        Ok(zone && !world.Indoors(zone.transform.position),"the caravan is outside");
        int inside=world.Rooms.Count(r=>world.Indoors(r.position+Vector3.up));
        Ok(inside==world.Rooms.Length && inside>0,$"every room counts as underground ({inside} of {world.Rooms.Length})");
        // Distant calls: a real creature out of earshot is heard faintly from its direction.
        var home=who.transform.position;
        Put(who,Floor(world.Rooms[0]));
        yield return null;yield return null;
        var ear=Camera.main.transform.position;
        var everyone=UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var dens=UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        int far=dens.Count(d=>d.monster && d.enabled && !d.Complete && (d.transform.position-ear).magnitude>DistantCalls.Earshot+2 && (d.transform.position-ear).magnitude<=140);
        int calls=DistantCalls.Calls;
        bool called=DistantCalls.Call();
        Ok(far>0 && called && DistantCalls.Calls==calls+1 && Mathf.Abs((DistantCalls.LastFrom-ear).magnitude-(DistantCalls.Earshot-3))<.5f,
            $"with {far} dens out of earshot, one is heard from the edge of hearing ({DistantCalls.LastCall}, {(DistantCalls.LastFrom-ear).magnitude:F1} m away)");
        Ok(Mathf.Approximately(DistantCalls.Interval(12,0),55) && DistantCalls.Interval(22,0)<26 && DistantCalls.Interval(22,0)>DistantCalls.Interval(22,2) && DistantCalls.Interval(22,9)>=16,
            $"calls come every {DistantCalls.Interval(12,0):F0} s at midday, {DistantCalls.Interval(22,0):F0} s at nightfall, {DistantCalls.Interval(22,2):F0} s on a third night");
        foreach(var m in everyone)if(m)UnityEngine.Object.Destroy(m.gameObject);
        foreach(var d in dens)if(d)UnityEngine.Object.Destroy(d.gameObject);
        yield return null;yield return null;
        Ok(!DistantCalls.Call() && DistantCalls.Calls==calls+1,"with nothing alive the dungeon is silent");
        Put(who,home);
        yield return null;
        // Night prowlers: from 7 PM a few creatures come up outside.
        DayClock.Rate=1;DayClock.SetHour(18.9f);
        foreach(var _ in Until(()=>false,1.5f))yield return null;
        float night=ExpeditionModifiers.Live.nightDanger;int dusk=Mathf.RoundToInt(2*night),dark=Mathf.RoundToInt(4*night);string mods=string.Join(", ",ExpeditionModifiers.Active.Select(m=>m.name));
        Ok(NightProwlers.Out==0 && NightProwlers.Cap(18.9f)==0 && NightProwlers.Cap(19)==dusk && NightProwlers.Cap(22)==dark,$"before 7 PM nothing prowls; at most {dusk} before nightfall and {dark} after (two and four, times the expedition's night danger {night:F2}: {mods})");
        DayClock.SetHour(19.02f);
        foreach(var _ in Until(()=>NightProwlers.Out>=1,6))yield return null;
        var first=NightProwlers.Prowlers.FirstOrDefault(m=>m);
        float gap=first?(first.transform.position-who.transform.position).magnitude:-1;
        Ok(first && NightProwlers.Out==1 && gap>=NightProwlers.Nearest-1 && !world.Indoors(first.transform.position) && (first.transform.position-zone.transform.position).magnitude>=NightProwlers.CaravanClear-1,
            $"at 7 PM one creature arrives outside, {gap:F0} m from the player and clear of the caravan");
        foreach(var _ in Until(()=>false,1.5f))yield return null;
        Ok(NightProwlers.Out==1,"no second arrival until three quarters of an hour later");
        DayClock.SetHour(22.5f);
        foreach(var _ in Until(()=>NightProwlers.Out>=2,6))yield return null;
        int arrived=NightProwlers.Arrived;
        for(int k=0;k<8;k++)NightProwlers.Arrive();
        foreach(var m in NightProwlers.Prowlers)if(m)m.enabled=false;
        Ok(NightProwlers.Out>=2 && NightProwlers.Prowlers.All(m=>!m || !world.Indoors(m.transform.position)),$"after nightfall more come, all outside ({NightProwlers.Out} out)");
        NightProwlers.Enabled=false;
        DayClock.NewDay();
        foreach(var _ in Until(()=>NightProwlers.Out==0,3))yield return null;
        yield return null;
        Ok(NightProwlers.Out==0 && UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).Length==0,"at dawn the prowlers are gone");
        // A day spent outside: warnings, nightfall, no harm.
        int day=run.currentDay,danger=run.expeditionDangerLevel,hp=life.CurrentHealth,warned=DayClock.Warnings;
        DayClock.SetHour(19.9f);DayClock.Rate=400;
        foreach(var _ in Until(()=>DayClock.Hour>=20.05f,8))yield return null;
        Ok(DayClock.Warnings==warned+1 && DayClock.Warning.StartsWith("Dusk"),$"8 PM warns of dusk (\"{DayClock.Warning}\")");
        foreach(var _ in Until(()=>DayClock.Hour>=21.05f,8))yield return null;
        Ok(DayClock.Warnings==warned+2 && DayClock.Warning.Contains("One hour"),$"9 PM warns (\"{DayClock.Warning}\")");
        foreach(var _ in Until(()=>DayClock.Hour>=21.55f,8))yield return null;
        Ok(DayClock.Warnings==warned+3 && DayClock.Warning.Contains("half an hour"),$"9:30 PM warns (\"{DayClock.Warning}\")");
        foreach(var _ in Until(()=>DayClock.Hour>=22.05f,8))yield return null;
        Ok(DayClock.Night && !DayClock.Benighted && DayClock.Warning.Contains("Rest in the caravan"),$"10 PM outside offers the caravan or camp (\"{DayClock.Warning}\")");
        foreach(var _ in Until(()=>DayClock.Hour>=24,12))yield return null;
        foreach(var _ in TrialWait.Seconds(1f))yield return null; // holding at midnight is proved over a second of play, not 30 frames (0.05 s at 600 fps)
        Ok(Mathf.Approximately(DayClock.Hour,24) && run.currentDay==day && life.CurrentHealth==hp && DayClock.CarriedOut==0,$"outside, the clock holds at midnight and nothing is taken (hour {DayClock.Hour:F2}, hp {life.CurrentHealth}/{hp})");
        // A night at the caravan starts the next day at dawn.
        DayClock.Rate=1;
        bool stayed=run.StayOvernightAtCaravan();
        yield return null;yield return null;
        Ok(stayed && run.currentDay==day+1 && DayClock.Hour<6.1f && DayClock.Warning=="",$"staying overnight starts day {run.currentDay} at {DayClock.Reading(DayClock.Hour)}");
        // Underground at nightfall.
        world=KistaWorld.Live;
        day=run.currentDay;danger=run.expeditionDangerLevel;
        life.RestoreFullHealth();hp=life.CurrentHealth;
        Put(who,Floor(world.Rooms[Mathf.Min(1,world.Rooms.Length-1)]));
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        DayClock.SetHour(21.95f);DayClock.Rate=30;
        yield return null;
        Ok(DayClock.Underground && !DayClock.Benighted,"a player in the halls before 10 PM is underground but unharmed");
        int drained=DayClock.Drained;
        // The dark warning is watched for throughout: a hidden modifier found underground (Forsaken, seed 212) tells its own line after it.
        string darkSaid="";
        foreach(var _ in Until(()=>{if(DayClock.Warning.Contains("dark"))darkSaid=DayClock.Warning;return DayClock.Drained-drained>=3 || DayClock.CarriedOut>0;},20))yield return null;
        Ok(DayClock.Benighted && darkSaid!="" && life.CurrentHealth<hp && life.CurrentHealth>=1 && !life.IsDead,$"after 10 PM underground the dark wears the player down ({hp} to {life.CurrentHealth}, \"{darkSaid}\", now \"{DayClock.Warning}\")");
        // Walking out ends it.
        int held=life.CurrentHealth;
        Put(who,zone.transform.position+Vector3.up*.3f);
        DayClock.Rate=1;
        yield return null;yield return null;
        int after=DayClock.Drained;
        foreach(var _ in Until(()=>false,1.2f))yield return null;
        Ok(!DayClock.Benighted && DayClock.Drained==after,$"back outside, the draining stops ({held} hp kept {life.CurrentHealth})");
        // Still underground at midnight.
        Put(who,Floor(world.Rooms[Mathf.Min(1,world.Rooms.Length-1)]));
        life.TakeDamage(Mathf.Max(0,life.CurrentHealth-9));
        int low=life.CurrentHealth;
        DayClock.SetHour(23.9f);DayClock.Rate=120;
        foreach(var _ in Until(()=>DayClock.CarriedOut>0,15))yield return null;
        DayClock.Rate=1; // at once: a test rate of 120 runs the new dawn on by a game hour per real second (a hitch frame after the night's growth moved it past 6:12 and failed the dawn check, QC05/QC111)
        for(int i=0;i<5;i++)yield return null;
        world=KistaWorld.Live;
        Ok(DayClock.CarriedOut==1 && run.currentDay==day+1 && run.expeditionDangerLevel==danger+1,$"at midnight the player is carried out: day {day} to {run.currentDay}, danger {danger} to {run.expeditionDangerLevel}");
        Ok(SceneManager.GetActiveScene().name=="DungeonScene" && !world.Indoors(who.transform.position) && (who.transform.position-zone.transform.position).magnitude<6,$"and wakes at the caravan ({(who.transform.position-zone.transform.position).magnitude:F1} m from it)");
        Ok(DayClock.Hour<6.2f && life.CurrentHealth<=low && !life.IsDead && DayClock.Warning.Contains("No rest"),$"at dawn ({DayClock.Reading(DayClock.Hour)}), with no recovery ({low} to {life.CurrentHealth} hp, \"{DayClock.Warning}\")");
        // No night left to spend: carried to camp.
        DayClock.Rate=1;
        run.currentDay=run.maxDays;
        yield return null;yield return null;
        Put(who,Floor(world.Rooms[0]));
        DayClock.SetHour(23.95f);DayClock.Rate=120;
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="CampScene",25))yield return null;
        for(int i=0;i<10;i++)yield return null;
        Ok(SceneManager.GetActiveScene().name=="CampScene" && DayClock.CarriedOut==2,$"on the last day the player is carried back to camp ({SceneManager.GetActiveScene().name})");
        Ok(!DayClock.Running && !DayClock.Benighted,"the clock does not run at camp");
        DayClock.Rate=1;
    }
}
