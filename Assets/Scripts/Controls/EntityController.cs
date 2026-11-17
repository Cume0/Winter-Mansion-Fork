using UnityEngine;

public abstract class EntityController : MonoBehaviour, IHealth, IStats
{
    [SerializeField] private CharSheet characterSheet;

    [SerializeField] private int _currentHP;
    [SerializeField] private int _maxHP;
    [SerializeField] private int _dexterity;

    public event System.Action<int, int> OnHealthChanged;


    protected virtual void Awake()
    {
        _currentHP = characterSheet.currentHP;
        _maxHP = characterSheet.maxHP;

        // characterSheet = Instantiate(characterSheet);
    }

    public virtual void TakeDamage(int amount)
    {
        _currentHP = Mathf.Max(0, GetHealth() - amount);

        NotifyHealthChanged();

        ProcessZeroHP();

        Combatant c = GetComponent<Combatant>();
        if (c != null)
        {
            c.CheckDeath();                           // в бою: проверяем смерть
            return;
        }
    }

    protected virtual void ProcessZeroHP()
    {
        if (GetHealth() <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void Heal(int amount)
    {
        Debug.LogWarning($"Healing {gameObject.name} for {amount} HP.");
        _currentHP = Mathf.Min(_maxHP, GetHealth() + amount);
        NotifyHealthChanged();
    }

    protected void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(GetHealth(), _maxHP);
    }

    public int GetHealth()
    {
        return _currentHP;
    }

    public int GetMaxHealth()
    {
        return _maxHP;
    }

    public int GetDexterity()
    {
        return characterSheet.dexterity;
    }
}
