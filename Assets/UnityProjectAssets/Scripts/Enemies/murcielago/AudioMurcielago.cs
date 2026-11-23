using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioMurcielago : MonoBehaviour
{
    [Header("Ataques")]
    [SerializeField] private AudioClip ataque1;
    [SerializeField] private AudioClip ataque2;

    [Header("Movimiento")]
    [SerializeField] private AudioClip picada;
    [SerializeField] private AudioClip vuelo1;
    [SerializeField] private AudioClip vuelo2;

    [Header("Estados")]
    [SerializeField] private AudioClip aturdido;

    [Header("Volumen")]
    [Range(0f, 1f)]
    [SerializeField] private float volumenAtaque = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float volumenPicada = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float volumenVuelo = 0.45f;

    [Range(0f, 1f)]
    [SerializeField] private float volumenAturdido = 0.8f;

    private AudioSource fuente;

    private void Awake()
    {
        fuente = GetComponent<AudioSource>();

        fuente.playOnAwake = false;
        fuente.loop = false;
    }

    public void ReproducirAtaque()
    {
        AudioClip clip = Random.value < 0.5f ? ataque1 : ataque2;

        if (clip != null)
            fuente.PlayOneShot(clip, volumenAtaque);
    }

    public void ReproducirPicada()
    {
        if (picada != null)
            fuente.PlayOneShot(picada, volumenPicada);
    }

    public void ReproducirVuelo()
    {
        AudioClip clip = Random.value < 0.5f ? vuelo1 : vuelo2;

        if (clip != null)
            fuente.PlayOneShot(clip, volumenVuelo);
    }

    public void ReproducirAturdido()
    {
        if (aturdido != null)
            fuente.PlayOneShot(aturdido, volumenAturdido);
    }
}