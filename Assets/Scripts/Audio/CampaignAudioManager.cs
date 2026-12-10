using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent campaign audio controller (DontDestroyOnLoad) managing BGM crossfades,
/// per-map ambience loops, pitch-varied SFX, Pause ducking, and PlayerPrefs volume/mute state.
/// </summary>
public class CampaignAudioManager : MonoBehaviour
{
    public static CampaignAudioManager Instance { get; private set; }
    public static event Action OnAudioSettingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnEnterPlayMode()
    {
        Instance = null;
        OnAudioSettingsChanged = null;
    }

    private const string PrefBgmVol = "FQ_BGMVol";
    private const string PrefSfxVol = "FQ_SFXVol";
    private const string PrefMuted = "FQ_Muted";

    public enum MusicTrack { None, MainMenu, Map2Bright, Map1Gloomy, GameOver }

    [Header("BGM Tracks")]
    [SerializeField] private AudioClip bgmMainMenu;
    [SerializeField] private AudioClip bgmMap2Bright;
    [SerializeField] private AudioClip bgmMap1Gloomy;
    [SerializeField] private AudioClip bgmGameOverStinger;

    [Header("Ambience Loops")]
    [SerializeField] private AudioClip ambForestDay;
    [SerializeField] private AudioClip ambForestNight;

    [Header("Combat & Movement SFX")]
    [SerializeField] private AudioClip sfxSwordSwing;
    [SerializeField] private AudioClip sfxBowShoot;
    [SerializeField] private AudioClip sfxStaffLaser;
    [SerializeField] private AudioClip sfxDash;
    [SerializeField] private AudioClip sfxWeaponSwitch;
    [SerializeField] private AudioClip sfxFootstepGrass;

    [Header("Character & Enemy SFX")]
    [SerializeField] private AudioClip sfxEnemyHit;
    [SerializeField] private AudioClip sfxEnemyDieSlime;
    [SerializeField] private AudioClip sfxEnemyDieDark;
    [SerializeField] private AudioClip sfxPlayerHurt;
    [SerializeField] private AudioClip sfxPlayerDie;

    [Header("Breakables & Pickups SFX")]
    [SerializeField] private AudioClip sfxWoodHit;
    [SerializeField] private AudioClip sfxWoodBreak;
    [SerializeField] private AudioClip sfxCoinPickup;
    [SerializeField] private AudioClip sfxHeartPickup;

    [Header("Portal SFX")]
    [SerializeField] private AudioClip sfxPortalLocked;
    [SerializeField] private AudioClip sfxPortalUnlock;
    [SerializeField] private AudioClip sfxPortalEnter;
    [SerializeField] private AudioClip sfxPortalArrive;

    [Header("UI SFX")]
    [SerializeField] private AudioClip sfxUiHover;
    [SerializeField] private AudioClip sfxUiClick;
    [SerializeField] private AudioClip sfxUiPlayStart;

    [Header("Base Mix Levels")]
    [Range(0f, 1f)] [SerializeField] private float baseBgmMix = 0.48f;
    [Range(0f, 1f)] [SerializeField] private float baseAmbienceMix = 0.24f;
    [Range(0f, 1f)] [SerializeField] private float baseSfxMix = 0.85f;

    public float BgmVolume { get; private set; } = 0.75f;
    public float SfxVolume { get; private set; } = 0.85f;
    public bool IsMuted { get; private set; } = false;
    public MusicTrack CurrentTrack { get; private set; } = MusicTrack.None;

    private AudioSource bgmA;
    private AudioSource bgmB;
    private bool usingBgmA = true;
    private AudioSource ambienceSource;
    private AudioSource sfxSource;
    private AudioSource uiSource;

    private float bgmAWeight = 0f;
    private float bgmBWeight = 0f;
    private float ambienceWeight = 0f;
    private float duckFactor = 1f;

    private Coroutine crossfadeRoutine;
    private Coroutine ambienceFadeRoutine;

