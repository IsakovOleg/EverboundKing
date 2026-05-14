public interface IBattleStats
{
    string Id { get; }
    string DisplayName { get; }

    int Level { get; }

    int MaxHp { get; }
    int CurrentHp { get; }

    int Strength { get; }
    int Dexterity { get; }
    int Intelligence { get; }
    int Armor { get; }
    int Movement { get; }

    int GetInitiative();

    bool IsStunned();
    void TickStatusesAfterTurn();
}