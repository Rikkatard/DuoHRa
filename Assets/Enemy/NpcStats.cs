using UnityEngine;

public class NpcStats : Stats
{
    [Header("Typ nepřítele")]
    [SerializeField] private EnemyData enemyData; // Sem v Inspectoru přetáhneš konkrétní typ (Goblin, Tank...)

    public bool CanBePulled => enemyData != null ? enemyData.canBePulled : true;

    protected override void Awake()
    {
        // Pokud máme přiřazený typ nepřítele, přepíšeme základní hodnoty ze Stats
        if (enemyData != null)
        {
            // Názvy proměnných uprav podle toho, jak se jmenují ve tvé třídě Stats.cs
            maxHealth = enemyData.maxHealth;
            damage = enemyData.damage;
            moveSpeed = enemyData.moveSpeed;
        }

        base.Awake(); // Zavolá Awake v Stats (který pravděpodobně nastaví currentHealth = maxHealth)
    }

    protected override void Die()
    {
        base.Die();
        float delay = enemyData != null ? enemyData.destroyDelay : 0.5f;
        Destroy(gameObject, delay);
    }
}