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

    public void TakeDamage(int damage)
    {
        stats.currentHP -= damage;
        if (stats.currentHP <= 0)
        {
            isAlive = false;
            // Handle death logic here (e.g., play animation, remove from combat, etc.)
        }
    }

    public void UseAction()
    {
        hasAction = false;
        useActionEvent?.Invoke();
    }

    public void UseMovement(float distance)
    {
        remainingMovement -= distance;
        if (remainingMovement <= 0)
        {
            hasMovement = false;
            remainingMovement = 0;
        }
        useMovementEvent?.Invoke();
    }

    public void TakeTurn()
    {
        
    }
}