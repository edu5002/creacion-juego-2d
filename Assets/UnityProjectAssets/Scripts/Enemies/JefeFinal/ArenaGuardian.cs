using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ArenaGuardian : MonoBehaviour
{
    private enum Estado { Espera, Combate, MuerteJefe, CristalesFinales, Completo }
    private enum TipoCristal { Luz, Vida }

    private sealed class Caida
    {
        public TipoCristal tipo;
        public int id;
        public Vector2 suelo;
        public SpriteRenderer aviso;
        public GameObject cristal;
        public Collider2D[] captadores;
        public bool[] captadoresIniciales;
        public float restante;
    }

    public static readonly string[] CristalesDeVictoria =
    {
        "nivel3_guardian_cristal_izquierdo",
        "nivel3_guardian_cristal_central",
        "nivel3_guardian_cristal_derecho"
    };

    private const string TipoProgreso = "nivel3_final";
    private const string IdJefe = "guardian_raiz_derrotado";
    private const string IdVictoria = "manantial_restaurado";

    [Header("Presencias y puertas")]
    [SerializeField] private PlayerVida jugador;
    [SerializeField] private Collider2D figuraJugador;
    [SerializeField] private GuardianRaiz guardian;
    [SerializeField] private AudioArenaGuardian audioArena;
    [SerializeField] private GameObject puertaEntrada;
    [SerializeField] private GameObject puertaFinal;
    [SerializeField] private SalidaNivel salida;
    [SerializeField] private Transform umbralEntrada;
    [SerializeField] private Transform sueloRaicesIzquierda;
    [SerializeField] private Transform sueloRaicesDerecha;

    [Header("Cámara y HUD")]
    [SerializeField] private CamaraSeguimiento seguimiento;
    [SerializeField] private Transform limiteNivelInferior;
    [SerializeField] private Transform limiteNivelSuperior;
    [SerializeField] private Transform limiteArenaInferior;
    [SerializeField] private Transform limiteArenaSuperior;
    [SerializeField] private GameObject hudVida;
    [SerializeField] private Image rellenoVida;
    [SerializeField] private CristalesNivel contador;

    [Header("Temblor de segunda fase")]
    [SerializeField, Min(0f)] private float duracionTemblorSegundaFase = .35f;
    [SerializeField, Min(0f)] private float intensidadTemblorSegundaFase = .06f;

    [Header("Prefabs y puntos de aparición")]
    [SerializeField] private RaizGuardian prefabRaiz;
    [SerializeField] private CristalCargasLuz prefabRecarga;
    [SerializeField] private CristalVida prefabCuracion;
    [SerializeField] private CristalLuz prefabColeccionable;
    [SerializeField] private Transform[] puntosDeCaida;
    [SerializeField] private Transform[] puntosFinales;
    [SerializeField] private Transform puntoRecargaPrevia;
    [SerializeField] private Transform puntoCuracionPrevia;
    [SerializeField] private Transform efectos;
    [SerializeField] private Transform preparacion;
    [SerializeField] private Transform recompensa;
    [SerializeField] private Sprite marcaCaida;
    [SerializeField] private Material materialAvisos;

    [Header("Reinicio manual del jefe")]
    [SerializeField] private Transform puntoReinicioPrueba;

    [Header("Cristales durante el combate")]
    [SerializeField, Min(.1f)] private float frecuenciaRecarga = 12f;
    [SerializeField, Min(1)] private int maximoRecargas = 2;
    [SerializeField, Min(1)] private int cargasPorCristal = 2;
    [SerializeField, Range(0f, 1f)] private float umbralCuracionUno = .70f;
    [SerializeField, Range(0f, 1f)] private float umbralCuracionDos = .35f;
    [SerializeField, Min(.1f)] private float avisoAntesDeCaer = .56f;
    [SerializeField, Min(.1f)] private float alturaDeCaida = 3.1f;
    [SerializeField, Min(.1f)] private float velocidadDeCaida = 5f;
    [SerializeField, Min(.1f)] private float distanciaSeguraDeCaida = 1.45f;

#if UNITY_EDITOR
    [Header("Pruebas del Editor")]
    [SerializeField, Tooltip("Al iniciar Nivel3 con una partida vacía, desbloquea Bola de Luz durante esta ejecución.")]
    private bool iniciarConBolaDeLuz;
#endif

    public Transform Jugador => jugador.transform;
    public bool EnCombate => estado == Estado.Combate;
    public bool PermiteDanioAlJefe => EnCombate && !jugador.EstaMuerto && Time.timeScale > 0;

    private readonly List<GameObject> recargasActivas = new();
    private Estado estado;
    private Caida caida;
    private Camera camara;
    private float tamañoNormal;
    private float siguienteRecarga;
    private int ids;
    private int curacionesPendientes;
    private int cursorCaida;
    private bool curacionUno;
    private bool curacionDos;
    private bool esperabaReaparicion;

    private string Nivel => gameObject.scene.name;

    private void Start()
    {
        camara = seguimiento.GetComponent<Camera>();
        tamañoNormal = camara.orthographicSize;
#if UNITY_EDITOR
        if (iniciarConBolaDeLuz && jugador.TryGetComponent(out CargasLuz cargas))
            cargas.DesbloquearParaPruebas();
#endif
        // CamaraSeguimiento inicializa su profundidad y encuadre en su propio Start.
        if (GuardadoPartida.EstadoConseguido(Nivel, TipoProgreso, IdJefe))
        {
            guardian.MostrarDerrotado(this);
            PrepararEscenaTrasLaMuerte(false);
        }
        else
            ReiniciarIntento();
    }

    private void OnEnable()
    {
        if (jugador != null)
            jugador.AlMorir += AlMorirJugador;
    }

    private void OnDisable()
    {
        if (jugador != null)
            jugador.AlMorir -= AlMorirJugador;
    }

    private void Update()
    {
        if (jugador.EstaMuerto || Time.timeScale <= 0f)
            return;

        if (esperabaReaparicion)
        {
            esperabaReaparicion = false;
            if (estado == Estado.Espera)
                PrepararCristalesPrevios();
        }

        switch (estado)
        {
            case Estado.Espera:
                if (figuraJugador.bounds.min.x > umbralEntrada.position.x &&
                    figuraJugador.bounds.max.x < puertaFinal.transform.position.x &&
                    figuraJugador.bounds.min.y < umbralEntrada.position.y + 2f)
                    IniciarCombate();
                break;
            case Estado.Combate:
                ActualizarCaidas();
                break;
            case Estado.CristalesFinales:
                if (ContarFinales() == CristalesDeVictoria.Length)
                    Completar(true);
                break;
        }
    }

    public int NuevoId() => ++ids;

    private void IniciarCombate()
    {
        estado = Estado.Combate;
        siguienteRecarga = Time.time + frecuenciaRecarga;
        puertaEntrada.SetActive(true);
        puertaFinal.SetActive(true);
        hudVida.SetActive(true);
        rellenoVida.fillAmount = 1;
        float ancho = limiteArenaSuperior.position.x - limiteArenaInferior.position.x;
        camara.orthographicSize = Mathf.Max(tamañoNormal, ancho / (2 * camara.aspect));
        seguimiento.CambiarLimites(limiteArenaInferior, limiteArenaSuperior);
        audioArena?.PuertaCerrada(puertaEntrada.transform.position);
        audioArena?.CombateIniciado();
        guardian.Iniciar();
    }

#if UNITY_EDITOR
    [ContextMenu("Reiniciar combate del jefe")]
    private void ReiniciarCombateDelJefe()
    {
        if (!Application.isPlaying ||
            camara == null ||
            jugador.EstaMuerto ||
            Time.timeScale <= 0f)
        {
            Debug.Log(
                "Usa esta opción en Play, sin pausa y con Elián vivo.",
                this);
            return;
        }

        if (puntoReinicioPrueba == null)
        {
            Debug.LogWarning(
                "Asigna el punto de reinicio previo al jefe.",
                this);
            return;
        }

        GuardadoPartida.ReiniciarProgresoJefe(
            Nivel,
            TipoProgreso,
            IdJefe,
            IdVictoria,
            CristalesDeVictoria);

        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();

        Vector3 destino = puntoReinicioPrueba.position;
        destino.z = jugador.transform.position.z;

        jugador.transform.position = destino;
        rb.position = new Vector2(destino.x, destino.y);
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        Physics2D.SyncTransforms();

        esperabaReaparicion = false;

        ReiniciarIntento();
        RestaurarCamara();

        jugador.RecuperarVida(jugador.vidaMaxima);
        contador.ActualizarTexto();
        seguimiento.RecolocarEnJugador();

        Debug.Log(
            "Jefe y recompensas reiniciados. " +
            "Habilidad, cargas y checkpoint conservados.",
            this);
    }
#endif

    private void ReiniciarIntento()
    {
        estado = Estado.Espera;
        LimpiezaDeAtaque();
        LimpiarHijos(preparacion);
        LimpiarHijos(recompensa);
        siguienteRecarga = 0f;
        ids = 0;
        curacionUno = curacionDos = false;
        curacionesPendientes = 0;
        cursorCaida = 0;
        puertaEntrada.SetActive(false);
        // Si Elián ya cruzó la salida, puede volver a entrar a la arena.
        puertaFinal.SetActive(figuraJugador.bounds.max.x < puertaFinal.transform.position.x);
        salida.gameObject.SetActive(false);
        hudVida.SetActive(false);
        audioArena?.ReiniciarIntento();
        guardian.Reiniciar(this);
        if (!jugador.EstaMuerto)
            PrepararCristalesPrevios();
    }

    private void AlMorirJugador()
    {
        esperabaReaparicion = true;
        if (estado == Estado.Combate || estado == Estado.MuerteJefe || estado == Estado.Espera)
            ReiniciarIntento();

        RestaurarCamara();
    }

    private void RestaurarCamara()
    {
        camara.orthographicSize = tamañoNormal;
        seguimiento.CambiarLimites(limiteNivelInferior, limiteNivelSuperior);
    }

    public void SegundaFaseIniciada()
    {
        if (EnCombate && seguimiento != null)
            seguimiento.SacudirEnArena(duracionTemblorSegundaFase, intensidadTemblorSegundaFase);
    }

    public void VidaActualizada()
    {
        float proporcion = guardian.VidaActual / guardian.VidaMaxima;
        rellenoVida.fillAmount = proporcion;
        if (!curacionUno && proporcion <= umbralCuracionUno)
        {
            curacionUno = true;
            curacionesPendientes++;
        }
        if (!curacionDos && proporcion <= umbralCuracionDos)
        {
            curacionDos = true;
            curacionesPendientes++;
        }
    }

    public void MuerteIniciada()
    {
        estado = Estado.MuerteJefe;
        audioArena?.CombateTerminado();
        LimpiezaDeAtaque();
        curacionesPendientes = 0;
    }

    public void MuerteTerminada()
    {
        if (estado != Estado.MuerteJefe)
            return;

        GuardadoPartida.GuardarEstado(Nivel, TipoProgreso, IdJefe);
        PrepararEscenaTrasLaMuerte(true);
    }

    private void PrepararEscenaTrasLaMuerte(bool durantePartida)
    {
        estado = Estado.CristalesFinales;
        puertaEntrada.SetActive(false);
        puertaFinal.SetActive(true);
        salida.gameObject.SetActive(false);
        hudVida.SetActive(false);

        if (durantePartida)
        {
            RestaurarCamara();
            audioArena?.PuertaAbierta(puertaEntrada.transform.position);
        }

        int aparecidos = 0;
        for (int i = 0; i < CristalesDeVictoria.Length; i++)
        {
            string id = CristalesDeVictoria[i];
            if (GuardadoPartida.CristalRecogido(Nivel, id))
                continue;

            CristalLuz cristal = Instantiate(prefabColeccionable, puntosFinales[i].position,
                Quaternion.identity, recompensa);
            cristal.idCristal = id;
            cristal.controlCristales = contador;
            aparecidos++;
        }

        if (durantePartida && aparecidos > 0)
            audioArena?.CristalesFinalesAparecidos(puntosFinales[1].position);
        if (aparecidos == 0)
            Completar(false);
    }

    private void Completar(bool durantePartida)
    {
        estado = Estado.Completo;
        puertaFinal.SetActive(false);
        salida.gameObject.SetActive(true);
        if (!GuardadoPartida.EstadoConseguido(Nivel, TipoProgreso, IdVictoria))
        {
            GuardadoPartida.GuardarEstado(Nivel, TipoProgreso, IdVictoria);
            if (durantePartida)
                audioArena?.VictoriaConfirmada();
        }
    }

    private int ContarFinales()
    {
        int total = 0;
        foreach (string id in CristalesDeVictoria)
            if (GuardadoPartida.CristalRecogido(Nivel, id))
                total++;
        return total;
    }

    private void PrepararCristalesPrevios()
    {
        InstanciarRecarga(puntoRecargaPrevia.position, preparacion, jugador.GetComponent<CargasLuz>().CapacidadMaxima);
        CristalVida cura = Instantiate(prefabCuracion, puntoCuracionPrevia.position, Quaternion.identity, preparacion);
        cura.cantidadCuracion = 2;
    }

    private CristalCargasLuz InstanciarRecarga(Vector2 posicion, Transform padre, int cantidad)
    {
        var recarga = Instantiate(prefabRecarga, posicion, Quaternion.identity, padre);
        recarga.ConfigurarRecarga(cantidad);
        return recarga;
    }

    public void CrearRaiz(float aviso, float activa, float retirada, int danio, Vector2 impulso)
    {
        if (!PermiteDanioAlJefe)
            return;

        float x = Mathf.Clamp(Jugador.position.x, sueloRaicesIzquierda.position.x, sueloRaicesDerecha.position.x);
        RaizGuardian raiz = Instantiate(prefabRaiz, new Vector2(x, sueloRaicesIzquierda.position.y),
            Quaternion.identity, efectos);
        raiz.Preparar(this, audioArena, NuevoId(), aviso, activa, retirada, danio, impulso);
    }

    public bool HerirJugador(Vector2 centro, Vector2 talla, int danio, Vector2 origen, Vector2 impulso)
    {
        if (!PermiteDanioAlJefe)
            return false;

        Bounds figura = figuraJugador.bounds;
        if (Mathf.Abs(figura.center.x - centro.x) > figura.extents.x + talla.x * .5f ||
            Mathf.Abs(figura.center.y - centro.y) > figura.extents.y + talla.y * .5f)
            return false;

        int antes = jugador.VidaActual;
        jugador.RecibirDanio(danio, origen);
        if (jugador.VidaActual == antes)
            return false;
        if (!jugador.EstaMuerto)
        {
            float lado = Jugador.position.x >= origen.x ? 1 : -1;
            jugador.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(Mathf.Abs(impulso.x) * lado, impulso.y);
        }
        return true;
    }

    private void ActualizarCaidas()
    {
        if (guardian.EstadoActual == GuardianRaiz.Estado.PrepararEmbestida || guardian.EnEmbestida)
            return;

        if (caida != null)
        {
            ActualizarCaida();
            return;
        }

        recargasActivas.RemoveAll(o => o == null);
        if (curacionesPendientes > 0)
            ProgramarCaida(TipoCristal.Vida);
        else if (Time.time >= siguienteRecarga && recargasActivas.Count < maximoRecargas)
            ProgramarCaida(TipoCristal.Luz);
    }

    private bool Despejado(Vector2 punto) => Mathf.Abs(guardian.transform.position.x - punto.x) >=
        Mathf.Max(distanciaSeguraDeCaida, guardian.LimitesCuerpo.extents.x + .48f);

    private void ProgramarCaida(TipoCristal tipo)
    {
        for (int i = 0; i < puntosDeCaida.Length; i++)
        {
            Vector2 piso = puntosDeCaida[cursorCaida].position;
            cursorCaida = (cursorCaida + 1) % puntosDeCaida.Length;
            if (!Despejado(piso))
                continue;

            var marcador = new GameObject(tipo == TipoCristal.Vida ? "Aviso de cura" : "Aviso de recarga");
            marcador.transform.SetParent(efectos);
            marcador.transform.position = piso + Vector2.up * .14f;
            var visual = marcador.AddComponent<SpriteRenderer>();
            visual.sprite = marcaCaida;
            visual.sharedMaterial = materialAvisos;
            visual.sortingOrder = 14;
            visual.color = tipo == TipoCristal.Vida ? new Color(.95f, .32f, .57f) : new Color(.30f, .90f, 1f);
            marcador.transform.localScale = Vector3.one * .94f;
            caida = new Caida { tipo = tipo, id = NuevoId(), suelo = piso, aviso = visual, restante = avisoAntesDeCaer };
            audioArena?.AvisarCaidaCristal(caida.id, piso);
            return;
        }
    }

    private void ActualizarCaida()
    {
        Caida actual = caida;
        if (actual.cristal == null)
        {
            actual.restante -= Time.deltaTime;
            actual.aviso.transform.localScale = Vector3.one * (.80f + Mathf.PingPong(Time.time * 2.8f, .34f));
            if (actual.restante > 0 || !Despejado(actual.suelo))
                return;
            Soltar(actual);
        }

        Vector2 fin = actual.suelo + Vector2.up * .54f;
        actual.cristal.transform.position = Vector2.MoveTowards(actual.cristal.transform.position, fin,
            velocidadDeCaida * Time.deltaTime);
        if ((Vector2)actual.cristal.transform.position != fin)
            return;

        for (int i = 0; i < actual.captadores.Length; i++)
            actual.captadores[i].enabled = actual.captadoresIniciales[i];
        Destroy(actual.aviso.gameObject);
        audioArena?.CristalAterrizado(actual.id, fin);
        caida = null;
    }

    private void Soltar(Caida actual)
    {
        Vector2 origen = actual.suelo + Vector2.up * alturaDeCaida;
        if (actual.tipo == TipoCristal.Vida)
        {
            var vida = Instantiate(prefabCuracion, origen, Quaternion.identity, efectos);
            vida.cantidadCuracion = 1;
            curacionesPendientes--;
            actual.cristal = vida.gameObject;
        }
        else
        {
            actual.cristal = InstanciarRecarga(origen, efectos, cargasPorCristal).gameObject;
            siguienteRecarga = Time.time + frecuenciaRecarga;
            recargasActivas.Add(actual.cristal);
        }

        actual.captadores = actual.cristal.GetComponentsInChildren<Collider2D>();
        actual.captadoresIniciales = new bool[actual.captadores.Length];
        for (int i = 0; i < actual.captadores.Length; i++)
        {
            actual.captadoresIniciales[i] = actual.captadores[i].enabled;
            actual.captadores[i].enabled = false;
        }
    }

    private void LimpiezaDeAtaque()
    {
        caida = null;
        recargasActivas.Clear();
        LimpiarHijos(efectos);
    }

    private static void LimpiarHijos(Transform grupo)
    {
        for (int i = grupo.childCount - 1; i >= 0; i--)
        {
            GameObject hijo = grupo.GetChild(i).gameObject;
            hijo.SetActive(false);
            Destroy(hijo);
        }
    }
}

