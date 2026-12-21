using System;
using UnityEngine;

// Shared combat rules. An optional Resources/Loadout/Tuning asset overrides these defaults.
[CreateAssetMenu(menuName="Dungeon/Combat tuning")]
public sealed class CombatTuning : ScriptableObject
{
    [Header("Context resolution, first match wins")]
    public AttackContext[] priority={AttackContext.Execution,AttackContext.Riposte,AttackContext.PerfectDodge,AttackContext.Evasive,
        AttackContext.Slide,AttackContext.Air,AttackContext.Crouch,AttackContext.Sprint,AttackContext.Backpedal,
        AttackContext.StrafeLeft,AttackContext.StrafeRight,AttackContext.Standing};
    [Min(.1f)] public float sprintSeconds=.1f, sprintAlignment=.72f;
    [Min(.1f)] public float repositionSpeed=1.5f;
    [Range(10,80)] public float repositionSector=50;
    [Min(0)] public float airborneDelay=.07f;
    // A body that has fallen this long and this far below where it last stood has left the level and is put back.
    [Min(.2f)] public float rescueSeconds=1.5f;
    [Min(5)] public float rescueDepth=25;
    [Min(1)] public int airAttacks=1;
    [Min(0)] public float landing=.2f, heavyLanding=.36f;
    [Header("Direction selection")]
    public bool modifierKeys=true;
    public KeyCode left=KeyCode.LeftArrow,right=KeyCode.RightArrow,high=KeyCode.UpArrow,low=KeyCode.DownArrow,thrust=KeyCode.Mouse2;
    public bool mouseGesture;
    [Min(.01f)] public float gestureSeconds=.14f;
    [Min(.1f)] public float gestureDeadZone=2.4f;
    public bool gamepadStick=true;
    [Range(.05f,.95f)] public float stickDeadZone=.45f;
    [Range(0,40)] public float hysteresis=14;
    public bool indicator=true;
    [Header("Momentum limits: health, posture")]
    public Vector2 runLight=new(.25f,.35f), runHeavy=new(.4f,.6f), slide=new(.15f,.3f), aerial=new(.25f,.4f);
    public float fallReference=12;

    [Header("Quickstep")]
    public KeyCode dodgeKey=KeyCode.LeftAlt;
    [Min(0)] public float dodgeCost=14;
    [Min(.5f)] public float dodgeDistance=2.5f, dodgeBack=2.2f;
    [Min(.1f)] public float dodgeSeconds=.3f;
    [Min(0)] public float dodgeRecovery=.14f, dodgeCooldown=.3f;
    // Seconds after the step begins between which a hit passes through.
    public Vector2 dodgeInvulnerable=new(.02f,.16f);
    // A strike that arrives this soon after the step began, and inside the window above, is a perfect dodge.
    [Min(0)] public float perfectDodge=.15f;
    // Portion of the step after which a strike may leave it, and how long afterwards one still counts as evasive.
    [Range(0,1)] public float evasiveFrom=.6f;
    [Min(0)] public float evasiveWindow=.18f, counterWindow=.6f;
    [Header("Feint, morph and charge")]
    public KeyCode feintKey=KeyCode.Q;
    [Min(0)] public float feintCost=4, feintRecovery=.24f;
    [Min(0)] public int morphs=1;
    [Min(0)] public float morphCost=4, morphBlend=.12f;
    [Min(.05f)] public float heavyHold=.32f;
    [Min(.05f)] public float chargePartial=.4f, chargeFull=1, chargeLimit=1.8f;
    [Min(0)] public float chargeDrain=7, chargeRecovery=.12f;
    [Range(0,1)] public float chargeMovement=.3f;
    // Health and posture multipliers relative to the uncharged heavy.
    public Vector2 partial=new(1.2f,1.25f), full=new(1.5f,1.75f);

