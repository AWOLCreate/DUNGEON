using UnityEngine;

// Arts any character can learn as talents (ThiefLedger): backstabs, critical hits, grazes, hiding in shade, quiet
// steps, poison, heavier blows, a thicker hide. No preset owns them; a Thief preset only starts with daggers for them.
public static class ThiefArts
{
    public const float Critical=1.75f, CritBase=.04f, CritPerDex=.01f, CritCap=.35f;
    public const float GrazeTaken=.25f, Shade=.35f, HiddenSight=.55f, QuietSteps=.5f;
    public static readonly float[] BackstabScale={1,1.8f,2.2f,2.5f};
    // Tests set this: true gives every talent its full effect without learning it; false switches the arts off.
    public static bool? Force;
    static int T(string id)=>Force==true?ThiefLedger.Get(id).ranks:Force==false?0:ThiefLedger.Talent(id);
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
    // Everyone lands a critical hit now and then (4%). Dexterity adds to that only for a character who has learned
    // Critical Precision (spec section 3: no critical strike talents granted by Dexterity alone).
    public static float CritChance(int dex)=>Mathf.Min(CritCap,CritBase+(T("blade")>0?CritPerDex*Mathf.Max(0,dex):0)+T("blade")*.03f+T("surgical")*.02f);
    static int Dex=>ThiefLedger.Attribute(CharacterStats.Attribute.Dexterity);

    // Called for each of the local player's weapon blows, after gear effects.
    public static int Strike(CombatController c,Health target,int amount)
    {
        LastBlow="";
        if(!c || !target || !target.TryGetComponent<MonsterBrain>(out var foe))return amount;
        bool dagger=c.Weapon && c.Weapon.weapon==WeaponClass.Dagger;
        int stab=T("backstab");
        bool back=dagger && stab>0 && AbilityCaster.Unaware(foe);
        bool crit=back || Roll()<CritChance(Dex);
        float scale=(back?BackstabScale[stab]:1)*(crit?Critical+T("surgical")*.1f:1)*(1+T("brawler")*.05f+T("holystrike")*.04f)*Mastery(c.Weapon)*Spellblade(c)*Professions.CurseDealt(c);
        Professions.Venomed(target);
        LastBlow=back?"Backstab":crit?"Critical":"";
        if(LastBlow!="")c.Announce(LastBlow+"!");
        ThiefLedger.Deed(back?"backstab":crit?"critical":"");
        int venom=T("venom");
        if(dagger && venom>0 && Roll()<.05f+venom*.1f)StatusBearer.Apply(target,StatusKind.Poisoned,1+venom*.25f);
        return Mathf.Max(1,Mathf.RoundToInt(amount*scale));
    }
    // Called for each blow that reaches the local player.
    public static int Graze(CombatController c,int amount)
    {
        if(amount<=1 || !c || Me==null || c.gameObject!=Me.gameObject)return amount;
        amount=Mathf.Max(1,Mathf.RoundToInt(amount*Professions.CurseTaken(c)));
        int hide=T("hide");
        if(hide>0)amount=Mathf.Max(1,Mathf.RoundToInt(amount*(1-hide*.05f)));
        if(c.Guarding && T("bulwark")+T("unbreakable")>0)amount=Mathf.Max(1,Mathf.RoundToInt(amount*(1-T("bulwark")*.08f-T("unbreakable")*.06f)));
        if(T("martyr")>0 && c.TryGetComponent<Health>(out var life) && life.CurrentHealth<life.maxHealth/3f)amount=Mathf.Max(1,Mathf.RoundToInt(amount*(1-T("martyr")*.1f)));
        int slip=T("evasion");
        if(slip<=0 || !Light(c) || Roll()>=.02f+slip*.06f)return amount;
        c.Announce("Grazed");
        return Mathf.Max(1,Mathf.RoundToInt(amount*GrazeTaken));
    }
    // Low and in shade, with Shadowed: how far eyes reach the point, scaled.
    public static float Concealment(Vector3 at)
    {
        int shadow=T("shadow");
        if(shadow<=0)return 1;
        var me=Me;
        if(!me || (me.transform.position-at).sqrMagnitude>1)return 1;
        return Hidden(me)?HiddenSight-(shadow-1)*.08f:1;
    }
    public static bool Hidden(PlayerAttack me)
    {
        var body=me?me.GetComponent<StarterAssets.FirstPersonController>():null;
        return body && body.IsLow && LightProbe.At(me.transform.position+Vector3.up)<Shade;
    }
    // Fence's Friend: what the local player turns in at the guild pays 5% more per rank.
    public static float Fence(Inventory bag){var me=Me;return bag && me && bag.gameObject==me.gameObject?1+T("fence")*.05f:1;}
    // Devotion: divine abilities and healing.
    public static float Devotion=>1+T("devout")*.05f+T("vigil")*.04f;
    public static float Martial=>T("discipline")*.05f+(T("holystrike")>0?CharacterStats.DivinePower(CharacterStats.Points(CharacterStats.Attribute.Faith))*.25f:0);
    // Spellblade: swords and daggers bite harder while more than half the mana is left.
    public static float Spellblade(CombatController c)=>T("spellblade")>0 && c.Weapon && c.Weapon.weapon is WeaponClass.Sword or WeaponClass.Dagger && c.Mana>c.MaxMana*.5f?1+T("spellblade")*.05f:1;
    // Field Physician: healing the local player receives.
    public static float Physician(Health h){var me=Me;return me && h && h.gameObject==me.gameObject?1+T("physician")*.08f:1;}
    // Expert Carver: how much likelier rare parts come away.
    public static float Carver=>1+T("carver")*.15f;
    public static float Arcane=>T("arcanist")*.05f;
    // With Shadowed, the local player's own steps are half as loud.
    public static float Hush(Transform source,NoiseKind kind)
    {
        if(T("shadow")<=0 || !source || kind is not (NoiseKind.Sneak or NoiseKind.Footstep or NoiseKind.Landing))return 1;
        var me=Me;
        return me && source==me.transform?QuietSteps:1;
    }
    public static int Rank(string id)=>T(id);
    // Weapon masteries: each weapon family has its own talent.
    public static float Mastery(ItemDefinition w)=>!w?1:w.weapon switch{
        WeaponClass.Sword=>1+T("swordsman")*.06f,
        WeaponClass.Mace or WeaponClass.Hammer or WeaponClass.Axe=>1+T("crusher")*.07f,
        WeaponClass.Polearm=>1+T("spearman")*.06f,
        WeaponClass.Greatsword=>1+T("greatblade")*.07f,
        _=>1};
    // Marksman: the local player's arrows.
    public static int Arrow(Transform from,int damage){var me=Me;return me && from==me.transform?Mathf.RoundToInt(damage*(1+T("marksman")*.08f)):damage;}
    // Prospector: how many come from one lump.
    public static int Ore(){int p=T("prospector");return p>0 && Roll()<p*.15f?2:1;}
    // Haggler: the armourer's price.
    public static float Haggle=>1-T("haggler")*.05f;
    // Night Eyes: the faint light around the player reaches further.
    public static float NightEyes=>T("nighteyes");
}
