using UnityEngine;

public class BattleMovementSettings : MonoBehaviour
{
    [Header("World Scale")]
    [SerializeField] private float worldUnitsPerMovementPoint = 0.6f;

    public float WorldUnitsPerMovementPoint => worldUnitsPerMovementPoint;

    public float GetMoveDistance(BattleUnitBase unit)
    {
        if (unit == null || unit.Stats == null)
            return 0f;

        return unit.Stats.Movement * worldUnitsPerMovementPoint;
    }

    public float GetMoveDistance(int movement)
    {
        return Mathf.Max(0, movement) * worldUnitsPerMovementPoint;
    }
}