using UnityEngine;
using UnityEditor;
using System.Linq;
using System;
public static partial class PhaseVIBuild
{
    public static void Stress()
    {
        var profile=Resources.Load<GenerationProfile>("Kista/Strata");
        int[] found=new int[4];int rejected=0,loops=0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int seed=0;seed<110;seed++)
        {
            var a=new KistaPlan(seed,"kista");var b=new KistaPlan(seed,"kista"){expedition=a.expedition};
            int force=seed<100?-1:seed%5;
            for(int day=1;day<=3;day++)
            {
                var prev=a.rooms.ToArray();
                int before=a.boss;
                a.Extend(profile,force);b.Extend(profile,force);
                if(!prev.SequenceEqual(a.rooms.Take(prev.Length)) || JsonUtility.ToJson(a)!=JsonUtility.ToJson(b))throw new Exception("Persistence "+seed);
                if(a.boss<0 && a.rooms.Any(x=>x.azure) || a.rooms.Count(x=>x.theme=="Throne")>1 ||
                    force>=0 && (a.boss>=0)!=(force>0 && force<=day))throw new Exception("Signals "+seed+"/"+day);
                // The plan's own validation: no two volumes intersect, except a passage where it meets its own two rooms.
                if(!a.ValidLayout(out var fault))throw new Exception("Layout "+seed+": "+fault);
                if(before<0 && a.boss>=0 && seed<100)found[day]++;
                if(a.ways.Any(w=>w.steps.Zip(w.steps.Skip(1),(p,q)=>Mathf.Abs(p.y-q.y)/(p-q).magnitude).Max()>.42f))throw new Exception("Grade");
                if(a.rooms.Skip(1).Any(r=>!a.ways.Any(w=>a.rooms[w.b]==r)))throw new Exception("Connection");
            }
            if(seed<100 && a.boss<0)found[0]++;
            if(a.ways.Count>=a.rooms.Count)loops++;
            rejected+=a.rejected;
        }
        Debug.Log($"VI stress 110 x 3 x 2; none/day1/day2/day3 {string.Join("/",found)}; looped {loops}; rejections {rejected}; {timer.ElapsedMilliseconds}ms");
    }
}
