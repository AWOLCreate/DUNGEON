using TMPro;
using UnityEngine;

public class CaravanStatusUI : MonoBehaviour
{
    [SerializeField] private CaravanZone caravanZone;
    [SerializeField] private TextMeshProUGUI statusText;

    private void Awake()
    {
        if (statusText == null)
        {
            statusText = GetComponent<TextMeshProUGUI>();
        }
    }

    private void Update()
    {
        if (caravanZone == null)
        {
            caravanZone = FindAnyObjectByType<CaravanZone>();
        }

        if (statusText == null || caravanZone == null)
        {
            return;
        }

        RunManager runManager = RunManager.Instance;
        int caravanValue = caravanZone.CurrentCargoValue;
        int projectedTotal = runManager.CurrentQuotaValue + caravanValue;
        int remainingValue = Mathf.Max(0, runManager.quotaTarget - projectedTotal);
        bool caravanClearsQuota = remainingValue == 0;
        bool insideCaravan = runManager.IsPlayerInsideCaravan();
        string selectedChoice = runManager.GetCaravanDecisionDisplayName(runManager.SelectedCaravanDecision);
        string choiceSummary = runManager.SelectedCaravanDecision == CaravanDecisionAction.ReturnToCamp
            ? "Confirm inside the caravan to leave now."
            : (runManager.currentDay >= runManager.maxDays
                ? "No days remain. Overnight is locked, so return to camp is the only valid choice."
                : "Confirm inside the caravan to rest and push one more day.");

        statusText.text =
            $"Cycle {runManager.cycleNumber}  Quota: {runManager.CurrentQuotaValue} / {runManager.quotaTarget}\n" +
            $"Caravan Haul: {caravanValue}\n" +
            $"If Submitted: {projectedTotal} / {runManager.quotaTarget}\n" +
            $"Remaining: {remainingValue}\n" +
            $"Choice: {selectedChoice}  {(insideCaravan ? "Inside" : "Outside")} caravan\n" +
            (caravanClearsQuota
                ? $"This haul is enough to clear quota. {choiceSummary}"
                : $"Returning to camp recovers some health. {(DeathRules.everything?"The fallen lose everything but their gold.":"Dead players return at full health but lose stat bonuses.")} {choiceSummary}");

        statusText.color=caravanClearsQuota?UiGuild.Malachite:remainingValue<=Mathf.Max(10,runManager.quotaTarget/5)?UiGuild.Sun:UiGuild.Bone;
    }
}
