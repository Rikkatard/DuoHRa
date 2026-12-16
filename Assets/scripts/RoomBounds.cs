using UnityEngine;

public class RoomBounds : MonoBehaviour
{
    [SerializeField] private Collider2D shape;   // PolygonCollider2D nebo BoxCollider2D přes celou místnost
    public Collider2D Shape => shape;
}