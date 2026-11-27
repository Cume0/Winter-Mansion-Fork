
using System.Collections.Generic;
using UnityEngine;

public class StatusHolder : MonoBehaviour
{
    [SerializeField] private List<ActiveEffect> activeEffects = new();

    private EntityController entity;

    private void Awake()
    {
        entity = GetComponent<EntityController>();
    }

    // Наложение эффекта
    public void Apply(StatusEffectData data, EntityController source)
    {
        if (data == null) return;

        // Проверяем, есть ли уже такой эффект
        ActiveEffect existingEffect = activeEffects.Find(
            effect => effect.data == data
        );

        if (existingEffect != null)
        {
            existingEffect.AddRounds();
            return;
        }

        // Создаём новый эффект
        ActiveEffect newEffect = new ActiveEffect(data, entity, source);

        activeEffects.Add(newEffect);

        data.OnApply(newEffect);
    }

    // Снятие конкретного эффекта
    public void Remove(ActiveEffect effect)
    {
        if (effect == null) return;

        if (activeEffects.Remove(effect))
        {
            effect.data.OnRemove(effect);
        }
    }

    // Снятие эффекта, если его можно развеять
    public void RemoveDispellable(ActiveEffect effect)
    {
        if (effect == null) return;

        if (effect.CanBeRemoved())
        {
            Remove(effect);
        }
    }

    // Проверка наличия определённого статуса
    public bool Has(StatusFlags flag)
    {
        foreach (var effect in activeEffects)
        {
            if ((effect.data.flags & flag) != 0)
            {
                return true;
            }
        }

        return false;
    }

    // Начало хода
    public void TickTurnStart()
    {
        ActiveEffect[] effects = activeEffects.ToArray();

        foreach (var effect in effects)
        {
            if (activeEffects.Contains(effect))
                effect.data.OnTurnStart(effect);
        }
    }

    // Конец хода
    public void TickTurnEnd()
    {
        ActiveEffect[] effects = activeEffects.ToArray();

        foreach (var effect in effects)
        {
            if (!activeEffects.Contains(effect))
                continue;

            effect.data.OnTurnEnd(effect);

            if (!activeEffects.Contains(effect))
                continue;

            effect.DropRounds();

            if (effect.roundsLeft <= 0)
                Remove(effect);
        }
    }
}