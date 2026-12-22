using System.Collections.Generic;
using UnityEngine;

// What a cast was committed with: read once from the casting context at commitment, and carried by everything the cast
// leaves in the world (a bolt in flight, a standing zone), so a change of gear afterwards changes nothing already cast.
public struct CastPower
{
    public float conduct,charge;
    public ItemDefinition conduit;
    public Manifestation manifestation;
    // How the conduit and grip it was cast through changed its delivery (blast radius, flight speed, reach; seconds a
    // patch stays where it lands). Zero reads as unchanged.
    public float radius,speed,range,linger;
    // Section 13 traits of the conduit and grip it was cast through: how much a healing spell mends and how long what it
    // leaves lasts. Zero reads as unchanged. (Price is in GearEffects.Mana; pace and upkeep are applied by the caster.)
    public float heal,lasting;
    public float Heal=>heal>0?heal:1;
    public float Lasting=>lasting>0?lasting:1;
    public float Radius=>radius>0?radius:1;
    public float Speed=>speed>0?speed:1;
    public float Range=>range>0?range:1;
    public static CastPower One=>new CastPower{conduct=1,charge=1,radius=1,speed=1,range=1};
    public static CastPower From(AbilityDefinition a,in CastContext c,float charge)
    {
        var p=One;
        p.conduct=c.conductivity>0?c.conductivity:1;p.conduit=c.conduit;p.manifestation=c.manifestation;p.charge=charge;
        if(c.conduit){var d=SpellConduits.Deliver(a,c.conduit,c.twoHanded);p.radius=d.radius;p.speed=d.speed;p.range=d.range;p.linger=d.linger;var tr=EquipmentCasting.Traits(c.conduit,c.twoHanded);p.heal=tr.heal;p.lasting=tr.duration;}
        return p;
    }
}

// Super-prompt sections 15-17: the one authority over a cast.
//
//   key down ─ Requested ─┬─ Rejected (validation: nothing paid)
//                         ├─ Buffered (≤ CastRules.Buffer s, only behind a recovery, another cast or a cooldown's tail)
//                         │     └─ Expired, or on to Windup
//                         └─ Windup (accepted: paid once, shown at once; release of the key cannot take it back)
//                               ├─ Interrupted (stagger, death, silence; any blow for a vulnerable wind-up)
//                               └─ Committed (hands checked again; cooldown set once)
//                                     ├─ Cancelled (hands no longer fit: paid back)
//                                     └─ Executing (one dispatch)
//                                           ├─ SpawnFailed (the world gave it nowhere to be: paid back)
//                                           ├─ Sustained (Hold only, while the key is held) ─ Recovery
//                                           └─ Recovery ─ Terminal (Completed)
//
// A Toggle is committed like a Press and then lives on as a sustained instance of its own until it is ended.
// The body's cast window (CombatController.BeginCast..EndCast) is presentation and lock; it is kept open from here.
public sealed partial class AbilityCaster
{
    const string Busy="Busy",AlreadyCasting="Already casting",Recovering="Recovering";
    sealed class Attempt
    {
        public float windup;
        public int id,slot=-1,pulses;
        public AbilityDefinition a;
        public CastRule rule;
        // The key that asked is still down. Calls from code (the host for a guest, trials) are taps.
        public bool held;
        public string source,why;
        public float expires,began,windupEnds,paid,charge,clock;
        public bool chargeShown;
        public Health target;
        public CastContext context;
    }
    Attempt current,buffered;
    CastStage stage;
    float recoverUntil,nextDeny;
    bool quiet;
    string failure;
    CastPower live=CastPower.One;
    readonly bool[] keyDown=new bool[CharacterSkills.Slots];
    readonly float[] deniedAt={-9,-9,-9,-9};
    readonly Dictionary<string,float> waitOf=new();
    readonly Dictionary<string,ConjuredLight> toggles=new();
    readonly List<string> toggleIds=new();

