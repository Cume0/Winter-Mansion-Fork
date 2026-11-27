
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MainMenuController : MonoBehaviour
{
    [Header("Main Menu")]
    [SerializeField] private GameObject _menuRoot;
    [SerializeField] private CanvasGroup _menuGroup;
    [SerializeField] private GameObject _mainButtons;

    [Header("Menu Buttons")]
    [SerializeField] private GameObject _newGameButtonObject;
    [SerializeField] private GameObject _loadGameButtonObject;
    [SerializeField] private TMP_Text _continueButtonLabel;

    [Header("Options")]
    [SerializeField] private GameObject _optionsPanel;
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private Button _optionsBackButton;

    [Header("Messages")]
    [SerializeField] private TMP_Text _statusText;

    [Header("Transition")]
    [SerializeField] private float _fadeDuration = 0.5f;

    private float _previousTimeScale;
    private CursorLockMode _previousLockState;
    private bool _previousCursorVisibility;

    private InputMode _previousInputMode;

    private bool _gameStarted;
    private bool _isPaused;
    private bool _transitioning;


    // =========================================
    // INITIALIZATION
    // =========================================

    private IEnumerator Start()
    {
        _previousTimeScale = Time.timeScale;
        _previousLockState = Cursor.lockState;
        _previousCursorVisibility = Cursor.visible;

        if (_menuRoot == null || _menuGroup == null)
        {
            Debug.LogError("MainMenuRoot or CanvasGroup is missing!");
            enabled = false;
            yield break;
        }

        _menuRoot.SetActive(true);
        _menuRoot.transform.SetAsLastSibling();

        _menuGroup.alpha = 1f;
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;

        ShowTitleMenu();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;

        yield return null;

        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;

            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }
        else
        {
            _previousInputMode = InputMode.Explore;
        }

        if (_volumeSlider != null)
        {
            _volumeSlider.SetValueWithoutNotify(
                AudioListener.volume
            );
        }
    }


    // =========================================
    // ESCAPE INPUT
    // =========================================

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (_transitioning)
            return;

        // Escape во время стартового меню.
        // Если открыты настройки, возвращаемся назад.
        if (!_gameStarted)
        {
            if (_optionsPanel != null &&
                _optionsPanel.activeSelf)
            {
                BackToMainMenu();
            }

            return;
        }

        // Если пауза уже открыта:
        if (_isPaused)
        {
            // В настройках Escape возвращает
            // к меню паузы, а не возобновляет игру.
            if (_optionsPanel != null &&
                _optionsPanel.activeSelf)
            {
                BackToMainMenu();
            }
            else
            {
                ResumeGame();
            }

            return;
        }

        // Не перехватываем Escape у часов,
        // боевой системы и других игровых режимов.
        if (InputModeController.Instance != null &&
            InputModeController.Instance.Mode != InputMode.Explore)
        {
            return;
        }

        PauseGame();
    }


    // =========================================
    // NEW GAME
    // =========================================

    public void StartGame()
    {
        if (_gameStarted || _transitioning)
            return;

        StartCoroutine(StartGameRoutine());
    }

    private IEnumerator StartGameRoutine()
    {
        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        yield return FadeMenu(0f);

        _menuRoot.SetActive(false);

        RestoreGameplayState();

        _gameStarted = true;
        _isPaused = false;
        _transitioning = false;

        Debug.Log("NEW GAME: Gameplay started!");
    }


    // =========================================
    // PAUSE GAME
    // =========================================

    private void PauseGame()
    {
        if (!_gameStarted || _isPaused || _transitioning)
            return;

        // Запоминаем состояние игры
        _previousTimeScale = Time.timeScale;

        _previousLockState = Cursor.lockState;
        _previousCursorVisibility = Cursor.visible;

        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;

            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }

        // Останавливаем игровой мир
        Time.timeScale = 0f;

        // Освобождаем мышь
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        _isPaused = true;
        _transitioning = true;

        // Показываем то же главное меню
        _menuRoot.SetActive(true);
        _menuRoot.transform.SetAsLastSibling();

        ShowPauseMenu();

        // Подготавливаем плавное появление
        _menuGroup.alpha = 0f;
        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        StartCoroutine(OpenPauseMenuRoutine());
    }

    private IEnumerator OpenPauseMenuRoutine()
    {
        yield return FadeMenu(1f);

        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;

        _transitioning = false;

        Debug.Log("GAME PAUSED");
    }


    // =========================================
    // RESUME GAME
    // =========================================

    public void ResumeGame()
    {
        if (!_gameStarted || !_isPaused || _transitioning)
            return;

        StartCoroutine(ResumeGameRoutine());
    }

    private IEnumerator ResumeGameRoutine()
    {
        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        // Плавно скрываем меню
        yield return FadeMenu(0f);

        _menuRoot.SetActive(false);

        // Восстанавливаем игру
        RestoreGameplayState();

        _isPaused = false;
        _transitioning = false;

        Debug.Log("GAME RESUMED");
    }


    // =========================================
    // CONTINUE BUTTON
    // =========================================

    public void ContinueGame()
    {
        // В стартовом меню кнопка начинает игру.
        // Во время паузы она возобновляет игру.

        if (_gameStarted && _isPaused)
        {
            ResumeGame();
        }
        else if (!_gameStarted)
        {
            StartGame();
        }
    }


    // =========================================
    // OPTIONS
    // =========================================

    public void OpenOptions()
    {
        if (_optionsPanel == null || _mainButtons == null)
        {
            Debug.LogError("Options Panel is not assigned!");
            return;
        }

        _mainButtons.SetActive(false);
        _optionsPanel.SetActive(true);

        if (_volumeSlider != null)
        {
            _volumeSlider.SetValueWithoutNotify(
                AudioListener.volume
            );
        }

        if (EventSystem.current != null &&
            _optionsBackButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);

            EventSystem.current.SetSelectedGameObject(
                _optionsBackButton.gameObject
            );
        }
    }


    public void BackToMainMenu()
    {
        if (_optionsPanel != null)
            _optionsPanel.SetActive(false);

        if (_isPaused)
        {
            ShowPauseMenu();
        }
        else
        {
            ShowTitleMenu();
        }
    }


    // =========================================
    // MENU VISUAL STATES
    // =========================================

    private void ShowTitleMenu()
    {
        if (_mainButtons != null)
            _mainButtons.SetActive(true);

        if (_optionsPanel != null)
            _optionsPanel.SetActive(false);

        if (_newGameButtonObject != null)
            _newGameButtonObject.SetActive(true);

        if (_loadGameButtonObject != null)
            _loadGameButtonObject.SetActive(true);

        if (_continueButtonLabel != null)
            _continueButtonLabel.text = "CONTINUE GAME";

        if (_statusText != null)
            _statusText.text = "";
    }


    private void ShowPauseMenu()
    {
        if (_mainButtons != null)
            _mainButtons.SetActive(true);

        if (_optionsPanel != null)
            _optionsPanel.SetActive(false);

        // В паузе новая игра и загрузка
        // не должны мешать возобновлению.
        if (_newGameButtonObject != null)
            _newGameButtonObject.SetActive(false);

        if (_loadGameButtonObject != null)
            _loadGameButtonObject.SetActive(false);

        if (_continueButtonLabel != null)
            _continueButtonLabel.text = "RESUME GAME";

        if (_statusText != null)
            _statusText.text = "";
    }


    // =========================================
    // LOAD GAME
    // =========================================

    public void LoadGame()
    {
        ShowMessage("No saved games available yet.");
    }


    // =========================================
    // AUDIO
    // =========================================

    public void SetMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
    }


    // =========================================
    // FADE
    // =========================================

    private IEnumerator FadeMenu(float targetAlpha)
    {
        float startAlpha = _menuGroup.alpha;
        float elapsed = 0f;

        if (_fadeDuration <= 0f)
        {
            _menuGroup.alpha = targetAlpha;
            yield break;
        }

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _fadeDuration
            );

            _menuGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.SmoothStep(0f, 1f, t)
            );

            yield return null;
        }

        _menuGroup.alpha = targetAlpha;
    }


    // =========================================
    // RESTORE GAME STATE
    // =========================================

    private void RestoreGameplayState()
    {
        Time.timeScale = _previousTimeScale;

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _previousInputMode
            );
        }

        Cursor.lockState = _previousLockState;
        Cursor.visible = _previousCursorVisibility;
    }


    // =========================================
    // MESSAGES
    // =========================================

    private void ShowMessage(string message)
    {
        Debug.Log(message);

        if (_statusText != null)
            _statusText.text = message;
    }


    // =========================================
    // QUIT
    // =========================================

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}

