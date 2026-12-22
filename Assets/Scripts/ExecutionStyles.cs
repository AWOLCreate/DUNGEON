using UnityEngine;

// The person's Sekiro brief (2026-12-21), sections 7-9: an execution's identity. Chosen once, at the click, from three
// things in turn, each refining the one before:
//  1. The weapon (section 7): a longsword grabs the shoulder and thrusts, a greatsword brings down an overhead, a katana
//     draws and cuts, a dagger grabs and stabs, a warhammer forces the body down and crushes, a battle axe swings a
//     savage diagonal, a spear impales and kicks the body off, a shield bashes and the weapon finishes, bare hands grab,
//     knee and punch, a staff discharges at point-blank range, a divine weapon releases a burst of divine force.
//  2. How the body was broken (section 8): a perfect parry leaves the chest exposed, a heavy overhead drops it to its
//     knees, a shield bash or a low sweep puts it on the ground, a clash knocks the weapon aside for an immediate
//     counterstrike, a blow from behind sends it stumbling forward, magic recoils it, a weak point exposes the wound.
//  3. What the body is (section 9): a hound goes down on its side and is pinned, a skeleton's bones scatter, an armoured
//     knight's weapon is forced aside and the gap in its armour taken, a giant drops to one knee and its weak point comes
//     within reach, a boss crashes down and loses a whole phase of its health.
// The break's pose (how the body sags while the opening lasts) follows the same rules, so the execution continues the
// movement that broke it instead of snapping into an unrelated pose.
public enum BreakCause { Pressure, Parry, Heavy, Shield, Clash, Low, Rear, Magic, WeakPoint }
public enum ExecutionPush { Shove, Kick, Bash, Pin, Crash, Drop }
public enum BreakPose { Stand, Knees, Ground, Forward, Side, Kneel, Back }
public enum ExecutionFlourish { None, Discharge, Divine, Knee, ShieldBash, ForceDown, Draw, Scatter, Gap, Boss, Counter }

public readonly struct ExecutionForm
{
    public readonly string name;
    public readonly bool grab;
    public readonly ExecutionPush push;
    public readonly BreakPose pose;
    public readonly float pace, weight, aim, lookDown;
    public readonly string clip;
    public readonly BreakCause cause;
    public readonly bool rear, boss;
    public readonly ExecutionFlourish flourish, creature;
    public ExecutionForm(string name,bool grab,ExecutionPush push,BreakPose pose,float pace,float weight,float aim,float lookDown,string clip,BreakCause cause,bool rear,bool boss,ExecutionFlourish flourish,ExecutionFlourish creature)
    {this.name=name;this.grab=grab;this.push=push;this.pose=pose;this.pace=pace;this.weight=weight;this.aim=aim;this.lookDown=lookDown;this.clip=clip;this.cause=cause;this.rear=rear;this.boss=boss;this.flourish=flourish;this.creature=creature;}
    public override string ToString()=>$"{name} [{cause}{(rear?", rear":"")}{(boss?", boss":"")}; {pose}, {push}{(grab?", grab":"")}{(flourish!=ExecutionFlourish.None?", "+flourish:"")}{(creature!=ExecutionFlourish.None?", "+creature:"")}]";
}

