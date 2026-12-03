using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Handles Main Menu navigation, scene loading, and the How-To-Play GuidePanel.</summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene Navigation")]
    [SerializeField] private string gameplaySceneName = "SampleScene";

    [Header("UI References")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button guideButton;
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private Button closeGuideButton;

    private void Awake()
    {
        if (guidePanel != null) guidePanel.SetActive(false);

        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (guideButton != null) guideButton.onClick.AddListener(OnGuideClicked);
        if (closeGuideButton != null) closeGuideButton.onClick.AddListener(OnCloseGuideClicked);
    }

    private void Update()
    {
        if (guidePanel != null && guidePanel.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            OnCloseGuideClicked();
        }
    }

    private void OnDestroy()
    {
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (guideButton != null) guideButton.onClick.RemoveListener(OnGuideClicked);
        if (closeGuideButton != null) closeGuideButton.onClick.RemoveListener(OnCloseGuideClicked);
    }

    public void OnPlayClicked()
    {
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OnGuideClicked()
    {
        if (guidePanel != null) guidePanel.SetActive(true);
    }

    public void OnCloseGuideClicked()
    {
        if (guidePanel != null) guidePanel.SetActive(false);
    }
}
