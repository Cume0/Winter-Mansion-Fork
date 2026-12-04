
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ClockPuzzle : MonoBehaviour
{
    // =========================================
    // PUZZLE SETTINGS
    // =========================================

    [Header("Puzzle Settings")]

    [SerializeField, Range(0, 23)]
    private int _targetHour = 14;

    [SerializeField, Range(0, 59)]
    private int _targetMinute = 32;


    // =========================================
    // UI
    // =========================================

    [Header("UI")]

    [SerializeField] private GameObject _clockPanel;

    [SerializeField] private TMP_Text _timeText;

    [SerializeField] private TMP_Text _hintText;


    // =========================================
    // CLOCK HANDS
    // =========================================

    [Header("Clock Hands")]

    [SerializeField] private ClockHand _hourHand;

    [SerializeField] private ClockHand _minuteHand;


    // =========================================
    // SCREEN FADE
    // =========================================

    [Header("Screen Fade")]

    [SerializeField] private ScreenFade _screenFade;


    // =========================================
    // SOUND
    // =========================================

    [Header("Sound")]

    [SerializeField] private AudioSource _audioSource;

    [SerializeField] private AudioClip _successSound;


    // =========================================
    // ON SOLVED EVENT
    // =========================================

    [Header("On Solved")]

    [SerializeField] private UnityEvent _onSolved;


    // =========================================
    // PUZZLE STATE
    // =========================================

    private bool _isOpen;

    private bool _isTransitioning;

    private bool _isSolved;

    private bool _isDragging;

    private bool _draggedHourHand;


    // =========================================
    // COMMITTED TIME
    // =========================================

    private int _currentHour;

    private int _currentMinute;


    // =========================================
    // PREVIEW ANGLES
    // =========================================

    private float _previewHourAngle;

    private float _previewMinuteAngle;


    // =========================================
    // DRAG START VALUES
    // =========================================

    private int _dragStartHour;

    private int _dragStartMinute;

    private float _dragStartHourAngle;

    private float _minuteDragDeltaDegrees;


    // =========================================
    // HOUR HAND OFFSET
    // =========================================

    private float _hourHandOffset;


    // =========================================
    // PREVIOUS INPUT STATE
    // =========================================

    private InputMode _previousInputMode;

    private CursorLockMode _previousLockState;

    private bool _previousCursorVisibility;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (_clockPanel != null)
        {
            _clockPanel.SetActive(false);
        }
    }


    private void Start()
    {
        _currentHour = 0;

        _currentMinute = 0;

        _hourHandOffset = 0f;


        ApplyCommittedAngles();

        UpdateTimeText();


        if (_hintText != null)
        {
            _hintText.text = "Set the correct time";
        }
    }


    // =========================================
    // INPUT
    // =========================================

    private void Update()
    {
        if (!_isOpen || _isTransitioning || _isSolved)
            return;


        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePuzzle();
        }
    }


    // =========================================
    // OPEN PUZZLE
    // =========================================

    // Вызывается через существующий Interactable.
    // Interactor.cs менять не нужно.

    public void OpenPuzzle()
    {
        if (_isOpen || _isTransitioning || _isSolved)
            return;


        // Проверяем обязательные ссылки.

        if (_clockPanel == null ||
            _hourHand == null ||
            _minuteHand == null ||
            _screenFade == null)
        {
            Debug.LogError(
                "ClockPuzzle has missing references!",
                gameObject
            );

            return;
        }


        // Сохраняем предыдущий режим управления.

        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;


            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }


        // Сохраняем состояние курсора.

        _previousLockState = Cursor.lockState;

        _previousCursorVisibility = Cursor.visible;


        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;


        // Переключаем музыку на головоломку.

        WinterMansionAudioManager.Instance?.SetPuzzleActive(true);


        // Показываем интерфейс часов.

        _clockPanel.SetActive(true);


        _isOpen = true;

        _isTransitioning = true;


        // Затемняем экран.

        _screenFade.FadeIn(() =>
        {
            _isTransitioning = false;
        });
    }


    // =========================================
    // BEGIN HAND DRAG
    // =========================================

    // Вызывается ClockHand при начале перетаскивания.

    public bool BeginHandDrag(bool isHourHand)
    {
        if (!_isOpen ||
            _isTransitioning ||
            _isSolved ||
            _isDragging)
        {
            return false;
        }


        _isDragging = true;

        _draggedHourHand = isHourHand;


        // Сохраняем зафиксированное время.

        _dragStartHour = _currentHour;

        _dragStartMinute = _currentMinute;


        _minuteDragDeltaDegrees = 0f;


        // Берём реальные визуальные углы стрелок.

        _previewHourAngle = _hourHand.ClockwiseAngle;

        _previewMinuteAngle = _minuteHand.ClockwiseAngle;


        _dragStartHourAngle = _previewHourAngle;


        return true;
    }


    // =========================================
    // DRAG HAND
    // =========================================

    // Вызывается ClockHand во время вращения.

    public void DragHand(bool isHourHand, float deltaAngle)
    {
        if (!_isDragging ||
            _isSolved ||
            _isTransitioning)
        {
            return;
        }


        // Нельзя одновременно вращать другую стрелку.

        if (_draggedHourHand != isHourHand)
            return;


        if (isHourHand)
        {
            // Вращаем только часовую стрелку.

            _previewHourAngle += deltaAngle;
        }
        else
        {
            // Вращаем минутную стрелку.

            _previewMinuteAngle += deltaAngle;

            _minuteDragDeltaDegrees += deltaAngle;


            // Часовая двигается пропорционально минутной.
            // Один оборот минутной = один часовой сектор.

            _previewHourAngle += deltaAngle / 12f;
        }


        // Обновляем визуальное положение стрелок.

        _hourHand.SetAngle(_previewHourAngle);

        _minuteHand.SetAngle(_previewMinuteAngle);


        // Показываем предварительное время.

        UpdatePreviewTimeText();
    }


    // =========================================
    // END HAND DRAG
    // =========================================

    // Фиксируем значение только после отпускания стрелки.

    public void EndHandDrag(bool isHourHand, bool hasMoved)
    {
        if (!_isDragging)
            return;


        if (_draggedHourHand != isHourHand)
            return;


        _isDragging = false;


        // Если стрелка фактически не двигалась,
        // возвращаем предыдущее зафиксированное время.

        if (!hasMoved)
        {
            ApplyCommittedAngles();

            UpdateTimeText();

            return;
        }


        if (isHourHand)
        {
            // =================================
            // PLAYER MOVED HOUR HAND
            // =================================

            float normalizedAngle =
                Mathf.Repeat(_previewHourAngle, 360f);


            // Каждый сектор 30 градусов = один час.

            _currentHour =
                Mathf.FloorToInt(normalizedAngle / 30f) % 12;


            // Минуты остаются неизменными.

            float normalAngle =
                _currentHour * 30f +
                _currentMinute * 0.5f;


            // Сохраняем плавное положение часовой стрелки.

            _hourHandOffset = Mathf.DeltaAngle(
                normalAngle,
                normalizedAngle
            );
        }
        else
        {
            // =================================
            // PLAYER MOVED MINUTE HAND
            // =================================

            int movedMinutes = Mathf.RoundToInt(
                _minuteDragDeltaDegrees / 6f
            );


            int totalMinutes =
                _dragStartMinute + movedMinutes;


            // Учитываем переход через 60 и 0 минут.

            int hourCarry =
                Mathf.FloorToInt(totalMinutes / 60f);


            _currentMinute = PositiveModulo(
                totalMinutes,
                60
            );


            _currentHour = PositiveModulo(
                _dragStartHour + hourCarry,
                12
            );


            // Минутная стрелка фиксируется на минуте.

            _previewMinuteAngle = _currentMinute * 6f;


            // Часовая стрелка остаётся плавной.

            _previewHourAngle = Mathf.Repeat(
                _dragStartHourAngle +
                movedMinutes * 0.5f,
                360f
            );


            float normalAngle =
                _currentHour * 30f +
                _currentMinute * 0.5f;


            _hourHandOffset = Mathf.DeltaAngle(
                normalAngle,
                _previewHourAngle
            );
        }


        // Применяем зафиксированные углы.

        ApplyCommittedAngles();

        UpdateTimeText();


        // Проверяем решение только после отпускания.

        CheckSolution();
    }


    // =========================================
    // CANCEL DRAG
    // =========================================

    public void CancelHandDrag(bool isHourHand)
    {
        if (!_isDragging ||
            _draggedHourHand != isHourHand)
        {
            return;
        }


        _isDragging = false;


        ApplyCommittedAngles();

        UpdateTimeText();
    }


    // =========================================
    // POSITIVE MODULO
    // =========================================

    private int PositiveModulo(int value, int modulo)
    {
        return (value % modulo + modulo) % modulo;
    }


    // =========================================
    // APPLY COMMITTED ANGLES
    // =========================================

    private void ApplyCommittedAngles()
    {
        float minuteAngle = _currentMinute * 6f;


        float hourAngle =
            _currentHour * 30f +
            _currentMinute * 0.5f +
            _hourHandOffset;


        _previewHourAngle = hourAngle;

        _previewMinuteAngle = minuteAngle;


        if (_hourHand != null)
        {
            _hourHand.SetAngle(hourAngle);
        }


        if (_minuteHand != null)
        {
            _minuteHand.SetAngle(minuteAngle);
        }
    }


    // =========================================
    // UPDATE PREVIEW TIME TEXT
    // =========================================

    private void UpdatePreviewTimeText()
    {
        if (_timeText == null)
            return;


        int previewHour;

        int previewMinute;


        if (_draggedHourHand)
        {
            // При движении часовой стрелки
            // минуты не меняются.

            float normalizedAngle =
                Mathf.Repeat(_previewHourAngle, 360f);


            previewHour =
                Mathf.FloorToInt(normalizedAngle / 30f) % 12;


            previewMinute = _dragStartMinute;
        }
        else
        {
            // При движении минутной стрелки
            // часы изменяются пропорционально.

            int previewTotalMinutes = Mathf.RoundToInt(
                _dragStartMinute +
                _minuteDragDeltaDegrees / 6f
            );


            int hourCarry =
                Mathf.FloorToInt(previewTotalMinutes / 60f);


            previewMinute = PositiveModulo(
                previewTotalMinutes,
                60
            );


            previewHour = PositiveModulo(
                _dragStartHour + hourCarry,
                12
            );
        }


        _timeText.text =
            $"{previewHour:00}:{previewMinute:00}";
    }


    // =========================================
    // UPDATE COMMITTED TIME TEXT
    // =========================================

    private void UpdateTimeText()
    {
        if (_timeText == null)
            return;


        _timeText.text =
            $"{_currentHour:00}:{_currentMinute:00}";
    }


    // =========================================
    // CHECK SOLUTION
    // =========================================

    private void CheckSolution()
    {
        int targetHourOnClock = _targetHour % 12;


        if (_currentHour != targetHourOnClock)
            return;


        if (_currentMinute != _targetMinute)
            return;


        CompletePuzzle();
    }


    // =========================================
    // COMPLETE PUZZLE
    // =========================================

    private void CompletePuzzle()
    {
        if (_isSolved)
            return;


        _isSolved = true;

        _isOpen = false;

        _isDragging = false;

        _isTransitioning = true;


        if (_hintText != null)
        {
            _hintText.text = "Correct! Puzzle solved.";
        }


        // Вызываем события, подключённые в Inspector.
        // Например, перемещение сундука.

        _onSolved?.Invoke();


        StartCoroutine(FinishPuzzle());
    }


    // =========================================
    // FINISH PUZZLE
    // =========================================

    private IEnumerator FinishPuzzle()
    {
        float waitTime = 0.5f;


        if (_successSound != null)
        {
            // Сначала пробуем использовать общий AudioManager.

            if (WinterMansionAudioManager.Instance != null)
            {
                WinterMansionAudioManager.Instance.PlaySfx(
                    _successSound
                );
            }
            else if (_audioSource != null)
            {
                // Запасной вариант, если AudioManager отсутствует.

                _audioSource.PlayOneShot(_successSound);
            }


            waitTime = _successSound.length;
        }


        // Используем реальное время.
        // Это работает даже при остановленном Time.timeScale.

        yield return new WaitForSecondsRealtime(waitTime);


        if (_clockPanel != null)
        {
            _clockPanel.SetActive(false);
        }


        // Плавно убираем затемнение и восстанавливаем управление.

        _screenFade.FadeOut(RestoreAfterClosing);
    }


    // =========================================
    // CLOSE PUZZLE
    // =========================================

    public void ClosePuzzle()
    {
        if (!_isOpen || _isTransitioning)
            return;


        _isDragging = false;


        // Отменяем незавершённое вращение.

        ApplyCommittedAngles();

        UpdateTimeText();


        _isOpen = false;

        _isTransitioning = true;


        _clockPanel.SetActive(false);


        _screenFade.FadeOut(RestoreAfterClosing);
    }


    // =========================================
    // RESTORE AFTER CLOSING
    // =========================================

    private void RestoreAfterClosing()
    {
        // Восстанавливаем курсор.

        Cursor.lockState = _previousLockState;

        Cursor.visible = _previousCursorVisibility;


        // Восстанавливаем предыдущий режим управления.

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _previousInputMode
            );
        }


        // Возвращаем музыкальную систему
        // к актуальному игровому состоянию.

        WinterMansionAudioManager.Instance?.SetPuzzleActive(false);


        _isTransitioning = false;
    }
}
