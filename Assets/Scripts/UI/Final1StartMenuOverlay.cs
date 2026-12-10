using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shows the MainMenuCanvas from buttonmenu.unity as an in-scene start screen overlay
/// inside MainMenu.unity, pausing gameplay until the player clicks CHƠI — then plays
/// a smooth zoom/slide/fade-out reveal animation into the game world.
/// </summary>
public class Final1StartMenuOverlay : MonoBehaviour
{
    [Header("Menu Buttons & Panels")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button guideButton;
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private Button closeGuideButton;

    [Header("Gameplay UI Hidden While Start Menu Is Open")]
    [SerializeField] private GameObject[] gameplayCanvasesToToggle;

    [Header("Play Click Transition Animation")]
    [SerializeField] private float buttonPopDuration = 0.14f;
    [SerializeField] private float exitAnimDuration = 0.48f;

    private bool isMenuOpen = true;
    private bool isStartingGame = false;
    private bool inputsLocked = false;
    private CanvasGroup menuCanvasGroup;
    private RectTransform backgroundRect;
    private RectTransform titleBannerRect;
    private RectTransform buttonsContainerRect;
    private Vector3 bgOrigScale = Vector3.one;
    private Vector2 bannerOrigPos = Vector2.zero;
    private Vector2 btnsOrigPos = Vector2.zero;

    private PlayerController cachedPlayerController;
    private PlayerCombat cachedPlayerCombat;
    private ActiveWeapon cachedActiveWeapon;
    private ActiveInventory cachedActiveInventory;
    private PauseMenuController cachedPauseController;

    private void Awake()
    {
        if (guidePanel != null) guidePanel.SetActive(false);

        menuCanvasGroup = GetComponent<CanvasGroup>();
        if (menuCanvasGroup == null) menuCanvasGroup = gameObject.AddComponent<CanvasGroup>();

        Transform bg = transform.Find("Background");
        if (bg != null)
        {
            backgroundRect = bg.GetComponent<RectTransform>();
            if (backgroundRect != null) bgOrigScale = backgroundRect.localScale;
        }
        Transform banner = transform.Find("TitleBanner");
        if (banner != null)
        {
            titleBannerRect = banner.GetComponent<RectTransform>();
            if (titleBannerRect != null) bannerOrigPos = titleBannerRect.anchoredPosition;
        }
        Transform btns = transform.Find("ButtonsContainer");
        if (btns != null)
        {
            buttonsContainerRect = btns.GetComponent<RectTransform>();
            if (buttonsContainerRect != null) btnsOrigPos = buttonsContainerRect.anchoredPosition;
        }

        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (guideButton != null) guideButton.onClick.AddListener(OnGuideClicked);
        if (closeGuideButton != null) closeGuideButton.onClick.AddListener(OnCloseGuideClicked);

        // Lock immediately on frame 0 if we are going to show the start menu (not a portal return)
        if (!CampaignProgressManager.ShouldSkipStartMenu())
        {
            Time.timeScale = 0f;
            SetGameplayInputsLocked(true);
        }
    }

    private static void ApplyRuntimeTextOutlinesSafe(Transform root)
    {
        if (root == null) return;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(false);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text txt = texts[i];
            if (txt == null || !txt.gameObject.activeInHierarchy || txt.font == null || txt.fontSharedMaterial == null) continue;
            txt.outlineWidth = txt.name == "TitleText" ? 0.25f : 0.20f;
            txt.outlineColor = new Color32(36, 18, 8, 255);
        }
    }

    private void Start()
    {
        CampaignProgressManager.EnsureInitialized();

        // If the player returned to MainMenu via a portal from Map 1, skip the intro menu overlay!
        if (CampaignProgressManager.ShouldSkipStartMenu())
        {
            isMenuOpen = false;
            isStartingGame = false;
            if (guidePanel != null) guidePanel.SetActive(false);
            SetGameplayCanvasesActive(true);
            SetGameplayInputsLocked(false);
            Time.timeScale = 1f;
            CampaignAudioManager.Instance?.PlayMap2BrightMusic();
            gameObject.SetActive(false);
            return;
        }

        // Run in Start() so this executes after PauseMenuController / StageEndGameController Awake()
        OpenMenu();
        ApplyRuntimeTextOutlinesSafe(transform);
    }

