using System;
using UnityEngine;

// Per-player combat clock. Presentation reads this state, never spends or grants items.
[DefaultExecutionOrder(-120)]
public sealed partial class CombatController : MonoBehaviour
{
    public CombatPhase Phase { get; private set; }
    public AttackDefinition Attack { get; private set; }
    public int ComboIndex { get; private set; }
    public float Progress { get; private set; }
    public bool Buffered { get; private set; }
    public float Pitch {get;private set;}
    public float Elevation=>Mathf.InverseLerp(3,38,Mathf.Abs(Pitch));
    public string DeepClip {get;private set;}
    public string AimClip {get;private set;}
    public bool DebugView { get; private set; }
    public float Blend { get; private set; }
    public bool Guarding => Phase==CombatPhase.Blocking;
    // When a raised guard last took a blow (the Sovereign answers a guard differently from a miss).
    public float BlockedAt {get;private set;}=-1;
    public bool Ready => Phase!=CombatPhase.Idle && Phase!=CombatPhase.Disabled;
    public bool CanChangeGear => !InSlide && (CanInteract || Attack!=null && Allows(Interrupt.Equipment));
    StarterAssets.FirstPersonController motor;
    bool InSlide=>motor && (motor.Sliding || motor.SlideBlend>.01f);
    public bool CanLower=>(CanInteract || HoldLow) && !MenuOpen && !player.UsingDoor;
    public bool CanInteract => !pressed && Attack==null && (Phase==CombatPhase.Idle || Phase==CombatPhase.Ready);
    public float Movement => Hauling.Gait(this)*BraceMove*(Phase==CombatPhase.Charging?Mathf.Min(Attack.movement,CombatTuning.Live.chargeMovement):
        Attack!=null?Attack.movement:Guarding?.52f:Phase==CombatPhase.Stagger?.15f:Phase==CombatPhase.Landing?.4f:Phase==CombatPhase.Recoil?.3f:
        Phase==CombatPhase.Dodge?DodgeMovement:Phase==CombatPhase.Feint?.6f:1);
    public float Rotation => Attack?.rotation??1;
    public CombatMoveset Style { get; private set; }
    public ItemDefinition Weapon { get; private set; }
    public event Action<AttackDefinition> Started;
    public event Action<Health,int> Hit;
    public MeleeContact Contact { get; private set; }
    CombatMoveset boxing;
    Inventory bag;
    PlayerAttack player;
    Health health;
    float readyUntil, heldSince, duration, remaining, span;
    bool pressed, heavyQueued, blocking;
    // Balance (play safe): a heavy blow that reached nobody leaves an opening creatures take (MonsterBrain.Punish).
    bool landedThisSwing;
    public bool OpenAfterWhiff=>Attack!=null && ComboIndex<0 && !landedThisSwing && Phase==CombatPhase.Recovery;
    Vector3 impulse;
    string reaction;
    public string ExtraPose => reaction;
    public float ExtraTime => DungeonParty.Guest?replicaTime:Phase==CombatPhase.Parry?ParryTime:span>0?1-remaining/span:0;
    float parryStart=float.NegativeInfinity,nextParry,parryContact;
    bool released;
    public float RiposteUntil {get; private set;}
    public GuardSector Sector {get; internal set;}
    bool guardInput;
    float resultUntil,edgeUntil;
    string result;
    Vector3 direction;
    void Signal(string text){if(text=="Exhausted")FxBody.Winded(this);result=text;resultUntil=Time.time+.57f;}
    // The last short message the fight showed the player, such as "Blocked" or "Posture broken".
    public string LastSignal=>result??"";
    void Surface(Collider other,Vector3 point)
    {
        // A crate, barrel or pot that takes the blow breaks apart instead of ringing like a wall.
        if(Breakable.Strike(other,point,transform.forward,ComboIndex<0)){Stop(CombatTuning.Live.stopLight*.6f);return;}
        var material=SurfaceSound.Of(other);
        AudioCuePlayer.Play(material,point,Bus.Combat,.41f);
        // Steel on stone throws grit and leaves its bite in the wall; on timber, splinters; on iron, sparks.
        if(!FxArms.Surface(material,point,-transform.forward,ComboIndex<0?1.25f:1))
            HuntCue.Burst(point,material=="Metal"?Color.yellow:material=="Wood"?new Color(.83f,.55f,.28f):Color.gray,5,-transform.forward);
        else if(Weapon && material=="Stone" && other.Raycast(new Ray(point-transform.forward*.5f,transform.forward),out var face,1.2f))
            FxMarks.On(other,face.point,face.normal,FxMarks.Kind.Gouge,ComboIndex<0?.62f:.42f,30,new Color(1,.5f,.2f)*1.2f);
        // Only a heavy blow into stone or timber costs the edge anything; a missed swing costs nothing.
        if(ComboIndex<0)WearWeapon(CombatTuning.Live.wearTerrain);
    }
    public int Confirmed {get;private set;}
    public int Deflections {get;private set;}
    // The hold the last landed strike asked for, in seconds.
    public float LastStop {get;private set;}
    public int Misses {get;private set;}
    float Elapsed=>Time.time-parryStart;
    public float GuardAge=>Elapsed;
    public bool Deflecting=>Guarding && Elapsed>=0 && Elapsed<Style.parryWindow*Held.parry;
    float ParryTime=>Mathf.Lerp(.42f,1,(Time.time-parryContact)/Mathf.Max(.01f,Style.successRecovery));
    public GuardSector ReadGuard()
    {
        if(GameKeys.Held(Style.guardLeft))return GuardSector.Left;
        if(GameKeys.Held(Style.guardRight))return GuardSector.Right;
        if(GameKeys.Held(Style.guardUp))return GuardSector.High;
        if(GameKeys.Held(Style.guardDown))return GuardSector.Low;
        return GuardSector.Front;
    }
    // A shield on the off arm (2026-12-21: any shield, the Wooden Shield and the buckler included; before, only those with a
    // block bonus of shieldFrom or more counted, which left the starting Wooden Shield guarding with the sword).
    public static bool IsShield(ItemDefinition d)=>d && d.category==ItemKind.Armor && d.slot==GearSlot.OffHand && d.blockBonus>0 && d.light==LightKind.None && Grips.Conduit(d)==ConduitKind.None;
    public bool Shielded
    {
        get
        {
            var worn=bag?bag.Gear(GearSlot.OffHand):null;
            return worn!=null && !worn.sheathed && worn.definition && worn.definition.category==ItemKind.Armor && (worn.definition.blockBonus>=CombatTuning.Live.shieldFrom || IsShield(worn.definition)) && !bag.Broken(GearSlot.OffHand);
        }
    }
    // Degrees in front that a raised guard covers: the weapon's own arc, wider behind a shield.
    public float GuardArc=>Mathf.Min(180,Style.guardArc+(Shielded?CombatTuning.Live.shieldArc:0));
    bool Matches(Vector3 incoming,bool perfect)
    {
        if(Sector==GuardSector.Front)return true;
        var v=transform.InverseTransformDirection(-incoming);
        var plane=new Vector2(v.x,v.y);
        if(plane.sqrMagnitude<.0025f)return true;
        var expected=Sector switch{GuardSector.Left=>Vector2.left,GuardSector.Right=>Vector2.right,
            GuardSector.High=>Vector2.up,_=>Vector2.down};
        // A shield covers more than the line it is held on: the lean it forgives is wider.
        return Vector2.Dot(plane.normalized,expected)>=(perfect?.18f:.50f)-(Shielded?CombatTuning.Live.shieldLean:0);
    }
    public bool Deflect(CombatImpact hit)
    {
        if(!Deflecting || !player.enabled || hit.strike==null || !hit.strike.Eligible(Weapon))return false;
        var dir=Vector3.ProjectOnPlane(hit.source.position-transform.position,Vector3.up);
        if(!hit.strike.blockable || Vector3.Angle(transform.forward,dir)>Style.parryArc*.5f ||
            !Matches(hit.direction,true) || !Spend(Style.perfectCost))return false;
        blocking=guardInput;
        parryStart=float.NegativeInfinity;
        Timed(CombatPhase.Parry,Style.successRecovery,Weapon?"SwordParry":"BoxParry");
        RiposteUntil=Time.time+CombatTuning.Live.riposteWindow;
        if(hit.source)FxArms.Opening(hit.source,hit.source.TryGetComponent<MonsterBrain>(out var open)?open.data.height:1.8f);
        parryContact=Time.time;
        Deflections++;
        HitReaction.Of(this).Parried(transform.InverseTransformDirection(dir));
        if(hit.source.TryGetComponent<MonsterBrain>(out var brain)){brain.Parried(hit.strike);brain.Stun(CombatTuning.Live.stopGuard);}
        else if(hit.source.TryGetComponent<KistaSovereign>(out var king))king.Parry(hit.strike);
        HuntCue.Ring(hit.point,Weapon);
        Signal("Perfect guard");
        return true;
    }
    public bool MenuOpen { get; internal set; }

