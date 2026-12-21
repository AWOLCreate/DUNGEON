using UnityEngine;

public class SellButton : MonoBehaviour
{
    [SerializeField] private SellZone sellZone;

    public bool Press(Inventory inventory)
    {
        if (sellZone == null)
        {
            Debug.LogWarning("SellButton is missing a SellZone reference.");
            return false;
        }

        if (inventory == null)
        {
            return false;
        }

        if(RunManager.Instance.CycleResolved)
        {
            AudioCuePlayer.UI("Denied");
            RunManager.Instance.PostNotice("Cycle already resolved.");
            return false;
        }
        if (!sellZone.HasLoot())
        {
            AudioCuePlayer.UI("Denied");
            RunManager.Instance.PostNotice("Guild tray is empty. Drop loot onto the sell counter first.");
            return false;
        }

        int totalValue = sellZone.SellLootInZone();
        int payout = RunManager.Instance.GetGuildPayoutEstimate(totalValue);
        RunManager.Instance.CommitGuildTurnIn(totalValue, inventory);

        RunManager.Instance.PostNotice($"Turned in {totalValue} value. Guild payout: {payout}g.");
        return true;
    }

    public string GetPromptText()
    {
        if (sellZone == null)
        {
            return "Click  Turn In Loot";
        }

        int count = sellZone.GetLootCount();
        int value = sellZone.GetLootValue();

        if (count <= 0)
        {
            return "Click  Turn In Loot  (Tray Empty)";
        }

        int payout = RunManager.Instance.GetGuildPayoutEstimate(value);
        int remainingAfterSale = Mathf.Max(0, RunManager.Instance.GetRemainingQuotaValue() - value);
        string resolutionSummary = RunManager.Instance.GetGuildResolutionSummary(value);
        return $"Click  Turn In  {count} item(s)  {value} value  {payout}g payout  Need {remainingAfterSale} after sale\n{resolutionSummary}";
    }
}
