using UnityEngine;

// Super-prompt sections 4 and 6: the numbers behind the body's lean and its cast and strike body drive, adjustable in the
// Inspector. An optional Resources/Loadout/RigTuning asset (Create > Dungeon > Rig tuning) overrides these defaults;
// without one the defaults below are used. Read every frame by DungeonGait, so a change shows at once in Play Mode.
[CreateAssetMenu(menuName="Dungeon/Rig tuning")]
public sealed class RigTuning : ScriptableObject
{
    [Header("Lean: overall degrees from pelvis to neck, measured from standing")]
    [Tooltip("Forward lean against forward speed (m/s). The person's table: walk 3-6, run 7-12, sprint 15-22 degrees.")]
    public AnimationCurve leanAhead=new AnimationCurve(new Keyframe(0,0,2.3f,2.3f),new Keyframe(2,4.6f,2.4f,2.4f),new Keyframe(4,9.6f,3.4f,3.4f),new Keyframe(6,18.6f,4.5f,2),new Keyframe(7,20,0,0));
    [Tooltip("Backward weight shift at a full backpedal (4 m/s).")] public float leanBack=5.2f;
    [Tooltip("Sideways lean at a full strafe (4 m/s).")] public float leanAside=7.6f;
    [Tooltip("Sideways lean into a turn: degrees for each degree a second of turn at 1 m/s.")] public float leanTurn=.023f;
    [Tooltip("Most a turn may add.")] public float leanTurnMost=13;
    [Tooltip("Degrees for each m/s2 of speeding up or braking (ahead, aside).")] public Vector2 leanChange=new(.3f,.25f);
    [Tooltip("Most a change of speed may add (ahead, aside).")] public Vector2 leanChangeMost=new(4,3);
    [Tooltip("Degrees into a slope for a 45 degree climb.")] public float leanSlope=12;
    [Tooltip("Degrees forward under a full load.")] public float leanLoad=5;
    [Tooltip("Below this many degrees the body stays upright.")] public float leanDeadZone=.4f;
    [Tooltip("One limit for any direction: degrees ahead and aside.")] public Vector2 leanLimit=new(22,15);
    [Tooltip("The forward lean kept with a weapon stance up (the stance already crouches).")] [Range(.5f,1)] public float leanArmed=.88f;
    [Tooltip("Spring: how fast the lean follows (rad/s) and how damped it is (1 = no overshoot).")] public Vector2 leanSpring=new(9,.62f);
    [Header("Lean: who takes it")]
    [Tooltip("Shares at the pelvis, spine and chest. The legs are solved back onto the feet.")] public Vector3 leanShares=new(.4f,.34f,.26f);
    [Tooltip("Part of the forward lean the neck gives back so the head stays up.")] [Range(0,.8f)] public float neckReturn=.5f;
    [Tooltip("Metres the pelvis travels for each degree of lean.")] public float leanTravel=.0012f;
    [Header("Lean kept during actions (0 = the clip's own body only)")]
    [Range(0,1)] public float leanStrike=.35f;
    [Range(0,1)] public float leanGuard=.45f;
    [Range(0,1)] public float leanReaction=.2f;
    [Range(0,1)] public float leanAir=.4f;
    [Range(0,1)] public float leanLanding=.6f;
    [Range(0,1)] public float leanCrouch=.5f;
    [Range(0,1)] public float leanCast=.6f;
    [Header("Body drive")]
    [Tooltip("Scales every cast's gather and drive.")] [Range(0,2)] public float castDrive=1;
    [Tooltip("Scales the plant and drive of strikes (light, heavy, charged, finishing).")] [Range(0,2)] public float strikeDrive=1;
    [Tooltip("Scales the turn and brace of a deflection.")] [Range(0,2)] public float parryDrive=1;
    [Tooltip("Scales the limp, the guarded carriage and the whole-body part of hit reactions.")] [Range(0,2)] public float injury=1;
    [Tooltip("Scales the wading walk: the lifted knees, the lean and the raised arms of a body in deep water. 0 walks as on dry floor.")] [Range(0,1.5f)] public float wade=1;
    [Tooltip("How much shorter the hurt leg's step is at a full limp (and the sound leg's longer by 0.6 of it).")] [Range(0,.4f)] public float limpStep=.18f;
    [Tooltip("How much of the planted-foot hold is used while the body stands (0 leaves the pose's own foot travel).")] [Range(0,1)] public float footHold=1;
    [Tooltip("How far the pose may ask a planted foot to move before it is lifted and stepped there (metres).")] [Range(.015f,.12f)] public float footLeash=.04f;
    [Tooltip("How long that step takes (seconds).")] [Range(.06f,.3f)] public float footStepTime=.13f;
    [Tooltip("How high the foot is lifted in that step (metres).")] [Range(.01f,.08f)] public float footStepLift=.035f;
    [Tooltip("How much of their stride the legs keep under a strike thrown while the body is still travelling (0 plants them as the strike asks).")] [Range(0,1)] public float strideKeep=.9f;
    [Tooltip("Travel speed at which the legs begin to keep their stride under a strike (m/s).")] [Range(0,3)] public float strideFrom=.15f;
    [Tooltip("Travel speed at which they keep all of it (m/s).")] [Range(.5f,6)] public float strideFull=1.2f;
    [Tooltip("How much of the planted-foot hold is used while travelling: a foot the stride has put down stays where it landed until it lifts (0 leaves the cycles as baked).")] [Range(0,1)] public float gaitLock=1;
    [Tooltip("Uneven ground: each foot is carried to the ground under its own ball and laid along it, and the pelvis lowers for the lower foot (0 leaves the feet on the body's own level).")] [Range(0,1)] public float footGround=1;
    [Tooltip("First person: how wide a part of the middle of the view the hands and forearms are kept out of, as a share of the picture's height (0 leaves them where the pose puts them).")] [Range(0,.12f)] public float viewAim=.045f;

    static RigTuning live;
    public static RigTuning Live
    {
        get
        {
            if(!live)live=Resources.Load<RigTuning>("Loadout/RigTuning");
            if(!live)live=CreateInstance<RigTuning>();
            return live;
        }
    }
}
