using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public enum MeleeAttackType { Fast, Medium, Slow }

// Tři útoky se liší jen čísly, proto jsou to data, ne tři potomci.
[Serializable]
public class MeleeAttackData
{
    [Tooltip("Násobek damage ze Stats")]
    public float damageMultiplier = 1f;

    [Header("Časování (s)")]
    [Tooltip("Příprava před úderem, hitbox ještě nebije")]
    public float windup = 0.1f;
    [Tooltip("Jak dlouho hitbox bije")]
    public float activeTime = 0.1f;
    [Tooltip("Dojezd po úderu, hráč se nemůže hýbat ani útočit")]
    public float recovery = 0.1f;
    [Tooltip("Pauza po dojezdu před dalším útokem")]
    public float cooldown = 0.1f;

    [Header("Hitbox")]
    public Vector2 hitboxSize = new Vector2(1f, 1f);
    [Tooltip("Posun středu hitboxu směrem, kam hráč míří (x se zrcadlí)")]
    public Vector2 hitboxOffset = new Vector2(0.8f, 0f);

    [Header("Zásah")]
    public float knockback = 3f;
}

public class MeleeAttack : BaseAttack
{
    [SerializeField]
    private MeleeAttackData fast = new MeleeAttackData
    {
        damageMultiplier = 0.6f,
        windup = 0.05f,
        activeTime = 0.1f,
        recovery = 0.1f,
        cooldown = 0.05f,
        hitboxSize = new Vector2(1.0f, 0.8f),
        hitboxOffset = new Vector2(0.7f, 0f),
        knockback = 2f
    };

    [SerializeField]
    private MeleeAttackData medium = new MeleeAttackData
    {
        damageMultiplier = 1f,
        windup = 0.12f,
        activeTime = 0.12f,
        recovery = 0.2f,
        cooldown = 0.1f,
        hitboxSize = new Vector2(1.4f, 1.0f),
        hitboxOffset = new Vector2(0.9f, 0f),
        knockback = 4f
    };

    [SerializeField]
    private MeleeAttackData slow = new MeleeAttackData
    {
        damageMultiplier = 2f,
        windup = 0.35f,
        activeTime = 0.15f,
        recovery = 0.4f,
        cooldown = 0.2f,
        hitboxSize = new Vector2(1.8f, 1.2f),
        hitboxOffset = new Vector2(1.1f, 0f),
        knockback = 8f
    };

    private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
    private Coroutine routine;
    private float facing = 1f;

    public MeleeAttackType CurrentType { get; private set; }

    // Pro animace (bod 2.2 plánu): PlayerVisuals se sem přihlásí a spustí správnou animaci.
    public event Action<MeleeAttackType> AttackStarted;

    // facingDirection: +1 doprava, -1 doleva
    public bool TryAttack(MeleeAttackType type, float facingDirection)
    {
        if (!CanAttack) return false; Debug.Log("2) Útok spuštěn: " + type);

        facing = facingDirection >= 0f ? 1f : -1f;
        CurrentType = type;
        IsAttacking = true;
        AttackStarted?.Invoke(type);

        routine = StartCoroutine(AttackRoutine(GetData(type)));
        return true;
    }

    // Přeruší útok (např. úhyb nebo chycení lana).
    public void Cancel()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        IsAttacking = false;
    }

    private MeleeAttackData GetData(MeleeAttackType type)
    {
        switch (type)
        {
            case MeleeAttackType.Fast: return fast;
            case MeleeAttackType.Medium: return medium;
            default: return slow;
        }
    }

    private IEnumerator AttackRoutine(MeleeAttackData data)
    {
        // 1) příprava
        yield return new WaitForSeconds(data.windup);

        // 2) hitbox aktivní: každý fyzikální krok kontrolujeme zásahy, každý cíl max jednou
        alreadyHit.Clear();
        float end = Time.time + data.activeTime;
        do
        {
            Strike(data);
            yield return new WaitForFixedUpdate();
        }
        while (Time.time < end);

        // 3) dojezd
        yield return new WaitForSeconds(data.recovery);

        IsAttacking = false;
        routine = null;
        SetCooldown(data.cooldown);
    }

    private void Strike(MeleeAttackData data)
    {
        GetHitbox(data, facing, out Vector2 center, out Vector2 size);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, targetLayers); //Debug.Log("3) Hitbox s maskou našel: " + hits.Length);
        foreach (var c in Physics2D.OverlapBoxAll(center, size, 0f))
          //  Debug.Log($"   v hitboxu je: {c.name}, vrstva: {LayerMask.LayerToName(c.gameObject.layer)}");

        foreach (Collider2D hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;   // nebít sám sebe

            IDamageable target = GetDamageable(hit);
           // Debug.Log("Zásah: " + hit.name + ", má NpcStats: " + (target != null));
            if (target == null || !alreadyHit.Add(target)) continue;

            DealDamage(target, data.damageMultiplier);

            Rigidbody2D targetRb = hit.attachedRigidbody;
            if (targetRb != null && data.knockback > 0f)
            {
                Vector2 push = new Vector2(facing, 0.3f).normalized * data.knockback;
                targetRb.AddForce(push, ForceMode2D.Impulse);
            }
        }
    }

    // Bonus dosahu ze Stats prodlouží hitbox dopředu (zadní hrana zůstane).
    private void GetHitbox(MeleeAttackData data, float dir, out Vector2 center, out Vector2 size)
    {
        float bonus = stats != null ? stats.AttackRange : 0f;
        size = new Vector2(data.hitboxSize.x + bonus, data.hitboxSize.y);
        center = (Vector2)transform.position +
                 new Vector2((data.hitboxOffset.x + bonus * 0.5f) * dir, data.hitboxOffset.y);
    }

    private void OnDrawGizmosSelected()
    {
        DrawHitbox(fast, Color.green);
        DrawHitbox(medium, Color.yellow);
        DrawHitbox(slow, Color.red);
    }

    private void DrawHitbox(MeleeAttackData data, Color color)
    {
        GetHitbox(data, 1f, out Vector2 center, out Vector2 size);
        Gizmos.color = color;
        Gizmos.DrawWireCube(center, size);
    }
}