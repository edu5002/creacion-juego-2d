using UnityEngine;

public class BolaDeLuz : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float velocidad = 10f;
    [SerializeField, Min(0.01f)] private float radio = 0.12f;
    [SerializeField, Min(0.1f)] private float duracion = 1.2f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField] private LayerMask capasImpacto;

    private readonly RaycastHit2D[] impactos = new RaycastHit2D[1];
    private ContactFilter2D filtro;
    private Vector2 direccion;
    private Vector2 origen;

    public void Lanzar(Vector2 sentido, Vector2 posicionElian)
    {
        direccion = sentido;
        origen = posicionElian;

        filtro.SetLayerMask(capasImpacto);
        filtro.useTriggers = false;

        Destroy(gameObject, duracion);
    }

    private void FixedUpdate()
    {
        float distancia = velocidad * Time.fixedDeltaTime;

        int cantidad = Physics2D.CircleCast(
            transform.position, radio, direccion,
            filtro, impactos, distancia
        );

        if (cantidad > 0)
        {
            EnemyVida enemigo =
                impactos[0].collider.GetComponentInParent<EnemyVida>();

            if (enemigo != null)
                enemigo.RecibirDanio(danio, origen);

            BraseroCueva brasero = impactos[0].collider.GetComponentInParent<BraseroCueva>();
            if (brasero != null)
                brasero.Encender();

            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direccion * distancia);
    }
}