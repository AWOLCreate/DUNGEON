using System.Collections.Generic;

// What a death in the dungeon costs (progression spec section 55), one rule for each kind of thing a character has.
// The rule since December 22, 2026: a death in the dungeon always costs everything worn and carried, and the caravan's cargo
// when no one else makes it back; the character wakes at camp in the gear chosen on the first day (StartingArmory.DayOneGear).
// Gold is kept, and so is everything learned. As before, the stat bonuses bought at the guild go too.
// `everything` is the one switch back to the older rule (only the bought bonuses go; the pack is a high-stakes wager). Each
// kind can also be set by itself. RunManager applies them on the way back to camp (DeathReturn.cs).
public enum OnDeath { Kept, Lost }
public static class DeathRules
{
    public static bool everything=true;
    public static OnDeath purchasedBonuses=OnDeath.Lost;
    public static OnDeath equipment=OnDeath.Lost;
    public static OnDeath carriedLoot=OnDeath.Lost;
    // Only when no one of the party makes it back alive; alone, that is every death.
    public static OnDeath caravanCargo=OnDeath.Lost;
    public static OnDeath gold=OnDeath.Kept;
    // The first day's gear is handed out again after a death that took the worn gear.
    public static bool startingGear=true;
    public static OnDeath attributes=OnDeath.Kept, skills=OnDeath.Kept, talents=OnDeath.Kept, masteries=OnDeath.Kept,
        crafting=OnDeath.Kept, identified=OnDeath.Kept, professions=OnDeath.Kept;
    public static void Reset()
    {
        purchasedBonuses=OnDeath.Lost;
        equipment=carriedLoot=caravanCargo=everything?OnDeath.Lost:OnDeath.Kept;
        gold=OnDeath.Kept;startingGear=true;
        attributes=skills=talents=masteries=crafting=identified=professions=OnDeath.Kept;
    }
    // Takes what a death costs from the carried items; returns a line for the camp summary, or empty.
    public static string Apply(List<LootItemData> items)
    {
        if(items==null)return "";
        int gear=0,loot=0;
        for(int i=items.Count-1;i>=0;i--)
        {
            var it=items[i];
            if(it==null)continue;
            bool worn=it.equipped;
            if(worn && equipment==OnDeath.Lost){items.RemoveAt(i);gear++;}
            else if(!worn && carriedLoot==OnDeath.Lost){items.RemoveAt(i);loot+=it.quantity;}
        }
        var parts=new List<string>();
        if(gear>0)parts.Add($"{gear} piece(s) of equipment");
        if(loot>0)parts.Add($"{loot} carried item(s)");
        return string.Join(" and ",parts);
    }
}
