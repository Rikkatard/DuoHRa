using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SwingAbility), typeof(DodgeAbility), typeof(PlayerVisuals))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    private enum PlayerState
    {
        Normal, Swinging, AirMomentum, Dodging, Attacking, Blocking
    }

    [Header("Movement")]
    [SerializeField] private float jumpForce = 4.7f;
    [SerializeField] private float FallMultiplier = 4f;
    [SerializeField] private float riseMultiplier = 1.5f;     // gravitace navíc při stoupání
    [SerializeField] private float LowJumpMultiplier = 5f;

    [Header("Ground")]
    [SerializeField] private Collider2D bodyCollider;          // ideálně CapsuleCollider2D
    [SerializeField] private LayerMask GroundLayer;
    [SerializeField] private float groundCheckDistance = 0.08f; // když jsme ve vzduchu
    [SerializeField] private float groundSnapDistance = 0.5f;   // když už jsme na zemi
    [SerializeField, Range(0f, 89f)] private float maxSlopeAngle = 75f;
    [SerializeField] private float skinWidth = 0.02f;
    [SerializeField] private float jumpIgnoreGroundTime = 0.12f;
    [SerializeField] private float fallAnimationDelay = 0.12f;

    [Header("After swing")]
    [SerializeField] private float momentumTime = 1.5f;
    [SerializeField] private float airControl = 25f;
    [SerializeField] private float airDrag = 6f;

    [Header("Dodge")]
    [SerializeField] private bool allowDodgeWhileSwinging = true;
    [SerializeField] private float attackDrag = 40f;

    [Header("Block")]
    [SerializeField] private GameObject blockedLabel;
    [SerializeField] protected float blockMoveMultiplier = 0.5f;

    private PlayerInputs playerInputs;
    private Rigidbody2D rb;
    private SwingAbility swing;
    private DodgeAbility dodge;
    private PlayerVisuals visuals;
    private MeleeAttack melee;
    private RangedAttack ranged;
    private Stats stats;

    private bool isGrounded;
    private bool isJumping;
    private int groundedcycle;
    private float ignoreGroundUntil;
    private float lastGroundedTime;

    private RaycastHit2D groundHit;
    private readonly RaycastHit2D[] castResults = new RaycastHit2D[8];

    private Vector2 speedx;
    private Vector2 movement;

    private float facing = 1f;
    private float dodgeDirection = 1f;

    private PlayerState state = PlayerState.Normal;
    private float stateEnterTime;

    public bool IsBlocking => state == PlayerState.Blocking;
    public float TimeInBlock => IsBlocking ? Time.time - stateEnterTime : 0f;
    public float Facing => facing;
    public bool IsInvulnerable => state == PlayerState.Dodging;

    // ---------- SETUP ----------

    private void Awake()
    {
        playerInputs = new PlayerInputs();

        stats = GetComponent<Stats>();
        rb = GetComponent<Rigidbody2D>();
        swing = GetComponent<SwingAbility>();
        dodge = GetComponent<DodgeAbility>();
        visuals = GetComponent<PlayerVisuals>();
        melee = GetComponent<MeleeAttack>();
        ranged = GetComponent<RangedAttack>();

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        playerInputs.Attack.AttackFast.started += _ => OnAttack(MeleeAttackType.Fast);
        playerInputs.Attack.AttackMedium.started += _ => OnAttack(MeleeAttackType.Medium);
        playerInputs.Attack.AttackSlow.started += _ => OnAttack(MeleeAttackType.Slow);
        playerInputs.Attack.Chain.started += _ => OnAttack(RangedAttackType.Chain);

        playerInputs.Movement.Jump.performed += OnJump;
        playerInputs.Movement.Swing.started += OnSwingStarted;
        playerInputs.Movement.Swing.canceled += OnSwingCanceled;
        playerInputs.Movement.Dodge.started += OnDodge;

        playerInputs.Attack.Block.started += OnBlockStarted;
        playerInputs.Attack.Block.canceled += OnBlockCanceled;

        if (blockedLabel != null)
            blockedLabel.SetActive(false);
    }

    private void OnEnable() => playerInputs.Enable();
    private void OnDisable() => playerInputs.Disable();

    // ---------- STATE MACHINE ----------

    private void SetState(PlayerState newState)
    {
        if (state == newState) return;

        ExitState(state);

        state = newState;
        stateEnterTime = Time.time;

        EnterState(newState);
    }

    private void EnterState(PlayerState s)
    {
        if (s == PlayerState.Dodging)
        {
            dodge.Begin(dodgeDirection, isGrounded);
            visuals.SetDodgeTint(true);
        }
        else if (s == PlayerState.Swinging)
        {
            LeaveGround(0.2f);
        }
        else if (s == PlayerState.Blocking)
        {
            visuals.SetBlocking(true);

            if (blockedLabel != null)
                blockedLabel.SetActive(true);
        }
        else if (s == PlayerState.Attacking)
        {
            visuals.SetAttacking(true);
        }
    }

    private void ExitState(PlayerState s)
    {
        switch (s)
        {
            case PlayerState.Swinging:
                swing.Detach();
                break;

            case PlayerState.Dodging:
                dodge.End();
                visuals.SetDodgeTint(false);
                break;

            case PlayerState.Attacking:
                visuals.SetAttacking(false);
                melee.Cancel();
                ranged.Cancel();
                break;

            case PlayerState.Blocking:
                visuals.SetBlocking(false);

                if (blockedLabel != null)
                    blockedLabel.SetActive(false);
                break;
        }
    }

    // ---------- UPDATE ----------

    private void Update()
    {
        PlayerInput();

        visuals.SetFacing(facing);

        swing.UpdateTarget(movement.x);

        // Krátký výpadek země (hrana, hrbol) nespustí Fall animaci.
        bool animGrounded = isGrounded ||
            (!isJumping && Time.time - lastGroundedTime < fallAnimationDelay);

        visuals.UpdateAnimator(
            speedx.x,
            animGrounded,
            animGrounded ? 0f : rb.linearVelocity.y,
            state == PlayerState.Swinging,
            state == PlayerState.Dodging
        );
    }

    private void PlayerInput()
    {
        movement = playerInputs.Movement.Move.ReadValue<Vector2>();

        if (Mathf.Abs(movement.x) > 0.01f)
            facing = Mathf.Sign(movement.x);
    }

    // ---------- GROUND CHECK ----------

    private void CheckGround()
    {
        bool wasGrounded = isGrounded;
        groundHit = default;

        if (Time.time >= ignoreGroundUntil)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(GroundLayer);
            filter.useTriggers = false;

            float distance = wasGrounded ? groundSnapDistance : groundCheckDistance;
            float minNormalY = Mathf.Cos(maxSlopeAngle * Mathf.Deg2Rad);

            // "Posune" celý collider dolů a najde, čeho by se dotkl.
            int count = bodyCollider.Cast(Vector2.down, filter, castResults, distance);

            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = castResults[i];

                // Stěny a stropy nejsou zem.
                if (hit.normal.y < minNormalY)
                    continue;

                if (groundHit.collider == null || hit.distance < groundHit.distance)
                    groundHit = hit;
            }
        }

        isGrounded = groundHit.collider != null;

        if (isGrounded)
        {
            isJumping = false;
            groundedcycle = 0;
            lastGroundedTime = Time.time;

            if (state != PlayerState.Dodging)
                dodge.RefreshAirDodge();
        }
        else if (wasGrounded && !isJumping && rb.linearVelocity.y > 0f &&
                 (state == PlayerState.Normal ||
                  state == PlayerState.Blocking ||
                  state == PlayerState.Attacking))
        {
            // Seběhnutí z hrany do kopce: nevystřelit postavu nahoru.
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
    }

    private void LeaveGround(float ignoreTime)
    {
        isGrounded = false;
        groundHit = default;
        ignoreGroundUntil = Time.time + ignoreTime;
    }

    // Pohyb po povrchu + přichycení k zemi. speed = rychlost podél svahu.
    private void MoveOnGround(float speed)
    {
        Vector2 normal = groundHit.normal;
        Vector2 tangent = new Vector2(normal.y, -normal.x); // míří vždy doprava

        Vector2 velocity = tangent * speed;

        // Dorovná mezeru pod postavou už v tomto fyzikálním kroku.
        float gap = Mathf.Max(0f, groundHit.distance - skinWidth);
        velocity += Vector2.down * (gap / Time.fixedDeltaTime);

        // Vyruší gravitaci, aby postava na svahu neklouzala.
        velocity -= Physics2D.gravity * rb.gravityScale * Time.fixedDeltaTime;

        rb.linearVelocity = velocity;
        speedx = tangent * speed;
    }

    // ---------- FIXED UPDATE ----------

    private void FixedUpdate()
    {
        // Kontrola země musí běžet ve stejném kroku jako fyzika.
        CheckGround();

        switch (state)
        {
            case PlayerState.Normal:
                Move(1f);
                Fall();
                HandleVariableJump();
                break;

            case PlayerState.Swinging:

                bool landed = isGrounded &&
                    Time.time - stateEnterTime > 0.2f;

                if (!swing.IsAttached || swing.IsRopeBlocked() || landed)
                {
                    SetState(PlayerState.AirMomentum);
                    break;
                }

                speedx = rb.linearVelocity;
                swing.Tick(movement.x);
                break;

            case PlayerState.AirMomentum:

                float elapsed = Time.time - stateEnterTime;

                if (elapsed >= momentumTime ||
                    (isGrounded && elapsed > 0.1f))
                {
                    SetState(PlayerState.Normal);
                    break;
                }

                AirMomentumMove();
                Fall();
                HandleVariableJump();
                break;

            case PlayerState.Dodging:

                if (dodge.IsFinished)
                {
                    SetState(
                        isGrounded
                        ? PlayerState.Normal
                        : PlayerState.AirMomentum
                    );

                    break;
                }

                dodge.Tick();

                // Dodge po zemi taky kopíruje svah.
                if (isGrounded)
                    MoveOnGround(rb.linearVelocity.x);
                break;

            case PlayerState.Attacking:

                if (!melee.IsAttacking && !ranged.IsAttacking)
                {
                    SetState(
                        isGrounded
                        ? PlayerState.Normal
                        : PlayerState.AirMomentum
                    );

                    break;
                }

                float slowed = Mathf.MoveTowards(
                    rb.linearVelocity.x,
                    0f,
                    attackDrag * Time.fixedDeltaTime
                );

                if (isGrounded)
                {
                    MoveOnGround(slowed);
                }
                else
                {
                    rb.linearVelocity = new Vector2(slowed, rb.linearVelocity.y);
                    Fall();
                }
                break;

            case PlayerState.Blocking:

                Move(blockMoveMultiplier);
                Fall();

                if (!isGrounded)
                    SetState(PlayerState.AirMomentum);

                break;
        }
    }

    // ---------- MOVEMENT ----------

    private void Move(float multiplier)
    {
        float speed = movement.x * stats.MoveSpeed * multiplier;

        if (isGrounded)
        {
            MoveOnGround(speed);
            return;
        }

        speedx = new Vector2(speed, rb.linearVelocity.y);
        rb.linearVelocity = speedx;
    }

    private void AirMomentumMove()
    {
        Vector2 v = rb.linearVelocity;

        if (Mathf.Abs(movement.x) > 0.01f)
        {
            v.x = Mathf.MoveTowards(
                v.x,
                movement.x * stats.MoveSpeed,
                airControl * Time.fixedDeltaTime
            );
        }
        else
        {
            v.x = Mathf.MoveTowards(
                v.x,
                0f,
                airDrag * Time.fixedDeltaTime
            );
        }

        rb.linearVelocity = v;
        speedx = v;
    }

    private void Fall()
    {
        // Rychlejší stoupání po skoku.
        if (!isGrounded && isJumping && rb.linearVelocity.y > 0)
        {
            rb.linearVelocity +=
                Vector2.up *
                Physics2D.gravity.y *
                riseMultiplier *
                Time.fixedDeltaTime;
        }

        if (!isGrounded && rb.linearVelocity.y < 0)
        {
            rb.linearVelocity +=
                Vector2.up *
                Physics2D.gravity.y *
                FallMultiplier *
                Time.fixedDeltaTime;
        }
    }

    private void HandleVariableJump()
    {
        // Jen ve vzduchu - při běhu do kopce je y také kladné!
        bool releasedJumpEarly =
            !isGrounded &&
            rb.linearVelocity.y > 0 &&
            !playerInputs.Movement.Jump.IsPressed();

        if (releasedJumpEarly)
        {
            rb.linearVelocity +=
                Vector2.up *
                Physics2D.gravity.y *
                LowJumpMultiplier *
                Time.fixedDeltaTime;
        }
    }

    // ---------- INPUTS ----------

    private void OnSwingStarted(InputAction.CallbackContext context)
    {
        if (state == PlayerState.Swinging ||
            state == PlayerState.Dodging)
            return;

        if (swing.TryAttach())
        {
            dodge.RefreshAirDodge();
            SetState(PlayerState.Swinging);
        }
    }

    private void OnSwingCanceled(InputAction.CallbackContext context)
    {
        if (state == PlayerState.Swinging)
            SetState(PlayerState.AirMomentum);
    }

    private void OnDodge(InputAction.CallbackContext context)
    {
        if (state == PlayerState.Dodging)
            return;

        if (state == PlayerState.Swinging &&
            !allowDodgeWhileSwinging)
            return;

        if (!dodge.CanStart(isGrounded))
            return;

        dodgeDirection =
            Mathf.Abs(movement.x) > 0.01f
            ? Mathf.Sign(movement.x)
            : facing;

        SetState(PlayerState.Dodging);
    }

    private void OnAttack(MeleeAttackType type)
    {
        if (state != PlayerState.Normal &&
            state != PlayerState.AirMomentum)
            return;

        if (melee.TryAttack(type, facing))
        {
            visuals.PlayMelee(type);
            SetState(PlayerState.Attacking);
        }
    }

    private void OnAttack(RangedAttackType type)
    {
        if (state != PlayerState.Normal &&
            state != PlayerState.AirMomentum)
            return;

        if (ranged.TryAttack(type, facing))
        {
            visuals.PlayRanged();
            SetState(PlayerState.Attacking);
        }
    }

    private void OnBlockStarted(InputAction.CallbackContext context)
    {
        if (state != PlayerState.Normal || !isGrounded)
            return;

        SetState(PlayerState.Blocking);
    }

    private void OnBlockCanceled(InputAction.CallbackContext context)
    {
        if (state == PlayerState.Blocking)
            SetState(PlayerState.Normal);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (state == PlayerState.Attacking ||
            state == PlayerState.Dodging)
            return;

        if (state == PlayerState.Swinging)
            SetState(PlayerState.AirMomentum);
        else if (!isGrounded && groundedcycle >= 1)
            return;
        else
            groundedcycle++;

        isJumping = true;
        LeaveGround(jumpIgnoreGroundTime);

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }
}