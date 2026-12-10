using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Connects Start Menu Mute button and PausePanel BGM/SFX volume sliders + Mute button
/// to CampaignAudioManager, staying synced across scenes via OnAudioSettingsChanged.
/// </summary>
public class AudioSettingsUI : MonoBehaviour
{
    [Header("Optional Volume Sliders")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private TMP_Text bgmValueText;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("Optional Mute Toggle Button")]
    [SerializeField] private Button muteButton;
    [SerializeField] private TMP_Text muteButtonLabel;
    [SerializeField] private string unmutedLabel = "ÂM THANH: BẬT";
    [SerializeField] private string mutedLabel = "ÂM THANH: TẮT";

    private bool suppressCallbacks = false;

    private void Awake()
    {
        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(OnBgmSliderChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        if (muteButton != null) muteButton.onClick.AddListener(OnMuteClicked);
    }

    private void OnEnable()
    {
        CampaignAudioManager.OnAudioSettingsChanged += RefreshUI;
        RefreshUI();
    }

    private void OnDisable()
    {
        CampaignAudioManager.OnAudioSettingsChanged -= RefreshUI;
    }

    private void OnDestroy()
    {
        if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(OnBgmSliderChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxSliderChanged);
        if (muteButton != null) muteButton.onClick.RemoveListener(OnMuteClicked);
    }

    public void RefreshUI()
    {
        CampaignAudioManager mgr = CampaignAudioManager.Instance;
        float bgm = mgr != null ? mgr.BgmVolume : PlayerPrefs.GetFloat("FQ_BGMVol", 0.75f);
        float sfx = mgr != null ? mgr.SfxVolume : PlayerPrefs.GetFloat("FQ_SFXVol", 0.85f);
        bool muted = mgr != null ? mgr.IsMuted : PlayerPrefs.GetInt("FQ_Muted", 0) == 1;

        suppressCallbacks = true;
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(bgm);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        suppressCallbacks = false;

        if (bgmValueText != null) bgmValueText.text = $"Nhạc nền: {Mathf.RoundToInt(bgm * 100f)}%";
        if (sfxValueText != null) sfxValueText.text = $"Hiệu ứng: {Mathf.RoundToInt(sfx * 100f)}%";
        if (muteButtonLabel != null)
        {
            muteButtonLabel.text = muted ? mutedLabel : unmutedLabel;
            muteButtonLabel.color = muted ? new Color(1f, 0.58f, 0.52f, 1f) : new Color(0.95f, 1f, 0.82f, 1f);
        }
    }

    private void OnBgmSliderChanged(float value)
    {
        if (suppressCallbacks) return;
        if (CampaignAudioManager.Instance != null)
        {
            if (CampaignAudioManager.Instance.IsMuted && value > 0.01f)
                CampaignAudioManager.Instance.SetMuted(false);
            CampaignAudioManager.Instance.SetBgmVolume(value);
        }
        RefreshUI();
    }

    private void OnSfxSliderChanged(float value)
    {
        if (suppressCallbacks) return;
        if (CampaignAudioManager.Instance != null)
        {
            if (CampaignAudioManager.Instance.IsMuted && value > 0.01f)
                CampaignAudioManager.Instance.SetMuted(false);
            CampaignAudioManager.Instance.SetSfxVolume(value);
        }
        RefreshUI();
    }

    private void OnMuteClicked()
    {
        CampaignAudioManager.Instance?.ToggleMute();
        RefreshUI();
    }
}
