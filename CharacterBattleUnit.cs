using UnityEngine;

public class CharacterBattleUnit : BattleUnitBase
{
    public GameCharacter Data { get; private set; }

    public override IBattleStats Stats => Data;

    public void Setup(GameCharacter characterData)
    {
        Data = characterData;
        IsPlayerUnit = true;

        SetTurnCircleVisible(false);

        if (Data != null)
            gameObject.name = Data.characterName;
    }
}