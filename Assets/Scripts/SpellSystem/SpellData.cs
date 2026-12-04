using UnityEngine;

[System.Flags]
public enum EffectType { None = 0, Damage = 1, Heal = 2, Spawn = 4, ApplyStatus = 8, Dispel = 16, Chain = 32 }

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

    [Header("Chain (EffectType.Chain)")]
    [Tooltip("Максимум целей, включая первую (даже если врагов рядом больше).")]
    [Min(1)] public int chainMaxTargets = 3;
    [Tooltip("Как далеко разряд может перепрыгнуть от одного врага к следующему.")]
    [Min(0f)] public float chainRange = 5f;
    [Tooltip("Множитель урона на каждый прыжок: 1 = одинаково, 0.75 = каждый следующий на 25% слабее.")]
    [Range(0f, 1f)] public float chainDamageMultiplier = 0.75f;
    [Tooltip("Не прыгать сквозь стены.")]
    public bool chainRequiresLineOfSight = true;
}