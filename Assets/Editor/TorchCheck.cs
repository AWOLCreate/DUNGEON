using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The torch colour language (Phase VIII+ item 77): orange and red for ordinary halls, blue only where a boss is.
//   -executeMethod TorchCheck.Run    prints "TORCH results N checks, M failures"
[InitializeOnLoad]
public static class TorchCheck
{
    const string Key="Dungeon.TorchCheck";
    static IEnumerator job;
    static int checks,fails;
    static TorchCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        // The seed the Tour uses, whose second day holds the throne.
        SessionState.SetInt("Kista.Seed",212);SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("TORCH FAIL "+what);}else Debug.Log("TORCH ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"TORCH results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static Bounds Box(GameObject o)
    {
        var rs=o.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)).ToArray();
        if(rs.Length==0)return new Bounds(o.transform.position,Vector3.zero);
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        for(int i=0;i<20;i++)yield return null;
        var run=RunManager.Instance;var w=KistaWorld.Live;
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        NightProwlers.Enabled=false;
        bool Blue(Light l)=>l.color.b>l.color.r*1.5f && l.color.b>.5f;
        (int orange,int red,int blue,int other) Tally(System.Collections.Generic.IEnumerable<Light> lamps)
        {
            int o=0,r=0,b=0,x=0;
            foreach(var l in lamps)
            {
                var c=l.color;
                if(Blue(l))b++;
                else if(c.r>.7f && c.g<.36f)r++;
                else if(c.r>.7f && c.g>=.36f && c.b<c.r*.75f)o++;
                else x++;
            }
            return (o,r,b,x);
        }
        // Flames only: every torch and brazier fire is an "Embers" light. Item and fixture glows are not flames.
        Light[] Lamps()=>w.GetComponentsInChildren<Light>().Where(l=>l.type!=LightType.Directional && l.name.StartsWith("Embers")).ToArray();
        var day1=Tally(Lamps());
        Debug.Log("TORCH day 1 colours "+string.Join(" | ",Lamps().GroupBy(l=>l.color.ToString("F2")).Select(g=>g.Key+" x"+g.Count()+" "+g.First().name)));
        Ok(w.plan.boss<0 && !w.King,"day 1 has no boss region");
        Ok(day1.blue==0,$"with no boss there is no blue flame anywhere ({day1.orange} orange, {day1.red} red, {day1.blue} blue, {day1.other} other)");
        Ok(day1.orange>0,"the outer ruins burn orange");
        run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;
        Ok(w.plan.boss>=0 && w.King,"the throne generates on day "+run.currentDay);
        if(w.plan.boss<0)yield break;
        var hall=w.Rooms[w.plan.boss];
        var all=Lamps();
        Debug.Log("TORCH day 2 colours "+string.Join(" | ",all.GroupBy(l=>l.color.ToString("F2")).Select(g=>g.Key+" x"+g.Count()+" "+g.First().name)));
        var inside=all.Where(l=>w.InHall(l.transform.position,-1)).ToArray();var outside=all.Except(inside).ToArray();
        var tin=Tally(inside);var tout=Tally(outside);
        Ok(tin.blue>=4,$"the throne hall burns blue ({tin.blue} blue flames)");
        Ok(tout.blue>=1,$"blue flames lead up to it along the approach ({tout.blue} outside the hall)");
        // Every blue flame outside the hall stands on the way in: nearer the hall than three quarters of the way back to the entrance.
        float span=Vector3.Distance(w.Rooms[0].position,hall.position);
        int stray=outside.Count(l=>Blue(l) && Vector3.Distance(l.transform.position,hall.position)>span*.75f);
        Ok(stray==0,$"no blue flame burns far from the boss ({stray} stray; the hall is {span:F0} m from the entrance)");
        Ok(tout.orange>0,$"ordinary halls keep their colours ({tout.orange} orange, {tout.red} red, {tout.other} other outside the hall)");
        // After the fall the hall keeps a state of its own.
        float before=inside.Where(Blue).Sum(l=>l.intensity);
        w.King.Challenge();
        w.King.Life.Invulnerable=false;
        for(int k=0;k<600 && !w.plan.defeated;k++){w.King.Life.TakeDamage(400);yield return null;}
        for(float end=Time.time+6;Time.time<end;)yield return null;
        float now=Lamps().Where(l=>w.InHall(l.transform.position,-1) && Blue(l)).Sum(l=>l.intensity);
        Ok(w.plan.defeated && now<before*.8f,$"after the King falls the blue braziers burn low and stay so (total brightness {before:F0} to {now:F0})");
    }
}
