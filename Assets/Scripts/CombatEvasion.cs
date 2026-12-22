using System;
using UnityEngine;

// Quicksteps, withdrawn and redirected strikes, and held heavies.
// Each of these ends the swing it interrupts before anything else happens, so nothing can land late.
public sealed partial class CombatController
{
    public int Dodges {get;private set;}
    public int Evaded {get;private set;}
    public int PerfectDodges {get;private set;}
    public int Feints {get;private set;}
    public int Morphs {get;private set;}
    // Local x and z of the current or last quickstep.
    public Vector2 DodgeLine {get;private set;}
    public float CounterUntil {get;private set;}
    public float Charge {get;private set;}
    public int ChargeLevel {get;private set;}
    public float ChargeShown {get;private set;}
    public bool Morphed {get;private set;}
    // Progress the current strike was entered at, and how long its entry blend lasts, in progress units.
    public float EnterFrom {get;private set;}
    public float EnterSpan=>Morphed?turnSeconds/Mathf.Max(.05f,duration):0;
    float turnSeconds;
    public bool ExtraWhole=>reaction!=null && reaction.Contains("Dodge");
    public bool Invulnerable
    {
        get
        {
            var window=CombatTuning.Live.dodgeInvulnerable;
            float age=Time.time-dodgeStart;
            return Phase==CombatPhase.Dodge && age>=window.x && age<=window.y;
        }
    }
    float dodgeStart=float.NegativeInfinity,dodgeLength,dodgeDone,nextDodge,evasiveUntil,queuedAt;
    public float DodgeAge=>Time.time-dodgeStart;
    Vector3 dodgeHeading;
    bool queued,holding,mayCharge,rewarded;
    int morphsUsed;

