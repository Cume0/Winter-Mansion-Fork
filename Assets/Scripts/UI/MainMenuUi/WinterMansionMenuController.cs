using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinterMansionMenuController : MonoBehaviour
{
    [Header("UI Root and Pages")]
    [SerializeField] private GameObject _menuRoot;
    [SerializeField] private CanvasGroup _menuGroup;
    [SerializeField] private GameObject _titlePage;
    [SerializeField] private GameObject _pausePage;
    [SerializeField] private GameObject _optionsPage;

    [Header("Default Selection")]
    [SerializeField] private Button _firstTitleButton;
    [SerializeField] private Button _firstPauseButton;
    [SerializeField] private Button _optionsBackButton;

    [Header("Options")]
    [SerializeField] private Slider _masterVolumeSlider;

    [Header("Status")]
    [SerializeField] private TMP_Text _statusText;

    [Header("Transition")]
    [SerializeField, Min(0f)] private float _fadeDuration = 0.35f;

    private float _savedTimeScale = 1f;
    private CursorLockMode _savedCursorLock;
    private bool _savedCursorVisible;
    private InputMode _savedInputMode = InputMode.Explore;
    private bool _gameStarted;
    private bool _paused;
    private bool _transitioning;
    private bool _optionsOpenedFromPause;
    private static bool _restartIntoGameplay;

    private IEnumerator Start()
    {
        if (_menuRoot == null || _menuGroup == null ||
            _titlePage == null || _pausePage == null || _optionsPage == null)
        {
            Debug.LogError("Winter Mansion Menu: assign Menu Root, Canvas Group and all three pages.", this);
            enabled = false;
            yield break;
        }

        _savedCursorLock = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        _savedTimeScale = Time.timeScale;

        _menuRoot.SetActive(true);
        _menuRoot.transform.SetAsLastSibling();
        _menuGroup.alpha = 1f;
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;

        if (_restartIntoGameplay)
        {
            _restartIntoGameplay = false;
            _gameStarted = true;
            _menuRoot.SetActive(false);
            Time.timeScale = 1f;
            yield return null;
            SetInputMode(InputMode.Explore);
            yield break;
        }

        ShowTitlePage();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        // Let InputModeController and other scene Start methods finish first.
        yield return null;
        _savedInputMode = InputModeController.Instance != null
            ? InputModeController.Instance.Mode
            : InputMode.Explore;
        SetInputMode(InputMode.Locked);
        MenuBracketButton.UsePointerMode();
        SelectButton(_firstTitleButton);

        if (_masterVolumeSlider != null)
            _masterVolumeSlider.SetValueWithoutNotify(AudioListener.volume);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || _transitioning)
            return;

        // Escape closes the options page and returns to the page that opened it.
        if (_optionsPage.activeSelf)
        {
            BackFromOptions();
            return;
        }

        // On the title screen Escape does nothing (or can be wired to Quit separately).
        if (!_gameStarted)
            return;

        if (_paused)
        {
            ResumeGame();
            return;
        }

        // Do not steal Escape from clock puzzles, targeting, music or other locked modes.
        if (InputModeController.Instance != null &&
            InputModeController.Instance.Mode != InputMode.Explore)
            return;

        PauseGame();
    }

    // ----- Title menu -----
    public void NewGame()
    {
        if (_gameStarted || _transitioning) return;
        StartCoroutine(EnterGameplay());
    }

    public void ContinueGame()
    {
        // No save/load system exists yet in the current project.
        ShowStatus("No save data found yet.");
    }

    public void LoadGame()
    {
        ShowStatus("Loading saved games is not implemented yet.");
    }

    // ----- Pause -----
    private void PauseGame()
    {
        if (!_gameStarted || _paused || _transitioning) return;

        _savedTimeScale = Time.timeScale;
        _savedCursorLock = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        _savedInputMode = InputModeController.Instance != null
            ? InputModeController.Instance.Mode
            : InputMode.Explore;

        // Lock gameplay, then REACTIVATE the menu root.
        // EnterGameplay() deactivates this object, so without SetActive(true)
        // the player gets locked and Time.timeScale becomes zero while no pause UI is visible.
        SetInputMode(InputMode.Locked);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        _paused = true;

        _menuRoot.SetActive(true);
        _menuRoot.transform.SetAsLastSibling();
        _menuGroup.alpha = 0f;
        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        // Escape was used to open pause, so keyboard navigation owns the selection initially.
        MenuBracketButton.UseNavigationMode();
        ShowPausePage();
        StartCoroutine(FadeAndEnable(1f));
    }

    public void ResumeGame()
    {
        if (!_gameStarted || !_paused || _transitioning) return;
        StartCoroutine(LeaveMenuToGameplay());
    }

    public void RestartGame()
    {
        if (!_gameStarted || !_paused || _transitioning) return;
        StartCoroutine(ReloadCurrentScene(true));
    }

    public void ReturnToTitle()
    {
        if (!_gameStarted || !_paused || _transitioning) return;
        StartCoroutine(ReloadCurrentScene(false));
    }

    // ----- Options -----
    public void OpenOptions()
    {
        if (_transitioning || _optionsPage == null) return;

        _optionsOpenedFromPause = _paused;

        // Clear the EventSystem selection BEFORE disabling the old page.
        // Otherwise the hidden PauseOptionsButton can remain the selected object.
        ClearEventSystemSelection();
        ResetBracketVisuals(_titlePage);
        ResetBracketVisuals(_pausePage);

        _titlePage.SetActive(false);
        _pausePage.SetActive(false);
        _optionsPage.SetActive(true);

        if (_masterVolumeSlider != null)
            _masterVolumeSlider.SetValueWithoutNotify(AudioListener.volume);

        SelectButton(_optionsBackButton);
    }

    public void BackFromOptions()
    {
        if (_optionsPage == null) return;

        // Also clear the Back button's selection/hover before leaving Options.
        ClearEventSystemSelection();
        ResetBracketVisuals(_optionsPage);
        _optionsPage.SetActive(false);

        if (_optionsOpenedFromPause)
            ShowPausePage();
        else
            ShowTitlePage();

        SelectButton(_optionsOpenedFromPause ? _firstPauseButton : _firstTitleButton);
    }

    private void ClearEventSystemSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private static void ResetBracketVisuals(GameObject page)
    {
        if (page == null) return;

        MenuBracketButton[] bracketButtons =
            page.GetComponentsInChildren<MenuBracketButton>(true);

        foreach (MenuBracketButton bracketButton in bracketButtons)
        {
            if (bracketButton != null)
                bracketButton.ResetVisualState();
        }
    }

    public void SetMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
    }

    // ----- Quit -----
    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ----- Page setup -----
    private void ShowTitlePage()
    {
        _titlePage.SetActive(true);
        _pausePage.SetActive(false);
        _optionsPage.SetActive(false);
        ClearStatus();
    }

    private void ShowPausePage()
    {
        _titlePage.SetActive(false);
        _pausePage.SetActive(true);
        _optionsPage.SetActive(false);
        ClearStatus();
    }

    private void ShowStatus(string message)
    {
        if (_statusText != null) _statusText.text = message;
        Debug.Log(message);
    }

    private void ClearStatus()
    {
        if (_statusText != null) _statusText.text = string.Empty;
    }

    // ----- Transitions -----
    private IEnumerator EnterGameplay()
    {
        _transitioning = true;
        yield return FadeTo(0f);
        _menuRoot.SetActive(false);
        _savedTimeScale = 1f;
        Time.timeScale = 1f;
        SetInputMode(InputMode.Explore);
        Cursor.lockState = _savedCursorLock;
        Cursor.visible = _savedCursorVisible;
        _gameStarted = true;
        _paused = false;
        _transitioning = false;
    }

    private IEnumerator LeaveMenuToGameplay()
    {
        _transitioning = true;
        yield return FadeTo(0f);
        _menuRoot.SetActive(false);
        Time.timeScale = _savedTimeScale;
        SetInputMode(_savedInputMode);
        Cursor.lockState = _savedCursorLock;
        Cursor.visible = _savedCursorVisible;
        _paused = false;
        _transitioning = false;
    }

    private IEnumerator ReloadCurrentScene(bool restartIntoGameplay)
    {
        _transitioning = true;
        yield return FadeTo(0f);

        _restartIntoGameplay = restartIntoGameplay;
        Time.timeScale = 1f;
        SetInputMode(InputMode.Explore);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator FadeAndEnable(float target)
    {
        _transitioning = true;
        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;
        yield return FadeTo(target);
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;
        _transitioning = false;

        if (_paused)
            SelectButton(_firstPauseButton);
        else if (!_gameStarted)
            SelectButton(_firstTitleButton);
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        float start = _menuGroup.alpha;
        if (_fadeDuration <= 0f)
        {
            _menuGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / _fadeDuration);
            _menuGroup.alpha = Mathf.Lerp(start, targetAlpha, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        _menuGroup.alpha = targetAlpha;
    }

    private void SelectButton(Button button)
    {
        if (button == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void SetInputMode(InputMode mode)
    {
        if (InputModeController.Instance != null)
            InputModeController.Instance.SetMode(mode);
    }
}
