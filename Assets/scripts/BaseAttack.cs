using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

// Základ všech útoků: cooldown a damage řeší tady, potomci řeší jen JAK útok vypadá.
public abstract class BaseAttack : Ability
{
    [SerializeField] protected LayerMask targetLayers;

    private float nextAttackTime;

    public bool IsAttacking { get; protected set; }
    public bool CanAttack => !IsAttacking && Time.time >= nextAttackTime;

    protected void SetCooldown(float seconds)
    {
        nextAttackTime = Time.time + seconds;
    }

    // Collider může být na potomkovi objektu, proto hledáme v rodičích.
    protected static IDamageable GetDamageable(Collider2D col)
    {
        return col.GetComponentInParent<IDamageable>();
    }

    protected void DealDamage(IDamageable target, float multiplier = 1f)
    {
        target.TakeDamage(stats.Damage * multiplier, transform.position);
    }
}