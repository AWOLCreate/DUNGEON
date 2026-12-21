using TMPro;
using UnityEngine;

public class QuotaUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI quotaText;

    private void Awake()
    {
        if (quotaText == null)
        {
            quotaText = GetComponent<TextMeshProUGUI>();
        }
    }

    private void Update()
    {
        if (quotaText) quotaText.enabled = !GuildHud.Showing;
        if (quotaText == null)
        {
            return;
        }

        RunManager runManager = RunManager.Instance;
        int remaining = runManager.GetRemainingQuotaValue();

        quotaText.text = $"Cycle {runManager.cycleNumber}  Quota: {runManager.CurrentQuotaValue} / {runManager.quotaTarget}";

        if (runManager.HasRecentCycleResult)
        {
            quotaText.text += runManager.RecentCycleSucceeded ? "  Last: MET" : "  Last: FAILED";
        }

        if (runManager.CycleResolved)
        {
            quotaText.text += runManager.LastCycleSucceeded ? "  MET" : "  FAILED";
            quotaText.color = runManager.LastCycleSucceeded ? Color.green : Color.red;
            return;
        }

        quotaText.text += remaining <= 0
            ? "  Ready for guild"
            : $"  Need {remaining} more";

        float quotaPercent = runManager.quotaTarget <= 0
            ? 0f
            : (float)runManager.CurrentQuotaValue / runManager.quotaTarget;

        if (quotaPercent >= 1f)
            quotaText.color = Color.green;
        else
        if (quotaPercent >= 0.8f)
            quotaText.color = new Color(1f, 0.86f, 0.42f);
        else
            quotaText.color = new Color(0.95f, 0.93f, 0.84f);
    }
}
