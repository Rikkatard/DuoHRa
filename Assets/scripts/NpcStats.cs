using UnityEngine;

public class NpcStats : Stats
{
    [SerializeField] private float destroyDelay = 0.5f;

    protected override void Die()
    {
        base.Die();
        Destroy(gameObject, destroyDelay);
    }
    public override void TakeDamage(float amount)
    {
        base.TakeDamage(amount);
        Debug.Log($"{name}: zbývá {CurrentHealth}/{MaxHealth} HP");
    }
}