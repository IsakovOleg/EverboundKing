using UnityEngine;

public enum BattleDamageKind
{
    Melee,
    Ranged,
    Magic
}

public static class BattleDamageCalculator
{
    private const int MinMeleeDamage = 1;
    private const int MinRangedDamage = 1;
    private const int MinMagicDamage = 1;
    private const int MinHealAmount = 1;

    public static int CalculateDamage(
        BattleUnitBase attacker,
        BattleUnitBase target,
        BattleDamageKind damageKind)
    {
        if (attacker == null || attacker.Stats == null)
            return 0;

        if (target == null || target.Stats == null)
            return 0;

        if (target.IsDead())
            return 0;

        switch (damageKind)
        {
            case BattleDamageKind.Melee:
                return CalculateMeleeDamage(attacker, target);

            case BattleDamageKind.Ranged:
                return CalculateRangedDamage(attacker, target);

            case BattleDamageKind.Magic:
                return CalculateMagicDamage(attacker, target);
        }

        return 0;
    }

    public static int CalculateMeleeDamage(
        BattleUnitBase attacker,
        BattleUnitBase target)
    {
        if (attacker == null || attacker.Stats == null)
            return 0;

        if (target == null || target.Stats == null)
            return 0;

        int strength = attacker.Stats.Strength;
        int levelBonus = GetLevelBonus(attacker);

        int baseDamage = strength + levelBonus;

        int armorReduction = GetMeleeArmorReduction(target);

        int finalDamage = baseDamage - armorReduction;

        return Mathf.Max(MinMeleeDamage, finalDamage);
    }

    public static int CalculateRangedDamage(
        BattleUnitBase attacker,
        BattleUnitBase target)
    {
        if (attacker == null || attacker.Stats == null)
            return 0;

        if (target == null || target.Stats == null)
            return 0;

        int dexterity = attacker.Stats.Dexterity;
        int levelBonus = GetLevelBonus(attacker);

        int baseDamage = dexterity + levelBonus;

        int armorReduction = GetRangedArmorReduction(target);

        int finalDamage = baseDamage - armorReduction;

        return Mathf.Max(MinRangedDamage, finalDamage);
    }

    public static int CalculateMagicDamage(
        BattleUnitBase attacker,
        BattleUnitBase target)
    {
        if (attacker == null || attacker.Stats == null)
            return 0;

        if (target == null || target.Stats == null)
            return 0;

        int intelligence = attacker.Stats.Intelligence;
        int levelBonus = GetLevelBonus(attacker);

        int baseDamage = intelligence + levelBonus;

        int magicResistance = GetMagicResistance(target);

        int finalDamage = baseDamage - magicResistance;

        return Mathf.Max(MinMagicDamage, finalDamage);
    }

    public static int CalculateHealAmount(BattleUnitBase healer)
    {
        if (healer == null || healer.Stats == null)
            return 0;

        int intelligence = healer.Stats.Intelligence;
        int levelBonus = GetLevelBonus(healer);

        int healAmount = intelligence + levelBonus;

        return Mathf.Max(MinHealAmount, healAmount);
    }

    private static int GetLevelBonus(BattleUnitBase unit)
    {
        if (unit == null || unit.Stats == null)
            return 0;

        return DivideRoundToInt(unit.Stats.Level, 2);
    }

    private static int GetMeleeArmorReduction(BattleUnitBase target)
    {
        if (target == null || target.Stats == null)
            return 0;

        return DivideRoundToInt(target.Stats.Armor, 2);
    }

    private static int GetRangedArmorReduction(BattleUnitBase target)
    {
        if (target == null || target.Stats == null)
            return 0;

        return DivideRoundToInt(target.Stats.Armor, 3);
    }

    private static int GetMagicResistance(BattleUnitBase target)
    {
        if (target == null || target.Stats == null)
            return 0;

        return DivideRoundToInt(target.Stats.Intelligence, 4);
    }

    private static int DivideRoundToInt(int value, int divider)
    {
        if (divider == 0)
            return 0;

        return Mathf.FloorToInt((value / (float)divider) + 0.5f);
    }
}