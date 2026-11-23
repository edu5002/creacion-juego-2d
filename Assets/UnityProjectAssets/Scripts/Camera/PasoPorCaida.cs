using System.Collections.Generic;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PasoPorCaida : MonoBehaviour
{
    [SerializeField] private Transform puntoLlegada;
    [SerializeField] private CamaraSeguimiento camaraSeguimiento;
    [SerializeField] private Transform limiteInferiorDestino;
    [SerializeField] private Transform limiteSuperiorDestino;

    [Header("Activacion")]
    [SerializeField] private bool soloAlCaer = true;
    [SerializeField] private bool requiereInteraccion;
    [SerializeField] private bool habilitado = true;
    [SerializeField] private GameObject textoAviso;

    [Header("Fundido existente de las puertas")]
    [SerializeField] private FundidoEntrada fundidoPuertas;

    private readonly HashSet<Collider2D> contactos = new HashSet<Collider2D>();
    private PlayerVida jugadorCerca;
    private bool esperandoFundido;
    private static float bloqueoHasta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarBloqueo()
    {
        bloqueoHasta = 0f;
    }

    private void Awake()
    {
        MostrarAviso(false);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        PlayerVida jugador = otro.GetComponentInParent<PlayerVida>();
        if (jugador == null)
            return;

        contactos.Add(otro);
        jugadorCerca = jugador;
        if (!requiereInteraccion)
            IntentarCruzar(jugador);
    }

    private void OnTriggerExit2D(Collider2D otro)
    {
        contactos.Remove(otro);
        if (contactos.Count == 0)
        {
            jugadorCerca = null;
            MostrarAviso(false);
        }
    }

    private void Update()
    {
        bool disponible = requiereInteraccion && PuedeCruzar(jugadorCerca);
        MostrarAviso(disponible);
        if (disponible && PulsarInteraccion())
            IntentarCruzar(jugadorCerca);
    }

    public void Habilitar(bool permitir)
    {
        habilitado = permitir;
        if (!permitir)
            MostrarAviso(false);
    }

    private bool PuedeCruzar(PlayerVida jugador)
    {
        if (!isActiveAndEnabled || !habilitado || esperandoFundido ||
            Time.timeScale <= 0f || Time.unscaledTime < bloqueoHasta ||
            jugador == null || jugador.EstaMuerto || puntoLlegada == null ||
            camaraSeguimiento == null || limiteInferiorDestino == null ||
            limiteSuperiorDestino == null ||
            (fundidoPuertas != null && fundidoPuertas.EnCurso))
        {
            return false;
        }

        Rigidbody2D cuerpo = jugador.GetComponent<Rigidbody2D>();
        return cuerpo != null && (!soloAlCaer || cuerpo.linearVelocity.y < 0f);
    }

    private void IntentarCruzar(PlayerVida jugador)
    {
        if (!PuedeCruzar(jugador))
            return;

        MostrarAviso(false);
        esperandoFundido = true;
        if (fundidoPuertas != null)
            fundidoPuertas.CruzarPuerta(() => TrasladarJugador(jugador));
        else
            TrasladarJugador(jugador);
    }

    private void TrasladarJugador(PlayerVida jugador)
    {
        // El fundido puede terminar despues de una muerte o desactivacion.
        esperandoFundido = false;
        if (!isActiveAndEnabled || !habilitado || jugador == null ||
            jugador.EstaMuerto || puntoLlegada == null ||
            camaraSeguimiento == null || limiteInferiorDestino == null ||
            limiteSuperiorDestino == null)
        {
            return;
        }

        Rigidbody2D cuerpo = jugador.GetComponent<Rigidbody2D>();
        if (cuerpo == null)
            return;

        Vector3 destino = puntoLlegada.position;
        destino.z = jugador.transform.position.z;

        // Las entradas por caida conservan su velocidad, como en la version anterior.
        if (!soloAlCaer)
            cuerpo.linearVelocity = Vector2.zero;

        jugador.transform.position = destino;
        cuerpo.position = new Vector2(destino.x, destino.y);
        camaraSeguimiento.CambiarLimites(limiteInferiorDestino, limiteSuperiorDestino);
        camaraSeguimiento.RecolocarEnJugador();
        bloqueoHasta = Time.unscaledTime + 0.6f;
    }

    private void MostrarAviso(bool mostrar)
    {
        if (textoAviso != null && textoAviso.activeSelf != mostrar)
            textoAviso.SetActive(mostrar);
    }

    private bool PulsarInteraccion()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private void OnDisable()
    {
        MostrarAviso(false);
        contactos.Clear();
        jugadorCerca = null;
    }
}
