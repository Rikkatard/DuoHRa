using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class RoomGate : MonoBehaviour
{
    [Header("Tahle brána")]
    [SerializeField] private string id;                 
    [SerializeField] private Transform spawnPoint;      

    
    [SerializeField] private string targetScene;
    [SerializeField] private string targetGateId;

    public string Id => id;
    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        GameManager.Instance.GoTo(targetScene, targetGateId);
    }
}
