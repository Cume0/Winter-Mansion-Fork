using UnityEngine;
using System;

[Flags]
public enum StatusFlags
{
    None = 0,
    SkipTurn = 1 << 0,
    CannotMove = 1 << 1,
    CannotCast = 1 << 2
}

public abstract class StatusEffectData : ScriptableObject
{
    [Header("Effect Info")]
    public string effectName;
    public int durationRounds = 3;

    [Header("Properties")]
    public bool dispellable = true;
    public StatusFlags flags;

    public virtual void OnApply(ActiveEffect effect) { }

    public virtual void OnTurnStart(ActiveEffect effect) { }

    public virtual void OnTurnEnd(ActiveEffect effect) { }

    public virtual void OnRemove(ActiveEffect effect) { }
}
