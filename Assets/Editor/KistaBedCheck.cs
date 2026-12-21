using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Kista's two ambience beds (the person's Overgrown Arches and Blue Torch Halls) and their crossfade as the fires turn blue.
// Batch mode only, in a test copy through Art\Super\sp.ps1:  -executeMethod KistaBedCheck.Run   prints "KBED results N checks, M failures"
[InitializeOnLoad]
public static class KistaBedCheck
{
    const string Key="KistaBed.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static KistaBedCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"KBED ok   ":"KBED FAIL ")+label);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        count=errors=0;
        foreach(var name in new[]{"KistaArches_0","KistaBlue_0","MenuTheme_0"})
        {
            string path="Assets/Resources/Resonance/Beds/"+name+".wav";
            var imp=AssetImporter.GetAtPath(path) as AudioImporter;
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Ok(imp && clip,name+" imported");
            if(!imp || !clip)continue;
            Ok(System.IO.File.ReadAllText(path+".meta").Contains("normalize: 0"),name+": normalise off, so the level set by its script holds");
            Ok(imp.defaultSampleSettings.loadType==AudioClipLoadType.CompressedInMemory,name+": kept compressed in memory ("+imp.defaultSampleSettings.loadType+")");
            Ok(clip.channels==2 && Mathf.Abs(clip.length-(name=="MenuTheme_0"?112:120))<.1f,$"{name}: stereo, full length ({clip.channels} ch, {clip.length:F1} s)");
        }
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetInt("Kista.Seed",7);
        SessionState.SetString(Key,"run");
        SessionState.SetInt(Key+".count",count);SessionState.SetInt(Key+".errors",errors);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(job==null){count=SessionState.GetInt(Key+".count",0);errors=SessionState.GetInt(Key+".errors",0);}
        try
        {
            Time.captureFramerate=0;   // the beds fade on unscaled time: let every clock run at real speed
            if(Time.time>1200)throw new TimeoutException();
            job??=Trial();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        SessionState.EraseInt("Kista.Seed");
        Debug.Log($"KBED results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    // Seconds on the clock the beds fade by (unscaled delta time, summed frame by frame): in batch mode it runs apart from
    // both the game clock and the wall clock.
    static IEnumerable Wait(float seconds){float gone=0;while(gone<seconds){yield return null;gone+=Time.unscaledDeltaTime;}}
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static IEnumerator Trial()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(2))yield return null;
        var world=KistaWorld.Live;var plan=world.plan;var rooms=world.Rooms;
        var cue=Object.FindAnyObjectByType<AudioCuePlayer>();
        Ok(cue,"the cue player is in the dungeon scene");
        if(!cue)yield break;
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var body=player.GetComponent<CharacterController>();
        void Put(Vector3 at){body.enabled=false;player.transform.position=at+Vector3.up*.2f;body.enabled=true;Physics.SyncTransforms();}

        int shallow=Enumerable.Range(1,rooms.Length-1).Where(i=>!plan.rooms[i].azure && plan.rooms[i].theme!="Gate" && plan.rooms[i].depth<.3f)
            .OrderBy(i=>plan.rooms[i].depth).FirstOrDefault();
        Put(rooms[shallow].position);
        foreach(var _ in Wait(12))yield return null;
        var bed=Field<AudioSource>(cue,"bed");var blue=Field<AudioSource>(cue,"blue");
        float want=Field<float>(cue,"blueWant");
        Ok(Field<string>(cue,"bedKey")=="Kista" && bed && bed.clip && bed.clip.name=="KistaArches_0",
            $"in a shallow hall ({plan.rooms[shallow].theme}, depth {plan.rooms[shallow].depth:F2}) the bed is Overgrown Arches ({(bed&&bed.clip?bed.clip.name:"none")})");
        Ok(blue && blue.clip && blue.clip.name=="KistaBlue_0" && want<.3f && bed.volume>blue.volume,
            $"Blue Torch Halls is laid under it, mostly silent: blueness {want:F2}, arches {(bed?bed.volume:0):F3}, blue {(blue?blue.volume:0):F3}");

        // The way to the royal halls: blueness along it, from the shallow hall to the Vigil.
        // The royal halls may not be dug yet on the first day: let the dungeon grow a few nights until they are.
        for(int night=0;night<6 && plan.rooms.FindIndex(r=>r.azure)<0;night++){world.Grow();foreach(var _ in Wait(1.5f))yield return null;plan=world.plan;rooms=world.Rooms;}
        int vigil=plan.rooms.FindIndex(r=>r.theme=="Vigil");
        if(vigil<0)vigil=plan.rooms.FindIndex(r=>r.azure);
        Ok(vigil>0,$"the plan has royal (azure) halls: {(vigil>0?plan.rooms[vigil].theme:"none")} after growing");
        if(vigil<=0)yield break;
        // The approach: the ordinary passages into the hall the royal way leaves from, then that hall, then the royal way.
        var royal=plan.ways.First(w=>w.azure && (w.a==vigil || w.b==vigil));
        int site=royal.a==vigil?royal.b:royal.a;
        var samples=new System.Collections.Generic.List<float>();
        float At(Vector3 local)=>world.Blueness(world.transform.TransformPoint(local)+Vector3.up*1.2f);
        foreach(var w in plan.ways.Where(w=>!w.azure && (w.a==site || w.b==site)))
        {
            var steps=w.b==site?w.steps:w.steps.Reverse().ToArray();
            foreach(var s in steps)samples.Add(At(s));
        }
        samples.Add(world.Blueness(rooms[site].position+Vector3.up*1.2f));
        foreach(var s in royal.a==site?royal.steps:royal.steps.Reverse().ToArray())samples.Add(At(s));
        Debug.Log($"KBED data blueness approaching the {plan.rooms[vigil].theme} through {plan.rooms[site].theme}: "+string.Join(" ",samples.Select(v=>v.ToString("F2"))));
        Ok(samples.Count>0 && samples.Any(v=>v>.05f && v<.95f),"the approach to the royal halls has in-between blueness, so the crossfade is gradual");

        Put(rooms[vigil].position);
        foreach(var _ in Wait(2))yield return null;
        want=Field<float>(cue,"blueWant");
        Ok(want>.99f,$"in the Vigil the fires are all blue: blueness {want:F2}");
        foreach(var _ in Wait(12))yield return null;
        bed=Field<AudioSource>(cue,"bed");blue=Field<AudioSource>(cue,"blue");
        Ok(bed && blue && blue.volume>.08f && bed.volume<.01f,$"after the crossfade Blue Torch Halls carries the hall: arches {(bed?bed.volume:0):F3}, blue {(blue?blue.volume:0):F3}");

        Put(rooms[shallow].position);
        foreach(var _ in Wait(14))yield return null;
        bed=Field<AudioSource>(cue,"bed");blue=Field<AudioSource>(cue,"blue");
        Ok(bed && blue && bed.volume>blue.volume,$"back among the red fires the arches return: arches {(bed?bed.volume:0):F3}, blue {(blue?blue.volume:0):F3}");

        // The title screen plays the menu theme, and starting a game fades it out.
        UnityEngine.SceneManagement.SceneManager.LoadScene(TitleScreen.SceneName);
        foreach(var _ in Wait(6))yield return null;
        bed=Field<AudioSource>(cue,"bed");
        Ok(cue && Field<string>(cue,"bedKey")=="Title" && bed && bed.clip && bed.clip.name=="MenuTheme_0" && bed.loop && bed.spatialBlend==0,
            $"the title plays the menu theme, looping and not placed in the world ({(bed&&bed.clip?bed.clip.name:"none")})");
        Ok(bed && Mathf.Abs(bed.volume-.55f*AudioCuePlayer.MusicLevel)<.01f,$"the theme has faded in to its level: {(bed?bed.volume:0):F3}");
        var music=bed;
        UnityEngine.SceneManagement.SceneManager.LoadScene(TitleScreen.FirstScene);
        while(Field<string>(cue,"bedKey")!="Camp")yield return null;   // timed from the camp's first frame: a load freezes every clock
        yield return null;
        foreach(var _ in Wait(.6f))yield return null;
        float mid=music?music.volume:0;
        foreach(var _ in Wait(1.2f))yield return null;
        Ok(mid>0 && mid<.45f && (!music || music.clip==null || music.clip.name!="MenuTheme_0" || !music.isPlaying || music.volume<=.001f),
            $"starting a game fades the theme out within about 1.2 s (at 0.6 s: {mid:F3})");
        Ok(Field<string>(cue,"bedKey")=="Camp","the camp's own bed takes over");
    }
}
