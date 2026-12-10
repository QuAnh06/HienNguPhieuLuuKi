using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles Game Over UI when the Player dies in portal-based stages without prematurely showing
/// Victory when all enemies are cleared (allowing the Player to walk into the Portal).
/// </summary>
public class StageEndGameController : MonoBehaviour
{
    public static bool IsGameEnded { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnEnterPlayMode()
    {
        IsGameEnded = false;
    }

    [Header("Scene Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Game Over UI")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Transform gameOverFrame;
    [SerializeField] private Button gameOverRestartButton;
    [SerializeField] private Button gameOverMenuButton;

    private PlayerHealth playerHealth;

    private void Awake()
    {
        IsGameEnded = false;
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (gameOverRestartButton != null) gameOverRestartButton.onClick.AddListener(RestartGame);
        if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Start()
    {
        playerHealth = PlayerHealth.Instance;
        if (playerHealth != null)
        {
            playerHealth.OnPlayerDied += HandlePlayerDied;
        }
    }

    private void OnDestroy()
    {
        IsGameEnded = false;
        if (playerHealth != null)
        {
            playerHealth.OnPlayerDied -= HandlePlayerDied;
        }

        if (gameOverRestartButton != null) gameOverRestartButton.onClick.RemoveListener(RestartGame);
        if (gameOverMenuButton != null) gameOverMenuButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    private void HandlePlayerDied()
    {
        if (IsGameEnded) return;
        IsGameEnded = true;
        Time.timeScale = 0f;
        CampaignAudioManager.Instance?.PlayGameOverStinger();

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (gameOverFrame != null) StartCoroutine(PopScaleRoutine(gameOverFrame));
        }
    }

    public void RestartGame()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        CampaignProgressManager.ResetAllProgress();
        IsGameEnded = false;
        Time.timeScale = 1f;
        EconomyManager eco = FindAnyObjectByType<EconomyManager>();
        if (eco != null) eco.ResetGold();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        CampaignAudioManager.Instance?.PlayUiClick();
        CampaignProgressManager.ResetAllProgress();
        IsGameEnded = false;
        Time.timeScale = 1f;
        EconomyManager eco = FindAnyObjectByType<EconomyManager>();
        if (eco != null) eco.ResetGold();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private IEnumerator PopScaleRoutine(Transform target)
    {
        target.localScale = Vector3.one * 0.7f;
        float t = 0f;
        while (t < 0.16f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.7f, 1.05f, Mathf.Clamp01(t / 0.16f));
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
    }
}
