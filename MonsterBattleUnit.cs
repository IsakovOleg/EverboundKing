using UnityEngine;

public class MonsterBattleUnit : BattleUnitBase
{
    public GameMonster Data { get; private set; }

    public override IBattleStats Stats => Data;

    public void Setup(GameMonster monsterData)
    {
        Data = monsterData;
        IsPlayerUnit = false;

        SetTurnCircleVisible(false);

        if (Data != null)
            gameObject.name = Data.monsterName;
    }
}