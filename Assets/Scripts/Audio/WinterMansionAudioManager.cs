
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Четыре музыкальных состояния нашей игры.
public enum WinterMansionMusicState
{
    Menu,
    Exploration,
    Puzzle,
    Combat
}

public class WinterMansionAudioManager : MonoBehaviour
{
    public static WinterMansionAudioManager Instance { get; private set; }


    // =========================================
    // AUDIO SOURCES
    // =========================================

    [Header("Audio Sources")]

    [SerializeField] private AudioSource _musicSourceA;
    [SerializeField] private AudioSource _musicSourceB;
    [SerializeField] private AudioSource _sfxSource;


    // =========================================
    // MUSIC CLIPS
    // =========================================

    [Header("Music Tracks")]

    [SerializeField] private AudioClip _menuMusic;
    [SerializeField] private AudioClip _explorationMusic;
    [SerializeField] private AudioClip _puzzleMusic;
    [SerializeField] private AudioClip _combatMusic;


    // =========================================
    // MUSIC TRANSITION
    // =========================================

    [Header("Crossfade Settings")]

    [SerializeField, Min(0f)]
    private float _crossfadeDuration = 2.5f;


    // =========================================
    // DEFAULT VOLUME SETTINGS
    // =========================================

    [Header("Default Volume")]

    [SerializeField, Range(0f, 1f)]
    private float _defaultMasterVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float _defaultMusicVolume = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float _defaultSfxVolume = 1f;


    // =========================================
    // CURRENT VOLUME VALUES
    // =========================================

    private float _masterVolume;
    private float _musicVolume;
    private float _sfxVolume;

    private bool _isMuted;


    // =========================================
    // CURRENT GAME STATE
    // =========================================

    private bool _menuActive = true;
    private bool _puzzleActive;
    private bool _combatActive;
    
    //Чтобы проверяли когда умрет персонаж
    private bool _deathAudioActive;

    // =========================================
    // MUSIC SOURCE WEIGHTS
    // =========================================

    // 0 = источник выключен.
    // 1 = источник играет на полной громкости музыки.

    private float _sourceAWeight;
    private float _sourceBWeight;

    private Coroutine _musicFadeCoroutine;


    // =========================================
    // PUBLIC VALUES FOR MENU UI
    // =========================================

    public float MasterVolume => _masterVolume;
    public float MusicVolume => _musicVolume;
    public float SfxVolume => _sfxVolume;
    public bool IsMuted => _isMuted;


    // =========================================
    // PLAYER PREFS KEYS
    // =========================================

    private const string MASTER_KEY = "WM_MasterVolume";
    private const string MUSIC_KEY = "WM_MusicVolume";
    private const string SFX_KEY = "WM_SfxVolume";
    private const string MUTE_KEY = "WM_Muted";


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        LoadVolumeSettings();

        ConfigureMusicSource(_musicSourceA);
        ConfigureMusicSource(_musicSourceB);

        if (_sfxSource != null)
        {
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
        }

