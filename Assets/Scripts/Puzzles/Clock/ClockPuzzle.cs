
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ClockPuzzle : MonoBehaviour
{

    [Header("Puzzle Settings")]
    [SerializeField, Range(0, 23)]
    private int _targetHour = 14;

    [SerializeField, Range(0, 59)]
    private int _targetMinute = 32;

    [Header("UI")]
    [SerializeField] private GameObject _clockPanel;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _hintText;

    [Header("Clock Hands")]
    [SerializeField] private ClockHand _hourHand;
    [SerializeField] private ClockHand _minuteHand;

    [Header("Screen Fade")]
    [SerializeField] private ScreenFade _screenFade;

    [Header("Sound")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _successSound;

    [Header("On Solved")]
    [SerializeField] private UnityEvent _onSolved;

    private bool _isOpen;
    private bool _isTransitioning;
    private bool _isSolved;
    private bool _isDragging;
    private bool _draggedHourHand;

    // Сохранённое время
    private int _currentHour;
    private int _currentMinute;

    // Предварительные углы
    private float _previewHourAngle;
    private float _previewMinuteAngle;

    // Данные на момент начала перетаскивания
    private int _dragStartHour;
    private int _dragStartMinute;

    private float _dragStartHourAngle;
    private float _minuteDragDeltaDegrees;

    // Коррекция положения часовой стрелки
    private float _hourHandOffset;

    // Состояние управления до открытия головоломки
    private InputMode _previousInputMode;

    private CursorLockMode _previousLockState;
    private bool _previousCursorVisibility;


    private void Awake()
    {
        if (_clockPanel != null)
            _clockPanel.SetActive(false);
    }


    private void Start()
    {
        _currentHour = 0;
        _currentMinute = 0;

        _hourHandOffset = 0f;

        ApplyCommittedAngles();
        UpdateTimeText();

        if (_hintText != null)
            _hintText.text = "Set the correct time";
    }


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


    // Открытие головоломки через Interactable
    public void OpenPuzzle()
    {
        if (_isOpen || _isTransitioning || _isSolved)
            return;

        if (_clockPanel == null || _hourHand == null ||
            _minuteHand == null || _screenFade == null)
        {
            Debug.LogError(
                "ClockPuzzle has missing references!",
                gameObject
            );

            return;
        }

        // Сохраняем прежний режим управления
        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;

            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }

        // Сохраняем состояние курсора
        _previousLockState = Cursor.lockState;
        _previousCursorVisibility = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        _clockPanel.SetActive(true);

        _isOpen = true;
        _isTransitioning = true;

        _screenFade.FadeIn(() =>
        {
            _isTransitioning = false;
        });
    }


    // Начало вращения одной из стрелок
    public bool BeginHandDrag(bool isHourHand)
    {
        if (!_isOpen || _isTransitioning ||
            _isSolved || _isDragging)
        {
            return false;
        }

        _isDragging = true;
        _draggedHourHand = isHourHand;

        _dragStartHour = _currentHour;
        _dragStartMinute = _currentMinute;

        _dragStartHourAngle = _previewHourAngle;

        _minuteDragDeltaDegrees = 0f;

        _previewHourAngle = _hourHand.ClockwiseAngle;
        _previewMinuteAngle = _minuteHand.ClockwiseAngle;

        _dragStartHourAngle = _previewHourAngle;

        return true;
    }


    // Вращение стрелок
    public void DragHand(bool isHourHand, float deltaAngle)
    {
        if (!_isDragging || _isSolved || _isTransitioning)
            return;

        if (_draggedHourHand != isHourHand)
            return;

        if (isHourHand)
        {
            _previewHourAngle += deltaAngle;
        }

        else
        {
            _previewMinuteAngle += deltaAngle;

            _minuteDragDeltaDegrees += deltaAngle;

            _previewHourAngle += deltaAngle / 12f;
        }
        
        _hourHand.SetAngle(_previewHourAngle);
        _minuteHand.SetAngle(_previewMinuteAngle);

        UpdatePreviewTimeText();
    }


    // Фиксация времени при отпускании стрелки
    public void EndHandDrag(bool isHourHand, bool hasMoved)
    {
        if (!_isDragging)
            return;

        if (_draggedHourHand != isHourHand)
            return;

        _isDragging = false;

        if (!hasMoved)
        {
            ApplyCommittedAngles();
            return;
        }

        if (isHourHand)
        {
            // Игрок двигал часовую стрелку.

            float normalizedAngle =
                Mathf.Repeat(_previewHourAngle, 360f);

            // Каждый сектор 30 градусов соответствует часу.
            // Floor позволяет не учитывать минутную часть
            // при выборе часа.

            _currentHour =
                Mathf.FloorToInt(normalizedAngle / 30f) % 12;

            // Сохраняем независимое положение стрелки,
            // не изменяя минутную.

            float normalAngle =
                _currentHour * 30f +
                _currentMinute * 0.5f;

            _hourHandOffset = Mathf.DeltaAngle(
                normalAngle,
                normalizedAngle
            );
        }
        else
        {
            // Игрок двигал минутную стрелку.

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

            // Ставим минутную на ближайшую минуту.
            _previewMinuteAngle = _currentMinute * 6f;

            // Часовая остаётся плавной.
            _previewHourAngle = Mathf.Repeat(
                _dragStartHourAngle + movedMinutes * 0.5f,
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

        ApplyCommittedAngles();

        UpdateTimeText();

        // Проверка только после отпускания.
        CheckSolution();
    }


    // Отмена незавершённого вращения
    public void CancelHandDrag(bool isHourHand)
    {
        if (!_isDragging || _draggedHourHand != isHourHand)
            return;

        _isDragging = false;

        ApplyCommittedAngles();
    }


    // Приведение отрицательных чисел к правильному диапазону
    private int PositiveModulo(int value, int modulo)
    {
        return (value % modulo + modulo) % modulo;
    }


    // Восстановление визуальных углов из сохранённого времени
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
            _hourHand.SetAngle(hourAngle);

        if (_minuteHand != null)
            _minuteHand.SetAngle(minuteAngle);
    }

    private void UpdatePreviewTimeText()
    {
        if (_timeText == null)
            return;

        int previewHour;
        int previewMinute;

        if (_draggedHourHand)
        {
            float normalizedAngle = Mathf.Repeat(_previewHourAngle, 360f);

            previewHour = Mathf.FloorToInt((normalizedAngle / 30f)) % 12;

            previewMinute = _dragStartMinute;
        }
        else
        {
            int previewTotalMinutes = Mathf.RoundToInt(_dragStartMinute + _minuteDragDeltaDegrees / 6f);

            int hourCarry = Mathf.FloorToInt(previewTotalMinutes / 60f);

            previewMinute = PositiveModulo(previewTotalMinutes, 60);

            previewHour = PositiveModulo(_dragStartHour + hourCarry, 12);
        }
        _timeText.text = $"{previewHour:00}:{previewMinute:00}";
        
    }
    private void UpdateTimeText()
    {
        if (_timeText == null)
            return;

        _timeText.text =
            $"{_currentHour:00}:{_currentMinute:00}";
    }


    // Проверка правильного времени
    private void CheckSolution()
    {
        int targetHourOnClock = _targetHour % 12;

        if (_currentHour != targetHourOnClock)
            return;

        if (_currentMinute != _targetMinute)
            return;

        CompletePuzzle();
    }


    private void CompletePuzzle()
    {
        if (_isSolved)
            return;

        _isSolved = true;
        _isOpen = false;
        _isDragging = false;
        _isTransitioning = true;

        if (_hintText != null)
            _hintText.text = "Correct! Puzzle solved.";

        // Позволяет подключить другие события в Inspector.
        _onSolved?.Invoke();

        StartCoroutine(FinishPuzzle());
    }


    private IEnumerator FinishPuzzle()
    {
        float waitTime = 0.5f;

        if (_audioSource != null && _successSound != null)
        {
            _audioSource.PlayOneShot(_successSound);
            waitTime = _successSound.length;
        }

        yield return new WaitForSecondsRealtime(waitTime);

        _clockPanel.SetActive(false);

        _screenFade.FadeOut(RestoreAfterClosing);
    }


    // Закрытие головоломки клавишей Escape
    public void ClosePuzzle()
    {
        if (!_isOpen || _isTransitioning)
            return;

        _isDragging = false;

        ApplyCommittedAngles();

        _isOpen = false;
        _isTransitioning = true;

        _clockPanel.SetActive(false);

        _screenFade.FadeOut(RestoreAfterClosing);
    }


    private void RestoreAfterClosing()
    {
        Cursor.lockState = _previousLockState;
        Cursor.visible = _previousCursorVisibility;

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _previousInputMode
            );
        }

        _isTransitioning = false;
    }
}
