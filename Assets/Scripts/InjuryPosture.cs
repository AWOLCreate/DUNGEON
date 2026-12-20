using UnityEngine;

// Sections 26-27, the body's share: laid over the finished pose each frame (after LiveCharacterAnimation's gait, weapon hold
// and thumb limits; before the first-person view model and foley), on the spine and chest only, so the legs keep the feet
// the gait placed and both hands stay on whatever they hold (arms ride the chest rigidly: grip contact, aim and guard are
// kept). The camera is not under these bones and is never moved.
//   Injury: a guarded, slightly hunched torso (Injured and worse), laboured breathing (Wounded and worse) and a limp roll
//   timed to the gait's own contact phase on the hurt side (Critical, Near death), scaled by actual speed: standing still
//   shows no limp, and nothing ever plays by itself.
//   Grip-aware carriage: a two-handed weapon carried out of the fighting stance adds effort to the hunch.
//   Hit reactions: the last HitReaction outcome compresses the torso away from the side it came from (front, rear, left,
//   right variants), scaled by its outcome, eased out over its show time.
[DefaultExecutionOrder(100)]
public sealed class InjuryPosture : MonoBehaviour
{
    InjuryState state;HitReaction hit;Health life;CombatController combat;LiveCharacterAnimation motion;CharacterController body;Animator rig;
    Transform spine,chest,visual;
    // Degrees, for the trials: what was laid over the pose in the last frame (pitch forward +, roll toward the right +).
    public float Pitch {get;private set;}
    public float Roll {get;private set;}
    public float HitPitch {get;private set;}
    public float HitRoll {get;private set;}
    public bool Bound=>spine && chest;
    // Why nothing was laid over the pose this frame ("" when it was).
    public string Skip {get;private set;}="";
    // The hurt side favoured by the limp (+1 right leg, -1 left).
    public int Side=1;
    void Start()
    {
        state=InjuryState.Of(this);life=GetComponent<Health>();combat=GetComponent<CombatController>();
        motion=GetComponent<LiveCharacterAnimation>();body=GetComponent<CharacterController>();
        rig=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")?.GetComponent<Animator>();
        if(!rig)rig=GetComponentInChildren<Animator>();
        if(rig && rig.isHuman)
        {
            spine=rig.GetBoneTransform(HumanBodyBones.Spine);
            chest=rig.GetBoneTransform(HumanBodyBones.Chest)??rig.GetBoneTransform(HumanBodyBones.UpperChest);
            visual=rig.transform;
        }
    }
    void LateUpdate()
    {
        Pitch=Roll=HitPitch=HitRoll=0;
        Skip=!Bound?"unbound":!state?"no state":life && life.IsDead?"dead":!rig.enabled?"rig off":motion && !motion.enabled?"motion off":"";
        if(Skip!="")return;
        if(!hit && combat)combat.TryGetComponent(out hit);
        var v=body?body.velocity:Vector3.zero;
        float speed=new Vector2(v.x,v.z).magnitude;
        float moving=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1.6f,speed));
        float pitch=0,roll=0;
        // Guarded torso and carrying effort.
        float effort=combat && combat.HeldTwoHanded && combat.Weapon && !combat.Ready?1:0;
        pitch+=state.Guard*5f+effort*state.Guard*2.5f;
        // Breathing: deeper and quicker as the bands worsen (independent of the steps).
        float rate=Mathf.Lerp(.25f,.75f,state.Breath);
        pitch+=Mathf.Sin(Time.time*rate*Mathf.PI*2)*state.Breath*.9f;
        // Limp: on the half of the gait cycle when the hurt leg bears weight, the torso drops and rolls over it.
        if(motion && state.Limp>.01f && moving>.01f)
        {
            float phase=motion.ContactPhase;
            float half=Side>0?(phase>=.5f?(phase-.5f)*2:-1):(phase<.5f?phase*2:-1);
            float bump=half>=0?Mathf.Sin(half*Mathf.PI):0;
            roll+=Side*state.Limp*moving*bump*4.5f;
            pitch+=state.Limp*moving*bump*2.5f;
        }
        // Hit reaction: pushed away from the blow.
        if(hit)
        {
            float k=hit.Intensity;
            if(k>0)
            {
                var d=hit.LastLocal;
                HitPitch=-d.z*k*9f;   // a blow from ahead rocks the chest back, from behind folds it forward
                HitRoll=-d.x*k*8f;    // from the right it leans left
                pitch+=HitPitch;roll+=HitRoll;
            }
        }
        Pitch=pitch;Roll=roll;
        if(Mathf.Abs(pitch)<.01f && Mathf.Abs(roll)<.01f)return;
        var right=visual.right;var ahead=visual.forward;
        // 40% at the spine, 60% at the chest.
        spine.rotation=Quaternion.AngleAxis(pitch*.4f,right)*Quaternion.AngleAxis(-roll*.4f,ahead)*spine.rotation;
        chest.rotation=Quaternion.AngleAxis(pitch*.6f,right)*Quaternion.AngleAxis(-roll*.6f,ahead)*chest.rotation;
    }
}
