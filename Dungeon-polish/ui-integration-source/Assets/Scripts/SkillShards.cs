using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Rare physical shards that teach one ability. Found in the dungeon, they teach nothing until carried out
// and redeemed at the guild; one lost with the pack on a failed expedition is gone.
public static class SkillShards
{
    static ItemDefinition[] all;
    public static IReadOnlyList<ItemDefinition> All=>all??=Resources.LoadAll<ItemDefinition>("Loadout/Shards").Where(d=>AbilityLibrary.Get(d.teaches)!=null).OrderBy(d=>d.id).ToArray();
    public static ItemDefinition For(string ability)=>All.FirstOrDefault(d=>d.teaches==ability);
    public static bool IsShard(LootItemData item)=>item!=null && item.definition && !string.IsNullOrEmpty(item.definition.teaches);
    // Shards a dungeon may hold: never the three starting abilities, never one that cannot be learned.
    public static ItemDefinition Pick(System.Random rng)
    {
        var pool=All.Where(d=>{var a=AbilityLibrary.Get(d.teaches);return a.unavailable==null && a.price>0;}).ToList();
        return pool.Count==0?null:pool[rng.Next(pool.Count)];
    }
    // Rare creature reward: the chance that carving one in the dungeon also yields a shard. Stronger creatures carry more.
    public static float CarveChance(Tribe tribe)=>tribe==Tribe.Brute?.08f:tribe==Tribe.Hound?.03f:.015f;
    public static ItemDefinition FromCreature(Tribe tribe,float roll,System.Random rng)=>roll<CarveChance(tribe)?Pick(rng):null;
    // The undercroft below a gallery is the dungeon's hidden level: a shard is sometimes tucked under the head of its stair.
    public const float UndercroftChance=.3f;
    public static readonly Vector3 UndercroftSpot=new(7.65f,-3.3f,2.86f);
    public static bool AtGuild=>SceneManager.GetActiveScene().name=="GuildScene";
    public static bool Redeem(Inventory bag,int index,out string message)
    {
        message="";
        if(!bag || index<0 || index>=bag.items.Count || !IsShard(bag.items[index])){message="No shard.";return false;}
        if(!AtGuild){message="Shards are redeemed at the guild, once you are out of the dungeon.";return false;}
        var item=bag.items[index];
        var ability=AbilityLibrary.Get(item.definition.teaches);
        // A duplicate is never consumed silently: the player is told and chooses to sell it instead.
        if(CharacterSkills.Knows(ability.id)){message=$"You already know {ability.displayName}. Sell the shard instead.";return false;}
        // A guest's pack is the host's to change: it takes the shard and answers, and the guest learns then.
        if(DungeonParty.Guest)return DungeonParty.Ask("redeem",index,out message);
        if(!bag.Remove(index,1)){message="The shard could not be taken from the pack.";return false;}
        if(!CharacterSkills.Learn(ability.id,out message))
        {
            bag.AddItem(item.definition.Create());
            return false;
        }
        message="The shard dissolves. "+message;
        return true;
    }
    public static bool SellDuplicate(Inventory bag,int index,out string message)
    {
        message="";
        if(!bag || index<0 || index>=bag.items.Count || !IsShard(bag.items[index])){message="No shard.";return false;}
        if(!AtGuild){message="Sell shards at the guild.";return false;}
        var item=bag.items[index];
        int worth=item.definition.value;
        if(DungeonParty.Guest)return DungeonParty.Ask("sellshard",index,out message);
        if(!bag.Remove(index,1)){message="The shard could not be taken from the pack.";return false;}
        bag.AddGold(worth);
        message=$"Sold {item.definition.displayName} for {worth} gold.";
        return true;
    }
}
