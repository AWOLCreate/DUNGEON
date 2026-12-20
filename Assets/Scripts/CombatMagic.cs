using UnityEngine;

// Mana, ability casting windows and the protective effects abilities grant.
public sealed partial class CombatController
{
    public float Mana {get; private set;}=AbilityLibrary.ManaMaximum;
    // Intelligence raises it above the base.
    public float ManaBonus {get; set;}
    public float MaxMana=>AbilityLibrary.ManaMaximum+Mathf.Max(0,ManaBonus);
    // Strength and Dexterity add to weapon damage; set by CharacterStats.
    public int PhysicalBonus {get; set;}
    public int FinesseBonus {get; set;}
    // Dexterity quickens swings (CharacterStats.AttackSpeed).
    public float SwingSpeed {get; set;}=1;
    // What the attributes add to the weapon in hand, by its own scaling grades (WeaponScaling). Kept unrounded.
    public float AttributeDamage=>WeaponScaling.Damage(Weapon,PhysicalBonus,FinesseBonus,
        CharacterStats.Points(CharacterStats.Attribute.Intelligence),CharacterStats.Points(CharacterStats.Attribute.Faith),0).Attributes;
    float manaRestAt, fortifyUntil, fortifyShare, barrierUntil;
    public float Barrier {get; private set;}
    public bool Fortified=>Time.time<fortifyUntil;
    public bool CanCast=>!DungeonParty.Guest && ReadyToCast;
    // The same readiness without authority: a guest checks it before asking the host.
    public bool ReadyToCast=>isActiveAndEnabled && !MenuOpen && !InSlide && !health.IsDead && CanInteract;
    bool casting;
    // The authored casting gesture on the arms. Only spells use it: an ability that pays in mana.
    CastPose castGesture;
    public CastPose CastGesture=>castGesture??=new CastPose(transform.Find("CharacterGroundOffset/AnimatedCharacterVisual") is Transform body?body:transform);
    public bool Casting=>casting && Phase==CombatPhase.Switching;
    // gesture: the payment that opens a cast raises the casting arm; the pulses of a channel already have it raised.
    public bool SpendMana(float cost,bool gesture=true)
    {
        if(DungeonParty.Guest || !float.IsFinite(cost) || cost<0 || cost>Mana)return false;
        Mana-=cost;
        manaRestAt=Time.time+AbilityLibrary.ManaDelay;
        if(gesture)RaiseCastArm();
        return true;
    }
    // The casting arm rises when a cast is accepted (the cost itself is debited later, at commitment).
    // The hand and gesture come from the casting contract (what is in hand and which hand casts), not from gear slots.
    internal void RaiseCastArm()
    {
        if(!casting)return;
        var h=CastingContext.HandsOf(this);
        CastGesture.Begin(CastPose.For(h.main,h.off));
    }
    internal void RaiseCastArm(in CastContext c)
    {
        if(!casting)return;
        if(!c.valid || c.hand==CastHand.None){RaiseCastArm();return;}
        var kind=c.conduit?(c.twoHanded?CastPose.Kind.Both:c.hand==CastHand.Off?CastPose.Kind.Symbol:CastPose.Kind.Raise)
            :c.hand==CastHand.Off?CastPose.Kind.Hand:CastPose.Kind.Raise;
        CastGesture.Begin(kind);
    }
    // What a toggle feeds on, second by second. It does not hold back the slow recovery of mana as a cast does;
    // false once there is not enough left to feed it.
    public bool DrainMana(float amount)
    {
        if(DungeonParty.Guest || !float.IsFinite(amount) || amount<=0)return true;
        if(amount>Mana){Mana=0;return false;}
        Mana-=amount;
        return true;
    }
    public bool SpendStamina(float cost)=>Spend(cost);
    // A guest shows the mana its pawn has on the host.
    internal void ReceiveMana(float mana,float max)
    {
        if(!DungeonParty.Guest || !float.IsFinite(mana+max) || max<=0)return;
        ManaBonus=max-AbilityLibrary.ManaMaximum;
        Mana=Mathf.Clamp(mana,0,MaxMana);
    }
    public void RestoreMana(float amount){if(amount>0 && float.IsFinite(amount))Mana=Mathf.Min(MaxMana,Mana+amount);}
    // Slow on purpose: mana is not refilled between encounters.
    public void RecoverMana(float dt){if(!DungeonParty.Guest && Time.time>=manaRestAt && dt>0)Mana=Mathf.Min(MaxMana,Mana+AbilityLibrary.ManaRegen*dt);}
    // Holds the body in a cast for the given time. A hit or stagger in that window replaces the phase, which interrupts the cast.
    // steady: a light blow (a flinch) does not take the cast from the body; AbilityCaster decides and calls ResumeCast.
    public bool BeginCast(float seconds,string pose,bool steady=false)
    {
        if(!CanCast)return false;
        Timed(CombatPhase.Switching,Mathf.Max(.05f,seconds),pose);
        casting=true;castSteady=steady;
        return true;
    }
    bool castSteady;
    // The caster owns the length of the cast: while it is still winding up, charging or channelling it calls this every
    // frame, and the body's own window cannot run out first. (The window is started by the caster's Update and counted
    // down by this component's Update later in the same frame, so left alone it closed a frame before the caster
    // released, and a cast begun from a key ended as "interrupted".) If the caster stops calling, the window closes by
    // itself a moment later: nothing is left held.
    internal void SustainCast(){if(casting && Phase==CombatPhase.Switching)remaining=Mathf.Max(remaining,Time.deltaTime*2+.02f);}
    // A light blow has landed on a steady cast: the body takes the cast back for what is left of it.
    internal bool ResumeCast(float seconds,string pose)
    {
        if(!casting || !castSteady || Phase!=CombatPhase.Hit || health.IsDead)return false;
        Timed(CombatPhase.Switching,Mathf.Max(.05f,seconds),pose);
        casting=true;
        return true;
    }
    // The body's cast window was taken by a flinch and nothing heavier.
    public bool CastFlinched=>casting && castSteady && Phase==CombatPhase.Hit;
    public void EndCast(float recovery,string pose)
    {
        if(!Casting)return;
        Timed(CombatPhase.Switching,Mathf.Max(.05f,recovery),pose);
        casting=false;
        castGesture?.Release();
    }
    public void ClearCast(){casting=false;castGesture?.Break();}
    // A hit that replaces the cast breaks the gesture at once, before the caster has noticed.
    void PoseCast()
    {
        if(castGesture==null)return;
        if(casting && Phase!=CombatPhase.Switching && !CastFlinched)castGesture.Break();
        castGesture.Apply(Time.deltaTime);
    }
    public void Announce(string text)=>Signal(text);
    public void Fortify(float share,float seconds){fortifyShare=Mathf.Clamp(share,0,.8f);fortifyUntil=Time.time+seconds;}
    public void Shelter(float amount,float seconds){Barrier=Mathf.Max(Barrier,amount);barrierUntil=Time.time+seconds;}
    int Warded(int taken)
    {
        if(Time.time<fortifyUntil){int kept=Mathf.Max(1,Mathf.RoundToInt(taken*(1-fortifyShare)));if(AbilityMastery.Mine(this))AbilityMastery.Prevented("iron_guard",taken-kept);taken=kept;}
        if(Time.time>=barrierUntil)Barrier=0;
        if(Barrier>0 && taken>0)
        {
            int soak=Mathf.Min(taken,Mathf.CeilToInt(Barrier));
            Barrier-=soak;taken-=soak;
            if(AbilityMastery.Mine(this))AbilityMastery.Prevented("divine_barrier",soak);
            HuntCue.Burst(transform.position+Vector3.up*1.2f,new Color(1,.93f,.6f),6);
        }
        return taken;
    }
}
