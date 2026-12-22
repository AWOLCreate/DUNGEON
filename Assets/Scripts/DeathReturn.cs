using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The way back to camp after a death (DeathRules): what is taken, and the first day's gear handed out again. Both roads
// come through here, the one from the death screen and the one after a game closed on it (RunManager.ApplyPendingSoloDeath).
public partial class RunManager
{
    // What the camp says about the gear handed out again; empty when none was.
    string refitted="";
    // someoneBack: somebody of the party stands and brings the caravan home. Alone, a death leaves nobody.
    string TakeDeathCosts(bool someoneBack)
    {
        var lost=new List<string>();
        string gear=DeathRules.Apply(savedItems);
        if(gear!="")lost.Add(gear);
        if(!someoneBack && DeathRules.caravanCargo==OnDeath.Lost && savedCaravanCargo!=null && savedCaravanCargo.Count>0)
        {
            lost.Add($"the caravan's cargo ({savedCaravanCargo.Sum(i=>i==null?0:Mathf.Max(1,i.quantity))} item(s))");
            savedCaravanCargo.Clear();
        }
        if(DeathRules.gold==OnDeath.Lost && savedGold>0){lost.Add(savedGold+" gold");savedGold=0;}
        refitted="";
        if(DeathRules.equipment==OnDeath.Lost && DeathRules.startingGear)
        {
            var kit=StartingArmory.DayOneGear();
            savedItems.AddRange(kit);
            if(kit.Count>0)refitted=" Your starting gear is yours again: "+string.Join(", ",kit.Select(i=>i.itemName))+".";
        }
        SyncBag();   // the live pack saves itself as the scene unloads: it must hold the new list
        return string.Join(", ",lost);
    }
}

public sealed partial class DungeonParty
{
    // Host: somebody other than the host is alive in the dungeon. Asked on the way home, after LeaveBehind.
    public static bool PeerStanding=>Host && live.peers.Any(p=>p.pawn && !p.pawn.life.IsDead);
    // Host: a guest who fell comes home with nothing but the first day's gear (the preset's, which is what guests are given).
    static void CostGuest(NetworkTraveller pawn,StartingPreset preset,List<LootItemData> pack)
    {
        if(!pawn.fell && !pawn.life.IsDead)return;
        DeathRules.Apply(pack);
        if(DeathRules.equipment==OnDeath.Lost && DeathRules.startingGear)pack.AddRange(StartingArmory.PresetGear(preset));
    }
}
