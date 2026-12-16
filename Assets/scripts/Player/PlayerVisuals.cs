using System.Collections.Generic;
using UnityEngine;

//  - posílá hodnoty do Animatoru, aby se přehrávaly správné animace
[RequireComponent(typeof(Animator))]
public class PlayerVisuals : MonoBehaviour
{
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private float dodgeAlpha = 0.5f;        // průhlednost sprite během úhybu (0 = neviditelný, 1 = plný)

    private Animator animator;
    private SpriteRenderer sprite;
    private Color baseColor = Color.white;

    // Názvy všech parametrů, které v Animatoru existují.
    // Když parametr neexistuje, nebudeme ho nastavovat (jinak by Unity spamovala varování).
    private readonly HashSet<string> animParams = new HashSet<string>();

    private void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();   // sprite může být na potomkovi
        if (sprite != null) baseColor = sprite.color;        // uložíme si původní barvu

        foreach (AnimatorControllerParameter p in animator.parameters)
            animParams.Add(p.name);
    }

    // Otočení postavy podle směru pohybu (volá se z PlayerController.Update)
    public void SetFacing(float facing)
    {
        if (sprite == null) return;

        bool faceRight = facing > 0f;
        // flipX zrcadlí sprite; záleží na tom, na jakou stranu je původní obrázek nakreslený
        sprite.flipX = spriteFacesRight ? faceRight : !faceRight;
    }

    // Zapne/vypne průhlednost při úhybu (volá se při vstupu/výstupu ze stavu Dodging)
    public void SetDodgeTint(bool on)
    {
        if (sprite == null) return;

        Color c = baseColor;
        if (on) c.a = dodgeAlpha;
        sprite.color = c;
    }

    // Každý snímek pošle aktuální stav hráče do Animatoru.
    // Názvy v uvozovkách MUSÍ přesně odpovídat parametrům v Animatoru (rozlišují se velká/malá písmena).
    public void UpdateAnimator(float moveX, bool grounded, float yVelocity, bool swinging, bool dodging)
    {
        animator.SetFloat("Speedx", Mathf.Abs(moveX), 0.05f, Time.deltaTime);
        animator.SetBool("IsGrounded", grounded);
        animator.SetFloat("YVelocity", yVelocity);
        SetBool("IsSwinging", swinging);
        SetBool("IsDodging", dodging);
    }

    // ---------- ÚTOKY A BLOK ----------

    public void PlayMelee(MeleeAttackType type)
    {
        switch (type)
        {
            case MeleeAttackType.Fast: SetTrigger("AttackFast"); break;
            case MeleeAttackType.Medium: SetTrigger("AttackMedium"); break;
            case MeleeAttackType.Slow: SetTrigger("AttackSlow"); break;
        }
    }

    public void PlayRanged() => SetTrigger("Chain");

    public void SetAttacking(bool value) => SetBool("IsAttacking", value);
    public void SetBlocking(bool value) => SetBool("IsBlocking", value);

    // ---------- POMOCNÉ ----------

    private void SetBool(string name, bool value)
    {
        if (animParams.Contains(name)) animator.SetBool(name, value);
    }

    private void SetTrigger(string name)
    {
        if (animParams.Contains(name)) animator.SetTrigger(name);
    }
}