public static class ExecutionStyles
{
    // --- Section 7: the weapon's identity ---------------------------------------------------------------------------
    // family -> (name, grabs with the free hand, push, flourish)
    static (string name,bool grab,ExecutionPush push,ExecutionFlourish flourish) Weapon(ExecutionFamily f)=>f switch
    {
        ExecutionFamily.Blade=>("Shoulder grab and thrust",true,ExecutionPush.Shove,ExecutionFlourish.None),           // disciplined
        ExecutionFamily.Longblade=>("Two-handed thrust",false,ExecutionPush.Shove,ExecutionFlourish.None),
        ExecutionFamily.Greatblade=>("Overwhelming overhead",false,ExecutionPush.Drop,ExecutionFlourish.None),        // overwhelming
        ExecutionFamily.Curved=>("Drawing cut",false,ExecutionPush.Shove,ExecutionFlourish.Draw),                     // surgical
        ExecutionFamily.Dagger=>("Grab and precise stab",true,ExecutionPush.Shove,ExecutionFlourish.None),            // ruthless
        ExecutionFamily.Paired=>("Crossing finish",false,ExecutionPush.Kick,ExecutionFlourish.None),
        ExecutionFamily.Hammer=>("Forced down and crushed",false,ExecutionPush.Drop,ExecutionFlourish.ForceDown),     // devastating
        ExecutionFamily.Mace=>("Forced down and crushed",true,ExecutionPush.Drop,ExecutionFlourish.ForceDown),
        ExecutionFamily.Greataxe=>("Savage diagonal",false,ExecutionPush.Drop,ExecutionFlourish.None),                // savage
        ExecutionFamily.Axe=>("Savage diagonal",true,ExecutionPush.Shove,ExecutionFlourish.None),
        ExecutionFamily.Spear=>("Impale and kick away",true,ExecutionPush.Kick,ExecutionFlourish.None),               // authoritative
        ExecutionFamily.Polearm=>("Impale and kick away",false,ExecutionPush.Kick,ExecutionFlourish.None),
        ExecutionFamily.Shield=>("Shield bash and finish",false,ExecutionPush.Bash,ExecutionFlourish.ShieldBash),     // tactical
        ExecutionFamily.Unarmed=>("Grab, knee and punch",true,ExecutionPush.Shove,ExecutionFlourish.Knee),            // martial
        ExecutionFamily.Gauntlet=>("Grab, knee and runic cross",true,ExecutionPush.Shove,ExecutionFlourish.Knee),
        ExecutionFamily.Focus=>("Point-blank discharge",true,ExecutionPush.Kick,ExecutionFlourish.Discharge),         // destructive
        ExecutionFamily.Wand=>("Point-blank burst",true,ExecutionPush.Shove,ExecutionFlourish.Discharge),
        ExecutionFamily.Tome=>("Sealing page",true,ExecutionPush.Shove,ExecutionFlourish.Discharge),
        ExecutionFamily.Bow=>("Stave drive",false,ExecutionPush.Kick,ExecutionFlourish.None),
        _=>("Finishing strike",false,ExecutionPush.Shove,ExecutionFlourish.None)
    };
    // A weapon that carries divine power (a scepter, relic, talisman, chime or seal, or anything weighted to divine magic).
    public static bool Divine(ItemDefinition w)=>w && (w.conduit is ConduitKind.Scepter or ConduitKind.Relic or ConduitKind.Talisman or ConduitKind.Chime or ConduitKind.Seal
        || w.divine>.12f && w.divine>=w.arcane);
    static bool Blade(ExecutionFamily f)=>f is ExecutionFamily.Blade or ExecutionFamily.Longblade or ExecutionFamily.Curved or ExecutionFamily.Dagger or ExecutionFamily.Paired
        or ExecutionFamily.Spear or ExecutionFamily.Polearm or ExecutionFamily.Greatblade;
    static bool Heavy(ExecutionFamily f)=>f is ExecutionFamily.Hammer or ExecutionFamily.Mace or ExecutionFamily.Greataxe or ExecutionFamily.Axe or ExecutionFamily.Greatblade;
    static bool Magic(ExecutionFamily f)=>f is ExecutionFamily.Focus or ExecutionFamily.Wand or ExecutionFamily.Tome;

    // --- Section 8: how the body was broken ---------------------------------------------------------------------------
    // Read from the blow that broke it (MonsterBrain.React). A parry and a clash are named where they happen.
    public static BreakCause Cause(MonsterBrain m,in CombatImpact hit)
    {
        if(!m)return BreakCause.Pressure;
        if(hit.kind=="Magic")return BreakCause.Magic;
        if(hit.part is BodyPart.Gap or BodyPart.Joint)return BreakCause.WeakPoint;
        if(hit.source)
        {
            var to=Vector3.ProjectOnPlane(hit.source.position-m.transform.position,Vector3.up);
            if(to.sqrMagnitude>.01f && Vector3.Angle(m.transform.forward,to)>115)return BreakCause.Rear;
        }
        var c=hit.source?hit.source.GetComponent<CombatController>():null;
        if(!c || c.Attack==null)return BreakCause.Pressure;
        var a=c.Attack;
        string id=(a.id??"").ToLowerInvariant();
        if(c.ShieldCharging || id.Contains("bash") || id.Contains("shield"))return BreakCause.Shield;
        if(a.direction==AttackDirection.Low || a.context is AttackContext.Slide or AttackContext.Crouch)return BreakCause.Low;
        if(a.heavy || a.direction==AttackDirection.High)return BreakCause.Heavy;
        return BreakCause.Pressure;
    }
    public static BreakCause CauseOf(IExecutable t)=>t is MonsterBrain m?m.Cause:BreakCause.Pressure;

