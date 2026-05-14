using System;

public enum StatusEffectType
{
    Stun,
    Poison,
    Burn,
    Freeze,
    Silence,
    Fear
}

public enum ImmunityType
{
    Stun,
    Poison,
    Burn,
    Freeze,
    Silence,
    Fear
}

[Serializable]
public class StatusEffect
{
    public StatusEffectType type;
    public int turnsLeft;

    public StatusEffect(StatusEffectType type, int turnsLeft)
    {
        this.type = type;
        this.turnsLeft = turnsLeft;
    }
}