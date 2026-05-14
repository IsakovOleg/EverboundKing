using UnityEngine;

public class MageTowerManager : RecruitmentManagerBase
{
    protected override CharacterClass[] AvailableClasses =>
        new CharacterClass[]
        {
            CharacterClass.Mage
        };

    protected override int GetSpawnCountForClass(CharacterClass characterClass)
    {
        if (characterClass == CharacterClass.Mage)
            return 4;

        return 0;
    }
}