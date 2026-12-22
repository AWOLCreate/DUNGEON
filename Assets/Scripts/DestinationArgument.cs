using System;
using UnityEngine;

// Phase X: a standalone build can be told where its expedition goes, for rehearsals and testing:
//   -destination hollowdeep     (developer builds also ignore guild rank for it)
public static class DestinationArgument
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Read()
    {
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-destination");
        if(i<0 || i+1>=args.Length)return;
        foreach(var d in DestinationDefinition.All())
            if(d.id==args[i+1] && (d.Built || Debug.isDebugBuild && d.Raisable))
            {
                DestinationDefinition.Selected=d;
                if(Debug.isDebugBuild)DestinationDefinition.IgnoreRank=true;
                Debug.Log("X destination "+d.id);
            }
    }
}
