using UnityEngine;

public class PuenteDesplegable : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject puente;
    [SerializeField] private Collider2D colliderPuente;

    [Header("Despliegue")]
    [SerializeField, Min(0.1f)]
    private float duracion = 1.5f;

    [Header("Sonidos")]
    [SerializeField] private AudioSource audioReceptor;
    [SerializeField] private AudioSource audioPuente;

    private Vector3 escalaFinal;
    private float tiempo;
    private bool inicializado;
    private bool desplegando;

    private void Awake()
    {
        escalaFinal = puente.transform.localScale;
        colliderPuente.enabled = false;
    }

    private void LateUpdate()
    {
        if (!inicializado)
        {
            inicializado = true;

            // Restaura el puente guardado.
            if (puente.activeSelf)
            {
                tiempo = duracion;
                puente.transform.localScale = escalaFinal;
                colliderPuente.enabled = true;
            }

            return;
        }

        if (!puente.activeSelf)
        {
            tiempo = 0f;
            desplegando = false;
            colliderPuente.enabled = false;
            return;
        }

        if (tiempo >= duracion)
            return;

        // Reproduce los sonidos al comenzar el despliegue.
        if (!desplegando)
        {
            desplegando = true;

            if (audioReceptor != null)
                audioReceptor.Play();

            if (audioPuente != null)
                audioPuente.Play();
        }

        tiempo = Mathf.Min(
            tiempo + Time.deltaTime, duracion
        );

        float progreso = Mathf.SmoothStep(
            0f, 1f, tiempo / duracion
        );

        puente.transform.localScale = new Vector3(
            escalaFinal.x * progreso,
            escalaFinal.y,
            escalaFinal.z
        );

        if (tiempo >= duracion)
        {
            puente.transform.localScale = escalaFinal;
            colliderPuente.enabled = true;
            desplegando = false;
        }
    }
}