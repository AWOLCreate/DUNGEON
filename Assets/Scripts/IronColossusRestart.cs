using System.Linq;
using UnityEngine;

// The restart. The first time he lives through crossing half his health he is allowed to finish what he is doing, or to
// be finished with what is being done to him, and then he dies: eight seconds in one take, with nothing in it that hurts.
// The hammer that held him up is lit, and stands him up again. From there on the hammer carries him.
public sealed partial class IronColossus
{
    [Header("Restart")]
    [Tooltip("Fraction of health at which he stops and starts again. It happens once.")]
    [Range(.1f,.9f)] public float breachAt=.5f;
    [Tooltip("Seconds of the Breach clip.")]
    public float breachSeconds=8;
    [Tooltip("Extra harm from a blow to the open furnace while he is spent, as a share of that blow.")]
    public float coreBonus=.5f;
    public int Breaches {get;private set;}
    public bool Breached=>Breaches>0;
    public float BreachedAt {get;private set;}=-1;
    public float SettledAt {get;private set;}=-1;
    public float BreachTime=>Now==Phase.Breaching?Time.time-BreachedAt:0;
    public int CoreBonusHits {get;private set;}
    public int HazardsCleared {get;private set;}
    public bool CoreBare {get;private set;}
    // He has crossed the line and will stop as soon as this moment is over.
    public bool Due=>due;
    bool due,hushed;
    float breachWas;
    Light[] hallLights;float[] hallBase;
    AudioSource rumble;float rumbleBase,rumblePitch=1;
    // Everything of his that is on the floor.
    public int ActiveHazards=>RoyalHazard.Count;
    void ClearHazards()
    {
        HazardsCleared+=RoyalHazard.Count;
        RoyalHazard.ClearAll();landing=null;seam=null;pulls.Clear();
    }
    bool Settled=>beat==null && !reeling && Brain.State is not (HuntState.Flinch or HuntState.Stagger) && !Brain.posture.Broken;
    void BeginBreach()
    {
        if(Breaches>0 || Now!=Phase.Fighting || Brain.Life.IsDead)return;
        Breaches++;BreachedAt=Time.time;Now=Phase.Breaching;due=false;breachWas=-1;
        EndBeat();line.Clear();index=-1;Act=null;Brain.KeepTarget=false;
        ClearHazards();
        Brain.posture.Clear();
        Brain.enabled=false;
        Brain.Life.Invulnerable=true;
        Hallkeeping();
        Say("restart");
    }
    void Hallkeeping()
    {
        if(!rumble && Hall)rumble=Hall.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.clip && a.clip.name.StartsWith("FoundryRumble"));
        if(rumble){rumbleBase=rumble.volume;rumblePitch=rumble.pitch;}
        hallLights=Hall?Hall.GetComponentsInChildren<Light>().Where(l=>!l.transform.IsChildOf(transform)).ToArray():new Light[0];
        hallBase=hallLights.Select(l=>l.intensity).ToArray();
    }
    void HallLight(float share){for(int i=0;i<(hallLights?.Length??0);i++)if(hallLights[i])hallLights[i].intensity=hallBase[i]*share;}
    // The hall as it was before him: its light, its rumble and its sounds.
    void Restore()
    {
        HallLight(1);
        if(rumble && rumbleBase>0){rumble.volume=rumbleBase;rumble.pitch=rumblePitch;}
        if(hushed){hushed=false;AudioCuePlayer.Quiet(0);}
    }
    void Breaching()
    {
        float t=Time.time-BreachedAt,was=breachWas;breachWas=t;
        var m=Brain.Motion;
        moved=Vector3.zero;Burning=false;
        m.Play("Breach",Mathf.Clamp01(t/breachSeconds),1,.3f);
        bool Past(float at)=>t>=at && was<at;
        float Ramp(float a,float b)=>Mathf.SmoothStep(0,1,(t-a)/(b-a));
        // 0-1.2 He comes down onto both boots and hangs from the handle. The hall's furnaces sink with him.
        if(Past(.35f))Click("ColossusChain",m.Point("Chest"),.5f);
        if(Past(.9f)){Thud("FootL",1);Thud("FootR",.7f);Impact(m.Point("HammerTip"),25,.8f);}
        if(t<3.7f)HallLight(Mathf.Lerp(1,.35f,Ramp(.2f,1.6f)));
        if(rumble && t<3.7f)rumble.volume=rumbleBase*(1-Ramp(.6f,1.3f));
        // 1.2-3 Nothing moves but the chains.
        if(Past(1.2f)){hushed=true;AudioCuePlayer.Quiet(1);}
        if(Past(1.5f) || Past(2.2f))AudioCuePlayer.Play("ColossusChain",m.Point("Chest"),Bus.Combat,Past(2.2f)?.18f:.3f,false,30);
        // 3-3.7 One spark, left to right behind the visor.
        if(Past(3f) || Past(3.35f))AudioCuePlayer.Play("ColossusSpark",m.Point("Head"),Bus.Combat,.6f,false,10);
        if(t>=3 && t<3.5f && Mathf.FloorToInt(t*20)!=Mathf.FloorToInt(was*20))
        {
            var head=m.Joint("Head");var side=transform.right*Mathf.Lerp(-.35f,.35f,(t-3)/.5f);
            HuntCue.Burst(head.position+side+transform.forward*.55f,new Color(1,.75f,.4f),1,Vector3.up*.3f);
        }
        if(t>=3){lit[0]=t<4.1f?.45f*Ramp(3.1f,3.7f):Mathf.MoveTowards(lit[0],1,Time.deltaTime*3);litAs[0]=Color.Lerp(new Color(1,.16f,.08f),Color.white,Ramp(3.7f,4.3f));}
        // 3.7-4.1 The grates.
        if(Past(3.7f))
        {
            Lit=true;hushed=false;Flash(1);AudioCuePlayer.Quiet(0);
            AudioCuePlayer.Play("ColossusIgnite",m.Point("Core"),Bus.Combat,1,false,5);Click("ColossusSlam",m.Point("GateL"),.9f);
            HuntCue.Burst(m.Point("Core")+transform.forward*.8f,new Color(1,.55f,.2f),24,transform.forward*4);
            foreach(var s in seams)foreach(var g in s)LightSeam(g);
            Bare();
        }
        if(Past(3.8f))Click("ColossusSlam",m.Point("GateR"),.8f);
        if(t>=3.7f)
        {
            lit[1]=Mathf.Clamp01((t-3.7f)/.15f);
            if(furnace)furnace.intensity=7.5f*lit[1]+flare;
            if(rumble){rumble.volume=rumbleBase*Ramp(3.7f,5.5f);rumble.pitch=rumblePitch*Mathf.Lerp(1,1.15f,Ramp(3.7f,6.8f));}
            HallLight(Mathf.Lerp(.35f,1.35f,Ramp(6.4f,7f)));
        }
        // 4.1-4.9 The stacks, and the pressure takes the outer plates with it.
        if(Past(4.1f)){AudioCuePlayer.Play("ColossusSteam",m.Point("StackL"),Bus.Combat,.9f,false,5);if(!broken[1])Break(1);if(!broken[3])Break(3);}
        if(Past(4.4f)){AudioCuePlayer.Play("ColossusIgnite",m.Point("StackR"),Bus.Combat,.7f,false,10);if(!broken[2])Break(2);}
        if(t>=4.1f)lit[2]=Mathf.Clamp01((t-4.1f)/.12f);
        if(t>=4.4f)lit[3]=Mathf.Clamp01((t-4.4f)/.12f);
        // 4.9-5.9 Eight shutters, faster and faster.
        for(int i=0;i<Shutters;i++)if(Past(ShutterAt(i)))Click("ColossusShutter",m.Point("HammerJet"),.7f);
        if(t>=ShutterAt(7))lit[4]=Mathf.Clamp01((t-ShutterAt(7))/.2f);
        // 5.9-6.8 The hammer stands him up.
        if(Past(5.55f))Click("ColossusWhine",m.Point("HammerJet"),.7f);
        if(Past(5.87f)){kick=1;Flash(.6f);AudioCuePlayer.Play("ColossusIgnite",m.Point("HammerJet"),Bus.Combat,1,false,5);}
        Burning=t>=5.87f && t<6.55f;
        if(Burning && Mathf.FloorToInt(t*15)!=Mathf.FloorToInt(was*15))
            for(int i=0;i<4;i++){var d=Quaternion.Euler(0,i*90+t*200,0)*Vector3.forward;HuntCue.Burst(Floored(m.Point("HammerJet"))+d*1.2f+Vector3.up*.1f,new Color(.55f,.5f,.44f),1,d*5+Vector3.up*.4f);}
        // 6.8 Both boots, and the hammer high. Then he topples toward them.
        if(Past(6.8f)){Thud("FootL",1);Thud("FootR",1);Impact((m.Point("FootL")+m.Point("FootR"))*.5f,35,.9f);}
        if(Past(7.3f))Sputter();
        if(t>=7.3f)
        {
            Watching();
            if(Brain.Target)transform.rotation=Quaternion.Euler(0,Mathf.MoveTowardsAngle(transform.eulerAngles.y,transform.eulerAngles.y+Off(Brain.Target.transform.position,0),book.turnHot*Time.deltaTime),0);
        }
        flare=Mathf.MoveTowards(flare,0,Time.deltaTime*2);
        if(t<breachSeconds)return;
        Settle();
    }
    // Eight clicks over a second: the first gaps .18 s, the last .06.
    static float ShutterAt(int i){float at=4.95f;for(int k=0;k<i;k++)at+=Mathf.Lerp(.18f,.06f,k/6f);return at;}
    void Settle()
    {
        Now=Phase.Uncontained;SettledAt=Time.time;
        Brain.Life.Invulnerable=false;
        Brain.data.speed=book.speedHot;Brain.data.turnSpeed=book.turnHot;
        director.burst=int.MaxValue;
        fuel=Shutters;refillUntil=0;snapped=false;opened=false;Settling=true;actions=0;restUntil=0;farSince=-1;
        gait="BreachIdle";gaitAt=0;
        Brain.enabled=true;Watching();
        Say("settled");
    }
    // The furnace mouth, open for good: a weak point, and what a finishing strike is driven into.
    void Bare()
    {
        if(CoreBare)return;
        CoreBare=true;
        if(volumes){volumes.Track("CoreBare",()=>Brain.Motion.Point("Core")+transform.forward*.7f,.75f,BodyPart.Gap);volumes.GapsOpen=true;}
    }
}
