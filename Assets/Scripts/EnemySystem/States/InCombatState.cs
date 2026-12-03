using UnityEngine;
using System.Collections;

public class InCombatState : IEnemyState
{
    private const float Epsilon = 0.001f;
    private const int AttackDamage = 5;        // урон одной атаки
    private const float EndTurnDelay = 1f;     // пауза перед концом хода, чтобы игрок успел увидеть удар

    private readonly EnemyController enemy;
    private readonly Transform player;

    private Combatant me;        // моя «карточка» в бою (хранит действие и остаток движения)
    private bool isMyTurn;       // сейчас ходит именно этот враг
    private bool turnEnding;     // конец хода уже запланирован, повторно не планировать

    public InCombatState(EnemyController controller)
    {
        enemy = controller;
        player = controller.player;
    }

    public void Enter()
    {
        me = enemy.GetComponent<Combatant>();   // к этому моменту Combatant уже добавлен врагу
        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    public void Exit()
    {
        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
            CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
        }

        // Враг больше не находится в боевом состоянии.
        isMyTurn = false;
        turnEnding = false;
    }

    // ---------- ЛОГИКА ХОДА (каждый кадр, пока ход мой) ----------

    public void Update()
    {
        if (!isMyTurn || turnEnding) return;

        if (InAttackRange())
        {
            if (me.CanCast) Attack();   // атакует, только если ему не запрещено
            EndTurnLater();
            return;
        }

        // идти нельзя: нет метров или есть запрет на движение
        if (!me.CanMove)
        {
            EndTurnLater();
            return;
        }

        MoveTowardsPlayer();
    }

    private bool InAttackRange()
    {
        float distance = Vector3.Distance(
            enemy.transform.position,
            player.position
        );

        return distance <= enemy.attackRange + Epsilon;
    }

    private void MoveTowardsPlayer()
    {
        Vector3 toPlayer = player.position - enemy.transform.position;
        float distance = toPlayer.magnitude;

        float distanceToAttackRange = distance - enemy.attackRange;

        if (distanceToAttackRange <= 0.001f)
        {
            return;
        }

        float step = Mathf.Min(
            enemy.speed * Time.deltaTime,
            distanceToAttackRange,
            me.remainingMovement
        );

        if (step <= 0.001f)
        {
            EndTurnLater();
            return;
        }

        enemy.transform.position += toPlayer.normalized * step;

        me.UseMovement(step);
    }

    private void Attack()
    {
        if (!me.hasAction) return;

        Debug.Log(enemy.name + " attacks player!");
        player.GetComponent<EntityController>().TakeDamage(AttackDamage);
        me.UseAction();
    }

    // ---------- НАЧАЛО И КОНЕЦ ХОДА ----------

    private void HandleTurnStarted(Combatant c)
    {
        if (c != me) return;

        if (me.IsStunned) return;   // оглушён: не ходим вообще, ход пропустит CombatManager

        isMyTurn = true;
        turnEnding = false;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (c != me) return;

        isMyTurn = false;
    }

    private void EndTurnLater()
    {
        turnEnding = true;
        enemy.StartCoroutine(EndTurnAfterDelay());
        
    }

    private IEnumerator EndTurnAfterDelay()
    {
        yield return new WaitForSeconds(EndTurnDelay);

        // за это время ход мог закончиться по другой причине (смерть, конец боя)
        if (isMyTurn && CombatManager.combatActive)
        {
            CombatManager.Instance.EndTurn();
        }
    }
}