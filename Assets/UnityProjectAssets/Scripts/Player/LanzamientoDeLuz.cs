using UnityEngine;

[RequireComponent(typeof(PlayerController), typeof(PlayerCombat))]
[RequireComponent(typeof(Animator), typeof(CargasLuz))]
public class LanzamientoDeLuz : MonoBehaviour
{
    [SerializeField] private BolaDeLuz prefabBola;
    [SerializeField] private Transform puntoLanzamiento;
    [SerializeField, Min(0f)] private float intervalo = 0.45f;
    [SerializeField] private CargasLuz cargasLuz;
    [Header("Sonido")]
    [SerializeField] private AudioSource audioLanzamiento;

    public bool Desbloqueado =>
        cargasLuz != null && cargasLuz.Desbloqueada;

    private PlayerController movimiento;
    private PlayerCombat combate;
    private Animator animador;
    private FulgorGuardian fulgor;

    private float proximoDisparo;
    private bool disparoPendiente;

    private void Awake()
    {
        movimiento = GetComponent<PlayerController>();
        combate = GetComponent<PlayerCombat>();
        animador = GetComponent<Animator>();
        fulgor = GetComponent<FulgorGuardian>();

        if (cargasLuz == null)
            cargasLuz = GetComponent<CargasLuz>();
    }

    // Conserva este método para otros scripts que lo utilicen.
    public void Desbloquear()
    {
        cargasLuz.Desbloquear();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        // Cancela un lanzamiento interrumpido por daño o muerte.
        if (!movimiento.isActiveAndEnabled ||
            !combate.isActiveAndEnabled)
        {
            disparoPendiente = false;
            animador.ResetTrigger("LanzarLuz");
            return;
        }

        if (!cargasLuz.PuedeDisparar ||
            combate.EstaAtacando ||
            !movimiento.EnSuelo ||
            Time.time < proximoDisparo ||
            prefabBola == null ||
            puntoLanzamiento == null ||
            !Input.GetKeyDown(KeyCode.F))
        {
            return;
        }

        disparoPendiente = true;
        animador.SetTrigger("LanzarLuz");
        proximoDisparo = Time.time + intervalo;
    }

    // Evento de animación en el fotograma donde sale la bola.
    public void DispararBola()
    {
        if (!isActiveAndEnabled ||
            !disparoPendiente ||
            Time.timeScale == 0f)
        {
            return;
        }

        // Evita generar varias bolas por eventos repetidos.
        disparoPendiente = false;

        if (!movimiento.isActiveAndEnabled ||
            !combate.isActiveAndEnabled ||
            combate.EstaAtacando ||
            prefabBola == null ||
            puntoLanzamiento == null)
        {
            return;
        }

        if (!cargasLuz.IntentarGastar())
            return;

        Vector2 direccion = movimiento.MirandoDerecha
            ? Vector2.right
            : Vector2.left;

        BolaDeLuz bola = Instantiate(
            prefabBola,
            puntoLanzamiento.position,
            Quaternion.identity
        );

        bola.Lanzar(direccion, transform.position,
            fulgor != null ? fulgor.MultiplicadorDanio : 1f,
            fulgor != null ? fulgor.MultiplicadorIluminacion : 1f);
        if (audioLanzamiento != null && audioLanzamiento.clip != null)
        {
            audioLanzamiento.PlayOneShot(audioLanzamiento.clip);
        }
    }

    private void OnDisable()
    {
        disparoPendiente = false;

        if (animador != null)
            animador.ResetTrigger("LanzarLuz");
    }
}