using UnityEngine;
using System.Collections;

// Phase IX, temperament: the Hound shadows before it commits; the Brute warns on its ground and does not leave it unless hurt.
public static partial class PhaseIIITest
{
    public static void Temper()=>Begin("temper",CombatLabBuild.Scene);
    static IEnumerator TemperRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        Check(hound.stalk>0 && hound.callRange>0 && brute.territory>0 && brute.territory<brute.leash && brute.stalk==0 && scav.stalk==0 && scav.territory==0 && hound.territory==0,
            "only the Hound stalks and only the Brute holds ground, which is smaller than its leash");
        foreach(var _ in Run(Rest()))yield return null;
        SenseTuning.Live.hearing=false;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        void Face(Vector3 at){var d=Vector3.ProjectOnPlane(at-p.transform.position,Vector3.up);p.transform.rotation=Quaternion.LookRotation(d);}

        // --- Hound: watched, it circles; it commits when patience runs out -----------------------------
        PlacePlayer(arena);
        Random.InitState(3);
        mob=Spawn("Hound",arena+Vector3.forward*11,true);
        yield return null;
        float near=99,far=0,turned=0,start=0;
        Vector3 first=default;bool began=false,shot=false;
        float until=Time.time+hound.stalkSeconds+6;
        float committed=-1;
        while(Time.time<until && committed<0)
        {
            Face(mob.transform.position);
            if(mob.State==HuntState.Stalk)
            {
                if(!began){began=true;start=Time.time;first=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up).normalized;}
                float d=Vector3.Distance(mob.transform.position,p.transform.position);
                if(Time.time-start>1.2f){near=Mathf.Min(near,d);far=Mathf.Max(far,d);}
                turned=Mathf.Max(turned,Vector3.Angle(first,Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up)));
                if(!shot && Time.time-start>2){shot=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Temper_Stalk",mob.transform.position+Vector3.up*.5f,100,2.5f);}
            }
            else if(began)committed=Time.time-start;
            yield return null;
        }
        bool held=hp.CurrentHealth==900;
        Check(began && near>hound.stalk*.6f && far<hound.stalk+2.5f && turned>25 && held && mob.Stalks==1 && Mathf.Abs(committed-hound.stalkSeconds)<.6f,
            $"watched from the front, the Hound shadows at {near:F1}-{far:F1} m, circling {turned:F0} degrees without striking, and commits after {committed:F1}s");
        foreach(var _ in Hold(4))yield return null;
        Check(mob.Stalks==1 && mob.State!=HuntState.Stalk && mob.Target==hp,"having committed it does not go back to stalking the same quarry");
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Hound: a turned back is an invitation -----------------------------------------------------
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        mob=Spawn("Hound",arena+Vector3.forward*11,true);
        yield return null;
        began=false;committed=-1;start=0;
        until=Time.time+hound.stalkSeconds+4;
        while(Time.time<until && committed<0)
        {
            if(mob.State==HuntState.Stalk){if(!began){began=true;start=Time.time;}}
            else if(began)committed=Time.time-start;
            // Looks at it for a second and a half, then turns away.
            var to=mob.transform.position-p.transform.position;
            if(!began || Time.time-start<1.5f)Face(mob.transform.position);
            else Face(p.transform.position-to);
            yield return null;
        }
        Check(began && committed>1.5f && committed<1.5f+1.4f,$"when the quarry turns its back after 1.5 s the Hound comes in early, at {committed:F1}s instead of {hound.stalkSeconds}s");
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Hound: a swing at it ends the stalking ---------------------------------------------------
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        mob=Spawn("Hound",arena+Vector3.forward*8,true);
        yield return null;
        began=false;committed=-1;
        until=Time.time+hound.stalkSeconds+4;
        while(Time.time<until && committed<0)
        {
            Face(mob.transform.position);
            if(mob.State==HuntState.Stalk){if(!began){began=true;start=Time.time;}if(Time.time-start>1 && c.Attack==null)c.Request(false);}
            else if(began)committed=Time.time-start;
            yield return null;
        }
        Check(began && committed>=1 && committed<2,$"a swing in its direction ends the stalking at once ({committed:F1}s)");
        Object.Destroy(mob.gameObject);
        yield return null;
        foreach(var _ in Run(Rest()))yield return null;

        // --- Brute: outside its ground it only watches --------------------------------------------------
        hp.ConfigureState(900,900,false);
        var den=arena+Vector3.forward*(brute.territory+2);
        PlacePlayer(arena);
        mob=Spawn("Brute",den,true);
        yield return null;
        foreach(var _ in Hold(4))yield return null;
        bool watches=mob.Target==hp && mob.State==HuntState.Warn && Vector3.Distance(mob.transform.position,den)<1.5f && mob.Warnings==0 &&
            Vector3.Angle(mob.transform.forward,p.transform.position-mob.transform.position)<25;
        Check(watches,$"an intruder {brute.territory+2} m away, outside its {brute.territory} m ground, is seen and faced, and the Brute stays where it is");
        // Stepping onto its ground: a warning first.
        PlacePlayer(den-Vector3.forward*(brute.territory-1.5f));
        float entered=Time.time;
        bool warnedFirst=false;float charge=-1;
        until=Time.time+brute.warnSeconds+3;
        while(Time.time<until && charge<0)
        {
            if(mob.State==HuntState.Warn && mob.Warnings==1)warnedFirst=true;
            if(warnedFirst && mob.State==HuntState.Pursue)charge=Time.time-entered;
            yield return null;
        }
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Temper_Warn",mob.transform.position+Vector3.up*1.2f,100,3f);
        Check(warnedFirst && charge>=brute.warnSeconds-.3f && charge<brute.warnSeconds+1,$"on its ground the Brute warns once, standing, and charges {charge:F1}s later");
        // Leaving: it lets go at the edge.
        PlacePlayer(den-Vector3.forward*(brute.territory+7));
        foreach(var _ in Hold(5))yield return null;
        float out1=Vector3.ProjectOnPlane(mob.transform.position-den,Vector3.up).magnitude;
        Check(out1<=brute.territory+.5f && !mob.Committed,$"when the intruder leaves, the Brute stops inside its ground ({out1:F1} m from the den) instead of following");
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Brute: walked straight up to, or hurt from outside ------------------------------------------
        hp.ConfigureState(900,900,false);
        PlacePlayer(den-Vector3.forward*3);
        mob=Spawn("Brute",den,true);
        yield return null;
        foreach(var _ in Hold(1.2f))yield return null;
        Check(mob.Warnings==0 && mob.Provoked && mob.State!=HuntState.Warn,"an intruder already at arm's length gets no warning");
        Object.Destroy(mob.gameObject);
        yield return null;
        PlacePlayer(den-Vector3.forward*(brute.territory+2));
        mob=Spawn("Brute",den,true);
        yield return null;
        foreach(var _ in Hold(2))yield return null;
        bool stays=mob.State==HuntState.Warn;
        mob.Life.ReceiveHit(new CombatImpact(p.transform,mob.transform.position+Vector3.up,"test","Box",5,0,0));
        foreach(var _ in Hold(5))yield return null;
        float out2=Vector3.ProjectOnPlane(mob.transform.position-den,Vector3.up).magnitude;
        Check(stays && out2>brute.territory*.5f,$"hurt from outside its ground it comes out after the one who did it ({out2:F1} m from the den), as far as its leash");
        Object.Destroy(mob.gameObject);
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
