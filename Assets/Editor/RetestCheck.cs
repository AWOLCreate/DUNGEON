using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Retests of two older systems against the Phase VIII+ wording: how the dungeon grows between days (item 73)
// and sound shaped by the place it comes from (item 138).
//   -executeMethod RetestCheck.Run    prints "RETEST results N checks, M failures"
[InitializeOnLoad]
public static class RetestCheck
{
    const string Key="Dungeon.RetestCheck";
    static IEnumerator job;
    static int checks,fails;
    static RetestCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("RETEST FAIL "+what);}else Debug.Log("RETEST ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"RETEST results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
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
    // The sealed stone door at the edge of what has been found so far.
    static BoxCollider[] Seals(KistaWorld world)
        =>world.GetComponentsInChildren<BoxCollider>().Where(b=>b.name.Contains("Seal") && Mathf.Approximately(b.size.x,4) && Mathf.Approximately(b.size.z,.5f)).ToArray();
    static bool Wet(AudioSource s)=>s && s.GetComponent<AudioReverbFilter>() && s.GetComponent<AudioReverbFilter>().enabled;
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var who=DungeonParty.Local<PlayerAttack>();
        var run=RunManager.Instance;
        var world=KistaWorld.Live;
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        NightProwlers.Enabled=false;

        // ---- Item 138: the place a sound comes from shapes it. ----
        Vector3 outside=who.transform.position;
        Ok(world.Region(outside)==SpaceTone.Outside && !world.Indoors(outside),"the party starts outside, in open air");
        var open=AudioCuePlayer.Play("Stone",outside+who.transform.forward*3,Bus.Footfalls);
        Ok(open && !Wet(open),"a sound made outdoors has no room reflections");
        // Rooms of different character near the start.
        var tones=world.Rooms.Select(r=>(room:r,tone:world.Region(Floor(r)+Vector3.up))).Where(t=>t.tone!=SpaceTone.Outside).ToList();
        var first=tones.First();
        Put(who,Floor(first.room));
        for(int i=0;i<10;i++)yield return null;
        var near=AudioCuePlayer.Play("Stone",Floor(first.room)+Vector3.right*2,Bus.Footfalls);
        Ok(Wet(near),$"a sound made in a {first.tone} room carries that room's reflections (decay {(near?near.GetComponent<AudioReverbFilter>().decayTime:0):F2} s)");
        var ui=AudioCuePlayer.Play("Select",default,Bus.UI);
        Ok(ui && !Wet(ui),"interface sounds stay dry underground");
        // The same listener, a source in open air above: the source decides, not the listener's room.
        Vector3 above=Floor(first.room)+Vector3.up*16;
        var sky=AudioCuePlayer.Play("Stone",above,Bus.Footfalls);
        Ok(world.Region(above)==SpaceTone.Outside && sky && !Wet(sky),"with the listener in a room, a sound from open air nearby stays unreflected: the source's place decides");
        // Two sources of different character heard from one spot keep their own tails.
        var other=tones.FirstOrDefault(t=>t.tone!=first.tone && Vector3.Distance(Floor(t.room),Floor(first.room))<60);
        if(other.room)
        {
            Put(who,Vector3.Lerp(Floor(first.room),Floor(other.room),.5f));
            for(int i=0;i<6;i++)yield return null;
            var a=AudioCuePlayer.Play("Stone",Floor(first.room)+Vector3.up,Bus.Footfalls);
            var b=AudioCuePlayer.Play("Stone",Floor(other.room)+Vector3.up,Bus.Footfalls);
            bool both=a && b;
            Ok(!both || Wet(a) && Wet(b) && !Mathf.Approximately(a.GetComponent<AudioReverbFilter>().decayTime,b.GetComponent<AudioReverbFilter>().decayTime),
                both?$"two sounds heard from one spot keep their own rooms' tails ({first.tone} {a.GetComponent<AudioReverbFilter>().decayTime:F2} s, {other.tone} {b.GetComponent<AudioReverbFilter>().decayTime:F2} s)"
                    :$"({first.tone} and {other.tone} rooms are too far apart to hear both from one spot; not compared)");
        }
        else Ok(true,"(no second kind of room within reach on day 1; tails not compared)");
        KistaWorld.Dry=true;
        var dry=AudioCuePlayer.Play("Stone",Floor(first.room)+Vector3.up,Bus.Footfalls);
        KistaWorld.Dry=false;
        Ok(dry && !Wet(dry),"the clean direct sound can be heard alone (dry switch)");

        // ---- Item 73: new sections are revealed behind a sealed door, overnight, away from the party. ----
        Put(who,outside);
        for(int i=0;i<6;i++)yield return null;
        var seals=Seals(world);
        var halls=world.Rooms.Select(r=>(r,at:r.position,turn:r.rotation)).ToList();
        Ok(seals.Length==1 && seals[0].gameObject.activeInHierarchy,$"the edge of the explored dungeon is a sealed stone door ({seals.Length} found)");
        var seal=seals.Length>0?seals[0]:null;
        Vector3 sealAt=seal?seal.transform.position:default;
        bool blocked=seal && Physics.CheckBox(seal.bounds.center,seal.bounds.extents*.9f,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
        Ok(blocked,"the sealed door is solid; nobody walks through to nothing");
        int day=run.currentDay;
        bool stayed=run.StayOvernightAtCaravan();
        foreach(var _ in TrialWait.Frames(10))yield return null; // frame semantics: Grow() and the day change are synchronous; this lets Destroy and Start run
        world=KistaWorld.Live;
        Ok(stayed && run.currentDay==day+1 && !world.Indoors(who.transform.position),"the dungeon grows while the party sleeps at the caravan, outside its walls");
        Ok(world.Rooms.Length>halls.Count,$"the night reveals new rooms ({halls.Count} to {world.Rooms.Length})");
        Ok(halls.All(h=>h.r && h.r.position==h.at && h.r.rotation==h.turn),"no room that was already there moved or was rebuilt");
        Ok(!seal || !seal.gameObject.activeInHierarchy,"the old sealed door has opened");
        var beyond=world.Rooms.Skip(halls.Count).ToArray();
        var next=Seals(world);
        Ok(run.currentDay>=run.maxDays?next.Length<=1:next.Length==1 && beyond.Length>0,$"a new sealed door closes the new edge ({next.Length} found)");
        // The way through the old door now leads somewhere: the new rooms can be walked to.
        UnityEngine.AI.NavMeshHit to=default,from=default;
        bool path=beyond.Length>0 && UnityEngine.AI.NavMesh.SamplePosition(Floor(beyond[0]),out to,3,UnityEngine.AI.NavMesh.AllAreas) &&
            UnityEngine.AI.NavMesh.SamplePosition(Floor(halls[0].r),out from,3,UnityEngine.AI.NavMesh.AllAreas);
        var route=new UnityEngine.AI.NavMeshPath();
        Ok(path && UnityEngine.AI.NavMesh.CalculatePath(from.position,to.position,UnityEngine.AI.NavMesh.AllAreas,route) && route.status==UnityEngine.AI.NavMeshPathStatus.PathComplete && world.Unreachable==0,
            "the first new room can be walked to from the entrance, and nothing is cut off");
    }
}
