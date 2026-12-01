
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class DeathSequenceController : MonoBehaviour
{
    public static DeathSequenceController Instance { get; private set; }

    [Header("Visual References")]
    [SerializeField] private Volume _globalVolume;
    [SerializeField] private CanvasGroup _blackFadeGroup;
    [SerializeField] private GameObject _gameOverRoot;
    [SerializeField] private CanvasGroup _gameOverCanvasGroup;

    [Header("Vignette Settings")]
    [SerializeField, Min(0f)] private float _vignetteDuration = 2f;

    [SerializeField, Range(0f, 1f)]
    private float _finalVignetteIntensity = 0.9f;

    [SerializeField, Range(0f, 1f)]
    private float _finalVignetteSmoothness = 0.9f;

    [SerializeField, Min(0.1f)]
    private float _accelerationPower = 2f;

    [Header("Black Screen")]
    [SerializeField, Min(0f)] private float _blackFadeDuration = 0.25f;

    [Header("Game Over UI")]
    [SerializeField, Min(0f)] private float _gameOverFadeDuration = 0.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource _heartbeatSource;
    [SerializeField] private AudioClip _heartbeatClip;

    [SerializeField, Range(0f, 1f)]
    private float _heartbeatMaxVolume = 0.9f;

    [SerializeField] private float _heartbeatStartPitch = 0.9f;
    [SerializeField] private float _heartbeatEndPitch = 1.4f;

    [SerializeField, Range(0f, 1f)]
    private float _ambienceVolumeAtEnd = 0.035f;

    [SerializeField, Min(0f)]
    private float _heartbeatFadeOutDuration = 0.25f;

    [Header("Events")]
    [SerializeField] private UnityEvent _onDeathStarted;

    private Vignette _vignette;

    private float _initialVignetteIntensity;
    private float _initialVignetteSmoothness;

    private float _initialListenerVolume;
    private float _heartbeatTargetVolume;

    private bool _deathSequenceStarted;

    public bool DeathSequenceStarted => _deathSequenceStarted;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "Multiple DeathSequenceController instances found!",
                this
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;

        FindSceneReferences();
        PrepareVignette();
        PrepareHeartbeat();

        if (_gameOverRoot != null)
        {
            _gameOverRoot.SetActive(false);
        }

        if (_gameOverCanvasGroup != null)
        {
            _gameOverCanvasGroup.alpha = 0f;
            _gameOverCanvasGroup.interactable = false;
            _gameOverCanvasGroup.blocksRaycasts = false;
        }
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    // =========================================
    // INITIALIZATION
    // =========================================

    private void FindSceneReferences()
    {
        if (_globalVolume == null)
        {
            _globalVolume = FindObjectOfType<Volume>();
        }

        if (_blackFadeGroup == null)
        {
            GameObject fadeObject = GameObject.Find("FadeOverlay");

            if (fadeObject != null)
            {
                _blackFadeGroup =
                    fadeObject.GetComponent<CanvasGroup>();
            }
        }

        if (_gameOverRoot != null && _gameOverCanvasGroup == null)
        {
            _gameOverCanvasGroup =
                _gameOverRoot.GetComponent<CanvasGroup>();
        }

        if (_heartbeatSource == null)
        {
            _heartbeatSource = GetComponent<AudioSource>();
        }
    }


    private void PrepareVignette()
    {
        if (_globalVolume == null)
        {
            Debug.LogError(
                "Death Sequence: Global Volume was not found.",
                this
            );

            return;
        }

        // Получаем отдельную runtime-копию профиля.
        // Исходный asset профиля не изменяется.

        VolumeProfile runtimeProfile = _globalVolume.profile;

        if (runtimeProfile == null ||
            !runtimeProfile.TryGet(out _vignette))
        {
            Debug.LogError(
                "Death Sequence: Vignette is missing " +
                "from the Global Volume profile.",
                this
            );

            return;
        }

        _initialVignetteIntensity = _vignette.intensity.value;
        _initialVignetteSmoothness = _vignette.smoothness.value;
    }


    private void PrepareHeartbeat()
    {
        if (_heartbeatSource == null)
        {
            Debug.LogWarning(
                "Death Sequence: Heartbeat AudioSource is not assigned.",
                this
            );

            return;
        }

        _heartbeatSource.playOnAwake = false;
        _heartbeatSource.loop = true;
        _heartbeatSource.spatialBlend = 0f;

        // Сердцебиение не должно затихать вместе
        // с AudioListener.volume.

        _heartbeatSource.ignoreListenerVolume = true;

        if (_heartbeatClip != null)
        {
            _heartbeatSource.clip = _heartbeatClip;
        }

        _heartbeatSource.volume = 0f;
        _heartbeatSource.pitch = _heartbeatStartPitch;
    }


    // =========================================
    // START DEATH
    // =========================================

    public void StartDeathSequence()
    {
        if (_deathSequenceStarted)
            return;

        _deathSequenceStarted = true;

        Debug.Log("Death sequence started!");

        _onDeathStarted?.Invoke();

        // Блокируем управление.
        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(InputMode.Locked);
        }

        // Останавливаем игровой мир.
        // Сама последовательность будет работать
        // через Time.unscaledDeltaTime.

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        _initialListenerVolume = AudioListener.volume;

        StartCoroutine(DeathRoutine());
    }


    // =========================================
    // MAIN DEATH ROUTINE
    // =========================================

    private IEnumerator DeathRoutine()
    {
        // Подготавливаем полноэкранное затемнение.

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.gameObject.SetActive(true);

            _blackFadeGroup.transform.SetAsLastSibling();

            _blackFadeGroup.alpha = 0f;
            _blackFadeGroup.interactable = false;
            _blackFadeGroup.blocksRaycasts = true;
        }

        StartHeartbeat();

        float elapsed = 0f;

        // Первые секунды: Vignette + затухание мира + сердце.

        while (elapsed < _vignetteDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = _vignetteDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / _vignetteDuration);

            // Ускоряем эффект ближе к концу.
            float acceleratedT = Mathf.Pow(t, _accelerationPower);

            UpdateVignette(acceleratedT);
            UpdateWorldAudio(acceleratedT);
            UpdateHeartbeat(t);

            yield return null;
        }

        UpdateVignette(1f);
        UpdateWorldAudio(1f);
        UpdateHeartbeat(1f);

        // Теперь экран становится полностью чёрным.

        yield return FadeCanvasGroup(
            _blackFadeGroup,
            1f,
            _blackFadeDuration
        );

        // Сердцебиение постепенно прекращается.

        yield return FadeHeartbeatOut();

        // Показываем Game Over UI поверх чёрного экрана.

        ShowGameOverScreen();
    }


    // =========================================
    // VIGNETTE
    // =========================================

    private void UpdateVignette(float progress)
    {
        if (_vignette == null)
            return;

        _vignette.active = true;

        _vignette.color.Override(Color.black);

        _vignette.intensity.overrideState = true;
        _vignette.smoothness.overrideState = true;

        _vignette.intensity.value = Mathf.Lerp(
            _initialVignetteIntensity,
            _finalVignetteIntensity,
            progress
        );

        _vignette.smoothness.value = Mathf.Lerp(
            _initialVignetteSmoothness,
            _finalVignetteSmoothness,
            progress
        );
    }


    // =========================================
    // WORLD AUDIO
    // =========================================

    private void UpdateWorldAudio(float progress)
    {
        float targetVolume =
            _initialListenerVolume * _ambienceVolumeAtEnd;

        AudioListener.volume = Mathf.Lerp(
            _initialListenerVolume,
            targetVolume,
            progress
        );
    }


    // =========================================
    // HEARTBEAT
    // =========================================

    private void StartHeartbeat()
    {
        if (_heartbeatSource == null ||
            _heartbeatSource.clip == null)
        {
            return;
        }

        WinterMansionAudioManager audio =
            WinterMansionAudioManager.Instance;

        bool muted = audio != null && audio.IsMuted;

        float masterVolume = audio != null
            ? audio.MasterVolume
            : 1f;

        _heartbeatTargetVolume = muted
            ? 0f
            : _heartbeatMaxVolume * masterVolume;

        _heartbeatSource.volume = 0f;
        _heartbeatSource.pitch = _heartbeatStartPitch;

        _heartbeatSource.Play();
    }


    private void UpdateHeartbeat(float progress)
    {
        if (_heartbeatSource == null ||
            !_heartbeatSource.isPlaying)
        {
            return;
        }

        float volumeProgress = Mathf.SmoothStep(0f, 1f, progress);

        _heartbeatSource.volume = Mathf.Lerp(
            0f,
            _heartbeatTargetVolume,
            volumeProgress
        );

        _heartbeatSource.pitch = Mathf.Lerp(
            _heartbeatStartPitch,
            _heartbeatEndPitch,
            progress
        );
    }


    private IEnumerator FadeHeartbeatOut()
    {
        if (_heartbeatSource == null ||
            !_heartbeatSource.isPlaying)
        {
            yield break;
        }

        float startVolume = _heartbeatSource.volume;
        float elapsed = 0f;

        if (_heartbeatFadeOutDuration <= 0f)
        {
            _heartbeatSource.Stop();
            yield break;
        }

        while (elapsed < _heartbeatFadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _heartbeatFadeOutDuration
            );

            _heartbeatSource.volume = Mathf.Lerp(
                startVolume,
                0f,
                t
            );

            yield return null;
        }

        _heartbeatSource.Stop();
        _heartbeatSource.volume = 0f;
    }


    // =========================================
    // GAME OVER SCREEN
    // =========================================

    private void ShowGameOverScreen()
    {
        if (_gameOverRoot == null ||
            _gameOverCanvasGroup == null)
        {
            Debug.LogError(
                "Death Sequence: Game Over UI is not assigned.",
                this
            );

            Cursor.visible = true;
            return;
        }

        _gameOverRoot.SetActive(true);

        // Должен находиться над FadeOverlay.
        _gameOverRoot.transform.SetAsLastSibling();

        _gameOverCanvasGroup.alpha = 0f;
        _gameOverCanvasGroup.interactable = false;
        _gameOverCanvasGroup.blocksRaycasts = false;

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.blocksRaycasts = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(FadeInGameOverUI());
    }


    private IEnumerator FadeInGameOverUI()
    {
        yield return FadeCanvasGroup(
            _gameOverCanvasGroup,
            1f,
            _gameOverFadeDuration
        );

        if (_gameOverCanvasGroup != null)
        {
            _gameOverCanvasGroup.interactable = true;
            _gameOverCanvasGroup.blocksRaycasts = true;
        }

        // Выбираем первую кнопку для навигации.
        if (EventSystem.current != null &&
            _gameOverRoot != null)
        {
            UnityEngine.UI.Button firstButton =
                _gameOverRoot.GetComponentInChildren
                <UnityEngine.UI.Button>(true);

            EventSystem.current.SetSelectedGameObject(
                firstButton != null
                    ? firstButton.gameObject
                    : null
            );
        }

        Debug.Log("Game Over screen displayed.");
    }


    // =========================================
    // CANVAS FADE
    // =========================================

    private IEnumerator FadeCanvasGroup(
        CanvasGroup group,
        float targetAlpha,
        float duration)
    {
        if (group == null)
            yield break;

        float startAlpha = group.alpha;

        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = Mathf.SmoothStep(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }

        group.alpha = targetAlpha;
    }


    // =========================================
    // GAME OVER BUTTONS
    // =========================================

    public void ReturnToMainMenu()
    {
        if (!_deathSequenceStarted)
            return;

        Debug.Log("Returning to Main Menu...");

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }


    public void QuitGame()
    {
        if (!_deathSequenceStarted)
            return;

        Debug.Log("Quitting game...");

        Time.timeScale = 1f;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
