using UnityEngine;
using UnityEngine.SceneManagement;

public class TravelButton : MonoBehaviour
{
    public enum TravelButtonAction
    {
        Travel,
        StayOvernight,
        CaravanSelectReturnToCamp,
        CaravanSelectStayOvernight,
        CaravanExecuteChoice
    }

    [SerializeField] private TravelButtonAction action = TravelButtonAction.Travel;
    [SerializeField] private string destinationScene = "CampScene";
    [SerializeField] private bool isGuildExit;
    [SerializeField] private Renderer[] accentRenderers;
    [SerializeField] private TextMesh stateLabel;
    [SerializeField] private TextMesh detailLabel;

    private Color[] baseAccentColors;
    private CaravanDecisionAction configuredCaravanDecision = CaravanDecisionAction.ReturnToCamp;
    private bool hasConfiguredCaravanDecision;
    private bool cachedAccentColors;

    public void ConfigureCaravanSelector(CaravanDecisionAction decision)
    {
        action = decision == CaravanDecisionAction.ReturnToCamp
            ? TravelButtonAction.CaravanSelectReturnToCamp
            : TravelButtonAction.CaravanSelectStayOvernight;
        destinationScene = string.Empty;
        isGuildExit = false;
        configuredCaravanDecision = decision;
        hasConfiguredCaravanDecision = true;
    }

    public void ConfigureCaravanExecute()
    {
        action = TravelButtonAction.CaravanExecuteChoice;
        destinationScene = string.Empty;
        isGuildExit = false;
        hasConfiguredCaravanDecision = false;
    }

    public void ConfigureRuntimeCaravanVisuals(Renderer[] renderers, TextMesh newStateLabel, TextMesh newDetailLabel)
    {
        accentRenderers = renderers;
        stateLabel = newStateLabel;
        detailLabel = newDetailLabel;
        cachedAccentColors = false;
    }

