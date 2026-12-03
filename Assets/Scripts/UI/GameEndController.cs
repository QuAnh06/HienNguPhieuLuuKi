using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Manages VictoryPanel and GameOverPanel triggers, unscaled bounce animation, and Restart/Menu actions.</summary>
public class GameEndController : MonoBehaviour
{
    public static bool IsGameEnded { get; private set; }

    [Header("Scene Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float victoryDelaySeconds = 0.8f;

    [Header("Victory UI")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private Transform victoryFrame;
    [SerializeField] private Button victoryRestartButton;
    [SerializeField] private Button victoryMenuButton;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Transform gameOverFrame;
    [SerializeField] private Button gameOverRestartButton;
    [SerializeField] private Button gameOverMenuButton;

    private PlayerHealth playerHealth;

    private void Awake()
    {
        IsGameEnded = false;
        Time.timeScale = 1f;

        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (victoryRestartButton != null) victoryRestartButton.onClick.AddListener(RestartGame);
        if (victoryMenuButton != null) victoryMenuButton.onClick.AddListener(ReturnToMainMenu);
        if (gameOverRestartButton != null) gameOverRestartButton.onClick.AddListener(RestartGame);
        if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Start()
    {
        EnemyHealth.OnAnyEnemyDied += HandleEnemyDied;

        playerHealth = PlayerHealth.Instance;
        if (playerHealth != null)
        {
            playerHealth.OnPlayerDied += HandlePlayerDied;
        }
    }

    private void OnDestroy()
    {
        IsGameEnded = false;
        Time.timeScale = 1f;

        EnemyHealth.OnAnyEnemyDied -= HandleEnemyDied;
        if (playerHealth != null)
        {
            playerHealth.OnPlayerDied -= HandlePlayerDied;
        }

        if (victoryRestartButton != null) victoryRestartButton.onClick.RemoveListener(RestartGame);
        if (victoryMenuButton != null) victoryMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        if (gameOverRestartButton != null) gameOverRestartButton.onClick.RemoveListener(RestartGame);
        if (gameOverMenuButton != null) gameOverMenuButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    private void HandleEnemyDied()
    {
        if (IsGameEnded) return;

        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>();
        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead) return;
        }

        IsGameEnded = true;
        StartCoroutine(VictoryDelayRoutine());
    }

    private void HandlePlayerDied()
    {
        if (IsGameEnded) return;
        ShowGameOver();
    }

    private IEnumerator VictoryDelayRoutine()
    {
        yield return new WaitForSecondsRealtime(victoryDelaySeconds);
        ShowVictory();
    }

    public void ShowVictory()
    {
        IsGameEnded = true;
        Time.timeScale = 0f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victoryFrame != null) StartCoroutine(PopScaleRoutine(victoryFrame));
        }
    }

    public void ShowGameOver()
    {
        IsGameEnded = true;
        Time.timeScale = 0f;
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (gameOverFrame != null) StartCoroutine(PopScaleRoutine(gameOverFrame));
        }
    }

    private IEnumerator PopScaleRoutine(Transform target)
    {
        target.localScale = Vector3.one * 0.7f;

        float t1 = 0f;
        const float dur1 = 0.16f;
        while (t1 < dur1)
        {
            t1 += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.7f, 1.05f, Mathf.Clamp01(t1 / dur1));
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        float t2 = 0f;
        const float dur2 = 0.10f;
        while (t2 < dur2)
        {
            t2 += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.05f, 1.0f, Mathf.Clamp01(t2 / dur2));
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        target.localScale = Vector3.one;
    }

    public void RestartGame()
    {
        IsGameEnded = false;
        Time.timeScale = 1f;
        EconomyManager existingEconomy = FindAnyObjectByType<EconomyManager>();
        if (existingEconomy != null) existingEconomy.ResetGold();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        IsGameEnded = false;
        Time.timeScale = 1f;
        EconomyManager existingEconomy = FindAnyObjectByType<EconomyManager>();
        if (existingEconomy != null) existingEconomy.ResetGold();
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
