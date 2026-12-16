using UnityEngine;

// The Thief's way of fighting, for a character who began as a Thief (Art/PhaseX/Thief/PLAN.md).
// Backstabs: a dagger blow on a creature that has not noticed you, or from behind, lands far harder.
// Critical hits: a chance from Dexterity, sure on a backstab. Evasion: some blows that land only graze.
// Stealth: low and in shade, creatures see you from less far, and your steps are quieter.
public static class ThiefArts
{
    public const float Backstab=2.5f, Critical=1.75f, CritBase=.08f, CritPerDex=.01f, CritCap=.35f;
    public const float GrazeChance=.2f, GrazeTaken=.25f, Shade=.35f, HiddenSight=.55f, QuietSteps=.5f;
    // Tests set this to try the Thief without choosing a preset on the real character.
    public static bool? Force;
    public static bool Active=>Force ?? CharacterSkills.Preset==StartingPreset.Thief;
    // What the last blow was, for the screen and for tests.
    public static string LastBlow="";
    public static System.Func<float> Roll=()=>Random.value;

    static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    static bool Light(CombatController c)
    {
        var bag=c?c.GetComponent<Inventory>():null;
        var chest=bag?bag.Gear(GearSlot.Chest):null;
        return chest==null || chest.definition==null || chest.definition.defense<=.08f;
    }
    public static float CritChance(int dex)=>Mathf.Min(CritCap,CritBase+CritPerDex*Mathf.Max(0,dex));
    static int Dex=>CharacterStats.Points(CharacterStats.Attribute.Dexterity)+10;

    // Called for each of the local player's weapon blows, after gear effects.
    public static int Strike(CombatController c,Health target,int amount)
    {
        LastBlow="";
        if(!Active || !c || !target || !target.TryGetComponent<MonsterBrain>(out var foe))return amount;
        bool dagger=c.Weapon && c.Weapon.weapon==WeaponClass.Dagger;
        bool back=dagger && AbilityCaster.Unaware(foe);
        bool crit=back || Roll()<CritChance(Dex)+ThiefLedger.Talent("blade")*.03f;
        float scale=(back?Backstab:1)*(crit?Critical:1);
        LastBlow=back?"Backstab":crit?"Critical":"";
        if(LastBlow!="" && c.TryGetComponent<CombatController>(out var me))me.Announce(LastBlow+"!");
        ThiefLedger.Deed(back?"backstab":crit?"critical":"");
        // Daggers sometimes carry poison; Venom makes it likelier.
        if(dagger && Roll()<.25f+ThiefLedger.Talent("venom")*.1f)StatusBearer.Apply(target,StatusKind.Poisoned,1+ThiefLedger.Talent("venom")*.25f);
        return Mathf.Max(1,Mathf.RoundToInt(amount*scale));
    }
    // Called for each blow that reaches the local Thief: in light armour, one in five only grazes.
    public static int Graze(CombatController c,int amount)
    {
        if(!Active || amount<=1 || !c || Me==null || c.gameObject!=Me.gameObject || !Light(c))return amount;
        if(Roll()>=GrazeChance+ThiefLedger.Talent("evasion")*.05f)return amount;
        c.Announce("Grazed");
        return Mathf.Max(1,Mathf.RoundToInt(amount*GrazeTaken));
    }
    // Low and in shade: how far eyes reach the point, scaled. Smoke and this do not compound below smoke.
    public static float Concealment(Vector3 at)
    {
        if(!Active)return 1;
        var me=Me;
        if(!me || (me.transform.position-at).sqrMagnitude>1)return 1;
        return Hidden(me)?HiddenSight-ThiefLedger.Talent("shadow")*.08f:1;
    }
    public static bool Hidden(PlayerAttack me)
    {
        var body=me?me.GetComponent<StarterAssets.FirstPersonController>():null;
        return body && body.IsLow && LightProbe.At(me.transform.position+Vector3.up)<Shade;
    }
    // Fence's Friend: what the local Thief turns in at the guild pays 5% more per rank.
    public static float Fence(Inventory bag){var me=Me;return bag && me && bag.gameObject==me.gameObject?1+ThiefLedger.Talent("fence")*.05f:1;}
    // The local Thief's own steps are half as loud.
    public static float Hush(Transform source,NoiseKind kind)
    {
        if(!Active || !source || kind is not (NoiseKind.Sneak or NoiseKind.Footstep or NoiseKind.Landing))return 1;
        var me=Me;
        return me && source==me.transform?QuietSteps:1;
    }
}
