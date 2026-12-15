using System;
using Unity.VisualScripting;
using UnityEngine;

public interface IDamageable
{
    void TakeDamage(float amount, Vector2 attackorigin);
}

// Společný základ všech statistik: health, damage, defense, rychlosti.
// Je abstraktní, takže na objekt musíš dát PlayerStats nebo NpcStats.
public abstract class Stats : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] protected float maxHealth = 100f;
    [SerializeField] protected float defense = 0f;

    [Header("Combat")]
    [SerializeField] protected float damage = 10f;
    [SerializeField] protected float attackRange = 0f;   // bonus k dosahu útoků

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float dashSpeed = 16f;
    [SerializeField] protected float swingForce = 25f;
    [SerializeField] protected float swingRange = 15f;
    [SerializeField] protected float maxSwingSpeed = 10f;
    [SerializeField] protected float dodgeCooldown = 1f;
    

    public float MaxHealth => maxHealth;
    public float Defense => defense;
    public Vector2 attackorigin;
    public float Damage => damage;
    public float AttackRange => attackRange;
    public float MoveSpeed => moveSpeed;
    public float DashSpeed => dashSpeed;
    public float SwingForce => swingForce;
    public float SwingRange => swingRange;
    public float MaxSwingSpeed => maxSwingSpeed;
    public float DodgeCooldown => dodgeCooldown;
    public float RangedDamage => damage * 0.8f; // Příklad: Ranged damage je 80% z Damage

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    public event Action<float, float> HealthChanged;   // (aktuální, maximální)
    public event Action Died;

    protected virtual void Awake()
    {
        ApplyBonuses();
        CurrentHealth = maxHealth;
    }

    // Potomci sem dají vlastní úpravy statů (hráč: traity).
    protected virtual void ApplyBonuses() { }

    public virtual void TakeDamage(float amount, Vector2 attackorigin)
    {
        if (IsDead) return;

        float finalDamage = Mathf.Max(1f, amount - defense);
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (IsDead) Die();
    }

    public void Heal(float amount)
    {
        if (IsDead) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    protected virtual void Die()
    {
        Died?.Invoke();
    }
}