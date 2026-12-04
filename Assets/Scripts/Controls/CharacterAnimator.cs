using UnityEngine;

/// <summary>
/// Связывает игровую логику с Animator персонажа (игрок или враг).
///
/// - Speed: считается по реальному смещению объекта, поэтому работает
///   и с PlayerController (rb.MovePosition), и с NavMeshAgent.
/// - Поворот модели в сторону движения (у игрока его больше никто не делает).
/// - Hit / Die: по изменению здоровья EntityController.
/// - Cast: по событию SpellCastController.OnSpellCast (если есть).
///
/// Вешается на корень персонажа (где EntityController). Animator — на дочерней модели.
/// </summary>
public class CharacterAnimator : MonoBehaviour
{
    // Имена совпадают с MainCharacterAnimatorSetup.
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveAnimSpeedHash = Animator.StringToHash("MoveAnimSpeed");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int CastHash = Animator.StringToHash("Cast");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    [Header("References")]
    [Tooltip("Animator на модели. Пусто — ищется среди дочерних.")]
    [SerializeField] private Animator _animator;
    [Tooltip("Что поворачивать в сторону движения. Пусто — объект Animator'а.")]
    [SerializeField] private Transform _model;

    [Header("Movement")]
    [Tooltip("Скорость (м/с), при которой Walk проигрывается с нормальной скоростью. " +
             "Подбери так, чтобы ноги не скользили.")]
    [SerializeField, Min(0.01f)] private float _walkAnimationSpeed = 2f;
    [SerializeField] private Vector2 _moveAnimSpeedClamp = new Vector2(0.5f, 2f);
    [Tooltip("Сглаживание скорости (меньше — резче).")]
    [SerializeField, Min(0f)] private float _speedSmoothTime = 0.08f;

    [Header("Rotation")]
    [Tooltip("Поворачивать модель по направлению движения. " +
             "Для врагов с NavMeshAgent (updateRotation) можно выключить.")]
    [SerializeField] private bool _faceMovement = true;
    [SerializeField, Min(0f)] private float _turnSpeed = 720f;

    [Header("Events")]
    [SerializeField] private bool _playHitOnDamage = true;
    [SerializeField] private bool _playCastOnSpell = true;

    private EntityController _entity;
    private SpellCastController _caster;

    private Vector3 _lastPosition;
    private float _speed;
    private float _speedVelocity;
    private int _lastHealth;
    private bool _dead;


    private void Awake()
    {
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (_model == null && _animator != null)
            _model = _animator.transform;

        if (_animator != null)
            _animator.applyRootMotion = false;   // движение делает код, не анимация

        _entity = GetComponent<EntityController>();
        _caster = GetComponent<SpellCastController>();

        _lastPosition = transform.position;
    }

    private void OnEnable()
    {
        if (_entity != null)
        {
            _lastHealth = _entity.GetHealth();
            _entity.OnHealthChanged += HandleHealthChanged;
        }

        if (_caster != null)
            _caster.OnSpellCast += HandleSpellCast;
    }

    private void OnDisable()
    {
        if (_entity != null)
            _entity.OnHealthChanged -= HandleHealthChanged;

        if (_caster != null)
            _caster.OnSpellCast -= HandleSpellCast;
    }


    // =========================================
    // MOVEMENT
    // =========================================

    private void LateUpdate()
    {
        if (_animator == null || Time.deltaTime <= 0f)
            return;

        Vector3 delta = transform.position - _lastPosition;
        delta.y = 0f;
        _lastPosition = transform.position;

        float rawSpeed = _dead ? 0f : delta.magnitude / Time.deltaTime;
        _speed = Mathf.SmoothDamp(_speed, rawSpeed, ref _speedVelocity, _speedSmoothTime);

        _animator.SetFloat(SpeedHash, _speed);
        _animator.SetFloat(MoveAnimSpeedHash,
            Mathf.Clamp(_speed / _walkAnimationSpeed, _moveAnimSpeedClamp.x, _moveAnimSpeedClamp.y));

        if (_faceMovement && !_dead && _model != null && delta.sqrMagnitude > 0.000001f)
        {
            Quaternion target = Quaternion.LookRotation(delta.normalized, Vector3.up);
            _model.rotation = Quaternion.RotateTowards(_model.rotation, target, _turnSpeed * Time.deltaTime);
        }
    }


    // =========================================
    // ACTIONS (можно вызывать и из других скриптов)
    // =========================================

    public void PlayCast()
    {
        if (_animator != null && !_dead) _animator.SetTrigger(CastHash);
    }

    public void PlayHit()
    {
        if (_animator != null && !_dead) _animator.SetTrigger(HitHash);
    }

    public void PlayDeath()
    {
        if (_animator == null || _dead) return;

        _dead = true;
        _animator.SetBool(IsDeadHash, true);
        _animator.SetTrigger(DieHash);

        // Экран смерти ставит Time.timeScale = 0 — анимация смерти должна доиграть.
        _animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }


    // =========================================
    // EVENTS
    // =========================================

    private void HandleHealthChanged(int current, int max)
    {
        if (current <= 0)
            PlayDeath();
        else if (_playHitOnDamage && current < _lastHealth)
            PlayHit();

        _lastHealth = current;
    }

    private void HandleSpellCast(SpellData spell)
    {
        if (_playCastOnSpell)
            PlayCast();
    }
}
