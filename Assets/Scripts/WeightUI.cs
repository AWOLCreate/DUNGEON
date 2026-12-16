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
        if (inventory == null)
        {
            inventory = DungeonParty.Local<Inventory>();
        }

        if (inventory != null && weightText != null)
        {
            float percent = inventory.currentWeight / inventory.MaxWeight;
            string loadLabel;

            if (percent > 0.75f)
            {
                loadLabel = "Heavy";
            }
            else if (percent > 0.4f)
            {
                loadLabel = "Burdened";
            }
            else
            {
                loadLabel = "Light";
            }

            weightText.text = "Carrying "
                + inventory.currentWeight.ToString("0")
                + " of "
                + inventory.MaxWeight.ToString("0")
                + ", "
                + loadLabel.ToLowerInvariant();

            if (percent > 0.8f)
                weightText.color = new Color(1f, 0.48f, 0.4f);
            else if (percent > 0.5f)
                weightText.color = new Color(1f, 0.86f, 0.42f);
            else
                weightText.color = new Color(0.9f, 0.96f, 0.9f);
        }
    }
}
