using UnityEngine;

// Sections 19-20 for creatures: when a creature can be finished, where its core is, and how a finishing strike holds and
// lets go of it. Its own state machine is untouched: a hold only keeps the posture break (and the stagger) open.
public sealed partial class MonsterBrain : IExecutable
{
    float heldFrom,resumeFrom,immuneFrom,spentBreak=-1;
    bool holding;
    public Transform Root=>transform;
    // Vulnerable: broken posture, alive, marked finishable, not in a scripted invulnerable moment. Any health will do:
    // the finishing strike deals damage, it does not decide death.
    public bool Open=>data && data.executable && Life && !Life.IsDead && !Life.Invulnerable && posture.Broken && posture.Until!=spentBreak && gameObject.activeInHierarchy;
    public float OpenUntil=>posture.Until;
    public bool Finishable(CombatController by)=>Open && ExecutionLedger.FreeFor(this,by);
    // The Colossus folds forward until his furnace is in reach: he is measured from there.
    IronColossus colossus;bool askedColossus;
    IronColossus Iron{get{if(!askedColossus){askedColossus=true;TryGetComponent(out colossus);}return colossus;}}
    public Vector2 FinishShare=>Iron?ColossusMoves.Live.finishShare:default;
    public float Radius=>Iron && posture.Broken?Mathf.Max(1.2f,Flat(Core-transform.position).magnitude+.35f):data.radius;
    public float Height=>Iron && posture.Broken?2.6f:data.height;
    public float Gap=>data.finishGap;
    public bool BareHanded=>data.finishUnarmed;
    // By the body it wears (data.Body: a Crypt Skeleton or Grave Knight wears the Scavenger frame, the Brood Mother the
    // spider's), not its name: hounds and spiders go on their legs, a flier hangs above the floor.
    public ExecutionShape Physique=>data.aloft>.5f?ExecutionShape.Flier:ExecutionVariants.ShapeOf(data.height,data.radius,data.Body is Tribe.Hound or Tribe.Spider,
        data.Body is Tribe.Crystalback or Tribe.Burrower or Tribe.Deepcrawler or Tribe.Mimic);
    public Vector3 Core
    {
        get
        {
            if(Iron && motion!=null)return motion.Point("Core");
            var j=motion!=null?motion.Joint("Chest")??motion.Joint("Withers")??motion.Joint("Spine"):null;
            if(j)return j.position;
            float share=Physique switch{ExecutionShape.Low=>.55f,ExecutionShape.Quadruped=>.6f,ExecutionShape.Large=>.6f,ExecutionShape.Flier=>.5f,_=>.66f};
            return transform.position+Vector3.up*(data.aloft+data.height*share);
        }
    }
    // The Colossus's furnace cannot be reached through his back.
    public bool InSight(Vector3 from,Transform viewer)=>Clear(from,viewer) && (!Iron || Vector3.Angle(transform.forward,Flat(from-transform.position))<=100);
    // Once per break: keep the opening until the blow can land, and no longer than the rule allows.
    public void Hold(float seconds)
    {
        if(heldBreak==posture.Until || !posture.Broken)return;
        heldFrom=posture.Until;resumeFrom=resume;immuneFrom=immune;holding=true;
        float until=Mathf.Max(posture.Until,Time.time+Mathf.Min(seconds,CombatTuning.Live.executeHold));
        posture.Extend(until);
        heldBreak=posture.Until;
        resume=Mathf.Max(resume,posture.Until);immune=resume+.55f;
    }
    public void Unhold(bool landed)
    {
        if(landed)
        {
            // It took the blow and lived: it gathers itself after a short respite, then recovers its posture as usual.
            posture.Shorten(Time.time+ExecutionRules.Live.composure);
            resume=Mathf.Max(Time.time,posture.Until);immune=resume+.55f;
            spentBreak=posture.Until;   // one finishing strike per break
            heldBreak=posture.Until;
        }
        else if(holding)
        {
            // Nothing landed: the break ends when it would have, as if no one had tried.
            posture.Shorten(heldFrom);
            resume=Mathf.Max(Time.time,resumeFrom);immune=immuneFrom;
            heldBreak=posture.Until;
        }
        holding=false;
    }
    // Execution presentation (ExecutionBody). A body finished by the blow stays on the blade through the follow-through
    // and falls when it is pushed away: its death pose waits until then. Nothing about the death itself changes.
    public void HoldDeath(float seconds){if(State==HuntState.Dead && seconds>0)entered=Mathf.Max(entered,Time.time+seconds);}
    public void ReleaseDeath(){if(State==HuntState.Dead && entered>Time.time)entered=Time.time;}
    public bool DeathHeld=>State==HuntState.Dead && entered>Time.time;
    // Pushed along the floor (a shove or a stumble), alive or dead, through the creature's own collision-checked step.
    public void Drift(Vector3 velocity){if(velocity.sqrMagnitude>1e-6f)Step(Flat(velocity));}
    // How the current break came about (ExecutionStyles.Cause, section 8 of the brief): recorded where the posture gave
    // way, read by the execution that follows. A break nothing named is plain pressure.
    BreakCause lastBreak;int lastBreakCount=-1;
    public BreakCause Cause=>posture!=null && lastBreakCount==posture.Breaks?lastBreak:BreakCause.Pressure;
    public void BrokeBy(BreakCause cause){if(posture==null)return;lastBreak=cause;lastBreakCount=posture.Breaks;}
    // Boss phase rule: a body with a phase threshold is not carried past it by one blow; the phase change happens as usual.
    public int Cap(int amount)
    {
        if(Iron && Iron.Now==IronColossus.Phase.Fighting)
        {
            int floor=Mathf.FloorToInt(Life.maxHealth*Iron.breachAt);
            // Ordinary blows had already carried him past it and the restart only waits for this break to end.
            if(Life.CurrentHealth<=floor)floor=Mathf.Max(1,Mathf.FloorToInt(Life.maxHealth*.15f));
            return Mathf.Clamp(Life.CurrentHealth-floor,0,amount);
        }
        if(TryGetComponent<SeaBishop>(out var bishop) && bishop.Now==SeaBishop.Phase.Chapel)return Mathf.Clamp(Life.CurrentHealth-Mathf.FloorToInt(Life.maxHealth*bishop.moltAt),0,amount);
        return amount;
    }
}