    // The caravan's travel posts (CampCaravan prefab) were bare plank pillars that said nothing (zone review): each gets
    // a small sign on its head with where it goes. Words only; what it does is unchanged.
    private void Start()
    {
        if (action != TravelButtonAction.Travel || stateLabel != null || !TryGetComponent<Renderer>(out var body)) return;
        string where = destinationScene == "GuildScene" ? "Guild Hall" : destinationScene == "DungeonScene" ? "Expedition" : destinationScene == "CampScene" ? "Camp" : "";
        if (where.Length == 0) return;
        var b = body.bounds;
        var holder = transform.parent ? transform.parent : transform;
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ColliderStrip.Strip(board);
        board.name = "Travel Sign";
        board.transform.SetParent(holder, true);
        var across = holder.right;
        board.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y + 0.17f, b.center.z), Quaternion.LookRotation(across, Vector3.up));
        board.transform.localScale = new Vector3(0.64f, 0.22f, 0.05f);
        var wood = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.34f, 0.23f, 0.14f) };
        board.GetComponent<Renderer>().sharedMaterial = wood;
        // Written on both faces (world text turns to its reader; the board hides the far face's copy).
        foreach (float face in new[] { -1f, 1f })
        {
            var words = new GameObject("Label");
            words.transform.SetParent(holder, true);
            words.transform.SetPositionAndRotation(board.transform.position + across * (0.03f * face), board.transform.rotation);
            var label = words.AddComponent<TextMesh>();
            label.text = where; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.fontSize = 40; label.characterSize = 0.022f; label.fontStyle = FontStyle.Bold; label.color = new Color(0.96f, 0.93f, 0.84f);
        }
    }

    private void Update()
    {
        if (action == TravelButtonAction.CaravanSelectReturnToCamp ||
            action == TravelButtonAction.CaravanSelectStayOvernight ||
            action == TravelButtonAction.CaravanExecuteChoice)
        {
            RefreshCaravanVisualState();
        }
    }

    bool UseMap => action==TravelButtonAction.Travel && destinationScene=="DungeonScene" && ExpeditionTable.Current;

    public void Press()
    {
        if (action == TravelButtonAction.StayOvernight)
        {
            RunManager.Instance.StayOvernightAtCaravan();
            return;
        }

        if (action == TravelButtonAction.CaravanSelectReturnToCamp)
        {
            RunManager.Instance.SelectCaravanDecision(CaravanDecisionAction.ReturnToCamp);
            return;
        }

        if (action == TravelButtonAction.CaravanSelectStayOvernight)
        {
            RunManager.Instance.SelectCaravanDecision(CaravanDecisionAction.StayOvernight);
            return;
        }

        if (action == TravelButtonAction.CaravanExecuteChoice)
        {
            if (!RunManager.Instance.ExecuteSelectedCaravanDecision(out string message) && !string.IsNullOrWhiteSpace(message))
            {
                AudioCuePlayer.UI("Denied");
                RunManager.Instance.PostNotice(message);
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(destinationScene))
        {
            Debug.LogWarning("TravelButton is missing a destination scene.");
            return;
        }

        if (isGuildExit)
        {
            RunManager.Instance.ResolveCycleAtGuildExit();
        }

        if(UseMap){ExpeditionTable.Current.Open();return;}
        RunManager.Instance.TravelToScene(destinationScene);
    }

    public string GetPromptText()
    {
        if (action == TravelButtonAction.CaravanSelectReturnToCamp)
        {
            return RunManager.Instance.GetCaravanSelectorPromptText(CaravanDecisionAction.ReturnToCamp);
        }

        if (action == TravelButtonAction.CaravanSelectStayOvernight)
        {
            return RunManager.Instance.GetCaravanSelectorPromptText(CaravanDecisionAction.StayOvernight);
        }

        if (action == TravelButtonAction.CaravanExecuteChoice)
        {
            return RunManager.Instance.GetCaravanExecutePromptText();
        }

        if (action == TravelButtonAction.StayOvernight)
        {
            if (RunManager.Instance.currentDay >= RunManager.Instance.maxDays)
            {
                return "Click  Stay Overnight  (No days remain, head to guild)";
            }

            return RunManager.Instance.GetOvernightPromptSummary();
        }

        if(UseMap)return "Click  Plan expedition";
        string restriction = RunManager.Instance.GetTravelRestrictionSummary(destinationScene);

        if (destinationScene == "CampScene")
        {
            CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
            int caravanValue = caravanZone != null ? caravanZone.CurrentCargoValue : 0;
            return caravanValue > 0
                ? $"Click  Return to Camp  Caravan {caravanValue} value\nLeave now and recover at camp."
                : "Click  Return to Camp\nLeave now and recover at camp.";
        }

        if (destinationScene == "GuildScene")
        {
            return string.IsNullOrWhiteSpace(restriction)
                ? $"Click  Travel to Guild  Need {RunManager.Instance.GetRemainingQuotaValue()} more"
                : $"Click  Travel to Guild  ({restriction})";
        }

        if (destinationScene == "DungeonScene")
        {
            return string.IsNullOrWhiteSpace(restriction)
                ? $"Click  Travel to Dungeon  Day {RunManager.Instance.currentDay}/{RunManager.Instance.maxDays}  Combat {RunManager.Instance.GetCombatDifficultyMultiplier():0.00}x"
                : $"Click  Travel to Dungeon  ({restriction})";
        }

        return $"Click  Travel to {destinationScene}";
    }

    private void RefreshCaravanVisualState()
    {
        if (RunManager.Instance == null)
        {
            return;
        }

        CacheAccentColors();

        if (action == TravelButtonAction.CaravanExecuteChoice)
        {
            bool inside = RunManager.Instance.IsPlayerInsideCaravan();
            ApplyAccentTint(inside ? new Color(0.3f, 0.56f, 0.33f, 1f) : new Color(0.44f, 0.2f, 0.2f, 1f), inside ? 0.5f : 0.55f);

            if (stateLabel != null)
            {
                stateLabel.text = inside ? "INSIDE" : "STEP IN";
                stateLabel.color=inside?UiGuild.Malachite:UiGuild.Sun;
            }

            if (detailLabel != null)
            {
                detailLabel.text = RunManager.Instance.SelectedCaravanDecision == CaravanDecisionAction.ReturnToCamp
                    ? "RETURN"
                    : "OVERNIGHT";
            }

            return;
        }

        bool locked = hasConfiguredCaravanDecision &&
            configuredCaravanDecision == CaravanDecisionAction.StayOvernight &&
            RunManager.Instance.currentDay >= RunManager.Instance.maxDays;
        bool selected = hasConfiguredCaravanDecision &&
            configuredCaravanDecision == RunManager.Instance.SelectedCaravanDecision &&
            !locked;

        Color highlightColor = locked
            ? new Color(0.22f, 0.22f, 0.24f, 1f)
            : (selected ? UiGuild.Lapis : UiGuild.Ink);
        float tintStrength = locked ? 0.45f : (selected ? 0.45f : 0.08f);
        ApplyAccentTint(highlightColor, tintStrength);

        if (stateLabel != null)
        {
            stateLabel.text = locked ? "LOCKED" : (selected ? "SELECTED" : "READY");
            stateLabel.color=locked?UiGuild.Ember:selected?UiGuild.Sun:UiGuild.Bone;
        }

        if (detailLabel != null && hasConfiguredCaravanDecision)
        {
            if (configuredCaravanDecision == CaravanDecisionAction.ReturnToCamp)
            {
                detailLabel.text = "LEAVE";
            }
            else
            {
                detailLabel.text = locked ? "NO DAY" : "REST";
            }
        }
    }

    private void CacheAccentColors()
    {
        if (cachedAccentColors || accentRenderers == null)
        {
            return;
        }

        baseAccentColors = new Color[accentRenderers.Length];

        for (int index = 0; index < accentRenderers.Length; index++)
        {
            Renderer renderer = accentRenderers[index];
            baseAccentColors[index] = GetRendererColor(renderer);
        }

        cachedAccentColors = true;
    }

    private void ApplyAccentTint(Color targetColor, float strength)
    {
        if (accentRenderers == null || baseAccentColors == null)
        {
            return;
        }

        for (int index = 0; index < accentRenderers.Length; index++)
        {
            Renderer renderer = accentRenderers[index];

            if (renderer == null)
            {
                continue;
            }

            Color baseColor = index < baseAccentColors.Length ? baseAccentColors[index] : GetRendererColor(renderer);
            SetRendererColor(renderer, Color.Lerp(baseColor, targetColor, Mathf.Clamp01(strength)));
        }
    }

    private Color GetRendererColor(Renderer renderer)
    {
        if (renderer == null || renderer.sharedMaterial == null)
        {
            return Color.white;
        }

        if (renderer.sharedMaterial.HasProperty("_BaseColor"))
        {
            return renderer.sharedMaterial.GetColor("_BaseColor");
        }

        if (renderer.sharedMaterial.HasProperty("_Color"))
        {
            return renderer.sharedMaterial.color;
        }

        return Color.white;
    }

    private void SetRendererColor(Renderer renderer, Color color)
    {
        if (renderer == null || renderer.sharedMaterial == null)
        {
            return;
        }

        if (renderer.sharedMaterial.HasProperty("_BaseColor"))
        {
            renderer.sharedMaterial.SetColor("_BaseColor", color);
        }
        else if (renderer.sharedMaterial.HasProperty("_Color"))
        {
            renderer.sharedMaterial.color = color;
        }
    }
}

