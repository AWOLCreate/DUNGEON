using UnityEngine;

public enum BodyPart { Body, Head, Limb, Joint, Plate, Shoulder, Hind, Gap }
public enum ClashResult { None, Equal, Won, Lost }

// What a hit to one region of a creature is worth, relative to its torso.
[System.Serializable]
public struct PartRule
{
    public BodyPart part;
    public float health,posture,stagger;
    public PartRule(BodyPart region,float hp,float pressure,float stun){part=region;health=hp;posture=pressure;stagger=stun;}
    public static readonly PartRule Even=new(BodyPart.Body,1,1,1);
}

// Answers to a perfect guard, finishing strikes, weapon clashes, localized hit-stop,
// contact quality and equipment wear. Same controller, same strikes, same reserves.
public sealed partial class CombatController
{
    public int Ripostes {get;private set;}
    public int Clashes {get;private set;}
    public int Stops {get;private set;}
    public ClashResult LastClash {get;private set;}
    public BodyPart LastPart {get;private set;}
    public float LastQuality {get;private set;}=1;
    float stopUntil,stopAt;
    int clashedSequence=-1;

    // --- Hit-stop --------------------------------------------------------------
    // Presentation only: the pose holds for a few hundredths of a second. Progress, contact windows,
    // input, movement, the camera and the clock all keep running, for this player and every other.
    // The pose is held where the blow landed, then catches the strike up over a few frames: let go all at once, the
    // hand jumped 25 to 29 cm in one frame after a heavy blow (RigCheck.Nine). What it is behind by is given back
    // smoothly, so the hand is never faster than the strike by more than half again that distance over the ease.
    // The strike itself never waits.
    const float StopEase=.12f,Settle=.88f,SettleTime=.16f;
    float stopGap=-1;
    public float PoseProgress
    {
        get
        {
            if(Time.time<stopUntil){stopGap=-1;return stopAt;}
            float at=Progress;
            float since=Time.time-stopUntil;
            if(stopUntil>0 && since<StopEase)
            {
                if(stopGap<0)stopGap=Mathf.Max(0,Progress-stopAt);
                at-=stopGap*(1-Mathf.SmoothStep(0,1,since/StopEase));
            }
            // The end of a strike comes to rest: its clip is played at its own pace to there, then slowed to a stop (a
            // dagger's hand came back at 6 m/s and stopped dead in one frame). The last eighth of a long strike; of a
            // short one the last SettleTime seconds (an eighth of a third of a second is two frames, no rest at all),
            // but never from before its blow has ended.
            float from=Attack!=null?Mathf.Max(Attack.active.y,Mathf.Min(Settle,1-SettleTime/Mathf.Max(.05f,duration))):Settle;
            if(at>from && from<1)
            {
                float x=Mathf.Clamp01((at-from)/(1-from));
                // A weapon with a hold of its own (WeaponHold) is carried by it, and the hold goes back to its stance
                // as the clip reaches its end: there the clip is played out whole (cut short, the hold stepped 2 to
                // 6 cm as the strike ended). Anything else is never played faster than its own pace, only ever
                // slower, down to nothing: it does not reach its last frame, and what is left is taken up by the blend
                // out of the strike (DungeonGait leaves every strike through its last pose).
                at=from+(1-from)*(Attack==null || WeaponHold.Joined(this)?x+x*x-x*x*x:x-x*x*.5f);
            }
            return at;
        }
    }
    public float StopLeft=>Mathf.Max(0,stopUntil-Time.time);
    public void Stop(float seconds)
    {
        if(!CombatTuning.Live.HitStopOn || seconds<=0 || Attack==null)return;
        if(Time.time>=stopUntil)stopAt=Progress;
        stopUntil=Mathf.Max(stopUntil,Time.time+Mathf.Min(seconds,CombatTuning.Live.stopLimit));
        Stops++;
    }

    // --- Equipment wear ----------------------------------------------------------
    // 1 for a sound weapon or bare hands, the broken scale for a weapon worn through.
    public float Edge=>Weapon && bag.Broken(GearSlot.MainHand)?CombatTuning.Live.brokenScale:1;
    void WearWeapon(float points)
    {
        if(Weapon && Attack!=null && Attack.source==StrikeSource.Equipped)bag.Wear(GearSlot.MainHand,points);
    }

    // --- Ripostes ------------------------------------------------------------------
    // A press made during the parry is held and thrown once the parry lets go of the arms.
    bool AnswerParry()
    {
        var rules=CombatTuning.Live;
        if(!queued || Time.time>=RiposteUntil || Time.time-parryContact<Style.successRecovery*rules.riposteFrom)return false;
        queued=false;
        var saved=reaction;
        if(Begin(0,true))return true;
        reaction=saved;
        return false;
    }

