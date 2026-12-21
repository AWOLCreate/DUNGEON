using UnityEngine;
using System.Collections.Generic;

public class SellZone : MonoBehaviour
{
    private readonly HashSet<LootItem> lootInZone = new HashSet<LootItem>();
    private bool canPostNotices;

    private void Start()
    {
        Invoke(nameof(EnableZoneNotices), 0.25f);
    }

    private void OnTriggerEnter(Collider other)
    {
        LootItem loot = other.GetComponent<LootItem>();

        if (loot == null)
        {
            return;
        }

        if(lootInZone.Contains(loot))return;
        lootInZone.Add(loot);
        if(canPostNotices)AudioCuePlayer.UI("Select",.18f);
        PostZoneNotice($"{loot.itemName} added to guild tray.");
    }

    private void OnTriggerExit(Collider other)
    {
        LootItem loot = other.GetComponent<LootItem>();

        if (loot == null)
        {
            return;
        }

        lootInZone.Remove(loot);
        if(canPostNotices)AudioCuePlayer.UI("Release",.17f);
        PostZoneNotice($"{loot.itemName} removed from guild tray.");
    }

    // Each item handed in at the counter, for anything that counts deliveries (guild contracts).
    public static event System.Action<LootItem> Delivered;
    public int SellLootInZone()
    {
        List<LootItem> lootToSell = new List<LootItem>();

        foreach (LootItem loot in lootInZone)
        {
            if (loot != null && !loot.Claimed)
            {
                lootToSell.Add(loot);
            }
        }

        if (lootToSell.Count == 0)
        {
            Debug.Log("No loot is on the sell zone.");
            return 0;
        }

        int totalValue = 0;

        foreach (LootItem loot in lootToSell)
        {
            totalValue += loot.TotalValue;
            lootInZone.Remove(loot);
            Delivered?.Invoke(loot);
            loot.Pickup();
        }

        Debug.Log("Prepared loot on zone for turn-in: " + totalValue + " gold");
        return totalValue;
    }

    public int GetLootCount()
    {
        int count = 0;

        foreach (LootItem loot in lootInZone)
        {
            if (loot != null && !loot.Claimed)
            {
                count++;
            }
        }

        return count;
    }

    public int GetLootValue()
    {
        int totalValue = 0;

        foreach (LootItem loot in lootInZone)
        {
            if (loot != null && !loot.Claimed)
            {
                totalValue += loot.TotalValue;
            }
        }

        return totalValue;
    }

    public bool HasLoot()
    {
        return GetLootCount() > 0;
    }

    private void EnableZoneNotices()
    {
        canPostNotices = true;
    }

    private void PostZoneNotice(string actionMessage)
    {
        if (!canPostNotices || !Application.isPlaying || RunManager.Instance == null)
        {
            return;
        }

        int trayValue = GetLootValue();
        int remainingAfterSale = Mathf.Max(0, RunManager.Instance.GetRemainingQuotaValue() - trayValue);
        string summary = trayValue > 0
            ? $"{actionMessage} Tray {GetLootCount()} item(s), {trayValue} value. Need {remainingAfterSale} after sale."
            : $"{actionMessage} Tray empty.";
        RunManager.Instance.PostNotice(summary);
    }
}
