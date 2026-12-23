using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Every link of the Colossus's flow, one by one (-only flow1 cold, flow2 hot): the blow it grows out of is thrown, and missed,
// taken, held or turned as the link asks; the quarry stands where the link wants them; he has to go on to that blow, give
// warning of it, keep the whole opening of the last, and not jump from one pose to the other.
public static partial class ColossusTrial
{
    static IEnumerator Flows(int phase)
    {
        Time.captureFramerate=60;
        yield return Awake(phase);yield return Arm("ArmoryIronShortsword");
        var only=Arg("-links","");var all=boss.Flow.links.Where(l=>Act(l.after).phase==phase && (only=="" || only.Contains(l.after+">"+l.to) || only.Contains(l.after+">*"))).ToArray();
        foreach(var l in all)
        {
            var next=Act(l.to).beats.First(Main);var m=boss.Brain.data.attacks.First(a=>a.id==next.strike);
            if(l.Warning(m)<(m.blockable?.6f:.7f))Ok(false,$"{l.after} to {l.to} gives only {l.Warning(m):0.00} s");
        }
        Ok(all.All(l=>Act(l.to).phase==phase),$"{all.Length} links, each within its half");
        var lands=new Dictionary<string,float>();string link="";BossLink ask=null;
        float own=0;
        void Hear(string w){if(w.StartsWith("link "))link+=w[5..]+"; ";}
        // The strike of the action that was begun, or null once he has gone on.
        string First(string id)=>link=="" && boss.Beat!=null && Main(boss.Beat) && Act(id).beats.Any(b=>b.strike==boss.Beat.strike)?boss.Beat.strike:null;
        foreach(var id in all.Select(l=>l.after).Distinct())
        {
            yield return Ready(id);var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);Face();
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            var at=Vector3.zero;yield return Play(()=>{var tip=boss.transform.InverseTransformPoint(boss.Bone("HammerTip"));if(at!=Vector3.zero && boss.BeatTime>.1f){float v=(tip-at).magnitude/Time.deltaTime;if(v>own){own=v;Note($"{id} by himself {v:0} m/s at {boss.BeatTime:0.00}");}}at=tip;if(First(id) is string s && Hits(s)>0 && !lands.ContainsKey(id))lands[id]=boss.BeatTime;});
            if(!lands.ContainsKey(id)){var s=Act(id).beats.First(Main).strike;lands[id]=boss.Brain.data.attacks.First(a=>a.id==s).startup;}
        }
        float most=0,deep=9;string jump="";
        foreach(var l in all)
        {
            var on=l.on==RoyalOutcome.Any?RoyalOutcome.Missed:l.on;bool went=false;string got="";
            for(int go=0;go<3 && !went;go++)
            {
                yield return Ready(l.after,l.after=="Backdraft"?8:l.to is "Rush" or "Vault"?16:float.NaN);if(phase==2)Health(.25f);
                var c=Centre(l.after);Put(At(c.x,c.y));yield return Wait(2);Face();
                for(int i=0;i<60 && fight.Phase==CombatPhase.Parry;i++)yield return null;
                link="";ask=l;boss.Flow.Only=l.to;boss.Flow.restraint=0;boss.Flowing=true;boss.Said+=Hear;life.Invulnerable=false;fight.RefillReserves();
                if(!boss.Command(l.after)){boss.Said-=Hear;got="did not begin";continue;}
                bool raised=false;float linked=-1,over=-1,ended=-1;var was=Vector3.zero;string last="";float fast=0,low=9;string when="";
                yield return Play(()=>
                {
                    if(First(l.after) is string s)
                    {
                        var m=boss.Brain.data.attacks.First(a=>a.id==s);float t=boss.BeatTime,spent=m.startup+m.active;
                        if(on is RoyalOutcome.Blocked or RoyalOutcome.Parried && !raised && t>=lands[l.after]-(on==RoyalOutcome.Blocked?.6f:.09f)){raised=true;Face();fight.Guard(true);}
                        if(on==RoyalOutcome.Missed && t>=m.startup-.15f && t<spent-.05f)Put(hall.TransformPoint(0,0,-22));
                        else if(t>=spent-.05f && boss.Flow.Pending==null){var p=Centre(l.to);Put(At(p.x,p.y));}
                    }
                    if(link!="" && linked<0){linked=Time.time;fight.Guard(false);}
                    // How far the head of the hammer goes in a frame while the body is on its way from one blow to the other.
                    var tip=boss.transform.InverseTransformPoint(boss.Bone("HammerTip"));
                    if(linked>0 && Time.time-linked<l.blend && was!=Vector3.zero){float v=(tip-was).magnitude/Time.deltaTime;if(tip.y<low){low=tip.y;}deep=Mathf.Min(deep,tip.y);if(v>fast){fast=v;when=$"at {Time.time-linked:0.00} s, {was:0.0} to {tip:0.0}";}if(v>most){most=v;jump=l.after+" to "+l.to;}}
                    // And how fast he swings it himself, wind-up and blow.
                    if(linked<0 && was!=Vector3.zero && boss.BeatTime>.1f)own=Mathf.Max(own,(tip-was).magnitude/Time.deltaTime);
                    was=tip;
                    if(linked>0 && Main(boss.Beat) && boss.Brain.State==HuntState.Active){last=boss.Beat.strike;over=Time.time;}
                    ended=Time.time;
                },20);
                boss.Said-=Hear;fight.Guard(false);
                Note($"{l.after} to {l.to}: hammer {fast:0} m/s, lowest {low:0.00} m, blend {l.blend}, {when}");
                went=link=="" ? false : link.StartsWith($"{l.after} {l.to} {l.on}");got=link==""?"none":link;
                if(went)
                {
                    var a=Act(l.to);float opening=ended-over,due=a.beats.Max(b=>b.opening);
                    if(opening<due-.12f && over>0)Ok(false,$"{l.after} to {l.to}: his opening is {opening:0.00} of {due:0.00} s");
                    if(link.Count(x=>x==';')!=1)Ok(false,$"{l.after} to {l.to}: {link}");
                }
            }
            Ok(went,$"{l.after} {l.on.ToString().ToLower()}: {l.to} follows{(went?"":" (got "+got+")")}");
        }
        boss.Flowing=false;boss.Flow.Only="";boss.Flow.restraint=.35f;Heal();
        Ok(deep>-.35f,$"nor does it go through the floor ({deep:0.00} m at the lowest)");
        Ok(most<Mathf.Max(own*1.35f,60),$"the hammer never leaps between two blows ({most:0.0} m/s at most, {jump}; {own:0.0} in a blow)");
    }
}
