using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BolaDeLuz : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField, Min(0.1f)] private float velocidad = 10f;
    [SerializeField, Min(0.01f)] private float radio = 0.12f;
    [SerializeField, Min(0.1f)] private float duracion = 1.2f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField] private LayerMask capasImpacto;

    [Header("Luz 2D opcional del proyectil")]
    [SerializeField] private Light2D luzBola;
    private int danioImpacto;
    private bool lanzada;

    [Header("Sonido de impacto")]
    [SerializeField] private AudioSource prefabAudioImpacto;

    private readonly RaycastHit2D[] impactos = new RaycastHit2D[1];

    private ContactFilter2D filtro;
    private Vector2 direccion;
    private Vector2 origen;

    public void Lanzar(Vector2 sentido, Vector2 posicionElian) =>
        Lanzar(sentido, posicionElian, 1f, 1f);

    public void Lanzar(Vector2 sentido, Vector2 posicionElian, float multiplicadorDanio, float multiplicadorLuz)
    {
        if (lanzada) return;
        lanzada = true;
        danioImpacto = Mathf.Max(1, Mathf.RoundToInt(danio * Mathf.Max(1f, multiplicadorDanio)));
        if (luzBola == null) luzBola = GetComponentInChildren<Light2D>();
        if (luzBola != null)
        {
            luzBola.pointLightInnerRadius *= Mathf.Max(1f, multiplicadorLuz);
            luzBola.pointLightOuterRadius *= Mathf.Max(1f, multiplicadorLuz);
        }
        direccion = sentido;
        origen = posicionElian;

        filtro.SetLayerMask(capasImpacto);
        filtro.useTriggers = false;

        Destroy(gameObject, duracion);
    }

    private void FixedUpdate()
    {
        if (!lanzada || Time.timeScale <= 0f) return;
        float distancia = velocidad * Time.fixedDeltaTime;

        int cantidad = Physics2D.CircleCast(
            transform.position,
            radio,
            direccion,
            filtro,
            impactos,
            distancia
        );

        if (cantidad > 0)
        {
            Collider2D superficie = impactos[0].collider;
            var receptor = superficie.GetComponentInParent<IReceptorDanio>();
            if (receptor != null)
                receptor.RecibirImpacto(danioImpacto, origen, superficie);
            else
                superficie.GetComponentInParent<EnemyVida>()?.RecibirDanio(danioImpacto, origen);

            BraseroCueva brasero =
                impactos[0].collider.GetComponentInParent<BraseroCueva>();

            if (brasero != null)
                brasero.Encender();

            ReproducirImpacto(impactos[0].point);

            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direccion * distancia);
    }

    private void ReproducirImpacto(Vector2 posicion)
    {
        if (prefabAudioImpacto == null ||
            prefabAudioImpacto.clip == null)
        {
            return;
        }

        AudioSource audio = Instantiate(
            prefabAudioImpacto,
            posicion,
            Quaternion.identity
        );

        audio.Play();

        float duracionSonido =
            audio.clip.length / Mathf.Max(0.01f, Mathf.Abs(audio.pitch));

        Destroy(audio.gameObject, duracionSonido);
    }
}