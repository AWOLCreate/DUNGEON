using TMPro;
using UnityEngine;

public class DayUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI dayText;

    private void Awake()
    {
        if (dayText == null)
        {
            dayText = GetComponent<TextMeshProUGUI>();
        }
        // One size for the corner readouts, on one line.
        if (dayText != null) { dayText.enableAutoSizing = false; dayText.fontSize = 22; dayText.textWrappingMode = TextWrappingModes.NoWrap; }
    }

    private void Update()
    {
        if (dayText == null)
        {
            return;
        }

        RunManager runManager = RunManager.Instance;
        int daysRemaining = Mathf.Max(0, runManager.maxDays - runManager.currentDay);
        bool finalDay = runManager.currentDay >= runManager.maxDays;

        dayText.text = finalDay
            ? $"Day {runManager.currentDay}/{runManager.maxDays} | Final"
            : $"Day {runManager.currentDay}/{runManager.maxDays} | {daysRemaining} left";

        dayText.color = finalDay
            ? new Color(1f, 0.76f, 0.72f)
            : (runManager.currentDay == 1 ? new Color(0.88f, 0.95f, 1f) : new Color(0.95f, 0.93f, 0.84f));
    }
}
