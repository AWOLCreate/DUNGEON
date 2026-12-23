using System;
using UnityEngine;

public enum StrikeSource { LeftHand, RightHand, Equipped, RightShoulder, LeftFoot, RightFoot }
public enum GuardSector { Front,Left,Right,High,Low }
// New phases are appended: the numeric value travels in party snapshots.
public enum CombatPhase { Idle, Ready, Startup, Active, Recovery, Blocking, Hit, Stagger, Switching, Disabled, Parry,
    Charging, Dodge, Feint, Landing, Recoil }
[Flags] public enum Interrupt { Damage=1, Block=2, Equipment=4, Inventory=8, Dodge=16, Feint=32, Morph=64 }
// Where the body is when the attack is accepted. Order is not priority; see CombatTuning.priority.
public enum AttackContext { Standing, Sprint, Crouch, Slide, Air, Backpedal, StrafeLeft, StrafeRight, Evasive, PerfectDodge, Riposte, Execution }
public enum AttackDirection { None, Left, Right, High, Low, Thrust }
// Which velocity component an attack may convert into momentum.
public enum MomentumAxis { Forward, Travel, Descent }

[Serializable]
public class AttackDefinition
{
    public string id, clip;
    public string swingCue;
    public AttackContext context;
    public AttackDirection direction;
    public bool heavy;
    public MomentumAxis axis;
    public float minSpeed,referenceSpeed,healthMomentum,postureMomentum;
    public float Momentum(float speed)
    {
        if(!float.IsFinite(speed) || minSpeed<=0 || referenceSpeed<=minSpeed)return 0;
        return Mathf.InverseLerp(minSpeed,referenceSpeed,speed);
    }
    public StrikeSource source;
    // Strength when this strike meets another weapon. Negative derives it from the weight; zero never clashes.
    public float clash=-1;
    public float ClashStrength=>clash>=0?clash:heavy?2:1;
    // Seconds both bodies hold when this strike lands. Negative uses the shared rule for its weight; zero never holds.
    public float hitStop=-1;
    [Min(.1f)] public float duration=.5f;
    [Min(0)] public float damageScale=1;
    [Min(0)] public float postureScale=1;
    public Vector2 active=new(.32f,.6f), buffer=new(.23f,.85f), chain=new(.7f,.94f);
    // Progress at which the strike can no longer be withdrawn. Zero derives it from the active window.
    [Range(0,1)] public float commit;
    public float Commit=>commit>0?Mathf.Min(commit,active.x):active.x*.78f;
    [Range(0,1)] public float movement=.55f,rotation=.75f;
    [Range(0,1)] public float movingBody=.6f;
    // Low, sliding and airborne strikes own the legs as well as the torso.
    public bool fullBody;
    // Needs standing headroom, such as an uppercut out of a crouch.
    public bool rises;
    // Other strikes this one may turn into before its commitment point, by id.
    public string[] morphs;
    // Fractions of the wind-up between which the turn is accepted.
    public Vector2 morphWindow=new(.08f,1);
    // Extra stamina for the turn; zero uses the shared rule.
    public float morphCost;
    // How far into the destination's wind-up the turned strike resumes.
    [Range(0,1)] public float morphEntry=.35f;
    // Seconds over which the body passes from this wind-up into the new one; zero uses the shared rule.
    [Min(0)] public float morphBlend;
    // A heavy that can be held at its anticipation pose.
    public bool charge;
    [Range(0,1)] public float chargeAt;
    public float ChargePoint=>chargeAt>0?Mathf.Min(chargeAt,Commit*.98f):Commit*.92f;
    public float range=1, radius=.095f, knockback, stagger, stamina;
    public LayerMask targets=~0;
    public Interrupt interrupt=Interrupt.Damage;
    public bool Valid => !string.IsNullOrEmpty(id) && DungeonGait.HasPose(clip) &&
        duration>=.1f && active.x>0 && active.y>active.x && active.y<=chain.x &&
        chain.y>=chain.x && chain.y<=1 && buffer.x<=buffer.y && buffer.y<=chain.y && range>0 && radius>0;
}

[CreateAssetMenu(menuName="Dungeon/Moveset")]
public class CombatMoveset : ScriptableObject
{
    public string stance,guard,draw;
    public bool allowParry=true;
    public KeyCode guardLeft=KeyCode.LeftArrow,guardRight=KeyCode.RightArrow,guardUp=KeyCode.UpArrow,guardDown=KeyCode.DownArrow;
    public float parryWindow=.18f, successRecovery=.15f, parryInterval=.60f;
    [Range(0,360)] public float parryArc=120;
    public AttackDefinition[] combo;
    public AttackDefinition heavy;
    public AttackDefinition rushLight,rushHeavy;
    // Contextual and directional strikes. Combination and rush slots above stay where saved data expects them.
    public AttackDefinition[] moves;
    // Fighting with the fists: the set to use instead while both are free (both), and while the left hand holds something of its own (one).
    public CombatMoveset both,one;
    [Range(0,.95f)] public float mitigation=.42f;
    [Range(1,180)] public float guardArc=116;
    [Min(0)] public float blockEffort=.6f, blockPressure=1.5f, perfectCost=2;
    public bool Valid => DungeonGait.HasPose(stance) && DungeonGait.HasPose(guard) &&
        combo!=null && combo.Length>0 && Array.TrueForAll(combo,m=>m!=null && m.Valid) && heavy!=null && heavy.Valid;

    // The dedicated slots say what they are, whatever older saved data left in the flags.
    public void Normalize()
    {
        if(heavy!=null)heavy.heavy=true;
        if(rushLight!=null){rushLight.context=AttackContext.Sprint;rushLight.heavy=false;}
        if(rushHeavy!=null){rushHeavy.context=AttackContext.Sprint;rushHeavy.heavy=true;}
    }
    void OnEnable()=>Normalize();
    public AttackDefinition Find(string id)
    {
        if(string.IsNullOrEmpty(id))return null;
        Normalize();
        if(heavy!=null && heavy.id==id)return heavy;
        if(rushLight!=null && rushLight.id==id)return rushLight;
        if(rushHeavy!=null && rushHeavy.id==id)return rushHeavy;
        foreach(var m in combo)if(m.id==id)return m;
        if(moves!=null)foreach(var m in moves)if(m!=null && m.id==id)return m;
        return null;
    }
    // Sprint keeps its dedicated slots; everything else is looked up by context, weight and direction.
    public AttackDefinition Resolve(AttackContext context,bool heavyInput,AttackDirection direction=AttackDirection.None)
    {
        Normalize();
        if(context==AttackContext.Sprint)
        {
            var rush=heavyInput?rushHeavy:rushLight;
            return rush!=null && rush.Valid?rush:null;
        }
        if(moves==null)return null;
        AttackDefinition fallback=null;
        foreach(var m in moves)
        {
            if(m==null || m.context!=context || m.heavy!=heavyInput || !m.Valid)continue;
            if(m.direction==direction)return m;
            if(m.direction==AttackDirection.None)fallback=m;
        }
        // A standing press without a matching directional strike belongs to the ordinary combination.
        return context==AttackContext.Standing && direction!=AttackDirection.None?null:fallback;
    }
    public bool Supports(AttackDirection direction)=>Resolve(AttackContext.Standing,false,direction)!=null;
}