public class CaravanDecisionButtonDirector : MonoBehaviour
{
    private const string RootName = "CaravanDecisionButtons";
    private const string DungeonSceneName = "DungeonScene";

    private static CaravanDecisionButtonDirector instance;

    public static void Ensure()
    {
        if (SceneManager.GetActiveScene().name != DungeonSceneName)
        {
            return;
        }

        if (instance == null)
        {
            instance = FindAnyObjectByType<CaravanDecisionButtonDirector>();
        }

        if (instance != null)
        {
            return;
        }

        GameObject root = new GameObject(RootName, typeof(CaravanDecisionButtonDirector));
        instance = root.GetComponent<CaravanDecisionButtonDirector>();
        instance.BuildPlaceholderButtons();
    }

    private void BuildPlaceholderButtons()
    {
        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
        Vector3 anchor = caravanZone != null ? caravanZone.transform.position : new Vector3(0f, 0f, 2f);
        anchor.y = 0f;
        if (OneStand(anchor + new Vector3(0f, 0f, -2.4f))) return;

        CreateCaravanButton(
            "caravan_select_camp",
            "Set Camp Return",
            anchor + new Vector3(0f, 0f, -2.4f),
            new Color(0.28f, 0.4f, 0.24f, 1f),
            CaravanDecisionAction.ReturnToCamp);

        CreateCaravanButton(
            "caravan_select_overnight",
            "Set Overnight",
            anchor + new Vector3(-2.25f, 0f, -2.4f),
            new Color(0.36f, 0.3f, 0.18f, 1f),
            CaravanDecisionAction.StayOvernight);

        CreateExecuteButton(
            "caravan_execute_choice",
            "Commit Choice",
            anchor + new Vector3(2.25f, 0f, -2.4f),
            new Color(0.36f, 0.16f, 0.16f, 1f));
    }

