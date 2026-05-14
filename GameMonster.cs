using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameMonster : IBattleStats
{
    public string id;
    public string monsterName;

    public MonsterRace race;
    public MonsterClass monsterClass;
    public MonsterRank rank;

    [Header("Progress")]
    public int level;

    [Header("HP")]
    public int maxHp;
    public int currentHp;

    [Header("Stats")]
    public int strength;
    public int dexterity;
    public int intelligence;

    [Header("Defense")]
    public int armor;

    [Header("Movement")]
    public int baseMovement = 3;
    public int movementBonus = 0;

    [Header("Battle Effects")]
    public List<StatusEffect> statusEffects = new();
    public List<ImmunityType> immunities = new();

    public string Id => id;
    public string DisplayName => monsterName;

    public int Level => level;

    public int MaxHp => maxHp;
    public int CurrentHp => currentHp;

    public int Strength => strength;
    public int Dexterity => dexterity;
    public int Intelligence => intelligence;
    public int Armor => armor;
    public int Movement
    {
        get
        {
            int dexBonus = dexterity / 4;
            return Mathf.Max(1, baseMovement + dexBonus + movementBonus);
        }
    }
    public GameMonster(
        MonsterRace race,
        MonsterClass monsterClass,
        int level = 1,
        MonsterRank rank = MonsterRank.Normal)
    {
        id = Guid.NewGuid().ToString();

        this.race = race;
        this.monsterClass = monsterClass;
        this.level = Mathf.Max(1, level);
        this.rank = rank;

        monsterName = GenerateMonsterName();

        SetDefaultStats();
        SetDefaultImmunities();

        currentHp = maxHp;
    }

    private string GenerateMonsterName()
    {
        switch (race)
        {
            case MonsterRace.Goblin:
                return "Гоблин " + GetClassName();

            case MonsterRace.Skeleton:
                return "Скелет " + GetClassName();
        }

        return "Монстр";
    }

    private string GetClassName()
    {
        switch (monsterClass)
        {
            case MonsterClass.Warrior:
                return "воин";

            case MonsterClass.Archer:
                return "лучник";

            case MonsterClass.Mage:
                return "маг";

            case MonsterClass.Shaman:
                return "шаман";

            case MonsterClass.Lancer:
                return "копейщик";
        }

        return "";
    }

    private void SetDefaultStats()
    {
        switch (race)
        {
            case MonsterRace.Goblin:
                SetGoblinStats();
                break;

            case MonsterRace.Skeleton:
                SetSkeletonStats();
                break;
        }

        ApplyRankBonus();
        ApplyLevelBonus();
    }

    private void SetGoblinStats()
    {
        switch (monsterClass)
        {
            case MonsterClass.Warrior:
                maxHp = 12;
                strength = 6;
                dexterity = 5;
                intelligence = 2;
                armor = 5;
                baseMovement = 10;
                movementBonus = 0;
                break;

            case MonsterClass.Shaman:
                maxHp = 9;
                strength = 2;
                dexterity = 5;
                intelligence = 7;
                armor = 2;
                baseMovement = 3;
                movementBonus = 0;
                break;

            case MonsterClass.Lancer:
                maxHp = 10;
                strength = 5;
                dexterity = 7;
                intelligence = 2;
                armor = 3;
                baseMovement = 9;
                movementBonus = 0;
                break;

            default:
                maxHp = 10;
                strength = 4;
                dexterity = 4;
                intelligence = 2;
                armor = 2;
                baseMovement = 4;
                movementBonus = 0;
                break;
        }
    }

    private void SetSkeletonStats()
    {
        switch (monsterClass)
        {
            case MonsterClass.Warrior:
                maxHp = 14;
                strength = 7;
                dexterity = 3;
                intelligence = 1;
                armor = 7;
                break;

            case MonsterClass.Archer:
                maxHp = 10;
                strength = 4;
                dexterity = 6;
                intelligence = 1;
                armor = 3;
                break;

            case MonsterClass.Mage:
                maxHp = 8;
                strength = 2;
                dexterity = 3;
                intelligence = 7;
                armor = 2;
                break;

            default:
                maxHp = 10;
                strength = 4;
                dexterity = 3;
                intelligence = 1;
                armor = 3;
                break;
        }
    }

    private void ApplyLevelBonus()
    {
        int bonus = level - 1;

        maxHp += bonus * 2;

        strength += bonus;
        dexterity += bonus;
        intelligence += bonus;
        armor += bonus / 2;
    }

    private void ApplyRankBonus()
    {
        switch (rank)
        {
            case MonsterRank.Minion:
                maxHp -= 2;
                break;

            case MonsterRank.Normal:
                break;

            case MonsterRank.Elite:
                maxHp += 8;
                strength += 2;
                dexterity += 1;
                intelligence += 1;
                armor += 2;
                break;

            case MonsterRank.Boss:
                maxHp += 20;
                strength += 4;
                dexterity += 2;
                intelligence += 2;
                armor += 4;
                break;
        }

        maxHp = Mathf.Max(1, maxHp);
    }

    private void SetDefaultImmunities()
    {
        immunities.Clear();

        if (race == MonsterRace.Skeleton)
        {
            immunities.Add(ImmunityType.Poison);
            immunities.Add(ImmunityType.Fear);
        }

        if (rank == MonsterRank.Boss)
        {
            immunities.Add(ImmunityType.Stun);
            immunities.Add(ImmunityType.Freeze);
        }
    }

    public int GetInitiative()
    {
        int rankBonus = GetRankInitiativeBonus();
        int armorPenalty = GetArmorPenalty();

        int initiative =
            dexterity * 2 +
            intelligence / 2 +
            level +
            rankBonus -
            armorPenalty;

        return Mathf.Max(1, initiative);
    }

    public int GetArmorPenalty()
    {
        return Mathf.Max(0, armor - strength) / 2;
    }

    public int GetRankInitiativeBonus()
    {
        switch (rank)
        {
            case MonsterRank.Minion:
                return -1;

            case MonsterRank.Normal:
                return 0;

            case MonsterRank.Elite:
                return 2;

            case MonsterRank.Boss:
                return 4;
        }

        return 0;
    }

    public bool IsStunned()
    {
        for (int i = 0; i < statusEffects.Count; i++)
        {
            if (statusEffects[i].type == StatusEffectType.Stun && statusEffects[i].turnsLeft > 0)
                return true;
        }

        return false;
    }

    public bool HasImmunity(ImmunityType immunity)
    {
        return immunities.Contains(immunity);
    }

    public void AddStatus(StatusEffectType type, int turns)
    {
        if (turns <= 0)
            return;

        if (IsImmuneToStatus(type))
            return;

        for (int i = 0; i < statusEffects.Count; i++)
        {
            if (statusEffects[i].type == type)
            {
                statusEffects[i].turnsLeft = Mathf.Max(statusEffects[i].turnsLeft, turns);
                return;
            }
        }

        statusEffects.Add(new StatusEffect(type, turns));
    }

    public bool IsImmuneToStatus(StatusEffectType type)
    {
        switch (type)
        {
            case StatusEffectType.Stun:
                return HasImmunity(ImmunityType.Stun);

            case StatusEffectType.Poison:
                return HasImmunity(ImmunityType.Poison);

            case StatusEffectType.Burn:
                return HasImmunity(ImmunityType.Burn);

            case StatusEffectType.Freeze:
                return HasImmunity(ImmunityType.Freeze);

            case StatusEffectType.Silence:
                return HasImmunity(ImmunityType.Silence);

            case StatusEffectType.Fear:
                return HasImmunity(ImmunityType.Fear);
        }

        return false;
    }

    public void TickStatusesAfterTurn()
    {
        for (int i = statusEffects.Count - 1; i >= 0; i--)
        {
            statusEffects[i].turnsLeft--;

            if (statusEffects[i].turnsLeft <= 0)
                statusEffects.RemoveAt(i);
        }
    }
}

public enum MonsterRace
{
    Goblin,
    Skeleton
}

public enum MonsterClass
{
    Warrior,
    Archer,
    Mage,
    Shaman,
    Lancer
}

public enum MonsterRank
{
    Minion,
    Normal,
    Elite,
    Boss
}