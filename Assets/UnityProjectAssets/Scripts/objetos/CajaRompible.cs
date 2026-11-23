using UnityEngine;

[RequireComponent(typeof(Animator), typeof(BoxCollider2D))]
public class CajaRompible : MonoBehaviour
{
    [SerializeField] private GameObject trampolin;

    private Animator animador;
    private BoxCollider2D colisionador;
    private bool rompiendose;
    [SerializeField, Min(1)] private int golpesParaRomper = 3;
    private int golpesRecibidos;

    private void Awake()
    {
        animador = GetComponent<Animator>();
        colisionador = GetComponent<BoxCollider2D>();
    }

    public void Romper()
    {
        if (rompiendose)
            return;

        golpesRecibidos++;

        if (golpesRecibidos < golpesParaRomper)
            return;

        rompiendose = true;
        colisionador.enabled = false;
        animador.SetTrigger("Romper");
    }

    public void FinalizarRotura()
    {
        if (!rompiendose)
            return;

        if (trampolin != null)
            trampolin.SetActive(true);

        Destroy(gameObject);
    }
}