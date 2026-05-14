public static class BattleBasicActionResolver
{
    public static BattleBasicActionType GetBasicActionType(BattleUnitBase unit)
    {
        if (unit == null)
            return BattleBasicActionType.MeleeAttack;

        if (unit is CharacterBattleUnit characterUnit && characterUnit.Data != null)
        {
            switch (characterUnit.Data.characterClass)
            {
                case CharacterClass.Warrior:
                    return BattleBasicActionType.MeleeAttack;

                case CharacterClass.Archer:
                    return BattleBasicActionType.ArcherAttack;

                case CharacterClass.Mage:
                    return BattleBasicActionType.MagicAttack;

                case CharacterClass.Priest:
                    return BattleBasicActionType.HealAlly;
            }
        }

        return BattleBasicActionType.MeleeAttack;
    }
}