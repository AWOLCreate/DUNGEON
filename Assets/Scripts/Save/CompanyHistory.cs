using System;
using System.Collections.Generic;
using UnityEngine;

// Save overhaul, spec section 16: a company's lifetime record. It lives in the company file (SaveFile.history), survives
// campaign failure, and is only ever moved forward by authoritative events (each counted once: the callers that can
// repeat on a reload pass a transaction id, see SaveVault.Commit). Shown in the journal's Company page and on the
// company list. Bounded: the campaign list keeps the newest 200 entries, everything else is counters.
[Serializable] public sealed class CompanyHistory
{
    // General
    public int campaignsCompleted,campaignsFailed,expeditions,extractions,overnights,daysSurvived,highestCampaign=1;
    public int consecutiveCampaigns,bestConsecutiveCampaigns,attempt=1;
    // Combat
    public int kills,bossesDefeated,deaths,parries,perfectDodges,executions,revivals,abandoned;
    public long damageDealt,damageTaken;
    public List<Count> killsBy=new();
    // Economy
    public long goldEarned,goldSpent,lootExtracted,lootSold;
    public int bestExpeditionValue,highestQuota,largestSurplus;
    public string mostValuableItem="";public int mostValuableItemValue;
    // Exploration
    public int deepestDay,roomsDiscovered,secrets,trapsDisarmed,creaturesDiscovered;
    public double longestExpeditionSeconds;
    // Campaign log (newest last)
    public List<CampaignEntry> campaigns=new();

    [Serializable] public sealed class Count{public string id;public int n;}
    [Serializable] public sealed class CampaignEntry{public int attempt,campaign,quota,turnedIn,day;public bool won;public string endedAt="";}

    public void Kill(string species){kills++;if(string.IsNullOrEmpty(species))return;var c=killsBy.Find(k=>k.id==species);if(c==null)killsBy.Add(c=new Count{id=species});c.n++;}
    public void Campaign(CampaignEntry e)
    {
        campaigns.Add(e);if(campaigns.Count>200)campaigns.RemoveAt(0);
        if(e.won){campaignsCompleted++;consecutiveCampaigns++;bestConsecutiveCampaigns=Mathf.Max(bestConsecutiveCampaigns,consecutiveCampaigns);
            highestQuota=Mathf.Max(highestQuota,e.quota);largestSurplus=Mathf.Max(largestSurplus,e.turnedIn-e.quota);}
        else {campaignsFailed++;consecutiveCampaigns=0;attempt++;}
    }
}
