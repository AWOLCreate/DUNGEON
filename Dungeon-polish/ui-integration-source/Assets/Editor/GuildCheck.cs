using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 19, reputation and guild ranks. Edit-mode rules on a test ledger.
//   -executeMethod GuildCheck.Run   prints "GUILD results N checks, M failures"
public static class GuildCheck
{
    static int checks,fails;
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("GUILD FAIL "+what);}else Debug.Log("GUILD ok "+what);}
    public static void Run()
    {
        checks=fails=0;
        string keep=GuildStanding.StorageKey;
        GuildStanding.StorageKey="Dungeon.Guild.Test";
        try{Rules();}catch(System.Exception e){Debug.LogException(e);fails++;}
        GuildStanding.ResetStanding();
        GuildStanding.StorageKey=keep;
        Debug.Log($"GUILD results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
    static void Rules()
    {
        GuildStanding.ResetStanding();
        var r=GuildStanding.Ranks;
        Ok(r.Length==7 && r.Select(x=>x.rank).SequenceEqual(new[]{GuildRank.F,GuildRank.E,GuildRank.D,GuildRank.C,GuildRank.B,GuildRank.A,GuildRank.S})
            && r.Select(x=>x.title).SequenceEqual(new[]{"Initiate","Adventurer","Explorer","Veteran","Elite","Champion","Legend"}),"seven ranks F to S with their titles");
        Ok(r.Zip(r.Skip(1),(a,b)=>b.needs>a.needs).All(x=>x) && r[0].needs==0,"each rank needs more reputation than the last; a new adventurer starts at F");
        Ok(GuildStanding.Current==GuildRank.F && GuildStanding.Reputation==0,"a fresh ledger is rank F with no reputation");

        // One-time events.
        Ok(GuildStanding.Award("campaign:a",GuildStanding.Campaign,"test campaign") && !GuildStanding.Award("campaign:a",GuildStanding.Campaign,"test campaign again"),
            "an accomplishment pays once: the same campaign token pays nothing the second time");
        Ok(GuildStanding.Reputation==GuildStanding.Campaign,$"reputation {GuildStanding.Reputation} after one campaign");
        // How far to Hollowdeep (rank D): campaigns alone, and campaigns with a boss.
        int need=r.First(x=>x.rank==GuildRank.D).needs;
        int plain=Mathf.CeilToInt(need/(float)GuildStanding.Campaign);
        int withBoss=Mathf.CeilToInt((need-GuildStanding.BossFelled-GuildStanding.FirstOfBoss)/(float)GuildStanding.Campaign);
        Ok(plain<=5 && withBoss<=2,$"Hollowdeep (rank D) opens after {plain} won campaigns, or {withBoss} with the Sovereign felled: no long grind for the second biome");
        // Promotion is announced.
        GuildRank promoted=GuildRank.F;
        System.Action<GuildStanding.Rank> seen=x=>promoted=x.rank;
        GuildStanding.Promoted+=seen;
        GuildStanding.Award("campaign:b",GuildStanding.Campaign,"test campaign b");
        GuildStanding.Promoted-=seen;
        Ok(GuildStanding.Current==GuildRank.E && promoted==GuildRank.E && GuildStanding.LastPromotion.Contains("Adventurer"),$"reaching 40 raises the rank to E and says so ({GuildStanding.LastPromotion})");
        // Destination access goes through the guild's standing.
        var hollow=Resources.Load<DestinationDefinition>("World/Hollowdeep");
        var standing=DestinationDefinition.Standing;
        DestinationDefinition.Standing=()=>GuildStanding.Current;
        bool lockedAtE=hollow && hollow.requiredRank==GuildRank.D && GuildStanding.Current<hollow.requiredRank;
        GuildStanding.Award("boss:x",GuildStanding.BossFelled,"test boss");GuildStanding.Award("first:kista",GuildStanding.FirstOfBoss,"test first");
        bool openAtD=GuildStanding.Current>=GuildRank.D;
        DestinationDefinition.Standing=standing;
        Ok(lockedAtE && openAtD,$"Hollowdeep needs rank D: closed at E, open once the Sovereign falls ({GuildStanding.Reputation} reputation, rank {GuildStanding.Current})");
        Ok(GuildStanding.Unlocks(GuildRank.D).Contains("Hollowdeep") || GuildStanding.Unlocks(GuildRank.D).Contains("Hollow"),$"the promotion names what it opens ({GuildStanding.Unlocks(GuildRank.D)})");
        Ok(GuildStanding.Recent.Count>=4 && GuildStanding.Recent[0].what=="test first","recently earned reputation is listed, newest first");
        // Danger pays reputation only through modifiers that carry it.
        ExpeditionModifiers.End();
        int before=GuildStanding.Reputation;
        GuildStanding.CampaignWon("plain");
        int plainGain=GuildStanding.Reputation-before;
        Ok(plainGain==GuildStanding.Campaign,"an ordinary expedition's campaign pays the campaign alone");
        // Learned abilities are never taken away by rank: nothing in the ledger touches the character's abilities.
        Ok(!typeof(GuildStanding).GetMethods().Any(m=>m.GetParameters().Any(p=>p.ParameterType==typeof(AbilityDefinition))),"rank never takes away a learned ability");
    }
}
