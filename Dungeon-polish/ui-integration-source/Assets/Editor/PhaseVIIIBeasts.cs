using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 134, creature-specific combat behaviour: the lists for the Dungeon Scavenger, Hollow Hound and Grave Brute,
// each tried on the live creature in the combat lab. Solo play. The Last Sovereign has trials of its own.
// Giving ground to a wind-up and being fooled by feints are measured in the Evasion suite.
public static partial class PhaseIIITest
{
    public static void Beasts()=>Begin("ixbeasts",CombatLabBuild.Scene);

    // The path of a forced blow's striking point, in the creature's own frame at the moment the blow goes live.
    sealed class Path { public Vector3 from,to;public float top,low=99,moved;public bool thrown,armored;public float startup; }
    static IEnumerable Throw(MonsterBrain m,string move,Path path,System.Action during=null)
    {
        float limit=Time.time+4;
        while(Time.time<limit && !m.Ambush(hp,move))yield return null;
        path.thrown=m.Committed && m.Strike.id==move;
        if(!path.thrown)yield break;
        Vector3 start=m.transform.position;
        Quaternion frame=m.transform.rotation;Vector3 origin=m.transform.position;bool live=false;
        float began=Time.time;
        while(m.Committed && m.Strike.id==move)
        {
            if(m.State==HuntState.Active)
            {
                if(!live){live=true;frame=m.transform.rotation;origin=m.transform.position;path.from=Quaternion.Inverse(frame)*(m.StrikeAt-origin);path.startup=Time.time-began;}
                path.to=Quaternion.Inverse(frame)*(m.StrikeAt-origin);
                path.top=Mathf.Max(path.top,m.StrikeAt.y);path.low=Mathf.Min(path.low,m.StrikeAt.y);
            }
            path.armored|=m.Armored;
            during?.Invoke();
            yield return null;
        }
        path.moved=Vector3.ProjectOnPlane(m.transform.position-start,Vector3.up).magnitude;
    }
    static IEnumerator BeastsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var far=new Vector3(-6,.12f,20);
        var reserves=c;
        PlacePlayer(arena,0);
        yield return null;

        // --- Dungeon Scavenger ----------------------------------------------------------------------------------------
        var scav=Var(Tribe.Scavenger,"",arena+Vector3.forward*1.25f);
        yield return null;yield return null;
        var paths=new Dictionary<string,Path>();
        foreach(string move in new[]{"Swing","Reverse","Overhead"})
        {
            var path=paths[move]=new Path();
            foreach(var _ in Throw(scav,move,path))yield return null;
            foreach(var _ in Wait(.25f))yield return null;
        }
        Vector3 swing=paths["Swing"].to-paths["Swing"].from,reverse=paths["Reverse"].to-paths["Reverse"].from,over=paths["Overhead"].to-paths["Overhead"].from;
        bool lines=paths.Values.All(x=>x.thrown) && swing.x*reverse.x<0 && Mathf.Abs(swing.x)>.25f && Mathf.Abs(reverse.x)>.25f && over.y<-.25f && Mathf.Abs(over.y)>Mathf.Abs(over.x);
        Check(lines,$"Scavenger: its three blows come along three lines: Swing travels {swing.x:F2} m across, Reverse {reverse.x:F2} m back the other way and Overhead {over.y:F2} m downward");
        // Left to fight: it does not stand and trade.
        int blows=0,backs=0;bool was=false,wasBack=false;float side=0;Vector3 last=scav.transform.position;
        for(float end=Time.time+11;Time.time<end;)
        {
            if(scav.Committed && !was)blows++;
            bool back=scav.State==HuntState.Retreat;
            if(back && !wasBack)backs++;
            was=scav.Committed;wasBack=back;
            var step=scav.transform.position-last;last=scav.transform.position;
            if(!scav.Committed)side+=Mathf.Abs(Vector3.Dot(step,scav.transform.right));
            yield return null;
        }
        var sd=scav.data;
        Check(blows>=3 && backs>=1 && backs<blows && side>.5f && sd.caution>0 && sd.caution<1,
            $"Scavenger: in eleven seconds it threw {blows} blows, gave ground {backs} times and shifted {side:F1} m sideways between them; it may flinch from a wind-up ({sd.caution:P0}) and has the lowest posture of the three");
        // What a guarded Scavenger blow costs the guard.
        float scavCost=0;
        for(int tries=0;tries<3 && scavCost<=0;tries++)
        {
            c.SetGuardInput(true);
            foreach(var _ in Wait(.5f))yield return null;
            float had=reserves.Posture;
            foreach(var _ in Throw(scav,"Swing",new Path()))yield return null;
            scavCost=reserves.Posture-had;
            c.SetGuardInput(false);
            foreach(var _ in Wait(.3f))yield return null;
        }
        Object.Destroy(scav.gameObject);
        yield return null;

