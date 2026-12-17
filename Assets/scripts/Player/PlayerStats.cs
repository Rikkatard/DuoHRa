using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerStats : Stats
{
    private PlayerController controller;

    protected override void Awake()
    {
        controller = GetComponent<PlayerController>();
        base.Awake();   // zavolá ApplyBonuses() a nastaví health
    }

    // Traity z TraitRolleru se přičtou k základním hodnotám z Inspectoru.
    protected override void ApplyBonuses()
    {
        if (TraitRoller.ActiveTraits == null) return;

        foreach (var trait in TraitRoller.ActiveTraits)
        {
            maxHealth += trait.HealthBonus;
            defense += trait.DefenseBonus;
            damage += trait.DamageBonus;
            attackRange += trait.LongAttackBonus;
            moveSpeed += trait.SpeedBonus;
            dashSpeed += trait.DashDistanceBonus;
            swingForce += trait.SwingBonus;
        }
    }

    // Během úhybu hráč damage nedostane.
    public override void TakeDamage(float amount, Vector2 attackorigin)
    {
        if (controller.IsInvulnerable) return;
        base.TakeDamage(amount, attackorigin);
    }

    protected override void Die()
    {
        base.Die();
        Debug.Log("Hráč zemřel");   // sem třeba restart scény / game over
    }
}