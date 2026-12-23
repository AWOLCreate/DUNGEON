using System.Collections.Generic;
using UnityEngine;

// From one blow into the next. A creature with links (MonsterDefinition.links) does not go back to its guard between blows: when one has
// spent itself, the next may grow out of the place it has left the body in. What follows depends on what became of the blow: whether it
// touched nobody, hurt, was taken on a guard, or was turned aside. It follows only somebody who is still there to be reached, never repeats a
// blow within a string, and the last blow of a string plays out its whole recovery and is paid for with a longer rest: that is the opening.
public sealed partial class MonsterBrain
{
    // Trials switch it off to measure the rest.
    public static bool Linking=true;
    public BlowOutcome Outcome {get;private set;}
    // Which blow of the string this is, and the link that led to it (none for the first).
    public int Blow {get;private set;}
    public MonsterLink Joined {get;private set;}
    public int Follows {get;private set;}
    readonly HashSet<string> thrown=new();
    float known,weighed;
    MonsterLink recoil;
    void Fresh(){Joined=recoil=null;Blow=1;Outcome=BlowOutcome.Missed;known=weighed=0;thrown.Clear();}
    MonsterStrike Named(string id){foreach(var a in data.attacks)if(a.id==id)return a;return null;}
    // How long before it lands the creature starts to move into it.
    float Lead(MonsterStrike m)=>Joined==null?m.startup*.43f:Mathf.Min(m.startup*.43f,Joined.beat*.6f);
    // A blow has met somebody. The one it hunts counts before anyone else it touches.
    void Touched(Health who,bool hurt,bool guarded)
    {
        if(Strike==null || !hurt && !guarded || who!=Target && Outcome!=BlowOutcome.Missed)return;
        Outcome=guarded?BlowOutcome.Blocked:BlowOutcome.Struck;known=AttackTime;
    }
    bool Reachable(MonsterStrike m)
    {
        if(m==null || !Target || Target.IsDead || thrown.Contains(m.id))return false;
        var to=Flat(Target.transform.position-Pos);float range=to.magnitude,off=Vector3.Angle(transform.forward,to);
        if(m.flank)
        {
            if(off<=60 || range>m.reach || m.side!=0 && m.side!=(Vector3.Dot(transform.right,to)<0?1:-1))return false;
        }
        else if(off>75 || range<m.minimum-.2f || range>m.reach+.1f || m.advance>0 && !Free(to.normalized,Mathf.Min(m.advance,Mathf.Max(0,range-Size-.6f))))return false;
        return Clear(Target.transform.position+Vector3.up*.84f,Target.transform);
    }
    MonsterLink Choose(string after,BlowOutcome came,float from,float to,out MonsterStrike next)
    {
        MonsterLink choice=null;next=null;float total=data.restraint;
        foreach(var l in data.links)
        {
            if(l.after!=after || l.on!=came && (l.on!=BlowOutcome.Any || came==BlowOutcome.Parried))continue;
            // What answers a hit or a guard waits until there has been one.
            float moment=l.on is BlowOutcome.Struck or BlowOutcome.Blocked?Mathf.Max(l.at,known):l.at;
            if(moment<from || moment>=to)continue;
            var m=Named(l.next);
            if(l.weight<=0 || !Reachable(m))continue;
            total+=l.weight;
            if(Random.value*total<l.weight){choice=l;next=m;}
        }
        return choice;
    }
    // Called while a blow is under way; true when the next one has taken over.
    bool Continue()
    {
        float t=AttackTime,from=weighed;weighed=t;
        if(!Linking || data.links==null || data.links.Length==0 || t<Strike.startup || Blow>=data.longest)return false;
        thrown.Add(Strike.id);
        var l=Choose(Strike.id,Outcome,from,t,out var next);
        if(l==null)return false;
        Follow(l,next);return true;
    }
    void Follow(MonsterLink l,MonsterStrike next)
    {
        Enter(HuntState.Prepare);Strike=priorMove=next;attempts++;Follows++;Blow++;
        Joined=l;Outcome=BlowOutcome.Missed;known=0;parried=false;
        // It is already on its way: the wind-up has only the link's beat left to run.
        began=Time.time-(next.startup-l.beat);weighed=AttackTime;
        resolved.Clear();SetOut(next,next.Travels?WayTime(next,AttackTime):0);reuse[next]=began+next.Duration+next.cooldown*RageCooldownFactor;
        warning=AudioCuePlayer.Play(next.id,Eye,Bus.Attacks,.64f,false,25,next.cue);
        if(next.defense==Defense.None)AudioCuePlayer.Play("Warning",Eye,Bus.Attacks,.41f,false,27);
    }
    // Turned aside without losing its balance, it may let itself be thrown back and come again, wide and slow. Until the
    // new blow's own armour sets in, if it has any, a hit stops it; and it is the last blow of the string.
    bool Recoil()
    {
        if(!Linking || data.links==null || data.links.Length==0)return false;
        thrown.Add(Strike.id);
        recoil=Choose("Parried",BlowOutcome.Parried,0,float.MaxValue,out _);
        if(recoil==null)return false;
        parried=true;resume=Time.time+recoil.at;immune=Time.time;
        Enter(HuntState.Stagger);
        return true;
    }
    bool Return()
    {
        var l=recoil;recoil=null;
        if(l==null || State!=HuntState.Stagger || !parried)return false;
        var next=Named(l.next);
        if(!Reachable(next))return false;
        Follow(l,next);Blow=Mathf.Max(Blow,data.longest);return true;
    }
    // The body between two blows, and in the one that follows.
    void PoseLinked()
    {
        float left=Strike.startup-AttackTime;
        if(left>0 && Joined.clip.Length>0)motion.Play(Joined.clip,1-left/Joined.beat,1,.06f);
        else if(Joined.clip.Length>0)motion.Play(Strike.id,AttackTime/Strike.Duration);
        else motion.Carry(Strike.id,AttackTime/Strike.Duration,1/Strike.Duration,Joined.beat*.72f);
    }
}
