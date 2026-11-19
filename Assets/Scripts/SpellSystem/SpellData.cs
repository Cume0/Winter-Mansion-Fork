using UnityEngine;

[CreateAssetMenu(fileName = "NewSpell", menuName = "Spells/Spell Data")]
public class SpellData : ScriptableObject
{
    public string spellName;
    public GameObject effectPrefab;
    public EffectType effectType;
    public ScopeType scopeType;
    public float min_value;
    public float max_value;
    public float range;
    public float duration; // В раундах
    public float energyCost;
}
