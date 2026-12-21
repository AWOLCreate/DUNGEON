using UnityEngine;

// Seven attributes and what they do. Each derived bonus follows cap * (1 - e^(-points / softness)):
// early points count most and no amount of points gives unbounded damage, health or protection.
// Every attribute starts at Base (4); a new character gets StartPoints (3) to spend, and each campaign more.
// Curves are steep (softness 6): the first points are clearly felt. Dexterity also quickens swings and steps, a little.
[DefaultExecutionOrder(-160)]
public sealed class CharacterStats : MonoBehaviour
{
    public enum Attribute { Strength, Dexterity, Vitality, Endurance, Intelligence, Faith, Constitution }
    public const int Count=7, Base=4;
    public static readonly string[] Short={"STR","DEX","VIT","END","INT","FTH","CON"};
    public static readonly string[] Meaning={
        "Weapon damage and martial abilities",
        "Sword and dagger damage, attack speed and movement speed",
        "Maximum health",
        "Maximum stamina",
        "Maximum mana and arcane power",
        "Divine power and healing",
        "Carrying capacity"};
    static float Curve(int points,float cap,float softness)=>points<=0?0:cap*(1-Mathf.Exp(-points/softness));

    public static int PhysicalDamage(int str)=>Mathf.RoundToInt(Curve(str,12,6));
    // Spec tiers +1/+4/+6/+8 at 1/3/6/12 points, at most +8.
    public static int FinesseDamage(int dex)=>Mathf.Min(8,Mathf.RoundToInt(Curve(dex,9,6)));
    public static int HealthBonus(int vit)=>Mathf.RoundToInt(Curve(vit,80,6));
    public static float StaminaBonus(int end)=>Mathf.Round(Curve(end,60,6));
    public static float ManaBonus(int intel)=>Mathf.Round(Curve(intel,80,6));
    public static float ArcanePower(int intel)=>Curve(intel,.6f,6);
    public static float DivinePower(int faith)=>Curve(faith,.6f,6);
    public static float MartialPower(int str)=>Curve(str,.4f,6);
    public static float CarryBonus(int con)=>Mathf.Round(Curve(con,30,6));
    // Dexterity: up to 15% quicker swings and 12% quicker steps.
    public static float AttackSpeed(int dex)=>1+Curve(dex,.15f,6);
    public static float MoveSpeed(int dex)=>1+Curve(dex,.12f,6);

    // A guest's pawn on the host uses the points that guest reports; everyone else uses this machine's character.
    int[] remote;
    int Own(Attribute a)=>remote!=null?remote[(int)a]:Points(a);
    public float Power(AbilityCategory category)=>remote==null?AbilityPower(category):1+category switch {
        AbilityCategory.Martial=>MartialPower(Own(Attribute.Strength)),
        AbilityCategory.Arcane=>ArcanePower(Own(Attribute.Intelligence)),
        _=>DivinePower(Own(Attribute.Faith))};
    internal static bool Valid(int[] points)=>points!=null && points.Length==Count && System.Array.TrueForAll(points,p=>p>=0 && p<=1000);
    internal void Report(int[] points)
    {
        if(!Valid(points) || remote!=null && System.Linq.Enumerable.SequenceEqual(remote,points))return;
        remote=(int[])points.Clone();
        Apply();
    }
    public static int Points(Attribute a,int[] pending=null)=>CharacterProgress.Allocated((int)a)+(pending!=null?pending[(int)a]:0);
    // How much stronger an ability is for this character, by its category.
    public static float AbilityPower(AbilityCategory category)=>1+category switch {
        AbilityCategory.Martial=>MartialPower(Points(Attribute.Strength))+ThiefArts.Martial,
        AbilityCategory.Arcane=>ArcanePower(Points(Attribute.Intelligence))+ThiefArts.Arcane,
        _=>DivinePower(Points(Attribute.Faith))+ThiefArts.Devotion-1};

    // Derived statistics as shown in the Character tab, with any pending points included.
    public static string Describe(int[] pending)
    {
        int Get(Attribute a)=>Points(a,pending);
        return $"Health   +{HealthBonus(Get(Attribute.Vitality))}\n"+
               $"Stamina   +{StaminaBonus(Get(Attribute.Endurance)):0}\n"+
               $"Mana   +{ManaBonus(Get(Attribute.Intelligence)):0}\n"+
               $"Carry   +{CarryBonus(Get(Attribute.Constitution)):0} lb\n"+
               $"Weapon damage   +{PhysicalDamage(Get(Attribute.Strength))}   (+{FinesseDamage(Get(Attribute.Dexterity))} sword or dagger)\n"+
               $"Attack speed   +{AttackSpeed(Get(Attribute.Dexterity))-1:P0}   Movement +{MoveSpeed(Get(Attribute.Dexterity))-1:P0}\n"+
               $"Martial abilities   +{MartialPower(Get(Attribute.Strength)):P0}\n"+
               $"Arcane abilities   +{ArcanePower(Get(Attribute.Intelligence)):P0}\n"+
               $"Divine abilities and healing   +{DivinePower(Get(Attribute.Faith)):P0}";
    }

    CombatController combat;
    Health health;
    Inventory bag;
    void Awake()
    {
        combat=GetComponent<CombatController>();health=GetComponent<Health>();bag=GetComponent<Inventory>();
        if(GetComponent<NetworkTraveller>())return;
        Apply();
        CharacterSkills.Changed+=Apply;ThiefLedger.Changed+=Apply;
    }
    void OnDestroy(){CharacterSkills.Changed-=Apply;ThiefLedger.Changed-=Apply;}
    public void Apply()
    {
        if(health)health.SetAttributeHealth(HealthBonus(Own(Attribute.Vitality))+(remote==null?ThiefArts.Rank("stout")*10+ThiefArts.Rank("resilience")*8:0));
        if(TryGetComponent<StarterAssets.FirstPersonController>(out var body))body.SpeedScale=MoveSpeed(Own(Attribute.Dexterity))*(remote==null?1+ThiefArts.Rank("fleet")*.03f+ThiefArts.Rank("transport")*.02f:1);
        if(bag)bag.attributeMaxWeight=CarryBonus(Own(Attribute.Constitution))+(remote==null?ThiefArts.Rank("packmule")*8+ThiefArts.Rank("transport")*6:0);
        if(combat)
        {
            combat.StaminaBonus=StaminaBonus(Own(Attribute.Endurance))+(remote==null?ThiefArts.Rank("marathon")*12+ThiefArts.Rank("meditation")*10:0);
            combat.ManaBonus=ManaBonus(Own(Attribute.Intelligence))+(remote==null?ThiefArts.Rank("deepwell")*15+ThiefArts.Rank("meditation")*10:0);
            combat.PhysicalBonus=PhysicalDamage(Own(Attribute.Strength));
            combat.FinesseBonus=FinesseDamage(Own(Attribute.Dexterity));
            combat.SwingSpeed=AttackSpeed(Own(Attribute.Dexterity));
        }
    }
}
