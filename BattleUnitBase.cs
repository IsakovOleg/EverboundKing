using UnityEngine;

public abstract class BattleUnitBase : MonoBehaviour
{
    public abstract IBattleStats Stats { get; }

    public bool IsPlayerUnit { get; protected set; }

    [SerializeField] private BattleTurnCircle turnCircle;

    [Header("Turn Movement")]
    [SerializeField] private float remainingMoveDistance;

    private BattleTurnCircle cachedTurnCircle;

    public float RemainingMoveDistance => remainingMoveDistance;

    public virtual bool IsDead()
    {
        if (Stats == null)
            return true;

        return Stats.CurrentHp <= 0;
    }

    public int GetInitiative()
    {
        if (Stats == null)
            return 1;

        return Stats.GetInitiative();
    }

    public string GetDisplayName()
    {
        if (Stats == null)
            return gameObject.name;

        return Stats.DisplayName;
    }

    public string GetHpText()
    {
        if (Stats == null)
            return "HP: -";

        return "HP: " + Stats.CurrentHp + " / " + Stats.MaxHp;
    }

    public void SetRemainingMoveDistance(float value)
    {
        remainingMoveDistance = Mathf.Max(0f, value);
    }

    public void SpendMoveDistance(float value)
    {
        if (value <= 0f)
            return;

        remainingMoveDistance -= value;

        if (remainingMoveDistance < 0.05f)
            remainingMoveDistance = 0f;
    }

    public bool HasMoveDistanceLeft(float epsilon = 0.05f)
    {
        return remainingMoveDistance > epsilon;
    }

    public void ClearRemainingMoveDistance()
    {
        remainingMoveDistance = 0f;
    }

    public bool NeedsHealing()
    {
        if (Stats == null)
            return false;

        if (IsDead())
            return false;

        return Stats.CurrentHp < Stats.MaxHp;
    }

    public virtual void Heal(int healAmount)
    {
        healAmount = Mathf.Max(0, healAmount);

        if (healAmount <= 0)
            return;

        if (IsDead())
            return;

        if (this is CharacterBattleUnit characterUnit && characterUnit.Data != null)
        {
            int beforeHp = characterUnit.Data.currentHp;

            characterUnit.Data.currentHp += healAmount;

            if (characterUnit.Data.currentHp > characterUnit.Data.maxHp)
                characterUnit.Data.currentHp = characterUnit.Data.maxHp;

            int realHeal = characterUnit.Data.currentHp - beforeHp;

            if (BattleFloatingNumberSpawner.Instance != null)
                BattleFloatingNumberSpawner.Instance.ShowHeal(this, realHeal);

            return;
        }

        if (this is MonsterBattleUnit monsterUnit && monsterUnit.Data != null)
        {
            int beforeHp = monsterUnit.Data.currentHp;

            monsterUnit.Data.currentHp += healAmount;

            if (monsterUnit.Data.currentHp > monsterUnit.Data.maxHp)
                monsterUnit.Data.currentHp = monsterUnit.Data.maxHp;

            int realHeal = monsterUnit.Data.currentHp - beforeHp;

            if (BattleFloatingNumberSpawner.Instance != null)
                BattleFloatingNumberSpawner.Instance.ShowHeal(this, realHeal);
        }
    }

    public virtual void TakeDamage(int damage)
    {
        damage = Mathf.Max(0, damage);

        if (damage <= 0)
            return;

        if (this is CharacterBattleUnit characterUnit && characterUnit.Data != null)
        {
            int beforeHp = characterUnit.Data.currentHp;

            characterUnit.Data.currentHp -= damage;

            if (characterUnit.Data.currentHp < 0)
                characterUnit.Data.currentHp = 0;

            int realDamage = beforeHp - characterUnit.Data.currentHp;

            if (BattleFloatingNumberSpawner.Instance != null)
                BattleFloatingNumberSpawner.Instance.ShowDamage(this, realDamage);

            return;
        }

        if (this is MonsterBattleUnit monsterUnit && monsterUnit.Data != null)
        {
            int beforeHp = monsterUnit.Data.currentHp;

            monsterUnit.Data.currentHp -= damage;

            if (monsterUnit.Data.currentHp < 0)
                monsterUnit.Data.currentHp = 0;

            int realDamage = beforeHp - monsterUnit.Data.currentHp;

            if (BattleFloatingNumberSpawner.Instance != null)
                BattleFloatingNumberSpawner.Instance.ShowDamage(this, realDamage);
        }
    }

    public bool IsStunned()
    {
        return Stats != null && Stats.IsStunned();
    }

    public void TickStatusesAfterTurn()
    {
        Stats?.TickStatusesAfterTurn();
    }

    public void SetTurnCircleVisible(bool visible)
    {
        BattleTurnCircle circle = GetTurnCircle();

        if (circle == null)
            return;

        if (visible)
            circle.Show();
        else
            circle.Hide();
    }

    public void SetTurnCircleVisible(bool visible, Color color)
    {
        BattleTurnCircle circle = GetTurnCircle();

        if (circle == null)
            return;

        if (visible)
            circle.Show(color);
        else
            circle.Hide();
    }

    public void SetTurnCircleColor(Color color)
    {
        BattleTurnCircle circle = GetTurnCircle();

        if (circle == null)
            return;

        circle.SetColor(color);
    }

    public void ResetTurnCircleColor()
    {
        BattleTurnCircle circle = GetTurnCircle();

        if (circle == null)
            return;

        circle.ResetColor();
    }

    private BattleTurnCircle GetTurnCircle()
    {
        if (cachedTurnCircle == null)
        {
            if (turnCircle != null)
                cachedTurnCircle = turnCircle;
            else
                cachedTurnCircle = GetComponentInChildren<BattleTurnCircle>(true);
        }

        return cachedTurnCircle;
    }
}