using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public sealed class GuardianRaiz : MonoBehaviour, IReceptorDanio
{
    public enum Estado
    {
        Reposo, Avance, PrepararMaza, Maza, Raices, PrepararEmbestida, Embestida,
        Choque, Vulnerable, Levantarse, Recuperacion, Muriendo, Derrotado
    }

    [Serializable]
    private class Ritmo
    {
        [Min(0.1f)] public float velocidad = 2f;
        [Min(0.1f)] public float descanso = .8f;
    }

    [Header("Vida y núcleo")]
    [SerializeField, Min(1f)] private float vidaMaxima = 19f;
    [SerializeField, Range(0.05f, 1f)] private float multiplicadorCuerpo = .5f;
    [SerializeField, Min(.1f)] private float duracionVulnerable = 3f;
    [SerializeField] private float alturaPiso;
    [SerializeField] private BoxCollider2D cuerpoVulnerable;
    [SerializeField] private BoxCollider2D nucleo;
    [SerializeField] private SpriteRenderer indicadorNucleo;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private AudioGuardianRaiz audioJefe;

    [Header("Ritmo de las fases")]
    [SerializeField] private Ritmo primeraFase = new();
    [SerializeField] private Ritmo segundaFase = new() { velocidad = 2.65f, descanso = .57f };
    [SerializeField, Min(.1f)] private float tiempoAvance = 1.22f;
    [SerializeField, Min(0f)] private float distanciaPare = 1.45f;
    [SerializeField, Range(1, 4)] private int ataquesAntesDeEmbestir = 2;

    [Header("Partículas de segunda fase")]
    [SerializeField] private ParticleSystem particulasCorrupcion;

    [Header("Golpe de maza")]
    [SerializeField, Min(.1f)] private float alcanceMaza = 2.8f;
    [SerializeField, Min(.1f)] private float avisoMaza = .625f;
    [SerializeField, Min(.02f)] private float ventanaMaza = .13f;
    [SerializeField, Min(.1f)] private float duracionMaza = .875f;
    [SerializeField] private Vector2 zonaMaza = new Vector2(1.55f, .80f);
    [SerializeField] private Vector2 centroMaza = new Vector2(1.23f, .52f);
    [SerializeField, Min(1)] private int danioMaza = 1;
    [SerializeField] private Vector2 retrocesoMaza = new Vector2(5.5f, 2.8f);

    [Header("Raíces emergentes")]
    [SerializeField, Min(0f)] private float prepararRaices = .30f;
    [SerializeField, Min(.1f)] private float intervaloRaices = .40f;
    [SerializeField, Min(.1f)] private float avisoRaiz = .82f;
    [SerializeField, Min(.1f)] private float tiempoRaizActiva = .34f;
    [SerializeField, Min(.1f)] private float tiempoRetiradaRaiz = .20f;
    [SerializeField, Min(.1f)] private float separacionDeTandas = .25f;
    [SerializeField, Min(1)] private int danioRaiz = 1;
    [SerializeField] private Vector2 retrocesoRaiz = new Vector2(4.2f, 3.7f);

    [Header("Embestida")]
    [SerializeField] private Transform choqueIzquierdo;
    [SerializeField] private Transform choqueDerecho;
    [SerializeField, Min(.1f)] private float avisoEmbestida = .8f;
    [SerializeField, Min(.1f)] private float velocidadEmbestida = 9.1f;
    [SerializeField, Min(.1f)] private float tiempoMaximoEmbestida = 2.7f;
    [SerializeField, Min(.1f)] private float duracionChoque = .4f;
    [SerializeField, Min(.1f)] private float duracionReaccionNucleo = .333f;
    [SerializeField, Min(.1f)] private float duracionLevantarse = .667f;
    [SerializeField] private Vector2 zonaEmbestida = new Vector2(1.95f, .85f);
    [SerializeField] private Vector2 centroEmbestida = new Vector2(.48f, .48f);
    [SerializeField, Min(1)] private int danioEmbestida = 1;
    [SerializeField] private Vector2 retrocesoEmbestida = new Vector2(7f, 2.35f);
    [SerializeField, Min(.1f)] private float duracionMuerte = .8f;

    public Estado EstadoActual { get; private set; }
    public float VidaActual { get; private set; }
    public float VidaMaxima => Mathf.Max(1f, vidaMaxima);
    public bool EnSegundaFase { get; private set; }
    public bool NucleoExpuesto => EstadoActual == Estado.Vulnerable;
    public bool EnEmbestida => EstadoActual == Estado.Embestida;
    public Bounds LimitesCuerpo => cuerpoVulnerable.bounds;

    private Rigidbody2D cuerpo;
    private Animator animador;
    private ArenaGuardian arena;
    private Vector2 posicionInicial;
    private Vector2 centroCuerpo;
    private Vector2 tallaCuerpo;
    private Color colorOriginal;
    private float tiempoEstado;
    private float instanteSiguienteRaiz;
    private float destinoEmbestida;
    private float instanteHerida;
    private float finReaccionNucleo;
    private bool reaccionMostrada;
    private int direccion = -1;
    private int ataquesDesdeEmbestida;
    private int raicesSoltadas;
    private int tanda;
    private bool golpeAplicado;
    private bool alternarRaices;
    private bool activo;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        animador = GetComponent<Animator>();
        posicionInicial = cuerpo.position;
        centroCuerpo = cuerpoVulnerable.offset;
        tallaCuerpo = cuerpoVulnerable.size;
        colorOriginal = visual.color;
    }

    public void Reiniciar(ArenaGuardian controlador)
    {
        arena = controlador;
        activo = false;
        animador.speed = 1;
        cuerpo.position = posicionInicial;
        transform.position = new Vector3(posicionInicial.x, posicionInicial.y, transform.position.z);
        VidaActual = VidaMaxima;
        EnSegundaFase = false;
        DetenerCorrupcion();
        ataquesDesdeEmbestida = 0;
        alternarRaices = false;
        instanteHerida = 0;
        visual.color = colorOriginal;
        Orientar(-1);
        RestaurarCuerpo();
        cuerpoVulnerable.enabled = false;
        MostrarNucleo(false);
        audioJefe?.ReiniciarIntento();
        Cambiar(Estado.Reposo, "idle_J");
    }

    public void Iniciar()
    {
        activo = true;
        cuerpoVulnerable.enabled = true;
        Cambiar(Estado.Reposo, "idle_J");
    }

    public void MostrarDerrotado(ArenaGuardian controlador)
    {
        Reiniciar(controlador);
        VidaActual = 0;
        audioJefe?.RestaurarDerrotado();
        animador.speed = 0;
        Cambiar(Estado.Derrotado, "Muerte_J", .999f);
    }

    private void FixedUpdate()
    {
        if (!activo || Time.timeScale <= 0f)
            return;

        tiempoEstado += Time.fixedDeltaTime;
        if (instanteHerida > 0 && Time.time >= instanteHerida)
        {
            visual.color = colorOriginal;
            instanteHerida = 0;
        }

        switch (EstadoActual)
        {
            case Estado.Reposo:
            case Estado.Recuperacion:
                if (tiempoEstado >= (EnSegundaFase ? segundaFase : primeraFase).descanso)
                    EmpezarAvance();
                break;
            case Estado.Avance:
                Avanzar();
                break;
            case Estado.PrepararMaza:
                if (tiempoEstado >= avisoMaza)
                {
                    // El clip sigue desde el fotograma del contacto.
                    EstadoActual = Estado.Maza;
                    ProbarMaza();
                }
                break;
            case Estado.Maza:
                if (tiempoEstado <= avisoMaza + ventanaMaza)
                    ProbarMaza();
                if (tiempoEstado >= Mathf.Max(duracionMaza, avisoMaza + ventanaMaza))
                    Recuperar();
                break;
            case Estado.Raices:
                ActualizarRaices();
                break;
            case Estado.PrepararEmbestida:
                if (tiempoEstado >= avisoEmbestida)
                    Cambiar(Estado.Embestida, "Embestida_J");
                break;
            case Estado.Embestida:
                Correr();
                break;
            case Estado.Choque:
                if (tiempoEstado >= duracionChoque)
                    AbrirNucleo();
                break;
            case Estado.Vulnerable:
                if (finReaccionNucleo > 0f && tiempoEstado >= finReaccionNucleo)
                {
                    finReaccionNucleo = 0f;
                    animador.Play(Hash("Aturdido_J"), 0, 0f);
                }
                if (tiempoEstado >= duracionVulnerable)
                {
                    MostrarNucleo(false);
                    RestaurarCuerpo();
                    audioJefe?.NucleoCerrado();
                    Cambiar(Estado.Levantarse, "Recuperacion_j");
                }
                break;
            case Estado.Levantarse:
                if (tiempoEstado >= duracionLevantarse)
                    Recuperar();
                break;
            case Estado.Muriendo:
                if (tiempoEstado >= duracionMuerte)
                {
                    activo = false;
                    EstadoActual = Estado.Derrotado;
                    arena.MuerteTerminada();
                }
                break;
        }
    }

    private void EmpezarAvance()
    {
        if (!EnSegundaFase && VidaActual <= VidaMaxima * .5f)
        {
            EnSegundaFase = true;
            audioJefe?.SegundaFaseIniciada();
            if (particulasCorrupcion != null)
                particulasCorrupcion.Play(true);
            arena.SegundaFaseIniciada();
        }

        Orientar(arena.Jugador.position.x < cuerpo.position.x ? -1 : 1);
        Cambiar(Estado.Avance, "caminar_J");
    }

    private void Avanzar()
    {
        float distancia = arena.Jugador.position.x - cuerpo.position.x;
        if (tiempoEstado < tiempoAvance && Mathf.Abs(distancia) > distanciaPare)
        {
            Orientar(distancia < 0f ? -1 : 1);
            float velocidad = (EnSegundaFase ? segundaFase : primeraFase).velocidad;
            Mover(cuerpo.position.x + direccion * velocidad * Time.fixedDeltaTime);
            return;
        }

        Orientar(distancia < 0f ? -1 : 1);
        golpeAplicado = false;
        if (ataquesDesdeEmbestida >= ataquesAntesDeEmbestir)
        {
            ataquesDesdeEmbestida = 0;
            if (Mathf.Abs(Extremo(direccion) - cuerpo.position.x) < 2.7f)
                Orientar(-direccion);
            destinoEmbestida = Extremo(direccion);
            Cambiar(Estado.PrepararEmbestida, "avisoEmbestida_J");
            return;
        }

        ataquesDesdeEmbestida++;
        if (!alternarRaices && Mathf.Abs(distancia) <= alcanceMaza)
        {
            alternarRaices = true;
            Cambiar(Estado.PrepararMaza, "GolpeSuelo");
        }
        else
        {
            alternarRaices = false;
            tanda = 0;
            raicesSoltadas = 0;
            instanteSiguienteRaiz = prepararRaices;
            Cambiar(Estado.Raices, "atkRaices_J");
        }
    }

    private void ProbarMaza() => ProbarGolpe(centroMaza, zonaMaza, danioMaza, retrocesoMaza);

    private void ActualizarRaices()
    {
        if (tiempoEstado < instanteSiguienteRaiz)
            return;

        if (raicesSoltadas < 3)
        {
            arena.CrearRaiz(avisoRaiz, tiempoRaizActiva, tiempoRetiradaRaiz, danioRaiz, retrocesoRaiz);
            raicesSoltadas++;
            instanteSiguienteRaiz = tiempoEstado + (raicesSoltadas == 3
                ? avisoRaiz + tiempoRaizActiva + tiempoRetiradaRaiz + separacionDeTandas
                : intervaloRaices);
            return;
        }

        if (EnSegundaFase && tanda == 0)
        {
            tanda++;
            raicesSoltadas = 0;
            instanteSiguienteRaiz = tiempoEstado + prepararRaices;
            animador.Play(Hash("atkRaices_J"), 0, 0);
        }
        else
            Recuperar();
    }

    private void Correr()
    {
        float siguiente = Mathf.MoveTowards(cuerpo.position.x, destinoEmbestida, velocidadEmbestida * Time.fixedDeltaTime);
        Mover(siguiente);
        ProbarGolpe(centroEmbestida, zonaEmbestida, danioEmbestida, retrocesoEmbestida);
        if (!activo)
            return;
        if (Mathf.Abs(siguiente - destinoEmbestida) < .01f || tiempoEstado >= tiempoMaximoEmbestida)
        {
            audioJefe?.DetenerEmbestida();
            Cambiar(Estado.Choque, "Choque_J");
        }
    }

    private void ProbarGolpe(Vector2 desplazamiento, Vector2 talla, int dano, Vector2 impulso)
    {
        if (golpeAplicado)
            return;
        var centro = new Vector2(cuerpo.position.x, alturaPiso) + new Vector2(desplazamiento.x * direccion, desplazamiento.y);
        if (arena.HerirJugador(centro, talla, dano, cuerpo.position, impulso))
            golpeAplicado = true;
    }

    private void AbrirNucleo()
    {
        // Durante la rodilla, la zona superior sigue siendo cuerpo y la trayectoria baja llega al núcleo.
        float altura = tallaCuerpo.y * .17f;
        cuerpoVulnerable.size = new Vector2(tallaCuerpo.x, altura);
        cuerpoVulnerable.offset = new Vector2(centroCuerpo.x, centroCuerpo.y + (tallaCuerpo.y - altura) * .5f);
        reaccionMostrada = false;
        finReaccionNucleo = 0f;
        Cambiar(Estado.Vulnerable, "Aturdido_J");
        MostrarNucleo(true);
        audioJefe?.NucleoAbierto();
    }

    private void MostrarNucleo(bool visible)
    {
        nucleo.enabled = visible;
        if (indicadorNucleo != null)
            indicadorNucleo.enabled = visible;
    }

    private void RestaurarCuerpo()
    {
        cuerpoVulnerable.size = tallaCuerpo;
        cuerpoVulnerable.offset = centroCuerpo;
    }

    public int PrioridadImpacto(Collider2D zona) => NucleoExpuesto && zona == nucleo ? 1 : 0;

    public void RecibirImpacto(int cantidad, Vector2 origen, Collider2D zona)
    {
        if (!activo || !arena.PermiteDanioAlJefe || cantidad <= 0 || VidaActual <= 0)
            return;

        bool enNucleo = PrioridadImpacto(zona) > 0;
        float dano = enNucleo ? cantidad : cantidad * multiplicadorCuerpo;
        VidaActual = Mathf.Max(0, VidaActual - dano);
        arena.VidaActualizada();
        if (VidaActual <= 0)
        {
            audioJefe?.DetenerEmbestida();
            DetenerCorrupcion();
            MostrarNucleo(false);
            cuerpoVulnerable.enabled = false;
            visual.color = colorOriginal;
            instanteHerida = 0;
            Cambiar(Estado.Muriendo, "Muerte_J");
            arena.MuerteIniciada();
            return;
        }

        if (enNucleo && !reaccionMostrada && duracionVulnerable - tiempoEstado > duracionReaccionNucleo)
        {
            reaccionMostrada = true;
            finReaccionNucleo = tiempoEstado + duracionReaccionNucleo;
            animador.Play(Hash("Dañonucleo_J"), 0, 0f);
        }

        audioJefe?.DanioConfirmado(arena.NuevoId());
        visual.color = new Color(1f, .69f, .8f, colorOriginal.a);
        instanteHerida = Time.time + .12f;
    }

    private void DetenerCorrupcion()
    {
        if (particulasCorrupcion != null)
            particulasCorrupcion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDisable() => DetenerCorrupcion();

    private void Recuperar() => Cambiar(Estado.Recuperacion, "idle_J");

    private float Extremo(int sentido) => sentido < 0 ? choqueIzquierdo.position.x : choqueDerecho.position.x;

    private void Mover(float x) =>
        cuerpo.MovePosition(new Vector2(Mathf.Clamp(x, choqueIzquierdo.position.x, choqueDerecho.position.x),
            posicionInicial.y));

    private void Orientar(int sentido)
    {
        direccion = sentido;
        // Los sprites del proyecto miran hacia la izquierda en su orientación original.
        visual.flipX = sentido > 0;
        if (indicadorNucleo != null)
        {
            Transform brillo = indicadorNucleo.transform;
            Vector3 posicion = brillo.localPosition;
            posicion.x = Mathf.Abs(posicion.x) * sentido;
            brillo.localPosition = posicion;
        }
    }

    private void Cambiar(Estado estado, string animacion, float inicio = 0f)
    {
        EstadoActual = estado;
        tiempoEstado = 0;
        animador.Play(Hash(animacion), 0, inicio);
    }

    private static int Hash(string animacion) => Animator.StringToHash("Base Layer." + animacion);
}

