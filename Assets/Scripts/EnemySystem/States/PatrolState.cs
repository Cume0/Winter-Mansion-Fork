using UnityEngine;

public class PatrolState : IEnemyState
{
    private EnemyController enemyController;
    private GameObject patrolPoints;
    private int currentPatrolIndex = 0;
    private bool isPatrolling = true;
    private float waitTime = 1f; // Время ожидания на каждой точке патруля

    public PatrolState(EnemyController controller)
    {
        enemyController = controller;
        patrolPoints = enemyController.patrolPoints;
    }
    
    public void Enter()
    {
        isPatrolling = patrolPoints != null && patrolPoints.transform.childCount > 0;
    }

    public void Exit()
    {
        
    }

    public void Update()
    {
        if(isPatrolling)
        {
            Walk();
        }
        CheckForPlayer();
    }

    private void CheckForPlayer()
    {
        if(enemyController.player != null)
        {
            float distanceToPlayer = Vector3.Distance(enemyController.transform.position, enemyController.player.transform.position);
            if (distanceToPlayer <= enemyController.detectionRange)
            {
                Debug.Log("Player detected!");
                CombatManager.Instance.TryJoinCombat(enemyController);
            }
        }
    }

    private void Walk()
    {
        Transform patrolPoint = patrolPoints.transform.GetChild(currentPatrolIndex);

        enemyController.transform.position = Vector3.MoveTowards(enemyController.transform.position, patrolPoint.position, enemyController.speed * Time.deltaTime);
        if (Vector3.Distance(enemyController.transform.position, patrolPoint.position) < 0.1f)
        {
            waitTime -= Time.deltaTime;
            if (waitTime <= 0f)
            {
                waitTime = 2f; // Сброс времени ожидания
                currentPatrolIndex++;
                if (currentPatrolIndex >= patrolPoints.transform.childCount)
                {
                    currentPatrolIndex = 0;
                }
            }
        }
    }
}
