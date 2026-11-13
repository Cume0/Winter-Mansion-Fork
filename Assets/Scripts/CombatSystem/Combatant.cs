using UnityEngine;

public class Combatant : MonoBehaviour
{
    public CharSheet stats;
    public int initiative;
    public bool hasAction;
    public bool hasMovement;
    public float remainingMovement;
    public bool isAlive;
    public bool isPlayer;
    public const float MovementPerTurn = 5.0f;

    public event System.Action useActionEvent;
    public event System.Action useMovementEvent;
    public event System.Action<Combatant> onDiedEvent;

    public void Initialize(CharSheet charSheet, GameObject entityPrefab, bool playerControlled)
    {
        stats = charSheet;
        isPlayer = playerControlled;
        isAlive = stats.currentHP > 0;
        ResetTurn();
    }

    public void ResetTurn()
    {
        hasAction = true;
        hasMovement = true;
        remainingMovement = MovementPerTurn;
    }

    public void CheckDeath()
    {
        if (!isAlive || stats.currentHP > 0) return;
        isAlive = false;
        onDiedEvent?.Invoke(this);
    }

    public void UseAction()
    {
        hasAction = false;
        useActionEvent?.Invoke();
    }

    public void UseMovement(float distance)
    {
        remainingMovement = Mathf.Max(0, remainingMovement - distance);

        hasMovement = remainingMovement > 0.001f;

        useMovementEvent?.Invoke();
    }
}