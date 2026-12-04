using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CamaraSeguimiento : MonoBehaviour
{
    public Transform jugador;

    [Header("Encuadre")]
    public Vector2 desplazamiento = new Vector2(0f, 1f);
    public bool seguirVerticalmente = true;

    [Header("Suavidad")]
    public float tiempoSuavizado = 0.15f;

    [Header("Bordes del escenario")]
    public Transform limiteCamaraInferior;
    public Transform limiteCamaraSuperior;

    private Camera camara;
    private Vector3 velocidad;
    private float posicionZ;
    private float alturaInicial;
    private Vector3 posicionSeguimiento;
    private float tiempoTemblor;
    private float duracionTemblor;
    private float intensidadTemblor;
    private bool temblorSinLimites;

    private void Awake()
    {
        camara = GetComponent<Camera>();
    }

    private void Start()
    {
        posicionZ = transform.position.z;
        alturaInicial = transform.position.y;

        if (jugador != null)
            transform.position = Limitar(ObtenerDestino());

        posicionSeguimiento = transform.position;
    }

    private void LateUpdate()
    {
        if (jugador == null || Time.deltaTime <= 0f)
            return;

        Vector3 destino = Limitar(ObtenerDestino());

        posicionSeguimiento = Vector3.SmoothDamp(
            posicionSeguimiento,
            destino,
            ref velocidad,
            Mathf.Max(0.01f, tiempoSuavizado)
        );

        posicionSeguimiento = Limitar(posicionSeguimiento);

        Vector3 sacudida = Vector3.zero;

        if (tiempoTemblor > 0f)
        {
            tiempoTemblor = Mathf.Max(
                0f, tiempoTemblor - Time.deltaTime
            );

            float fuerza = intensidadTemblor
                * (tiempoTemblor / duracionTemblor);

            Vector2 desplazamientoAleatorio =
                Random.insideUnitCircle * fuerza;

            sacudida = new Vector3(
                desplazamientoAleatorio.x,
                desplazamientoAleatorio.y,
                0f
            );
        }

        // En la arena el encuadre ocupa todo el ancho: limitar la sacudida la anularía.
        // Solo el desplazamiento visual puede rebasar brevemente los límites.
        transform.position = temblorSinLimites
            ? posicionSeguimiento + sacudida
            : Limitar(posicionSeguimiento + sacudida);
        if (tiempoTemblor <= 0f)
            temblorSinLimites = false;
    }

    public void Sacudir(float duracion, float intensidad)
    {
        if (duracion <= 0f || intensidad <= 0f)
            return;

        temblorSinLimites = false;
        duracionTemblor = duracion;
        tiempoTemblor = duracion;
        intensidadTemblor = intensidad;
    }

    public void SacudirEnArena(float duracion, float intensidad)
    {
        if (duracion <= 0f || intensidad <= 0f)
            return;
        Sacudir(duracion, intensidad);
        temblorSinLimites = true;
    }

    public void RecolocarEnJugador()
    {
        if (jugador == null)
            return;

        velocidad = Vector3.zero;
        tiempoTemblor = 0f;
        temblorSinLimites = false;

        if (!seguirVerticalmente)
            alturaInicial = jugador.position.y + desplazamiento.y;

        posicionSeguimiento = Limitar(ObtenerDestino());
        transform.position = posicionSeguimiento;
    }

    public void CambiarLimites(
    Transform nuevoInferior,
    Transform nuevoSuperior)
    {
        limiteCamaraInferior = nuevoInferior;
        limiteCamaraSuperior = nuevoSuperior;

        RecolocarEnJugador();
    }

    private Vector3 ObtenerDestino()
    {
        float altura = seguirVerticalmente
            ? jugador.position.y + desplazamiento.y
            : alturaInicial;

        return new Vector3(
            jugador.position.x + desplazamiento.x,
            altura,
            posicionZ
        );
    }

    private Vector3 Limitar(Vector3 posicion)
    {
        if (limiteCamaraInferior == null ||
            limiteCamaraSuperior == null)
            return posicion;

        float izquierda = Mathf.Min(
            limiteCamaraInferior.position.x,
            limiteCamaraSuperior.position.x
        );

        float derecha = Mathf.Max(
            limiteCamaraInferior.position.x,
            limiteCamaraSuperior.position.x
        );

        float abajo = Mathf.Min(
            limiteCamaraInferior.position.y,
            limiteCamaraSuperior.position.y
        );

        float arriba = Mathf.Max(
            limiteCamaraInferior.position.y,
            limiteCamaraSuperior.position.y
        );

        float mitadAlto = camara.orthographicSize;
        float mitadAncho = mitadAlto * camara.aspect;

        posicion.x = LimitarEje(
            posicion.x, izquierda, derecha, mitadAncho
        );

        posicion.y = LimitarEje(
            posicion.y, abajo, arriba, mitadAlto
        );

        return posicion;
    }

    private float LimitarEje(
        float posicion, float minimo, float maximo, float margen)
    {
        if (maximo - minimo <= margen * 2f)
            return (minimo + maximo) / 2f;

        return Mathf.Clamp(
            posicion, minimo + margen, maximo - margen
        );
    }
}