using UnityEngine;

public class UnitNavMeshBlocker : MonoBehaviour
{
    [SerializeField] private Collider2D blockerCollider;

    private void Awake()
    {
        if (blockerCollider == null)
            blockerCollider = GetComponent<Collider2D>();
    }

    public void SetBlocked(bool blocked)
    {
        if (blockerCollider != null)
            blockerCollider.enabled = blocked;
    }
}