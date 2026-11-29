using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(DistanceJoint2D))]
public class SwingAbility : MonoBehaviour
{
    [Header("Detekce")]
    [SerializeField] private float swingRange = 10f;
    [SerializeField] private LayerMask swingPointLayer;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float directionBonus = 1.5f;

    [Header("Houpání")]
    [SerializeField] private float swingForce = 25f;
    [SerializeField] private float maxSwingSpeed = 15f;
    [SerializeField] private float swingGravityScale = 1.5f;

    [Header("Swing vizuál")]
    [SerializeField] private Sprite handSprite;
    [SerializeField] private Vector2 handPivotOffset;
    [SerializeField] private Vector2 handSpriteOffset;
    [SerializeField] private Sprite weaponSprite;
    [SerializeField] private float armAngleOffset;
    [SerializeField] private float weaponAngleOffset;

    [Header("Řetěz")]
    [SerializeField] private Sprite chainLinkSprite;
    [SerializeField, Min(0.01f)] private float chainLinkSpacing = 0.25f;
    [SerializeField, Min(1)] private int maxChainLinkCount = 5;
    [SerializeField] private float chainLinkAngleOffset;

    private Rigidbody2D rb;
    private DistanceJoint2D joint;
    private float defaultGravityScale;

    private Transform currentTarget;
    private Transform attachedPoint;
    private readonly List<SpriteRenderer> chainLinks = new List<SpriteRenderer>();
    private Transform handPivot;
    private SpriteRenderer handRenderer;
    private SpriteRenderer weaponRenderer;
    private Vector3 weaponOriginalLocalPosition;
    private Quaternion weaponOriginalLocalRotation;
    private Vector3 weaponOriginalLocalScale;
    private SpriteRenderer playerSpriteRenderer;

    public bool IsAttached => attachedPoint != null;
    public bool HasTarget => currentTarget != null;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        joint = GetComponent<DistanceJoint2D>();

        defaultGravityScale = rb.gravityScale;
        playerSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        CreateSwingVisuals();

