using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ZonaAvisoObjetivo : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private AvisoObjetivo controlAvisos;

    [Header("Mensaje")]
    [SerializeField, TextArea(2, 5)]
    private string mensaje;

    [Header("Condiciones")]
    [SerializeField] private bool soloSinHabilidad;

    [SerializeField, Min(0f)]
    private float retraso = 0f;

    private bool mostrado;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (mostrado || controlAvisos == null)
            return;

        PlayerController jugador =
            otro.GetComponentInParent<PlayerController>();

        if (jugador == null)
            return;

        PlayerVida vida = jugador.GetComponent<PlayerVida>();

        if (vida != null && vida.EstaMuerto)
            return;

        CargasLuz cargas = jugador.GetComponent<CargasLuz>();

        if (soloSinHabilidad &&
            (cargas == null || cargas.Desbloqueada))
            return;

        mostrado = true;

        StartCoroutine(MostrarAviso(cargas, vida));
    }

    private IEnumerator MostrarAviso(
        CargasLuz cargas, PlayerVida vida)
    {
        if (retraso > 0f)
            yield return new WaitForSeconds(retraso);

        if (soloSinHabilidad &&
            (cargas == null || cargas.Desbloqueada))
            yield break;

        if (vida != null && vida.EstaMuerto)
        {
            mostrado = false;
            yield break;
        }

        controlAvisos.MostrarMensaje(mensaje);
    }
}