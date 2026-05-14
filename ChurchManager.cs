using UnityEngine;

public class ChurchManager : RecruitmentManagerBase
{
    protected override CharacterClass[] AvailableClasses =>
        new CharacterClass[]
        {
            CharacterClass.Priest
        };

    protected override int GetSpawnCountForClass(CharacterClass characterClass)
    {
        if (characterClass == CharacterClass.Priest)
            return 4;

        return 0;
    }
}