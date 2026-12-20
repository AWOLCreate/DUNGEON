using UnityEngine;
using System.Collections;

// Found in the two-process rehearsal: a finishing strike was offered at a distance its animation could not cover.
// This suite pins the offer to what lands, for fists and for the blade.
public static partial class PhaseIIITest
{
    public static void Reach()=>Begin("reach",CombatLabBuild.Scene);
    public static void ReachBlade()=>Begin("reachblade",CombatLabBuild.Scene);
    static IEnumerator ReachRun(bool blade)
    {
        foreach(var _ in Run(Arm(blade)))yield return null;
        hp.ConfigureState(600,600,false);
        float limit=c.ExecuteReach;
        Check(limit>0 && limit<=CombatTuning.Live.executeRange && (blade?limit>.8f:limit<.8f),$"the {(blade?"blade":"fist")} finisher is offered out to a {limit:F2} m gap");
        IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        foreach(string tribe in new[]{"Scavenger","Hound","Brute"})
        {
            string report="";bool all=true;int tried=0;
            foreach(float share in new[]{.5f,.8f,.97f})
            {
                foreach(var _ in Run(Rest()))yield return null;
                PlacePlayer(arena);
                var prey=Spawn(tribe,arena+Vector3.forward*6,false);
                yield return null;yield return null;
                prey.enabled=false;
                float allowed=blade || prey.data.finishUnarmed?limit*prey.data.finishGap:0;
                if(allowed<=0)
                {
                    // Not to be finished this way: check that it is never offered, even touching.
                    prey.transform.SetPositionAndRotation(arena+Vector3.forward*(prey.Size+.32f),Quaternion.Euler(0,180,0));
                    Physics.SyncTransforms();
                    prey.Life.ConfigureState(5000,5000,false);
                    prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
                    prey.Life.ConfigureState(5000,1000,false);
                    yield return null;
                    bool never=prey.posture.Broken && c.Finishable()==null && !c.Execute();
                    all&=never;tried++;
                    report+=never?" never offered":" OFFERED";
                    Object.Destroy(prey.gameObject);
                    yield return null;
                    break;
                }
                float gap=allowed*share;
                float apart=gap;
                // Two bodies cannot stand inside one another.
                if(gap<.3f && tribe!="Brute"){report+=$" {gap:F2}:inside";Object.Destroy(prey.gameObject);yield return null;continue;}
                tried++;
                prey.transform.SetPositionAndRotation(arena+Vector3.forward*(gap+prey.Size),Quaternion.Euler(0,180,0));
                Physics.SyncTransforms();
                prey.Life.ConfigureState(5000,5000,false);
                prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
                prey.Life.ConfigureState(5000,Mathf.FloorToInt(5000*CombatTuning.Live.executeHealth),false);
                yield return null;
                bool offered=prey.posture.Broken && c.Finishable()==prey;
                int had=prey.Life.CurrentHealth,done=c.Executions;
                bool began=c.Execute();
                float until=Time.time+1.6f;
                while(Time.time<until && c.Executions==done)yield return null;
                // Sections 19-20: a finishing strike deals critical damage at impact; it no longer ends the body by definition.
                bool landed=c.Executions==done+1 && prey.Life.CurrentHealth<had;
                all&=offered && began && landed;
                report+=$" {gap:F2}:{(landed?"lands":offered?"MISSES":"not offered")}";
                if(share>.9f && tribe=="Scavenger")CombatLabCheck.Capture(p.playerCamera,"Hunt/Reach_"+(blade?"Blade":"Fist"),(p.transform.position+prey.transform.position)*.5f+Vector3.up,90,2.6f);
                foreach(var _ in Wait(.3f))yield return null;
                Object.Destroy(prey.gameObject);
                yield return null;
            }
            Check(all && tried>0,$"{tribe}: wherever the finisher is offered and a player can stand, it lands (gap{report})");
        }
        // Just past the limit nothing is offered, so nothing is wasted.
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        var far=Spawn("Scavenger",arena+Vector3.forward*6,false);
        yield return null;yield return null;
        far.enabled=false;
        // Section 20: the offer covers the strike's reach plus the short step in it is allowed (the approach).
        far.transform.SetPositionAndRotation(arena+Vector3.forward*(limit+c.ExecuteApproach(far)+.12f+far.Size),Quaternion.Euler(0,180,0));
        Physics.SyncTransforms();
        far.Life.ConfigureState(5000,5000,false);
        far.posture.Add(far.posture.maximum+1,far.transform.position);
        far.Life.ConfigureState(5000,1000,false);
        yield return null;
        int before=c.Executions;float stamina=c.Stamina;
        bool refused=far.posture.Broken && c.Finishable()==null && !c.Execute();
        yield return null;
        Check(refused && c.Attack==null && Mathf.Approximately(c.Stamina,stamina),$"0.12 m beyond reach plus approach the strike is not offered and pressing the key costs nothing");
        Object.Destroy(far.gameObject);
        hp.ConfigureState(100,100,false);
    }
}
