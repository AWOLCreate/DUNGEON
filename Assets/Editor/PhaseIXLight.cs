using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX, darkness and light: what a player-made light is, how long it lasts, and what creatures make of it.
public static partial class PhaseIIITest
{
    public static void Lights()=>Begin("lights",CombatLabBuild.Scene);
    static LightSource Lamp(LightKind kind,Vector3 at,bool lit=true)
    {
        var o=new GameObject("Test "+kind);
        o.transform.position=at;
        o.SetActive(false);
        var s=o.AddComponent<LightSource>();
        s.kind=kind;s.startLit=lit;
        o.SetActive(true);
        return s;
    }
    static IEnumerator LightsRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        var rules=LightTuning.Live;
        var kinds=new[]{LightKind.Torch,LightKind.Lantern,LightKind.Glowstone,LightKind.MageLight,LightKind.DivineLight};
        Check(kinds.All(k=>rules.For(k)!=null && rules.For(k).range>0) && !rules.fuel && rules.For(LightKind.Torch).seconds==0 && rules.For(LightKind.Lantern).seconds==0 &&
            rules.For(LightKind.Glowstone).seconds>0 && rules.For(LightKind.MageLight).seconds>0 && rules.For(LightKind.Torch).flame && rules.For(LightKind.Lantern).range>rules.For(LightKind.Torch).range,
            "five kinds of player light; torch and lantern burn without limit while fuel is off, the conjured and thrown ones are timed; the lantern reaches further than the torch");
        Check(kinds.All(k=>!LightTuning.ReadsAsBoss(rules.For(k).color)) && LightTuning.ReadsAsBoss(LightTuning.Boss) && !LightTuning.ReadsAsBoss(LightTuning.Ruin) && !LightTuning.ReadsAsBoss(LightTuning.Crimson),
            "no player light is the boss halls' blue: torch and lantern are warm, Mage's Light is near white, the glowstone is sea-green");
        foreach(var _ in Run(Rest()))yield return null;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        // Lights out.
        var sky=RenderSettings.ambientLight;float skyGain=RenderSettings.ambientIntensity;
        var suns=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l=>l.type==LightType.Directional).ToArray();
        foreach(var sun in suns)sun.enabled=false;
        RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;
        LightProbe.Refresh();
        yield return null;
        PlacePlayer(arena);
        var spot=arena+new Vector3(14,0,6);
        float before=LightProbe.At(spot+Vector3.up);
        var torch=Lamp(LightKind.Torch,spot+Vector3.up*1.6f);
        yield return null;
        float near=LightProbe.At(spot+Vector3.up),edge=LightProbe.At(spot+new Vector3(torch.Range*.8f,1,0)),beyond=LightProbe.At(spot+new Vector3(torch.Range+3,1,0));
        bool listed=LightSource.Active.Contains(torch) && torch.Lit && torch.Lamp.enabled && torch.GetComponentInChildren<ParticleSystem>();
        float low=99,high=0;
        float until=Time.time+1.5f;
        while(Time.time<until){low=Mathf.Min(low,torch.Lamp.intensity);high=Mathf.Max(high,torch.Lamp.intensity);yield return null;}
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Lights_Torch",spot+Vector3.up*1.2f,60,4f);
        torch.Set(false);
        yield return null;
        float after=LightProbe.At(spot+Vector3.up);
        Check(before<.05f && near>.6f && edge<near && beyond<.05f && listed && high>low*1.05f && after<.05f && !LightSource.Active.Contains(torch),
            $"in the dark ({before:F2}) a lit torch makes real light: {near:F2} beside it, {edge:F2} near its edge, {beyond:F2} past its {torch.Range} m; its flame wavers ({low:F2}-{high:F2}); put out, the dark returns at once");
        // Fuel off: it does not run down. Fuel on: it does.
        var rule=rules.For(LightKind.Torch);
        rule.seconds=1.5f;
        torch.Set(true);
        foreach(var _ in Hold(2.5f))yield return null;
        bool endless=torch.Lit;
        torch.Set(false);rules.fuel=true;torch.Set(true);
        foreach(var _ in Hold(2.5f))yield return null;
        bool spent=!torch.Lit;
        rules.fuel=false;rule.seconds=0;
        Check(endless && spent,"with fuel switched off a torch never burns down; with it on, the same torch goes out when its time is up");
        Object.Destroy(torch.gameObject);
        // A thrown stone lasts its time, fades, and goes out by itself.
        var stoneRule=rules.For(LightKind.Glowstone);float keep=stoneRule.seconds;
        stoneRule.seconds=5;
        var stone=Lamp(LightKind.Glowstone,spot+Vector3.up*.2f);
        foreach(var _ in Hold(.5f))yield return null;
        float full=stone.Lamp.intensity;
        foreach(var _ in Hold(3))yield return null;
        float fading=stone.Lamp.intensity;bool still=stone.Lit;
        foreach(var _ in Hold(2.2f))yield return null;
        Check(Mathf.Approximately(full,stoneRule.intensity) && still && fading<full*.6f && fading>0 && !stone.Lit && LightProbe.At(spot+Vector3.up)<.05f,
            $"a glowstone holds {full:F1}, has faded to {fading:F1} a second and a half before the end, and is out when its time is up");
        stoneRule.seconds=keep;
        Object.Destroy(stone.gameObject);
        yield return null;

        // --- What creatures make of it -------------------------------------------------------------------
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        Check(scav.lightCuriosity>0 && scav.lightShy==0 && hound.lightShy>0 && hound.lightCuriosity==0 && brute.lightCuriosity==0 && brute.lightShy==0,
            "light means different things: the Scavenger is curious, the Hound dislikes being lit, the Brute does not care");
        SenseTuning.Live.hearing=false;
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.position=arena+Vector3.forward*1.2f+Vector3.up*1.5f;
        screen.transform.localScale=new Vector3(30,3,.2f);
        Physics.SyncTransforms();
        var den=arena+Vector3.forward*12;
        float wander=scav.patrol,wanderB=brute.patrol;scav.patrol=0;brute.patrol=0;
        mob=Spawn("Scavenger",den,true);
        // The Brute stands where the Scavenger is off its ground (factions stay on): it sees the same lantern and does not care.
        var big=Spawn("Brute",den+Vector3.right*11.5f,true);
        yield return null;
        foreach(var _ in Hold(1))yield return null;
        var lure=den+new Vector3(-2,0,-7);
        var lantern=Lamp(LightKind.Lantern,lure+Vector3.up*.4f);
        yield return null;
        bool noticed=mob.Glimpses==1 && big.Glimpses==0;
        float closest=99;bool looked=false;
        until=Time.time+12;
        while(Time.time<until && !(looked && mob.State==HuntState.Idle))
        {
            looked|=mob.State==HuntState.Investigate || mob.State==HuntState.Search;
            closest=Mathf.Min(closest,Vector3.ProjectOnPlane(mob.transform.position-lure,Vector3.up).magnitude);
            if(mob.State==HuntState.Search && closest<1.5f && until-Time.time>8.5f)CombatLabCheck.Capture(p.playerCamera,"Hunt/Lights_Lure",mob.transform.position+Vector3.up*.7f,120,3f);
            yield return null;
        }
        Check(noticed && looked && closest<1.5f && !mob.Target && !big.Target && Vector3.Distance(big.transform.position,den+Vector3.right*11.5f)<1 && KinTuning.Live.enabled && big.Feuds==0,
            $"a lantern lit 7 m away in view draws the Scavenger to within {closest:F1} m of it to look, and leaves the Brute where it stands; neither has a target");
        // A light behind it is not seen.
        Object.Destroy(lantern.gameObject);
        yield return null;
        mob.transform.SetPositionAndRotation(den,Quaternion.identity);
        foreach(var _ in Hold(1))yield return null;
        int seen=mob.Glimpses;
        var hidden=Lamp(LightKind.Lantern,den+new Vector3(0,.4f,-7));
        yield return null;
        Check(mob.Glimpses==seen,"a light that appears behind its back is not noticed");
        Object.Destroy(hidden.gameObject);Object.Destroy(mob.gameObject);Object.Destroy(big.gameObject);Object.Destroy(screen);
        scav.patrol=wander;brute.patrol=wanderB;
        yield return null;

        // --- The Hound and a lit quarry --------------------------------------------------------------------
        float[] ring=new float[2],commit=new float[2];
        for(int pass=0;pass<2;pass++)
        {
            hp.ConfigureState(900,900,false);
            PlacePlayer(arena);
            LightSource carried=null;
            if(pass==1){carried=Lamp(LightKind.Lantern,p.transform.position+Vector3.up*1.5f);carried.transform.SetParent(p.transform,true);}
            else
            {
                // Just enough to be seen by, and no more.
                RenderSettings.ambientLight=new Color(.5f,.5f,.5f);RenderSettings.ambientIntensity=1;LightProbe.Refresh();
            }
            mob=Spawn("Hound",arena+Vector3.forward*9,true);
            yield return null;
            bool began=false;float start=0;commit[pass]=-1;
            until=Time.time+hound.stalkSeconds+5;
            while(Time.time<until && commit[pass]<0)
            {
                var to=mob.transform.position-p.transform.position;
                if(mob.State==HuntState.Stalk)
                {
                    if(!began){began=true;start=Time.time;}
                    if(Time.time-start>1.5f)ring[pass]=Mathf.Max(ring[pass],to.magnitude);
                }
                else if(began)commit[pass]=Time.time-start;
                // Faces it for a second, then turns away.
                var look=!began || Time.time-start<1?to:-to;
                p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(look,Vector3.up));
                yield return null;
            }
            if(pass==1)
            {
                CombatLabCheck.Capture(p.playerCamera,"Hunt/Lights_Hound",(mob.transform.position+p.transform.position)*.5f+Vector3.up,100,6f);
                Check(mob.Exposed>1,"the Hound knows when it is standing in a carried light");
                Object.Destroy(carried.gameObject);
                RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;
            }
            Object.Destroy(mob.gameObject);
            yield return null;
        }
        Check(commit[0]>0 && commit[0]<hound.stalkSeconds-1.5f && commit[1]>hound.stalkSeconds-.6f && ring[1]>ring[0]+.8f,
            $"a turned back in dim light invites the Hound in after {commit[0]:F1}s; the same turned back holding a lantern does not: it keeps {ring[1]:F1} m off instead of {ring[0]:F1} m and waits out its {commit[1]:F1}s. It still comes: a light does not make it harmless");
        foreach(var sun in suns)sun.enabled=true;
        RenderSettings.ambientLight=sky;RenderSettings.ambientIntensity=skyGain;
        LightProbe.Refresh();
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