    static CombatTuning live;
    public static CombatTuning Live
    {
        get
        {
            if(!live)live=Resources.Load<CombatTuning>("Loadout/Tuning");
            if(!live)live=CreateInstance<CombatTuning>();
            return live;
        }
    }
    public Vector2 Limit(AttackDefinition move)=>move==null?Vector2.zero:move.context switch
    {
        AttackContext.Sprint=>move.heavy?runHeavy:runLight,
        AttackContext.Slide=>slide,
        AttackContext.Air=>aerial,
        _=>Vector2.zero
    };
    // Stable sector choice. A selected side is kept until the intent clearly leaves it.
    [Header("Riposte")]
    [Min(0)] public float riposteWindow=.8f;
    // Fraction of the parry recovery after which a held press is thrown.
    [Range(0,1)] public float riposteFrom=.35f;
    [Header("Finishing strike")]
    public KeyCode executeKey=KeyCode.X;
    [Range(0,1)] public float executeHealth=.3f;
    [Min(0)] public float executeRange=1.5f,executeFist=.7f,executeBlade=.57f, executeArc=80, executeStep=.6f;
    // Longest a finishing strike may keep a broken creature from recovering, once per break.
    [Min(0)] public float executeHold=1.2f;
    [Header("Clash")]
    public bool clashes=true;
    [Min(0)] public float clashReach=.05f, clashArc=80;
    // Strength difference below which a meeting is even.
    [Min(0)] public float clashMargin=.5f;
    [Min(0)] public float unarmedClash=.8f, clashCharge=.6f, clashMomentum=1, clashArmor=1;
    [Min(0)] public float clashRecoil=.34f, clashHeavyRecoil=.5f, clashPosture=10;
    // Share of its damage a blow keeps against someone it overpowered.
    [Range(0,1)] public float clashCarry=.5f;
    [Header("Hit-stop (presentation only)")]
    // A shield: the least block bonus that counts as one (a holy symbol does not), degrees it adds to the guard, and how much
    // further off the chosen line a blow may come and still be caught.
    public float shieldFrom=.1f,shieldArc=40,shieldLean=.5f;
    public bool hitStop=true;
    // Phase X 185: the player may turn hit-stop off in the settings.
    public bool HitStopOn=>hitStop && GameSettings.HitStop;
    [Min(0)] public float stopLight=.03f, stopHeavy=.055f, stopGuard=.05f, stopClash=.055f, stopBreak=.075f, stopLimit=.09f;
    [Header("Contact quality")]
    public bool contactQuality=true;
    // Inner share of a blade that only cuts shallowly, and what such a cut is worth.
    [Range(0,.5f)] public float forte=.25f;
    [Range(.1f,1)] public float forteScale=.85f;
    [Header("Durability")]
    public bool durability=true;
    [Min(0)] public float wearHit=1, wearHeavy=1.5f, wearClash=3, wearTerrain=2;
    // Per point of damage: stopped by a guarding weapon, and taken through armour.
    [Min(0)] public float wearGuard=.1f, wearArmor=.05f;
    [Range(0,1)] public float wornAt=.25f, failingAt=.1f, brokenScale=.5f;
    // Full repair costs this share of the item's value.
    [Range(0,2)] public float repairRate=.4f;
    // Economy: what the Armourer's Rack asks over the guild's buying value, and what redistributing attributes costs.
    [Range(1,5)] public float shopMarkup=2;
    [Min(0)] public int respecPrice=150;
    public static AttackDirection Sector(Vector2 intent,AttackDirection held,float deadZone,float hysteresis)
    {
        if(!float.IsFinite(intent.x+intent.y) || intent.magnitude<deadZone)return AttackDirection.None;
        float angle=Mathf.Repeat(Mathf.Atan2(intent.y,intent.x)*Mathf.Rad2Deg,360);
        float Center(AttackDirection d)=>d switch{AttackDirection.Right=>0,AttackDirection.High=>90,AttackDirection.Left=>180,_=>270};
        if(held>=AttackDirection.Left && held<=AttackDirection.Low &&
            Mathf.Abs(Mathf.DeltaAngle(angle,Center(held)))<=45+hysteresis)return held;
        if(angle<45 || angle>=315)return AttackDirection.Right;
        if(angle<135)return AttackDirection.High;
        return angle<225?AttackDirection.Left:AttackDirection.Low;
    }
}
