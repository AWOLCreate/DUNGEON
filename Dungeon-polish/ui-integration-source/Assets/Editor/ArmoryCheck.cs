using System.Collections;
using System.Linq;
using UnityEngine;

// Progression spec section 61 (and 30, 35 to 37, 53): the Starting Armory. Runs on scratch characters only.
//   Unity -batchmode -executeMethod PhaseIIITest.Armory     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Armory()=>Begin("armory",CombatLabBuild.Scene);
    const string ArmoryStore="Dungeon.ArmoryCheck.Character",LegacyStore="Dungeon.ArmoryCheck.Legacy";
    static StartingArmory.Kit KitOf(string skill,params string[] names)=>new(){items=names.ToList(),skill=skill};
    static IEnumerator ArmoryRun()
    {
        string was=CharacterSkills.StorageKey;
        try{var run=ArmorySteps();while(run.MoveNext())yield return run.Current;}
        finally
        {
            foreach(var s in new[]{ArmoryStore,LegacyStore}){CharacterSkills.UseStore(s);StartingArmory.Forget();CharacterSkills.ResetCharacter();}
            CharacterSkills.UseStore(was);StartingArmory.Enabled=true;
        }
    }
    static IEnumerator ArmorySteps()
    {
        StartingArmory.Enabled=true;
        float carry=bag.MaxWeight-bag.currentWeight;
        // Rules, without a character.
        foreach(StartingPreset p in new[]{StartingPreset.Knight,StartingPreset.Mage,StartingPreset.Priest,StartingPreset.Thief})
        {
            var k=StartingArmory.Suggest(p);var problems=StartingArmory.Problems(k,50);
            Check(problems.Count==0 && k.Cost<=StartingArmory.Budget,$"the {p} suggestion is a valid kit: {k.Cost} credits, {k.Weight:0.#} lb{(problems.Count>0?" - "+string.Join("; ",problems):"")}");
        }
        var over=KitOf(null,"ArmoryIronGreatsword","ArmoryIronPlateChest","ArmoryIronPlateLegs","ArmoryIronPlateHead");
        Check(StartingArmory.Problems(over,50).Any(s=>s.StartsWith("Over budget")),$"over the budget is refused ({over.Cost} of {StartingArmory.Budget})");
        Check(StartingArmory.Problems(KitOf(null,"ArmoryIronGreatsword","ArmoryWoodenShield"),50).Any(s=>s.Contains("both hands")),"a shield with a two-handed weapon is refused");
        Check(StartingArmory.Problems(KitOf(null,"ArmoryLeatherChest","ArmoryPaddedChest"),50).Any(s=>s.Contains("Two pieces")),"two chest pieces are refused");
        Check(StartingArmory.Problems(KitOf(null,"ArmoryIronDagger","ArmoryIronSword","ArmoryIronSpear"),50).Any(s=>s.Contains("two weapons")),"three weapons are refused; a spare is allowed");
        Check(StartingArmory.Problems(KitOf(null,"ArmoryIronDagger","ArmoryIronSword"),50).Count==0,"a weapon and a spare weapon are allowed");
        Check(StartingArmory.Problems(KitOf(null,"ArmoryIronPlateChest","ArmoryIronPlateLegs"),10).Any(s=>s.StartsWith("Too heavy")),"a kit heavier than the character can carry is refused");
        Check(StartingArmory.Problems(KitOf("whirlwind","ArmoryIronSword"),50).Any(s=>s.Contains("skill")),"an advanced skill cannot be chosen at the start");
        var heavy=ScriptableObject.CreateInstance<ItemDefinition>();heavy.needStrength=99;
        Check(!Inventory.MeetsNeeds(heavy) && Inventory.MeetsNeeds(Resources.Load<ItemDefinition>("Armory/ArmoryIronSword")),"an item's attribute requirement is enforced; the Iron Sword asks none");
        // QA L2: requirements are attribute values (base 4 plus points), met at the start only by spending points on them.
        var great=Resources.Load<ItemDefinition>("Armory/ArmoryIronGreatsword");var pend=new int[CharacterStats.Count];pend[(int)CharacterStats.Attribute.Strength]=3;
        Check(great.needStrength>CharacterStats.Base && great.needStrength<=CharacterStats.Base+3 && !Inventory.MeetsNeeds(great) && Inventory.MeetsNeeds(great,pend) && StartingArmory.Problems(KitOf(null,"ArmoryIronGreatsword"),50).Any(s=>s.Contains("needs")),
            $"the greatsword asks for {great.needStrength} Strength: refused at the base 4, met with the 3 start points in Strength");
        Check(StartingArmory.Offered.Where(d=>d.needStrength>0 || d.needDexterity>0).All(d=>d.needStrength<=CharacterStats.Base+3 && d.needDexterity<=CharacterStats.Base+3),"no Armory item asks for more than a new character can reach");
        var none=KitOf(null);
        Check(StartingArmory.Problems(none,50).Count==0 && StartingArmory.Notes(none,50).Any(s=>s.Contains("not kept")),"nothing at all is allowed, and unspent credits are said to be lost, not turned into gold");
        Check(StartingArmory.Notes(KitOf("shield_bash","ArmoryIronSword"),50).Any(s=>s.Contains("shield")) && StartingArmory.Notes(KitOf(null,"ArmoryWoodenBow"),50).Any(s=>s.Contains("arrows")),"the screen warns when a chosen skill or weapon lacks what it needs");
        var viable=new[]{
            KitOf(null,"ArmoryIronSword","ArmoryWoodenShield","ArmoryLeatherChest","ArmoryLeatherLegs"),
            KitOf(null,"ArmoryIronSpear","ArmoryChainmailChest"),
            KitOf(null,"ArmoryWoodenBow","Arrow","ArmoryIronDagger","ArmoryLeatherChest","ArmoryLeatherFeet"),
            KitOf(null,"ArmoryApprenticeStaff","ArmoryApprenticeChest","ArmoryApprenticeLegs","ArmoryPaddedHead"),
            KitOf(null,"ArmoryIronMace","ArmoryIronPlateChest","ArmoryIronPlateHead"),
            KitOf(null,"ArmoryTravelerChest","ArmoryTravelerFeet","ArmoryIronDagger")};
        Check(viable.All(k=>StartingArmory.Problems(k,50).Count==0),"many different kits fit the budget: "+string.Join(" | ",viable.Select(k=>$"{k.Cost} cr {k.Weight:0.#} lb")));

        // A new character: the preset suggests and grants no gear; the kit is granted once.
        CharacterSkills.UseStore(ArmoryStore);CharacterSkills.ResetCharacter();StartingArmory.Forget();
        bag.ClearItems();yield return null;
        Check(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var chose) && bag.items.Count(i=>i!=null && i.definition)==0 && !StartingArmory.Claimed,$"choosing a preset no longer hands out gear; the Armory is open ({chose})");
        bool knewBash=CharacterSkills.Knows("shield_bash");
        // QA H2: the preset only suggests; it teaches nothing, so the Armory's skill choice is open and suggests the preset's skill.
        Check(!AbilityLibrary.All.Any(a=>CharacterSkills.Knows(a.id)) && StartingArmory.Suggest(StartingPreset.Knight).skill=="shield_bash","a preset teaches no skill when the Armory is on; the Armory suggests Shield Bash and lets it be changed");
        var kit=KitOf(null,"ArmoryIronSword","ArmoryWoodenShield","ArmoryLeatherChest","ArmoryLeatherLegs","ArmoryIronDagger","Arrow");
        float w0=bag.currentWeight;
        bool got=StartingArmory.Claim(kit,bag,out var said);
        for(int i=0;i<10;i++)yield return null;
        Check(got,"the kit is claimed: "+said);
        var names=bag.items.Where(i=>i!=null && i.definition).Select(i=>i.definition.name).OrderBy(n=>n).ToList();
        Check(names.SequenceEqual(kit.items.OrderBy(n=>n)),"exactly the chosen items are granted: "+string.Join(", ",names));
        Check(bag.Gear(GearSlot.MainHand)?.definition.name=="ArmoryIronSword" && bag.Gear(GearSlot.OffHand)?.definition.name=="ArmoryWoodenShield" &&
              bag.Gear(GearSlot.Chest)?.definition.name=="ArmoryLeatherChest" && bag.Gear(GearSlot.Legs)?.definition.name=="ArmoryLeatherLegs" &&
              !bag.items.First(i=>i.definition.name=="ArmoryIronDagger").equipped,"the sword is in hand, the shield on the arm, the armor worn, the daggers carried spare");
        Check(Mathf.Abs(bag.currentWeight-w0-kit.Weight)<.01f && bag.items.All(i=>i.wear==0),$"carried weight counts each item once ({bag.currentWeight-w0:0.##} lb for a {kit.Weight:0.##} lb kit) and everything starts unworn");
        Check(bag.items.First(i=>i.definition.name=="Arrow").quantity==20,"arrows come as a bundle of twenty");
        Check(knewBash==CharacterSkills.Knows("shield_bash") && !CharacterSkills.Knows("power_strike"),"gear teaches nothing: a shield does not teach Shield Bash");
        int count=bag.items.Count;
        Check(!StartingArmory.Claim(kit,bag,out var again) && bag.items.Count==count,$"a second claim gives nothing ({again})");
        CharacterSkills.UseStore(LegacyStore);CharacterSkills.UseStore(ArmoryStore);
        Check(StartingArmory.Claimed && !StartingArmory.Claim(kit,bag,out _) && bag.items.Count==count,"after the character is loaded again, the kit cannot be claimed again");

        // A character who started before the Armory already had a preset's kit: they never get a second.
        CharacterSkills.UseStore(LegacyStore);CharacterSkills.ResetCharacter();StartingArmory.Forget();
        StartingArmory.Enabled=false;bag.ClearItems();yield return null;
        CharacterSkills.ChoosePreset(StartingPreset.Mage,bag,out _);
        StartingArmory.Enabled=true;
        string legacy="";bool claimedBefore=StartingArmory.Claimed;
        Check(claimedBefore && !StartingArmory.Claim(KitOf(null,"ArmoryIronSword"),bag,out legacy),$"an existing character with a preset kit counts as claimed ({legacy})");

        // An explicitly chosen starting skill is learned; with none chosen, none is.
        CharacterSkills.ResetCharacter();StartingArmory.Begin();bag.ClearItems();yield return null;
        Check(StartingArmory.Claim(KitOf("power_strike","ArmoryIronBroadsword"),bag,out var learned) && CharacterSkills.Knows("power_strike") && CharacterSkills.Slot(0)=="power_strike",$"a chosen starting skill is learned and slotted ({learned})");
        CharacterSkills.ResetCharacter();StartingArmory.Begin();bag.ClearItems();yield return null;
        Check(StartingArmory.Claim(KitOf(null),bag,out var bare) && !AbilityLibrary.All.Any(a=>CharacterSkills.Knows(a.id)) && bag.items.Count(i=>i!=null && i.definition)==0,$"a character may set out with nothing and no skill ({bare})");
    }
}
