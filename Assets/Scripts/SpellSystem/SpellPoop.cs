using UnityEngine;

public static class SpellPoop
{
    static public void Cast(SpellData spell, EntityController caster, TargetInfo target)
    {
        switch (spell.effectType)
        {
            case EffectType.Spawn:
                Spawn(spell, caster, target);
                break;
            case EffectType.Damage:
                Damage(spell, caster, target);
                break;
            case EffectType.Heal:
                Heal(spell, caster, target);
                break;
            // case EffectType.Stun:
            //     Stun(spell, caster, target);
            //     break;
            // case EffectType.Dispel:
            //     Dispel(spell, caster, target);
            //     break;

        }
    }

    static private void Spawn(SpellData spell, EntityController caster, TargetInfo target)
    {
        Object.Instantiate(spell.effectPrefab, target.position, Quaternion.identity);
    }
    static private void Damage(SpellData spell, EntityController caster, TargetInfo target)
    {
        target.enemy.characterSheet.GetDamage(RandomizeDamage(spell));
    }
    static private void Heal(SpellData spell, EntityController caster, TargetInfo target)
    {
        caster.characterSheet.Heal(RandomizeDamage(spell));
    }
    // static private void Stun(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }
    // static private void Dispel(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }

    static private int RandomizeDamage(SpellData spell)
    {
        int damage;
        damage = Mathf.RoundToInt(Random.Range(spell.min_value, spell.max_value));
        return damage;
    }
}