    public bool GroundedNow=>Grounded;
    bool Grounded=>!Airborne && !BodyLow && !BodySliding;
    // Cancellation windows. A flag says a strike may be left this way; the window says when.
    bool Open(Interrupt flag)
    {
        if(Attack==null || !Allows(flag))return false;
        switch(flag)
        {
            case Interrupt.Feint:return Progress<Attack.Commit;
            case Interrupt.Morph:
                float through=Progress/Attack.Commit;
                return Progress<Attack.Commit && through>=Attack.morphWindow.x && through<=Attack.morphWindow.y;
            case Interrupt.Dodge:
            case Interrupt.Block:return Progress<Attack.Commit || Progress>=Attack.chain.x;
            default:return true;
        }
    }
    public bool CanDodge=>isActiveAndEnabled && player.enabled && !health.IsDead && !MenuOpen && !player.UsingDoor && !Broken &&
        Time.time>=nextDodge && Grounded && Stamina>=CombatTuning.Live.dodgeCost &&
        (Attack==null?Phase==CombatPhase.Idle || Phase==CombatPhase.Ready || Phase==CombatPhase.Blocking || Phase==CombatPhase.Feint:
            Open(Interrupt.Dodge));
    AttackDirection Line=>Mathf.Abs(DodgeLine.x)>Mathf.Abs(DodgeLine.y)?
        (DodgeLine.x<0?AttackDirection.Left:AttackDirection.Right):DodgeLine.y<0?AttackDirection.Low:AttackDirection.Thrust;
    public string Family=>Weapon?"Sword":"Box";
    void StartStep(Vector2 stick)
    {
        var rules=CombatTuning.Live;
        // No direction held: give ground.
        stick=stick.sqrMagnitude<.04f?Vector2.down:stick.normalized;
        DodgeLine=stick;
        dodgeStart=Time.time;
        dodgeHeading=transform.TransformDirection(new Vector3(stick.x,0,stick.y));
        dodgeLength=Mathf.Lerp(rules.dodgeDistance,rules.dodgeBack,Mathf.Clamp01(-stick.y));
        dodgeDone=0;
        nextDodge=Time.time+rules.dodgeSeconds+rules.dodgeRecovery+rules.dodgeCooldown;
    }
    public bool Dodge(Vector2 stick)
    {
        if(DungeonParty.Guest || !CanDodge)return false;
        var rules=CombatTuning.Live;
        if(!float.IsFinite(stick.x+stick.y) || !Spend(rules.dodgeCost))return false;
        // Guard stays requested while the button is held, and resumes without a fresh perfect window.
        parryStart=float.NegativeInfinity;
        blocking=false;
        StartStep(stick);
        string side=Line switch{AttackDirection.Left=>"L",AttackDirection.Right=>"R",AttackDirection.Low=>"B",_=>"F"};
        Timed(CombatPhase.Dodge,rules.dodgeSeconds+rules.dodgeRecovery,Family+"Dodge"+side);
        evasiveUntil=Time.time+rules.dodgeSeconds+rules.dodgeRecovery+rules.evasiveWindow;
        CounterUntil=0;
        queued=rewarded=false;
        Dodges++;
        AudioCuePlayer.Play("Dodge",transform.position+Vector3.up*.6f,Bus.Combat,.3f,false,90);
        FxBody.Dodge(this,dodgeHeading);
        return true;
    }
    // A guest moves at once and lets the host decide whether the step counted.
    public bool PredictDodge(Vector2 stick)
    {
        if(!DungeonParty.Guest || !CanDodge || Time.time<dodgeStart+.2f)return false;
        StartStep(stick);
        return true;
    }
    bool Stepping=>Time.time-dodgeStart<CombatTuning.Live.dodgeSeconds &&
        (Phase==CombatPhase.Dodge || DungeonParty.Guest && !pawn);
    // How far a guest's own body may run ahead of the host's copy before it is pulled back. A predicted step
    // starts before the host has heard of it, so for its length and a moment after the allowance covers the step.
    // A step the host refuses is still corrected once that moment has passed.
    public float Slack=>DungeonParty.Guest && Time.time-dodgeStart<CombatTuning.Live.dodgeSeconds+.4f?1.2f+dodgeLength:1.2f;
    // Peak speed of the step, for the host's check of a guest's reported movement.
    public float DodgeSpeed=>Phase==CombatPhase.Dodge && Time.time-dodgeStart<CombatTuning.Live.dodgeSeconds+.1f?
        2*dodgeLength/CombatTuning.Live.dodgeSeconds:0;
    float DodgeMovement=>Time.time-dodgeStart<CombatTuning.Live.dodgeSeconds?0:.5f;
    public bool Rooted=>Phase==CombatPhase.Dodge || Phase==CombatPhase.Charging;
    // Displacement goes through the character controller: walls, doors and bodies stop it.
    Vector3 DodgeStep()
    {
        if(pawn || !Stepping)return Vector3.zero;
        float t=Mathf.Clamp01((Time.time-dodgeStart)/CombatTuning.Live.dodgeSeconds);
        float goal=dodgeLength*(1-(1-t)*(1-t));
        float step=goal-dodgeDone;
        dodgeDone=goal;
        return dodgeHeading*step;
    }
    // Called for every hit that actually reached this body. True: the step carried it clear.
    public bool Evade(CombatImpact hit)=>Evade(hit.strike!=null && hit.source,hit.point);
    public bool Evade(bool strike,Vector3 point)
    {
        if(DungeonParty.Guest || !Invulnerable)return false;
        Evaded++;
        var rules=CombatTuning.Live;
        // The reward needs a real strike that connected inside the window, once per step.
        if(strike && !rewarded && Time.time-dodgeStart<=rules.perfectDodge)
        {
            rewarded=true;
            PerfectDodges++;
            CounterUntil=dodgeStart+rules.dodgeSeconds+rules.dodgeRecovery+rules.counterWindow;
            Signal("Perfect dodge");
            AudioCuePlayer.Play("Evade",transform.position+Vector3.up,Bus.Combat,.5f,false,40);
            if(!FxBody.Slipped(this))HuntCue.Burst(point,new Color(.78f,.93f,1),4,-dodgeHeading);
        }
        return true;
    }
    internal void Notice(string text)=>Signal(text);
    public bool Feint()
    {
        if(DungeonParty.Guest || !isActiveAndEnabled || !Open(Interrupt.Feint))return false;
        var rules=CombatTuning.Live;
        if(!Spend(rules.feintCost)){Signal("Exhausted");return false;}
        // The swing is over before the recovery starts; there is nothing left that could connect.
        Timed(CombatPhase.Feint,rules.feintRecovery,Family+"Feint");
        queued=holding=false;
        Feints++;FxArms.Feint(this);
        AudioCuePlayer.Play("Feint",transform.position+Vector3.up,Bus.Combat,.26f,false,96);
        return true;
    }
    // A press on another line before the commitment point turns the strike instead of queueing the next one.
    bool Morph()
    {
        var rules=CombatTuning.Live;
        var line=directed || pawn?requested:ReadDirection();
        if(DungeonParty.Guest || morphsUsed>=rules.morphs || !Open(Interrupt.Morph) || Attack.morphs==null ||
            line==AttackDirection.None || line==Attack.direction)return false;
        var to=Style.Resolve(AttackContext.Standing,false,line);
        if(to==null || Array.IndexOf(Attack.morphs,to.id)<0)return false;
        float cost=(Attack.morphCost>0?Attack.morphCost:rules.morphCost)+Mathf.Max(0,to.stamina-Attack.stamina);
        if(!Spend(cost)){Signal("Exhausted");return false;}
        directed=false;
        float entry=Mathf.Clamp01(Attack.morphEntry)*to.Commit;
        turnSeconds=Attack.morphBlend>0?Attack.morphBlend:rules.morphBlend;
        morphsUsed++;Morphs++;
        // Same press, same combination; only the strike and its clock change.
        Contact?.Reset();
        Attack=to;
        Direction=to.direction;
        Context=to.context;
        if(ComboIndex<0)ComboIndex=0;
        Sequence++;
        Progress=EnterFrom=entry;
        Morphed=true;
        Buffered=heavyQueued=released=false;
        momentumLive=mayCharge=false;
        Charge=0;ChargeLevel=0;
        DeepClip="Deep_"+to.clip;
        AimClip=(Pitch>0?"Down_":"High_")+to.clip;
        duration=to.duration/Mathf.Clamp(Weapon?Weapon.speed:1,.2f,3);
        Phase=CombatPhase.Startup;
        readyUntil=Time.time+duration+2.4f;
        AudioCuePlayer.Play("Feint",transform.position+Vector3.up,Bus.Combat,.18f,false,110);
        Started?.Invoke(Attack);
        return true;
    }
    Vector2 ChargeScale=>ChargeLevel>=2?CombatTuning.Live.full:ChargeLevel==1?CombatTuning.Live.partial:Vector2.one;
    // True while the strike is being held and the clock must not advance.
    bool Gather(float next)
    {
        var rules=CombatTuning.Live;
        if(mayCharge && Phase!=CombatPhase.Charging && next>=Attack.ChargePoint)
        {
            mayCharge=false;
            if(!holding)return false;
            Progress=Attack.ChargePoint;
            Phase=CombatPhase.Charging;
            Charge=0;ChargeLevel=0;
        }
        if(Phase!=CombatPhase.Charging)return false;
        // The grip's charge rate (GripProfile.charge, section 9): a grip built for charged blows gathers faster.
        Charge+=Time.deltaTime*Mathf.Clamp(Held.charge,.25f,4);
        int level=Charge>=rules.chargeFull?2:Charge>=rules.chargePartial?1:0;
        FxArms.Gather(this);
        if(level>ChargeLevel)
        {
            ChargeLevel=level;FxArms.Charged(this,level);
            AudioCuePlayer.Play(level==2?"Primed":"Gather",transform.position+Vector3.up,Bus.Combat,level==2?.42f:.3f,false,70);
        }
        readyUntil=Time.time+duration+2.4f;
        // Let go, held to the limit, or out of breath: the strike goes at whatever it has gathered.
        bool spent=!Spend(rules.chargeDrain*Time.deltaTime);
        if(holding && !spent && Charge<rules.chargeLimit)return true;
        Phase=CombatPhase.Startup;
        return false;
    }
    void Queue()
    {
        queued=true;
        queuedAt=Time.time;
    }
    // Returns true when the queued press became a strike.
    bool StepClock()
    {
        var rules=CombatTuning.Live;
        if(Phase==CombatPhase.Dodge)
        {
            float total=rules.dodgeSeconds+rules.dodgeRecovery;
            if(queued && Time.time-dodgeStart>=rules.evasiveFrom*total)
            {
                queued=false;
                var saved=reaction;
                if(Begin(0,true))return true;
                reaction=saved;
            }
        }
        remaining-=Time.deltaTime;
        if(remaining>0)return false;
        bool stepped=Phase==CombatPhase.Dodge;
        reaction=null;
        Phase=CombatPhase.Ready;
        if(stepped)blocking=guardInput;
        else if(queued)
        {
            // A press made during the recovery counts from when it was made.
            queued=false;
            pressed=true;
            heldSince=queuedAt;
            if(!holding){pressed=false;Request(false);return Attack!=null;}
        }
        return false;
    }
    void DrawCharge()
    {
        if(Phase!=CombatPhase.Charging && ChargeLevel==0 || Attack==null)return;
        var rules=CombatTuning.Live;
        float x=Screen.width*.5f,y=Screen.height*.5f+46;
        var saved=GUI.color;
        GUI.color=new Color(.09f,.075f,.06f,.8f);
        GUI.DrawTexture(new Rect(x-31,y,62,7),Texture2D.whiteTexture);
        GUI.color=new Color(1,.93f,.78f,.95f);
        GUI.DrawTexture(new Rect(x-29,y+2,58*Mathf.Clamp01(Charge/rules.chargeFull),3),Texture2D.whiteTexture);
        // One block for a partial charge, two for a full one: count, not colour.
        for(int i=0;i<ChargeLevel;i++)GUI.DrawTexture(new Rect(x-9+i*11,y+10,7,7),Texture2D.whiteTexture);
        GUI.color=saved;
    }
}
