using System.Linq;

// Unidentified finds (the person's example: Identify, an Intelligence talent, reveals rare unknown items).
// An enchanted thing found in a chest comes veiled: plain name, no enchantment and no effect, until a character
// with the Identify talent (ThiefLedger, INT 6) identifies it from the Talents screen.
public static class ItemLore
{
    public static LootItemData Veil(LootItemData item)
    {
        if(item==null || item.unknown || string.IsNullOrEmpty(item.enchant) || !item.definition)return item;
        item.hiddenEnchant=item.enchant;item.hiddenName=item.itemName;
        item.enchant="";item.itemName="Unidentified "+item.definition.displayName;
        item.unknown=true;
        return item;
    }
    public static bool Identify(LootItemData item)
    {
        if(item==null || !item.unknown)return false;
        item.enchant=item.hiddenEnchant;item.itemName=string.IsNullOrEmpty(item.hiddenName)?item.itemName:item.hiddenName;
        item.hiddenEnchant="";item.hiddenName="";item.unknown=false;
        ThiefLedger.Deed("identify");
        return true;
    }
    public static int IdentifyAll(Inventory bag,out string message)
    {
        message="";
        if(!bag){message="No pack.";return 0;}
        if(!ThiefLedger.Has("identify")){message="Identifying takes the Identify talent (INT 6).";return 0;}
        var found=bag.items.Where(i=>i.unknown).ToList();
        foreach(var i in found)Identify(i);
        if(found.Count>0)bag.Refresh();
        message=found.Count>0?"Identified: "+string.Join(", ",found.Select(i=>i.itemName)):"Nothing to identify.";
        return found.Count;
    }
}
