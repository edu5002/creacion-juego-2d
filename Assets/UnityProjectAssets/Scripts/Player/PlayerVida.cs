using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerVida : MonoBehaviour
{
    public int vidaMaxima = 5;
    public float tiempoInvulnerable = 1f;

    [Header("Rebote")]
    public float fuerzaHorizontal = 6f;
    public float fuerzaVertical = 3f;
    public float duracionGolpe = 0.35f;

    [Header("Reaparición")]
    public float esperaTrasMuerte = 0.5f;
    public float proteccionAlReaparecer = 2f;
    [SerializeField] private bool requiereCheckpointIdentificado;

    [System.Serializable]
    private class LimitesCheckpoint
    {
        public int orden;
        public Transform inferior;
        public Transform superior;
        public PuertaMecanismo puertaDeRegreso;
    }

    [Header("Cámara al reaparecer")]
    [SerializeField] private CamaraSeguimiento camaraSeguimiento;
    [SerializeField] private LimitesCheckpoint[] limitesPorCheckpoint;
    [SerializeField] private Rigidbody2D balancin;
    [Header("Game Over")]
    public GameOverUI gameOverUI;

    public int VidaActual { get; private set; }
    public bool EstaMuerto { get; private set; }
    public event System.Action AlMorir;

    private Animator animator;
    private Rigidbody2D rb;
    private PlayerController movimiento;
    private PlayerCombat combate;

    private float siguienteDanio;
    private Coroutine reaccion;
    private Vector3 puntoReaparicion;
    private bool reaparicionProgramada;
    private int ordenCheckpointActual = 0;


    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        movimiento = GetComponent<PlayerController>();
        combate = GetComponent<PlayerCombat>();

        VidaActual = Mathf.Max(1, vidaMaxima);

        // Antes de activar un altar, reaparece donde comenzó.
        puntoReaparicion = transform.position;
    }


    public bool ActivarCheckpoint(Checkpoint altar)
    {
        if (EstaMuerto || !EsCheckpointLocal(altar))
            return false;

        string id = altar.IdPersistente;
        if (requiereCheckpointIdentificado && BuscarCheckpoint(altar.orden, id) != altar)
            return false;

        if (altar.orden > ordenCheckpointActual)
        {
            ordenCheckpointActual = altar.orden;
            puntoReaparicion = altar.puntoReaparicion.position;
            GuardadoPartida.Guardar(gameObject.scene.name, altar.orden, id);
        }

        VidaActual = Mathf.Max(1, vidaMaxima);
        siguienteDanio = Time.time + tiempoInvulnerable;
        return true;
    }

    private bool EsCheckpointLocal(Checkpoint altar) =>
        altar != null && altar.isActiveAndEnabled && altar.orden > 0 &&
        altar.gameObject.scene == gameObject.scene && altar.puntoReaparicion != null &&
        altar.puntoReaparicion.gameObject.scene == gameObject.scene;

    private Checkpoint BuscarCheckpoint(int orden, string id)
    {
        bool tieneId = !string.IsNullOrWhiteSpace(id);
        if (requiereCheckpointIdentificado && !tieneId)
            return null;

        Checkpoint encontrado = null;
        foreach (Checkpoint altar in FindObjectsByType<Checkpoint>())
        {
            if (!EsCheckpointLocal(altar))
                continue;

            if (!tieneId)
            {
                if (altar.orden == orden)
                    return altar;
                continue;
            }

            if (altar.IdPersistente != id)
                continue;
            if (encontrado != null)
                return null;

            encontrado = altar;
        }
        return encontrado;
    }

    private void Start()
    {
        string nivel = gameObject.scene.name;
        int ordenGuardado = GuardadoPartida.ObtenerCheckpoint(nivel);

        if (ordenGuardado <= 0)
            return;

        string idGuardado = GuardadoPartida.ObtenerIdCheckpoint(nivel);
        Checkpoint altarEncontrado = BuscarCheckpoint(ordenGuardado, idGuardado);

        if (altarEncontrado == null)
        {
            Debug.LogWarning(
                $"No se encontró el checkpoint guardado {ordenGuardado}. " +
                "Elián comenzará en su posición inicial.",
                this
            );
            return;
        }

        ordenCheckpointActual = altarEncontrado.orden;
        puntoReaparicion = altarEncontrado.puntoReaparicion.position;

        rb.linearVelocity = Vector2.zero;
        transform.position = puntoReaparicion;
        rb.position = new Vector2(
            puntoReaparicion.x, puntoReaparicion.y
        );

        VidaActual = Mathf.Max(1, vidaMaxima);
        siguienteDanio = Time.time + proteccionAlReaparecer;
        StartCoroutine(ActualizarCamaraAlCargar());

        Debug.Log($"Partida cargada: checkpoint {ordenGuardado}", this);
    }
    private IEnumerator ActualizarCamaraAlCargar()
    {
        yield return null;

        ActualizarCamaraAlReaparecer(desdePartidaGuardada: true);
    }

    public void RecibirDanio(int cantidad, Vector2 origen)
    {
        if (EstaMuerto || cantidad <= 0 ||
            Time.time < siguienteDanio)
            return;

        siguienteDanio = Time.time + tiempoInvulnerable;
        VidaActual = Mathf.Max(0, VidaActual - cantidad);

        if (reaccion != null)
        {
            StopCoroutine(reaccion);
            reaccion = null;
        }

        animator.ResetTrigger("Attack");

        if (combate != null)
        {
            combate.OnAttackAnimationEnd();
            combate.enabled = false;
        }

        if (movimiento != null)
            movimiento.enabled = false;

        Debug.Log($"Vida de Elián: {VidaActual}/{vidaMaxima}", this);

        if (VidaActual == 0)
        {
            Morir();
            return;
        }

        float direccion =
            transform.position.x >= origen.x ? 1f : -1f;

        rb.linearVelocity = new Vector2(
            direccion * fuerzaHorizontal,
            fuerzaVertical
        );

        animator.SetBool("recibeDanio", true);
        reaccion = StartCoroutine(Recuperarse());
    }

    private IEnumerator Recuperarse()
    {
        yield return new WaitForSeconds(duracionGolpe);

        if (!EstaMuerto)
        {
            animator.SetBool("recibeDanio", false);

            if (movimiento != null)
                movimiento.enabled = true;

            if (combate != null)
                combate.enabled = true;
        }

        reaccion = null;
    }

    public void OnHurtAnimationEnd()
    {
        animator.SetBool("recibeDanio", false);
    }

    private void Morir()
    {
        if (EstaMuerto)
            return;

        EstaMuerto = true;
        reaparicionProgramada = false;

        animator.SetBool("recibeDanio", false);
        animator.SetBool("muerto", true);

        rb.linearVelocity = Vector2.zero;
        AlMorir?.Invoke();
    }

    // Evento del último cuadro del clip die.
    public void OnDeathAnimationEnd()
    {
        if (!EstaMuerto || reaparicionProgramada)
            return;

        reaparicionProgramada = true;

        if (gameOverUI != null)
        {
            gameOverUI.Mostrar();
        }
        else
        {
            Debug.LogWarning(
                "Falta asignar GameOverUI. Reaparición automática.",
                this
            );

            StartCoroutine(Reaparecer());
        }
    }

    public void MorirPorCaida()
    {
        if (EstaMuerto)
            return;

        if (reaccion != null)
        {
            StopCoroutine(reaccion);
            reaccion = null;
        }

        if (combate != null)
        {
            combate.OnAttackAnimationEnd();
            combate.enabled = false;
        }

        if (movimiento != null)
            movimiento.enabled = false;

        VidaActual = 0;

        // La muerte debe continuar aunque esté fuera de la cámara.
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Morir();

        // Detiene la caída mientras termina la animación.
        rb.simulated = false;
    }

    private IEnumerator Reaparecer()
    {
        yield return null;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        transform.position = puntoReaparicion;
        rb.position = new Vector2(
            puntoReaparicion.x, puntoReaparicion.y
        );
        rb.simulated = true;
        if (balancin != null)
        {
            balancin.rotation = 0f;
            balancin.angularVelocity = 0f;
            balancin.linearVelocity = Vector2.zero;
        }
        ActualizarCamaraAlReaparecer();

        VidaActual = Mathf.Max(1, vidaMaxima);
        EstaMuerto = false;
        siguienteDanio = Time.time + proteccionAlReaparecer;

        animator.ResetTrigger("Attack");
        animator.SetBool("muerto", false);
        animator.SetBool("recibeDanio", false);
        animator.SetBool("Atacando", false);
        animator.SetBool("IsGrounded", false);
        animator.SetFloat("Speed", 0f);
        animator.SetFloat("VerticalVelocity", 0f);

        // Sale de die sin necesitar una transición de salida.
        animator.Play("idle", 0, 0f);
        animator.Update(0f);

        if (movimiento != null)
            movimiento.enabled = true;

        if (combate != null)
            combate.enabled = true;

        reaparicionProgramada = false;
    }

    private void ActualizarCamaraAlReaparecer(bool desdePartidaGuardada = false)
    {
        if (camaraSeguimiento == null || limitesPorCheckpoint == null)
            return;

        foreach (LimitesCheckpoint limites in limitesPorCheckpoint)
        {
            if (limites == null || limites.orden != ordenCheckpointActual ||
                limites.inferior == null || limites.superior == null)
                continue;

            camaraSeguimiento.CambiarLimites(limites.inferior, limites.superior);
            camaraSeguimiento.RecolocarEnJugador();
            if (desdePartidaGuardada && limites.puertaDeRegreso != null)
                limites.puertaDeRegreso.Abrir();
            return;
        }

        Debug.LogWarning(
            $"Faltan límites de cámara para el checkpoint {ordenCheckpointActual}.",
            this
        );
    }

    public void ReintentarDesdeCheckpoint()
    {
        if (!EstaMuerto)
            return;

        StartCoroutine(Reaparecer());
    }

    [ContextMenu("Borrar guardado de prueba")]
    private void BorrarGuardadoDePrueba()
    {
        GuardadoPartida.BorrarPartida();
        Debug.Log("Guardado eliminado. Activa un checkpoint nuevamente.");
    }

    public bool RecuperarVida(int cantidad)
    {
        if (EstaMuerto || cantidad <= 0 ||
            VidaActual >= vidaMaxima)
        {
            return false;
        }

        VidaActual = Mathf.Min(
            VidaActual + cantidad,
            vidaMaxima
        );

        return true;
    }
}
