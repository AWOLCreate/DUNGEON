using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Night prowlers actually hunt: one that comes up outside finds a player standing in the open and attacks.
//   -executeMethod ProwlCheck.Run    prints "PROWL results N checks, M failures"
[InitializeOnLoad]
public static class ProwlCheck
{
    const string Key="Dungeon.ProwlCheck";
    static IEnumerator job;
    static int checks,fails;
    static ProwlCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("PROWL FAIL "+what);}else Debug.Log("PROWL ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"PROWL results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var who=DungeonParty.Local<PlayerAttack>();var life=who.GetComponent<Health>();
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        life.Invulnerable=true;
        // Out on open ground, off the caravan.
        {
            var zone=UnityEngine.Object.FindAnyObjectByType<CaravanZone>();
            Vector3 centre=zone?zone.transform.position:who.transform.position;
            for(int turn=0;turn<12;turn++)
            {
                var spot=centre+Quaternion.Euler(0,turn*30,0)*Vector3.forward*20;
                if(!UnityEngine.AI.NavMesh.SamplePosition(spot,out var open,2,UnityEngine.AI.NavMesh.AllAreas) || KistaWorld.Live.Indoors(open.position))continue;
                var body=who.GetComponent<CharacterController>();
                if(body)body.enabled=false;who.transform.position=open.position+Vector3.up*.05f;if(body)body.enabled=true;
                break;
            }
        }
        yield return null;
        NightProwlers.Enabled=false;
        DayClock.Rate=0;DayClock.SetHour(19.2f);
        yield return null;
        Ok(NightProwlers.Arrive() && NightProwlers.Out==1,"a prowler comes up outside");
        var foe=NightProwlers.Prowlers.FirstOrDefault(m=>m);
        float start=foe?Vector3.Distance(foe.transform.position,who.transform.position):-1,closest=start,t0=Time.time,noticed=-1,struck=-1;
        var states=new System.Collections.Generic.List<string>();
        for(float end=Time.time+90;Time.time<end && foe && struck<0;)
        {
            yield return null;
            if(!foe)break;
            closest=Mathf.Min(closest,Vector3.Distance(foe.transform.position,who.transform.position));
            if(noticed<0 && foe.Target==life)noticed=Time.time-t0;
            if(foe.State==HuntState.Prepare || foe.State==HuntState.Active)struck=Time.time-t0;
            string st=foe.State.ToString();
            if(states.Count==0 || states[states.Count-1]!=st)states.Add(st);
        }
        Debug.Log("PROWL states "+string.Join(" > ",states.Take(40))+$"   on navmesh {(foe?UnityEngine.AI.NavMesh.SamplePosition(foe.transform.position,out _,1,UnityEngine.AI.NavMesh.AllAreas):false)} player on navmesh {UnityEngine.AI.NavMesh.SamplePosition(who.transform.position,out _,1.5f,UnityEngine.AI.NavMesh.AllAreas)}");
        Ok(noticed>=0,$"it notices the player ({noticed:F1} s, from {start:F0} m)");
        Ok(closest<4.5f,$"it closes in (nearest {closest:F1} m)");
        Ok(struck>=0,$"it attacks ({struck:F1} s after arriving)");
    }
}
