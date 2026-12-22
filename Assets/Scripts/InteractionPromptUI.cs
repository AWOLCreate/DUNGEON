using UnityEngine;
using UnityEngine.UI;

public class InteractionPromptUI : MonoBehaviour
{
    private const string RootName = "InteractionPromptUI";

    private static InteractionPromptUI instance;
    private PlayerAttack owner;
    Collider focus;
    float tickAt;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private Text promptText;
    [SerializeField] private Image promptBackground;
    [SerializeField] private float promptRange = 5f;
    [SerializeField] private RectTransform promptBackgroundRect;

    public static void Ensure(Camera camera)
    {
        if (instance == null)
        {
            instance = FindAnyObjectByType<InteractionPromptUI>();

            if (instance == null)
            {
                GameObject root = new GameObject(
                    RootName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster),
                    typeof(InteractionPromptUI));

                instance = root.GetComponent<InteractionPromptUI>();
                instance.BuildUI();
            }
        }

        if (camera != null)
        {
            instance.playerCamera = camera;
        }
    }

    private void Update()
    {
        if (playerCamera == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                PlayerAttack attack = player.GetComponent<PlayerAttack>();

                if (attack != null)
                {
                    playerCamera = attack.playerCamera;
                }
            }

            if (playerCamera == null)
            {
                HidePrompt();
                return;
            }
        }

        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));

        if(!owner || owner.playerCamera!=playerCamera)
        {
            owner=playerCamera.GetComponentInParent<PlayerAttack>();
            if(!owner)foreach(var p in FindObjectsByType<PlayerAttack>())if(p.playerCamera==playerCamera){owner=p;break;}
        }
        RaycastHit hit;
        if (!(owner ? owner.TryGetCenterHit(out hit) : Physics.Raycast(ray, out hit, promptRange)))
        {
            HidePrompt();
            return;
        }

        string prompt = BuildPrompt(hit.collider);

        if (string.IsNullOrWhiteSpace(prompt))
        {
            HidePrompt();
            return;
        }

        if(focus!=hit.collider)
        {
            focus=hit.collider;
            if(Time.time>tickAt){AudioCuePlayer.UI("Hover",.065f);tickAt=Time.time+.24f;}
        }
        promptText.text = prompt;
        RefreshPromptSize(prompt);
        promptText.enabled = true;
        promptBackground.gameObject.SetActive(true);
        promptBackground.enabled = true;
    }

    private string BuildPrompt(Collider targetCollider)
    {
        if(targetCollider.GetComponent<ExpeditionTable>())return "Click  Plan expedition";
        if(targetCollider.GetComponentInParent<HubStop>() is {} stop)return stop.GetPromptText();
        if(targetCollider.TryGetComponent<CampStation>(out var camp))return camp.GetPromptText();
        DungeonDoorInteractable door = targetCollider.GetComponent<DungeonDoorInteractable>();

        if (door != null)
        {
            PlayerAttack playerAttack = DungeonParty.Local<PlayerAttack>();
            float holdProgress = playerAttack != null ? playerAttack.GetDoorHoldProgress(door) : 0f;
            return door.GetPromptText(holdProgress);
        }

        TravelButton travelButton = targetCollider.GetComponent<TravelButton>();

        if (travelButton != null)
        {
            return travelButton.GetPromptText();
        }

        SellButton sellButton = targetCollider.GetComponent<SellButton>();

        if (sellButton != null)
        {
            return sellButton.GetPromptText();
        }

        if (targetCollider.TryGetComponent<ArmourerStation>(out var armourer))
        {
            return armourer.GetPromptText();
        }

        if (targetCollider.TryGetComponent<SkillMerchantStation>(out var spellwright))
        {
            return spellwright.GetPromptText();
        }

        GuildUpgradeStation guildUpgradeStation = targetCollider.GetComponent<GuildUpgradeStation>();

        if (guildUpgradeStation != null)
        {
            return guildUpgradeStation.GetPromptText();
        }

        WorldProcessStation worldProcessStation = targetCollider.GetComponent<WorldProcessStation>();

        if (worldProcessStation != null)
        {
            return worldProcessStation.GetPromptText();
        }

        LootItem loot = targetCollider.GetComponent<LootItem>();

        if (loot != null)
        {
            Inventory inventory = owner ? owner.GetComponent<Inventory>() : DungeonParty.Local<Inventory>();
            bool tooHeavy = inventory != null && !inventory.CanAddItem(loot.GetData());
            return tooHeavy
                ? $"{ControlBindings.Label(ControlAction.PickUp)}  {loot.itemName} x{loot.quantity}  (No room)"
                : $"{ControlBindings.Label(ControlAction.PickUp)}  Pick Up  {loot.itemName} x{loot.quantity}  {loot.TotalValue}g  {loot.weight*loot.quantity:0.#} wt";
        }

        if(BodyPanel.Prompt(targetCollider,owner) is string search)return search;

        Carvable carvable = targetCollider.GetComponent<Carvable>();

        if (carvable != null && carvable.CanCarve)
        {
            return $"Hold {ControlBindings.Label(ControlAction.Use)}  Carve Corpse  {carvable.RemainingCarves} carve(s) left";
        }

        return string.Empty;
    }

    private void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 115;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject backgroundObject = new GameObject("PromptBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(transform, false);

        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
        backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
        backgroundRect.pivot = new Vector2(0.5f, 0.5f);
        backgroundRect.anchoredPosition = new Vector2(0f, 56f);
        backgroundRect.sizeDelta = new Vector2(520f, 40f);
        promptBackgroundRect = backgroundRect;

        promptBackground = backgroundObject.GetComponent<Image>();
        promptBackground.color=UiGuild.A(UiGuild.Ink,.92f);
        var accent=new GameObject("Focus",typeof(RectTransform),typeof(Image));
        var strip=accent.GetComponent<RectTransform>();
        strip.SetParent(backgroundRect,false);
        strip.anchorMin=Vector2.zero;
        strip.anchorMax=Vector2.up;
        strip.pivot=Vector2.zero;
        strip.anchoredPosition=Vector2.zero;
        strip.sizeDelta=new Vector2(5,0);
        var mark=accent.GetComponent<Image>();
        mark.color=UiGuild.Sun;
        mark.raycastTarget=false;
        backgroundObject.SetActive(false);
        promptBackground.enabled = false;

        GameObject textObject = new GameObject("PromptText", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(backgroundObject.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 2f);
        textRect.offsetMax = new Vector2(-10f, -2f);

        promptText = textObject.GetComponent<Text>();
        promptText.font=UiGuild.Face;
        promptText.fontStyle=FontStyle.Bold;
        promptText.fontSize = 18;
        promptText.alignment = TextAnchor.MiddleCenter;
        promptText.color=UiGuild.Bone;
        promptText.horizontalOverflow = HorizontalWrapMode.Wrap;
        promptText.verticalOverflow = VerticalWrapMode.Truncate;
        promptText.enabled = false;
    }

    private void RefreshPromptSize(string prompt)
    {
        if (promptText == null || promptBackgroundRect == null)
        {
            return;
        }

        int characterCount = string.IsNullOrEmpty(prompt) ? 0 : prompt.Length;
        int lineCount = string.IsNullOrEmpty(prompt) ? 1 : prompt.Split('\n').Length;
        float width = Mathf.Clamp(240f + characterCount * 6.2f, 360f, 860f);
        float height = Mathf.Clamp(36f + (lineCount - 1) * 24f, 40f, 96f);
        promptBackgroundRect.sizeDelta=new Vector2(width,height);
        promptBackgroundRect.sizeDelta=new Vector2(width,Mathf.Max(height,promptText.preferredHeight+14));
    }

    private void HidePrompt()
    {
        focus=null;
        if (promptText != null)
        {
            promptText.enabled = false;
        }

        if (promptBackground != null)
        {
            promptBackground.enabled = false;
            promptBackground.gameObject.SetActive(false);
        }
    }
}
