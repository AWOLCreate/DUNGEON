using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Progression spec sections 43, 54, 55 and 64 for the armory share: tooltips from the gameplay numbers, carrying
// capacity from Constitution, durability that survives saving, death rules, and no second kit after a death.
//   Unity -batchmode -executeMethod PhaseIIITest.Persist     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Persist()=>Begin("persist",CombatLabBuild.Scene);
    const string PersistStore="Dungeon.PersistCheck.Character";
    static IEnumerator PersistRun()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore(PersistStore);CharacterSkills.ResetCharacter();StartingArmory.Forget();StartingArmory.Enabled=true;
        try{var run=PersistSteps();while(run.MoveNext())yield return run.Current;}
        finally{DeathRules.Reset();StartingArmory.Forget();CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    static IEnumerator PersistSteps()
    {
        // Death rules: the rule in force, then each kind by itself from the older one.
        DeathRules.Reset();
        Check(DeathRules.purchasedBonuses==OnDeath.Lost && DeathRules.equipment==OnDeath.Lost && DeathRules.carriedLoot==OnDeath.Lost && DeathRules.caravanCargo==OnDeath.Lost && DeathRules.gold==OnDeath.Kept &&
              new[]{DeathRules.attributes,DeathRules.skills,DeathRules.talents,DeathRules.masteries,DeathRules.crafting,DeathRules.identified,DeathRules.professions}.All(r=>r==OnDeath.Kept),
              "by default a death costs everything worn, carried and loaded, and the purchased bonuses, never gold or what was learned");
        DeathRules.everything=false;DeathRules.Reset();
        var sword=Resources.Load<ItemDefinition>("Armory/ArmoryIronSword");var ore=Resources.Load<ItemDefinition>("Loadout/Ore");
        List<LootItemData> Pack(){var a=sword.Create();a.equipped=true;return new List<LootItemData>{a,ore.Create(5)};}
        var pack=Pack();
        Check(DeathRules.Apply(pack)=="" && pack.Count==2,"by the older rule a death takes no items");
        DeathRules.equipment=OnDeath.Lost;pack=Pack();string lost=DeathRules.Apply(pack);
        Check(pack.Count==1 && pack[0].definition==ore && lost.Contains("equipment"),$"set to lose equipment, a death takes the worn gear only ({lost})");
        DeathRules.Reset();DeathRules.carriedLoot=OnDeath.Lost;pack=Pack();lost=DeathRules.Apply(pack);
        Check(pack.Count==1 && pack[0].definition==sword && lost.Contains("carried"),$"set to lose loot, a death takes what was carried and leaves the worn gear ({lost})");
        DeathRules.Reset();

        // Durability is kept with the item through saving and copying.
        var worn=sword.Create();worn.wear=37.5f;
        var back=JsonUtility.FromJson<LootItemData>(JsonUtility.ToJson(worn));
        Check(Mathf.Approximately(back.wear,37.5f) && Mathf.Approximately(worn.Clone().wear,37.5f),"durability is saved and copied with the item");

        // Constitution raises how much can be carried, and the Armory's limit with it.
        bag.ClearItems();yield return null;
        CharacterSkills.AwardCampaign("persist-check",12,out _);
        for(int i=0;i<3;i++)yield return null;
        float before=bag.MaxWeight;
        CharacterSkills.Allocate(new[]{0,0,0,0,0,0,6},out _);
        for(int i=0;i<5;i++)yield return null;
        float after=bag.MaxWeight;
        var plate=StartingArmory.Outfit("IronPlate").Select(d=>d.name).Concat(new[]{"ArmoryIronMace"}).ToList();
        var kit=new StartingArmory.Kit{items=plate};
        Check(after>before+5 && StartingArmory.Problems(kit,after).Count==0 && StartingArmory.Problems(kit,kit.Weight-1).Any(s=>s.StartsWith("Too heavy")),
            $"Constitution raises the carry limit ({before:0.#} lb to {after:0.#} lb) and the Armory measures against it");

        // The kit, then the tooltip in the pack says what combat uses.
        StartingArmory.Begin();
        Check(StartingArmory.Claim(new StartingArmory.Kit{items=new(){"ArmoryIronSword","ArmoryWoodenBow"}},bag,out var said),"a sword and a spare bow: "+said);
        for(int i=0;i<10;i++)yield return null;
        Check(bag.items.Any(i=>i.definition && i.definition.id=="dungeon.Arrow" && i.quantity==10),"the bow comes with ten arrows");
        var held=bag.Gear(GearSlot.MainHand);
        string brief=WeaponScaling.Brief(held,bag);
        float fight=held.definition.damage+c.AttributeDamage;
        Check(brief.Contains($"Weapon damage {fight:0.0}") && brief.Contains($"Durability {held.definition.durability}/{held.definition.durability}"),$"the pack shows the damage combat uses and the condition ({brief.Replace("\n"," / ")}; combat {fight:0.0})");
        held.wear=held.definition.durability*.5f;
        Check(WeaponScaling.Brief(held,bag).Contains($"Durability {held.definition.durability/2}/"),"worn gear shows its condition");

        // What a death hands back: the kit as it was taken, worn, whole and worth nothing to the guild.
        var again=StartingArmory.DayOneGear();
        Check(again.Count==3 && again.Any(i=>i.definition.name=="ArmoryIronSword" && i.equipped) && again.Any(i=>i.definition.name=="ArmoryWoodenBow" && !i.equipped) && again.Any(i=>i.definition.id=="dungeon.Arrow" && i.quantity==10) && again.All(i=>i.value==0 && i.wear==0),"after a death the same kit comes back: "+string.Join(", ",again.Select(i=>i.itemName+(i.equipped?" (worn)":"")+" x"+i.quantity)));

        // A death, whatever it costs, never opens the Armory again.
        DeathRules.equipment=OnDeath.Lost;
        var saved=bag.items.Select(i=>i.Clone()).ToList();DeathRules.Apply(saved);
        DeathRules.Reset();
        string refused="";bool still=StartingArmory.Claimed;
        Check(still && !StartingArmory.Claim(new StartingArmory.Kit{items=new(){"ArmoryIronSword"}},bag,out refused),$"after a death the starting kit cannot be taken again ({refused})");
        // The death branch on the way back to camp reads the rules (RunManager).
        var run=System.IO.File.ReadAllText("Assets/Scripts/RunManager.cs");
        DeathRules.everything=true;DeathRules.Reset();
        Check(run.Contains("TakeDeathCosts(") && System.IO.File.ReadAllText("Assets/Scripts/DeathReturn.cs").Contains("DeathRules.Apply(savedItems)") && run.Contains("DeathRules.purchasedBonuses == OnDeath.Lost) ResetPersistentStatBonuses"),"the return to camp after a death applies the rules");
    }
}
