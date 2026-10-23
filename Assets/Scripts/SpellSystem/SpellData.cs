using UnityEngine;

[CreateAssetMenu(fileName = "NewSpell", menuName = "Spells/Spell Data")]
public class SpellData : ScriptableObject
{
    public string spellName;
    public GameObject effectPrefab;
    public float damage;
    public float range;
    public float duration;
    public float energyCost;
}
