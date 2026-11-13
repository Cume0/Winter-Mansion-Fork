using UnityEngine;

public abstract class EntityController : MonoBehaviour
{
    [SerializeField] public CharSheet characterSheet;

    public event System.Action<int, int> OnHealthChanged;


    protected virtual void Awake()
    {
        characterSheet = Instantiate(characterSheet);
    }

    public virtual void TakeDamage(int amount)
    {
        characterSheet.GetDamage(amount);
        NotifyHealthChanged();

        if (characterSheet.currentHP == 0)
        {
            Destroy(gameObject);
        }   

        Combatant c = GetComponent<Combatant>();
        if (c != null)
        {
            c.CheckDeath();                           // в бою: проверяем смерть
            return;
        }

        // не в бою: удар втягивает врага в бой
        EnemyController enemy = GetComponent<EnemyController>();
        if (enemy != null && characterSheet.currentHP > 0)
            CombatManager.Instance.TryJoinCombat(enemy);
    }

    public void Heal(int amount)
    {
        characterSheet.Heal(amount);
        NotifyHealthChanged();
    }

    protected void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(characterSheet.currentHP, characterSheet.maxHP);
    }
}
