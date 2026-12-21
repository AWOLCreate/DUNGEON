using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CombatFeedbackUI : MonoBehaviour
{
    private const string RootName = "CombatFeedbackUI";

    private static CombatFeedbackUI instance;

    [SerializeField] private Image hitMarker;
    [SerializeField] private RectTransform crosshairRoot;

    private Coroutine hitMarkerRoutine;

    public static void Ensure()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindAnyObjectByType<CombatFeedbackUI>();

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
            typeof(CombatFeedbackUI));

        instance = root.GetComponent<CombatFeedbackUI>();
        instance.BuildUI();
    }

    public static void ShowHitMarker()
    {
        if(!AudioCuePlayer.Enabled(1))return;
        Ensure();

        if (instance != null)
        {
            instance.PlayHitMarker();
        }
    }

    void LateUpdate()
    {
        if(!crosshairRoot)return;
        bool visible=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!=TitleScreen.SceneName;
        if(crosshairRoot.gameObject.activeSelf!=visible)crosshairRoot.gameObject.SetActive(visible);
    }

    private void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        crosshairRoot = CreateCrosshair();
        hitMarker = CreateCenteredImage("HitMarker", new Vector2(18f, 18f), new Color(1f, 0.95f, 0.9f, 0f));
        hitMarker.enabled = false;
    }

    private Image CreateCenteredImage(string objectName, Vector2 size, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(transform, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        rect.localRotation = Quaternion.Euler(0,0,45);
        return image;
    }

    private RectTransform CreateCrosshair()
    {
        GameObject rootObject = new GameObject("CrosshairRoot", typeof(RectTransform));
        rootObject.transform.SetParent(transform, false);

        RectTransform rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(36f, 36f);

        Color crosshairColor = new Color(1f, 1f, 1f, 0.9f);
        CreateCrosshairPiece(rootRect, "Top", new Vector2(0f, 8f), new Vector2(2f, 8f), crosshairColor);
        CreateCrosshairPiece(rootRect, "Bottom", new Vector2(0f, -8f), new Vector2(2f, 8f), crosshairColor);
        CreateCrosshairPiece(rootRect, "Left", new Vector2(-8f, 0f), new Vector2(8f, 2f), crosshairColor);
        CreateCrosshairPiece(rootRect, "Right", new Vector2(8f, 0f), new Vector2(8f, 2f), crosshairColor);
        CreateCrosshairPiece(rootRect, "CenterDot", Vector2.zero, new Vector2(3f, 3f), new Color(1f, 0.98f, 0.92f, 0.95f));

        return rootRect;
    }

    private void CreateCrosshairPiece(RectTransform parent, string pieceName, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject pieceObject = new GameObject(pieceName, typeof(RectTransform), typeof(Image));
        pieceObject.transform.SetParent(parent, false);

        RectTransform pieceRect = pieceObject.GetComponent<RectTransform>();
        pieceRect.anchorMin = new Vector2(0.5f, 0.5f);
        pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
        pieceRect.pivot = new Vector2(0.5f, 0.5f);
        pieceRect.anchoredPosition = anchoredPosition;
        pieceRect.sizeDelta = size;

        Image pieceImage = pieceObject.GetComponent<Image>();
        pieceImage.color = color;
    }

    private void PlayHitMarker()
    {
        if (hitMarker == null)
        {
            return;
        }

        if (hitMarkerRoutine != null)
        {
            StopCoroutine(hitMarkerRoutine);
        }

        hitMarkerRoutine = StartCoroutine(HitMarkerRoutine());
    }

    private IEnumerator HitMarkerRoutine()
    {
        RectTransform rect = hitMarker.rectTransform;
        hitMarker.enabled = true;
        hitMarker.color = new Color(1f, 0.95f, 0.9f, 0.9f);
        rect.sizeDelta = new Vector2(11f, 11f);

        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            hitMarker.color = new Color(1f, 0.95f, 0.9f, Mathf.Lerp(0.9f, 0f, t));
            rect.sizeDelta = Vector2.Lerp(new Vector2(11f, 11f), new Vector2(5f, 5f), t);
            yield return null;
        }

        hitMarker.enabled = false;
        hitMarkerRoutine = null;
    }
}
