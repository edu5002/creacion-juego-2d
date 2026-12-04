using System.Collections;
using UnityEngine;
using TMPro;

public class AvisoObjetivo : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private TMP_Text textoMensaje;

    [Header("Mensaje")]
    [SerializeField, TextArea]
    private string mensaje = "Encuentra las dos palancas restantes";

    [Header("Tiempos")]
    [SerializeField, Min(0.01f)]
    private float entrada = 0.8f;

    [SerializeField, Min(0f)]
    private float duracion = 3f;

    [SerializeField, Min(0.01f)]
    private float salida = 0.8f;

    private void Awake()
    {
        panel.alpha = 0f;
        panel.interactable = false;
        panel.blocksRaycasts = false;
        panel.gameObject.SetActive(false);
    }

    public void MostrarAviso()
    {
        MostrarMensaje(mensaje);
    }

    public void MostrarMensaje(string nuevoMensaje)
    {
        StopAllCoroutines();

        textoMensaje.text = nuevoMensaje;

        StartCoroutine(Presentacion());
    }

    private IEnumerator Presentacion()
    {
        panel.alpha = 0f;
        panel.gameObject.SetActive(true);

        yield return Fundir(0f, 1f, entrada);

        yield return new WaitForSecondsRealtime(duracion);

        yield return Fundir(1f, 0f, salida);

        panel.gameObject.SetActive(false);
    }

    private IEnumerator Fundir(
        float inicio, float destino, float segundos)
    {
        float tiempo = 0f;

        while (tiempo < segundos)
        {
            tiempo += Time.unscaledDeltaTime;

            float progreso = Mathf.Clamp01(tiempo / segundos);

            panel.alpha = Mathf.SmoothStep(
                inicio, destino, progreso
            );

            yield return null;
        }

        panel.alpha = destino;
    }
}