    // What the caster is doing now.
    public CastStage Stage=>current!=null?stage:buffered!=null?CastStage.Buffered:Time.time<recoverUntil?CastStage.Recovery:CastStage.None;
    // The ability being wound up, charged or channelled.
    public AbilityDefinition Pending=>current?.a;
    public AbilityDefinition Waiting=>buffered?.a;
    public float Charge=>current!=null && stage==CastStage.Windup?current.charge:0;
    public int Pulses=>current!=null?current.pulses:lastPulses;
    int lastPulses;
    public bool Sustaining(AbilityDefinition a)=>a!=null && toggles.ContainsKey(a.id);
    // Counts for the trials and for development diagnostics: every request ends in exactly one of the outcomes.
    public int Requested {get;private set;}
    public int Accepted {get;private set;}
    public int Committed {get;private set;}
    public int Spawned {get;private set;}
    public int Charged {get;private set;}
    public int Refunds {get;private set;}
    public int PulsesPaid {get;private set;}
    public int Completed {get;private set;}
    public int Rejected {get;private set;}
    public int Expired {get;private set;}
    public int Cancelled {get;private set;}
    public int Interrupted {get;private set;}
    public int SpawnFailures {get;private set;}
    public int ToggleEnds {get;private set;}
    public string LastToggleEnd {get;private set;}
    public int Casts {get;private set;}
    public int Requests {get;private set;}
    // The number of the last attempt (development builds and the editor; see CastTrace).
    public int LastAttempt {get;private set;}
    public CastPower LivePower=>live;
    // Section 13 per-conduit traits in a real cast. Pace: the wind-up is divided by it. Upkeep: what a channel or a toggle
    // drinks is divided by it. Both are one with no conduit in the cast.
    public float Windup(AbilityDefinition a)=>a==null?0:a.castTime/Mathf.Max(.2f,EquipmentCasting.Traits(combat,a).cast);
    static float Upkeep(in CastContext c)=>c.conduit?Mathf.Max(.2f,EquipmentCasting.Traits(c.conduit,c.twoHanded).channel):1;
    // How long what this cast leaves lasts, through the conduit it was committed with.
    public float Lasting(AbilityDefinition a)=>a.duration*live.Lasting;

    void OnEnable(){CastingContext.Changed+=HandsChanged;}
    void OnDisable()
    {
        CastingContext.Changed-=HandsChanged;
        Cleanup("Disabled");
        Disown();
    }
    bool handsChanged;
    void HandsChanged(CombatController who){if(who==combat)handsChanged=true;}

    void Update()
    {
        if(!combat || !combat.isActiveAndEnabled){Cleanup("Disabled");return;}
        combat.RecoverMana(Time.deltaTime);
        if(dashLeft>0)
        {
            float dt=Mathf.Min(dashLeft,Time.deltaTime);
            dashLeft-=dt;
            if(body && body.enabled)body.Move(dash*dt);
            if(pawn)pawn.Moved();
#if DEVELOPMENT_BUILD
            if(pawn && dashLeft<=0)Debug.Log($"CREW dash ended at {transform.position} body={body && body.enabled} dash={dash}");
#endif
        }
        if(health.IsDead)Cleanup("Died");
        Advance();
        Feed();
        // The keys belong to this caster only while no menu has them. A key that was down when a menu took over is let go.
        bool mine=!(pawn || combat.MenuOpen || DungeonParty.Menu || ExpeditionTable.Reading || health.IsDead);
        for(int i=0;i<CharacterSkills.Slots;i++)
        {
            // The release transition is taken first, so a key let go and pressed again inside one frame is two presses.
            bool down=mine && AbilityBindings.Down(i);
            if(keyDown[i] && (!mine || AbilityBindings.Up(i) || !down && !AbilityBindings.Held(i))){keyDown[i]=false;KeyUp(i);}
            if(down){keyDown[i]=true;Press(i);}
        }
        Retry();
        handsChanged=false;
    }

