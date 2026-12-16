using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private bool hideWhenFull = true;

    private Stats stats;
    private Canvas canvas;

    

    private void OnEnable()
    {
        if (stats == null) return;
        stats.HealthChanged += SetHealth;
        stats.Died += Hide;
    }

    private void OnDisable()
    {
        if (stats == null) return;
        stats.HealthChanged -= SetHealth;
        stats.Died -= Hide;
    }

    private void Start()
    {
        // Stats.Awake už proběhl, takže CurrentHealth je správně nastavené
        if (stats != null)
            SetHealth(stats.CurrentHealth, stats.MaxHealth);
    }
    private void Awake()
    {
        stats = GetComponentInParent<Stats>();
        canvas = GetComponent<Canvas>();
        Debug.Log($"HealthBar stats: {(stats != null ? stats.name : "NULL")}", this);
    }

    private void SetHealth(float current, float max)
    {
        Debug.Log($"HealthBar update: {current}/{max}", this);
        fillImage.fillAmount = Mathf.Clamp01(current / max);

        if (canvas != null && hideWhenFull)
            canvas.enabled = current < max;
    }

    private void Hide()
    {
        if (canvas != null)
            canvas.enabled = false;
    }
}