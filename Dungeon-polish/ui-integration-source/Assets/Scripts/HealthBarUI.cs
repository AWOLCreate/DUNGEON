using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    private const string RootName = "HealthBarUI";

    [SerializeField] private Health targetHealth;
    [SerializeField] private Image fillImage;
    [SerializeField] private RectTransform fillRect;
    [SerializeField] private Image deathOverlayImage;
    [SerializeField] private Image damageOverlayImage;
    [SerializeField] private Text deathText;
    [SerializeField] private Text healthValueText;
    [SerializeField] private float damageFlashDuration = 0.14f;

    private Coroutine damageFlashRoutine;

    public static void Ensure(Health health)
    {
        if (health == null)
        {
            return;
        }

        HealthBarUI existing = FindAnyObjectByType<HealthBarUI>();

        if (existing == null)
        {
            GameObject root = new GameObject(
                RootName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(HealthBarUI));

            existing = root.GetComponent<HealthBarUI>();
            existing.BuildUI();
        }

        existing.BindTargetHealth(health);
    }

    private void Update()
    {
        if (fillRect) fillRect.parent.gameObject.SetActive(!GuildHud.Showing);
        if (fillImage == null || targetHealth == null)
        {
            return;
        }

        float percent = targetHealth.HealthPercent;
        if (fillRect != null)
        {
            fillRect.anchorMax = new Vector2(percent, 1f);
        }

        fillImage.color = Color.Lerp(new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.85f, 0.2f), percent);

        if (healthValueText != null)
        {
            string statusLabel = percent <= 0.2f ? "CRITICAL" : (percent <= 0.45f ? "HURT" : "STABLE");
            healthValueText.text = $"{targetHealth.CurrentHealth}/{targetHealth.maxHealth}  {statusLabel}";
            healthValueText.color = percent <= 0.2f
                ? new Color(1f, 0.72f, 0.72f)
                : (percent <= 0.45f ? new Color(1f, 0.9f, 0.52f) : new Color(0.9f, 0.96f, 0.9f));
        }

        bool isDead = targetHealth.IsDead;

        if (deathOverlayImage != null)
        {
            deathOverlayImage.enabled = isDead;
        }

        if (deathText != null)
        {
            deathText.enabled = isDead;
        }
    }

    private void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject backgroundObject = new GameObject("HealthBarBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(transform, false);

        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0f, 1f);
        backgroundRect.anchorMax = new Vector2(0f, 1f);
        backgroundRect.pivot = new Vector2(0f, 1f);
        backgroundRect.anchoredPosition = new Vector2(24f, -152f);
        backgroundRect.sizeDelta = new Vector2(240f, 24f);

        Image backgroundImage = backgroundObject.GetComponent<Image>();
        backgroundImage.color = new Color(0.08f, 0.08f, 0.08f, 0.9f);

        GameObject fillObject = new GameObject("HealthBarFill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(backgroundObject.transform, false);

        fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);

        fillImage = fillObject.GetComponent<Image>();
        fillImage.color = new Color(0.2f, 0.85f, 0.2f);

        GameObject healthTextObject = new GameObject("HealthValueText", typeof(RectTransform), typeof(Text));
        healthTextObject.transform.SetParent(backgroundObject.transform, false);

        RectTransform healthTextRect = healthTextObject.GetComponent<RectTransform>();
        healthTextRect.anchorMin = new Vector2(0f, 0f);
        healthTextRect.anchorMax = new Vector2(1f, 1f);
        healthTextRect.offsetMin = Vector2.zero;
        healthTextRect.offsetMax = Vector2.zero;

        healthValueText = healthTextObject.GetComponent<Text>();
        healthValueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        healthValueText.fontSize = 15;
        healthValueText.alignment = TextAnchor.MiddleCenter;
        healthValueText.fontStyle = FontStyle.Bold;
        healthValueText.color = new Color(0.9f, 0.96f, 0.9f);

        GameObject deathOverlayObject = new GameObject("DeathOverlay", typeof(RectTransform), typeof(Image));
        deathOverlayObject.transform.SetParent(transform, false);

        RectTransform deathOverlayRect = deathOverlayObject.GetComponent<RectTransform>();
        deathOverlayRect.anchorMin = Vector2.zero;
        deathOverlayRect.anchorMax = Vector2.one;
        deathOverlayRect.offsetMin = Vector2.zero;
        deathOverlayRect.offsetMax = Vector2.zero;

        deathOverlayImage = deathOverlayObject.GetComponent<Image>();
        deathOverlayImage.color = new Color(0.15f, 0f, 0f, 0.55f);
        deathOverlayImage.enabled = false;

        GameObject damageOverlayObject = new GameObject("DamageOverlay", typeof(RectTransform), typeof(Image));
        damageOverlayObject.transform.SetParent(transform, false);

        RectTransform damageOverlayRect = damageOverlayObject.GetComponent<RectTransform>();
        damageOverlayRect.anchorMin = Vector2.zero;
        damageOverlayRect.anchorMax = Vector2.one;
        damageOverlayRect.offsetMin = Vector2.zero;
        damageOverlayRect.offsetMax = Vector2.zero;

        damageOverlayImage = damageOverlayObject.GetComponent<Image>();
        damageOverlayImage.color = new Color(0.6f, 0.05f, 0.05f, 0f);
        damageOverlayImage.enabled = false;

        GameObject deathTextObject = new GameObject("DeathText", typeof(RectTransform), typeof(Text));
        deathTextObject.transform.SetParent(deathOverlayObject.transform, false);

        RectTransform deathTextRect = deathTextObject.GetComponent<RectTransform>();
        deathTextRect.anchorMin = new Vector2(0.5f, 0.5f);
        deathTextRect.anchorMax = new Vector2(0.5f, 0.5f);
        deathTextRect.pivot = new Vector2(0.5f, 0.5f);
        deathTextRect.anchoredPosition = Vector2.zero;
        deathTextRect.sizeDelta = new Vector2(500f, 120f);

        deathText = deathTextObject.GetComponent<Text>();
        deathText.text = "You Died";
        deathText.alignment = TextAnchor.MiddleCenter;
        deathText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        deathText.fontSize = 48;
        deathText.fontStyle = FontStyle.Bold;
        deathText.color = new Color(1f, 0.95f, 0.95f, 1f);
        deathText.enabled = false;
    }

    private void BindTargetHealth(Health health)
    {
        if (targetHealth == health)
        {
            return;
        }

        if (targetHealth != null)
        {
            targetHealth.DamageTaken -= HandleDamageTaken;
        }

        targetHealth = health;

        if (targetHealth != null)
        {
            targetHealth.DamageTaken += HandleDamageTaken;
        }
    }

    private void HandleDamageTaken(int amount)
    {
        if (damageOverlayImage == null)
        {
            return;
        }

        if (damageFlashRoutine != null)
        {
            StopCoroutine(damageFlashRoutine);
        }

        damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
    }

    private IEnumerator DamageFlashRoutine()
    {
        damageOverlayImage.enabled = true;
        damageOverlayImage.color = new Color(0.6f, 0.05f, 0.05f, 0.22f);

        float elapsed = 0f;

        while (elapsed < damageFlashDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0.22f, 0f, elapsed / damageFlashDuration);
            damageOverlayImage.color = new Color(0.6f, 0.05f, 0.05f, alpha);
            yield return null;
        }

        damageOverlayImage.enabled = false;
        damageFlashRoutine = null;
    }
}
