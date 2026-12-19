using System.Linq;
using UnityEngine;

// Section 9: the one inspectable calculation from an item, a grip and the wielder's attributes to the numbers combat
// uses. Base data x the grip's profile, once. When a grip brings its own combo set, the set's average strike scale,
// timing, stamina and guard are folded back here so the profile's percentages are what the player actually gets: a
// heavier moveset never adds a second hidden bonus on top of the profile. No global two-hand modifier exists anywhere.
public readonly struct HeldStats
{
    public readonly ItemDefinition item;
    public readonly bool twoHanded, supported;
    public readonly GripProfile profile;
    public readonly CombatMoveset moveset;
    public readonly string animation;
    public readonly ScaleGrade str, dex, intel, faith;
    // Weapon damage multiplier on the item's base damage, and the moveset fold-backs it already contains.
    public readonly float damage, speed, stamina, posture, recovery, reach, guard, knockback, parry, movement;
    public readonly float critical, execution, charge, hyperarmor;
    public readonly float foldDamage, foldSpeed, foldStamina, foldPosture, foldGuard;
    public HeldStats(ItemDefinition item,bool twoHanded,GripProfile p,CombatMoveset own,CombatMoveset used)
    {
        this.item=item;this.twoHanded=twoHanded;profile=p;supported=p.supported;
        moveset=used;animation=!string.IsNullOrEmpty(p.animation)?p.animation:used?used.name:null;
        var g=WeaponScaling.Of(item);
        str=p.strScale!=ScaleGrade.None?p.strScale:g.str;
        dex=p.dexScale!=ScaleGrade.None?p.dexScale:g.dex;
        intel=g.intel;faith=g.faith;
        foldDamage=foldSpeed=foldStamina=foldPosture=foldGuard=1;
        if(own && used && own!=used)
        {
            foldDamage=Ratio(Mean(own,a=>a.damageScale),Mean(used,a=>a.damageScale));
            foldSpeed=Ratio(Mean(used,a=>a.duration),Mean(own,a=>a.duration));
            foldStamina=Ratio(Mean(own,a=>a.stamina),Mean(used,a=>a.stamina));
            foldPosture=Ratio(Mean(own,a=>a.postureScale>0?a.postureScale:1),Mean(used,a=>a.postureScale>0?a.postureScale:1));
            foldGuard=Ratio(own.mitigation,used.mitigation);
        }
        float bSpeed=item?item.speed:1,bStamina=item?item.stamina:1,bPosture=item?item.posture:1,bRecovery=item?item.recovery:1,bReach=item?item.reach:1.5f;
        damage=p.damage*foldDamage;
        speed=bSpeed*p.attackSpeed*foldSpeed;
        stamina=bStamina*p.stamina*foldStamina;
        posture=bPosture*p.posture*foldPosture;
        recovery=bRecovery*p.recovery;
        reach=bReach*p.reach;
        guard=p.guard*foldGuard;
        knockback=p.knockback;parry=p.parry;movement=p.movement;
        critical=p.critical;execution=p.execution;charge=p.charge;hyperarmor=p.hyperarmor;
    }
    static float Ratio(float a,float b)=>a>0 && b>0?a/b:1;
    static float Mean(CombatMoveset m,System.Func<AttackDefinition,float> f)
    {
        if(!m || m.combo==null)return 0;
        var all=m.combo.Where(a=>a!=null).ToList();
        if(m.heavy!=null)all.Add(m.heavy);
        return all.Count==0?0:all.Average(f);
    }
    public static readonly HeldStats Bare=new(null,false,new GripProfile(),null,null);
}

public static class EquipmentStats
{
    // The final numbers for an item held this way. Null item is bare hands.
    public static HeldStats For(ItemDefinition item,bool twoHanded)
    {
        if(!item)return HeldStats.Bare;
        var p=Grips.Profile(item,twoHanded);
        var own=item.moveset;
        var used=p.moveset && p.moveset.Valid?p.moveset:own;
        return new HeldStats(item,twoHanded,p,own,used);
    }