    // --- Clashes -----------------------------------------------------------------------
    static readonly Vector3[] edge=new Vector3[16];
    public float ClashStrength
    {
        get
        {
            if(Attack==null)return 0;
            var rules=CombatTuning.Live;
            float tool=Weapon?Mathf.Max(.1f,Weapon.clash)*Edge:rules.unarmedClash;
            return Attack.ClashStrength*tool+ChargeLevel*rules.clashCharge+Momentum*rules.clashMomentum;
        }
    }
    // Called by whichever of the two moves first in a frame, before either strike applies damage.
    // Standing close and swinging is not enough: the two moving volumes have to meet.
    internal static void Meet(CombatController c,MonsterBrain m)
    {
        var rules=CombatTuning.Live;
        if(!rules.clashes || DungeonParty.Guest || !c || !m || c.Attack==null || c.Phase!=CombatPhase.Active ||
           c.clashedSequence==c.Sequence || c.Attack.ClashStrength<=0 || c.health.IsDead)return;
        var blow=m.Strike;
        if(blow==null || m.State!=HuntState.Active || blow.clash<=0 || m.Struck(c.health) || c.Contact.Struck(m.Life))return;
        var apart=Vector3.ProjectOnPlane(m.transform.position-c.transform.position,Vector3.up);
        if(apart.sqrMagnitude>25 || Vector3.Angle(c.transform.forward,apart)>rules.clashArc || Vector3.Angle(m.transform.forward,-apart)>rules.clashArc)return;
        int n=c.Contact.Points(c.Attack,c.Weapon,edge);
        if(n==0)return;
        float gap=Between(edge[0],edge[n-1],m.StrikeFrom,m.StrikeAt,out var point);
        if(gap>c.Attack.radius+blow.radius+rules.clashReach)return;
        c.clashedSequence=c.Sequence;
        float mine=c.ClashStrength,theirs=blow.clash+(m.Armored?rules.clashArmor:0);
        var result=Mathf.Abs(mine-theirs)<rules.clashMargin?ClashResult.Equal:mine>theirs?ClashResult.Won:ClashResult.Lost;
        c.Clashes++;
        c.LastClash=result;
        bool steel=c.Weapon;
        AudioCuePlayer.Play(!steel?"ClashFist":m.data.tribe==Tribe.Scavenger?"ClashWood":"ClashSteel",point,Bus.Combat,.72f,false,18);
        if(!steel || !FxArms.Clash(point,result,c.transform.forward))HuntCue.Burst(point,steel?new Color(.75f,.92f,1):new Color(1,.8f,.45f),result==ClashResult.Equal?14:18,Vector3.up*.3f);
        Stimulus.Emit(point,c.transform,NoiseKind.Combat);
        c.WearWeapon(rules.wearClash);
        c.Stop(rules.stopClash);
        m.Stun(rules.stopClash);
        // The weaker blow is thrown off its line. An even meeting throws both. Nothing lands from a blow that was thrown off.
        if(result!=ClashResult.Lost)m.Deflected(rules.clashRecoil+(result==ClashResult.Won?.25f:.1f),rules.clashPosture*(result==ClashResult.Won?2:1),point);
        else m.Overpower(c.health,rules.clashCarry);
        if(result!=ClashResult.Won)
        {
            c.Timed(CombatPhase.Recoil,result==ClashResult.Lost?rules.clashHeavyRecoil:rules.clashRecoil,c.Family+"Recoil");
            c.blocking=false;
        }
        c.Signal(result==ClashResult.Equal?"Clash":result==ClashResult.Won?"Clash won":"Overpowered");
    }
    // Shortest distance between two segments, and the point half-way between their nearest points.
    static float Between(Vector3 p1,Vector3 q1,Vector3 p2,Vector3 q2,out Vector3 middle)
    {
        Vector3 d1=q1-p1,d2=q2-p2,r=p1-p2;
        float a=Vector3.Dot(d1,d1),e=Vector3.Dot(d2,d2),f=Vector3.Dot(d2,r),s,t;
        if(a<=1e-8f && e<=1e-8f){s=t=0;}
        else if(a<=1e-8f){s=0;t=Mathf.Clamp01(f/e);}
        else
        {
            float c=Vector3.Dot(d1,r);
            if(e<=1e-8f){t=0;s=Mathf.Clamp01(-c/a);}
            else
            {
                float b=Vector3.Dot(d1,d2),den=a*e-b*b;
                s=den>1e-8f?Mathf.Clamp01((b*f-c*e)/den):0;
                t=(b*s+f)/e;
                if(t<0){t=0;s=Mathf.Clamp01(-c/a);}
                else if(t>1){t=1;s=Mathf.Clamp01((b-c)/a);}
            }
        }
        Vector3 x=p1+d1*s,y=p2+d2*t;
        middle=(x+y)*.5f;
        return Vector3.Distance(x,y);
    }
}
