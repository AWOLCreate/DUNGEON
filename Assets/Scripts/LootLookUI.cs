using TMPro;
using UnityEngine;

public class LootLookUI : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float inspectRange = 5f;
    [SerializeField] private float labelGap = 0.024f;

    private Transform labelRoot;
    private PlayerAttack owner;
    private TextMeshPro worldLabel;
    private Renderer panelRenderer;
    private Transform panelTransform;
    private const float LabelScale = 0.076f;
    private const float PanelPaddingX = 0.04f;
    private const float PanelPaddingY = 0.027f;

    private void Awake()
    {
        owner=GetComponent<PlayerAttack>();
        if (playerCamera == null)
        {
            PlayerAttack playerAttack = GetComponent<PlayerAttack>();

            if (playerAttack != null)
            {
                playerCamera = playerAttack.playerCamera;
            }
        }

        CreateWorldLabel();
    }

    private void Update()
    {
        if (playerCamera == null || worldLabel == null || labelRoot == null)
        {
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));

        RaycastHit hit;
        if (owner ? owner.TryGetCenterHit(out hit) : Physics.Raycast(ray, out hit, inspectRange))
        {
            LootItem loot = hit.collider.GetComponent<LootItem>();

            if (loot != null)
            {
                ShowLootLabel(loot);
                return;
            }
        }

        labelRoot.gameObject.SetActive(false);
    }

    private void ShowLootLabel(LootItem loot)
    {
        labelRoot.gameObject.SetActive(true);
        Inventory inventory = owner ? owner.GetComponent<Inventory>() : DungeonParty.Local<Inventory>();
        bool tooHeavy = inventory != null && !inventory.CanAddItem(loot.GetData());
        string weightLine = $"{loot.weight*loot.quantity:0.#} wt";
        string carryLine = tooHeavy ? "\n<size=54%>NO ROOM</size>" : string.Empty;
        worldLabel.text = $"<size=58%>{loot.itemName.ToUpper()} x{loot.quantity}</size>\n<size=92%>{loot.TotalValue}g  {weightLine}</size>{carryLine}";
        worldLabel.color = tooHeavy ? new Color(1f, 0.82f, 0.78f, 1f) : new Color(0.95f, 0.9f, 0.76f, 1f);

        if (panelRenderer != null)
        {
            Color panelColor = tooHeavy ? new Color(0.34f, 0.16f, 0.16f, 0.62f) : new Color(0.25f, 0.25f, 0.28f, 0.54f);

            if (panelRenderer.sharedMaterial != null)
            {
                if (panelRenderer.sharedMaterial.HasProperty("_BaseColor"))
                {
                    panelRenderer.sharedMaterial.SetColor("_BaseColor", panelColor);
                }
                else if (panelRenderer.sharedMaterial.HasProperty("_Color"))
                {
                    panelRenderer.sharedMaterial.color = panelColor;
                }
            }
        }

        ResizePanelToText();

        labelRoot.position = GetLabelPosition(loot);

        Vector3 toCamera = labelRoot.position - playerCamera.transform.position;

        if (toCamera.sqrMagnitude > 0.001f)
        {
            labelRoot.rotation = Quaternion.LookRotation(toCamera.normalized);
        }
    }

    private void CreateWorldLabel()
    {
        GameObject rootObject = new GameObject("LootWorldLabelRoot");
        rootObject.transform.SetParent(transform, false);
        labelRoot = rootObject.transform;

        GameObject panelObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        panelObject.name = "LootWorldLabelPanel";
        panelObject.transform.SetParent(labelRoot, false);
        panelTransform = panelObject.transform;
        panelTransform.localPosition = new Vector3(0f, 0f, 0.015f);
        panelTransform.localScale = new Vector3(0.24f, 0.13f, 1f);

        Collider panelCollider = panelObject.GetComponent<Collider>();

        if (panelCollider != null)
        {
            Destroy(panelCollider);
        }

        panelRenderer = panelObject.GetComponent<Renderer>();
        panelRenderer.sharedMaterial = CreatePanelMaterial();
        panelRenderer.sortingOrder = 0;

        GameObject labelObject = new GameObject("LootWorldLabelText");
        labelObject.transform.SetParent(labelRoot, false);
        labelObject.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        labelObject.transform.localScale = Vector3.one * LabelScale;

        worldLabel = labelObject.AddComponent<TextMeshPro>();
        worldLabel.alignment = TextAlignmentOptions.Center;
        worldLabel.fontSize = 8.7f;
        worldLabel.textWrappingMode = TextWrappingModes.NoWrap;
        worldLabel.color = new Color(0.95f, 0.9f, 0.76f, 1f);
        worldLabel.outlineWidth = 0.14f;
        worldLabel.outlineColor = new Color(0.04f, 0.04f, 0.04f, 0.92f);
        worldLabel.lineSpacing = -26f;
        worldLabel.font = LoadLootFont();
        worldLabel.GetComponent<Renderer>().sortingOrder = 1;

        labelRoot.gameObject.SetActive(false);
    }

    private TMP_FontAsset LoadLootFont()
    {
        TMP_FontAsset bangersFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers SDF");

        if (bangersFont != null)
        {
            return bangersFont;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private Material CreatePanelMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }

        Material material = new Material(shader);
        Color panelColor = new Color(0.25f, 0.25f, 0.28f, 0.54f);

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", panelColor);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (material.HasProperty("_Cull"))
            {
                material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            }
        }
        else if (material.HasProperty("_Color"))
        {
            material.color = panelColor;
        }

        return material;
    }

    private void ResizePanelToText()
    {
        if (worldLabel == null || panelTransform == null)
        {
            return;
        }

        Vector2 preferredSize = worldLabel.GetPreferredValues(worldLabel.text);
        float panelWidth = Mathf.Max(0.14f, preferredSize.x * LabelScale + PanelPaddingX);
        float panelHeight = Mathf.Max(0.08f, preferredSize.y * LabelScale + PanelPaddingY);
        panelTransform.localScale = new Vector3(panelWidth, panelHeight, 1f);
    }

    private Vector3 GetLabelPosition(LootItem loot)
    {
        Collider lootCollider = loot.GetComponent<Collider>();

        if (lootCollider != null)
        {
            Bounds bounds = lootCollider.bounds;
            return GetAnchoredPosition(bounds);
        }

        Renderer lootRenderer = loot.GetComponentInChildren<Renderer>();

        if (lootRenderer != null)
        {
            Bounds bounds = lootRenderer.bounds;
            return GetAnchoredPosition(bounds);
        }

        return loot.transform.position + Vector3.up * (GetPanelHalfHeight() + labelGap);
    }

    private Vector3 GetAnchoredPosition(Bounds bounds)
    {
        return new Vector3(bounds.center.x, bounds.max.y + GetPanelHalfHeight() + labelGap, bounds.center.z);
    }

    private float GetPanelHalfHeight()
    {
        if (panelTransform == null)
        {
            return 0.04f;
        }

        return panelTransform.localScale.y * 0.5f;
    }
}
