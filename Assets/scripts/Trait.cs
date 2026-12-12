using System.Collections.Generic;


public enum StatType
{
    MoveSpeed,
    DashSpeed,
    SwingForce,
    MaxHealth,
    Defense,
    Damage,
    AttackRange,
    SwingBonus,
    SpeedBonus
}

// Flat    = přičte číslo (Defense +4)
// Percent = procenta, 0.2 = +20 %
public enum ModifierMode { Flat, Percent }

public readonly struct StatModifier
{
    public StatType Type { get; }
    public float Value { get; }
    public ModifierMode Mode { get; }

    public StatModifier(StatType type, float value, ModifierMode mode = ModifierMode.Flat)
    {
        Type = type;
        Value = value;
        Mode = mode;
    }
}

// Čistá datová třída. Neví nic o hráči, abilitách ani UI.
public class Trait
{
    public string Name { get; }
    public IReadOnlyList<StatModifier> Modifiers { get; }

    public Trait(string name, params StatModifier[] modifiers)
    {
        Name = name;
        Modifiers = modifiers;
    }
}