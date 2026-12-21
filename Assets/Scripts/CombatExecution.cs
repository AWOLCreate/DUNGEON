using System.Collections.Generic;
using UnityEngine;

// Sections 19-21: finishing strikes. One deliberate press picks the best open body (line of sight, aim, distance and
// angle, with a sticky choice when several overlap), reserves it through ExecutionLedger, steps the player in along the
// line already faced (through the character controller: walls stop it, the view is never turned), and makes the player
// immune to hits from commitment to the end of the strike through the ordinary damage path (Health.ReceiveHit). Critical
// damage is applied once, at impact, and can kill only through that damage. Every exit releases the reservation, the
// target's hold and the immunity.
public sealed partial class CombatController
{
    public int Executions {get;private set;}
    // The body being finished (null when none). Compared against creatures directly in the trials.
    public IExecutable Victim {get;private set;}
    public ExecutionVariant Variant {get;private set;}
    // The execution's identity: the weapon, how the body was broken and what it is (ExecutionStyles).
    public ExecutionForm Form {get;private set;}
    public ExecutionEnd LastEnd {get;private set;}=ExecutionEnd.Completed;
    // Hits the execution immunity refused, and the last immunity window (for trials and the development console).
    public int ImmuneRefused {get;private set;}
    public float ImmuneFrom {get;private set;}=float.NegativeInfinity;
    public float ImmuneTo {get;private set;}=float.NegativeInfinity;
    public int LastExecutionDamage {get;private set;}
    public bool ExecutionLanded=>landed;
    bool executing,landed;
    float aligned,lungeLeft;
    Vector3 alignDir;
    IExecutable focus;
    readonly List<IExecutable> candidates=new();

    AttackDefinition Finisher=>Style.Resolve(AttackContext.Execution,false)??Style.Resolve(AttackContext.Execution,true);
    // Scoped immunity: from the frame the finishing strike is committed until it completes or is abandoned.
    public bool ExecutionImmune=>Victim!=null && Attack!=null && Attack.context==AttackContext.Execution;
    // Called by Health.ReceiveHit before anything else: a refused hit deals no damage, stagger, push or interruption.
    // Only hits are refused; status ticks, traps and falls are not this window's business, and no other immunity is touched.
    public bool Refuse(CombatImpact hit)=>RefuseHit();
    public bool RefuseHit()
    {
        if(!ExecutionImmune)return false;
        ImmuneRefused++;
        return true;
    }