    void Awake()
    {
        player=GetComponent<PlayerAttack>();
        pawn=GetComponent<NetworkTraveller>();
        motor=GetComponent<StarterAssets.FirstPersonController>();
        bag=GetComponent<Inventory>();
        health=GetComponent<Health>();
        if(!GetComponent<WornGear>())gameObject.AddComponent<WornGear>();
        if(!GetComponent<HandGrip>())gameObject.AddComponent<HandGrip>();
        boxing=Resources.Load<CombatMoveset>("Loadout/Boxing");
        if(!boxing || !boxing.Valid || !bag || !health)
        {
            Debug.LogError("Missing combat data, health or inventory",this);
            enabled=false;
            return;
        }
        var visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(!visual || !visual.TryGetComponent<Animator>(out var a) || !a.isHuman)
        {
            Debug.LogError("Combat requires the owned humanoid visual.",this);
            enabled=false;
            return;
        }
        Contact=new MeleeContact(a,transform);
        Contact.Ground+=Surface;
        bag.Changed+=RefreshGear;
        health.Died+=DisableCombat;
        health.Revived+=Revive;
        health.DamageTaken+=OnHurt;
        RefreshGear();
        if(health.IsDead)DisableCombat();
    }
    void OnDestroy()
    {
        if(bag)bag.Changed-=RefreshGear;
        if(health){health.Died-=DisableCombat;health.Revived-=Revive;health.DamageTaken-=OnHurt;}
    }
    // The final numbers for what is in hand and how it is held (EquipmentStats). Read by every blow, guard and parry.
    public HeldStats Held {get;private set;}=HeldStats.Bare;
    public bool HeldTwoHanded=>Held.twoHanded;
    bool hauled,lone;
    void RefreshGear()
    {
        NoteHands();
        var equipped=bag.Gear(GearSlot.MainHand);
        var other=bag.Gear(GearSlot.OffHand);
        // Sections 7-8: an off-hand item held in both hands is swung from the weapon hand; the main weapon it displaced
        // is stowed, like an off-hand item a two-handed main grip puts away. Stowed gear is carried, never held.
        bool offTwo=other!=null && other.twoHands && !other.sheathed && other.definition && other.definition.category==ItemKind.Weapon;
        if(offTwo)Contact.Attach(other.definition,false);
        else Contact.Attach(equipped?.definition, equipped?.sheathed==true);
        Contact.AttachOff(!offTwo && other!=null && !other.sheathed && other.definition && other.definition.equippedModel?other.definition:null);
        Contact.Stow(offTwo?equipped?.definition:other!=null && other.sheathed?other.definition:null);
        WeaponArts.Gear(this,bag.ActiveWeapon);
        var weapon=bag.ActiveWeapon;
        var entry=bag.ActiveEntry;
        bool two=weapon && (Grips.MustTwoHand(weapon) || entry!=null && entry.twoHands && Grips.TwoHandOk(weapon));
        var shield=weapon?null:BraceOf(bag);
        // A hauled load (Hauling) holds the arms in the carry: its own stance, no blows.
        bool hauling=Hauling.Busy(this);
        // Fists, bare or with a weapon worn on them: both strike while the left hand is free, only the right one while it holds something.
        bool taken=Contact.OffModel && (!weapon || weapon.equippedLeft);
        bool same=Style && weapon==Weapon && two==Held.twoHanded && Held.item==weapon && shield==BracedShield && hauling==hauled;
        if(same && taken==lone)return;
        hauled=hauling;lone=taken;
        var prior=Style;
        Weapon=weapon;
        Held=EquipmentStats.For(weapon,two);
        var braceSet=BraceStyle(shield);
        Style=hauling && Grips.Moves("MovesHaul") is CombatMoveset carry?carry:weapon?(Held.moveset?Held.moveset:weapon.moveset):braceSet?braceSet:boxing;
        if(!hauling && (!weapon || weapon.equippedLeft) && (taken?Style.one:Style.both) is CombatMoveset fists && fists)Style=fists;
        // Something taken in the other hand is no change of weapon.
        if(same && Attack==null)return;
        if(prior && !health.IsDead)Timed(CombatPhase.Switching,.31f,weapon?Style.draw:prior.draw);
    }
    void ClearStrike()
    {
        momentumLive=false;
        entrySpeed=0;
        released=false;
        Attack=null;
        ReleaseVictim();
        Buffered=heavyQueued=pressed=false;
        mayCharge=Morphed=false;
        Charge=0;ChargeLevel=0;EnterFrom=0;
        Progress=0;
        Contact?.Reset();
    }
    void DisableCombat()
    {
        RiposteUntil=0;
        if(Victim!=null)ending=ExecutionEnd.Died;
        parryStart=float.NegativeInfinity;
        ClearStrike();
        Phase=CombatPhase.Disabled;
        blocking=false;
        impulse=Vector3.zero;
        reaction=null;
        Blend=0;
    }
    void Revive(){Phase=CombatPhase.Idle;readyUntil=remaining=0;ResetReserves();}
    bool Allows(Interrupt flag)=>(Attack.interrupt & flag)!=0;
    void Timed(CombatPhase phase,float seconds,string clip)
    {
        ClearStrike();
        Phase=phase;
        remaining=span=seconds;
        reaction=clip;
        readyUntil=Time.time+2.6f;
    }
    void OnHurt(int amount)
    {
        if(health.CurrentHealth<=0 || Guarding || Phase==CombatPhase.Stagger || ExecutionImmune)return;
        // Section 26: status ticks and repeated chip damage do not flinch; protected execution frames do not react.
        if(!HitReaction.Of(this).Flinch(amount,Phase==CombatPhase.Charging))return;
        // A held heavy is always broken by a hit that lands.
        if(Attack==null || Allows(Interrupt.Damage) || Phase==CombatPhase.Charging)Timed(CombatPhase.Hit,.32f,"Flinch");
    }
    public int ResolveIncoming(int amount,Vector3 source,float stagger,float push,bool blockable=true,Vector3 incoming=default)
    {
        amount=ThiefArts.Graze(this,amount);
        var dir=Vector3.ProjectOnPlane(source-transform.position,Vector3.up).normalized;
        bool blocked=blockable && (Guarding || ShieldCovers) && Vector3.Dot(dir,transform.forward)>=Mathf.Cos(GuardArc*.5f*Mathf.Deg2Rad);
        if(Guarding)parryStart=float.NegativeInfinity;
        if(blocked && (!Matches(incoming,false) || StrainGuard(amount,stagger)))blocked=false;
        float reduction=blocked?Mathf.Clamp(Style.mitigation*Held.guard+bag.BlockBonus*BraceGuard,0,.9f):0;
        direction=transform.InverseTransformDirection(dir);
        edgeUntil=Time.time+.29f;
        if(blocked)
        {
            Signal("Blocked");BlockedAt=Time.time;
            AudioCuePlayer.Play("Block",transform.position,Bus.Combat,.59f,false,22);
            if(!FxArms.Block(this,dir))HuntCue.Burst(transform.position+Vector3.up+dir*.44f,Color.white,6);
        }
        else if(Guarding)
        {
            Guard(false);
            Signal("Guard broken");
            AudioCuePlayer.Play("Break",transform.position,Bus.Combat);
            FxArms.Broken(this,dir);
        }
        if(push>0)impulse-=dir*push*(1-reduction);
        if(blocked)readyUntil=Time.time+2;
        int taken=Mathf.Max(1,Mathf.RoundToInt(amount*(1-reduction)*(1-Mathf.Clamp(bag.Defense,0,.8f))));
        // Section 26: the stagger is judged from what resolved (taken, guard, health left, hyperarmor, chain, protection).
        var verdict=HitReaction.Of(this).Judge(taken,stagger,blocked,direction);
        if(verdict.stagger && Phase!=CombatPhase.Stagger)Timed(CombatPhase.Stagger,verdict.seconds,"Stagger");
        // The shield takes the blow when one is worn; otherwise the weapon does.
        if(blocked && Shielded)bag.Wear(GearSlot.OffHand,amount*CombatTuning.Live.wearGuard);
        else if(blocked && Weapon)bag.Wear(GearSlot.MainHand,amount*CombatTuning.Live.wearGuard);
        else if(!blocked)bag.WearArmor(taken*CombatTuning.Live.wearArmor);
        return Warded(taken);
    }
    public bool TryOpenMenu()
    {
        if(Attack!=null && Allows(Interrupt.Inventory))Timed(CombatPhase.Ready,.01f,null);
        if(!CanInteract || InSlide)return false;
        pressed=blocking=holding=queued=false;
        return true;
    }
    public void SetGuardInput(bool down,GuardSector sector=GuardSector.Front)
    {
        if(guardInput==down)return;
        if(down && Hauling.Busy(this))return;
        guardInput=down;
        Guard(down,sector);
    }
    public bool Guard(bool value,GuardSector sector=GuardSector.Front)
    {
        if(DungeonParty.Guest)return false;
        // A bow never guards: its guard key aims instead (PlayerAttack, WeaponArts.SetAim).
        if(value && CannotGuard)return false;
        bool held=Guarding;
        bool withdrawn=Phase==CombatPhase.Feint;
        if(value && !held && !CanInteract && !withdrawn && !Open(Interrupt.Block))return false;
        bool rising=value && !blocking;
        blocking=value && isActiveAndEnabled && player.enabled && !health.IsDead && !MenuOpen &&
            !player.UsingDoor && !(motor && motor.LowLocked) && !Broken;
        // Leaving a wind-up for the guard is a feint and costs what a feint costs. Late recovery is free.
        if(blocking && Open(Interrupt.Block) && (Progress>=Attack.Commit || Spend(CombatTuning.Live.feintCost)))
            Timed(CombatPhase.Ready,0,null);
        if(blocking && (CanInteract || withdrawn))
        {
            if(withdrawn){reaction=null;queued=false;}
            Phase=CombatPhase.Blocking;readyUntil=Time.time+2;
            Sector=sector;
            parryStart=float.NegativeInfinity;
            if(rising && Style.allowParry && Time.time>=nextParry)
            {
                parryStart=Time.time;
                nextParry=Time.time+Mathf.Max(Style.parryInterval,Style.parryWindow+.1f);
            }
        }
        if(!blocking && Guarding)
        {
            parryStart=float.NegativeInfinity;
            Phase=CombatPhase.Ready;
        }
        if(held!=Guarding)AudioCuePlayer.Play(Guarding?"Brace":"Release",transform.position,Bus.Combat,.23f);
        return !held && Guarding;
    }
    public void Press()
    {
        if(MenuOpen || !player.enabled)return;
        if(PressExecute())return;
        if(WeaponArts.Draw(this,true))return;
        holding=true;
        if(Phase==CombatPhase.Dodge || Phase==CombatPhase.Feint || Phase==CombatPhase.Parry){Queue();return;}
        if(Attack!=null){if(!Morph())Request(false);return;}
        if(!CanInteract)return;
        pressed=true;
        heldSince=Time.time;
        readyUntil=Time.time+3;
        Phase=CombatPhase.Ready;
    }
    public void Release()
    {
        holding=false;
        if(WeaponArts.Draw(this,false))return;
        if(!pressed)return;
        pressed=false;
        Request(Time.time-heldSince>=CombatTuning.Live.heavyHold);
    }
    public bool Request(bool heavy)
    {
        if(MenuOpen || !isActiveAndEnabled || !player.enabled || health.IsDead)return false;
        // Both arms round a hauled load (Handling): nothing is operated until it is set down.
        if(Hauling.Busy(this))return false;
        // The direction is whatever is held when the press is accepted, not when the button went down.
        var direction=directed || pawn?requested:ReadDirection();
        directed=false;
        if(Attack!=null)
        {
            // Low, sliding and airborne strikes recover into their own stance, not into a standing combination.
            if(Buffered || Progress<Attack.buffer.x || Progress>Attack.buffer.y || Attack.fullBody ||
               ComboIndex<0 || ComboIndex+1>=Style.combo.Length)return false;
            Buffered=true;
            heavyQueued=heavy;
            queuedDirection=direction;
            return true;
        }
        if(!CanInteract)return false;
        return Begin(heavy?-1:0,true,direction);
    }
    public bool Rushing=>momentumLive && Attack!=null && Attack.context==AttackContext.Sprint;
    AttackDirection queuedDirection;
    float entrySpeed,lastMotion=float.NegativeInfinity,sprintTime;
    Vector3 planarVelocity,measuredAt;
    public void MeasureMotion(Vector3 velocity,bool sprint,bool grounded,float dt)
    {
        if(DungeonParty.Guest || dt<=0)return;
        var flat=Vector3.ProjectOnPlane(velocity,Vector3.up);
        float maxDistance=6.5f*dt+.15f;
        if(Time.time-lastMotion>.18f || (transform.position-measuredAt).sqrMagnitude>maxDistance*maxDistance)
            sprintTime=0;
        lastMotion=Time.time;
        measuredAt=transform.position;
        TrackAir(velocity,grounded,dt);
        TrackFooting(grounded,dt);
        StepNoise(flat,sprint,grounded,dt);
        float cap=BodySliding?7.3f:6.5f;
        planarVelocity=grounded && flat.sqrMagnitude<=cap*cap?flat:Vector3.zero;
        sprintTime=sprint && CanSprint && Vector3.Dot(planarVelocity,transform.forward)>3.2f
            ?sprintTime+Mathf.Min(.06f,dt):0;
    }
    float SpeedAlong(Vector3 axis)=>Time.time-lastMotion>.16f || (transform.position-measuredAt).sqrMagnitude>.04f?
        0:Mathf.Max(0,Vector3.Dot(planarVelocity,axis));
    // Contact speed can only be lower than the speed the strike was accepted at, except in a fall.
    public float Momentum=>!momentumLive || Attack==null?0:
        Attack.Momentum(Attack.axis==MomentumAxis.Descent?fallSpeed:Mathf.Min(entrySpeed,LiveSpeed));
    public float PostureScale=>Attack==null?1:(Attack.postureScale>0?Attack.postureScale:1)*Held.posture*ChargePressure*ChargeScale.y*
        (1+Momentum*Mathf.Clamp(Attack.postureMomentum,0,CombatTuning.Live.Limit(Attack).y))*GearEffects.Posture(this);
    public int Sequence {get;private set;}
    float replicaTime,replicaLimit;
    internal void Replica(CombatPhase phase,bool attack,bool rush,int combo,float progress,float pitch,float blend,string pose,float time,int sequence,string move=null,float charge=0)
    {
        if(!Style)return;
        ChargeShown=charge;
        ComboIndex=combo;Phase=phase;Pitch=pitch;Blend=blend;reaction=pose;replicaTime=time;
        momentumLive=attack && rush;
        // Peers name the strike. Older hosts only say whether it was a rush.
        var named=attack?Style.Find(move):null;
        Attack=named??(!attack?null:rush?(combo<0?Style.rushHeavy:Style.rushLight):combo<0?Style.heavy:Style.combo[Mathf.Clamp(combo,0,Style.combo.Length-1)]);
        Direction=Attack?.direction??AttackDirection.None;
        Context=Attack?.context??AttackContext.Standing;
        // Extrapolate at most one snapshot interval; never run hit logic here.
        float horizon=attack?.055f*Held.speed/Attack.duration:0;
        replicaLimit=Mathf.Min(1,progress+horizon);
        Progress=attack && sequence==Sequence?Mathf.Clamp(Progress,progress,replicaLimit):progress;
        Sequence=sequence;
        DeepClip=attack?"Deep_"+Attack.clip:null;
        AimClip=attack?(pitch>0?"Down_":"High_")+Attack.clip:null;
    }
    // The off hand holds an item while the body fights bare-handed.
    public bool OffHandBusy=>!Weapon && Contact!=null && Contact.OffModel;
    // The bare-handed blows thrown by the off (left) hand.
    static bool OffHandBlow(AttackDefinition a)=>a!=null && (a.clip=="Jab" || a.clip=="Hook");
    bool Begin(int index,bool opener=false,AttackDirection direction=AttackDirection.None)
    {
        bool heavy=index<0;
        var context=AttackContext.Standing;
        // Openers read the body. A buffered continuation may only change its line of attack.
        var strike=opener?Select(heavy,direction,out context):
            direction!=AttackDirection.None?Style.Resolve(AttackContext.Standing,heavy,direction):null;
        if(strike==null && opener && (BodySliding || BodyLow || Airborne))return false;
        if(strike!=null && opener)index=strike.heavy?-1:0;
        // Bare-handed with something carried in the off hand (a staff, a torch, a catalyst): the free main hand does
        // the striking. The combination opens with its first main-hand blow and passes over the off hand's.
        if(strike==null && !heavy && OffHandBusy)
        {
            while(index<Style.combo.Length && OffHandBlow(Style.combo[index]))index++;
            if(index>=Style.combo.Length)
            {
                if(!opener)return false;
                index=0;
            }
        }
        strike??=heavy?Style.heavy:Style.combo[index];
        float speed=opener && strike.minSpeed>0?EntrySpeed(strike):0;
        bool carried=opener && strike.minSpeed>0 && (strike.axis==MomentumAxis.Descent || strike.Momentum(speed)>0);
        // The weapon in hand makes each strike cheaper or dearer (ItemDefinition.stamina).
        if(!Spend(strike.stamina*Held.stamina)){Signal("Exhausted");return false;}
        ClearStrike();
        ComboIndex=index;Sequence++;
        if(opener)morphsUsed=0;
        Morphed=false;EnterFrom=0;
        Charge=0;ChargeLevel=0;
        // Only a still-held heavy with no momentum behind it gathers a charge: the two bonuses never stack.
        mayCharge=opener && strike.charge && holding && !carried;
        if(strike.context==AttackContext.PerfectDodge || strike.context==AttackContext.Evasive)CounterUntil=evasiveUntil=0;
        if(strike.context==AttackContext.Riposte){RiposteUntil=0;Ripostes++;}
        stopUntil=0;
        Attack=strike;
        Context=strike.context;
        Direction=strike.direction;
        if(strike.context==AttackContext.Air)airStrikes++;
        owed=strike.context==AttackContext.Air;
        owedHeavy=strike.heavy;landedThisSwing=false;
        touched=false;
        momentumLive=carried;
        entrySpeed=speed;
        var view=player.playerCamera;
        Pitch=view?Mathf.DeltaAngle(0,view.transform.parent?view.transform.parent.localEulerAngles.x:view.transform.eulerAngles.x):0;
        if(TryGetComponent<NetworkTraveller>(out var peer))Pitch=peer.pitch;
        DeepClip="Deep_"+Attack.clip;
        AimClip=(Pitch>0?"Down_":"High_")+Attack.clip;
        duration=Attack.duration/Mathf.Clamp(Held.speed*SwingSpeed,.2f,3);
        Phase=CombatPhase.Startup;
        reaction=null;
        readyUntil=Time.time+duration+2.4f;

        Started?.Invoke(Attack);
        return true;
    }
    void Update()
    {
        if(!pawn && Debug.isDebugBuild && GameKeys.Down(KeyCode.F7))DebugView=!DebugView; // RR-003: development builds only
        if(!pawn && !DungeonParty.Guest && Attack==null)ReadDirection();
        if(DungeonParty.Guest)
        {
            if(Attack!=null)
            {
                float speed=Held.speed*SwingSpeed;
                Progress=Mathf.Min(replicaLimit,Progress+Time.deltaTime*speed/Attack.duration);
            }
            return;
        }
        if(Phase==CombatPhase.Disabled)return;
        RecoverReserves();
        if(!player.enabled){ClearStrike();Phase=CombatPhase.Idle;Blend=0;return;}
        // The button is still down after this; a strike that can be charged reads that.
        if(pressed && Time.time-heldSince>=CombatTuning.Live.heavyHold){pressed=false;Request(true);}
        if(Phase!=CombatPhase.Dodge && Phase!=CombatPhase.Feint && Phase!=CombatPhase.Parry)queued=false;
        ChargeShown=Mathf.MoveTowards(ChargeShown,Phase==CombatPhase.Charging?Mathf.Clamp01(Charge/CombatTuning.Live.chargeFull):0,Time.deltaTime*5);
        SettleLanding();
        if(Attack!=null && Gather(Progress+Time.deltaTime/duration))
        {
        }
        else if(Attack!=null)
        {
            // Sample both contact boundaries even if a slow frame straddles the window.
            // A charged strike pays for its weight in the recovery.
            // The weapon sets how quickly the recovery passes (ItemDefinition.recovery); a charged strike slows it.
            float pace=Progress>=Attack.active.y?(1+CombatTuning.Live.chargeRecovery*ChargeLevel)/Mathf.Clamp(Held.recovery,.4f,2.5f):1;
            float next=Progress+Time.deltaTime/(duration*pace);
            if(Progress<Attack.active.x)next=Mathf.Min(next,Attack.active.x);
            else if(Progress<Attack.active.y)next=Mathf.Min(next,Attack.active.y);
            if(Buffered && next>=Attack.chain.x && Progress<=Attack.chain.y)
            {
                Buffered=false;
                if(Begin(heavyQueued?-1:ComboIndex+1,false,queuedDirection))return;
            }
            if(next>=1 && !Staged)
            {
                ClearStrike();
                Phase=CombatPhase.Ready;
                SettleLanding();
            }
            else
            {
                Progress=next;
                if(Phase==CombatPhase.Startup && ComboIndex<0 && next>=Attack.active.x)FxArms.Swung(this);
                Phase=next<Attack.active.x?CombatPhase.Startup:next<=Attack.active.y?CombatPhase.Active:CombatPhase.Recovery;
            }
        }
        else if(Phase==CombatPhase.Parry)
        {
            if(AnswerParry())return;
            if(Time.time-parryContact>=Style.successRecovery)
            {
                reaction=null;
                Phase=CombatPhase.Ready;
            }
        }
        else if(Phase==CombatPhase.Dodge || Phase==CombatPhase.Feint)
        {
            if(StepClock())return;
        }
        else if(Phase==CombatPhase.Hit || Phase==CombatPhase.Stagger || Phase==CombatPhase.Switching || Phase==CombatPhase.Landing || Phase==CombatPhase.Recoil)
        {
            remaining-=Time.deltaTime;
            if(remaining<=0){reaction=null;Phase=CombatPhase.Ready;}
        }
        else
        {
            Guard(blocking,Sector);
            if(!blocking)Phase=Weapon||Time.time<readyUntil?CombatPhase.Ready:CombatPhase.Idle;
        }
        if(Victim!=null)ExecutionTick();
        Blend=Mathf.MoveTowards(Blend,Ready?1:0,Time.deltaTime*(Attack!=null?15:6));
    }
    // A landed weapon sounds like the kind of weapon it is: axes chop, mauls and clubs thud, spears and daggers
    // pierce, swords cut; a killing blow keeps its kind and has the fatal crunch beneath. Fists punch.
    public static string Wound(AttackDefinition attack,ItemDefinition weapon,bool heavy,bool dead)
    {
        string cue=attack!=null?attack.swingCue??"":"";
        string kind=!weapon?null:cue.StartsWith("Axe")?"Chop":cue.StartsWith("Maul")?"Thud":cue.StartsWith("Spear") || cue.StartsWith("Dagger")?"Pierce":null;
        if(kind!=null)return kind;
        if(dead)return "Fatal";
        return !weapon?"Punch":heavy?"Heavy":"Slash";
    }
    // The same, for the eye: an effect of the book for each kind of body.
    public static string Matter(Health body)=>body && body.TryGetComponent<KistaSovereign>(out _)?"metal":!body || !body.TryGetComponent<MonsterBrain>(out var m) || !m.data?"flesh":m.data.tribe switch
    {
        Tribe.Brute=>"stone",
        Tribe.Sentinel or Tribe.Colossus or Tribe.Knight=>"metal",
        Tribe.Crystalback=>"crystal",
        Tribe.Skeleton=>"bone",
        Tribe.Deepcrawler=>"chitin",
        Tribe.Spider or Tribe.Broodmother=>"ichor",
        Tribe.Mimic=>"wood",
        _=>"flesh"
    };
    // What runs in it, for the bodies whose blood is not red.
    public static Color Blood(Tribe tribe)=>tribe switch
    {
        Tribe.Spider or Tribe.Broodmother=>new(.46f,.74f,.12f),
        Tribe.Deepcrawler=>new(.88f,.60f,.16f),
        Tribe.Mimic=>new(.62f,.12f,.20f),
        Tribe.Hound or Tribe.Scavenger or Tribe.Burrower or Tribe.Brute or Tribe.Bat=>new(.62f,.04f,.05f),
        _=>new(.62f,.59f,.54f)
    };
    static Color MatterTint(Health body)=>body && body.TryGetComponent<MonsterBrain>(out var m) && m.data && m.data.tribe is Tribe.Spider or Tribe.Broodmother or Tribe.Deepcrawler?Blood(m.data.tribe):body && body.TryGetComponent(out m) && m.data && m.data.tribe==Tribe.Crystalback?new Color(.5f,1,.92f):new Color(.62f,.59f,.54f);
    public static (string cue,float gain)? Hide(Tribe tribe)=>tribe switch
    {
        Tribe.Brute=>("Stone",.22f),
        Tribe.Sentinel or Tribe.Colossus=>("Armor",.26f),
        Tribe.Crystalback=>("Glass",.3f),
        Tribe.Deepcrawler or Tribe.Relicback=>("Bone",.28f),
        Tribe.VigilSaint=>("Stone",.3f),
        Tribe.Mimic=>("ClashWood",.24f),
        _=>null
    };
    public Vector3 ConsumeImpulse(float dt)
    {
        var result=impulse*dt;
        impulse=Vector3.MoveTowards(impulse,Vector3.zero,dt*12);
        return result+DodgeStep()+AlignStep(dt);
    }
    public void AfterPose()
    {
        PoseCast();
        ExecutionPose();
        Contact?.Steady(Attack!=null);
        if(DungeonParty.Guest || !isActiveAndEnabled || Attack==null || health.IsDead || !player.enabled)return;
        if(!released && Progress>=Attack.active.x*.74f)
        {
            released=true;
            AudioCuePlayer.Play(string.IsNullOrEmpty(Attack.swingCue)?Attack.clip:Attack.swingCue,
                transform.position+Vector3.up,Bus.Combat,ComboIndex<0?.55f:.36f,false,84,Weapon?Weapon.sound:null);
        }
        // Weapons that meet are settled before either blow is allowed to land.
        if(Phase==CombatPhase.Active)
            for(int i=MonsterVolumes.Active.Count-1;i>=0 && Attack!=null;i--)Meet(this,MonsterVolumes.Active[i].Brain);
        if(Attack==null)return;
        Contact.Sample(Attack,Weapon,Phase==CombatPhase.Active,Apply);
        // Low props sit under most swings: anything breakable in front of the blow and within its reach breaks with it.
        if(Phase==CombatPhase.Active && Breakable.Sweep(transform,Attack.range,ComboIndex<0))Stop(CombatTuning.Live.stopLight*.6f);
    }
    void Apply(Health target,Vector3 point)
    {
        if(Attack==null || Phase!=CombatPhase.Active)return;
        // A finishing strike lands once, on its reserved body, at its impact (CombatExecution.Land); its sweep strikes nothing else.
        if(Attack.context==AttackContext.Execution)return;
        // One calculation (EquipmentStats): base x grip profile + attributes by the grip's grades + run + gear.
        float power=EquipmentStats.Strike(Held,PhysicalBonus,FinesseBonus,CharacterStats.Points(CharacterStats.Attribute.Intelligence),
            CharacterStats.Points(CharacterStats.Attribute.Faith),player.RunBonus,bag.DamageBonus).Total;
        // Order: (weapon + run + gear) x strike scale x bounded momentum, then the target's own mitigation.
        float bonus=Momentum*Mathf.Clamp(Attack.healthMomentum,0,CombatTuning.Live.Limit(Attack).x);
        // A charge is only ever gathered by a strike without momentum, so the two multipliers cannot compound.
        var rules=CombatTuning.Live;
        target.TryGetComponent<MonsterBrain>(out var foe);
        var zone=foe?foe.data.Rule(Contact.Part):target.TryGetComponent<MonsterVolumes>(out var shaped) && shaped.Rules!=null?shaped.Rules(Contact.Part):PartRule.Even;
        // Only the inner part of a blade reaching the body, with the rest of it past the target, is a shallow cut.
        bool shallow=rules.contactQuality && Contact.Armed(Attack) && Contact.Fraction<rules.forte;
        float quality=shallow?rules.forteScale:1;
        // Then region, contact quality and weapon condition.
        int amount=Mathf.Max(1,Mathf.RoundToInt(power*Attack.damageScale*(1+bonus)*ChargeScale.x*zone.health*quality*Edge));
        amount=GearEffects.Strike(this,target,amount);
        if(player && player==DungeonParty.Local<PlayerAttack>())amount=ThiefArts.Strike(this,target,amount);
        LastPart=Contact.Part;LastQuality=quality;
        int before=target.CurrentHealth;
        target.ReceiveHit(new CombatImpact(transform,point,Attack.id,Weapon?"Sword":"Box",amount,Attack.stagger*zone.stagger,Attack.knockback*Held.knockback,null,default,Contact.Part,zone.posture));
        if(before<=target.CurrentHealth)return;
        landedThisSwing=true;
        Stimulus.Emit(point,transform,NoiseKind.Combat);
        bool heavy=ComboIndex<0;
        float hold=Attack.hitStop>=0?Mathf.Min(Attack.hitStop,rules.stopLimit):heavy?rules.stopHeavy:rules.stopLight;
        LastStop=hold;
        Stop(hold);
        if(foe)foe.Stun(hold);
        WearWeapon(heavy?rules.wearHeavy:rules.wearHit);
        string wound=Wound(Attack,Weapon,heavy,target.IsDead);
        AudioCuePlayer.Play(wound,point,Bus.Combat,.69f,false,32);
        if(target.IsDead && wound!="Fatal")AudioCuePlayer.Play("Fatal",point,Bus.Combat,.3f,false,32);
        // What the body is made of is what flies (Matter, beside Hide below).
        if(FxArms.Wound(this,target,point,MatterTint(target),heavy)){if(target.IsDead)Fx.Play("kill",point,Color.white);}
        else
        {
            HuntCue.Burst(point,target.IsDead?Color.yellow:new Color(1,.74f,.52f),heavy?9:5,transform.forward);
            SpellVisual.Impact(point,-transform.forward,target.IsDead?new Color(1,.86f,.4f):new Color(1,.62f,.3f),heavy?1.4f:.9f);
        }
        // What the body is made of sounds under the wound: stone hide, iron plate, crystal, chitin, a chest's boards.
        if(target.TryGetComponent<MonsterBrain>(out var monster) && Hide(monster.data.tribe) is var (hide,gain))
            AudioCuePlayer.Play(hide,point,Bus.Combat,gain);
        if(target.IsDead)Signal("Defeated");
        if(zone.health>1.05f)
        {
            if(!target.IsDead)Signal("Weak point");
            AudioCuePlayer.Play("Weak",point,Bus.Combat,.5f,false,40);
            if(!Fx.Play("weak_point",point,new Color(1,.86f,.5f),-transform.forward))HuntCue.Burst(point,Color.white,6,Vector3.up*.3f);
        }
        else if(zone.health<.95f && !target.IsDead)
        {
            Signal("Glanced");
            AudioCuePlayer.Play("Glance",point,Bus.Combat,.45f,false,40);
            Fx.Play("glance",point,new Color(1,.9f,.75f),-transform.forward);
        }
        else if(shallow && !target.IsDead){Signal("Shallow cut");Fx.Play("shallow",point,new Color(.9f,.9f,.95f),-transform.forward);}
        Confirmed++;
        if(!GetComponent<NetworkTraveller>())CombatFeedbackUI.ShowHitMarker();
        if(AudioCuePlayer.Enabled(0) && Weapon && Weapon.impact)Destroy(Instantiate(Weapon.impact,point,Quaternion.identity),3);
        Hit?.Invoke(target,amount);
    }
    void OnDrawGizmos()
    {
        if(!DebugView)return;
        Contact?.Draw();
        foreach(var volumes in MonsterVolumes.Active)volumes.Draw();
    }
    void OnGUI()
    {
        if(!GetComponent<NetworkTraveller>())ShowCombat();
    }
    void ShowCombat()
    {
        DrawReserves();
        DrawDirection();
        DrawCharge();
        bag.DrawCondition();
        if(Guarding)GUI.Box(new Rect(Screen.width/2-60,Screen.height*.65f,120,24),"Guard: "+Sector);
        if(Time.time<edgeUntil && AudioCuePlayer.Enabled(2))
        {
            Color prior=GUI.color;
            GUI.color=new Color(1,.26f,.13f,(edgeUntil-Time.time)*1.63f);
            bool side=Mathf.Abs(direction.x)>Mathf.Abs(direction.z);
            GUI.DrawTexture(side?new Rect(direction.x<0?0:Screen.width-9,0,9,Screen.height):
                new Rect(0,direction.z>0?0:Screen.height-9,Screen.width,9),Texture2D.whiteTexture);
            GUI.color=prior;
        }
        // Section 22: no combat words over the fight. The last result stays readable for the development view only.
        if(DebugView && Time.time<resultUntil && AudioCuePlayer.Enabled(1))GUI.Box(new Rect(Screen.width/2-75,Screen.height*.59f,150,25),result);
        if(DebugView && Contact!=null)GUI.Box(new Rect(16,Screen.height-225,555,50),
            $"Pitch {Pitch:F1}   {(Elevation>0?AimClip:Attack?.clip)} {Elevation:P0}    {Contact.Count} confirmed    {Contact.Reason}\n"+
            $"{Context} {Direction}   momentum {Momentum:P0}   air {airTime:F2}s   fall {fallSpeed:F1}   charge {ChargeLevel} {Charge:F2}s   steps {Dodges}/{PerfectDodges}");
    }
}
