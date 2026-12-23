using System.Collections.Generic;
using UnityEngine;

// The sealed mechanism of ExpeditionObjectives: a round vault with working clockwork (Art/SealedMechanism, brought in by SealedVaultBuild).
// Broken, only its pendulum ticks, and what is left of the train strains when somebody comes near. Given its cogs it seats them, runs,
// draws its bolts, opens like a flower and lifts what it kept; from then on it goes on turning slowly.
// Times and travel are the model's own (motion.json): every part's pose is a function of Clock and Drive, so nothing can drift apart.
public sealed class SealedVault:MonoBehaviour
{
    public enum Kind{Still,Gear,Tick,Swing,Bolt,Petal,Core}
    [System.Serializable] public sealed class Part{public string name;public Transform at;public Kind kind;public Vector3 axis,home;public Quaternion rest=Quaternion.identity;public float ratio,travel,start,end;}
    [System.Serializable] public sealed class Socket{public Transform cog;public Vector3 home,from;public float rest,ratio,start,end;}
    public Part[] parts;public Socket[] sockets;public Transform core,seat;public Light lamp,face,crown;
    public float turn=615.6f,trainStart=1.05f,trainEnd=3.75f,length=6;
    const float Carry=.45f,Running=16,Near=3.6f;
    public float Clock {get;private set;}=-1;
    public float Drive {get;private set;}
    public bool Opening=>Clock>=0 && Clock<length;
    public bool Open=>Clock>=length;
    int fitted;float life,strain=9,nextStrain;int ticked;bool sounded;readonly bool[] seated=new bool[3];Vector3 hand;
    public int Fitted=>fitted;

    // The lamp inside casts the wheels' shadows out of the windows; the other two stand for its glow on the face and, once open, on the crown.
    void OnEnable(){if(face)ShadowBudget.Fill.Add(face);if(crown)ShadowBudget.Fill.Add(crown);}
    void OnDisable(){ShadowBudget.Fill.Remove(face);ShadowBudget.Fill.Remove(crown);}
    // Three spindles always; the one that needs only two cogs has kept one of its own.
    public void Set(int needed,bool open){fitted=Mathf.Clamp(sockets.Length-needed,0,sockets.Length);Clock=open?length:-1;Drive=open?turn:0;strain=9;sounded=open;Pose();}
    public void Restore(Vector3 from)
    {
        if(Clock>=0)return;
        hand=transform.InverseTransformPoint(from);sounded=false;for(int i=0;i<seated.Length;i++)seated[i]=i<fitted;
        strain=9;Clock=fitted<sockets.Length?Mathf.Max(0,sockets[fitted].start-Carry):trainStart;
    }
    static float Ease(float a,float b,float t){t=Mathf.Clamp01((t-a)/Mathf.Max(b-a,1e-4f));return t*t*(3-2*t);}
    void Update(){Step(Time.deltaTime);}
    public void Step(float dt)
    {
        life+=dt;
        int n=Mathf.FloorToInt(life+.5f);
        if(n!=ticked){ticked=n;if(Heard(9))AudioCuePlayer.Play("VaultTick",transform.TransformPoint(0,.9f,.55f),Bus.Environment,.16f,false,200);}
        if(Clock>=0 && Clock<length)
        {
            Clock=Mathf.Min(length,Clock+dt);
            for(int i=0;i<sockets.Length;i++)if(!seated[i] && Clock>=sockets[i].end-.06f){seated[i]=true;AudioCuePlayer.Play("VaultSeat",transform.TransformPoint(sockets[i].home),Bus.Environment,.6f,false,60);}
            if(!sounded && Clock>=trainStart){sounded=true;AudioCuePlayer.Play("VaultOpen",transform.TransformPoint(0,1.2f,0),Bus.Environment,.75f,false,40);Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism,45);}
        }
        if(Clock>=trainStart)
        {
            // From rest to speed and down again, but never quite to rest: the last of it settles into the pace it keeps.
            float run=turn*Ease(trainStart,trainEnd,Clock);
            Drive=Mathf.Max(Drive+Running*dt*Ease(trainEnd-.6f,trainEnd,Clock),run);
        }
        else if(Clock<0)
        {
            strain+=dt;nextStrain-=dt;
            if(nextStrain<=0 && Heard(Near)){nextStrain=6;strain=0;AudioCuePlayer.Play("VaultStrain",transform.TransformPoint(0,.7f,.6f),Bus.Environment,.34f,false,150);}
        }
        Pose();
    }
    bool Heard(float within){var me=DungeonParty.Local<PlayerAttack>();return me && (me.transform.position-transform.position).sqrMagnitude<within*within;}
    // It takes up the slack, holds against what is missing, and lets go again.
    float Strain=>strain>1.6f?0:7*Ease(0,.35f,strain)*(1-Ease(.75f,1.5f,strain))+(strain>.35f && strain<.75f?Mathf.Sin(strain*70)*.35f:0);
    // Before the cogs are in, only what still hangs together with GearA moves with it.
    bool Joined(string part)=>part=="GearA" || part=="GearB" && fitted>0;
    void Pose()
    {
        float pull=Clock<0?Strain:0;
        foreach(var p in parts)
        {
            if(!p.at)continue;
            switch(p.kind)
            {
                case Kind.Gear:p.at.localRotation=Quaternion.AngleAxis(Mathf.Repeat((Drive+(Joined(p.name)?pull:0))*p.ratio,360),p.axis)*p.rest;break;
                case Kind.Swing:p.at.localRotation=Quaternion.AngleAxis(5*Mathf.Sin(Mathf.PI*life),p.axis)*p.rest;break;
                case Kind.Tick:
                    int n=Mathf.FloorToInt(life+.5f);float x=Mathf.Clamp01((life-n)/.0766f+.5f);
                    p.at.localRotation=Quaternion.AngleAxis(-12*((n-.5f+x)%30),p.axis)*p.rest;break;
                case Kind.Petal:p.at.localRotation=Quaternion.AngleAxis(p.travel*Ease(p.start,p.end,Clock),p.axis)*p.rest;break;
                case Kind.Bolt:case Kind.Core:p.at.localPosition=p.home+p.axis*(p.travel*Ease(p.start,p.end,Clock));break;
            }
        }
        for(int i=0;i<sockets.Length;i++)
        {
            var s=sockets[i];bool kept=i<fitted;bool shown=kept || Clock>=Mathf.Max(0,s.start-Carry);
            if(s.cog.gameObject.activeSelf!=shown)s.cog.gameObject.SetActive(shown);
            if(!shown)continue;
            float carried=kept?1:Ease(s.start-Carry,s.start,Clock),slid=kept?1:Ease(s.start,s.end,Clock);
            var off=s.home+s.from;
            s.cog.localPosition=carried<1?Vector3.Lerp(hand,off,carried)+Vector3.up*(.18f*Mathf.Sin(Mathf.PI*carried)):Vector3.Lerp(off,s.home,slid);
            s.cog.localRotation=Quaternion.AngleAxis(Mathf.Repeat(s.rest+(Drive+(kept?pull:0))*s.ratio,360),-Vector3.forward);
        }
        if(lamp){float wake=Mathf.Clamp01(Ease(trainStart,length,Clock));lamp.intensity=Mathf.Lerp(1.5f,3,wake);}
        if(face)face.intensity=Mathf.Lerp(.8f,1.3f,Ease(0,trainStart,Clock));
        if(crown){float up=Ease(4.2f,length,Clock);crown.intensity=3.2f*up;crown.enabled=up>0;}
    }
}
