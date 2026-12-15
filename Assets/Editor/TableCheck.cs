using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X section 184: what the destination menu says about each destination.
//   -executeMethod TableCheck.Run   prints "TABLE results N checks, M failures"
public static class TableCheck
{
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("TABLE FAIL "+what);}else Debug.Log("TABLE ok "+what);}
    public static void Run()
    {
        string g=GuildStanding.StorageKey,k=GuildContracts.StorageKey;
        GuildStanding.StorageKey="Dungeon.TableTest.Guild";GuildContracts.StorageKey="Dungeon.TableTest.Contracts";
        try
        {
            GuildStanding.ResetStanding();GuildContracts.Forget();
            var maps=DestinationDefinition.Charted();
            Ok(maps.Length>=2,$"charted destinations ({string.Join(", ",maps.Select(m=>m.title))})");
            foreach(var m in maps)
            {
                Ok(m.preview && !string.IsNullOrEmpty(m.description) && !string.IsNullOrEmpty(m.identity),$"{m.title}: artwork, description and resource identity");
                string shown=string.Join(" ",m.title,m.description,m.identity,m.danger,m.loot,ExpeditionTable.Access(m),ExpeditionTable.Word(m),ExpeditionTable.Contracts(m));
                Ok(!shown.ToLowerInvariant().Contains("colossus") && !shown.ToLowerInvariant().Contains("sovereign"),$"{m.title}: no word of a boss on the menu");
                Debug.Log($"TABLE menu {m.title}: {ExpeditionTable.Access(m)} | {ExpeditionTable.Word(m)} | {ExpeditionTable.Contracts(m)}");
            }
            var locked=maps.FirstOrDefault(m=>m.requiredRank>GuildRank.F);
            if(locked)
            {
                DestinationDefinition.IgnoreRank=false;
                Ok(!locked.Available(out _) && ExpeditionTable.Access(locked).StartsWith("Closed") && ExpeditionTable.Access(locked).Contains("rank"),$"a destination above your rank says why it is closed ({ExpeditionTable.Access(locked)})");
                PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",2000);
                bool open=locked.Available(out var why);
                Ok(open || why!="",$"with the rank it opens or names what else it needs ({(open?"open":why)})");
            }
            var kista=maps.First(m=>m.id=="kista");
            Ok(ExpeditionTable.Access(kista).StartsWith("Open"),"the Ruins are open to a new character");
            GuildContracts.Reload();
            var offer=GuildContracts.Offers.FirstOrDefault();
            if(offer!=null)
            {
                var to=maps.FirstOrDefault(m=>m.id==offer.destination);
                Ok(to && ExpeditionTable.Contracts(to).Contains(offer.title),$"contracts that lead to a destination are listed with it ({offer.title})");
            }
            else Debug.Log("TABLE note no contract offered to list");
            Ok(DestinationDefinition.All().Where(m=>!m.Built).All(m=>!m.Available(out _)),"a destination that is not built cannot be chosen");
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        finally{GuildStanding.ResetStanding();GuildContracts.Forget();GuildStanding.StorageKey=g;GuildContracts.StorageKey=k;}
        Debug.Log($"TABLE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
}