        ApplyVolumeSettings();
    }


    private void Start()
    {
        // Подписываемся на события существующей боевой системы.
        // CombatManager.cs мы не изменяем.

        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnCombatStarted += HandleCombatStarted;
            CombatManager.Instance.OnCombatEnded += HandleCombatEnded;
        }

        RefreshMusic();
    }


    private void OnDestroy()
    {
        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnCombatStarted -= HandleCombatStarted;
            CombatManager.Instance.OnCombatEnded -= HandleCombatEnded;
        }

        SaveVolumeSettings();

        if (Instance == this)
            Instance = null;
    }


    private void OnApplicationQuit()
    {
        SaveVolumeSettings();
    }


    private void ConfigureMusicSource(AudioSource source)
    {
        if (source == null)
            return;

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }


    // =========================================
    // MUSIC STATE CONTROL
    // =========================================

    public void SetMenuActive(bool active)
    {
        if (_menuActive == active)
            return;

        _menuActive = active;

        RefreshMusic();
    }


    public void SetPuzzleActive(bool active)
    {
        if (_puzzleActive == active)
            return;

        _puzzleActive = active;

        RefreshMusic();
    }

    public void BeginDeathAudio()
    {
        if (_deathAudioActive)
            return;

        _deathAudioActive = true;

        // Останавливаем текущий переход между музыкальными треками.
        StopCurrentFade();

        // Находим источник, который сейчас слышен громче.
        AudioSource dominantSource = GetLoudestPlayingSource();

        if (dominantSource != null)
        {
            AudioSource otherSource = GetOtherSource(dominantSource);

            // Останавливаем второй источник, чтобы не было
            // наложения боевой и исследовательской музыки.

            if (otherSource != null)
            {
                otherSource.Stop();
                SetSourceWeight(otherSource, 0f);
            }

            // Оставляем только текущую основную музыку.
            SetSourceWeight(dominantSource, 1f);

            ApplyMusicVolumes();
        }

        Debug.Log("AudioManager: Death audio transition started.");
    }


    private void HandleCombatStarted(
        IReadOnlyList<Combatant> combatants)
    {
        _combatActive = true;

        RefreshMusic();
    }


    private void HandleCombatEnded()
    {
        _combatActive = false;

        RefreshMusic();
    }


    // =========================================
    // SELECT CURRENT MUSIC
    // =========================================

    private WinterMansionMusicState GetDesiredMusicState()
    {
        // Приоритет состояний:
        // Menu > Puzzle > Combat > Exploration.

        if (_menuActive)
            return WinterMansionMusicState.Menu;

        if (_puzzleActive)
            return WinterMansionMusicState.Puzzle;

        if (_combatActive)
            return WinterMansionMusicState.Combat;

        return WinterMansionMusicState.Exploration;
    }


    private AudioClip GetMusicClip(WinterMansionMusicState state)
    {
        switch (state)
        {
            case WinterMansionMusicState.Menu:
                return _menuMusic;

            case WinterMansionMusicState.Exploration:
                return _explorationMusic;

            case WinterMansionMusicState.Puzzle:
                return _puzzleMusic;

            case WinterMansionMusicState.Combat:
                return _combatMusic;

            default:
                return null;
        }
    }


    private void RefreshMusic()
    {
        if (_deathAudioActive)
            return;
        
        WinterMansionMusicState state = GetDesiredMusicState();

        AudioClip targetClip = GetMusicClip(state);

        if (targetClip == null)
        {
            Debug.LogWarning(
                $"Music clip is not assigned for state: {state}",
                this
            );

            CrossfadeToSilence();
            return;
        }

        CrossfadeTo(targetClip);
    }


    // =========================================
    // CROSSFADE
    // =========================================

    private AudioSource GetLoudestPlayingSource()
    {
        bool aPlaying =
            _musicSourceA != null && _musicSourceA.isPlaying;

        bool bPlaying =
            _musicSourceB != null && _musicSourceB.isPlaying;

        if (!aPlaying && !bPlaying)
            return null;

        if (aPlaying && !bPlaying)
            return _musicSourceA;

        if (!aPlaying && bPlaying)
            return _musicSourceB;

        return _sourceAWeight >= _sourceBWeight
            ? _musicSourceA
            : _musicSourceB;
    }


    private AudioSource GetOtherSource(AudioSource source)
    {
        return source == _musicSourceA
            ? _musicSourceB
            : _musicSourceA;
    }


    private float GetSourceWeight(AudioSource source)
    {
        if (source == _musicSourceA)
            return _sourceAWeight;

        if (source == _musicSourceB)
            return _sourceBWeight;

        return 0f;
    }


    private void SetSourceWeight(AudioSource source, float weight)
    {
        if (source == _musicSourceA)
            _sourceAWeight = Mathf.Clamp01(weight);

        else if (source == _musicSourceB)
            _sourceBWeight = Mathf.Clamp01(weight);
    }


    private void CrossfadeTo(AudioClip clip)
    {
        if (_musicSourceA == null || _musicSourceB == null)
        {
            Debug.LogError(
                "Assign both MusicSourceA and MusicSourceB!",
                this
            );

            return;
        }

        AudioSource outgoing = GetLoudestPlayingSource();

        // Если нужный трек уже играет,
        // не запускаем его заново.

        if (outgoing != null && outgoing.clip == clip)
        {
            StopCurrentFade();

            AudioSource other = GetOtherSource(outgoing);

            if (other != null)
            {
                other.Stop();
                SetSourceWeight(other, 0f);
            }

            SetSourceWeight(outgoing, 1f);

            ApplyMusicVolumes();
            return;
        }

        StopCurrentFade();

        AudioSource incoming;

        if (outgoing != null)
            incoming = GetOtherSource(outgoing);
        else
            incoming = _musicSourceA;

        float outgoingWeight = outgoing != null
            ? GetSourceWeight(outgoing)
            : 0f;

        // Подготавливаем новый источник.
        incoming.Stop();
        incoming.clip = clip;
        incoming.loop = true;
        incoming.time = 0f;
        incoming.Play();

        SetSourceWeight(incoming, 0f);

        ApplyMusicVolumes();

        _musicFadeCoroutine = StartCoroutine(
            CrossfadeRoutine(outgoing, incoming, outgoingWeight)
        );
    }


    private IEnumerator CrossfadeRoutine(
        AudioSource outgoing,
        AudioSource incoming,
        float outgoingStartWeight)
    {
        float elapsed = 0f;

        if (_crossfadeDuration <= 0f)
        {
            if (outgoing != null)
            {
                outgoing.Stop();
                SetSourceWeight(outgoing, 0f);
            }

            SetSourceWeight(incoming, 1f);
            ApplyMusicVolumes();

            _musicFadeCoroutine = null;
            yield break;
        }

        while (elapsed < _crossfadeDuration)
        {
            // Важно: используется unscaledDeltaTime.
            // Музыка меняется даже при Time.timeScale = 0.

            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _crossfadeDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            if (outgoing != null)
            {
                SetSourceWeight(
                    outgoing,
                    Mathf.Lerp(outgoingStartWeight, 0f, t)
                );
            }

            SetSourceWeight(incoming, t);

            ApplyMusicVolumes();

            yield return null;
        }

        if (outgoing != null)
        {
            outgoing.Stop();
            SetSourceWeight(outgoing, 0f);
        }

        SetSourceWeight(incoming, 1f);

        ApplyMusicVolumes();

        _musicFadeCoroutine = null;
    }


    // =========================================
    // CROSSFADE TO SILENCE
    // =========================================

    private void CrossfadeToSilence()
    {
        StopCurrentFade();

        _musicFadeCoroutine = StartCoroutine(
            FadeAllMusicOut()
        );
    }


    private IEnumerator FadeAllMusicOut()
    {
        float startA = _sourceAWeight;
        float startB = _sourceBWeight;

        float elapsed = 0f;

        while (elapsed < _crossfadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(_crossfadeDuration, 0.001f)
            );

            SetSourceWeight(
                _musicSourceA,
                Mathf.Lerp(startA, 0f, t)
            );

            SetSourceWeight(
                _musicSourceB,
                Mathf.Lerp(startB, 0f, t)
            );

            ApplyMusicVolumes();

            yield return null;
        }

        if (_musicSourceA != null)
            _musicSourceA.Stop();

        if (_musicSourceB != null)
            _musicSourceB.Stop();

        _sourceAWeight = 0f;
        _sourceBWeight = 0f;

        ApplyMusicVolumes();

        _musicFadeCoroutine = null;
    }


    private void StopCurrentFade()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }
    }


    // =========================================
    // SOUND EFFECTS
    // =========================================

    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (_deathAudioActive || clip == null || _sfxSource == null)
            return;

        if (_isMuted || _sfxVolume <= 0f)
            return;

        _sfxSource.PlayOneShot(
            clip,
            Mathf.Clamp01(volumeScale)
        );
    }


    // =========================================
    // VOLUME CONTROL
    // =========================================

    public void SetMasterVolume(float value)
    {
        _masterVolume = Mathf.Clamp01(value);

        ApplyVolumeSettings();

        PlayerPrefs.SetFloat(MASTER_KEY, _masterVolume);
    }


    public void SetMusicVolume(float value)
    {
        Debug.Log($"[AUDIO] Received value: {value}");

        _musicVolume = Mathf.Clamp01(value);

        ApplyMusicVolumes();

        PlayerPrefs.SetFloat(MUSIC_KEY, _musicVolume);
        PlayerPrefs.Save();

        Debug.Log($"[AUDIO] Saved value: {_musicVolume * 100f}%");
    }


    public void SetSfxVolume(float value)
    {
        _sfxVolume = Mathf.Clamp01(value);

        ApplyVolumeSettings();

        PlayerPrefs.SetFloat(SFX_KEY, _sfxVolume);
    }


    public void SetMuteAll(bool muted)
    {
        _isMuted = muted;

        ApplyVolumeSettings();

        PlayerPrefs.SetInt(MUTE_KEY, _isMuted ? 1 : 0);
    }


    private void ApplyVolumeSettings()
    {
        // AudioListener управляет общей громкостью
        // всей игры, включая источники вне меню.
        if (!_deathAudioActive)
        {
            AudioListener.volume = _isMuted
                ? 0f
                : _masterVolume;
        }


        if (_sfxSource != null)
            _sfxSource.volume = _sfxVolume;

        ApplyMusicVolumes();
    }


    private void ApplyMusicVolumes()
    {
        if (_musicSourceA != null)
        {
            _musicSourceA.volume =
                _musicVolume * _sourceAWeight;
        }

        if (_musicSourceB != null)
        {
            _musicSourceB.volume =
                _musicVolume * _sourceBWeight;
        }
    }


    // =========================================
    // LOAD / SAVE SETTINGS
    // =========================================

    private void LoadVolumeSettings()
    {
        _masterVolume = PlayerPrefs.GetFloat(
            MASTER_KEY,
            _defaultMasterVolume
        );

        _musicVolume = PlayerPrefs.GetFloat(
            MUSIC_KEY,
            _defaultMusicVolume
        );

        _sfxVolume = PlayerPrefs.GetFloat(
            SFX_KEY,
            _defaultSfxVolume
        );

        _isMuted = PlayerPrefs.GetInt(
            MUTE_KEY,
            0
        ) == 1;
    }


    private void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat(MASTER_KEY, _masterVolume);
        PlayerPrefs.SetFloat(MUSIC_KEY, _musicVolume);
        PlayerPrefs.SetFloat(SFX_KEY, _sfxVolume);
        PlayerPrefs.SetInt(MUTE_KEY, _isMuted ? 1 : 0);

        PlayerPrefs.Save();
    }
}
