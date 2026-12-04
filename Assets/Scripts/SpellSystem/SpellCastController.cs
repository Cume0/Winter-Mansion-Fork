using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;

public class SpellCastController : MonoBehaviour
{
    // ЗАТЕМНЕНИЕ СТРЕЛОК

    [SerializeField] private SpellDB spellDB;
    [SerializeField] private SpellTargeting spellTargeting;

    private InputActionMap action_map_main;
    private InputActionMap action_map_music;

    private InputAction up_key_action;
    private InputAction down_key_action;
    private InputAction left_key_action;
    private InputAction right_key_action;

    private InputAction start_play_action;

    private SpellInputBuffer spellInputBuffer;

    private Combatant myTurn;
    private SpellData pendingSpell;

    [SerializeField] private float waitTime = 0.6f;
    private Coroutine recoverRoutine;

    [SerializeField] private ArrowsUI arrowsUI;

    // ---------- ДЛЯ ТУТОРИАЛА ----------

    /// <summary>Игрок нажал стрелку во время каста.</summary>
    public event System.Action<Direction> OnArrowInput;
    /// <summary>Заклинание реально применено (для целевых — после выбора цели).</summary>
    public event System.Action<SpellData> OnSpellCast;
    /// <summary>Комбинация распознана как заклинание (до выбора цели).</summary>
    public event System.Action<SpellData> OnSpellResolved;
    /// <summary>Каст не удался: неверная комбинация, таймаут или отмена выбора цели.</summary>
    public event System.Action OnSpellFailed;

    /// <summary>
    /// Если задано — сработать может только это заклинание,
    /// любая другая комбинация считается ошибкой (без дикой магии).
    /// </summary>
    public SpellData RequiredSpell { get; set; }

    public SpellDB SpellDatabase => spellDB;

    /// <summary>
    /// Тихо отменить ожидающий каст (выбор цели), не вызывая OnSpellFailed.
    /// Возвращает управление в Explore.
    /// </summary>
    public void CancelPendingCast()
    {
        if (pendingSpell == null) return;

        pendingSpell = null;
        spellTargeting.EndTargeting();
    }

    void Awake ()
    {
        spellInputBuffer = new SpellInputBuffer();
        spellInputBuffer.OnSequenceComplete += HandleSpellReady;
        spellInputBuffer.OnSequenceCancelled += HandleSequenceCancelled;

        spellTargeting.OnTargetConfirmed += (targetInfo) =>
        {
            if (pendingSpell == null) return;
            SpellPoop.Cast(pendingSpell, GetComponent<EntityController>(), targetInfo);
            if (myTurn != null) myTurn.UseAction();
            SpellData cast = pendingSpell;
            pendingSpell = null;
            OnSpellCast?.Invoke(cast);
        };
        spellTargeting.OnTargetCancelled += () =>
        {
            pendingSpell = null;
            OnSpellFailed?.Invoke();
        };

        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_music = asset.FindActionMap("Music");
        action_map_main = asset.FindActionMap("Main");

        // Music Keys
        up_key_action = action_map_music.FindAction("Up");
        down_key_action = action_map_music.FindAction("Down");
        left_key_action = action_map_music.FindAction("Left");
        right_key_action = action_map_music.FindAction("Right");

        start_play_action = action_map_main.FindAction("PlayMusic");
    }

