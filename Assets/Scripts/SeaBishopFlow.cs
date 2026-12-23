using UnityEngine;

// How one blow of the Walking Chapel, and of the Sea Bishop, becomes the next (BossFlow.cs has the idea). The crab goes on with
// whichever limb is free: it is heavy, so its strings are short and what comes behind it is answered with its belly. He is
// quicker, and his strings are longer: the haft that missed comes back round, what is on the line is drawn onto the prongs, and
// a guard is answered from under the floor. The great openings (the Slam, the Hour) are never carried on from.
public sealed partial class SeaBishop
{
    readonly BossFlow flow=new(){restraint=.8f};
    public BossFlow Flow=>flow;
    // Trials: he goes on even while he is held to one blow.
    [System.NonSerialized] public bool Flowing;
    MonsterStrike carried;bool caught;float after=-1;
    void FlowAwake()
    {
        const RoyalOutcome M=RoyalOutcome.Missed,S=RoyalOutcome.Struck,B=RoyalOutcome.Blocked,P=RoyalOutcome.Parried;
        BossLink L(string from,RoyalOutcome on,string to,float at,float enter,float weight,float near=0,float far=99,float blend=.3f,float turn=70,bool rare=false,float left=-75,float right=75)
            =>flow.Add(from,on,to,at,enter,weight,near,far,blend,turn,0,rare,left,right);
        // ---- The Walking Chapel ----
        // Out of reach of the crusher: the other claw, a charge after them, or, if they have gone round it, down on them.
        L("CrabPincer",M,"CrabShear",.35f,.25f,1.4f,0,5.4f);
        L("CrabPincer",M,"CrabScuttle",.35f,.1f,1.3f,5.6f,16,rare:true);
        L("CrabPincer",M,"CrabSlam",.35f,.35f,1.6f,0,7,rare:true,left:75,right:-75);
        L("CrabPincer",S,"CrabShear",.35f,.25f,1.2f,0,5.4f);
        L("CrabPincer",S,"CrabFroth",.35f,.2f,.9f,3,14);
        L("CrabPincer",B,"CrabSlam",.35f,.35f,1.1f,0,6,rare:true);
        L("CrabPincer",B,"CrabShear",.35f,.25f,.9f,0,5.4f);
        L("CrabPincer",P,"CrabShutter",0,0,1,0,6);
        L("CrabShear",M,"CrabPincer",.4f,.25f,1.3f,0,5.6f);
        L("CrabShear",M,"CrabScuttle",.4f,.1f,1.2f,5.6f,16,rare:true);
        L("CrabShear",M,"CrabSlam",.4f,.35f,1.5f,0,7,rare:true,left:75,right:-75);
        L("CrabShear",S,"CrabPincer",.4f,.2f,1,0,5.6f);
        L("CrabShear",B,"CrabPincer",.4f,.2f,1,0,5.6f);
        L("CrabShear",B,"CrabSlam",.4f,.35f,1,0,6,rare:true);
        L("CrabShear",P,"CrabSlam",0,.2f,.9f,0,6.5f);
        // It has run past them, or into them.
        L("CrabScuttle",M,"CrabSlam",.7f,.3f,1.4f,0,7,rare:true,blend:.4f,left:75,right:-75);
        L("CrabScuttle",M,"CrabFroth",.7f,.1f,1,6,18,blend:.4f);
        L("CrabScuttle",S,"CrabPincer",.7f,.2f,1.2f,0,5.8f,blend:.4f);
        L("CrabToll",RoyalOutcome.Any,"CrabScuttle",.4f,.1f,1.3f,6,18,rare:true);
        L("CrabToll",RoyalOutcome.Any,"CrabPincer",.4f,.2f,1,0,5.4f);
        L("CrabFroth",RoyalOutcome.Any,"CrabScuttle",.35f,.1f,1.2f,6,18,rare:true);
        L("CrabFroth",RoyalOutcome.Any,"CrabPincer",.35f,.2f,1.1f,0,5.4f);
        // The doors have burst open on somebody, on a guard, or on nobody.
        L("CrabShutter",M,"CrabPincer",.3f,.2f,1.1f,0,5.4f);
        L("CrabShutter",M,"CrabScuttle",.3f,.1f,1.2f,6,16,rare:true);
        L("CrabShutter",B,"CrabShear",.3f,.2f,1.2f,0,5.4f);
        L("CrabShutter",S,"CrabFroth",.3f,.1f,.9f,4,14);
        L("CrabShutter",S,"CrabScuttle",.3f,.1f,1.1f,6,16,rare:true);
        L("CrabBrood",RoyalOutcome.Any,"CrabFroth",.35f,.1f,1,3,18);
        L("CrabBrood",RoyalOutcome.Any,"CrabToll",.35f,.3f,.6f,7,40,rare:true);

        // ---- The Sea Bishop ----
        // Stepped aside from the prongs: the haft comes round after them. Stepped back: the water does.
        L("BishopThrust",M,"BishopReap",.2f,.2f,1.6f,0,5.2f,blend:.25f,turn:150,left:-140,right:140);
        L("BishopThrust",M,"BishopHarpoon",.25f,.2f,1.2f,6,20,blend:.25f,turn:140);
        L("BishopThrust",M,"BishopCrescent",.25f,.1f,1,5.2f,16,blend:.25f,turn:140);
        L("BishopThrust",S,"BishopReap",.2f,.2f,1.3f,0,5.2f,blend:.25f,turn:140);
        L("BishopThrust",B,"BishopFont",.2f,.3f,1.1f,0,8,blend:.25f);
        L("BishopThrust",B,"BishopReap",.2f,.2f,.9f,0,5.2f,blend:.25f,turn:140);
        L("BishopThrust",P,"BishopBreach",0,.1f,.7f,0,9,rare:true,blend:.25f);
        L("BishopThrust",P,"BishopReap",0,.1f,.6f,0,5,blend:.25f,turn:140);
        L("BishopReap",M,"BishopThrust",.3f,.55f,1.4f,0,7,blend:.3f,turn:150,left:-120,right:120);
        L("BishopReap",M,"BishopCrescent",.3f,.1f,1.1f,5,16,blend:.3f,turn:140);
        L("BishopReap",S,"BishopThrust",.3f,.5f,1.2f,0,7,blend:.3f,turn:140);
        L("BishopReap",B,"BishopFont",.3f,.3f,1,0,8,blend:.3f);
        L("BishopReap",B,"BishopThrust",.3f,.5f,1,0,7,blend:.3f,turn:140);
        L("BishopReap",P,"BishopThrust",0,.35f,.8f,0,7,blend:.3f,turn:150);
        // Whoever is on the line has been drawn to arm's length; whoever is not is still a long way off. When it is back in his hand.
        L("BishopHarpoon",S,"BishopReap",-1,.2f,1.5f,0,5.2f,blend:.25f,turn:150,left:-140,right:140);
        L("BishopHarpoon",S,"BishopThrust",-1,.5f,1,0,7,blend:.25f,turn:150);
        L("BishopHarpoon",M,"BishopCrescent",-1,.1f,1.2f,4,20,blend:.25f,turn:140);
        L("BishopHarpoon",M,"BishopThrust",-1,.5f,1.2f,0,6.5f,blend:.25f,turn:150);
        L("BishopBreach",RoyalOutcome.Any,"BishopReap",.45f,.2f,1.3f,0,5.2f,blend:.3f,turn:150,left:-150,right:150);
        L("BishopBreach",RoyalOutcome.Any,"BishopCrescent",.45f,.1f,1,5.2f,18,blend:.3f,turn:150,left:-120,right:120);
        L("BishopFont",RoyalOutcome.Any,"BishopThrust",.3f,.5f,1.1f,0,6.6f,blend:.3f,turn:150);
        L("BishopFont",RoyalOutcome.Any,"BishopHarpoon",.3f,.2f,1.1f,6.6f,20,rare:true,blend:.3f,turn:140);
        L("BishopFont",RoyalOutcome.Any,"BishopHusk",.3f,.45f,.6f,5,24,rare:true,blend:.3f,turn:140);
        // The prongs are still wide from the second wave: the nearest thing to hand is the haft.
        L("BishopCrescent",RoyalOutcome.Any,"BishopReap",.3f,.15f,1.2f,0,5,blend:.25f,turn:150,left:-140,right:140);
        L("BishopCrescent",RoyalOutcome.Any,"BishopThrust",.3f,.5f,.9f,3,6.8f,blend:.3f,turn:150);
        L("BishopCrescent",RoyalOutcome.Any,"BishopBreach",.3f,.1f,1,6,30,rare:true,blend:.3f);
        // Two of them now.
        L("BishopHusk",RoyalOutcome.Any,"BishopHarpoon",.3f,.2f,1.1f,6,20,rare:true,blend:.3f,turn:140);
        L("BishopHusk",RoyalOutcome.Any,"BishopCrescent",.3f,.1f,1,4,18,blend:.3f,turn:140);
        L("BishopHusk",RoyalOutcome.Any,"BishopThrust",.3f,.5f,1,0,6.6f,blend:.3f,turn:150);
        Brain.Answer=m=>Aside(m)?(false,1):(true,1);
    }
    int Most=>Now==Phase.Chapel?Life.HealthPercent>.75f?2:3:Life.HealthPercent<.3f?4:3;
    bool Carries=>!DungeonParty.Guest && !scene && (!pinned || Flowing) && Brain.Target;
    void FlowBegin(MonsterStrike m)
    {
        after=-1;caught=false;
        if(m==null){carried=null;flow.End();return;}
        if(m==carried){carried=null;return;}
        carried=null;flow.Listen(Party(),transform,s=>Same(flow.Now,s.id));flow.Begin(m.id);
    }
    static bool Same(string blow,string rule)=>blow==rule || blow=="CrabSlam" && rule=="CrabWash";
    BossLink Next(float from,float to,bool called=false,bool turned=false)
    {
        return flow.Weigh(from,to,Most,0,Brain.Target.transform.position-transform.position,transform.forward,Can,called,turned);
    }
    bool Can(BossLink l)
    {
        var m=Move(l.to);if(m==null || l.rare && !Flowing && !Brain.Ready(m))return false;
        switch(l.to)
        {
            case "CrabToll":if(BellGone)return false;break;
            case "BishopBreach":if(Drained || DepthAt(transform.position)<=.4f)return false;break;
            case "BishopFont" or "BishopCrescent":if(Drained)return false;break;
            case "BishopHarpoon":if(spear)return false;break;
            case "BishopHusk":if(!husk || !husk.Ready)return false;break;
        }
        return Brain.Clear(Brain.Target.transform.position+Vector3.up*.9f,Brain.Target.transform);
    }
    // Turned aside. He goes on regardless, or is stopped as he always was: the posture is paid either way.
    bool Aside(MonsterStrike m)
    {
        if(!Carries || m==null || !Same(flow.Now,m.id) || flow.Pending!=null)return false;
        var l=Next(0,0,false,true);if(l==null)return false;
        flow.Note(RoyalOutcome.Parried);flow.Pending=l;return true;
    }
    // Carried into this blow he comes round onto them, until it is fixed.
    void Come(MonsterStrike m,float t)
    {
        if(flow.Last==null || !Brain.Target || t>m.startup*(m.id=="CrabScuttle"?.5f:.72f))return;
        var to=Flat(Brain.Target.transform.position-transform.position);if(to.sqrMagnitude<.04f)return;
        transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),flow.Last.turn*Time.deltaTime);
    }
    void Onward(MonsterStrike m)
    {
        // It may have run into a pier, or been stranded, since the frame began.
        if(!Carries || current!=m || Brain.Strike!=m || !Brain.enabled)return;
        if(flow.Pending!=null){Go(flow.Pending);return;}
        float t=Brain.AttackTime-m.startup-m.active;if(t<0)return;
        BossLink l=null;
        if(caught){caught=false;l=Next(0,0,true);}
        l??=Next(after,t);after=t;
        if(l!=null)Go(l);
    }
    void Go(BossLink l)
    {
        var m=Move(l.to);flow.Pending=null;
        if(!Brain.Carry(m,l.enter,l.blend))return;
        flow.Take(l);carried=m;
        // The longer the string, the longer he stands after it.
        nextPick=Time.time+m.Duration-l.enter+(Now==Phase.Chapel?.55f:.4f)+.3f*(flow.Blows-1);
        if(DepthAt(transform.position)>.05f)SeaFoam.Splash(Skin(transform.position),Now==Phase.Chapel?1.2f:.7f,.6f,Now==Phase.Chapel?14:8);
    }
}
