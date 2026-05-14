using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameCharacter : IBattleStats
{
    public string id;
    public string characterName;
    public CharacterClass characterClass;
    public CharacterGender gender;

    public GeneratedCharacterBuild build;
    public ArmorCostume_SO equippedArmor;
    public Weapon_SO equippedWeapon;

    [Header("Progress")]
    public int level;

    [Header("Rarity")]
    public CharacterRarity rarity;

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
    public string DisplayName => characterName;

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
            int dexterityBonus = dexterity / 4;
            return Mathf.Max(1, baseMovement + dexterityBonus + movementBonus);
        }
    }

    public GameCharacter(
        string characterName,
        CharacterClass characterClass,
        CharacterGender gender,
        GeneratedCharacterBuild build,
        ArmorCostume_SO equippedArmor,
        Weapon_SO equippedWeapon = null)
    {
        id = Guid.NewGuid().ToString();

        this.characterName = characterName;
        this.characterClass = characterClass;
        this.gender = gender;
        this.build = build;
        this.equippedArmor = equippedArmor;
        this.equippedWeapon = equippedWeapon;

        level = 1;
        rarity = CharacterRarity.Common;

        SetDefaultStatsByClass(characterClass);

        currentHp = maxHp;
    }

    private void SetDefaultStatsByClass(CharacterClass characterClass)
    {
        switch (characterClass)
        {
            case CharacterClass.Warrior:
                maxHp = 18;
                strength = 8;
                dexterity = 4;
                intelligence = 2;
                armor = 8;
                baseMovement = 3;
                movementBonus = 0;
                break;

            case CharacterClass.Archer:
                maxHp = 13;
                strength = 4;
                dexterity = 8;
                intelligence = 3;
                armor = 3;
                baseMovement = 3;
                movementBonus = 0;
                break;

            case CharacterClass.Mage:
                maxHp = 10;
                strength = 2;
                dexterity = 4;
                intelligence = 8;
                armor = 2;
                baseMovement = 3;
                movementBonus = 0;
                break;

            case CharacterClass.Priest:
                maxHp = 12;
                strength = 3;
                dexterity = 4;
                intelligence = 7;
                armor = 4;
                baseMovement = 3;
                movementBonus = 0;
                break;

            default:
                maxHp = 10;
                strength = 5;
                dexterity = 5;
                intelligence = 5;
                armor = 2;
                baseMovement = 3;
                movementBonus = 0;
                break;
        }
    }

    public int GetInitiative()
    {
        int rarityBonus = GetRarityBonus();
        int armorPenalty = GetArmorPenalty();

        int initiative =
            dexterity * 2 +
            intelligence / 2 +
            level +
            rarityBonus -
            armorPenalty;

        return Mathf.Max(1, initiative);
    }

    public int GetArmorPenalty()
    {
        return Mathf.Max(0, armor - strength) / 2;
    }

    public int GetRarityBonus()
    {
        switch (rarity)
        {
            case CharacterRarity.Common:
                return 0;

            case CharacterRarity.Uncommon:
                return 1;

            case CharacterRarity.Rare:
                return 2;

            case CharacterRarity.Epic:
                return 3;

            case CharacterRarity.Legendary:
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

public enum CharacterGender
{
    Male,
    Female
}

public enum CharacterRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}