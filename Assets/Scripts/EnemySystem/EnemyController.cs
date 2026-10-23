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
}
