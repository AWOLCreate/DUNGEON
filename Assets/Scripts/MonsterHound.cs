using System.Collections.Generic;
using UnityEngine;

// Phase IX Hound behaviours (open in the plan audit), part of the play-safe balance: Hounds are a pack, and a lone player
// should not shake them by breaking line of sight, nor finish them one at a time.
//  - Scent trail: out of sight, a Hound follows the path its quarry actually walked, a few seconds behind, instead of
//    going to the last place it saw it and searching. It gives up after ScentSeconds; the leash still holds.
public sealed partial class MonsterBrain
{
    // (Regrouping when hurt already exists: MonsterTemper.Stalk breaks a hurt stalker off once to come back with its pack.)
    public static bool Scenting=true;
    public static int ScentSteps;
    public const float ScentLag=2.5f,ScentSeconds=12;

    readonly List<Vector4> scent=new();   // xyz where the quarry was, w when
    float nextCrumb,scentFrom=-1;

    void Crumb()
    {
        if(data.tribe!=Tribe.Hound || !Target || Time.time<nextCrumb)return;
        nextCrumb=Time.time+.4f;
        var p=Target.transform.position;
        scent.Add(new Vector4(p.x,p.y,p.z,Time.time));
        while(scent.Count>0 && scent[0].w<Time.time-ScentSeconds-ScentLag-2)scent.RemoveAt(0);
    }
    bool Scent()
    {
        if(!Scenting || data.tribe!=Tribe.Hound || !Target || scent.Count==0)return false;
        if(scentFrom<0)scentFrom=Time.time;
        if(Time.time-scentFrom>ScentSeconds)return false;
        // The newest place the quarry stood at least ScentLag seconds ago: it follows the path, not the quarry.
        float want=Time.time-ScentLag;
        Vector4 crumb=scent[0];
        for(int i=scent.Count-1;i>=0;i--)if(scent[i].w<=want){crumb=scent[i];break;}
        var goal=new Vector3(crumb.x,crumb.y,crumb.z);
        last=goal;lost=Mathf.Max(lost,Time.time+1);
        Enter(HuntState.Investigate);
        Go(goal,data.speed*.8f);
        ScentSteps++;
        return true;
    }
}
