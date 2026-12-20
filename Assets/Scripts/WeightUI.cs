using UnityEngine;
using TMPro;

public class WeightUI : MonoBehaviour
{
    public Inventory inventory;
    public TextMeshProUGUI weightText;

    private void Awake()
    {
        if (weightText == null)
        {
            weightText = GetComponent<TextMeshProUGUI>();
        }
        // One size for the corner readouts, on one line, in the HUD's parchment.
        if (weightText != null) { weightText.enableAutoSizing = false; weightText.fontSize = 22; weightText.textWrappingMode = TextWrappingModes.NoWrap; weightText.color = HudTheme.Parchment; }
    }

    void Update()
    {
        if (weightText) weightText.enabled = !GuildHud.Showing;
        if (inventory == null)
        {
            inventory = DungeonParty.Local<Inventory>();
        }

        if (inventory != null && weightText != null)
        {
            float percent = inventory.currentWeight / inventory.MaxWeight;
            // Section 30: the load bands and what they leave of walking speed (injury shown with it when it adds).
            int band = InjuryRules.LoadBand(percent);
            string loadLabel = InjuryRules.LoadNames[band];
            var feet = inventory.GetComponent<WeightMovement>();
            float load = InjuryTuning.Live.loadMove[band], injury = feet ? feet.InjuryFactor : 1f;
            float total = InjuryRules.Voluntary(load, injury);

            weightText.text = "Carrying "
                + inventory.currentWeight.ToString("0")
                + " of "
                + inventory.MaxWeight.ToString("0")
                + ", "
                + loadLabel.ToLowerInvariant()
                + (total < .999f ? $" (speed {total:P0})" : "");

            if (percent > 0.8f)
                weightText.color = new Color(1f, 0.48f, 0.4f);
            else if (percent > 0.5f)
                weightText.color = new Color(1f, 0.86f, 0.42f);
            else
                weightText.color = new Color(0.9f, 0.96f, 0.9f);
        }
    }
}
