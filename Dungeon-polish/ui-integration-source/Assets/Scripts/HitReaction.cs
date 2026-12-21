using System;
using UnityEngine;

// Section 26: every incoming hit on a fighter gets a readable response chosen from what actually resolved: damage taken
// against the body's maximum, the blow's stagger, guard (blocked / parried), hyperarmor while striking, remaining health and
// the side it came from. CombatController asks Judge whether a blow staggers and Flinch whether damage flinches; this
// keeps the outcome, the side and a decaying intensity that InjuryPosture lays over the body (front, rear and lateral
// variants), so observers see it. No camera motion is produced anywhere here.
//   - Low health raises stagger susceptibility (below lowHealth, up to lowBoost more).
//   - Chained staggers need more each time inside chainWindow, and a short recovery guard follows each one: no stun loop.
//   - Chip damage flinches at most once per chipGap; status ticks (bleeding, poison) never flinch: they are not blows.
//   - Nothing reacts during protected execution frames (Protected hook, Health.Invulnerable, or the body's own execution).
//   - A Heavy or Devastating blow that lands moves the feet one short recovery step away from it (heavyStep, devastatingStep
//     over stepSeconds; CharacterController bodies only; never during protected frames, never on a guest).
public enum HitOutcome { None, Blocked, Parried, Absorbed, Glancing, Moderate, Heavy, Devastating, Fatal }
public enum HitSide { Front, Rear, Left, Right }

// Tunable in the InjuryTuning asset (its "hits" block).
[System.Serializable]
public sealed class HitTuning
{
    public static HitTuning Live=>InjuryTuning.Live.hits;
    [Tooltip("Share of maximum health taken: below glancing is Glancing, below moderate Moderate, below heavy Heavy, else Devastating.")]
    public float glancing=.04f,moderate=.12f,heavy=.25f;
    [Tooltip("Below this health share, stagger susceptibility rises by up to lowBoost (0.6 = 60% more).")]
    public float lowHealth=.30f,lowBoost=.6f;
    [Tooltip("Stagger a heavy and a devastating blow add on top of their own.")]
    public float heavyStagger=.35f,devastatingStagger=.7f;
    [Tooltip("Chain limit: staggers inside chainWindow seconds multiply the threshold by chainScale each; recoveryGuard seconds of protection follow each stagger of staggerSeconds.")]
    public float chainWindow=4,chainScale=1.6f,recoveryGuard=.9f,staggerSeconds=.6f;
    [Tooltip("Damage below chipShare of maximum health flinches at most once per chipGap seconds.")]
    public float chipShare=.03f,chipGap=1.2f;
    [Tooltip("Seconds and weight the body shows each outcome: None, Blocked, Parried, Absorbed, Glancing, Moderate, Heavy, Devastating, Fatal.")]
    public float[] showSeconds={0,.25f,.3f,.3f,.3f,.45f,.65f,.8f,0};
    public float[] showWeight={0,.25f,.2f,.3f,.15f,.4f,.75f,1f,0};
    [Tooltip("Recovery step (R26.4): metres the feet give way from a Heavy and a Devastating blow that lands, over stepSeconds. Glancing and moderate blows, blocked, absorbed and protected ones take no step.")]
    public float heavyStep=.22f,devastatingStep=.38f;
    [Min(.05f)] public float stepSeconds=.3f;
    [Tooltip("Weapon displacement (R26.4): degrees the shoulders and held weapon are twisted away from the blow at full show weight (Heavy, Devastating; lighter outcomes scale by their weight).")]
    public float weaponTwist=14f;
    [Tooltip("R27.13 strained recovery: near death a blow's reaction (and its recovery step) takes this many times as long to come back from.")]
    [Min(1)] public float strainedRecovery=1.6f;
    [Tooltip("R27.13: extra degrees the torso hunches while straining back from a blow near death (peaks mid-recovery).")]
    public float strainPitch=5f;
}

