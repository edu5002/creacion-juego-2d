using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerVida))]
public sealed class FulgorGuardian : MonoBehaviour
{
    public enum Estado { Bloqueado, Listo, Activo, Recargando }

    [Header("Desbloqueo permanente")]
    [Tooltip("Nombre exacto de la escena del altar. Debe ser el mismo en todos los prefabs del jugador.")]
    [SerializeField] private string nivelDelAltar = "Nivel3";
    private const string Tipo = "habilidad";
    private const string Id = "fulgor_guardian";

    [Header("Habilidad")]
    [SerializeField] private KeyCode tecla = KeyCode.G;
    [SerializeField, Min(.1f)] private float duracion = 10f;
    [SerializeField, Min(.1f)] private float recarga = 25f;
    [SerializeField, Min(1f)] private float multiplicadorDanio = 2f;
    [SerializeField, Min(1f)] private float multiplicadorIluminacion = 1.5f;

    [Header("Sonido y eventos opcionales")]
    [SerializeField] private AudioSource audioEfectos;
    [SerializeField] private AudioClip sonidoActivacion;
    [SerializeField] private UnityEvent alDesbloquear;
    [SerializeField] private UnityEvent alActivar;
    [SerializeField] private UnityEvent alTerminar;

    public Estado EstadoActual { get; private set; } = Estado.Bloqueado;
    public bool Desbloqueado => EstadoActual != Estado.Bloqueado;
    public bool PuedeDesbloquear => vida != null && !vida.EstaMuerto && !Desbloqueado;
    public bool Activo => isActiveAndEnabled && EstadoActual == Estado.Activo && !vida.EstaMuerto;
    public float TiempoRestante { get; private set; }
    public float ProporcionRestante => EstadoActual == Estado.Activo
        ? Mathf.Clamp01(TiempoRestante / Mathf.Max(.1f, duracion))
        : EstadoActual == Estado.Recargando
            ? Mathf.Clamp01(TiempoRestante / Mathf.Max(.1f, recarga)) : 0f;
    public float MultiplicadorDanio => Activo ? Mathf.Max(1f, multiplicadorDanio) : 1f;
    public float MultiplicadorIluminacion => Activo ? Mathf.Max(1f, multiplicadorIluminacion) : 1f;

    private PlayerVida vida;
    private PlayerController movimiento;
    private PlayerCombat combate;
    private Animator animador;

    private void Awake()
    {
        vida = GetComponent<PlayerVida>();
        movimiento = GetComponent<PlayerController>();
        combate = GetComponent<PlayerCombat>();
        animador = GetComponent<Animator>();
    }

    private void OnEnable() => vida.AlMorir += AlMorir;
    private void OnDisable()
    {
        vida.AlMorir -= AlMorir;
        TerminarEfecto();
    }

    private void Start()
    {
        if (GuardadoPartida.EstadoConseguido(nivelDelAltar, Tipo, Id))
            EstadoActual = Estado.Listo;
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f)
            return;

        if (vida.EstaMuerto)
            TerminarEfecto();

        // Procesar todo el delta evita perder la fracción sobrante al cambiar de estado.
        float delta = Time.deltaTime;
        if (EstadoActual == Estado.Activo || EstadoActual == Estado.Recargando)
        {
            if (delta < TiempoRestante)
                TiempoRestante -= delta;
            else
            {
                delta -= TiempoRestante;
                if (EstadoActual == Estado.Activo)
                {
                    TerminarEfecto();
                    TiempoRestante = Mathf.Max(0f, TiempoRestante - delta);
                }
                else
                    TiempoRestante = 0f;

                if (EstadoActual == Estado.Recargando && TiempoRestante <= 0f)
                    EstadoActual = Estado.Listo;
            }
        }

        if (Input.GetKeyDown(tecla))
            IntentarActivar();
    }

    public void Desbloquear()
    {
        if (!PuedeDesbloquear)
            return;
        GuardadoPartida.GuardarEstado(nivelDelAltar, Tipo, Id);
        EstadoActual = Estado.Listo;
        TiempoRestante = 0f;
        alDesbloquear?.Invoke();
    }

    public bool IntentarActivar()
    {
        if (!isActiveAndEnabled || EstadoActual != Estado.Listo || vida.EstaMuerto || Time.timeScale <= 0f)
            return false;
        if (movimiento != null && !movimiento.isActiveAndEnabled)
            return false;
        if (combate != null && (!combate.isActiveAndEnabled || combate.EstaAtacando))
            return false;
        if (animador != null && (animador.GetBool("muerto") || animador.GetBool("recibeDanio")))
            return false;

        TiempoRestante = Mathf.Max(.1f, duracion);
        EstadoActual = Estado.Activo;
        if (audioEfectos != null && sonidoActivacion != null)
            audioEfectos.PlayOneShot(sonidoActivacion);
        alActivar?.Invoke();
        return true;
    }

    private void AlMorir() => TerminarEfecto();

    private void TerminarEfecto()
    {
        if (EstadoActual != Estado.Activo)
            return;
        EstadoActual = Estado.Recargando;
        TiempoRestante = Mathf.Max(.1f, recarga);
        alTerminar?.Invoke();
    }

#if UNITY_EDITOR
    [ContextMenu("Probar Fulgor sin guardar (solo Play)")]
    private void ProbarEnEditor()
    {
        if (Application.isPlaying && EstadoActual == Estado.Bloqueado)
        {
            EstadoActual = Estado.Listo;
            TiempoRestante = 0f;
        }
    }
#endif
}
