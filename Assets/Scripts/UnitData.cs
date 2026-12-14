using System;
using UnityEngine;

// Static data that describes a unit: its label, combat numbers and tint.
// Kept separate from Unit so designers can rebalance the whole roster in one place.

public enum Team
{
    Player,
    Enemy
}

public enum UnitArchetype
{
    Vanguard,
    Ranger,
    Raider,
    Brute,
    Skirmisher
}

// One spawn entry inside the level asset. Serialized, so it is editable per level.
[Serializable]
public struct UnitSpawn
{
    public UnitArchetype archetype;
    public Vector2Int position;

    public UnitSpawn(UnitArchetype archetype, Vector2Int position)
    {
        this.archetype = archetype;
        this.position = position;
    }
}

public readonly struct UnitStats
{
    public readonly string Label;
    public readonly int Health;
    public readonly int Damage;
    public readonly int MoveRange;
    public readonly int AttackRange;
    public readonly Color Tint;

    internal UnitStats(string label, int health, int damage, int moveRange, int attackRange, Color tint)
    {
        Label = label;
        Health = health;
        Damage = damage;
        MoveRange = moveRange;
        AttackRange = attackRange;
        Tint = tint;
    }

    // The whole roster lives here. Melee units use range 1, the ranged pair use 2.
    public static UnitStats For(UnitArchetype archetype)
    {
        switch (archetype)
        {
            case UnitArchetype.Vanguard:
                return new UnitStats("VANGUARD", 12, 3, 3, 1, new Color(0.55f, 0.72f, 1f));
            case UnitArchetype.Ranger:
                return new UnitStats("RANGER", 7, 2, 4, 2, new Color(0.45f, 0.95f, 0.80f));
            case UnitArchetype.Raider:
                return new UnitStats("RAIDER", 5, 2, 4, 1, new Color(1f, 0.45f, 0.40f));
            case UnitArchetype.Brute:
                return new UnitStats("BRUTE", 8, 3, 2, 1, new Color(0.85f, 0.25f, 0.25f));
            case UnitArchetype.Skirmisher:
                return new UnitStats("SKIRMISHER", 4, 1, 4, 2, new Color(1f, 0.70f, 0.35f));
            default:
                return new UnitStats("UNIT", 5, 1, 3, 1, Color.white);
        }
    }
}
