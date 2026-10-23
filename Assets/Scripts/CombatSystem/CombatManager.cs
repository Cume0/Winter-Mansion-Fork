using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [SerializeField] private List<Combatant> combatants = new List<Combatant>();        // ходят в текущем раунде
    [SerializeField] private List<Combatant> pendingCombatants = new List<Combatant>(); // подключились посреди раунда
    static public bool combatActive { get; private set; } = false;
    static public Combatant currentCombatant;

    private int currentTurnIndex = 0;
    private int round = 1;
    
    public event System.Action<Combatant> OnTurnStarted;
    public event System.Action<Combatant> OnTurnEnded;
    public event System.Action<IReadOnlyList<Combatant>> OnCombatStarted;
    public event System.Action OnCombatEnded;

    public event System.Action<Combatant> OnCombatantPending;
    public event System.Action<IReadOnlyList<Combatant>> OnPendingMerged;

    private void Update()
    {
        if (combatActive && Keyboard.current.spaceKey.wasPressedThisFrame)
            EndTurn();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ---------- ВХОД В БОЙ ----------

    public void TryJoinCombat(EnemyController spotter)
    {
        if (spotter.GetComponent<Combatant>() != null) return; // уже в бою

        List<Combatant> newcomers = CreateEnemyCombatants(spotter);

        if (!combatActive)
            StartCombat(spotter.player, newcomers);
        else
        {
            pendingCombatants.AddRange(newcomers); // ждут следующего раунда
            foreach (Combatant c in newcomers)
                OnCombatantPending?.Invoke(c);
        }
            
    }

    private void StartCombat(Transform player, List<Combatant> enemies)
    {
        combatants.Add(CreatePlayerCombatant(player));
        combatants.AddRange(enemies);
        combatActive = true;
        currentTurnIndex = 0;
        round = 1;
        SortByInitiative();

        OnCombatStarted?.Invoke(combatants);
        StartTurn();
    }

    // ---------- СОЗДАНИЕ УЧАСТНИКОВ ----------

    // Заметивший враг + все враги в радиусе тревоги
    private List<Combatant> CreateEnemyCombatants(EnemyController spotter) // соседи
    {
        List<Combatant> result = new List<Combatant>();
        result.Add(CreateEnemyCombatant(spotter));

        foreach (EnemyController neighbor in FindEnemiesInAlarmRange(spotter))
        {
            result.Add(CreateEnemyCombatant(neighbor));
        }
        return result;
    }

    private Combatant CreateEnemyCombatant(EnemyController enemy)
    {
        Combatant c = AttachCombatant(enemy.gameObject, false);
        enemy.SwitchState(new InCombatState());
        return c;
    }

    private Combatant CreatePlayerCombatant(Transform player)
    {
        return AttachCombatant(player.gameObject, true);
    }

    // Общая часть для игрока и врага
    private Combatant AttachCombatant(GameObject target, bool isPlayer)
    {
        Combatant c = target.AddComponent<Combatant>();
        c.Initialize(target.GetComponent<EntityController>().characterSheet, target, isPlayer);
        RollInitiative(c);
        return c;
    }

    // Только ищет, ничего не меняет
    private List<EnemyController> FindEnemiesInAlarmRange(EnemyController spotter)
    {
        List<EnemyController> found = new List<EnemyController>();
        Collider[] hits = Physics.OverlapSphere(spotter.transform.position, spotter.alarmRange);

        foreach (Collider hit in hits)
        {
            EnemyController other = hit.GetComponentInParent<EnemyController>();

            if (other == null || other == spotter) continue;
            if (other.GetComponent<Combatant>() != null) continue; // уже в бою
            if (found.Contains(other)) continue;                   // уже нашли (у врага несколько коллайдеров)

            found.Add(other);
        }
        return found;
    }

    // ---------- ИНИЦИАТИВА ----------

    private void RollInitiative(Combatant c)
    {
        c.initiative = Random.Range(1, 21) + c.stats.dexterity;
    }

    private void SortByInitiative()
    {
        combatants.Sort((a, b) => b.initiative.CompareTo(a.initiative));
    }

    // ---------- ХОДЫ ----------
    private void StartTurn()
    {
        Combatant current = combatants[currentTurnIndex];
        currentCombatant = current;
        current.ResetTurn();
        OnTurnStarted?.Invoke(current);
        Debug.Log($"Раунд {round}, ход: {current.name}");
    }

    public void EndTurn()
    {
        if (!combatActive) return;

        Combatant current = combatants[currentTurnIndex];
        OnTurnEnded?.Invoke(current);

        currentTurnIndex++;
        if (currentTurnIndex >= combatants.Count)
        {
            currentTurnIndex = 0;
            round++;
            MergePendingCombatants();
        }
        currentCombatant = null;
        StartTurn();
    }

    // ---------- РАУНДЫ И ЗАВЕРШЕНИЕ ----------

    // Вызовем из NextTurn(), когда раунд дойдёт до конца
    private void MergePendingCombatants()
    {
        if (pendingCombatants.Count == 0) return;

        combatants.AddRange(pendingCombatants);
        pendingCombatants.Clear();
        SortByInitiative();

        OnPendingMerged?.Invoke(combatants);
    }

    public void EndCombat()
    {
        foreach (Combatant c in combatants) Destroy(c);
        foreach (Combatant c in pendingCombatants) Destroy(c);

        combatants.Clear();
        pendingCombatants.Clear();
        combatActive = false;

        currentTurnIndex = 0;
        round = 1;

        OnCombatEnded?.Invoke();
    }
}