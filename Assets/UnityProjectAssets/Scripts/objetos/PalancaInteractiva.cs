using UnityEngine;
using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Animator))]
public class PalancaInteractiva : MonoBehaviour
{
    [SerializeField] private Transform jugador;
    [SerializeField, Min(0.1f)] private float distanciaActivacion = 1.5f;
    [SerializeField] private GameObject textoAviso;

    [SerializeField] private UnityEvent alActivar = new UnityEvent();

    [Header("Guardado permanente")]
    [Tooltip("ID unico de esta palanca dentro de la escena.")]
    [SerializeField] private string idGuardado = "";
    [SerializeField] private Sprite spriteActivadaGuardada;
    [SerializeField] private SpriteRenderer imagenPalanca;

    private Animator animador;
    private bool activada;

    public bool Activada => activada;

    private void Awake()
    {
        animador = GetComponent<Animator>();
        MostrarAviso(false);
        if (imagenPalanca == null)
            imagenPalanca = GetComponentInChildren<SpriteRenderer>();
        if (GuardadoPartida.EstadoConseguido(gameObject.scene.name, "palanca", idGuardado))
        {
            activada = true;
            // Las puertas restauran su propio estado; no repetimos alActivar.
            if (imagenPalanca != null && spriteActivadaGuardada != null)
            {
                animador.enabled = false;
                imagenPalanca.sprite = spriteActivadaGuardada;
            }
            else
                Debug.LogWarning("Asigna el sprite final de la palanca en " + name, this);
        }
    }

    private void Update()
    {
        if (activada || jugador == null || Time.timeScale == 0f)
        {
            MostrarAviso(false);
            return;
        }

        float distancia = Vector2.Distance(
            transform.position,
            jugador.position
        );

        bool estaCerca = distancia <= distanciaActivacion;
        MostrarAviso(estaCerca);

        if (estaCerca && PulsarInteraccion())
            Activar();
    }

    private void Activar()
    {
        activada = true;
        MostrarAviso(false);

        animador.SetTrigger("Activar");
        GuardadoPartida.GuardarEstado(gameObject.scene.name, "palanca", idGuardado);
        alActivar.Invoke();
    }

    private void MostrarAviso(bool mostrar)
    {
        if (textoAviso != null && textoAviso.activeSelf != mostrar)
            textoAviso.SetActive(mostrar);
    }

    private void OnDisable()
    {
        MostrarAviso(false);
    }

    private bool PulsarInteraccion()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null
            && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanciaActivacion);
    }
}