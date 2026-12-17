using UnityEngine;


[CreateAssetMenu(fileName = "NewEnemyData", menuName = "Game/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Základní statistiky")]
    public string enemyName = "Enemy";
    public float maxHealth = 100f;
    public float damage = 10f;
    public float moveSpeed = 3f;

    [Header("Vlastnosti")]
    public bool canBePulled = true;
    public float destroyDelay = 0.5f;
}