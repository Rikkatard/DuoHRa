using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DodgeAbility : Ability
{
    [SerializeField] private float dodgeDuration = 0.18f;   // jak dlouho úhyb trvá (s)


    private Rigidbody2D rb;
    private float defaultGravityScale;

    private float direction = 1f;
    private float startTime;
    private float readyTime;
    private bool airDodgeAvailable = true;

    public bool IsFinished => Time.time - startTime >= dodgeDuration;

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        defaultGravityScale = rb.gravityScale;
    }

    public void RefreshAirDodge() => airDodgeAvailable = true;

    public bool CanStart(bool grounded)
    {
        return Time.time >= readyTime && (grounded || airDodgeAvailable);
    }

    public void Begin(float dir, bool grounded)
    {
        if (!grounded) airDodgeAvailable = false;

        direction = dir;
        startTime = Time.time;

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(direction * stats.DashSpeed, 0f);
    }

    public void Tick()
    {
        rb.linearVelocity = new Vector2(direction * stats.DashSpeed, 0f);
    }

    public void End()
    {
        rb.gravityScale = defaultGravityScale;
        readyTime = Time.time + stats.DodgeCooldown;
    }
}