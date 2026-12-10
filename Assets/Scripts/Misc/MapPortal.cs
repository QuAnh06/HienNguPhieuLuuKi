using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interactive dimensional portal. Checks whether all enemies in the current scene are defeated,
/// shows a warning toast if enemies remain, and either plays a suction + scene-transition animation
/// to targetSceneName or reveals the "Đang cập nhật" panel.
/// </summary>
public class MapPortal : MonoBehaviour
{
    public enum PortalAction
    {
        LoadScene,
        ShowComingSoon
    }

    [Header("Portal Mode")]
    [SerializeField] private PortalAction portalAction = PortalAction.LoadScene;
    [SerializeField] private string targetSceneName = "final1";
    [SerializeField] private string transitionBannerText = "Đang tiến vào Khu Rừng U Ám...";
    [SerializeField] private bool requireAllEnemiesDefeated = true;
    [SerializeField] private bool useCustomArrivalSpawn = false;
    [SerializeField] private Vector3 arrivalSpawnPosition = Vector3.zero;
    [SerializeField] private string customUnlockedLabel = "Hãy vào cổng dịch chuyển";

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer portalRenderer;
    [SerializeField] private Light2D portalLight;
    [SerializeField] private TMP_Text worldStatusLabel;
    [SerializeField] private Color lockedLightColor = new Color(0.55f, 0.65f, 0.85f, 1f);
    [SerializeField] private Color unlockedLightColor = new Color(0.28f, 0.88f, 1.0f, 1f);
    [SerializeField] private float lockedLightIntensity = 0.7f;
    [SerializeField] private float unlockedLightIntensity = 2.0f;

    [Header("Toast Notification UI")]
    [SerializeField] private GameObject toastContainer;
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private float toastDuration = 2.6f;

    [Header("Coming Soon Panel UI (Map 1 Exit)")]
    [SerializeField] private GameObject comingSoonPanel;
    [SerializeField] private Transform comingSoonFrame;
    [SerializeField] private Button closeComingSoonButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private Vector3 basePosition;
    private Vector3 baseScale;
    private bool isTriggered = false;
    private bool announcedUnlock = false;
    private float lastWarningTime = -10f;
    private Coroutine toastCoroutine;

    private void Awake()
    {
        basePosition = transform.position;
        baseScale = transform.localScale;
        if (portalRenderer == null) portalRenderer = GetComponent<SpriteRenderer>();

        if (toastContainer != null) toastContainer.SetActive(false);
        if (comingSoonPanel != null) comingSoonPanel.SetActive(false);

        if (worldStatusLabel != null)
        {
            worldStatusLabel.outlineWidth = 0.22f;
            worldStatusLabel.outlineColor = new Color32(14, 16, 26, 255);
        }

        if (closeComingSoonButton != null) closeComingSoonButton.onClick.AddListener(CloseComingSoonPanel);
        if (restartButton != null) restartButton.onClick.AddListener(RestartCurrentScene);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Start()
    {
        CampaignProgressManager.EnsureInitialized();
        EnemyHealth.OnAnyEnemyDied += HandleEnemyDied;
        // Brief arrival grace cooldown so spawning near a return portal cannot immediately re-trigger
        lastWarningTime = Time.time;
        RefreshVisualState(false);
    }

    private void OnDestroy()
    {
        EnemyHealth.OnAnyEnemyDied -= HandleEnemyDied;
        if (closeComingSoonButton != null) closeComingSoonButton.onClick.RemoveListener(CloseComingSoonPanel);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartCurrentScene);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (isTriggered) return;

        // Gentle floating & breathing portal animation
        float bob = Mathf.Sin(Time.time * 2.4f) * 0.08f;
        transform.position = basePosition + new Vector3(0f, bob, 0f);

        float pulse = 1f + 0.045f * Mathf.Sin(Time.time * 3.6f);
        transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * (2f - pulse), baseScale.z);

