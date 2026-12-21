using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Unidentified finds and the Identify skill (spec section 26).
// An enchanted thing found in a chest comes veiled: plain name, no enchantment and no effect.
// Identify is a learned utility skill (ThiefLedger "identify", discovered first, then learned; INT alone never grants it).
// Using it is deliberate: pick one find in the Talents screen, study it for 3 seconds (less with Rapid Analysis) at
// 15 mana. Being hit breaks the study. Success depends on Intelligence, Artifact Expertise and Relic Identification
// against the find's difficulty (its grade). A near miss reveals the name but not the enchantment (partial).
// Without the skill the guild's appraiser identifies for gold.
public static class ItemLore
{
    public const float Mana=15,Seconds=3,CurseShare=.3f,DecipherMana=10,DecipherSeconds=4;
    public static LootItemData Veil(LootItemData item)
    {
        if(item==null || item.unknown || string.IsNullOrEmpty(item.enchant) || !item.definition)return item;
        item.hiddenEnchant=item.enchant;item.hiddenName=item.itemName;
        item.enchant="";item.itemName="Unidentified "+item.definition.displayName;
        item.unknown=true;
        // Three finds in ten carry a curse, hidden like the rest.
        if(Random.value<CurseShare)Professions.Curse(item,Professions.Curses[Random.Range(0,Professions.Curses.Length)]);
        return item;
    }
    public static bool Identify(LootItemData item)
    {
        if(item==null || !item.unknown)return false;
        item.enchant=item.hiddenEnchant;item.itemName=string.IsNullOrEmpty(item.hiddenName)?item.itemName:item.hiddenName;
        item.hiddenEnchant="";item.hiddenName="";item.unknown=false;
        return true;
    }
    // Partly known: the true name shows, the enchantment stays hidden and asleep.
    public static bool Partial(LootItemData item)=>item!=null && item.unknown && !item.itemName.StartsWith("Unidentified ");
    public static float Chance(LootItemData item)
    {
        if(item==null)return 0;
        float c=.45f+.05f*(ThiefLedger.Attribute(CharacterStats.Attribute.Intelligence)-6)+.12f*ThiefLedger.Talent("artifact")-.08f*item.grade;
        if(ThiefLedger.Has("relic") && item.grade>=2)c+=.2f;
        return Mathf.Clamp(c,.05f,.95f);
    }
    public static float Duration=>Seconds*(1-ThiefLedger.Talent("rapid")/3f);
    public static int GuildFee(LootItemData item)=>item==null?0:25+15*Mathf.Max(0,item.grade);
    public static bool AtGuild=>SceneManager.GetActiveScene().name=="GuildScene";

    // The study under way.
    public static LootItemData Studying {get;private set;}
    public static float Progress=>Studying==null?0:Mathf.Clamp01((Time.time-began)/Mathf.Max(.1f,length));
    static float began,length,health;static Inventory pack;
    public static bool Reading {get;private set;}
    // Deciphering an ancient tablet: the same kind of study, with the Decipher skill.
    public static bool BeginDecipher(CombatController me,Inventory bag,LootItemData tablet,out string message)
    {
        message="";
        if(!ThiefLedger.Has("decipher")){message="Reading the old script takes the Decipher skill.";return false;}
        if(tablet==null || !tablet.definition || tablet.definition.id!=Professions.Tablet){message="Nothing to decipher.";return false;}
        if(Studying!=null){message="Already studying "+Studying.itemName+".";return false;}
        if(!me || !me.SpendMana(DecipherMana)){message=$"Deciphering needs {DecipherMana:0} mana.";return false;}
        Studying=tablet;pack=bag;began=Time.time;length=DecipherSeconds*(1-ThiefLedger.Talent("rapid")/3f);Reading=true;
        health=me.TryGetComponent<Health>(out var life)?life.CurrentHealth:0;
        message="Reading "+tablet.itemName+"...";
        return true;
    }
    public static bool Begin(CombatController me,Inventory bag,LootItemData item,out string message)
    {
        message="";
        if(!ThiefLedger.Has("identify")){message="Identifying takes the Identify skill. The guild's appraiser does it for gold.";return false;}
        if(item==null || !item.unknown){message="Nothing to identify.";return false;}
        if(Studying!=null){message="Already studying "+Studying.itemName+".";return false;}
        if(!me || !me.SpendMana(Mana)){message=$"Identify needs {Mana:0} mana.";return false;}
        Studying=item;pack=bag;began=Time.time;length=Duration;Reading=false;
        health=me.TryGetComponent<Health>(out var life)?life.CurrentHealth:0;
        message=$"Studying {item.itemName}...";
        return true;
    }
    // Called every frame by the Talents screen's owner. Returns a message when the study ends.
    public static string Tick(CombatController me,float roll=-1)
    {
        if(Studying==null)return null;
        if(me && me.TryGetComponent<Health>(out var life) && life.CurrentHealth<health){var lost=Studying;Studying=null;return "The study of "+lost.itemName+" was broken.";}
        if(Time.time-began<length && roll<0)return null;
        var item=Studying;Studying=null;
        float r=roll<0?Random.value:roll;
        return Reading?Professions.Deciphered(pack,item,r):Resolve(item,pack,r);
    }
    public static string Resolve(LootItemData item,Inventory bag,float roll)
    {
        float c=Chance(item);
        string message;
        if(roll<c){Identify(item);ThiefLedger.Deed("identify");message="Identified: "+item.itemName+(string.IsNullOrEmpty(item.enchant)?"":" ("+item.enchant+")")+".";
            // A curse shows on a clear success, or always with Curse Detection.
            if(!string.IsNullOrEmpty(item.curse) && (ThiefLedger.Has("cursedetect") || roll<c-.2f)){Professions.Reveal(item);message+=" It is cursed: "+Professions.CurseText(item.curse)+".";}
            else if(!string.IsNullOrEmpty(item.curse))message+=" Something about it still feels wrong.";}
        else if(roll<c+.25f && !Partial(item)){item.itemName=item.hiddenName;message=$"Partly identified: it is {item.itemName}, but what sleeps in it escapes you.";}
        else message="It keeps its secret. Study it again.";
        if(bag)bag.Refresh();
        return message;
    }
    public static bool Appraiser(Inventory bag,LootItemData item,out string message)
    {
        message="";
        if(!AtGuild){message="The appraiser works at the guild.";return false;}
        if(!bag || item==null || !item.unknown){message="Nothing to identify.";return false;}
        int fee=GuildFee(item);
        if(!bag.SpendGold(fee)){message=$"The appraiser asks {fee} gold.";return false;}
        Identify(item);Professions.Reveal(item);bag.Refresh();
        message=$"The appraiser identifies it for {fee} gold: {item.itemName}."+(string.IsNullOrEmpty(item.curse)?"":" "+Professions.CurseText(item.curse)+".");
        return true;
    }
    // Appraise (a utility skill): what the pack would fetch at the guild.
    public static int Appraise(Inventory bag)=>bag?Mathf.RoundToInt(bag.items.Sum(i=>i.TotalValue)*ThiefArts.Fence(bag)):0;
}
