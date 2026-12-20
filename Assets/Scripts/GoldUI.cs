using TMPro;
using UnityEngine;

public class GoldUI : MonoBehaviour
{
    [SerializeField] private Inventory inventory;
    [SerializeField] private TextMeshProUGUI goldText;

    private void Awake()
    {
        if (goldText == null)
        {
            goldText = GetComponent<TextMeshProUGUI>();
        }
    }

    private void Update()
    {
        if (goldText) goldText.enabled = !GuildHud.Showing;
        if (inventory == null)
        {
            inventory = DungeonParty.Local<Inventory>();
        }

        if (inventory == null || goldText == null)
        {
            return;
        }

        RunManager runManager = RunManager.Instance;
        goldText.text = $"{inventory.gold}g";

        if (runManager != null)
        {
            goldText.text += $" | C{runManager.cycleNumber}";
        }

        goldText.color = inventory.gold >= 100
            ? new Color(1f, 0.91f, 0.44f)
            : new Color(0.95f, 0.93f, 0.84f);
    }
}
