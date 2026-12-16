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
    public bool SpendMana(float cost)
    {
        if(DungeonParty.Guest || !float.IsFinite(cost) || cost<0 || cost>Mana)return false;
        Mana-=cost;
        manaRestAt=Time.time+AbilityLibrary.ManaDelay;
        if(casting){var held=bag?bag.Gear(GearSlot.OffHand):null;CastGesture.Begin(CastPose.For(Weapon,held!=null?held.definition:null));}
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
    public bool BeginCast(float seconds,string pose)
    {
        if(!CanCast)return false;
        Timed(CombatPhase.Switching,Mathf.Max(.05f,seconds),pose);
        casting=true;
        return true;
    }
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
        if(casting && Phase!=CombatPhase.Switching)castGesture.Break();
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
