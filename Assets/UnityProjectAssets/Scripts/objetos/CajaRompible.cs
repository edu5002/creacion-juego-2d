using UnityEngine;

[RequireComponent(typeof(Animator), typeof(BoxCollider2D))]
[RequireComponent(typeof(AudioSource))]
public class CajaRompible : MonoBehaviour
{
    [Header("Caja")]
    [SerializeField] private GameObject trampolin;
    [SerializeField, Min(1)] private int golpesParaRomper = 3;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoGolpe;
    [SerializeField] private AudioClip sonidoRotura;
    [SerializeField, Range(0f, 1f)] private float volumenGolpe = 0.8f;
    [SerializeField, Range(0f, 1f)] private float volumenRotura = 1f;

    private Animator animador;
    private BoxCollider2D colisionador;
    private AudioSource fuenteAudio;

    private bool rompiendose;
    private int golpesRecibidos;

    private void Awake()
    {
        animador = GetComponent<Animator>();
        colisionador = GetComponent<BoxCollider2D>();
        fuenteAudio = GetComponent<AudioSource>();

        fuenteAudio.playOnAwake = false;
        fuenteAudio.loop = false;
        fuenteAudio.spatialBlend = 0f;
    }

    public void Romper()
    {
        if (rompiendose)
            return;

        golpesRecibidos++;

        if (golpesRecibidos < golpesParaRomper)
        {
            if (sonidoGolpe != null)
                fuenteAudio.PlayOneShot(sonidoGolpe, volumenGolpe);

            return;
        }

        rompiendose = true;
        colisionador.enabled = false;

        ReproducirRotura();
        animador.SetTrigger("Romper");
    }

    private void ReproducirRotura()
    {
        if (sonidoRotura == null)
            return;

        // Objeto independiente para que el audio termine
        // aunque la caja desaparezca.
        GameObject objetoAudio = new GameObject("SonidoRoturaCaja");
        objetoAudio.transform.position = transform.position;

        AudioSource audioRotura = objetoAudio.AddComponent<AudioSource>();
        audioRotura.playOnAwake = false;
        audioRotura.loop = false;
        audioRotura.spatialBlend = 0f;

        audioRotura.outputAudioMixerGroup = fuenteAudio.outputAudioMixerGroup;
        audioRotura.volume = fuenteAudio.volume;
        audioRotura.mute = fuenteAudio.mute;

        audioRotura.PlayOneShot(sonidoRotura, volumenRotura);
        Destroy(objetoAudio, sonidoRotura.length + 0.2f);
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