using UnityEngine;

public class BattleMeleeAttackPoints : MonoBehaviour
{
    [Header("Attack Points")]
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;

    public bool TryGetPoints(out Vector3 left, out Vector3 right)
    {
        left = Vector3.zero;
        right = Vector3.zero;

        if (leftPoint == null && rightPoint == null)
            return false;

        if (leftPoint != null && rightPoint != null)
        {
            left = leftPoint.position;
            right = rightPoint.position;
            return true;
        }

        if (leftPoint != null)
        {
            left = leftPoint.position;
            right = leftPoint.position;
            return true;
        }

        left = rightPoint.position;
        right = rightPoint.position;
        return true;
    }

    public Vector3 GetMainPoint()
    {
        if (leftPoint != null)
            return leftPoint.position;

        if (rightPoint != null)
            return rightPoint.position;

        return transform.position;
    }

    private void OnDrawGizmosSelected()
    {
        if (leftPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(leftPoint.position, 0.08f);
            Gizmos.DrawLine(transform.position, leftPoint.position);
        }

        if (rightPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(rightPoint.position, 0.08f);
            Gizmos.DrawLine(transform.position, rightPoint.position);
        }

        if (leftPoint == null && rightPoint == null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(transform.position, 0.08f);
        }
    }
}