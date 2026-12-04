using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    public SpriteRenderer imagenAltar;
    public Sprite spriteApagado;
    public Sprite spriteEncendido;
    public Transform puntoReaparicion;

    [Min(1)]
    public int orden = 1;
    [SerializeField] private string idPersistente;
    public string IdPersistente => idPersistente;
    [Header("Sonido de activación")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoActivacion;

    [Range(0f, 1f)]
    public float volumenActivacion = 0.5f;

    private bool activado;

    private void Awake()
    {
        if (imagenAltar != null && spriteApagado != null)
            imagenAltar.sprite = spriteApagado;
    }

    private void Start()
    {
        string nivel = gameObject.scene.name;
        bool guardado = string.IsNullOrWhiteSpace(idPersistente)
            ? GuardadoPartida.ObtenerCheckpoint(nivel) >= orden
            : GuardadoPartida.ObtenerIdCheckpoint(nivel) == idPersistente;
        if (guardado)
            Encender();
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (activado)
            return;

        PlayerVida jugador =
            otro.GetComponentInParent<PlayerVida>();

        if (jugador == null || jugador.EstaMuerto)
            return;

        if (puntoReaparicion == null ||
            imagenAltar == null ||
            spriteEncendido == null)
        {
            Debug.LogWarning(
                "Faltan referencias en el checkpoint.", this
            );
            return;
        }

        if (!jugador.ActivarCheckpoint(this))
            return;

        Encender();

        if (fuenteAudio != null && sonidoActivacion != null)
            fuenteAudio.PlayOneShot(sonidoActivacion, volumenActivacion);
    }

    private void Encender()
    {
        activado = true;

        if (imagenAltar != null && spriteEncendido != null)
            imagenAltar.sprite = spriteEncendido;
    }
}