        // --- Hollow Hound -----------------------------------------------------------------------------------------------
        hp.ConfigureState(9000,9000,false);
        PlacePlayer(arena,0);
        var hound=Var(Tribe.Hound,"",arena+Vector3.forward*1.3f);
        yield return null;yield return null;
        var bite=new Path();
        foreach(var _ in Throw(hound,"Bite",bite))yield return null;
        hound.transform.position=arena+Vector3.forward*2.7f;
        yield return null;
        foreach(var _ in Wait(.7f))yield return null;
        hound.transform.position=arena+Vector3.forward*2.7f;
        var lunge=new Path();
        int houndBefore=hp.CurrentHealth;
        c.SetGuardInput(true);
        foreach(var _ in Throw(hound,"Lunge",lunge))yield return null;
        c.SetGuardInput(false);
        bool through=hp.CurrentHealth<houndBefore;
        var lungeData=hound.data.attacks.First(x=>x.id=="Lunge");
        Check(bite.thrown && lunge.thrown && bite.top<1 && bite.top>.1f && lunge.moved>1 && lungeData.defense==Defense.None && through,
            $"Hound: its bite never rises above {bite.top:F2} m, and its lunge carries it {lunge.moved:F1} m with its muzzle at {lunge.low:F2} to {lunge.top:F2} m and goes through a raised guard");
        blows=0;backs=0;was=false;wasBack=false;
        for(float end=Time.time+9;Time.time<end;)
        {
            if(hound.Committed && !was)blows++;
            bool back=hound.State==HuntState.Retreat;
            if(back && !wasBack)backs++;
            was=hound.Committed;wasBack=back;
            yield return null;
        }
        var hd=hound.data;
        bool soft=hd.Rule(BodyPart.Head).health>1.2f && hd.Rule(BodyPart.Hind).posture>1 && hd.Rule(BodyPart.Limb).health<1;
        Check(blows>=2 && backs>=blows-1 && soft,
            $"Hound: it darts in and out, backing away after {backs} of {blows} attacks; its head takes {hd.Rule(BodyPart.Head).health:F1} times the damage, its hindquarters {hd.Rule(BodyPart.Hind).posture:F1} times the posture and its legs {hd.Rule(BodyPart.Limb).health:F2}");
        Object.Destroy(hound.gameObject);
        // It comes to a noise it cannot see the cause of.
        PlacePlayer(far);
        SenseTuning.Live.hearing=true;
        var ear=Var(Tribe.Hound,"",new Vector3(12,.12f,-12),180);
        yield return null;yield return null;
        foreach(var _ in Wait(.6f))yield return null;
        bool calm=!ear.Target && ear.State!=HuntState.Investigate;
        var noiseAt=ear.transform.position+new Vector3(-5,0,4);
        Stimulus.Emit(noiseAt,null,NoiseKind.Combat);
        foreach(var _ in Wait(3,()=>ear.State==HuntState.Investigate || ear.State==HuntState.Listen))yield return null;
        var heard=ear.State;
        float gap0=(ear.transform.position-noiseAt).magnitude;
        foreach(var _ in Wait(3))yield return null;
        float gap1=(ear.transform.position-noiseAt).magnitude;
        Check(calm && (heard==HuntState.Investigate || heard==HuntState.Listen) && gap1<gap0-1 && !ear.Target,
            $"Hound: at rest it hears a clash {gap0:F0} m off that it cannot see, turns to it ({heard}) and goes to look, closing to {gap1:F1} m");
        Object.Destroy(ear.gameObject);
        SenseTuning.Live.hearing=false;
        yield return null;