    void Start()
    {
        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    void OnDestroy()
    {
        if (CombatManager.Instance == null) return;
        CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
    }

    void Update()
    {
        if(CanCast())
        {
            EnableMusicControls();
            HandleMusicKeys();
        }

        if (InputModeController.Instance.Mode == InputMode.Music)
        {
            spellInputBuffer.Tick(Time.deltaTime);
        }
    }

    public void EnableMusicControls()
    {
        if (start_play_action.WasPressedThisFrame())
        {
            arrowsUI.ForceFinishFade();

            arrowsUI.TurnOnArrowsUI();
            InputModeController.Instance.SetMode(InputMode.Music);
        }
    }

    private void HandleMusicKeys()
    {
        if (up_key_action.WasPressedThisFrame())
        {
            arrowsUI.SpawnUpArrow();
            OnArrowInput?.Invoke(Direction.Up);
            spellInputBuffer.AddInput(Direction.Up);
        }
        if (down_key_action.WasPressedThisFrame())
        {
            arrowsUI.SpawnDownArrow();
            OnArrowInput?.Invoke(Direction.Down);
            spellInputBuffer.AddInput(Direction.Down);
        }
        if (left_key_action.WasPressedThisFrame())
        {
            arrowsUI.SpawnLeftArrow();
            OnArrowInput?.Invoke(Direction.Left);
            spellInputBuffer.AddInput(Direction.Left);
        }
        if (right_key_action.WasPressedThisFrame())
        {
            arrowsUI.SpawnRightArrow();
            OnArrowInput?.Invoke(Direction.Right);
            spellInputBuffer.AddInput(Direction.Right);
        }
    }
    private void HandleSpellReady(List<Direction> sequence)
    {
        arrowsUI.ForceFinishFade();

        List<Direction> spellSequence = new List<Direction>(sequence);

        SpellData result;

        if (RequiredSpell != null)
        {
            // Туториал: только нужное заклинание, без дикой магии.
            SpellData found = spellDB.FindSpell(spellSequence);
            result = found == RequiredSpell ? found : null;
        }
        else
        {
            result = SpellChecker.Resolve(spellSequence, spellDB);
        }

        if (myTurn != null && result == null) myTurn.UseAction();

        if (result != null)
        {
            Debug.Log("Cast spell: " + result.spellName);
            OnSpellResolved?.Invoke(result);
            if(result.scopeType == ScopeType.Self)
            {
                SpellPoop.Cast(result, GetComponent<EntityController>(), new TargetInfo());
                if (myTurn != null) myTurn.UseAction();
                OnSpellCast?.Invoke(result);

                WaitingTimeBeforeExplore();
            }

            else if(result.scopeType == ScopeType.SingleTarget)
            {
                pendingSpell = result;
                spellTargeting.StartTargeting(result, GetComponent<EntityController>());
            }
            else if(result.scopeType == ScopeType.GroundPoint)
            {
                pendingSpell = result;
                spellTargeting.StartTargeting(result, GetComponent<EntityController>());
            }
            else if(result.scopeType == ScopeType.Cone)
            {
                pendingSpell = result;
                spellTargeting.StartTargeting(result, GetComponent<EntityController>());
            }
        }
        else
        {
            WaitingTimeBeforeExplore();
            OnSpellFailed?.Invoke();
        }

        spellInputBuffer.Reset();

        arrowsUI.TurnOffArrowsUI();
    }
    private void HandleSequenceCancelled()
    {
        arrowsUI.ForceFinishFade();

        Debug.Log("Spell sequence cancelled due to timeout.");

        WaitingTimeBeforeExplore();

        spellInputBuffer.Reset();

        arrowsUI.TurnOffArrowsUI();

        OnSpellFailed?.Invoke();
    }

    // ДЛЯ БОЯ и НЕ БОЯ
    private void HandleTurnStarted(Combatant c)
    {
        if (c.isPlayer) myTurn = c;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (!c.isPlayer) return;
        myTurn = null;
        if (InputModeController.Instance.Mode == InputMode.Music) HandleSequenceCancelled();
    }

    private bool CanCast()
    {
        if (!CombatManager.combatActive) return true;
        return myTurn != null && myTurn.hasAction;
    }

    private void WaitingTimeBeforeExplore()
    {
        if (recoverRoutine != null) StopCoroutine(recoverRoutine);
        recoverRoutine = StartCoroutine(RecoverRoutine());
    }

    private IEnumerator RecoverRoutine()
    {
        InputModeController.Instance.SetMode(InputMode.Locked);   // пока ждём, ввод выключен
        yield return new WaitForSeconds(waitTime);

        if (!CombatManager.combatActive || myTurn != null)        // только если ход ещё мой
            InputModeController.Instance.SetMode(InputMode.Explore);

        recoverRoutine = null;
    }
}