    // --- Choosing the body -------------------------------------------------------------------
    // A finishing strike is only offered where it can land: no further than the weapon in hand, held as it is, reaches.
    public float ExecuteReach=>Mathf.Min(CombatTuning.Live.executeRange,Weapon?Held.reach*CombatTuning.Live.executeBlade:CombatTuning.Live.executeFist);
    // How far the approach (the step in along the line faced) may close beyond the strike's own reach.
    public float ExecuteApproach(IExecutable t)=>t==null?0:Mathf.Min(ExecutionVariants.For(Weapon,HeldTwoHanded,Shielded,t.Physique).lunge,CombatTuning.Live.executeRange);
    public bool CanExecute=>isActiveAndEnabled && player.enabled && !health.IsDead && !MenuOpen && !player.UsingDoor && !Broken &&
        ExecuteWindow && Grounded && Clearance && Finisher!=null && Stamina>=Finisher.stamina*Held.stamina;
    // When a finishing strike may be started: at rest, guarding, straight out of a parry (the break so often comes from
    // one), or in the recovery of a blow that has already landed its contact window. The rhythm is never interrupted.
    public bool ExecuteWindow=>CanInteract || Guarding || Phase==CombatPhase.Parry ||
        Attack!=null && Attack.context!=AttackContext.Execution && Progress>=Attack.active.y;
    // The attack button (the person's brief, 2026-12-21): a left click while an opening is offered and can be taken
    // starts the finishing strike instead of an ordinary blow. Nothing else is needed; the separate Finish key still works.
    public int ClickExecutions {get;private set;}
    public bool PressExecute()
    {
        // Clicks during a finishing strike are swallowed: they never buffer a combination that would cut it short.
        if(Victim!=null && Attack!=null && Attack.context==AttackContext.Execution)return true;
        if(DungeonParty.Guest || !isActiveAndEnabled || MenuOpen || !player || !player.enabled)return false;
        if(!AnyOpen())return false;
        if(!CanExecute || Finishable()==null)return false;
        if(!Execute())return false;
        ClickExecutions++;
        return true;
    }
    readonly List<IExecutable> openScan=new();
    bool AnyOpen(){ExecutionLedger.Candidates(openScan);foreach(var t in openScan)if(ExecutionLedger.Exists(t) && t.Open)return true;return false;}
    Vector3 Eye=>player && player.playerCamera?player.playerCamera.transform.position:transform.position+Vector3.up*1.55f;
    Vector3 Look=>player && player.playerCamera?player.playerCamera.transform.forward:transform.forward;
    // Lower is better. Aim counts most, then distance, then the body's facing.
    float Score(IExecutable t,out bool inReach)
    {
        var rules=CombatTuning.Live;
        inReach=false;
        if(t==null || !t.Open || !ExecutionLedger.FreeFor(t,this))return float.MaxValue;
        var flat=Vector3.ProjectOnPlane(t.Root.position-transform.position,Vector3.up);
        float gap=flat.magnitude-t.Radius;
        float allowed=Weapon || t.BareHanded?ExecuteReach*t.Gap:0;
        if(allowed<=0 || Mathf.Abs(t.Root.position.y-transform.position.y)>rules.executeStep)return float.MaxValue;
        float body=Vector3.Angle(transform.forward,flat);
        if(body>rules.executeArc*.5f)return float.MaxValue;
        // The step in may close some of the distance, never more than the variant's approach.
        float approach=ExecuteApproach(t);
        if(gap>allowed+approach)return float.MaxValue;
        if(!t.InSight(Eye,transform))return float.MaxValue;
        inReach=gap<=allowed;
        float aim=Vector3.Angle(Look,t.Core-Eye);
        return aim/45f+Mathf.Max(0,gap)/Mathf.Max(.1f,allowed+approach)*.8f+body/Mathf.Max(1,rules.executeArc)*.4f;
    }
    // The body a finishing strike would be aimed at, or null. A body already chosen keeps the choice unless another
    // is clearly better, so two overlapping openings do not flicker between them.
    public IExecutable Finishable()=>Finishable(out _);
    public IExecutable Finishable(out bool inReach)
    {
        ExecutionLedger.Candidates(candidates);
        IExecutable best=null;float top=float.MaxValue;bool bestReach=false;
        if(!ExecutionLedger.Exists(focus))focus=null;
        float kept=focus!=null?Score(focus,out var keptReach):float.MaxValue;
        foreach(var t in candidates)
        {
            float s=Score(t,out var r);
            if(s<top){top=s;best=t;bestReach=r;}
        }
        if(focus!=null && kept<float.MaxValue && best!=focus && top>kept-.25f){best=focus;top=kept;Score(focus,out bestReach);}
        focus=best;
        inReach=bestReach;
        return best;
    }

