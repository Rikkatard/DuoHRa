using UnityEngine;

public enum RangedAttackType { Chain }

[RequireComponent(typeof(LineRenderer))]
public class RangedAttack : BaseAttack
{
    [Header("Chain Nastavení")]
    [SerializeField] private float hookRange = 10f;
    [SerializeField] private float shootSpeed = 28f;
    [SerializeField] private float pullSpeed = 20f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float cooldown = 2f;
    [SerializeField] private float damageMultiplier = 0.5f;

    [Header("Vizuál & Reference")]
    [SerializeField] private GameObject hookTipPrefab;   // Sem pøetáhni svùj prefab hrotu (IMG_0619_0)
    [SerializeField] private float spriteRotationOffset = 90; // Uprav podle toho, kam míøí tvùj obrázek (0, -90, 90)
    [SerializeField] private Transform firePoint;
    [SerializeField] private LayerMask wallLayers;
    [SerializeField] private float hookHitRadius = 0.3f;

    private enum HookState { Idle, Extending, Pulling, Retracting }
    private HookState hookState = HookState.Idle;

    private LineRenderer lineRenderer;
    private Transform spawnedTip;           // Vytvoøená instance hrotu ve scénì
    private Vector2 currentHookPos;
    private Vector2 shootDirection;
    private Transform hookedEnemy;
    private Rigidbody2D enemyRb;
    private float originalEnemyGravity;
    private float pullTimer;                // Pojistka, aby øetìz nezùstal viset navždy

    protected override void Awake()
    {
        base.Awake();
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.enabled = false;

        // Vytvoøíme vizuální hrot z prefabu a hned ho schováme
        if (hookTipPrefab != null)
        {
            GameObject tipObj = Instantiate(hookTipPrefab);
            spawnedTip = tipObj.transform;
            spawnedTip.gameObject.SetActive(false);
        }
    }

    public bool TryAttack(RangedAttackType type, float facing)
    {
        if (!CanAttack) return false;

        if (type == RangedAttackType.Chain)
        {
            StartChainAttack(facing);
            return true;
        }
        return false;
    }

    private void StartChainAttack(float facing)
    {
        IsAttacking = true;
        SetCooldown(cooldown);

        Vector2 startPos = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        currentHookPos = startPos;
        shootDirection = new Vector2(Mathf.Sign(facing), 0f);

        lineRenderer.enabled = true;

        // Zobrazíme a natoèíme hrot ve smìru výstøelu
        if (spawnedTip != null)
        {
            spawnedTip.position = startPos;
            float angle = Mathf.Atan2(shootDirection.y, shootDirection.x) * Mathf.Rad2Deg;
            spawnedTip.rotation = Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);
            spawnedTip.gameObject.SetActive(true);
        }

        hookState = HookState.Extending;
    }

    public void Cancel()
    {
        if (!IsAttacking) return;
        ReleaseEnemy();
        ResetChain();
    }

    private void Update()
    {
        if (hookState == HookState.Idle) return;

        Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

        // Aktualizace èáry i pozice vizuálního hrotu
        lineRenderer.SetPosition(0, origin);
        lineRenderer.SetPosition(1, currentHookPos);
        if (spawnedTip != null) spawnedTip.position = currentHookPos;

        if (hookState == HookState.Extending)
        {
            float step = shootSpeed * Time.deltaTime;
            Vector2 nextPos = currentHookPos + shootDirection * step;

            // Kontrola zdi
            RaycastHit2D wallHit = Physics2D.Linecast(currentHookPos, nextPos, wallLayers);
            if (wallHit.collider != null)
            {
                currentHookPos = wallHit.point;
                hookState = HookState.Retracting;
                return;
            }

            // Kontrola zásahu nepøítele (ignoruje samotného hráèe!)
            Collider2D enemyHit = Physics2D.OverlapCircle(nextPos, hookHitRadius, targetLayers);
            if (enemyHit != null && enemyHit.transform.root != transform.root)
            {
                OnHitEnemy(enemyHit);
                return;
            }

            currentHookPos = nextPos;

            if (Vector2.Distance(origin, currentHookPos) >= hookRange)
            {
                hookState = HookState.Retracting;
            }
        }
        else if (hookState == HookState.Retracting)
        {
            currentHookPos = Vector2.MoveTowards(currentHookPos, origin, shootSpeed * Time.deltaTime);

            if (Vector2.Distance(currentHookPos, origin) <= 0.3f)
            {
                ResetChain();
            }
        }
    }

    private void FixedUpdate()
    {
        if (hookState != HookState.Pulling) return;

        pullTimer += Time.fixedDeltaTime;

        // Pojistka: pokud nepøítel zmizí nebo se zasekne o zeï déle než 1.5s, øetìz se pustí
        if (hookedEnemy == null || pullTimer > 1.5f)
        {
            ReleaseEnemy();
            ResetChain();
            return;
        }

        Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 newPos = Vector2.MoveTowards(hookedEnemy.position, origin, pullSpeed * Time.fixedDeltaTime);

        if (enemyRb != null)
            enemyRb.MovePosition(newPos);
        else
            hookedEnemy.position = newPos;

        currentHookPos = hookedEnemy.position;
        if (spawnedTip != null) spawnedTip.position = currentHookPos;

        if (Vector2.Distance(hookedEnemy.position, origin) <= stopDistance)
        {
            ReleaseEnemy();
            ResetChain();
        }
    }

    private void OnHitEnemy(Collider2D col)
    {
        IDamageable damageable = GetDamageable(col);
        if (damageable != null)
        {
            DealDamage(damageable, damageMultiplier);
        }

        hookedEnemy = col.attachedRigidbody != null ? col.attachedRigidbody.transform : col.transform;
        enemyRb = hookedEnemy.GetComponent<Rigidbody2D>();

        if (enemyRb != null)
        {
            originalEnemyGravity = enemyRb.gravityScale;
            enemyRb.gravityScale = 0f;
            enemyRb.linearVelocity = Vector2.zero;
        }

        pullTimer = 0f;
        hookState = HookState.Pulling;
    }

    private void ReleaseEnemy()
    {
        if (enemyRb != null)
        {
            enemyRb.gravityScale = originalEnemyGravity;
            enemyRb.linearVelocity = Vector2.zero;
        }
        hookedEnemy = null;
        enemyRb = null;
    }

    private void ResetChain()
    {
        hookState = HookState.Idle;
        IsAttacking = false;
        lineRenderer.enabled = false;
        if (spawnedTip != null) spawnedTip.gameObject.SetActive(false);
    }
}