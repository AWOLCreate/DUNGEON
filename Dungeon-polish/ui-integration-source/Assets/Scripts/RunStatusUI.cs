using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RunStatusUI : MonoBehaviour
{
    private const string RootName = "RunStatusUI";

    private static RunStatusUI instance;

    [SerializeField] private Text objectiveText;
    [SerializeField] private Text noticeText;
    [SerializeField] private Image noticeBackground;

    private readonly Queue<string> pendingNotices = new Queue<string>();
    private Coroutine noticeRoutine;

    public static void Ensure()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindAnyObjectByType<RunStatusUI>();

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
            typeof(RunStatusUI));

        instance = root.GetComponent<RunStatusUI>();
        instance.BuildUI();
    }

    private void OnEnable()
    {
        if (RunManager.Instance != null)
        {
            RunManager.Instance.NoticeRaised += HandleNoticeRaised;
        }
    }

    private void OnDisable()
    {
        if (RunManager.Instance != null)
        {
            RunManager.Instance.NoticeRaised -= HandleNoticeRaised;
        }

        pendingNotices.Clear();

        if (noticeRoutine != null)
        {
            StopCoroutine(noticeRoutine);
            noticeRoutine = null;
        }
    }

    private float nextRefresh;
    private void Update()
    {
        if (objectiveText == null || RunManager.Instance == null)
        {
            return;
        }

        // The title menu is not play: no contract line or notices over it.
        bool onTitle = GuildHud.Showing || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == TitleScreen.SceneName;
        Canvas own = GetComponent<Canvas>();
        if (own != null && own.enabled == onTitle) own.enabled = !onTitle;
        if (onTitle) return;

        // RR-010: the objective is rebuilt four times a second, not every frame.
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;
        string text = RunManager.Instance.GetCurrentObjectiveText();
        if (objectiveText.text != text) objectiveText.text = text;
    }

    private void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        GameObject objectiveObject = new GameObject("ObjectiveText", typeof(RectTransform), typeof(Text));
        objectiveObject.transform.SetParent(transform, false);

        RectTransform objectiveRect = objectiveObject.GetComponent<RectTransform>();
        objectiveRect.anchorMin = new Vector2(0.5f, 1f);
        objectiveRect.anchorMax = new Vector2(0.5f, 1f);
        objectiveRect.pivot = new Vector2(0.5f, 1f);
        objectiveRect.anchoredPosition = new Vector2(0f, -16f);
        objectiveRect.sizeDelta = new Vector2(1180f, 30f);

        objectiveText = objectiveObject.GetComponent<Text>();
        objectiveText.alignment = TextAnchor.MiddleCenter;
        objectiveText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        objectiveText.fontSize = 20;
        objectiveText.color = new Color(0.96f, 0.94f, 0.89f, 0.95f);

        GameObject noticeBackgroundObject = new GameObject("NoticeBackground", typeof(RectTransform), typeof(Image));
        noticeBackgroundObject.transform.SetParent(transform, false);

        RectTransform noticeBackgroundRect = noticeBackgroundObject.GetComponent<RectTransform>();
        noticeBackgroundRect.anchorMin = new Vector2(0.5f, 1f);
        noticeBackgroundRect.anchorMax = new Vector2(0.5f, 1f);
        noticeBackgroundRect.pivot = new Vector2(0.5f, 1f);
        noticeBackgroundRect.anchoredPosition = new Vector2(0f, -62f);
        noticeBackgroundRect.sizeDelta = new Vector2(920f, 72f);

        noticeBackground = noticeBackgroundObject.GetComponent<Image>();
        noticeBackground.color = new Color(0.1f, 0.1f, 0.12f, 0f);
        noticeBackground.enabled = false;

        GameObject noticeObject = new GameObject("NoticeText", typeof(RectTransform), typeof(Text));
        noticeObject.transform.SetParent(noticeBackgroundObject.transform, false);

        RectTransform noticeRect = noticeObject.GetComponent<RectTransform>();
        noticeRect.anchorMin = Vector2.zero;
        noticeRect.anchorMax = Vector2.one;
        noticeRect.offsetMin = new Vector2(18f, 8f);
        noticeRect.offsetMax = new Vector2(-18f, -8f);

        noticeText = noticeObject.GetComponent<Text>();
        noticeText.alignment = TextAnchor.MiddleCenter;
        noticeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        noticeText.fontSize = 22;
        noticeText.horizontalOverflow = HorizontalWrapMode.Wrap;
        noticeText.verticalOverflow = VerticalWrapMode.Overflow;
        noticeText.color = new Color(1f, 0.96f, 0.9f, 0f);
    }

    private void HandleNoticeRaised(string message)
    {
        if (noticeText == null || noticeBackground == null || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        pendingNotices.Enqueue(message);

        if (noticeRoutine == null)
        {
            noticeRoutine = StartCoroutine(ProcessNoticesRoutine());
        }
    }

    private IEnumerator ProcessNoticesRoutine()
    {
        while (pendingNotices.Count > 0)
        {
            string message = pendingNotices.Dequeue();
            noticeText.text = message;
            noticeBackground.enabled = true;

            float fadeInDuration = 0.15f;
            float holdDuration = Mathf.Clamp(1.8f + message.Length * 0.012f, 2.1f, 4.1f);
            float fadeOutDuration = 0.35f;

            yield return FadeNotice(0f, 1f, fadeInDuration);
            yield return new WaitForSeconds(holdDuration);
            yield return FadeNotice(1f, 0f, fadeOutDuration);
        }

        noticeBackground.enabled = false;
        noticeText.text = string.Empty;
        noticeRoutine = null;
    }

    private IEnumerator FadeNotice(float from, float to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(from, to, elapsed / duration);
            noticeBackground.color = new Color(0.075f, 0.07f, 0.065f, 0.88f * alpha);
            noticeText.color = new Color(0.93f, 0.89f, 0.78f, alpha);
            yield return null;
        }
    }
}