    Attempt Open(AbilityDefinition a,int slot,string source,bool held)
    {
        var t=new Attempt{a=a,slot=slot,source=source,held=held,rule=CastRules.For(a),began=Time.time};
        CastTrace.Open(ref t.id,a,slot,source);
        LastAttempt=t.id;
        Requested++;
        return t;
    }
    void End(Attempt t,CastEnd end,string why)
    {
        if(current==t){current=null;stage=CastStage.None;lastPulses=t.pulses;}
        if(buffered==t)buffered=null;
        switch(end)
        {
            case CastEnd.Completed:Completed++;break;
            case CastEnd.Rejected:Rejected++;break;
            case CastEnd.Expired:Expired++;break;
            case CastEnd.Cancelled:Cancelled++;break;
            case CastEnd.Interrupted:Interrupted++;break;
            case CastEnd.SpawnFailed:SpawnFailures++;break;
        }
        CastTrace.Close(t.id,end,why);
        Ended?.Invoke(this,t.a,end);
    }
    // For animation, sound and effects (RT.13): every stage an attempt enters, in order, and its one end.
    //   Buffered   the press is kept (nothing shown on the body)
    //   Windup     accepted: the gesture starts this frame
    //   Committed  cost and cooldown applied; the effect is dispatched in the same frame (Executing)
    //   Sustained  a held channel is running
    //   Recovery   the effect has left; the body recovers
    // Ended carries Completed, Rejected, Expired, Cancelled, Interrupted or SpawnFailed.
    public static event System.Action<AbilityCaster,AbilityDefinition,CastStage> StageEntered;
    public static event System.Action<AbilityCaster,AbilityDefinition,CastEnd> Ended;
    void Mark(Attempt t,CastStage s){CastTrace.Step(t.id,s);StageEntered?.Invoke(this,t.a,s);}
    void Wait(AbilityDefinition a,float seconds){readyAt[a.id]=Time.time+seconds;waitOf[a.id]=seconds;}
    float Reserve(AbilityDefinition a)=>a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina;
    void Refund(Attempt t,float share)
    {
        float back=t.paid*share;
        if(back<=0)return;
        if(t.a.resource==AbilityResource.Mana)combat.RestoreMana(back);else combat.RestoreStamina(back);
        Refunds++;
    }

    // A key went down.
    void Press(int slot)
    {
        var a=AbilityLibrary.Get(CharacterSkills.Slot(slot));
        if(DungeonParty.Guest)
        {
            var asked=Open(a,slot,"key (guest)",true);
            bool sent=Request(a);
            End(asked,sent?CastEnd.Completed:CastEnd.Rejected,sent?"Sent to the host":LastResult);
            return;
        }
        var t=Open(a,slot,"key",true);
        // The second press of a toggle stops it: always allowed, whatever the cooldown, the mana or the body is doing.
        if(a!=null && toggles.ContainsKey(a.id)){EndToggle(a,"Let go");End(t,CastEnd.Completed,"Toggled off");return;}
        string why=BeginAttempt(t);
        if(why==null)return;
        if(!Waits(a,why)){Reject(t,why);return;}
        if(buffered!=null)End(buffered,CastEnd.Expired,"Replaced by a newer press");
        buffered=t;t.why=why;t.expires=Time.time+CastRules.Buffer;
        Mark(t,CastStage.Buffered);
    }
    void KeyUp(int slot)
    {
        if(current!=null && current.slot==slot)current.held=false;
        if(buffered!=null && buffered.slot==slot)buffered.held=false;
    }
    // Only what passes by itself within the buffer is worth waiting for.
    bool Waits(AbilityDefinition a,string why)=>a!=null && (why==Busy || why==AlreadyCasting || why==Recovering && Cooldown(a)<=CastRules.Buffer);
    void Retry()
    {
        var t=buffered;
        if(t==null)return;
        // What the press was for is gone: the slot now holds something else, or a menu has taken the keys.
        if(t.slot>=0 && CharacterSkills.Slot(t.slot)!=t.a.id){End(t,CastEnd.Expired,"The slot changed");return;}
        if(combat && combat.MenuOpen || Time.timeScale<=0){End(t,CastEnd.Expired,"A menu opened");return;}
        // A channel whose key has already been let go is never started late.
        if(t.rule.mode==CastMode.Hold && !t.held){End(t,CastEnd.Expired,"Released before it could start");return;}
        string why=BeginAttempt(t);
        if(why==null){buffered=null;return;}
        if(!Waits(t.a,why)){buffered=null;Reject(t,why);return;}
        t.why=why;
        // Tried first, then timed out: the frame on which the buffer runs out still gets its try, so a slow frame rate
        // does not shorten the window.
        if(Time.time>=t.expires){Tell(why,true,t.slot);End(t,CastEnd.Expired,why);}
    }
    void Reject(Attempt t,string why)
    {
        Tell(why,true,t.slot);
        End(t,CastEnd.Rejected,why);
    }