    // --- Commitment ------------------------------------------------------------------------
    // Deliberate and optional. The approach is a short step along the line already faced; the view is never turned.
    public bool Execute()
    {
        if(DungeonParty.Guest || !CanExecute)return false;
        var target=Finishable();
        if(target==null)return false;
        var variant=ExecutionVariants.For(Weapon,HeldTwoHanded,Shielded,target.Physique);
        var form=ExecutionStyles.For(this,target,variant);
        if(!string.IsNullOrEmpty(form.clip) && ExecutionVariants.Authored(form.clip))variant=variant.With(form.clip,form.name);
        var move=ExecutionVariants.Strike(Finisher,variant);
        // Clearance: the step in must not pass through a wall. Without room, only a strike already in reach is allowed.
        var flat=Vector3.ProjectOnPlane(target.Root.position-transform.position,Vector3.up);
        float gap=flat.magnitude-target.Radius;
        float allowed=ExecuteReach*target.Gap;
        float want=Mathf.Max(0,gap-Mathf.Min(variant.standoff,allowed));
        float room=Room(flat.normalized,want);
        if(gap-room>allowed+.02f)return false;
        if(!ExecutionLedger.Reserve(target,this))return false;
        if(Guarding)Guard(false);
        executing=true;
        bool began=Begin(0,true);
        executing=false;
        if(!began || Attack==null || Attack.context!=AttackContext.Execution)
        {
            ExecutionLedger.Free(target,this);
            return false;
        }
        // The variant's copy of the finisher: its pose, timing and contact window.
        Attack=move;
        // The staged timeline (ExecutionSequence), lightly quickened or slowed by the weapon's own speed.
        Pace=variant.pace*form.pace/Mathf.Clamp(Held.speed*SwingSpeed,.85f,1.15f);
        duration=ExecutionSequence.Length(Pace);
        DeepClip="Deep_"+Attack.clip;AimClip=(Pitch>0?"Down_":"High_")+Attack.clip;
        Victim=target;Variant=variant;Form=form;landed=false;LastExecutionDamage=0;
        Clock=0;Stage=ExecutionStage.Engage;stageCued=ExecutionStage.None;ReadyAgain=false;
        alignDir=flat.normalized;lungeLeft=Mathf.Min(room,variant.lunge);aligned=0;
        ImmuneFrom=Time.time;ImmuneTo=float.PositiveInfinity;
        // The opening is held until the blow can land, and no longer; once per break.
        target.Hold(ExecutionSequence.ImpactTime(Pace)+.12f);
        AudioCuePlayer.Play("Gather",transform.position+Vector3.up,Bus.Combat,.4f,false,60);
        ExecutionLedger.RaiseCommitted(this,target,variant);
        return true;
    }
    // How far the body can travel along dir before something solid stops it (bodies of creatures do not count).
    float Room(Vector3 dir,float want)
    {
        if(want<=0 || !TryGetComponent<CharacterController>(out var cc))return Mathf.Max(0,want);
        float r=cc.radius*.95f;
        var bottom=transform.position+Vector3.up*(r+cc.stepOffset+.02f);
        var top=transform.position+Vector3.up*Mathf.Max(r+cc.stepOffset+.03f,cc.height-r);
        var hits=Physics.CapsuleCastAll(bottom,top,r,dir,want,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float free=want;
        foreach(var h in hits)
        {
            if(h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<Health>() || h.collider.GetComponentInParent<LootItem>())continue;
            if(h.distance<=0)continue;
            free=Mathf.Min(free,h.distance);
        }
        return Mathf.Max(0,free);
    }
    // R20.4/R20.5 decision: the player is posed procedurally by DungeonGait from baked strike poses (written to the bones,
    // not played as Animator clips), so Animator.MatchTarget and Mecanim IK do not apply, and root motion is never used (it would move
    // the first-person view). Alignment is root-motion-free: a short step through the CharacterController (grounded,
    // collision-checked, capped by the variant lunge and by Room); the feet are placed on the ground by the gait's own
    // two-bone leg solver (DungeonGait.Leg) as the body steps, and the
    // hands by the weapon grip of the baked pose. The view never turns.
    // The approach: the remaining distance to the variant's standoff, spread over the wind-up, through the character
    // controller (FirstPersonController.Move). No rotation: the player's view stays where the player put it.
    Vector3 AlignStep(float dt)
    {
        if(Victim==null || landed || Attack==null || !ExecutionImmune || lungeLeft<=0 || Progress>=Attack.active.x || !ExecutionLedger.Exists(Victim))return Vector3.zero;
        var flat=Vector3.ProjectOnPlane(Victim.Root.position-transform.position,Vector3.up);
        float gap=flat.magnitude-Victim.Radius;
        float want=gap-Mathf.Min(Variant.standoff,ExecuteReach*Victim.Gap);
        if(want<=.005f)return Vector3.zero;
        // The step is taken in the engagement and the grab: it is done before the weapon is drawn back.
        float left=Mathf.Max(.02f,ExecutionSequence.Grab/ExecutionSequence.Total*duration-Clock);
        float step=Mathf.Min(want,lungeLeft,want*Mathf.Clamp01(dt/left*1.6f)+dt*.5f);
        lungeLeft-=step;aligned+=step;
        return flat.normalized*step;
    }
    public float Aligned=>aligned;

    // --- The blow ------------------------------------------------------------------------
    // Once per frame while a finishing strike runs: the target must still be there, and the blow lands once.
    // Seconds since the click, the stage that clock is in, and the timeline's pace (ExecutionSequence).
    public float Clock {get;private set;}
    public ExecutionStage Stage {get;private set;}
    public float Pace {get;private set;}=1;
    public int StageChanges {get;private set;}
    // The last finishing strike was ended by raising the guard in its return to stance (trials).
    public bool ReadyAgain {get;private set;}
    // A finishing strike on its own clock: the controller's linear clock does not end it (CombatController.Update).
    bool Staged=>Victim!=null && ExecutionLedger.Exists(Victim) && Attack!=null && Attack.context==AttackContext.Execution && Stage!=ExecutionStage.Done;
    ExecutionStage stageCued;

    void ExecutionTick()
    {
        if(Victim==null || Attack==null || Attack.context!=AttackContext.Execution)return;
        var t=Victim;
        // A body removed at any point (despawned, carried off) ends the strike's hold on this player: the strike plays out
        // on the ordinary clock and nothing waits for a body that is gone.
        if(!ExecutionLedger.Exists(t)){Abandon(landed?ExecutionEnd.Completed:ExecutionEnd.TargetLost);return;}
        // The staged clock drives the pose: fast, deliberate, explosive, heavy, fluid. Before the blow the clock waits at
        // the impact for the contact test below; after it, it runs on to the end.
        Clock+=Time.deltaTime;
        var was=Stage;
        Stage=ExecutionSequence.StageAt(Clock,Pace);
        if(Stage!=was)StageChanges++;
        float pose=ExecutionSequence.Pose(Clock,Pace,Attack.active.x);
        if(!landed)pose=Mathf.Min(pose,Attack.active.x);
        Progress=Mathf.Min(pose,.9995f);
        if(Stage==ExecutionStage.Done)Progress=.9995f;
        if(Stage!=stageCued){stageCued=Stage;ExecutionPresence.Enter(this,t,Stage);}
        GuideView(t);
        // Readiness: in the return to stance a guard or a dodge takes over at once (raise the weapon for the next blow).
        if(landed && Stage>=ExecutionStage.Recover && guardInput){ReadyAgain=true;ClearStrike();Phase=CombatPhase.Ready;Guard(true,Sector);return;}
        if(landed && Stage==ExecutionStage.Done){ClearStrike();Phase=CombatPhase.Ready;return;}
        // After the blow a body that falls, is removed or carried off is simply done with: the strike completes.
        if(!landed && (t.Root==null || !t.Root.gameObject.activeInHierarchy || !t.Life || t.Life.IsDead))
        {
            Abandon(ExecutionEnd.TargetLost);
            return;
        }
        if(landed || Progress<Attack.active.x)return;
        // The blow arrives. It must still reach: a body that moved away or something solid between ends it with nothing dealt.
        var flat=Vector3.ProjectOnPlane(t.Root.position-transform.position,Vector3.up);
        float gap=flat.magnitude-t.Radius;
        float reach=Mathf.Max(Weapon?Held.reach:CombatTuning.Live.executeFist,ExecuteReach*t.Gap)+.15f;
        if(gap>reach || !t.InSight(Eye,transform) || Vector3.Angle(transform.forward,flat)>CombatTuning.Live.executeArc*.5f+15)
        {
            Abandon(ExecutionEnd.Misaligned);
            return;
        }
        Land(t);
    }
    void Land(IExecutable t)
    {
        landed=true;
        var rules=CombatTuning.Live;
        // Weapon power through the one calculation (base x grip + attributes + run + gear), the finisher's own scale, the
        // variant's weight, and the grip's critical and execution coefficients (GripProfile). Then gear, then the body's
        // own rule (the boss phase cap). Nothing sets health: a body survives what does not exceed it.
        float power=EquipmentStats.Strike(Held,PhysicalBonus,FinesseBonus,CharacterStats.Points(CharacterStats.Attribute.Intelligence),
            CharacterStats.Points(CharacterStats.Attribute.Faith),player.RunBonus,bag.DamageBonus).Total;
        float critical=ExecutionRules.Live.critical*Mathf.Max(.1f,Held.critical)*Mathf.Max(.1f,Held.execution);
        int amount=Mathf.Max(1,Mathf.RoundToInt(power*Attack.damageScale*Variant.weight*Form.weight*critical*Edge));
        amount=GearEffects.Strike(this,t.Life,amount);
        int cap=Mathf.Max(0,t.Cap(int.MaxValue));
        // A boss execution takes a whole phase of its health: down to its next phase line, or a third of it where it has none.
        var share=t.FinishShare;
        if(share.y>0)amount=Mathf.Clamp(amount,Mathf.CeilToInt(t.Life.maxHealth*share.x),Mathf.CeilToInt(t.Life.maxHealth*share.y));
        else if(Form.boss){int phase=cap<int.MaxValue?cap:Mathf.CeilToInt(t.Life.maxHealth*ExecutionRules.Live.bossPhase);amount=Mathf.Max(amount,Mathf.Min(phase,t.Life.CurrentHealth));}
        amount=Mathf.Min(amount,cap);
        var point=t.Core;
        int before=t.Life.CurrentHealth;
        if(amount>0)t.Life.ReceiveHit(new CombatImpact(transform,point,Attack.id,Weapon?"Sword":"Box",amount,Attack.stagger,Form.push is ExecutionPush.Pin or ExecutionPush.Drop?0:Attack.knockback*Held.knockback*.3f,null,transform.forward,BodyPart.Body,0));
        // A body that weighs blows itself (a broken king) may scale the blow after the cap: the phase line still holds.
        if(!t.Life.IsDead && before-t.Life.CurrentHealth>cap)t.Life.RestoreHealth(before-t.Life.CurrentHealth-cap);
        int dealt=Mathf.Max(0,before-t.Life.CurrentHealth);
        LastExecutionDamage=dealt;
        bool killed=t.Life.IsDead;
        landedThisSwing=true;
        Executions++;Confirmed++;
        float hold=Mathf.Min(Variant.stop>0?Variant.stop:rules.stopHeavy,rules.stopLimit);
        LastStop=hold;
        Stop(hold);
        if(t is MonsterBrain m)m.Stun(hold);
        WearWeapon(rules.wearHeavy);
        Stimulus.Emit(point,transform,NoiseKind.Combat);
        string wound=Wound(Attack,Weapon,true,killed);
        AudioCuePlayer.Play(wound,point,Bus.Combat,.69f,false,32);
        AudioCuePlayer.Play("Execute",point,Bus.Combat,.7f,false,20);
        if(killed && wound!="Fatal")AudioCuePlayer.Play("Fatal",point,Bus.Combat,.3f,false,32);
        // The layered impact (ExecutionPresence): material transient, deep thud, the body's reaction, blood and material
        // flecks from the contact point, the surroundings sinking for a breath.
        ExecutionPresence.Impact(this,t,point,killed);
        if(Variant.family is ExecutionFamily.Focus or ExecutionFamily.Wand or ExecutionFamily.Tome)SpellVisual.Impact(point,-transform.forward,new Color(.55f,.75f,1),1.6f);
        if(t is MonsterBrain brain && Hide(brain.data.tribe) is var (hide,gain))AudioCuePlayer.Play(hide,point,Bus.Combat,gain);
        Signal(killed?"Defeated":"Finished");
        if(!GetComponent<NetworkTraveller>())CombatFeedbackUI.ShowHitMarker();
        // A survivor gathers itself: the hold is let go and it regains composure after its own respite.
        if(!killed)t.Unhold(true);
        ExecutionLedger.RaiseImpacted(this,t,dealt,killed);
        Hit?.Invoke(t.Life,dealt);
    }
    // Ends the finishing strike early: the strike plays out as a miss, but immunity, hold and reservation end now.
    void Abandon(ExecutionEnd why)
    {
        var t=Victim;
        if(t==null)return;
        EndExecution(why);
    }
    // Releases everything a finishing strike holds. Safe to call more than once.
    void EndExecution(ExecutionEnd why)
    {
        var t=Victim;
        if(t==null)return;
        Victim=null;
        ImmuneTo=Time.time;
        ResetViewDip();GrabShown=0;
        LastEnd=why;
        if(!landed && t.Life)t.Unhold(false);
        ExecutionLedger.Free(t,this);
        ExecutionLedger.RaiseEnded(this,t,why);
    }
    // From ClearStrike: whichever way the strike ended. A strike that landed and ran out completed.
    ExecutionEnd ending=ExecutionEnd.Replaced;
    void ReleaseVictim()
    {
        if(Victim==null)return;
        EndExecution(landed && ending==ExecutionEnd.Replaced?ExecutionEnd.Completed:ending);
        ending=ExecutionEnd.Replaced;
    }
    void OnDisable()
    {
        if(Victim==null)return;
        ending=pawn?ExecutionEnd.Disconnected:ExecutionEnd.Disabled;
        ReleaseVictim();
        ExecutionLedger.FreeAll(this);
    }
}
