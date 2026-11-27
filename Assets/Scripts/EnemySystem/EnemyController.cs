using UnityEngine;

public class EnemyController : EntityController
{
    [SerializeField] public float speed = 2f;
    [SerializeField] public float detectionRange = 5f;
    [SerializeField] public float alarmRange = 5f;
    [SerializeField] public Transform player;
    [SerializeField] public float attackRange = 1f;


    // PATROL STATE VARIABLES
    [SerializeField] public GameObject patrolPoints;


    private IEnemyState currentState;

    private void Start()
    {
        SwitchState(new PatrolState(this));
    }

    private void Update()
    {
        if (currentState != null)
        {
            currentState.Update();
        }
    }

    public void SwitchState(IEnemyState newState)
    {
        if (currentState != null)
        {
            currentState.Exit();
        }

        currentState = newState;

        if (currentState != null)
        {
            currentState.Enter();
        }
    }

    public override void TakeDamage(int amount)
    {
        base.TakeDamage(amount);
    
        // не в бою: удар втягивает врага в бой
        EnemyController enemy = GetComponent<EnemyController>();
        if (enemy != null && GetHealth() > 0)
            CombatManager.Instance.TryJoinCombat(enemy);
    }

    protected override void ProcessZeroHP()
    {
        if (GetHealth() > 0) return;
        SwitchState(null);
        base.ProcessZeroHP();
    }
}
