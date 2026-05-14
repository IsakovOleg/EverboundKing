using UnityEngine;

public class TavernManager : RecruitmentManagerBase
{
    protected override CharacterClass[] AvailableClasses =>
        new CharacterClass[]
        {
            CharacterClass.Warrior,
            CharacterClass.Archer
        };

    protected override int GetSpawnCountForClass(CharacterClass characterClass)
    {
        switch (characterClass)
        {
            case CharacterClass.Warrior:
                return 2;

            case CharacterClass.Archer:
                return 2;
        }

        return 0;
    }
}