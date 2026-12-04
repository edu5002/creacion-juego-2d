using UnityEngine;

public class AudioFogata : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject llama;

    [Header("Sonidos")]
    [SerializeField] private AudioSource audioEncendido;
    [SerializeField] private AudioSource audioAmbiente;

    private bool inicializado;
    private bool encendidaAnterior;

    private void OnEnable()
    {
        inicializado = false;
    }

    private void LateUpdate()
    {
        if (llama == null)
            return;

        bool encendida = llama.activeInHierarchy;

        if (!inicializado)
        {
            inicializado = true;
            encendidaAnterior = encendida;

            // Recupera el ambiente si la fogata ya estaba encendida.
            if (encendida && audioAmbiente != null)
                audioAmbiente.Play();

            return;
        }

        if (encendida == encendidaAnterior)
            return;

        encendidaAnterior = encendida;

        if (encendida)
        {
            if (audioEncendido != null)
                audioEncendido.Play();

            if (audioAmbiente != null)
                audioAmbiente.Play();
        }
        else
        {
            DetenerSonidos();
        }
    }

    private void OnDisable()
    {
        DetenerSonidos();
    }

    private void DetenerSonidos()
    {
        if (audioEncendido != null)
            audioEncendido.Stop();

        if (audioAmbiente != null)
            audioAmbiente.Stop();
    }
}