    // Weapon damage for one blow before the strike's own scale: every term written out.
    public readonly struct Power
    {
        public readonly float baseDamage, grip, weapon, str, dex, intel, faith, run, gear;
        public Power(float b,float g,float s,float d,float i,float f,float r,float e)
        {baseDamage=b;grip=g;weapon=b*g;str=s;dex=d;intel=i;faith=f;run=r;gear=e;}
        public float Attributes=>str+dex+intel+faith;
        public float Total=>weapon+Attributes+run+gear;
        public override string ToString()=>$"{Total:0.0} = {baseDamage:0} base x{grip:0.00} grip + STR {str:0.0} + DEX {dex:0.0} + INT {intel:0.0} + FTH {faith:0.0} + run {run:0} + gear {gear:0}";
    }
    // strBonus and dexBonus are CharacterStats' weapon damage bonuses; intel and faith attribute points.
    public static Power Strike(in HeldStats h,float strBonus,float dexBonus,int intel,int faith,float run,float gear)
    {
        float b=WeaponScaling.BaseDamage(h.item);
        float grip=h.item?h.damage:1;
        var C=(System.Func<ScaleGrade,float>)WeaponScaling.Coefficient;
        var (s,d)=h.item?(h.str,h.dex):(WeaponScaling.Fists.str,WeaponScaling.Fists.dex);
        return new Power(b,grip,strBonus*C(s),dexBonus*C(d),WeaponScaling.MindBonus(intel)*C(h.intel),WeaponScaling.MindBonus(faith)*C(h.faith),run,gear);
    }
    // For this character's current points (tooltips, the Inspector, tests).
    public static Power ForCharacter(in HeldStats h,int[] pending=null)
    {
        int P(CharacterStats.Attribute a)=>CharacterStats.Points(a,pending);
        return Strike(h,CharacterStats.PhysicalDamage(P(CharacterStats.Attribute.Strength)),CharacterStats.FinesseDamage(P(CharacterStats.Attribute.Dexterity)),
            P(CharacterStats.Attribute.Intelligence),P(CharacterStats.Attribute.Faith),0,0);
    }

    // Section 13: spell power multiplier = 1 + attribute contribution x active conductivity (applied here, once) + worn
    // gear's flat school bonus. A Magic Conduit in hand no longer adds its old flat arcane or divine bonus on top.
    // attribute is CharacterStats.Power(school) - 1, the attribute's share.
    public static float SpellPower(float attribute,float conductivity,float worn)=>1+Mathf.Max(0,attribute)*Mathf.Max(0,conductivity)+Mathf.Max(0,worn);
    // Flat school bonus from equipped pieces that are not held (robes, vestments). Held items never count here.
    public static float WornBonus(Inventory bag,AbilityCategory school)
    {
        float bonus=0;
        if(!bag)return 0;
        foreach(var i in bag.items)
        {
            if(!i.equipped || i.sheathed || !i.definition)continue;
            var slot=Inventory.SlotOf(i);
            if(slot==GearSlot.MainHand || slot==GearSlot.OffHand)continue;
            bonus+=school==AbilityCategory.Arcane?i.definition.arcane:school==AbilityCategory.Divine?i.definition.divine:0;
        }
        return bonus;
    }
    // The full multiplier for one spell by one actor, from the resolved cast context. Martial abilities are untouched
    // by conductivity (their power is the attribute share alone, as before).
    public static float SpellPower(CombatController actor,AbilityDefinition spell,in CastContext ctx,float attributePower)
    {
        if(spell==null)return attributePower;
        var bag=actor?actor.GetComponent<Inventory>():null;
        if(spell.category==AbilityCategory.Martial)return attributePower;
        return SpellPower(attributePower-1,ctx.conductivity,WornBonus(bag,spell.category));
    }
}
