using UnityEngine;
using System.Collections;

public class ChestSlide : MonoBehaviour, IInteractable
{
   [Header("Interaction")]
    [SerializeField] private string _prompt = "Move chest";

    [Header("Movement")]
    [SerializeField] private float _slideDistance = 1.2f;
    [SerializeField] private float _slideDuration = 1.2f;

    [Tooltip("Reference for screen-left movement")]
    [SerializeField] private Transform _directionReference;

    [Tooltip("Used if no direction reference is assigned")]
    [SerializeField] private Vector3 _localMoveDirection = Vector3.left;

    [Header("Interaction Layers")]
    [SerializeField] private int _lockedLayer = 0;
    [SerializeField] private int _interactableLayer = 6;

    private bool _isUnlocked;
    private bool _isMoving;
    private bool _hasMoved;

    public string InteractionPrompt => _prompt;

    private void Awake()
    {
        // До решения головоломки сундук
        // нельзя обнаружить через Interactor.
        gameObject.layer = _lockedLayer;
    }

    // Этот метод вызывается после решения часов.
    public void UnlockFromPuzzle()
    {
        if (_isUnlocked)
            return;

        _isUnlocked = true;

        // Layer 6 уже используется в твоём проекте
        // для интерактивных объектов.
        gameObject.layer = _interactableLayer;

        Debug.Log("Secret chest unlocked!");
    }

    // Стандартный интерфейс взаимодействия WinterInside.
    public bool Interact(Interactor interactor)
    {
        if (!_isUnlocked || _isMoving || _hasMoved)
            return false;

        StartCoroutine(SlideChest());

        return true;
    }

    private IEnumerator SlideChest()
    {
        _isMoving = true;

        Vector3 startPosition = transform.position;

        Vector3 direction = GetSlideDirection();

        Vector3 targetPosition =
            startPosition + direction * _slideDistance;

        float elapsed = 0f;

        while (elapsed < _slideDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / _slideDuration
            );

            // Плавное ускорение и замедление.
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                smoothT
            );

            yield return null;
        }

        transform.position = targetPosition;

        _isMoving = false;
        _hasMoved = true;

        // После перемещения больше нельзя взаимодействовать
        // с этим сундуком.
        gameObject.layer = _lockedLayer;

        Debug.Log("Secret chest moved. Hatch revealed!");
    }

    private Vector3 GetSlideDirection()
    {
        Vector3 direction;

        if (_directionReference != null)
        {
            // Двигаемся в левую сторону относительно камеры.
            direction = -_directionReference.right;
        }
        else
        {
            direction = transform.TransformDirection(
                _localMoveDirection
            );
        }

        // Не допускаем движения вверх или вниз.
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.left;

        return direction.normalized;
    }
}