    private void Update()
    {
        if (!isMenuOpen && !isStartingGame) return;

        // Keep game world strictly frozen while Start Menu or its exit transition is active
        if (Time.timeScale != 0f) Time.timeScale = 0f;

        if (isStartingGame) return;

        if (guidePanel != null && guidePanel.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            OnCloseGuideClicked();
        }
    }

    private void OnDestroy()
    {
        if (isMenuOpen || isStartingGame || inputsLocked)
        {
            SetGameplayInputsLocked(false);
            Time.timeScale = 1f;
        }

        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (guideButton != null) guideButton.onClick.RemoveListener(OnGuideClicked);
        if (closeGuideButton != null) closeGuideButton.onClick.RemoveListener(OnCloseGuideClicked);
    }

    public void OpenMenu()
    {
        isMenuOpen = true;
        isStartingGame = false;
        Time.timeScale = 0f;
        SetGameplayInputsLocked(true);
        if (backgroundRect != null) backgroundRect.localScale = bgOrigScale;
        if (titleBannerRect != null) titleBannerRect.anchoredPosition = bannerOrigPos;
        if (buttonsContainerRect != null) buttonsContainerRect.anchoredPosition = btnsOrigPos;
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 1f;
            menuCanvasGroup.interactable = true;
            menuCanvasGroup.blocksRaycasts = true;
        }
        SetGameplayCanvasesActive(false);
        gameObject.SetActive(true);
        CampaignAudioManager.Instance?.PlayMainMenuMusic();
    }

    public void OnPlayClicked()
    {
        if (isStartingGame || !isMenuOpen) return;
        isStartingGame = true;
        CampaignAudioManager.Instance?.PlayUiPlayStart();
        CampaignAudioManager.Instance?.PlayMap2BrightMusic();
        if (guidePanel != null) guidePanel.SetActive(false);
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }
        StartCoroutine(PlayStartAnimationRoutine());
    }

    private IEnumerator PlayStartAnimationRoutine()
    {
        // Phase 1: Snappy button press pop (unscaled time so it runs smoothly at timeScale = 0)
        Transform playTf = playButton != null ? playButton.transform : null;
        Vector3 playOrigScale = playTf != null ? playTf.localScale : Vector3.one;

        float t = 0f;
        while (t < buttonPopDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / buttonPopDuration);
            if (playTf != null)
            {
                float s = p < 0.5f
                    ? Mathf.Lerp(1f, 1.12f, p * 2f)
                    : Mathf.Lerp(1.12f, 0.94f, (p - 0.5f) * 2f);
                playTf.localScale = playOrigScale * s;
            }
            yield return null;
        }
        if (playTf != null) playTf.localScale = playOrigScale;

        // Enable gameplay canvases faded out first so they blend smoothly into view (keep inputs locked!)
        SetGameplayCanvasesActive(true);
        SetGameplayInputsLocked(true);
        CanvasGroup[] hudGroups = PrepareGameplayCanvasGroups(0f);

        // Phase 2: Dive-into-forest zoom on Background + Banner slides up + Buttons slide down + Menu fades out
        Vector2 bannerStart = titleBannerRect != null ? titleBannerRect.anchoredPosition : Vector2.zero;
        Vector2 btnsStart = buttonsContainerRect != null ? buttonsContainerRect.anchoredPosition : Vector2.zero;
        Vector3 bgStartScale = backgroundRect != null ? backgroundRect.localScale : Vector3.one;

        t = 0f;
        while (t < exitAnimDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / exitAnimDuration);
            float easeInOut = p * p * (3f - 2f * p);
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);

            if (titleBannerRect != null)
                titleBannerRect.anchoredPosition = bannerStart + new Vector2(0f, 190f * easeOut);

            if (buttonsContainerRect != null)
                buttonsContainerRect.anchoredPosition = btnsStart + new Vector2(0f, -190f * easeOut);

            if (backgroundRect != null)
                backgroundRect.localScale = bgStartScale * Mathf.Lerp(1f, 1.15f, easeInOut);

            if (menuCanvasGroup != null)
                menuCanvasGroup.alpha = 1f - easeInOut;

            // Begin bringing in HUD during the second half of menu dissolve
            float hudAlpha = Mathf.Clamp01((p - 0.45f) / 0.55f);
            SetCanvasGroupsAlpha(hudGroups, hudAlpha);

            yield return null;
        }

        // Phase 3: Finish HUD alpha cleanly, unlock player controls, and unpause gameplay
        SetCanvasGroupsAlpha(hudGroups, 1f);
        isMenuOpen = false;
        isStartingGame = false;
        Time.timeScale = 1f;
        SetGameplayInputsLocked(false);
        gameObject.SetActive(false);
    }

    public void OnGuideClicked()
    {
        if (isStartingGame) return;
        CampaignAudioManager.Instance?.PlayUiClick();
        if (guidePanel != null)
        {
            guidePanel.SetActive(true);
            ApplyRuntimeTextOutlinesSafe(guidePanel.transform);
        }
    }

    public void OnCloseGuideClicked()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        if (guidePanel != null) guidePanel.SetActive(false);
    }

    private void CacheGameplayControllers()
    {
        if (cachedPlayerController == null) cachedPlayerController = FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (cachedPlayerCombat == null) cachedPlayerCombat = FindAnyObjectByType<PlayerCombat>(FindObjectsInactive.Include);
        if (cachedActiveWeapon == null) cachedActiveWeapon = FindAnyObjectByType<ActiveWeapon>(FindObjectsInactive.Include);
        if (cachedActiveInventory == null) cachedActiveInventory = FindAnyObjectByType<ActiveInventory>(FindObjectsInactive.Include);
        if (cachedPauseController == null) cachedPauseController = FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
    }

    private void SetGameplayInputsLocked(bool locked)
    {
        inputsLocked = locked;
        CacheGameplayControllers();

        // Unlock ActiveWeapon before ActiveInventory so weapon equips cleanly on start
        if (cachedActiveWeapon != null) cachedActiveWeapon.enabled = !locked;
        if (cachedPlayerController != null) cachedPlayerController.enabled = !locked;
        if (cachedPlayerCombat != null) cachedPlayerCombat.enabled = !locked;
        if (cachedActiveInventory != null) cachedActiveInventory.enabled = !locked;
        if (cachedPauseController != null) cachedPauseController.enabled = !locked;
    }

    private void SetGameplayCanvasesActive(bool active)
    {
        if (gameplayCanvasesToToggle == null) return;
        foreach (GameObject go in gameplayCanvasesToToggle)
        {
            if (go != null) go.SetActive(active);
        }
    }

    private CanvasGroup[] PrepareGameplayCanvasGroups(float initialAlpha)
    {
        if (gameplayCanvasesToToggle == null) return System.Array.Empty<CanvasGroup>();
        CanvasGroup[] groups = new CanvasGroup[gameplayCanvasesToToggle.Length];
        for (int i = 0; i < gameplayCanvasesToToggle.Length; i++)
        {
            GameObject go = gameplayCanvasesToToggle[i];
            if (go == null) continue;
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            cg.alpha = initialAlpha;
            groups[i] = cg;
        }
        return groups;
    }

    private static void SetCanvasGroupsAlpha(CanvasGroup[] groups, float alpha)
    {
        if (groups == null) return;
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] != null) groups[i].alpha = alpha;
        }
    }
}
