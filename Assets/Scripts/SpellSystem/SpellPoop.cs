using UnityEngine;
using System.Collections.Generic;

public static class SpellPoop
{
    public const float ConeAngle = 120f;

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
        if (spell.scopeType == ScopeType.Cone)
        {
            int dmg = RandomizeDamage(spell); // один бросок на всех, как в DnD
            foreach (var e in FindEnemiesInCone(caster.transform.position, target.direction, spell.range, ConeAngle))
                e.TakeDamage(dmg);
        }
        else if (target.enemy != null)
            target.enemy.TakeDamage(RandomizeDamage(spell));
    }
    static private void Heal(SpellData spell, EntityController caster, TargetInfo target)
    {
        caster.Heal(RandomizeDamage(spell));
    }
    // static private void Stun(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }
    // static private void Dispel(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }

    public static List<EntityController> FindEnemiesInCone(Vector3 origin, Vector3 direction, float range, float coneAngle)
    {
        List<EntityController> result = new List<EntityController>();

        direction.y = 0f;
        Collider[] hits = Physics.OverlapSphere(origin, range, LayerMask.GetMask("Entity"));

        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Enemy")) continue;

            EntityController enemy = hit.GetComponentInParent<EntityController>();
            if (enemy == null || result.Contains(enemy)) continue;

            Vector3 toEnemy = enemy.transform.position - origin;
            toEnemy.y = 0f;

            if (Vector3.Angle(direction, toEnemy) <= coneAngle / 2f)
                result.Add(enemy);
        }
        return result;
    }

    static private int RandomizeDamage(SpellData spell)
    {
        int damage;
        damage = Mathf.RoundToInt(Random.Range(spell.min_value, spell.max_value));
        return damage;
    }
}
