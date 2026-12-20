using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 30, enemy posture: every rule of the requirement tried on real creatures in the combat lab.
// Solo play. Charged and rushing blows and each ability's posture are measured by the Evasion, Context and Library suites.
public static partial class PhaseIIITest
{
    public static void Posture()=>Begin("ixposture",CombatLabBuild.Scene);

    static IEnumerator PostureRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(5000,5000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var far=new Vector3(-6,.12f,20);
        PlacePlayer(far);
        yield return null;

        // --- Each creature has a meter of its own, with its own numbers ----------------------------------------------
        var names=new[]{Tribe.Scavenger,Tribe.Hound,Tribe.Brute,Tribe.Crystalback,Tribe.Burrower,Tribe.Deepcrawler,Tribe.Mimic};
        var sheet=names.ToDictionary(t=>t,t=>new EnemyPosture((int)t));
        bool distinct=sheet.Values.Select(s=>s.maximum).Distinct().Count()==names.Length;
        bool ordered=sheet.Values.All(s=>s.parry>s.heavy && s.heavy>s.light && s.maximum/s.parry>=3 && s.duration>=2 && s.rate>0 && s.respite>=.5f && s.brace>0);
        var a=Var(Tribe.Scavenger,"",arena+new Vector3(-6,0,2),0);var b=Var(Tribe.Scavenger,"",arena+new Vector3(6,0,2),0);
        a.enabled=b.enabled=false;
        yield return null;yield return null;
        a.posture.Press(40,a.transform.position);
        bool own=a.posture!=b.posture && Mathf.Approximately(a.posture.Value,40) && b.posture.Value==0 && Mathf.Approximately(a.posture.maximum,sheet[Tribe.Scavenger].maximum);
        Check(distinct && ordered && own,
            $"every creature carries a posture meter of its own ({string.Join(", ",sheet.Select(s=>$"{s.Key} {s.Value.maximum:F0}"))}); a perfect guard is worth the most on all of them "+
            $"(Scavenger guard {sheet[Tribe.Scavenger].parry:F0}, heavy {sheet[Tribe.Scavenger].heavy:F0}, light {sheet[Tribe.Scavenger].light:F0}); pressing one of two Scavengers leaves the other at {b.posture.Value:F0}");
        Object.Destroy(a.gameObject);Object.Destroy(b.gameObject);
        yield return null;

        // --- What builds it: real blows and magic ---------------------------------------------------------------------
        PlacePlayer(arena,0);
        var block=Var(Tribe.Brute,"",arena+Vector3.forward*1.55f);
        block.Life.maxHealth=90000;block.Life.ConfigureState(90000,90000,false);
        yield return null;yield return null;
        block.enabled=false;
        float lightGain=0,heavyGain=0;string lightWhy="";
        for(int tries=0;tries<4 && lightGain<=0;tries++)
        {
            float was=block.posture.Value;
            foreach(var _ in Strike())yield return null;
            lightGain=block.posture.Value-was;lightWhy=$"{c.Contact.Reason}, {c.Weapon?.id??"bare"}, held reach {c.Held.reach:F2}, {Vector3.Distance(p.transform.position,block.transform.position):F2} m";
            foreach(var _ in Wait(.5f))yield return null;
        }
        for(int tries=0;tries<4 && heavyGain<=0;tries++)
        {
            float was=block.posture.Value;
            foreach(var _ in Strike(true))yield return null;
            heavyGain=block.posture.Value-was;
            foreach(var _ in Wait(.6f))yield return null;
        }
        float before=block.posture.Value;int vital=block.Life.CurrentHealth;
        block.Life.ReceiveHit(new CombatImpact(p.transform,block.transform.position+Vector3.up,"test","Magic",5,0,0,null,Vector3.forward,BodyPart.Body,2));
        float magicGain=block.posture.Value-before;
        Check(lightGain>0 && heavyGain>lightGain*1.5f && magicGain>block.posture.light && block.posture.parry>heavyGain && !block.posture.Broken,
            $"on a Grave Brute a real light cut adds {lightGain:F1}, a real heavy cut {heavyGain:F1} and a spell with twice the pressure {magicGain:F1}; a perfect guard is worth {block.posture.parry:F0} (light: {lightWhy})");
        // --- Item 7: each strike may carry its own hit-stop -------------------------------------------------------------
        var tune=CombatTuning.Live;
        float[] holds={-1,-1,-1};string tuned="";
        float[] asks={-1,.08f,0};
        for(int k=0;k<3;k++)
            for(int tries=0;tries<4 && holds[k]<0;tries++)
            {
                int landed=c.Confirmed;
                if(!c.Request(false)){yield return null;continue;}
                yield return null;
                var thrown=c.Attack;int seq=c.Sequence;
                if(thrown==null)continue;
                tuned=thrown.id;
                float stopWas=thrown.hitStop;
                thrown.hitStop=asks[k];
                while(c.Attack==thrown && c.Sequence==seq)yield return null;
                thrown.hitStop=stopWas;
                if(c.Confirmed>landed)holds[k]=c.LastStop;
                foreach(var _ in Wait(.5f))yield return null;
            }
        Check(Mathf.Approximately(holds[0],tune.stopLight) && Mathf.Approximately(holds[1],.08f) && holds[2]==0,
            $"hit-stop is set per strike: {tuned} left to the shared rule holds {holds[0]:F3} s, given its own value it holds {holds[1]:F3} s, and given zero it does not hold at all ({holds[2]:F3})");
        Object.Destroy(block.gameObject);
        yield return null;

        // --- A real perfect guard -------------------------------------------------------------------------------------
        var foe=Var(Tribe.Scavenger,"",arena+Vector3.forward*1.5f);
        yield return null;
        int parries=c.Deflections;float gained=0;int kept=hp.CurrentHealth;
        float limit=Time.time+14;
        while(Time.time<limit && c.Deflections==parries)
        {
            bool near=foe.Strike!=null && foe.State==HuntState.Prepare && foe.AttackTime>=foe.Strike.startup-.07f;
            float was=foe.posture.Value;
            if(near)
            {
                c.SetGuardInput(true);
                foreach(var _ in Wait(.45f,()=>c.Deflections>parries))yield return null;
                gained=foe.posture.Value-was;
                c.SetGuardInput(false);
                foreach(var _ in Wait(.5f))yield return null;
            }
            else yield return null;
        }
        Check(c.Deflections>parries && Mathf.Abs(gained-foe.posture.parry)<1.5f,
            $"a perfect guard against a Scavenger's real blow adds {gained:F0} of its {foe.posture.maximum:F0} at once, five times a light cut");

        // --- The break ------------------------------------------------------------------------------------------------
        foe.posture.Clear();
        hp.ConfigureState(5000,5000,false);
        limit=Time.time+10;
        while(Time.time<limit && !(foe.Committed && foe.State==HuntState.Prepare && foe.AttackTime>.08f))yield return null;
        bool mid=foe.Committed;string cut=foe.Strike?.id;
        int foeHealth=foe.Life.CurrentHealth;int mine=hp.CurrentHealth;
        // One point short of the limit, then a real blow from the player: the creature's own answer to a break.
        foe.posture.Add(foe.posture.maximum-1,foe.transform.position+Vector3.up);
        foe.Life.ReceiveHit(new CombatImpact(p.transform,foe.transform.position+Vector3.up,"test","Blow",1,0,0));
        bool broke=foe.posture.Broken;
        float brokeAt=Time.time;
        yield return null;
        bool stopped=foe.posture.Broken && !foe.Committed;
        var held=foe.State;
        bool hurtMe=false,struck=false,finish=false;
        // Section 19: the break is an opening at any health (it was a health gate before); it ends with the break.
        while(foe.posture.Broken){hurtMe|=hp.CurrentHealth<mine;struck|=foe.Committed;finish|=foe.Open;yield return null;}
        bool closed=!foe.Open;
        float lasted=Time.time-brokeAt;
        float upAt=Time.time;
        bool alive=!foe.Life.IsDead && foe.Life.CurrentHealth>=foeHealth-1;
        foreach(var _ in Wait(8,()=>foe.Committed))yield return null;
        float waited=Time.time-upAt;
        bool again=foe.Committed;
        Check(mid && broke && stopped && !hurtMe && !struck && Mathf.Abs(lasted-foe.posture.duration)<.25f,
            $"broken in the middle of its {cut}: the blow is called off and never lands, it is helpless for {lasted:F1} s ({held}) and the player takes nothing in that time");
        Check(alive && finish && closed && foe.posture.Value<1 && again && waited>=foe.posture.respite-.1f,
            $"a break does not kill: the Scavenger keeps {foe.Life.CurrentHealth} of {foe.Life.maxHealth} health; the break opened a finishing opening at that health that closed with the break ({finish}, {closed}); it gets up by itself with an empty meter, "+
            $"holds off {waited:F1} s (at least {foe.posture.respite:F1}) and then attacks again");
        var d=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var clips=new[]{"Scavenger","Hound","Brute"}.ToDictionary(t=>t,t=>Resources.Load<MonsterDefinition>("Hunt/"+t).clips.Where(k=>k).Select(k=>k.name).ToArray());
        bool reactions=clips.All(k=>new[]{"Parried","Stunned","Recover"}.All(n=>k.Value.Any(x=>x.EndsWith(n))));
        Check(reactions && d,$"Scavenger, Hound and Brute each have their own Parried, Stunned and Recover motions for the break");

        // --- No stun-lock ---------------------------------------------------------------------------------------------
        Object.Destroy(foe.gameObject);
        foe=Var(Tribe.Scavenger,"",arena+Vector3.forward*6);
        foe.enabled=false;
        yield return null;yield return null;
        foeHealth=foe.Life.CurrentHealth;
        var m=foe.posture;
        int Count()
        {
            int n=0;
            while(!m.Broken && n<40){n++;m.Press(m.parry,foe.transform.position);}
            return n;
        }
        int cleanRecent=m.Recent;
        int first=Count();
        bool shut=!m.Press(m.maximum,foe.transform.position);
        while(m.Broken){yield return null;}
        foe.posture.Tick();
        bool guarded=!m.Press(m.maximum*10,foe.transform.position) && m.Value==0;
        foreach(var _ in Wait(.7f))yield return null;
        foe.posture.Tick();
        float give1=m.Give;int second=Count();
        while(m.Broken){yield return null;}
        foreach(var _ in Wait(.7f))yield return null;
        foe.posture.Tick();
        float give2=m.Give;int third=Count();
        int breaks=m.Breaks;
        m.forgive=.5f;m.Extend(m.Until+.01f);
        while(m.Broken){yield return null;}
        for(float end=Time.time+2.2f;Time.time<end;){foe.posture.Tick();yield return null;}
        int forgiven=m.Recent;
        Check(cleanRecent==0 && shut && guarded && first<second && second<third && give1<1 && give2<give1 && forgiven==0,
            $"no stun-lock: while broken and for a moment after, nothing adds to the meter; a Scavenger just broken braces, so the next break takes {second} perfect guards and the one after {third} instead of {first} "+
            $"(pressure counts {give1:P0}, then {give2:P0}); left alone it forgets ({forgiven} remembered after a rest). {breaks} breaks counted");

        // --- The meter drains when the creature is left alone ---------------------------------------------------------
        m.Clear();
        m.Press(60,foe.transform.position);
        float full=m.Value;
        for(float end=Time.time+m.delay-.4f;Time.time<end;){foe.posture.Tick();yield return null;}
        float heldValue=m.Value;
        for(float end=Time.time+2.4f;Time.time<end;){foe.posture.Tick();yield return null;}
        float drained=m.Value;
        Check(Mathf.Approximately(heldValue,full) && drained<full-8 && foe.Life.CurrentHealth>=foeHealth-1,
            $"the meter is kept beside health: {full:F0} holds for {m.delay:F0} s after the last pressure, then drains to {drained:F0} two seconds later; health is untouched");
        Object.Destroy(foe.gameObject);
        StatusTuning.Live.enabled=true;
    }
}
