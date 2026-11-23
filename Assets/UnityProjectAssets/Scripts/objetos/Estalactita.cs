using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Estalactita : MonoBehaviour
{
    private enum Estado { Espera, Aviso, Caida, Rota }

    [Header("Deteccion")]
    [SerializeField] private LayerMask capaJugador;
    [SerializeField] private LayerMask capaSuelo;
    [SerializeField, Min(0.1f)] private float distanciaDeteccion = 8f;
    [SerializeField, Min(0.1f)] private float anchoDeteccion = 0.8f;

    [Header("Aviso")]
    [SerializeField] private Transform visual;
    [SerializeField, Min(0f)] private float tiempoAviso = 0.45f;
    [SerializeField, Min(0f)] private float intensidadTemblor = 0.025f;

    [Header("Caida")]
    [SerializeField, Min(0.1f)] private float velocidadCaida = 12f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField, Min(0.1f)] private float tiempoMaximoCaida = 5f;

    [Header("Regeneracion")]
    [Tooltip("Segundos desde que se rompe hasta que vuelve al techo.")]
    [SerializeField, Min(1f)] private float tiempoRegeneracion = 30f;

    [Header("Rotura opcional")]
    [Tooltip("Prefab de particulas o fragmentos con su propia animacion.")]
    [SerializeField] private GameObject efectoRotura;

    private Rigidbody2D cuerpo;
    private BoxCollider2D forma;
    private Vector3 posicionVisualInicial;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;
    private Renderer[] renderizadores;
    private bool[] visibilidadInicial;
    private Estado estado;
    private float tiempoEstado;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        forma = GetComponent<BoxCollider2D>();
        forma.isTrigger = false;

        cuerpo.bodyType = RigidbodyType2D.Kinematic;
        cuerpo.gravityScale = 0f;
        cuerpo.constraints = RigidbodyConstraints2D.FreezeRotation;
        cuerpo.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        cuerpo.linearVelocity = Vector2.zero;

        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;
        renderizadores = GetComponentsInChildren<Renderer>(true);
        visibilidadInicial = new bool[renderizadores.Length];

        for (int i = 0; i < renderizadores.Length; i++)
            visibilidadInicial[i] = renderizadores[i].enabled;

        if (visual != null && visual != transform && visual.IsChildOf(transform))
            posicionVisualInicial = visual.localPosition;
        else
            visual = null;
    }

    private void FixedUpdate()
    {
        switch (estado)
        {
            case Estado.Espera:
                DetectarJugador();
                break;

            case Estado.Aviso:
                tiempoEstado += Time.fixedDeltaTime;

                if (visual != null)
                {
                    float desplazamiento =
                        Mathf.Sin(tiempoEstado * 80f) * intensidadTemblor;
                    visual.localPosition = posicionVisualInicial +
                        Vector3.right * desplazamiento;
                }

                if (tiempoEstado >= tiempoAviso)
                    IniciarCaida();
                break;

            case Estado.Caida:
                tiempoEstado += Time.fixedDeltaTime;
                cuerpo.linearVelocity = Vector2.down * velocidadCaida;

                if (tiempoEstado >= tiempoMaximoCaida)
                    Romper();
                break;

            case Estado.Rota:
                tiempoEstado += Time.fixedDeltaTime;

                if (tiempoEstado >= Mathf.Max(1f, tiempoRegeneracion))
                    Regenerar();
                break;
        }
    }

    private void DetectarJugador()
    {
        Vector2 origen = new Vector2(
            forma.bounds.center.x, forma.bounds.min.y - 0.06f
        );

        // La primera plataforma o pared bloquea la deteccion.
        RaycastHit2D impacto = Physics2D.BoxCast(
            origen, new Vector2(anchoDeteccion, 0.05f), 0f,
            Vector2.down, distanciaDeteccion,
            capaJugador.value | capaSuelo.value
        );

        if (impacto.collider == null)
            return;

        PlayerVida jugador = impacto.collider.GetComponentInParent<PlayerVida>();
        if (jugador == null || jugador.EstaMuerto)
            return;

        estado = Estado.Aviso;
        tiempoEstado = 0f;
    }

    private void IniciarCaida()
    {
        if (visual != null)
            visual.localPosition = posicionVisualInicial;

        estado = Estado.Caida;
        tiempoEstado = 0f;
        cuerpo.bodyType = RigidbodyType2D.Dynamic;
        cuerpo.linearVelocity = Vector2.down * velocidadCaida;
    }

    private void OnCollisionEnter2D(Collision2D colision)
    {
        if (estado != Estado.Caida)
            return;

        PlayerVida jugador = colision.collider.GetComponentInParent<PlayerVida>();
        bool tocaSuelo =
            (capaSuelo.value & (1 << colision.collider.gameObject.layer)) != 0;

        if (jugador == null && !tocaSuelo)
            return;

        Vector2 origenDanio = cuerpo.position;
        Romper();

        if (jugador != null)
            jugador.RecibirDanio(danio, origenDanio);
    }

    private void Romper()
    {
        if (estado == Estado.Rota)
            return;

        estado = Estado.Rota;
        tiempoEstado = 0f;
        forma.enabled = false;
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.angularVelocity = 0f;
        cuerpo.simulated = false;

        if (efectoRotura != null)
        {
            GameObject efecto = Instantiate(
                efectoRotura, cuerpo.position, Quaternion.identity
            );
            Destroy(efecto, 3f);
        }

        // El objeto sigue activo para contar el tiempo de regeneracion.
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] != null)
                renderizadores[i].enabled = false;
        }
    }

    private void Regenerar()
    {
        cuerpo.bodyType = RigidbodyType2D.Kinematic;
        transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
        cuerpo.position = new Vector2(posicionInicial.x, posicionInicial.y);
        cuerpo.rotation = rotacionInicial.eulerAngles.z;
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.angularVelocity = 0f;

        if (visual != null)
            visual.localPosition = posicionVisualInicial;

        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] != null)
                renderizadores[i].enabled = visibilidadInicial[i];
        }

        tiempoEstado = 0f;
        estado = Estado.Espera;
        forma.enabled = true;
        cuerpo.simulated = true;
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider2D colliderCuerpo = GetComponent<BoxCollider2D>();
        if (colliderCuerpo == null)
            return;

        Vector3 origen = new Vector3(
            colliderCuerpo.bounds.center.x,
            colliderCuerpo.bounds.min.y - 0.06f,
            transform.position.z
        );

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(
            origen + Vector3.down * distanciaDeteccion * 0.5f,
            new Vector3(anchoDeteccion, distanciaDeteccion + 0.05f, 0f)
        );
    }
}