    private float lastCoinTime = -10f;
    private int coinCombo = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVol, 0.75f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.85f));
        IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;

        bgmA = CreateSource("BGM_A", true);
        bgmB = CreateSource("BGM_B", true);
        ambienceSource = CreateSource("Ambience", true);
        sfxSource = CreateSource("SFX", false);
        uiSource = CreateSource("UI_SFX", false);

        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVolumesImmediate();
    }

    private void Start()
    {
        // Trigger initial music for whichever scene we started directly in
        HandleSceneMusic(SceneManager.GetActiveScene().name);
    }

    private void Update()
    {
        // Smoothly duck gameplay BGM while Pause or Coming Soon modal freezes timeScale
        bool shouldDuck = Time.timeScale == 0f
            && (CurrentTrack == MusicTrack.Map2Bright || CurrentTrack == MusicTrack.Map1Gloomy);
        float targetDuck = shouldDuck ? 0.38f : 1f;
        if (!Mathf.Approximately(duckFactor, targetDuck))
        {
            duckFactor = Mathf.MoveTowards(duckFactor, targetDuck, Time.unscaledDeltaTime * 3.2f);
            ApplyVolumesImmediate();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private AudioSource CreateSource(string childName, bool loop)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(transform, false);
        AudioSource src = child.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        HandleSceneMusic(scene.name);
    }

    private void HandleSceneMusic(string sceneName)
    {
        if (sceneName == "final1")
        {
            PlayMap1GloomyMusic();
        }
        else if (sceneName == "MainMenu")
        {
            if (CampaignProgressManager.ShouldSkipStartMenu())
            {
                PlayMap2BrightMusic();
            }
            else
            {
                PlayMainMenuMusic();
            }
        }
    }

    // ── Volume & Mute API ────────────────────────────────────────────────────

    public void SetBgmVolume(float value)
    {
        BgmVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
        PlayerPrefs.Save();
        ApplyVolumesImmediate();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        PlayerPrefs.Save();
        ApplyVolumesImmediate();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumesImmediate();
        OnAudioSettingsChanged?.Invoke();
    }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
        if (!IsMuted) PlayUiClick();
    }

    private void ApplyVolumesImmediate()
    {
        float muteMul = IsMuted ? 0f : 1f;
        float bgmMaster = BgmVolume * baseBgmMix * duckFactor * muteMul;
        float ambMaster = BgmVolume * baseAmbienceMix * duckFactor * muteMul;

        if (bgmA != null) bgmA.volume = bgmAWeight * bgmMaster;
        if (bgmB != null) bgmB.volume = bgmBWeight * bgmMaster;
        if (ambienceSource != null) ambienceSource.volume = ambienceWeight * ambMaster;
    }

    // ── BGM & Ambience Control ───────────────────────────────────────────────

    public void PlayMainMenuMusic()
    {
        if (CurrentTrack == MusicTrack.MainMenu && GetActiveBgm().isPlaying) return;
        CurrentTrack = MusicTrack.MainMenu;
        CrossfadeBgm(bgmMainMenu, true, 0.85f);
        FadeAmbience(null, 0.6f);
    }

    public void PlayMap2BrightMusic()
    {
        if (CurrentTrack == MusicTrack.Map2Bright && GetActiveBgm().isPlaying) return;
        CurrentTrack = MusicTrack.Map2Bright;
        CrossfadeBgm(bgmMap2Bright, true, 1.0f);
        FadeAmbience(ambForestDay, 1.0f);
    }

    public void PlayMap1GloomyMusic()
    {
        if (CurrentTrack == MusicTrack.Map1Gloomy && GetActiveBgm().isPlaying) return;
        CurrentTrack = MusicTrack.Map1Gloomy;
        CrossfadeBgm(bgmMap1Gloomy, true, 1.2f);
        FadeAmbience(ambForestNight, 1.1f);
    }

    public void PlayGameOverStinger()
    {
        CurrentTrack = MusicTrack.GameOver;
        FadeAmbience(null, 0.4f);
        CrossfadeBgm(bgmGameOverStinger, false, 0.35f);
    }

    public AudioSource GetActiveBgm() => usingBgmA ? bgmA : bgmB;

    private void CrossfadeBgm(AudioClip nextClip, bool loop, float duration)
    {
        if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);
        crossfadeRoutine = StartCoroutine(CrossfadeBgmRoutine(nextClip, loop, duration));
    }

    private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip, bool loop, float duration)
    {
        AudioSource outgoing = usingBgmA ? bgmA : bgmB;
        AudioSource incoming = usingBgmA ? bgmB : bgmA;
        bool incomingIsA = !usingBgmA;
        usingBgmA = incomingIsA;

        float outStart = incomingIsA ? bgmBWeight : bgmAWeight;

        if (nextClip != null)
        {
            incoming.clip = nextClip;
            incoming.loop = loop;
            incoming.volume = 0f;
            incoming.Play();
        }
        else
        {
            incoming.Stop();
            incoming.clip = null;
        }

        float dur = Mathf.Max(0.05f, duration);
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            float inW = nextClip != null ? p : 0f;
            float outW = Mathf.Lerp(outStart, 0f, p);

            if (incomingIsA) { bgmAWeight = inW; bgmBWeight = outW; }
            else { bgmBWeight = inW; bgmAWeight = outW; }

            ApplyVolumesImmediate();
            yield return null;
        }

        if (incomingIsA) { bgmAWeight = nextClip != null ? 1f : 0f; bgmBWeight = 0f; }
        else { bgmBWeight = nextClip != null ? 1f : 0f; bgmAWeight = 0f; }

        if (outgoing != null) outgoing.Stop();
        ApplyVolumesImmediate();
        crossfadeRoutine = null;
    }

    private void FadeAmbience(AudioClip nextClip, float duration)
    {
        if (ambienceFadeRoutine != null) StopCoroutine(ambienceFadeRoutine);
        ambienceFadeRoutine = StartCoroutine(FadeAmbienceRoutine(nextClip, duration));
    }

    private IEnumerator FadeAmbienceRoutine(AudioClip nextClip, float duration)
    {
        if (ambienceSource == null) yield break;

        if (ambienceSource.isPlaying && ambienceSource.clip != nextClip)
        {
            float startW = ambienceWeight;
            float t = 0f;
            float half = Mathf.Max(0.05f, duration * 0.45f);
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                ambienceWeight = Mathf.Lerp(startW, 0f, Mathf.Clamp01(t / half));
                ApplyVolumesImmediate();
                yield return null;
            }
            ambienceSource.Stop();
        }

        if (nextClip == null)
        {
            ambienceWeight = 0f;
            ambienceSource.clip = null;
            ApplyVolumesImmediate();
            yield break;
        }

        if (ambienceSource.clip != nextClip || !ambienceSource.isPlaying)
        {
            ambienceSource.clip = nextClip;
            ambienceSource.loop = true;
            ambienceSource.Play();
        }

        float tIn = 0f;
        float fadeIn = Mathf.Max(0.05f, duration * 0.55f);
        float fromW = ambienceWeight;
        while (tIn < fadeIn)
        {
            tIn += Time.unscaledDeltaTime;
            ambienceWeight = Mathf.Lerp(fromW, 1f, Mathf.Clamp01(tIn / fadeIn));
            ApplyVolumesImmediate();
            yield return null;
        }

        ambienceWeight = 1f;
        ApplyVolumesImmediate();
        ambienceFadeRoutine = null;
    }

    // ── SFX Playback API ─────────────────────────────────────────────────────

    private void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f)
    {
        if (clip == null || IsMuted || sfxSource == null) return;
        sfxSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * SfxVolume * baseSfxMix));
    }

    private void PlayUi(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (clip == null || IsMuted || uiSource == null) return;
        uiSource.pitch = pitch;
        uiSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * SfxVolume * baseSfxMix));
    }

    public void PlaySwordSwing() => PlaySfx(sfxSwordSwing, 0.72f, 0.92f, 1.08f);
    public void PlayBowShoot() => PlaySfx(sfxBowShoot, 0.78f, 0.95f, 1.06f);
    public void PlayStaffLaser() => PlaySfx(sfxStaffLaser, 0.76f, 0.94f, 1.06f);
    public void PlayDash() => PlaySfx(sfxDash, 0.62f, 0.95f, 1.08f);
    public void PlayWeaponSwitch() => PlaySfx(sfxWeaponSwitch, 0.48f, 0.96f, 1.04f);
    public void PlayFootstep() => PlaySfx(sfxFootstepGrass, 0.28f, 0.88f, 1.14f);

    public void PlayEnemyHit() => PlaySfx(sfxEnemyHit, 0.70f, 0.90f, 1.12f);
    public void PlayEnemyDie(bool isSlime) => PlaySfx(isSlime ? sfxEnemyDieSlime : sfxEnemyDieDark, 0.80f, 0.92f, 1.08f);
    public void PlayPlayerHurt() => PlaySfx(sfxPlayerHurt, 0.88f, 0.94f, 1.04f);
    public void PlayPlayerDie() => PlaySfx(sfxPlayerDie, 0.92f, 0.98f, 1.02f);

    public void PlayWoodHit() => PlaySfx(sfxWoodHit, 0.78f, 0.92f, 1.08f);
    public void PlayWoodBreak() => PlaySfx(sfxWoodBreak, 0.86f, 0.92f, 1.06f);

    public void PlayCoinPickup()
    {
        if (sfxCoinPickup == null || IsMuted || sfxSource == null) return;
        if (Time.unscaledTime - lastCoinTime < 0.45f) coinCombo = Mathf.Min(coinCombo + 1, 5);
        else coinCombo = 0;
        lastCoinTime = Time.unscaledTime;

        float pitch = 1.0f + coinCombo * 0.06f;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(sfxCoinPickup, Mathf.Clamp01(0.75f * SfxVolume * baseSfxMix));
    }

    public void PlayHeartPickup() => PlaySfx(sfxHeartPickup, 0.82f, 0.98f, 1.04f);

    public void PlayPortalLocked() => PlayUi(sfxPortalLocked, 0.75f, 0.95f);
    public void PlayPortalUnlock() => PlayUi(sfxPortalUnlock, 0.88f, 1.0f);
    public void PlayPortalEnter() => PlayUi(sfxPortalEnter, 0.88f, 1.0f);
    public void PlayPortalArrive() => PlayUi(sfxPortalArrive, 0.78f, 1.0f);

    public void PlayUiHover() => PlayUi(sfxUiHover, 0.28f, 1.02f);
    public void PlayUiClick() => PlayUi(sfxUiClick, 0.68f, 1.0f);
    public void PlayUiPlayStart() => PlayUi(sfxUiPlayStart, 0.88f, 1.0f);
}
