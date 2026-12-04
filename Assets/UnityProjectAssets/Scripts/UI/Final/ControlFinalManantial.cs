using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ControlFinalManantial : MonoBehaviour
{
    private const string TipoProgreso = "nivel3_final";
    private const string AccesoFinal = "manantial_restaurado";
    private const string FinalVisto = "secuencia_final_vista";

    [Header("Jugador")]
    [SerializeField] private Transform jugador;
    [Tooltip("Arrastra los componentes de movimiento, ataque, lanzamiento, Fulgor y pausa. No arrastres el objeto entero.")]
    [SerializeField] private Behaviour[] controlesABloquear = new Behaviour[0];
    [SerializeField] private Animator animadorJugador;
    [Tooltip("Ruta exacta del estado de reposo, por ejemplo Base Layer.idle. Dejar vacío si no hace falta.")]
    [SerializeField] private string estadoReposo;
    [SerializeField] private GameObject[] hudAOcultar = new GameObject[0];

    [Header("Manantial en el escenario")]
    [SerializeField] private SpriteRenderer manantialApagado;
    [SerializeField] private SpriteRenderer manantialRestaurado;
    [SerializeField] private ParticleSystem particulasRestauracion;
    [SerializeField] private GameObject avisoInteraccion;

    [Header("Pantalla final (Canvas Groups)")]
    [SerializeField] private CanvasGroup fundidoNegro;
    [SerializeField] private CanvasGroup pantallaFinal;
    [SerializeField] private GameObject panelRelato;
    [SerializeField] private GameObject panelCreditos;
    [SerializeField] private GameObject botonesFinales;
    [SerializeField] private TMP_Text textoRelato;
    [SerializeField] private TMP_Text textoCreditos;

    [Header("Texto y duración")]
    [SerializeField, TextArea(4, 10)] private string relato =
        "Los fragmentos regresaron al Manantial, y su luz volvió a recorrer las raíces de Vhalmor.\n\n" +
        "Eliám había llegado hasta allí llevando apenas una chispa. Ahora, el mundo podía volver a encenderse.";
    [SerializeField, TextArea(4, 12)] private string creditos =
        "LA ÚLTIMA CHISPA\n\nUn juego creado por\nLuis Eduardo Cache Chi\nGael Jesus Trujeque Euan\n\nGracias por jugar";
    [SerializeField, Min(.1f)] private float duracionRestauracion = 3f;
    [SerializeField, Min(0f)] private float esperaManantial = 2f;
    [SerializeField, Min(.1f)] private float duracionFundido = 1.5f;
    [SerializeField, Min(0f)] private float segundosPorLetra = .045f;

    [Header("Audio opcional")]
    [SerializeField] private AudioSource sonidoRestauracion;
    [SerializeField] private AudioSource musicaFinal;
    [Tooltip("Música de nivel/combate que debe detenerse al restaurar. No incluyas aquí la música final.")]
    [SerializeField] private AudioSource[] musicaAnterior = new AudioSource[0];

    [Header("Botón volver al menú")]
    [SerializeField] private string escenaMenu = "MenuPrincipal";

    [Header("Eventos opcionales")]
    [SerializeField] private UnityEvent alEmpezarRestauracion;
    [SerializeField] private UnityEvent alRestaurarManantial;
    [SerializeField] private UnityEvent alMostrarFinal;

    public Transform Jugador => jugador;
    public bool SecuenciaEnCurso => bloqueado;

    private readonly List<(Behaviour componente, bool habilitado)> controlesPrevios = new();
    private readonly List<(GameObject objeto, bool activo)> hudPrevio = new();
    private Rigidbody2D cuerpo;
    private PlayerVida vidaJugador;
    private PlayerController movimientoJugador;
    private RigidbodyType2D tipoCuerpoPrevio;
    private Vector2 velocidadPrevia;
    private float giroPrevio;
    private bool cuerpoCapturado;
    private bool cursorPrevio;
    private CursorLockMode bloqueoCursorPrevio;
    private bool bloqueado;
    private bool enZona;
    private bool listoParaBotones;
    private bool cargandoMenu;
    private bool visto;
    private bool pruebaSinGuardar;
    private Coroutine secuencia;
    private Color colorApagado;
    private Color colorRestaurado;
    private string Nivel => gameObject.scene.name;

    private void Awake()
    {
        if (jugador != null)
        {
            cuerpo = jugador.GetComponent<Rigidbody2D>();
            vidaJugador = jugador.GetComponent<PlayerVida>();
            movimientoJugador = jugador.GetComponent<PlayerController>();
        }
        if (manantialApagado != null) colorApagado = manantialApagado.color;
        if (manantialRestaurado != null) colorRestaurado = manantialRestaurado.color;
        OcultarPantallas();
        if (particulasRestauracion != null)
            particulasRestauracion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Start()
    {
        visto = GuardadoPartida.EstadoConseguido(Nivel, TipoProgreso, FinalVisto);
        AplicarRestauracion(visto ? 1f : 0f);
        if (textoCreditos != null) textoCreditos.text = creditos;
    }

    private void Update()
    {
        bool disponible = enZona && !bloqueado && Time.timeScale > 0f && JugadorPuedeInteractuar() && AccesoPermitido();
        if (avisoInteraccion != null) avisoInteraccion.SetActive(disponible);
        if (disponible && Input.GetKeyDown(KeyCode.E)) ComenzarFinal();
    }

    private bool AccesoPermitido() =>
        GuardadoPartida.EstadoConseguido(Nivel, TipoProgreso, AccesoFinal);

    private bool JugadorPuedeInteractuar() =>
        vidaJugador != null && !vidaJugador.EstaMuerto &&
        (movimientoJugador == null || (movimientoJugador.isActiveAndEnabled && movimientoJugador.EnSuelo));

    public void EstablecerJugadorEnZona(bool presente) => enZona = presente;

    public void ComenzarFinal()
    {
        if (bloqueado || !enZona || Time.timeScale <= 0f || !JugadorPuedeInteractuar() || !AccesoPermitido()) return;
        if (!ReferenciasValidas()) return;
        pruebaSinGuardar = false;
        BloquearJugador();
        secuencia = StartCoroutine(ReproducirFinal());
    }

    private bool ReferenciasValidas()
    {
        if (jugador == null || manantialApagado == null || manantialRestaurado == null ||
            fundidoNegro == null || pantallaFinal == null || textoRelato == null || botonesFinales == null ||
            controlesABloquear == null || controlesABloquear.Length == 0)
        {
            Debug.LogError("Completa Jugador, controles, ambos sprites del Manantial, los Canvas Groups, Texto Relato y Botones Finales en ControlFinalManantial.", this);
            return false;
        }
        if (!fundidoNegro.gameObject.activeInHierarchy || !pantallaFinal.gameObject.activeInHierarchy)
        {
            Debug.LogError("FundidoNegro y PantallaFinal deben permanecer activos. El script los oculta con CanvasGroup.alpha.", this);
            return false;
        }
        return true;
    }

    private IEnumerator ReproducirFinal()
    {
        foreach (AudioSource audio in musicaAnterior)
            if (audio != null && audio != musicaFinal) audio.Stop();

        if (!visto)
        {
            alEmpezarRestauracion?.Invoke();
            if (sonidoRestauracion != null) sonidoRestauracion.Play();
            if (particulasRestauracion != null) particulasRestauracion.Play();
            float tiempo = 0f;
            while (tiempo < duracionRestauracion)
            {
                tiempo += Time.deltaTime;
                AplicarRestauracion(Mathf.SmoothStep(0f, 1f, tiempo / Mathf.Max(.1f, duracionRestauracion)));
                yield return null;
            }
            AplicarRestauracion(1f);
            alRestaurarManantial?.Invoke();
            yield return new WaitForSeconds(esperaManantial);
        }

        yield return Fundir(0f, 1f);
        if (panelRelato != null) panelRelato.SetActive(true);
        if (panelCreditos != null) panelCreditos.SetActive(false);
        botonesFinales.SetActive(false);
        pantallaFinal.alpha = 1f;
        pantallaFinal.interactable = true;
        pantallaFinal.blocksRaycasts = true;
        textoRelato.text = relato;
        textoRelato.maxVisibleCharacters = 0;
        textoRelato.ForceMeshUpdate();
        if (musicaFinal != null) musicaFinal.Play();
        yield return Fundir(1f, 0f);
        alMostrarFinal?.Invoke();

        int letras = textoRelato.textInfo.characterCount;
        float visibles = 0f;
        while (textoRelato.maxVisibleCharacters < letras && segundosPorLetra > 0f)
        {
            visibles += Time.deltaTime / segundosPorLetra;
            textoRelato.maxVisibleCharacters = Mathf.Min(letras, Mathf.FloorToInt(visibles));
            yield return null;
        }
        textoRelato.maxVisibleCharacters = int.MaxValue;

        // ArenaGuardian ya marca manantial_restaurado al recoger los cristales.
        // Esta entrada distinta significa que el jugador sí terminó la secuencia final.
        if (!pruebaSinGuardar)
        {
            GuardadoPartida.GuardarEstado(Nivel, TipoProgreso, FinalVisto);
            visto = true;
        }
        listoParaBotones = true;
        botonesFinales.SetActive(true);
        secuencia = null;
    }

    private IEnumerator Fundir(float desde, float hasta)
    {
        fundidoNegro.blocksRaycasts = true;
        float tiempo = 0f;
        while (tiempo < duracionFundido)
        {
            tiempo += Time.deltaTime;
            fundidoNegro.alpha = Mathf.Lerp(desde, hasta, tiempo / Mathf.Max(.1f, duracionFundido));
            yield return null;
        }
        fundidoNegro.alpha = hasta;
        fundidoNegro.blocksRaycasts = hasta > 0f;
    }

    private void AplicarRestauracion(float proporcion)
    {
        if (manantialApagado != null)
        {
            Color color = colorApagado;
            color.a = colorApagado.a * (1f - proporcion);
            manantialApagado.color = color;
        }
        if (manantialRestaurado != null)
        {
            Color color = colorRestaurado;
            color.a = colorRestaurado.a * proporcion;
            manantialRestaurado.color = color;
        }
    }

    private void BloquearJugador()
    {
        bloqueado = true;
        listoParaBotones = false;
        cursorPrevio = Cursor.visible;
        bloqueoCursorPrevio = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (avisoInteraccion != null) avisoInteraccion.SetActive(false);
        controlesPrevios.Clear();
        foreach (Behaviour control in controlesABloquear)
        {
            if (control == null || control == this || control is Animator) continue;
            if (controlesPrevios.Exists(c => c.componente == control)) continue;
            controlesPrevios.Add((control, control.enabled));
            control.enabled = false;
        }
        if (cuerpo != null)
        {
            cuerpoCapturado = true;
            tipoCuerpoPrevio = cuerpo.bodyType;
            velocidadPrevia = cuerpo.linearVelocity;
            giroPrevio = cuerpo.angularVelocity;
            cuerpo.linearVelocity = Vector2.zero;
            cuerpo.angularVelocity = 0f;
            cuerpo.bodyType = RigidbodyType2D.Kinematic;
        }
        if (animadorJugador != null && !string.IsNullOrWhiteSpace(estadoReposo))
        {
            int estado = Animator.StringToHash(estadoReposo);
            if (animadorJugador.HasState(0, estado)) animadorJugador.Play(estado, 0, 0f);
        }
        hudPrevio.Clear();
        foreach (GameObject objeto in hudAOcultar)
        {
            if (objeto == null || transform.IsChildOf(objeto.transform) ||
                pantallaFinal.transform.IsChildOf(objeto.transform) ||
                fundidoNegro.transform.IsChildOf(objeto.transform)) continue;
            if (hudPrevio.Exists(h => h.objeto == objeto)) continue;
            hudPrevio.Add((objeto, objeto.activeSelf));
            objeto.SetActive(false);
        }
    }

    public void MostrarCreditos()
    {
        if (!listoParaBotones || panelCreditos == null) return;
        if (panelRelato != null) panelRelato.SetActive(false);
        if (textoCreditos != null) textoCreditos.text = creditos;
        panelCreditos.SetActive(true);
    }

    public void VolverAlRelato()
    {
        if (!listoParaBotones) return;
        if (panelCreditos != null) panelCreditos.SetActive(false);
        if (panelRelato != null) panelRelato.SetActive(true);
    }

    public void VolverAlMenu()
    {
        if (!listoParaBotones || cargandoMenu) return;
        if (string.IsNullOrWhiteSpace(escenaMenu) || !Application.CanStreamedLevelBeLoaded(escenaMenu))
        {
            Debug.LogError("Escribe el nombre exacto de la escena del menú y añádela a la lista de escenas de la build.", this);
            return;
        }
        cargandoMenu = true;
        SceneManager.LoadSceneAsync(escenaMenu);
    }

    private void OcultarPantallas()
    {
        if (avisoInteraccion != null) avisoInteraccion.SetActive(false);
        if (fundidoNegro != null)
        {
            fundidoNegro.alpha = 0f;
            fundidoNegro.interactable = false;
            fundidoNegro.blocksRaycasts = false;
        }
        if (pantallaFinal != null)
        {
            pantallaFinal.alpha = 0f;
            pantallaFinal.interactable = false;
            pantallaFinal.blocksRaycasts = false;
        }
        if (panelCreditos != null) panelCreditos.SetActive(false);
        if (botonesFinales != null) botonesFinales.SetActive(false);
    }

    private void OnDisable()
    {
        if (secuencia != null) StopCoroutine(secuencia);
        secuencia = null;
        enZona = false;
        listoParaBotones = false;
        if (particulasRestauracion != null)
            particulasRestauracion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (sonidoRestauracion != null) sonidoRestauracion.Stop();
        if (musicaFinal != null) musicaFinal.Stop();
        if (bloqueado)
        {
            if (cuerpoCapturado && cuerpo != null)
            {
                cuerpo.bodyType = tipoCuerpoPrevio;
                cuerpo.linearVelocity = velocidadPrevia;
                cuerpo.angularVelocity = giroPrevio;
            }
            cuerpoCapturado = false;
            foreach (var previo in controlesPrevios)
                if (previo.componente != null) previo.componente.enabled = previo.habilitado;
            foreach (var previo in hudPrevio)
                if (previo.objeto != null) previo.objeto.SetActive(previo.activo);
            Cursor.lockState = bloqueoCursorPrevio;
            Cursor.visible = cursorPrevio;
        }
        controlesPrevios.Clear();
        hudPrevio.Clear();
        bloqueado = false;
        cargandoMenu = false;
        OcultarPantallas();
        AplicarRestauracion(visto ? 1f : 0f);
    }

#if UNITY_EDITOR
    [ContextMenu("Probar final sin guardar (solo Play)")]
    private void ProbarFinalEnEditor()
    {
        if (!Application.isPlaying || bloqueado || Time.timeScale <= 0f || !ReferenciasValidas()) return;
        Debug.Log("Prueba de Editor: ignora el acceso del jefe y no escribe progreso del final.", this);
        pruebaSinGuardar = true;
        BloquearJugador();
        secuencia = StartCoroutine(ReproducirFinal());
    }
#endif
}