    public bool TryCast(int slot)
    {
        var a=AbilityLibrary.Get(CharacterSkills.Slot(slot));
        return DungeonParty.Guest?Request(a):CastFor(a,slot);
    }
    // Solo, host, or the host acting for a guest's pawn. A call is a tap: it is answered at once and never buffered.
    public bool CastFor(AbilityDefinition a)=>CastFor(a,-1);
    bool CastFor(AbilityDefinition a,int slot)
    {
        if(DungeonParty.Guest)return false;
        var t=Open(a,slot,"call",false);
        if(a!=null && toggles.ContainsKey(a.id)){EndToggle(a,"Let go");End(t,CastEnd.Completed,"Toggled off");return true;}
        string why=BeginAttempt(t);
        if(why==null)return true;
        // A call made in the last moment of the cooldown is kept as a key press would be, and answered yes: it will be
        // cast when the cooldown ends. A busy body is answered no at once, so a caller can tell and ask again.
        if(why==Recovering && Waits(a,why))
        {
            if(buffered!=null)End(buffered,CastEnd.Expired,"Replaced by a newer press");
            buffered=t;t.why=why;t.expires=Time.time+CastRules.Buffer;
            Mark(t,CastStage.Buffered);
            return true;
        }
        Reject(t,why);
        return false;
    }
    // A guest asks the host to cast. Checks that need the host (targets, room) happen there.
    bool Request(AbilityDefinition a)
    {
        string why=Unusable(a);
        if(why==null && !combat.ReadyToCast)why=Busy;
        int index=a==null?-1:IndexOf(a);
        if(why==null && (index<0 || !DungeonParty.Order("cast",index)))why=Busy;
        if(why!=null){Tell(why);return false;}
        Wait(a,a.castTime+AbilityMastery.Cooldown(a));
        Requests++;
        LastResult="Casting "+a.displayName;
        return true;
    }

    // Validation, then acceptance: the body takes the cast, the cost is paid once, and the cast is shown this frame.
    // Returns the first reason it could not start, or null when it has.
    string BeginAttempt(Attempt t)
    {
        var a=t.a;
        string why=Unusable(a);
        if(why==null && current!=null)why=AlreadyCasting;
        if(why==null && !combat.CanCast)why=Busy;
        Health target=null;
        if(why==null && a.id=="healing_light")
        {
            target=HealTarget(a);
            if(target.CurrentHealth>=target.maxHealth)why=target==health?"Already at full health":"They are at full health";
        }
        if(why==null && a.id=="resurrection")
        {
            target=Fallen(a);
            if(!target)why="No fallen companion within reach";
        }
        if(why==null)why=Refuse(a);
        if(why==null && a.targeting==AbilityTargeting.Movement && !Room(a,out _))why="No room";
        if(why!=null)return why;
        // The conduit in hand sets the pace of the wind-up (section 13). Whether a blow breaks it stays the spell's own class.
        float windup=Windup(a);
        if(!combat.BeginCast(windup,a.pose,!CastRules.Fragile(a)))return Busy;
        // Nothing is paid yet: the cost is debited once, at commitment. The casting arm rises now.
        if(a.resource==AbilityResource.Mana)combat.RaiseCastArm(CastingContext.For(combat,a));
        t.paid=0;
        Accepted++;
        if(buffered==t)buffered=null;
        current=t;stage=CastStage.Windup;
        t.target=target;t.windup=windup;t.windupEnds=Time.time+windup;t.charge=0;
        Mark(t,CastStage.Windup);
        Cue(a.castCue,Chest,Bus.Combat,.4f);
        if(a.category!=AbilityCategory.Martial){if(windup>0)SpellEffect.Gather(a,HandPoint,windup+.1f);else SpellEffect.Flash(a,HandPoint,2.5f,.1f);}
        return null;
    }

    void Advance()
    {
        var t=current;
        if(t==null)return;
        var a=t.a;
        if(!combat.Casting)
        {
            // A light blow on a steady cast: the body flinches and the cast goes on. Anything heavier breaks it.
            float left=stage==CastStage.Windup?t.windupEnds-Time.time:.2f;
            if(!(combat.CastFlinched && combat.ResumeCast(left,a.pose)))
            {
                string why=combat.Phase switch{CombatPhase.Hit=>"Struck during the wind-up",CombatPhase.Stagger=>"Staggered",CombatPhase.Disabled=>"Died",_=>"The body left the cast ("+combat.Phase+")"};
                if(stage==CastStage.Sustained)EndChannel(t,CastEnd.Interrupted,why);else Interrupt(t,why);
                return;
            }
        }
        combat.SustainCast();
        if(stage==CastStage.Sustained)
        {
            // The hands changed: a channel that no longer fits them ends now, not at its next pull.
            if(handsChanged)
            {
                var now=CastingContext.For(combat,a);
                if(!now.valid){EndChannel(t,CastEnd.Cancelled,now.reason??"The hands no longer fit");return;}
            }
            Channel(t);
            return;
        }
        if(Time.time<t.windupEnds)return;
        if(t.rule.mode==CastMode.Charge && t.held)
        {
            if(!t.chargeShown)
            {
                t.chargeShown=true;
                Own(SpellVisual.Gather(null,HandPoint,a.tint,t.rule.chargeTime));
                Cue("Primed",Chest,Bus.Combat,.3f);
            }
            t.charge=Mathf.Clamp01((Time.time-t.windupEnds)/Mathf.Max(.01f,t.rule.chargeTime));
            // Held to the full, it goes by itself: a charge is never stranded.
            if(t.charge<1)return;
            FxCast.Ready(this,a);
        }
        Commit(t);
    }