    // --- Section 9: what the body is ----------------------------------------------------------------------------------
    public static bool Boss(IExecutable t)=>t is KistaSovereign || t is MonsterBrain m && m && (m.GetComponent<IronColossus>() || m.GetComponent<SeaBishop>() || m.GetComponent<BossVariant>() || m.GetComponent<BroodMother>());
    static ExecutionFlourish Creature(IExecutable t)
    {
        if(Boss(t))return ExecutionFlourish.Boss;
        if(t is not MonsterBrain m)return ExecutionFlourish.None;
        var body=m.data.Body;
        if(m.data.tribe==Tribe.Skeleton || body==Tribe.Skeleton)return ExecutionFlourish.Scatter;
        if(m.data.tribe==Tribe.Knight || body is Tribe.Knight or Tribe.Sentinel)return ExecutionFlourish.Gap;
        return ExecutionFlourish.None;
    }
    // How a body sags while its opening lasts: by what it is, then by how it was broken.
    public static BreakPose PoseOf(IExecutable t,BreakCause cause)
    {
        if(t==null)return BreakPose.Stand;
        var shape=t.Physique;
        if(shape is ExecutionShape.Quadruped or ExecutionShape.Low)return BreakPose.Side;       // the hound loses its footing, onto its side
        if(shape==ExecutionShape.Flier)return BreakPose.Stand;
        if(Boss(t) || shape==ExecutionShape.Large)return BreakPose.Kneel;                         // a giant collapses onto one knee
        return cause switch
        {
            BreakCause.Heavy=>BreakPose.Knees,
            BreakCause.Shield or BreakCause.Low=>BreakPose.Ground,
            BreakCause.Rear=>BreakPose.Forward,
            BreakCause.Magic or BreakCause.Parry=>BreakPose.Back,
            _=>BreakPose.Stand
        };
    }

    public static ExecutionForm For(CombatController c,IExecutable t,in ExecutionVariant v)
    {
        var (name,grab,push,flourish)=Weapon(v.family);
        var f=v.family;
        if(c && Divine(c.Weapon) && f is not (ExecutionFamily.Bow))flourish=ExecutionFlourish.Divine;
        var cause=CauseOf(t);
        bool rear=false;
        if(t!=null && t.Root && c)
        {
            var toMe=Vector3.ProjectOnPlane(c.transform.position-t.Root.position,Vector3.up);
            rear=toMe.sqrMagnitude>.01f && Vector3.Angle(t.Root.forward,toMe)>115;
        }
        if(cause==BreakCause.Rear)rear=true;
        var pose=PoseOf(t,cause);
        float pace=1,weight=1,aim=0,look=0;
        string clip=null;
        // Section 8: continue the movement that broke it.
        switch(cause)
        {
            case BreakCause.Parry:
                name=Blade(f)?"Exposed chest thrust":name;
                if(Blade(f))clip="FinishThrust";
                break;
            case BreakCause.Heavy:
                name="Downward finishing strike ("+name.ToLowerInvariant()+")";
                clip=Blade(f)?"FinishPlunge":Heavy(f)?"FinishDrop":null;aim=-.25f;look=3;grab=false;
                break;
            case BreakCause.Shield:
                name="Ground execution";clip=Heavy(f) || Magic(f)?"FinishDrop":"FinishPlunge";aim=-.5f;look=7;grab=false;push=ExecutionPush.Pin;
                break;
            case BreakCause.Low:
                name="Downward thrust";clip=Heavy(f) || Magic(f)?"FinishDrop":"FinishPlunge";aim=-.45f;look=6;grab=false;push=ExecutionPush.Pin;
                break;
            case BreakCause.Clash:
                name="Immediate counterstrike";pace=.82f;grab=false;flourish=flourish==ExecutionFlourish.None?ExecutionFlourish.Counter:flourish;
                break;
            case BreakCause.Magic:
                if(Magic(f)){name="Point-blank magical discharge";flourish=ExecutionFlourish.Discharge;}
                break;
            case BreakCause.WeakPoint:
                name="Targeted finishing strike";weight=1.15f;pace=1.05f;
                break;
        }
        if(rear){name="Rear execution";push=push is ExecutionPush.Pin or ExecutionPush.Drop?push:ExecutionPush.Kick;if(pose==BreakPose.Stand)pose=BreakPose.Forward;}
        // Section 9: the body itself.
        var creature=Creature(t);
        bool boss=creature==ExecutionFlourish.Boss;
        var shape=t!=null?t.Physique:ExecutionShape.Humanoid;
        if(shape is ExecutionShape.Quadruped or ExecutionShape.Low)
        {
            name="Pinned and finished";grab=false;push=ExecutionPush.Pin;look=Mathf.Max(look,9);aim=Mathf.Min(aim,-.1f);
        }
        else if(shape==ExecutionShape.Large && !boss)
        {
            name="Kneeling giant: weak point";weight*=1.25f;aim=.15f;pace*=1.08f;grab=false;
        }
        if(creature==ExecutionFlourish.Gap){name="Armour gap";weight*=1.1f;}
        if(creature==ExecutionFlourish.Scatter && grab)name="Torso grab and shatter";
        if(boss){name="Boss execution";pace*=1.3f;push=ExecutionPush.Crash;grab=false;pose=BreakPose.Kneel;}
        if(t!=null && t.Physique is ExecutionShape.Quadruped or ExecutionShape.Low or ExecutionShape.Flier)grab=false;
        return new ExecutionForm(name,grab,push,pose,pace,weight,aim,look,clip,cause,rear,boss,flourish,creature);
    }
    public static bool Grabs(CombatController c,IExecutable t)=>c && c.Form.grab;
}
