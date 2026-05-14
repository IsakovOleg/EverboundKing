using UnityEngine;

public class UnitPlacementCollider : MonoBehaviour
{
    public CapsuleCollider2D Capsule { get; private set; }

    private void Awake()
    {
        Capsule = GetComponent<CapsuleCollider2D>();
    }
}