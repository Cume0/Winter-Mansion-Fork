using UnityEngine;

[System.Flags]
public enum EffectType { None = 0, Damage = 1, Heal = 2, Spawn = 4, ApplyStatus = 8, Dispel = 16 }

[CreateAssetMenu(fileName = "NewSpell", menuName = "Spells/Spell Data")]
public class SpellData : ScriptableObject
{
    public string spellName;
    public GameObject effectPrefab;
    public EffectType effectType;          // в инспекторе можно отметить несколько
    public ScopeType scopeType;
    public StatusEffectData statusEffect;  // нужен, если отмечен ApplyStatus
    public float min_value;
    public float max_value;
    public float range;
    public float duration;                 // в раундах
    public float energyCost;
}