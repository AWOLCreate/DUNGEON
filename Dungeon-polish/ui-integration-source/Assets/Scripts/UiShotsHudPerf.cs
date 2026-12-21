using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
public sealed partial class UiShots
{
    IEnumerator HudPerformance()
    {
        yield return Dungeon();
        float scale=Time.timeScale;
        int sync=QualitySettings.vSyncCount,limit=Application.targetFrameRate;
        Time.timeScale=0;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        try
        {
            for(int round=0;round<3;round++)
            {
                foreach(bool enabled in new[]{false,true})
                {
                    GuildHud.Enabled=enabled;
                    yield return new WaitForSecondsRealtime(1);
                    var samples=new List<double>();
                    int collections=GC.CollectionCount(0);
                    double last=Time.realtimeSinceStartupAsDouble,end=last+4;
                    while(Time.realtimeSinceStartupAsDouble<end)
                    {
                        yield return null;
                        double now=Time.realtimeSinceStartupAsDouble;
                        samples.Add((now-last)*1000);last=now;
                    }
                    samples.Sort();
                    Line($"HUD comparison round {round+1} {(enabled?"guild":"legacy")} frames {samples.Count}, median {samples[samples.Count/2]:F2} ms, p99 {samples[Math.Min(samples.Count-1,(int)(samples.Count*.99))]:F2} ms, GCs {GC.CollectionCount(0)-collections}");
                    if(round==2)yield return Shot(enabled?"hud_perf_guild":"hud_perf_legacy");
                }
            }
        }
        finally{GuildHud.Enabled=true;Time.timeScale=scale;QualitySettings.vSyncCount=sync;Application.targetFrameRate=limit;}
    }
}