    // The requirements in the hands that are not a casting matter (a shield to bash with, a blade, empty fists).

    void Commit(Attempt t)
    {
        var a=t.a;
        stage=CastStage.Committed;
        Mark(t,CastStage.Committed);
        // The hands are read again now, and what they hold now is what the cast is made with.
        var context=CastingContext.For(combat,a);
        string gone=context.valid?null:context.reason??"The hands no longer fit";
        if(gone!=null){Cancel(t,gone);return;}
        if(a.resource==AbilityResource.Mana && StatusBearer.Silenced(this)){Interrupt(t,"Silenced");return;}
        // Commitment: the cost is debited here, once. Short of it now (drained during the wind-up), nothing is cast or paid.
        float before=Reserve(a);
        bool paid=a.resource==AbilityResource.Mana?combat.SpendMana(Cost(a),false):combat.SpendStamina(Cost(a));
        if(!paid){Cancel(t,"Not enough "+a.resource.ToString().ToLower());return;}
        t.paid=before-Reserve(a);
        Charged++;
        t.context=context;
        Committed++;
        Wait(a,AbilityMastery.Cooldown(a));
        bool channel=t.rule.mode==CastMode.Hold && t.held;
        if(!channel)combat.EndCast(a.recovery,a.pose);
        stage=CastStage.Executing;
        Mark(t,CastStage.Executing);
        pendingTarget=t.target;
        failure=null;
        live=CastPower.From(a,context,1+t.rule.chargeBonus*t.charge);
        try{Release(a);}
        catch(System.Exception e){Debug.LogException(e,this);failure??="The effect failed";}
        var made=live;
        live=CastPower.One;
        pendingTarget=null;
        if(failure!=null)
        {
            // Nothing came of it: the cost comes back and the long wait does not start.
            if(channel)combat.EndCast(a.recovery,a.pose);
            Refund(t,1);
            Wait(a,CastRules.FailWait);
            Tell(failure,true,t.slot);
            End(t,CastEnd.SpawnFailed,failure);
            return;
        }
        Spawned++;Casts++;
        t.pulses=1;
        LastResult="Cast "+a.displayName;
        if(channel)
        {
            stage=CastStage.Sustained;t.clock=0;channelPower=made;
            Mark(t,CastStage.Sustained);
            return;
        }
        recoverUntil=Time.time+a.recovery;
        Mark(t,CastStage.Recovery);
        End(t,CastEnd.Completed,null);
    }
    CastPower channelPower;
    // Called by an effect that found it had nowhere to be. The first reason is kept.
    void Fail(string why){failure??=why;}

    void Interrupt(Attempt t,string why)
    {
        combat.ClearCast();
        Wait(t.a,CastRules.InterruptWait);
        Tell("Cast interrupted",true,t.slot);
        End(t,CastEnd.Interrupted,why);
    }
    void Cancel(Attempt t,string why)
    {
        combat.ClearCast();
        Refund(t,1);
        Wait(t.a,CastRules.FailWait);
        Tell(why,true,t.slot);
        End(t,CastEnd.Cancelled,why);
    }