        // --- Grave Brute ------------------------------------------------------------------------------------------------
        hp.ConfigureState(9000,9000,false);
        PlacePlayer(arena,0);
        var brute=Var(Tribe.Brute,"",arena+Vector3.forward*1.9f);
        yield return null;yield return null;
        var smash=new Path();
        int shrugs=brute.Shrugged;bool poked=false,held=false;
        foreach(var _ in Throw(brute,"Smash",smash,()=>
        {
            if(poked || !brute.Armored)return;
            poked=true;
            brute.Life.ReceiveHit(new CombatImpact(p.transform,brute.transform.position+Vector3.up,"test","Blow",8,.2f,0));
            held=brute.Committed && brute.Strike.id=="Smash";
        }))yield return null;
        var smashData=brute.data.attacks.First(x=>x.id=="Smash");
        Check(smash.thrown && poked && held && brute.Shrugged==shrugs+1 && smash.startup>1 && smashData.defense==Defense.None,
            $"Brute: its Smash winds up for {smash.startup:F2} s, and from {smashData.armorFrom:P0} of the wind-up a light blow is shrugged off without stopping it; it cannot be blocked, only stepped out of");
        foreach(var _ in Wait(.8f))yield return null;
        float bruteCost=0;
        for(int tries=0;tries<3 && bruteCost<=0;tries++)
        {
            brute.transform.position=arena+Vector3.forward*1.9f;
            c.SetGuardInput(true);
            foreach(var _ in Wait(.5f))yield return null;
            float had=reserves.Posture;
            foreach(var _ in Throw(brute,"Crush",new Path()))yield return null;
            bruteCost=reserves.Posture-had;
            c.SetGuardInput(false);
            foreach(var _ in Wait(.9f))yield return null;
        }
        Check(scavCost>0 && bruteCost>scavCost*1.5f,
            $"Brute: a guarded Crush costs the player's posture {bruteCost:F0}, against {scavCost:F0} for a guarded Scavenger Swing");
        // Commitment and the opening afterwards.
        int wary=brute.Wary;
        var gaps=new List<float>();float ended=-1;was=false;blows=0;
        for(float end=Time.time+12;Time.time<end;)
        {
            if(brute.Committed && !was){blows++;if(ended>0)gaps.Add(Time.time-ended);}
            if(brute.Committed && brute.State==HuntState.Recovery && was && ended<Time.time-10)ended=-1;
            if(!brute.Committed && was)ended=Time.time;
            // The end of the dangerous part is what a player reads: note when the blow stops being live.
            was=brute.Committed;
            if(blows>0 && !brute.Committed && c.Attack==null && c.Phase!=CombatPhase.Charging)c.Request(true);
            yield return null;
        }
        var bd=brute.data;
        float least=bd.attacks.Min(x=>x.recovery),quickest=bd.attacks.Min(x=>x.startup);
        Check(blows>=2 && gaps.Count>=1 && gaps.Min()>=.5f && brute.Wary==wary && bd.caution==0 && least>=.55f && quickest>=.6f,
            $"Brute: it commits; heavy cuts wound up in its face never made it give ground, its quickest blow takes {quickest:F2} s to arrive, each is followed by at least {least:F2} s of recovery, "+
            $"and between blows it left {gaps.DefaultIfEmpty(0).Min():F2} s or more before the next wind-up ({blows} blows)");
        Object.Destroy(brute.gameObject);
        StatusTuning.Live.enabled=true;
    }
}