        joint.enabled = false;
        if (TryGetComponent(out LineRenderer lineRenderer))
            lineRenderer.enabled = false;
        if (chainLinkSprite == null)
            Debug.LogError("Assign a chain link sprite to SwingAbility.", this);
    }

    private void Start()
    {
        ApplyTraitStats();
    }

    private void ApplyTraitStats()
    {
        if (TraitRoller.ActiveTraits == null) return;
        foreach (var trait in TraitRoller.ActiveTraits)
        {
            swingForce += trait.SwingBonus;
        }
    }

    public void UpdateTarget(float inputX)
    {
        Transform newTarget = IsAttached ? attachedPoint : FindBestPoint(inputX);

        if (newTarget == currentTarget) return;

        SetHighlight(currentTarget, false);
        currentTarget = newTarget;
        SetHighlight(currentTarget, true);
    }

    public bool TryAttach()
    {
        if (currentTarget == null) return false;

        attachedPoint = currentTarget;

        joint.connectedBody = null;
        joint.connectedAnchor = attachedPoint.position;
        joint.distance = Vector2.Distance(transform.position, attachedPoint.position);
        joint.enabled = true;

        rb.gravityScale = swingGravityScale;
        if (handRenderer != null)
            handRenderer.enabled = true;
        if (weaponRenderer != null)
        {
            weaponRenderer.gameObject.SetActive(true);
            Vector2 direction = (Vector2)attachedPoint.position -
                                (Vector2)(handPivot != null ? handPivot.position : transform.position);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + weaponAngleOffset;
            weaponRenderer.transform.position = attachedPoint.position;
            weaponRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        return true;
    }

    public void Detach()
    {
        joint.enabled = false;
        SetChainLinksVisible(false);
        rb.gravityScale = defaultGravityScale;
        RestoreSwingVisuals();
        attachedPoint = null;
    }

    public bool IsRopeBlocked()
    {
        return IsAttached &&
               Physics2D.Linecast(transform.position, attachedPoint.position, obstacleLayer).collider != null;
    }

    public void Tick(float inputX)
    {
        rb.AddForce(new Vector2(inputX * swingForce, 0f));
        rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, maxSwingSpeed);
    }

    private void LateUpdate()
    {
        if (!IsAttached)
        {
            SetChainLinksVisible(false);
            return;
        }

        if (chainLinkSprite != null)
            UpdateChainLinks();
        else
            SetChainLinksVisible(false);

        UpdateSwingVisuals();
    }

    private void UpdateSwingVisuals()
    {
        Vector2 direction = (Vector2)attachedPoint.position -
                            (Vector2)(handPivot != null ? handPivot.position : transform.position);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (handPivot != null)
            handPivot.rotation = Quaternion.Euler(0f, 0f, angle + armAngleOffset);
        if (weaponRenderer != null)
        {
            weaponRenderer.transform.position = attachedPoint.position;
        }
    }

    private void RestoreSwingVisuals()
    {
        if (weaponRenderer != null)
        {
            weaponRenderer.transform.SetParent(transform, false);
            weaponRenderer.transform.localPosition = weaponOriginalLocalPosition;
            weaponRenderer.transform.localRotation = weaponOriginalLocalRotation;
            weaponRenderer.transform.localScale = weaponOriginalLocalScale;
            weaponRenderer.gameObject.SetActive(false);
        }
        if (handRenderer != null)
            handRenderer.enabled = false;
        if (handPivot != null)
            handPivot.localRotation = Quaternion.identity;
    }

    private void CreateSwingVisuals()
    {
        if (handSprite != null)
        {
            GameObject pivotObject = new GameObject("Swing Hand Pivot");
            handPivot = pivotObject.transform;
            handPivot.SetParent(transform, false);
            handPivot.localPosition = handPivotOffset;

            GameObject handObject = new GameObject("Swing Hand");
            handObject.transform.SetParent(handPivot, false);
            handObject.transform.localPosition = handSpriteOffset;
            handRenderer = handObject.AddComponent<SpriteRenderer>();
            handRenderer.sprite = handSprite;
            handRenderer.enabled = false;
            CopySortingSettings(handRenderer, 2);
        }

        if (weaponSprite != null)
        {
            GameObject weaponObject = new GameObject("Swing Weapon");
            weaponObject.transform.SetParent(transform, false);
            weaponRenderer = weaponObject.AddComponent<SpriteRenderer>();
            weaponRenderer.sprite = weaponSprite;
            CopySortingSettings(weaponRenderer, 2);
            weaponRenderer.gameObject.SetActive(false);
            weaponOriginalLocalPosition = weaponObject.transform.localPosition;
            weaponOriginalLocalRotation = weaponObject.transform.localRotation;
            weaponOriginalLocalScale = weaponObject.transform.localScale;
        }
    }

    private void CopySortingSettings(SpriteRenderer renderer, int orderOffset)
    {
        if (playerSpriteRenderer == null) return;

        renderer.sortingLayerID = playerSpriteRenderer.sortingLayerID;
        renderer.sortingOrder = playerSpriteRenderer.sortingOrder + orderOffset;
    }

    private void UpdateChainLinks()
    {
        Vector3 start = handPivot != null ? handPivot.position : transform.position;
        Vector3 end = attachedPoint.position;
        Vector3 direction = end - start;
        if (direction.sqrMagnitude > 0f)
            start += direction.normalized * Mathf.Min(0.45f, direction.magnitude);
        direction = end - start;
        float distance = direction.magnitude;
        float spacing = Mathf.Max(0.01f, chainLinkSpacing);
        int linkCount = Mathf.Min(
            Mathf.CeilToInt(distance / spacing),
            Mathf.Max(1, maxChainLinkCount));
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + chainLinkAngleOffset;

        while (chainLinks.Count < linkCount)
        {
            GameObject linkObject = new GameObject("Swing Chain Link");
            SpriteRenderer link = linkObject.AddComponent<SpriteRenderer>();
            link.enabled = false;
            CopySortingSettings(link, 1);
            chainLinks.Add(link);
        }

        for (int i = 0; i < chainLinks.Count; i++)
        {
            SpriteRenderer link = chainLinks[i];
            bool visible = i < linkCount;
            link.enabled = visible;
            if (!visible) continue;

            link.sprite = chainLinkSprite;
            float t = (i + 0.5f) / linkCount;
            link.transform.position = Vector3.Lerp(start, end, t);
            link.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void SetChainLinksVisible(bool visible)
    {
        foreach (SpriteRenderer link in chainLinks)
        {
            if (link != null) link.enabled = visible;
        }
    }

    private void OnDestroy()
    {
        RestoreSwingVisuals();
        foreach (SpriteRenderer link in chainLinks)
        {
            if (link != null) Destroy(link.gameObject);
        }
    }

    private Transform FindBestPoint(float inputX)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, swingRange, swingPointLayer);

        Transform best = null;
        float bestScore = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Vector2 pos = hit.transform.position;

            if (pos.y <= transform.position.y) continue;
            if (Physics2D.Linecast(transform.position, pos, obstacleLayer).collider != null) continue;

            float score = Vector2.Distance(transform.position, pos);

            float dx = pos.x - transform.position.x;
            if (Mathf.Abs(inputX) > 0.01f && Mathf.Sign(dx) == Mathf.Sign(inputX))
                score -= directionBonus;

            if (score < bestScore)
            {
                bestScore = score;
                best = hit.transform;
            }
        }

        return best;
    }

    private void SetHighlight(Transform t, bool on)
    {
        if (t == null) return;
        if (t.TryGetComponent(out SwingPoint sp)) sp.SetHighlighted(on);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, swingRange);
    }
}