using System.Collections;
using UnityEngine;

public static partial class PhaseIIITest
{
    static IEnumerator ResourceChecks()
    {
        Check(c.Stamina==100 && c.Posture==0,"independent fresh reserves");
        Check(c.Request(false) && c.Stamina==95 && !c.Request(false),"single debit");
        while(c.Progress<.27f)yield return null;
        Check(c.Request(false) && !c.Request(false) && c.Stamina==95,"buffer is free until accepted");
        while(c.Sequence==1)yield return null;
        Check(c.Stamina==88 && c.ComboIndex==1,"cross charged once");
        while(!c.CanInteract)yield return null;
        while(c.Stamina<100)yield return null;
        c.Guard(true);
        Vector3 at=p.transform.position+p.transform.forward;
        for(int i=0;i<3;i++)c.ResolveIncoming(20,at,0,0);
        Check(c.Guarding && c.Posture==90 && c.Stamina==64,"ordinary guard pressure");
        c.ResolveIncoming(20,at,0,0);
        Check(c.Broken && !c.Guarding && c.Posture==0 && !c.Request(false),"break and lock");
        for(int i=0;i<35;i++)
        {
            c.ResolveIncoming(1,at,1,0);
            yield return null;
        }
        Check(!c.Broken && c.Stamina>52,"break cannot restart and stamina recovers");
        while(!c.CanInteract)yield return null;
        for(int i=0;i<50;i++)c.SprintStep(.25f);
        Check(c.Stamina==0 && !c.CanSprint && !c.Request(true) && c.Movement==1,"exhaustion without immobilization");
        for(int i=0;i<63;i++)yield return null;
        Check(c.CanSprint && c.Stamina>=15 && c.Stamina<22,"sprint regeneration delay");
    }
}
