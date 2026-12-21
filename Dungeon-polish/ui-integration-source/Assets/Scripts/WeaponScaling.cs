using UnityEngine;

// How strongly a weapon answers to an attribute, S (all of it) to E (a tenth), or None.
// The number is what saved definitions hold: None is 0 so an item authored before scaling reads as unset.
public enum ScaleGrade { None, E, D, C, B, A, S }

// Individual weapon attribute scaling (progression spec, Part II).
// Final damage = base damage + for each attribute (its weapon damage bonus x the weapon's grade coefficient).
// Strength and Dexterity use the weapon damage bonuses CharacterStats already gives (the numbers in the Character tab).
// Intelligence and Faith are percentage ability bonuses there; on a weapon they use their own flat curves below,
// never the ability percentage. One calculation serves combat, the bow, tooltips and the Starting Armory.
public static class WeaponScaling
{
    // The coefficient of each grade, by ScaleGrade: None, E, D, C, B, A, S. Change them here and every weapon follows.
    public static readonly float[] Coefficients={0,.10f,.25f,.45f,.65f,.85f,1};
    public static float Coefficient(ScaleGrade g)=>Coefficients[Mathf.Clamp((int)g,0,Coefficients.Length-1)];
    public static string Letter(ScaleGrade g)=>g==ScaleGrade.None?"-":g.ToString();

    // Flat weapon damage from Intelligence and Faith, for weapons that scale with them: a cap of 10, as steep as the others.
    public const float MindCap=10, MindSoftness=6;
    public static float MindBonus(int points)=>points<=0?0:MindCap*(1-Mathf.Exp(-points/MindSoftness));

    public readonly struct Grades
    {
        public readonly ScaleGrade str,dex,intel,faith;
        public Grades(ScaleGrade str,ScaleGrade dex,ScaleGrade intel=ScaleGrade.None,ScaleGrade faith=ScaleGrade.None){this.str=str;this.dex=dex;this.intel=intel;this.faith=faith;}
        public override string ToString()=>$"STR {Letter(str)}  DEX {Letter(dex)}  INT {Letter(intel)}  FTH {Letter(faith)}";
    }
    // Bare hands answer to Strength and Dexterity alike.
    public static readonly Grades Fists=new(ScaleGrade.B,ScaleGrade.B);

    // The family guideline, for a weapon whose own grades were never set (section 6).
    public static Grades Family(WeaponClass w)=>w switch {
        WeaponClass.Sword=>new(ScaleGrade.A,ScaleGrade.D),
        WeaponClass.Dagger=>new(ScaleGrade.E,ScaleGrade.A),
        WeaponClass.Greatsword=>new(ScaleGrade.S,ScaleGrade.None),
        WeaponClass.Mace=>new(ScaleGrade.A,ScaleGrade.E),
        WeaponClass.Polearm=>new(ScaleGrade.C,ScaleGrade.A),
        WeaponClass.Hammer=>new(ScaleGrade.S,ScaleGrade.None),
        WeaponClass.Axe=>new(ScaleGrade.A,ScaleGrade.D),
        WeaponClass.Bow=>new(ScaleGrade.E,ScaleGrade.A),
        _=>Fists};
    public static Grades Of(ItemDefinition item)
    {
        if(!item)return Fists;
        if(item.scaled)return new(item.strScale,item.dexScale,item.intScale,item.faithScale);
        return Family(item.weapon);
    }

    public readonly struct Breakdown
    {
        public readonly float baseDamage,str,dex,intel,faith;
        public Breakdown(float b,float s,float d,float i,float f){baseDamage=b;str=s;dex=d;intel=i;faith=f;}
        public float Attributes=>str+dex+intel+faith;
        public float Total=>baseDamage+Attributes;
    }
    // The weapon's damage for these attribute bonuses: str and dex are CharacterStats' weapon damage bonuses,
    // intel and faith the attribute points (their flat curve is applied here).
    public static Breakdown Damage(ItemDefinition item,float strBonus,float dexBonus,int intel,int faith,float baseDamage)
    {
        var g=Of(item);
        return new Breakdown(baseDamage,
            strBonus*Coefficient(g.str),dexBonus*Coefficient(g.dex),
            MindBonus(intel)*Coefficient(g.intel),MindBonus(faith)*Coefficient(g.faith));
    }
    public static int BaseDamage(ItemDefinition item)=>item?item.damage:11;
    // For this character's current points.
    public static Breakdown ForCharacter(ItemDefinition item,int[] pending=null)
    {
        int P(CharacterStats.Attribute a)=>CharacterStats.Points(a,pending);
        return Damage(item,CharacterStats.PhysicalDamage(P(CharacterStats.Attribute.Strength)),CharacterStats.FinesseDamage(P(CharacterStats.Attribute.Dexterity)),
            P(CharacterStats.Attribute.Intelligence),P(CharacterStats.Attribute.Faith),BaseDamage(item));
    }
    // The short inventory line: total damage and each part, with condition. The same numbers combat uses.
    public static string Brief(LootItemData item,Inventory bag)
    {
        var d=item?.definition;
        if(!d)return "";
        var s=new System.Text.StringBuilder();
        if(d.category==ItemKind.Weapon && d.damage>0)
        {
            var g=Of(d);var b=ForCharacter(d);
            s.Append($"Weapon damage {b.Total:0.0} = {b.baseDamage:0} base");
            void Part(string n,ScaleGrade x,float v){if(x!=ScaleGrade.None)s.Append($" + {n} {Letter(x)} {v:0.0}");}
            Part("STR",g.str,b.str);Part("DEX",g.dex,b.dex);Part("INT",g.intel,b.intel);Part("FTH",g.faith,b.faith);
        }
        if(d.durability>0 && bag)s.Append(s.Length>0?"\n":"").Append($"Durability {Mathf.RoundToInt(bag.Condition(item)*d.durability)}/{d.durability}");
        return s.ToString();
    }
    // The tooltip lines (section 43), from the same numbers combat uses.
    public static string Describe(ItemDefinition item,int[] pending=null)
    {
        var g=Of(item);var b=ForCharacter(item,pending);
        var s=new System.Text.StringBuilder();
        s.Append($"Base Damage: {b.baseDamage:0.#}\n");
        void Line(string name,ScaleGrade grade,float part){if(grade!=ScaleGrade.None)s.Append($"{name} Scaling: {Letter(grade)}   +{part:0.0}\n");}
        Line("Strength",g.str,b.str);Line("Dexterity",g.dex,b.dex);Line("Intelligence",g.intel,b.intel);Line("Faith",g.faith,b.faith);
        if(g.str==ScaleGrade.None && g.dex==ScaleGrade.None && g.intel==ScaleGrade.None && g.faith==ScaleGrade.None)s.Append("No attribute scaling\n");
        s.Append($"Total Damage: {b.Total:0.0}");
        return s.ToString();
    }
}
