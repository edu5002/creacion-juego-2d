using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerController))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Ataque")]
    public float attackCooldown = 0.3f;
    public int danio = 1;

    [Header("Zona del golpe")]
    public Transform puntoAtaque;
    public float radioAtaque = 0.6f;
    public LayerMask capasEnemigos;
    public bool EstaAtacando => isAttacking;

    private Animator animator;
    private PlayerController movimiento;
    private FulgorGuardian fulgor;


    private bool isAttacking;
    private bool golpeAplicado;
    private float siguienteAtaque;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movimiento = GetComponent<PlayerController>();
        fulgor = GetComponent<FulgorGuardian>();
    }

    private void Update()
    {

        if (Time.timeScale == 0f)
            return;

        if (Input.GetButtonDown("Fire1"))
            TryAttack();
    }

    private void TryAttack()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
           UnityEngine.EventSystems.EventSystem.current
               .IsPointerOverGameObject())
        {
            return;
        }

        if (isAttacking || Time.time < siguienteAtaque)
            return;

        if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f)
            return;

        if (!movimiento.EnSuelo ||
            animator.GetBool("muerto") ||
            animator.GetBool("recibeDanio"))
            return;

        if (puntoAtaque == null)
        {
            Debug.LogWarning("Asigna Punto Ataque en PlayerCombat.", this);
            return;
        }

        isAttacking = true;
        golpeAplicado = false;

        animator.SetBool("Atacando", true);
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");
    }

    // Evento en el cuadro donde el bastón golpea.
    public void AplicarGolpe()
    {
        if (!enabled || !isAttacking || golpeAplicado)
            return;

        if (animator.GetBool("muerto") ||
            animator.GetBool("recibeDanio"))
            return;

        golpeAplicado = true;
        int danioImpacto = Mathf.Max(1, Mathf.RoundToInt(danio *
            (fulgor != null ? fulgor.MultiplicadorDanio : 1f)));

        Collider2D[] impactos = Physics2D.OverlapCircleAll(
            puntoAtaque.position,
            radioAtaque,
            capasEnemigos
        );

        HashSet<EnemyVida> enemigosGolpeados =
            new HashSet<EnemyVida>();

        Dictionary<IReceptorDanio, Collider2D> receptores = null;

        foreach (Collider2D impacto in impactos)
        {
            CajaRompible caja = impacto.GetComponentInParent<CajaRompible>();

            if (caja != null)
            {
                caja.Romper();
                continue;
            }

            var receptor = impacto.GetComponentInParent<IReceptorDanio>();
            if (receptor != null)
            {
                receptores ??= new Dictionary<IReceptorDanio, Collider2D>();
                if (!receptores.TryGetValue(receptor, out Collider2D anterior) ||
                    receptor.PrioridadImpacto(impacto) > receptor.PrioridadImpacto(anterior))
                    receptores[receptor] = impacto;

                continue;
            }

            EnemyVida vida = impacto.GetComponentInParent<EnemyVida>();

            if (vida != null && enemigosGolpeados.Add(vida))
                vida.RecibirDanio(danioImpacto, transform.position);
        }

        if (receptores != null)
            foreach (var impacto in receptores)
                impacto.Key.RecibirImpacto(danioImpacto, transform.position, impacto.Value);
    }

    // Evento cerca del final de la animación.
    public void OnAttackAnimationEnd()
    {
        isAttacking = false;
        siguienteAtaque = Time.time + attackCooldown;

        animator.SetBool("Atacando", false);
        animator.ResetTrigger("Attack");
    }

    private void OnDisable()
    {
        isAttacking = false;
        golpeAplicado = true;

        if (animator != null)
        {
            animator.SetBool("Atacando", false);
            animator.ResetTrigger("Attack");
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (puntoAtaque == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(puntoAtaque.position, radioAtaque);
    }
}