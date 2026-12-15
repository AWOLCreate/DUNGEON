using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 32 (spec 166): Hollowdeep's acoustic profiles. A generated Hollowdeep grown over three nights:
// passages sound like narrow tunnels, rooms like their region (shored works, crystal hollows, foundry, excavation),
// lift rooms like shafts, engine rooms like machinery; the profile comes from where the sound starts, not where the
// listener stands; every profile differs; the Kista keeps its own eight.
//   -executeMethod AcousticCheck.Run   prints "ACOUSTIC results N checks, M failures"
[InitializeOnLoad]
public static class AcousticCheck
{
    const string Key="Dungeon.AcousticCheck";
    static int checks,fails;
    static IEnumerator job;
    static AcousticCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("ACOUSTIC FAIL "+what);}else Debug.Log("ACOUSTIC ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"ACOUSTIC results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in Wait(3))yield return null;
        // Replace the scene's Kista with a Hollowdeep, the way the expansion check does.
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        var w=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        foreach(var _ in Wait(3))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        me.GetComponent<Health>().ConfigureState(9000,9000,false);
        Ok(w.plan.rooms.Any(r=>r.region=="works"),$"the dungeon is Hollowdeep ({w.plan.rooms[0].region})");
        for(int n=0;n<3 && w.Grow();n++)foreach(var _ in Wait(1.5f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        var rooms=w.Rooms;
        var tones=new Dictionary<SpaceTone,int>();
        for(int i=0;i<rooms.Length;i++){var t=w.Region(rooms[i].position+Vector3.up*1.2f);tones[t]=tones.TryGetValue(t,out var c)?c+1:1;}
        Debug.Log("ACOUSTIC rooms by tone: "+string.Join(", ",tones.Select(k=>k.Key+" "+k.Value)));
        Ok(tones.Keys.All(t=>t>=SpaceTone.Tunnel),"every Hollowdeep room takes a Hollowdeep profile");
        Ok(tones.Keys.Count>=4,$"rooms differ by what they are ({tones.Keys.Count} profiles among {rooms.Length} rooms)");
        // Each room's profile follows its contents and region.
        bool fits=true;string bad="";
        for(int i=0;i<rooms.Length;i++)
        {
            var r=w.plan.rooms[i];var t=w.HollowTone(i);
            var expected=i==w.plan.boss?SpaceTone.Arena:t==SpaceTone.Shaft||t==SpaceTone.Machine?t:
                r.region switch{"hollows"=>SpaceTone.Crystal,"foundry"=>SpaceTone.Foundry,"below"=>SpaceTone.Excavation,_=>SpaceTone.Chamber};
            if(t!=expected){fits=false;bad+=$" {i}:{r.region}->{t}";}
        }
        Ok(fits,"room profiles follow the boss arena, lifts, engines and depth regions"+bad);
        if(MineLift.All.Count>0)Ok(w.Region(MineLift.All[0].transform.position+Vector3.up*1.2f)==SpaceTone.Shaft,"a lift's room is a shaft");
        var engine=UnityEngine.Object.FindObjectsByType<MineEngine>().FirstOrDefault();
        if(engine)Ok(w.Region(engine.transform.position+Vector3.up*1.2f)==SpaceTone.Machine,"an engine's room is a mechanical chamber");
        // A passage between two rooms.
        var way=w.plan.ways.FirstOrDefault(x=>x.steps.Length>=2);
        var mid=w.transform.TransformPoint((way.steps[0]+way.steps[1])*.5f)+Vector3.up*1.2f;
        Ok(w.Region(mid)==SpaceTone.Tunnel,$"a passage is a mining tunnel ({w.Region(mid)})");
        // The source decides the profile: listener in the first room, sounds played in rooms of different kinds.
        var cam=me.GetComponent<PlayerAttack>().playerCamera;
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=rooms[0].position+Vector3.up*.2f;cc.enabled=true;
        yield return null;
        int heard=0;bool right=true;
        bool Matches(AudioSource src,SpaceTone t)
        {
            var fx=src?src.GetComponent<AudioReverbFilter>():null;
            var want=StoneResponse.For(w.Biome.responses,t);
            bool ok=fx && fx.enabled && Mathf.Abs(fx.decayTime-want.decay)<.01f;
            if(!ok)Debug.Log($"ACOUSTIC {t}: filter {(fx?fx.decayTime:-1)} want {want.decay}");
            return ok;
        }
        void Stand(Vector3 p){cc.enabled=false;me.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
        foreach(var t in tones.Keys)
        {
            int i=Enumerable.Range(0,rooms.Length).First(k=>w.Region(rooms[k].position+Vector3.up*1.2f)==t);
            Stand(rooms[i].position+Vector3.up*.2f+Vector3.right*1.5f);
            yield return null;
            var s=AudioCuePlayer.Play("PickStrike",rooms[i].position+Vector3.up*1.2f,Bus.Environment,.01f);
            if(!s)continue;
            heard++;right&=Matches(s,t);
        }
        // Heard from another kind of room: the profile is still the source's.
        foreach(var _ in Wait(1.5f))yield return null; // no more than four of one sound at once
        bool crossed=false;
        for(int a=0;a<rooms.Length && !crossed;a++)for(int b=0;b<rooms.Length && !crossed;b++)
        {
            var ta=w.Region(rooms[a].position+Vector3.up*1.2f);var tb=w.Region(rooms[b].position+Vector3.up*1.2f);
            if(ta==tb || Vector3.Distance(rooms[a].position,rooms[b].position)>30)continue;
            Stand(rooms[a].position+Vector3.up*.2f);
            yield return null;
            var s=AudioCuePlayer.Play("PickStrike",rooms[b].position+Vector3.up*1.2f,Bus.Environment,.01f);
            if(!s)continue;
            crossed=true;
            Ok(Matches(s,tb),$"a sound from a {tb} heard by a listener in a {ta} keeps the {tb} profile");
        }
        Ok(crossed,"a listener can hear a neighbouring room of another kind");
        Ok(heard>=4 && right,$"a sound takes the profile of the room it starts in ({heard} rooms)");
        var all=StoneResponse.Hollowdeep();
        Ok(all.Length==8 && all.Select(r=>r.decay).Distinct().Count()==8,"the eight Hollowdeep profiles all differ");
        Ok(all.All(r=>r.tail<=-1600 && r.early<=-1250),"the direct sound stays clear (reflections and tails kept below it)");
        Ok(StoneResponse.For(StoneResponse.Defaults(),SpaceTone.Throne).decay==StoneResponse.Defaults()[7].decay && StoneResponse.For(StoneResponse.Defaults(),SpaceTone.Tunnel).decay==all[0].decay,
            "the Kista keeps its eight; Hollowdeep's come after them");
    }
}