[DisallowMultipleComponent]
public sealed class HitReaction : MonoBehaviour
{
    // Set by the execution system: true while this body is inside protected execution frames.
    public static Func<Component,bool> Protected;
    Health life;
    CombatController combat;
    float guardUntil=float.NegativeInfinity,lastFlinch=float.NegativeInfinity,lastChip=float.NegativeInfinity;
    float[] recent=new float[4];int recentAt;
    public HitOutcome Last {get;private set;}
    public HitSide LastSide {get;private set;}
    public Vector3 LastLocal {get;private set;}=Vector3.forward;
    public float LastAt {get;private set;}=float.NegativeInfinity;
    public int Staggers {get;private set;}
    public int Refused {get;private set;}
    public int Flinches {get;private set;}
    public int Suppressed {get;private set;}

    public static HitReaction Of(Component who)
    {
        if(!who)return null;
        if(who.TryGetComponent<HitReaction>(out var r))return r;
        return who.gameObject.AddComponent<HitReaction>();
    }
    void Awake(){life=GetComponent<Health>();combat=GetComponent<CombatController>();for(int i=0;i<recent.Length;i++)recent[i]=float.NegativeInfinity;}

    public static HitSide SideOf(Vector3 local)
    {
        local.y=0;
        if(local.sqrMagnitude<1e-4f)return HitSide.Front;
        if(Mathf.Abs(local.z)>=Mathf.Abs(local.x))return local.z>=0?HitSide.Front:HitSide.Rear;
        return local.x>=0?HitSide.Right:HitSide.Left;
    }
    public static HitOutcome Classify(int taken,int max,bool blocked,bool absorbed,bool fatal)
    {
        var t=HitTuning.Live;
        if(fatal)return HitOutcome.Fatal;
        if(blocked)return HitOutcome.Blocked;
        float share=max<=0?0:(float)taken/max;
        if(absorbed && share<t.heavy)return HitOutcome.Absorbed;
        if(share<t.glancing)return HitOutcome.Glancing;
        if(share<t.moderate)return HitOutcome.Moderate;
        if(share<t.heavy)return HitOutcome.Heavy;
        return HitOutcome.Devastating;
    }
    public bool IsProtected()
    {
        if(Protected!=null && Protected(this))return true;
        if(life && life.Invulnerable)return true;
        return combat && combat.Attack!=null && combat.Attack.context==AttackContext.Execution;
    }
    int Chain(){int n=0;foreach(var t in recent)if(Time.time-t<=HitTuning.Live.chainWindow)n++;return n;}
    public float StaggerThreshold=>Mathf.Pow(HitTuning.Live.chainScale,Chain());
    public bool Recovering=>Time.time<guardUntil;