        if (portalLight != null)
        {
            bool unlocked = !requireAllEnemiesDefeated || CountAliveEnemies() == 0;
            float baseInt = unlocked ? unlockedLightIntensity : lockedLightIntensity;
            portalLight.intensity = baseInt * (0.88f + 0.12f * Mathf.Sin(Time.time * 4.2f));
        }
    }

    private void HandleEnemyDied()
    {
        RefreshVisualState(true);
    }

    public int CountAliveEnemies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude);
        int alive = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && !enemies[i].IsDead)
            {
                alive++;
            }
        }
        return alive;
    }

    private void RefreshVisualState(bool allowAnnouncement)
    {
        int remaining = CountAliveEnemies();
        bool unlocked = !requireAllEnemiesDefeated || remaining == 0;

        if (portalLight != null)
        {
            portalLight.color = unlocked ? unlockedLightColor : lockedLightColor;
            portalLight.intensity = unlocked ? unlockedLightIntensity : lockedLightIntensity;
        }

        if (portalRenderer != null)
        {
            portalRenderer.color = unlocked ? Color.white : new Color(0.75f, 0.78f, 0.88f, 0.82f);
        }

        if (worldStatusLabel != null)
        {
            if (unlocked)
            {
                worldStatusLabel.text = string.IsNullOrEmpty(customUnlockedLabel)
                    ? "Hãy vào cổng dịch chuyển"
                    : customUnlockedLabel;
                worldStatusLabel.color = new Color(0.55f, 1f, 0.72f, 1f);
            }
            else
            {
                worldStatusLabel.text = $"Còn {remaining} quái";
                worldStatusLabel.color = new Color(1f, 0.82f, 0.56f, 1f);
            }
        }

        if (allowAnnouncement && requireAllEnemiesDefeated && unlocked && !announcedUnlock)
        {
            announcedUnlock = true;
            CampaignAudioManager.Instance?.PlayPortalUnlock();
            ShowToast("Hãy vào cổng dịch chuyển", new Color(0.55f, 1f, 0.72f, 1f));
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryActivatePortal(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // Allows re-checking if player is already standing near the portal when cleared or re-approaching
        if (Time.time - lastWarningTime >= toastDuration + 0.5f)
        {
            TryActivatePortal(other);
        }
    }

    private void TryActivatePortal(Collider2D other)
    {
        if (isTriggered || SceneTransitionManager.IsTransitioning) return;
        if (GameEndController.IsGameEnded || StageEndGameController.IsGameEnded) return;
        if (Time.timeScale <= 0f) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        int remaining = CountAliveEnemies();
        if (requireAllEnemiesDefeated && remaining > 0)
        {
            if (Time.time - lastWarningTime >= 1.2f)
            {
                lastWarningTime = Time.time;
                CampaignAudioManager.Instance?.PlayPortalLocked();
                ShowToast($"Cần tiêu diệt hết quái vật để mở cổng! (Còn {remaining} con)", new Color(1f, 0.82f, 0.45f, 1f));
            }
            return;
        }

        if (portalAction == PortalAction.LoadScene)
        {
            isTriggered = true;
            StartCoroutine(PortalSuctionAndTransitionRoutine(player));
        }
        else
        {
            OpenComingSoonPanel();
        }
    }

    private IEnumerator PortalSuctionAndTransitionRoutine(PlayerController player)
    {
        CampaignAudioManager.Instance?.PlayPortalEnter();
        // Lock player movement and weapon during portal suction
        player.enabled = false;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        Collider2D col = player.GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Vector3 startPos = player.transform.position;
        Vector3 startScale = player.transform.localScale;
        Vector3 targetCenter = transform.position;
        float startLight = portalLight != null ? portalLight.intensity : 1.5f;

        const float suctionDuration = 0.45f;
        float elapsed = 0f;
        while (elapsed < suctionDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / suctionDuration);
            float ease = p * p;

            player.transform.position = Vector3.Lerp(startPos, targetCenter, ease);
            player.transform.localScale = Vector3.Lerp(startScale, startScale * 0.15f, ease);
            player.transform.Rotate(0f, 0f, 540f * Time.deltaTime);

            if (portalLight != null)
            {
                portalLight.intensity = Mathf.Lerp(startLight, startLight * 2.4f, p);
            }
            yield return null;
        }

        if (useCustomArrivalSpawn)
        {
            CampaignProgressManager.PreparePortalTravel(targetSceneName, arrivalSpawnPosition);
        }
        SceneTransitionManager.Instance.TransitionToScene(targetSceneName, transitionBannerText, unlockedLightColor);
    }

    private void ShowToast(string message, Color textColor)
    {
        if (toastContainer == null || toastText == null) return;

        toastText.text = message;
        toastText.color = textColor;
        toastContainer.SetActive(true);

        if (toastCoroutine != null) StopCoroutine(toastCoroutine);
        toastCoroutine = StartCoroutine(HideToastAfterDelay());
    }

    private IEnumerator HideToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(toastDuration);
        if (toastContainer != null) toastContainer.SetActive(false);
        toastCoroutine = null;
    }

    public void OpenComingSoonPanel()
    {
        if (comingSoonPanel == null) return;
        if (comingSoonPanel.activeSelf) return;

        CampaignAudioManager.Instance?.PlayUiClick();
        Time.timeScale = 0f;
        comingSoonPanel.SetActive(true);
        if (comingSoonFrame != null) StartCoroutine(PopPanelRoutine(comingSoonFrame));
    }

    public void CloseComingSoonPanel()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        if (comingSoonPanel != null) comingSoonPanel.SetActive(false);
        Time.timeScale = 1f;
        lastWarningTime = Time.time;
    }

    public void RestartCurrentScene()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        CampaignProgressManager.ResetAllProgress();
        Time.timeScale = 1f;
        EconomyManager eco = FindAnyObjectByType<EconomyManager>();
        if (eco != null) eco.ResetGold();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        CampaignProgressManager.ResetAllProgress();
        Time.timeScale = 1f;
        EconomyManager eco = FindAnyObjectByType<EconomyManager>();
        if (eco != null) eco.ResetGold();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private IEnumerator PopPanelRoutine(Transform target)
    {
        target.localScale = Vector3.one * 0.72f;
        float t = 0f;
        while (t < 0.18f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.72f, 1.04f, Mathf.Clamp01(t / 0.18f));
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
    }
}