    // A held channel: pulses on a fixed step of game time, each one paid for as it is made, so the same seconds of
    // holding give the same pulls and the same bill at any frame rate.
    void Channel(Attempt t)
    {
        var a=t.a;var rule=t.rule;
        if(!t.held){EndChannel(t,CastEnd.Completed,"Released");return;}
        t.clock+=Time.deltaTime;
        while(t.clock>=rule.tick)
        {
            t.clock-=rule.tick;
            var context=CastingContext.For(combat,a);
            if(!context.valid){EndChannel(t,CastEnd.Cancelled,context.reason??"The hands no longer fit");return;}
            if(a.resource==AbilityResource.Mana && StatusBearer.Silenced(this)){EndChannel(t,CastEnd.Interrupted,"Silenced");return;}
            // Mastery and gear that make the spell cheaper make its upkeep cheaper by the same share.
            // and a conduit that carries a channel well makes each pull cheaper (section 13, channel efficiency).
            float cost=rule.drain*rule.tick*Cost(a)/Mathf.Max(.01f,a.cost)/Upkeep(context);
            if(Reserve(a)<cost){EndChannel(t,CastEnd.Completed,"Depleted");return;}
            if(!PulseReady(a)){EndChannel(t,CastEnd.Completed,"No target");return;}
            bool paid=a.resource==AbilityResource.Mana?combat.SpendMana(cost,false):combat.SpendStamina(cost);
            if(!paid){EndChannel(t,CastEnd.Completed,"Depleted");return;}
            PulsesPaid++;
            channelPower.conduct=context.conductivity>0?context.conductivity:1;channelPower.conduit=context.conduit;
            live=channelPower;
            try{Pulse(a,rule.pulse);}
            catch(System.Exception e){Debug.LogException(e,this);}
            live=CastPower.One;
            t.pulses++;
        }
    }
    void EndChannel(Attempt t,CastEnd end,string why)
    {
        if(combat){if(combat.Casting)combat.EndCast(t.a.recovery,t.a.pose);else combat.ClearCast();}
        // The wait runs from the end of the channel, so a tap and a long hold cost the same pause.
        Wait(t.a,AbilityMastery.Cooldown(t.a));
        recoverUntil=Time.time+t.a.recovery;
        if(end!=CastEnd.Completed)Tell(end==CastEnd.Interrupted?"Cast interrupted":why,true,t.slot);
        End(t,end,why);
    }

    // Toggles that are on: they feed on mana in game time and end cleanly when it is gone.
    void Feed()
    {
        if(toggles.Count==0)return;
        toggleIds.Clear();toggleIds.AddRange(toggles.Keys);
        foreach(var id in toggleIds)
        {
            var a=AbilityLibrary.Get(id);
            var light=toggles[id];
            if(!light){toggles.Remove(id);ToggleEnded(a,"Its light is gone");continue;}
            var rule=CastRules.For(a);
            // Asked every frame, not only on the equipment event: putting an item away does not raise it.
            if(!rule.persists && !CastingContext.For(combat,a).valid){EndToggle(a,"The hands no longer fit");continue;}
            if(!combat.DrainMana(rule.drain*Time.deltaTime/Upkeep(CastingContext.For(combat,a)))){EndToggle(a,"Depleted");continue;}
            light.Sustain();
        }
    }
    void EndToggle(AbilityDefinition a,string why)
    {
        if(!toggles.TryGetValue(a.id,out var light))return;
        toggles.Remove(a.id);
        if(light)light.End();
        if(!quiet)Cue("Release",Chest,Bus.Combat,.3f);
        ToggleEnded(a,why);
    }
    void ToggleEnded(AbilityDefinition a,string why)
    {
        ToggleEnds++;LastToggleEnd=why;
        int id=0;
        CastTrace.Open(ref id,a,-1,"toggle");
        CastTrace.Step(id,CastStage.Sustained);
        CastTrace.Close(id,why=="Let go"?CastEnd.Completed:why=="Depleted"?CastEnd.Completed:CastEnd.Interrupted,why);
    }

    // Everything this caster holds open is let go: on death, when the component or its body is switched off, and when the
    // scene is left (which disables it).
    void Cleanup(string why)
    {
        if(current==null && buffered==null && toggles.Count==0)return;
        quiet=why!="Died";
        if(buffered!=null)End(buffered,CastEnd.Expired,why);
        if(current!=null)
        {
            if(stage==CastStage.Sustained)EndChannel(current,CastEnd.Interrupted,why);
            else if(combat)Interrupt(current,why);
            else End(current,CastEnd.Interrupted,why);
        }
        toggleIds.Clear();toggleIds.AddRange(toggles.Keys);
        foreach(var id in toggleIds)EndToggle(AbilityLibrary.Get(id),why);
        for(int i=0;i<keyDown.Length;i++)keyDown[i]=false;
        quiet=false;
    }
}
