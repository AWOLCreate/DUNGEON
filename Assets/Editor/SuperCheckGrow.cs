using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Super-prompt section 51 (dungeon-qa): the ruins grow overnight on every seed (R51A.41). For each seed of -superSeeds
// (default a sweep that includes 50503043, the seed EvidenceCheck drew in QA pass 5 when its night rolled back) the dungeon
// is built for that seed and grown twice through KistaWorld.Grow (day 1 -> 2 -> 3), as RunManager.StayOvernightAtCaravan
// does. Each growth must succeed with no section left unreachable; a rollback is reported with the rooms it named.
//   -executeMethod SuperCheck.Grow [-superSeeds 50503043,1,2,...]   (DungeonScene)   prints "SUPER results N checks, M failures"
public static partial class SuperCheck
{
    public static void Grow()=>Begin("grow",Dungeon);
    static IEnumerator<object> GrowRun()
    {
        var seeds=Arg("-superSeeds","50503043,1,2,3,4,5,6,7,8,9,10,11,12,212").Split(',').Select(int.Parse).ToList();
        var heard=new List<string>();
        void Hear(string text,string stack,LogType type){if(text.StartsWith("VI inaccessible") || text.StartsWith("Kista growth rolled back"))heard.Add(text.Split('\n')[0]);}
        Application.logMessageReceived+=Hear;
        try
        {
            foreach(int seed in seeds)
            {
                SessionState.SetInt("Kista.Seed",seed);
                var old=KistaWorld.Live;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live && KistaWorld.Live!=old && KistaWorld.Live.Rooms.Length>0,90f))yield return null;
                foreach(var _ in Frames(10))yield return null;
                var w=KistaWorld.Live;
                if(!w || w.plan.seed!=seed){Ok(false,$"seed {seed}: the dungeon was built ({(w?"seed "+w.plan.seed:"none")})");continue;}
                Data($"GROW seed {seed} day {w.plan.day}: {w.Rooms.Length} rooms, unreachable {w.Unreachable}");
                for(int night=1;night<=2;night++)
                {
                    heard.Clear();int before=w.Rooms.Length,day=w.plan.day;
                    bool grew=w.Grow();
                    foreach(var _ in Frames(5))yield return null;
                    Ok(grew && w.plan.day==day+1 && w.Unreachable==0,
                        $"seed {seed} night {night}: the ruins grow (day {day} -> {w.plan.day}, rooms {before} -> {w.Rooms.Length}, unreachable {w.Unreachable})"+(heard.Count>0?": "+string.Join("; ",heard.Take(4))+(heard.Count>4?$" (+{heard.Count-4} more)":""):""));
                    if(!grew)break;
                }
            }
        }
        finally{Application.logMessageReceived-=Hear;}
    }
}
