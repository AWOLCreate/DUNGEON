using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// How one blow of the Colossus becomes the next (BossFlow.cs has the idea). Links go from action to action of his book. Cold,
// the hammer's own weight decides: he goes on with whatever is not stuck under it, and turns no faster than he ever did. Hot, each
// burst runs into another as long as there are shutters left to burn: two burns to a string, three when he is nearly done.
// The last blow always keeps its whole opening, and a longer string is followed by a longer breath.
public sealed partial class IronColossus
{
    readonly BossFlow flow=new(){restraint=.35f};
    public BossFlow Flow=>flow;
    // Trials: he goes on even while he does only what he is told.
    [System.NonSerialized] public bool Flowing;
    bool taken,begun;float past0=-1;
    // The first beat of an action as each link comes into it, made once.
    readonly Dictionary<(BossLink,ColossusBeat),ColossusBeat> ways=new();
    void FlowReady()
    {
        const RoyalOutcome M=RoyalOutcome.Missed,S=RoyalOutcome.Struck,B=RoyalOutcome.Blocked,P=RoyalOutcome.Parried,Any=RoyalOutcome.Any;
        flow.links.Clear();
        BossLink L(string from,RoyalOutcome on,string to,float at,float enter,float weight,float near,float far,float blend=.35f,bool rare=false,float left=-80,float right=80)
            =>flow.Add(from,on,to,at,enter,weight,near,far,blend,0,0,rare,left,right);
        // ---- Cold iron ----
        // The cap is in the floor. The claw is free, and so are the boots; from far off he drags it out along the ground.
        L("Hammer",M,"Rake",.45f,0,1.2f,2.5f,6.5f);
        L("Hammer",M,"Stomp",.45f,0,1.4f,0,3.6f,left:-179,right:179);
        L("Hammer",M,"Fault",.45f,.45f,1.2f,5.5f,13,rare:true);
        L("Hammer",S,"Rake",.45f,0,1.2f,2.5f,6.5f);
        L("Hammer",S,"Stomp",.45f,0,1,0,3.6f,left:-179,right:179);
        // The swing has carried past them.
        L("Sweep",M,"Haul",.45f,.05f,1.3f,6.5f,9.5f,blend:.6f,rare:true);
        L("Sweep",M,"Rake",.45f,0,1.1f,2.5f,6.5f,blend:.6f);
        L("Sweep",M,"Stomp",.45f,0,1.2f,0,3.4f,blend:.4f,left:-179,right:179);
        L("Sweep",S,"Rake",.45f,0,1,2.5f,6.5f,blend:.6f);
        L("Sweep",S,"Stomp",.45f,0,1,0,3.4f,blend:.4f,left:-179,right:179);
        L("Sweep",B,"Rake",.45f,0,1.3f,2.5f,6.5f,blend:.6f);
        L("Sweep",P,"Hammer",0,0,.8f,2.8f,5.6f,blend:.4f);
        // Dragged in: under the boot. Not dragged in: the hammer is already on its way round.
        L("Rake",S,"Stomp",.3f,0,1.4f,0,3.6f,blend:.3f,left:-179,right:179);
        L("Rake",S,"Hammer",.3f,.15f,1,2.8f,5);
        L("Rake",M,"Sweep",.3f,.05f,1.2f,3.6f,6.4f,blend:.55f);
        L("Rake",M,"Hammer",.3f,.15f,1,2.8f,5);
        L("Rake",M,"Stomp",.3f,0,1.1f,0,3.4f,blend:.3f,left:-179,right:179);
        L("Rake",M,"Fault",.3f,.1f,1,6.5f,13,rare:true);
        L("Rake",B,"Stomp",.3f,0,1.1f,0,3.6f,blend:.3f,left:-179,right:179);
        L("Rake",B,"Hammer",.3f,.15f,1,2.8f,5);
        L("Stomp",M,"Hammer",.35f,.1f,1.1f,2.8f,5.2f);
        L("Stomp",M,"Sweep",.35f,.05f,1.2f,3.6f,6.4f,blend:.55f);
        L("Stomp",S,"Sweep",.35f,.05f,1.2f,3.4f,6.4f,blend:.55f);
        L("Stomp",S,"Hammer",.35f,.1f,.9f,2.8f,5);
        L("Stomp",Any,"Rake",.35f,0,1.2f,2.5f,6.5f);
        L("Stomp",M,"Fault",.35f,.1f,1.1f,6.5f,13,rare:true);
        L("Fault",Any,"Rake",.4f,0,1.1f,2.5f,6.5f);
        L("Fault",Any,"Haul",.4f,.05f,1.3f,6.5f,9.5f,rare:true);
        L("Fault",Any,"Hammer",.4f,.1f,1.1f,2.8f,5.2f);
        // Thrown back off the shoulder, or stood up to it.
        L("Haul",S,"Fault",.45f,.1f,1.2f,5,13,rare:true);
        L("Haul",S,"Hammer",.45f,.1f,1,2.8f,5.2f);
        L("Haul",B,"Sweep",.35f,.15f,1.4f,3.4f,6.6f,blend:.6f);
        L("Haul",P,"Hammer",.3f,.05f,1,2.8f,5.4f);
        L("Haul",M,"Sweep",.35f,.15f,1.2f,3.4f,6.6f,blend:.6f);
        L("Haul",M,"Stomp",.35f,0,1.2f,0,3.4f,left:-179,right:179);
        // ---- Uncontained ----
        // (A Rush that has gone by on somebody's left turns into the Hook, and one that has stopped on their toes into the Backdraft: After.)
        L("Rush",Any,"Piston",.15f,.05f,1.3f,2.8f,5.5f,blend:.3f,left:-34,right:34);
        L("Hook",B,"Piston",.05f,.05f,1.3f,2.8f,5.5f,blend:.5f);
        L("Hook",M,"Backdraft",.05f,0,1.3f,0,3.6f,blend:.95f);
        L("Hook",M,"Rush",.05f,.05f,1.1f,6.5f,14,blend:.55f,rare:true);
        L("Hook",P,"Piston",0,0,.8f,2.8f,6.2f,blend:.75f,left:-90,right:90);
        L("Piston",M,"Hook",.35f,.12f,1.3f,2.5f,7.6f,blend:.8f,left:35,right:172);
        L("Piston",M,"Rush",.35f,.15f,1.1f,6.5f,14,blend:.3f,rare:true);
        L("Piston",Any,"Backdraft",.35f,.05f,1.2f,0,3.5f,blend:.8f);
        // He has thrown himself clear, and the lane is open again.
        L("Backdraft",Any,"Rush",.03f,.05f,1.3f,6.5f,14,blend:.5f);
        L("Backdraft",Any,"Piston",.03f,.05f,1.2f,2.8f,6.2f,blend:.55f);
        L("Backdraft",Any,"Crosscut",.03f,0,1.2f,3,9,blend:.4f);
        L("Backdraft",M,"Vault",.03f,.2f,1,8,14,blend:.6f,rare:true);
        L("Crosscut",Any,"Piston",.05f,.05f,1.3f,2.8f,5.5f,blend:.3f);
        L("Crosscut",M,"Hook",.05f,.1f,1.1f,2.5f,7.6f,blend:.25f,left:35,right:172);
        L("Vault",Any,"Piston",.35f,.3f,1.4f,2.8f,5.5f,blend:.3f);
    }
    int Most=>Hot?3:Brain.Life.HealthPercent>.7f?2:3;
    int BurnsMost=>Brain.Life.HealthPercent<.3f?3:2;
    bool Carries=>!DungeonParty.Guest && (!Puppet || Flowing) && Act!=null && !Act.ultimate && !due && !freed && Brain.Target;
    bool Heard(MonsterStrike s)=>strike!=null && s.id==strike.id;
    void FlowBeat(ColossusBeat b)
    {
        past0=-1;
        if(index==0 && !taken)begun=false;
        if(b.strike=="")return;
        // The jump before a Crosscut comes first, and belongs to it.
        if(taken){taken=false;return;}
        if(!begun){begun=true;flow.Listen(Party(),transform,Heard);flow.Begin(Act.id);return;}
        flow.Step(book.actions.FirstOrDefault(a=>a.phase==Act.phase && !a.ultimate && a.beats.Any(x=>x.strike==b.strike))?.id??b.strike);
    }
    BossLink Onto(float from,float to,bool turned=false)
        =>flow.Weigh(from,to,Most,0,To(Brain.Target),transform.forward,Can,false,turned);
    bool Can(BossLink l)
    {
        var a=book.Action(l.to);var foe=Brain.Target;
        if(a==null || l.rare && !Flowing && !director.Ready(l.to))return false;
        if(Hot && burnsSpent+a.burns>BurnsMost)return false;
        return Fits(a,foe,To(foe).magnitude,l.enter) && Seen(foe);
    }
    // Turned aside: he goes on, or is stopped as he always was. The posture is paid either way.
    bool Aside()
    {
        if(!Carries || flow.Now=="" || flow.Pending!=null)return false;
        var l=Onto(0,0,true);if(l==null)return false;
        flow.Note(RoyalOutcome.Parried);flow.Pending=l;return true;
    }
    bool Onward(ColossusBeat b,float t)
    {
        if(strike==null || Brain.Strike!=strike || !Carries)return false;
        if(flow.Pending is BossLink p){Go(p);return true;}
        float past=t-strike.startup-strike.active;if(past<0)return false;
        var l=Onto(past0,past);past0=past;
        if(l==null)return false;
        Go(l);return true;
    }
    void Go(BossLink l)
    {
        var a=book.Action(l.to);var foe=Brain.Target;
        EndBeat();flow.Take(l);Say("link "+l.after+" "+l.to+" "+l.on);
        // It was not his choice of the moment: it keeps him from it for half as long, so that he is not left with nothing to throw.
        director.Note(l.to,a.cooldown*.5f);
        line.Clear();line.AddRange(a.beats);
        if(l.to=="Stomp"){Boot(foe.transform.position,out var bone,out _,out _);line.RemoveAll(x=>!x.strike.EndsWith(bone[^1].ToString()));}
        if(!ways.TryGetValue((l,line[0]),out var first)){first=JsonUtility.FromJson<ColossusBeat>(JsonUtility.ToJson(line[0]));first.enter=l.enter;first.blend=l.blend;ways[(l,line[0])]=first;}
        line[0]=first;Brain.Ease(first.clip,l.blend,"HammerTip","ShoulderR");
        Act=a;index=-1;taken=true;
        // What the last burn shut snaps open again for this one.
        if(Hot)
        {
            refillUntil=0;int need=Mathf.Min(Shutters,4*a.burns);
            if(fuel<need){fuel=need;AudioCuePlayer.Play("ColossusShutter",Brain.Motion.Point("HammerJet"),Bus.Attacks,.6f,false,40);}
        }
        Next();
    }
}