    // Called from CombatController.ResolveIncoming once the guard has been settled and the damage is known.
    // Returns whether to stagger and for how long.
    public (bool stagger,float seconds) Judge(int taken,float stagger,bool blocked,Vector3 local)
    {
        var t=HitTuning.Live;
        int max=life?life.maxHealth:100,now=life?life.CurrentHealth:max;
        bool fatal=now-taken<=0;
        float hyper=combat && combat.Attack!=null?combat.Held.hyperarmor:0;
        float effective=stagger;
        var rough=Classify(taken,max,false,false,false);
        if(rough==HitOutcome.Heavy)effective+=t.heavyStagger*Mathf.Min(1,stagger+.5f);
        if(rough==HitOutcome.Devastating)effective+=t.devastatingStagger*Mathf.Min(1,stagger+.5f);
        float after=max<=0?1:Mathf.Clamp01((float)(now-taken)/max);
        if(after<t.lowHealth)effective*=1+t.lowBoost*(1-after/t.lowHealth);
        bool absorbed=hyper>0 && effective>0 && effective-hyper<StaggerThreshold;
        effective-=hyper;
        var outcome=Classify(taken,max,blocked,absorbed,fatal);
        bool can=!blocked && !fatal && !IsProtected() && !Recovering && effective>=StaggerThreshold;
        if(effective>=1 && !can && !blocked && !fatal)Refused++;
        if(IsProtected())outcome=HitOutcome.None;
        Show(outcome,local);
        if(!can)return (false,0);
        recent[recentAt]=Time.time;recentAt=(recentAt+1)%recent.Length;
        Staggers++;
        guardUntil=Time.time+t.staggerSeconds+t.recoveryGuard;
        return (true,t.staggerSeconds);
    }
    public void Parried(Vector3 local)=>Show(HitOutcome.Parried,local);
    // Called from CombatController.OnHurt for any damage taken: whether it may flinch.
    public bool Flinch(int amount,bool mustBreak)
    {
        if(StatusBearer.Ticking){Suppressed++;return false;}
        if(IsProtected()){Suppressed++;return false;}
        int max=life?Mathf.Max(1,life.maxHealth):100;
        bool chip=(float)amount/max<HitTuning.Live.chipShare;
        if(chip && !mustBreak && Time.time-lastChip<HitTuning.Live.chipGap){Suppressed++;return false;}
        if(chip)lastChip=Time.time;
        lastFlinch=Time.time;Flinches++;
        return true;
    }
    void Show(HitOutcome outcome,Vector3 local)
    {
        if(outcome==HitOutcome.None)return;
        // R27.13: near death the body strains back from a blow: the same reaction lasts longer.
        Strain=InjuryState.Of(this,false) is var st && st && !st.Dead && st.Band==InjuryBand.NearDeath?Mathf.Max(1,HitTuning.Live.strainedRecovery):1;
        Last=outcome;LastSide=SideOf(local);LastLocal=local.sqrMagnitude>1e-4f?local.normalized:Vector3.forward;LastAt=Time.time;
        if(outcome>=HitOutcome.Heavy && outcome<=HitOutcome.Devastating && Application.isPlaying && AudioCuePlayer.Has("Thud"))
            AudioCuePlayer.Play("Thud",transform.position+Vector3.up,Bus.Combat,outcome==HitOutcome.Devastating?.5f:.35f);
        // A heavy blow that lands moves the feet: one short step away from it (the gait sees the motion and steps).
        if(outcome==HitOutcome.Heavy || outcome==HitOutcome.Devastating)
        {
            var t=HitTuning.Live;
            var away=-Vector3.ProjectOnPlane(transform.TransformDirection(LastLocal),Vector3.up);
            if(away.sqrMagnitude>1e-4f)
            {
                stepLeft=outcome==HitOutcome.Devastating?t.devastatingStep:t.heavyStep;
                stepDir=away.normalized;stepRate=stepLeft/(Mathf.Max(.05f,t.stepSeconds)*Strain);
                Steps++;LastStep=0;
            }
        }
    }
    // Recovery step state.
    Vector3 stepDir;float stepLeft,stepRate;
    public int Steps {get;private set;}
    // Metres the last recovery step has carried the body so far.
    public float LastStep {get;private set;}
    public bool Stepping=>stepLeft>0;
    void Update()
    {
        if(stepLeft<=0)return;
        if(!life || life.IsDead || IsProtected() || DungeonParty.Guest){stepLeft=0;return;}
        float d=Mathf.Min(stepLeft,stepRate*Time.deltaTime);
        stepLeft-=d;LastStep+=d;
        if(TryGetComponent<CharacterController>(out var body) && body.enabled)body.Move(stepDir*d);
        // Bodies moved by their own navigation (no CharacterController) are left to it.
    }
    // R27.13: how many times as long the last reaction takes to recover from (1, or strainedRecovery near death).
    public float Strain {get;private set;}=1;
    // 0..1 through the last reaction's show time (1 when it is over).
    public float Progress{get{var t=HitTuning.Live;float span=t.showSeconds[(int)Last]*Strain;return span<=0?1:Mathf.Clamp01((Time.time-LastAt)/span);}}
    public float ShowSpan=>HitTuning.Live.showSeconds[(int)Last]*Strain;
    // 0..1: how strongly the body is still showing the last outcome (eases out).
    public float Intensity
    {
        get
        {
            var t=HitTuning.Live;int i=(int)Last;
            float span=t.showSeconds[i]*Strain;if(span<=0)return 0;
            float age=Time.time-LastAt;if(age>=span)return 0;
            float k=age/span;
            return t.showWeight[i]*Mathf.Min(1,k*10)*(1-k)*(1-k);
        }
    }
}