    // Three stops: one stand with both choices (HubStop "Leave"), facing the wagon it is worked from. Without its model
    // the three old stands are built.
    private bool OneStand(Vector3 position)
    {
        CaravanDressing.Dress();
        if (!CoreSet.Has("LeaveStand")) return false;
        HubStop stop = HubStop.Put(StopKind.Leave, transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 1.9f, 0.7f));
        stop.name = "Leave stand";
        stop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));
        CoreSet.Place("LeaveStand", stop.transform);
        // The scene's own two posts on the deck say the same things: the stand replaces them too.
        foreach (TravelButton old in FindObjectsByType<TravelButton>(FindObjectsSortMode.None)) old.gameObject.SetActive(false);
        CoreSet.Write(stop.transform, "Leave", new Vector3(0f, 1.62f, -0.22f), 0.035f);
        CoreSet.Write(stop.transform, "Camp or overnight", new Vector3(0f, 0.64f, -0.435f), 0.017f);
        return true;
    }

    private void CreateCaravanButton(string objectName, string labelText, Vector3 position, Color accentColor, CaravanDecisionAction decision)
    {
        GameObject root = new GameObject(objectName, typeof(BoxCollider), typeof(TravelButton));
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        BoxCollider collider = root.GetComponent<BoxCollider>();
        collider.size = new Vector3(1.45f, 1.2f, 1.05f);
        collider.center = new Vector3(0f, 0.6f, 0f);

        TravelButton button = root.GetComponent<TravelButton>();
        button.ConfigureCaravanSelector(decision);

        Transform pedestal = CreatePrimitive(root.transform, "Pedestal", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(1.15f, 0.9f, 0.92f), accentColor);
        Transform top = CreatePrimitive(root.transform, "Top", PrimitiveType.Cube, new Vector3(0f, 0.97f, 0f), new Vector3(0.96f, 0.12f, 0.7f), new Color(0.76f, 0.74f, 0.7f, 1f));
        Transform sign = CreatePrimitive(root.transform, "Sign", PrimitiveType.Cube, new Vector3(0f, 1.45f, -0.18f), new Vector3(0.9f, 0.34f, 0.08f), new Color(0.15f, 0.16f, 0.18f, 1f));
        SignPosts(root.transform, 1.45f - 0.17f, 0.4f);
        TextMesh stateLabel = null;
        TextMesh detailLabel = null;

        if (top != null)
        {
            CreatePrimitive(top, "Marker", PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.12f, 0.04f, 0.12f), new Color(0.87f, 0.8f, 0.44f, 1f));
            detailLabel = CreateLabel(top, decision == CaravanDecisionAction.ReturnToCamp ? "LEAVE" : "REST", new Vector3(0f, 0.28f, -0.2f), 28, 0.045f);
        }

        if (pedestal != null)
        {
            CreateLabel(pedestal, labelText);
        }

        if (sign != null)
        {
            CreateLabel(sign, decision == CaravanDecisionAction.ReturnToCamp ? "Camp" : "Overnight", new Vector3(0f, 0.08f, -0.55f), 34, 0.05f);
            stateLabel = CreateLabel(sign, "READY", new Vector3(0f, -0.1f, -0.55f), 28, 0.045f);
        }

        button.ConfigureRuntimeCaravanVisuals(root.GetComponentsInChildren<Renderer>(), stateLabel, detailLabel);
    }

    private void CreateExecuteButton(string objectName, string labelText, Vector3 position, Color accentColor)
    {
        GameObject root = new GameObject(objectName, typeof(BoxCollider), typeof(TravelButton));
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        BoxCollider collider = root.GetComponent<BoxCollider>();
        collider.size = new Vector3(1.5f, 1.45f, 1.1f);
        collider.center = new Vector3(0f, 0.72f, 0f);

        TravelButton button = root.GetComponent<TravelButton>();
        button.ConfigureCaravanExecute();

        Transform baseBlock = CreatePrimitive(root.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1f, 0.96f), accentColor);
        Transform plate = CreatePrimitive(root.transform, "Plate", PrimitiveType.Cylinder, new Vector3(0f, 1.08f, 0f), new Vector3(0.26f, 0.05f, 0.26f), new Color(0.92f, 0.83f, 0.38f, 1f));
        Transform sign = CreatePrimitive(root.transform, "Sign", PrimitiveType.Cube, new Vector3(0f, 1.62f, -0.18f), new Vector3(0.96f, 0.38f, 0.08f), new Color(0.17f, 0.17f, 0.2f, 1f));
        SignPosts(root.transform, 1.62f - 0.19f, 0.43f);
        TextMesh stateLabel = null;
        TextMesh detailLabel = null;

        if (baseBlock != null)
        {
            CreateLabel(baseBlock, labelText);
        }

        if (plate != null)
        {
            detailLabel = CreateLabel(plate, "RETURN", new Vector3(0f, 0.26f, 0f), 34, 0.05f);
        }

        if (sign != null)
        {
            CreateLabel(sign, "Execute", new Vector3(0f, 0.08f, -0.55f), 34, 0.05f);
            stateLabel = CreateLabel(sign, "STEP IN", new Vector3(0f, -0.1f, -0.55f), 28, 0.045f);
        }

        button.ConfigureRuntimeCaravanVisuals(root.GetComponentsInChildren<Renderer>(), stateLabel, detailLabel);
    }

    // The sign stands on two posts rising from the crate's top, so it does not float in the air (zone review).
    private void SignPosts(Transform root, float signBottom, float apart)
    {
        const float from = 0.9f;
        foreach (float side in new[] { -1f, 1f })
            CreatePrimitive(root, "Sign Post", PrimitiveType.Cube, new Vector3(side * apart, (from + signBottom + 0.12f) * 0.5f, -0.2f), new Vector3(0.06f, signBottom + 0.12f - from, 0.06f), new Color(0.3f, 0.2f, 0.13f, 1f));
    }

    private Transform CreatePrimitive(Transform parent, string objectName, PrimitiveType primitiveType, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject primitive = GameObject.CreatePrimitive(primitiveType);
        primitive.name = objectName;
        primitive.transform.SetParent(parent, false);
        primitive.transform.localPosition = localPosition;
        primitive.transform.localScale = localScale;

        Collider collider = primitive.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        Renderer renderer = primitive.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        return primitive.transform;
    }

    private TextMesh CreateLabel(Transform parent, string text)
    {
        // Written on the pedestal's face, under its top plate (it stood half above the box and half inside the plate,
        // so from behind it showed over the top, cut through), and small enough to fit the face (it overhung both sides).
        return CreateLabel(parent, text, new Vector3(0f, 0.22f, -0.54f), 38, 0.034f);
    }

    private TextMesh CreateLabel(Transform parent, string text, Vector3 localPosition, int fontSize, float characterSize)
    {
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = localPosition;
        labelObject.transform.localRotation = Quaternion.identity;

        TextMesh label = labelObject.AddComponent<TextMesh>();
        label.text = text;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = fontSize;
        label.characterSize = characterSize;
        label.color = new Color(0.96f, 0.93f, 0.84f, 1f);
        label.fontStyle = FontStyle.Bold;
        return label;
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}
