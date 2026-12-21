using System.Collections.Generic;
using System.Linq;

// What a death in the dungeon costs (progression spec section 55), one rule for each kind of thing a character has.
// The defaults are the game's rules as they stand: falling costs the stat bonuses bought at the guild, and nothing else.
// Change a rule here and the camp return applies it. Equipment and carried loot are applied by RunManager on the way
// back to camp; the other kinds are kept and listed so their own systems can read the rule when one is decided.
public enum OnDeath { Kept, Lost }
public static class DeathRules
{
    public static OnDeath purchasedBonuses=OnDeath.Lost;
    public static OnDeath equipment=OnDeath.Kept;
    public static OnDeath carriedLoot=OnDeath.Kept;
    public static OnDeath attributes=OnDeath.Kept, skills=OnDeath.Kept, talents=OnDeath.Kept, masteries=OnDeath.Kept,
        crafting=OnDeath.Kept, identified=OnDeath.Kept, professions=OnDeath.Kept;
    public static void Reset()
    {
        purchasedBonuses=OnDeath.Lost;equipment=carriedLoot=OnDeath.Kept;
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
