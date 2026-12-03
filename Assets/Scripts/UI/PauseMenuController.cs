using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Controls the in-game Pause button, PausePanel overlay, and Resume/Restart/Exit actions.</summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("Scene Navigation")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("UI References")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button exitButton;

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);

        if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.AddListener(RestartGame);
        if (exitButton != null) exitButton.onClick.AddListener(ExitToMainMenu);
    }

    private void Update()
    {
        if (GameEndController.IsGameEnded) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (pauseButton != null) pauseButton.onClick.RemoveListener(TogglePause);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
        if (exitButton != null) exitButton.onClick.RemoveListener(ExitToMainMenu);
    }

    public void TogglePause()
    {
        if (GameEndController.IsGameEnded) return;

        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        EconomyManager existingEconomy = FindAnyObjectByType<EconomyManager>();
        if (existingEconomy != null) existingEconomy.ResetGold();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ExitToMainMenu()
    {
        Time.timeScale = 1f;
        EconomyManager existingEconomy = FindAnyObjectByType<EconomyManager>();
        if (existingEconomy != null) existingEconomy.ResetGold();
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
