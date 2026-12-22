using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CampGuildSummaryUI : MonoBehaviour
{
    private const string RootName = "CampGuildSummaryUI";
    private const string CampSceneName = "CampScene";
    private const string GuildSceneName = "GuildScene";

    private static CampGuildSummaryUI instance;

    [SerializeField] private RectTransform panelRect;
    [SerializeField] private Text titleText;
    [SerializeField] private Text bodyText;
    [SerializeField] private Text footerText;
    [SerializeField] private Image panelBackground;

    public static void Ensure()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindAnyObjectByType<CampGuildSummaryUI>();

        if (instance != null)
        {
            return;
        }

        GameObject root = new GameObject(
            RootName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CampGuildSummaryUI));

        instance = root.GetComponent<CampGuildSummaryUI>();
        instance.BuildUI();
    }

    private float nextRefresh;
    private int sceneHandle = -1;
    private void LateUpdate()
    {
        var owner=DungeonParty.Local<CombatController>();
        if(GuildTravel.Active || ExpeditionJournal.Open || owner && owner.MenuOpen || SettingsMenu.Live && SettingsMenu.Live.Open || DeathScreen.Showing)
        {SetVisible(false);return;}
        // RR-010: rebuilt four times a second (and at once after a scene change), not every frame.
        int handle = SceneManager.GetActiveScene().handle;
        if (Time.unscaledTime < nextRefresh && handle == sceneHandle) return;
        nextRefresh = Time.unscaledTime + 0.25f; sceneHandle = handle;
        if (RunManager.Instance == null)
        {
            SetVisible(false);
            return;
        }

        string activeSceneName = SceneManager.GetActiveScene().name;

        if (activeSceneName != CampSceneName && activeSceneName != GuildSceneName)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        RefreshContent(activeSceneName);
        panelBackground.color=UiGuild.A(UiGuild.Ink,.91f);
        float bodyHeight=Mathf.Ceil(bodyText.preferredHeight);
        float noteHeight=Mathf.Ceil(footerText.preferredHeight);
        bodyText.rectTransform.sizeDelta=new Vector2(482,bodyHeight);
        footerText.rectTransform.anchoredPosition=new Vector2(18,-66-bodyHeight);
        footerText.rectTransform.sizeDelta=new Vector2(482,noteHeight);
        panelRect.sizeDelta=new Vector2(520,84+bodyHeight+noteHeight);
    }

    private void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 92;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject panelObject = new GameObject("SummaryPanel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(transform, false);
        panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(20f, -188f);
        panelRect.sizeDelta = new Vector2(520f, 320f);

        panelBackground = panelObject.GetComponent<Image>();
        panelBackground.color = new Color(0.075f, 0.07f, 0.065f, 1f);

        titleText = CreateText("TitleText", panelObject.transform, new Vector2(18f, -16f), new Vector2(460f, 30f), 24, FontStyle.Bold);
        bodyText = CreateText("BodyText", panelObject.transform, new Vector2(18f, -54f), new Vector2(482f, 176f), 19, FontStyle.Normal);
        footerText = CreateText("FooterText", panelObject.transform, new Vector2(18f, -244f), new Vector2(482f, 56f), 17, FontStyle.Italic);

        titleText.alignment = TextAnchor.UpperLeft;
        titleText.font=UiGuild.Face;
        titleText.color=UiGuild.Sun;

        bodyText.alignment = TextAnchor.UpperLeft;
        bodyText.color = HudTheme.Parchment;
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Overflow;

        footerText.alignment = TextAnchor.UpperLeft;
        footerText.color = new Color(0.83f, 0.87f, 0.91f, 0.95f);
        footerText.horizontalOverflow = HorizontalWrapMode.Wrap;
        footerText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private Text CreateText(string name, Transform parent, Vector2 anchoredPosition, Vector2 size, int fontSize, FontStyle style)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        return text;
    }

    private void RefreshContent(string activeSceneName)
    {
        RunManager run = RunManager.Instance;
        int remainingQuota = run.GetRemainingQuotaValue();
        Inventory inventory = DungeonParty.Local<Inventory>();
        int currentGold = inventory != null ? inventory.gold : 0;
        int currentWeight = inventory != null ? Mathf.RoundToInt(inventory.currentWeight) : 0;
        int maxWeight = inventory != null ? Mathf.RoundToInt(inventory.MaxWeight) : Mathf.RoundToInt(run.PermanentBonusWeight + 50f);
        Health playerHealth = FindPlayerHealth();
        string healthSummary = playerHealth != null
            ? $"{playerHealth.CurrentHealth}/{playerHealth.maxHealth} health"
            : $"{run.PermanentBaseHealth} max health";

        if (activeSceneName == CampSceneName)
        {
            string riskBonusLine = run.PendingDangerContractBonus > 0
                ? "\nRisk pay waiting at the guild"
                : string.Empty;
            panelBackground.color = run.HasRecentCycleResult
                ? (run.RecentCycleSucceeded
                    ? new Color(0.1f, 0.16f, 0.12f, 0.97f)
                    : new Color(0.17f, 0.09f, 0.09f, 0.97f))
                : new Color(0.075f, 0.07f, 0.065f, 1f);

            titleText.text = "Camp Caravan";
            bodyText.text =
                $"Contract {run.cycleNumber}, day {run.currentDay} of {run.maxDays}\n" +
                $"Quota {run.CurrentQuotaValue} of {run.quotaTarget}, {remainingQuota} still needed\n" +
                $"{healthSummary}    {currentGold} gold    Carrying {currentWeight} of {maxWeight}" +
                riskBonusLine;

            // Three stops 6: what to do next is the guide marker's to say, unless the player asked for words.
            if (!Words)
            {
                footerText.text = string.Empty;
            }
            else if (run.currentDay <= 1)
            {
                footerText.text = "Set out from the expedition table. The guild opens tomorrow."; // RR-004: short; the objective line leads
            }
            else if (run.currentDay >= run.maxDays)
            {
                footerText.text = "No days left for the dungeon. Turn in at the guild to finish the contract.";
            }
            else
            {
                footerText.text = "Another delve is possible, or sell at the guild. Each night out makes the next day harsher.";
            }

            if (run.HasRecentCycleResult)
            {
                footerText.text = $"{run.RecentCycleSummary} {footerText.text}";
            }

            if (run.HasRecentCampReturnSummary)
            {
                footerText.text = $"{run.RecentCampReturnSummary} {footerText.text}";
            }

            return;
        }

        SellZone sellZone = FindAnyObjectByType<SellZone>();
        int trayValue = sellZone != null ? sellZone.GetLootValue() : 0;
        int trayCount = sellZone != null ? sellZone.GetLootCount() : 0;
        int payout = run.GetGuildPayoutEstimate(trayValue);
        int successReward = run.GetQuotaSuccessGoldReward();
        int projectedQuota = run.CurrentQuotaValue + trayValue;
        int remainingAfterSale = Mathf.Max(0, run.quotaTarget - projectedQuota);
        string guildRiskBonusLine = run.PendingDangerContractBonus > 0
            ? "\nRisk pay waiting"
            : string.Empty;
        panelBackground.color = trayCount <= 0
            ? new Color(0.075f, 0.07f, 0.065f, 0.97f)
            : (remainingAfterSale <= 0
                ? new Color(0.09f, 0.17f, 0.11f, 0.97f)
                : new Color(0.17f, 0.13f, 0.08f, 0.97f));

        titleText.text = "Guild Hall";
        bodyText.text =
            $"Quota {run.CurrentQuotaValue} of {run.quotaTarget}, {remainingQuota} still needed\n" +
            $"On the tray: {trayCount} item(s) worth {trayValue}, pays {payout}g\n" +
            $"Meeting the quota pays {successReward}g more\n" +
            $"After this turn-in: {projectedQuota} of {run.quotaTarget}, {remainingAfterSale} still needed\n" +
            $"{healthSummary}    {currentGold} gold    Carrying {currentWeight} of {maxWeight}\n" +
            $"{(string.IsNullOrEmpty(guildRiskBonusLine) ? string.Empty : guildRiskBonusLine.TrimStart('\n') + "\n")}" +
            $"{run.GetGuildStationStatusSummary()}\n" +
            $"{run.GetGuildStationOfferBoardSummary()}";

        if (trayCount <= 0)
        {
            string flow = Words ? run.GetGuildProcessSummary() : string.Empty;
            footerText.text = run.HasRecentDeathPenaltySummary
                ? $"{flow} Recent loss: {run.RecentDeathPenaltySummary}.".TrimStart()
                : flow;
            return;
        }

        footerText.text = run.HasRecentDeathPenaltySummary
            ? $"{run.GetGuildResolutionSummary(trayValue)} {run.GetGuildStationStatusSummary()}. Recent loss: {run.RecentDeathPenaltySummary}.{Closing}"
            : $"{run.GetGuildResolutionSummary(trayValue)} {run.GetGuildStationStatusSummary()}.{Closing}";
    }

    private static bool Words => GameSettings.Guidance == GameSettings.Guide.Words;
    private static string Closing => Words ? " Buy what you want before leaving." : string.Empty;

    private Health FindPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            return null;
        }

        return player.GetComponent<Health>();
    }

    private void SetVisible(bool visible)
    {
        if (panelRect == null)
        {
            return;
        }

        bool currentlyVisible = panelRect.gameObject.activeSelf;

        if (currentlyVisible != visible)
        {
            panelRect.gameObject.SetActive(visible);
        }
    }
}
