using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent DontDestroyOnLoad manager that plays a smooth portal fade-out -> title beat ->
/// async scene load -> fade-in + player arrival pop animation between campaign scenes.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    private static SceneTransitionManager instance;

    public static SceneTransitionManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<SceneTransitionManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("[SceneTransitionManager]");
                    instance = go.AddComponent<SceneTransitionManager>();
                }
            }
            return instance;
        }
    }

    public static bool IsTransitioning { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnEnterPlayMode()
    {
        instance = null;
        IsTransitioning = false;
    }

    private Canvas overlayCanvas;
    private Image fadeImage;
    private Image vortexRingImage;
    private TextMeshProUGUI titleText;
    private Sprite ringSprite;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlayUI();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            IsTransitioning = false;
            instance = null;
        }
    }

    public void TransitionToScene(string sceneName, string subtitle = "", Color? portalTint = null)
    {
        if (IsTransitioning || string.IsNullOrEmpty(sceneName)) return;
        StartCoroutine(TransitionRoutine(sceneName, subtitle, portalTint ?? new Color(0.28f, 0.78f, 1f, 1f)));
    }

    private IEnumerator TransitionRoutine(string sceneName, string subtitle, Color tint)
    {
        IsTransitioning = true;
        overlayCanvas.enabled = true;
        fadeImage.raycastTarget = true;

        if (titleText != null)
        {
            titleText.text = subtitle;
            titleText.color = new Color(0.92f, 0.96f, 1f, 0f);
        }

        if (vortexRingImage != null)
        {
            vortexRingImage.color = new Color(tint.r, tint.g, tint.b, 0f);
            vortexRingImage.rectTransform.localScale = Vector3.one * 0.15f;
        }

        // Phase 1: Portal ring burst + Fade to deep dark indigo-black (0.48s)
        const float fadeOutDuration = 0.48f;
        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / fadeOutDuration);
            float ease = p * p * (3f - 2f * p);

            fadeImage.color = new Color(0.03f, 0.04f, 0.08f, ease);

            if (vortexRingImage != null)
            {
                float ringScale = Mathf.Lerp(0.15f, 3.6f, ease);
                vortexRingImage.rectTransform.localScale = Vector3.one * ringScale;
                vortexRingImage.rectTransform.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
                float ringAlpha = Mathf.Sin(p * Mathf.PI) * 0.75f;
                vortexRingImage.color = new Color(tint.r, tint.g, tint.b, ringAlpha);
            }

            if (titleText != null && !string.IsNullOrEmpty(subtitle))
            {
                float textAlpha = Mathf.Clamp01((p - 0.35f) / 0.65f);
                titleText.color = new Color(0.92f, 0.96f, 1f, textAlpha);
            }

            yield return null;
        }

        fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 1f);
        if (vortexRingImage != null) vortexRingImage.color = new Color(tint.r, tint.g, tint.b, 0f);

        // Phase 2: Load destination scene asynchronously
        Time.timeScale = 1f;
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone)
            {
                yield return null;
            }
        }

        // Brief dramatic hold so new scene initializes cleanly
        yield return new WaitForSecondsRealtime(0.28f);

        // Prepare gentle arrival pop-in for Player in the new scene
        Transform arrivedPlayer = null;
        Vector3 playerOrigScale = Vector3.one;
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            arrivedPlayer = pc.transform;
            playerOrigScale = arrivedPlayer.localScale;
            arrivedPlayer.localScale = playerOrigScale * 0.2f;
        }

        // Phase 3: Smooth fade-in revealing the new map + player pop-in (0.58s)
        CampaignAudioManager.Instance?.PlayPortalArrive();
        const float fadeInDuration = 0.58f;
        t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / fadeInDuration);
            float ease = p * p * (3f - 2f * p);

            fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 1f - ease);

            if (titleText != null && !string.IsNullOrEmpty(subtitle))
            {
                titleText.color = new Color(0.92f, 0.96f, 1f, Mathf.Clamp01(1f - p * 1.8f));
            }

            if (arrivedPlayer != null)
            {
                float pop = Mathf.Clamp01(p / 0.65f);
                float overshoot = Mathf.Sin(pop * Mathf.PI * 0.5f);
                arrivedPlayer.localScale = Vector3.Lerp(playerOrigScale * 0.2f, playerOrigScale, overshoot);
            }

            yield return null;
        }

        if (arrivedPlayer != null) arrivedPlayer.localScale = playerOrigScale;
        fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 0f);
        fadeImage.raycastTarget = false;
        overlayCanvas.enabled = false;
        IsTransitioning = false;
    }

    private void BuildOverlayUI()
    {
        overlayCanvas = gameObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 500;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // Fullscreen fade curtain
        GameObject fadeGO = new GameObject("FadeCurtain", typeof(RectTransform));
        fadeGO.transform.SetParent(transform, false);
        RectTransform frt = fadeGO.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fadeImage = fadeGO.AddComponent<Image>();
        fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 0f);
        fadeImage.raycastTarget = false;

        // Procedural glowing ring for vortex pulse
        ringSprite = CreateGlowRingSprite();
        GameObject ringGO = new GameObject("PortalVortexRing", typeof(RectTransform));
        ringGO.transform.SetParent(transform, false);
        RectTransform rrt = ringGO.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0.5f);
        rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.sizeDelta = new Vector2(420f, 420f);
        vortexRingImage = ringGO.AddComponent<Image>();
        vortexRingImage.sprite = ringSprite;
        vortexRingImage.color = new Color(0.3f, 0.8f, 1f, 0f);
        vortexRingImage.raycastTarget = false;

        // Subtitle text
        GameObject textGO = new GameObject("TransitionTitle", typeof(RectTransform));
        textGO.transform.SetParent(transform, false);
        RectTransform trt = textGO.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.5f);
        trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.sizeDelta = new Vector2(900f, 120f);
        titleText = textGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "";
        titleText.fontSize = 40f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.92f, 0.96f, 1f, 0f);
        titleText.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null) titleText.font = TMP_Settings.defaultFontAsset;

        overlayCanvas.enabled = false;
    }

    private static Sprite CreateGlowRingSprite()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                float swirl = 0.82f + 0.18f * Mathf.Sin(angle * 6f + r * 10f);
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.68f) / 0.14f, 2f)) * swirl;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(ring)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
