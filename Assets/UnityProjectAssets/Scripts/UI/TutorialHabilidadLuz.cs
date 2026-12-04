using System.Collections;
using UnityEngine;

public class TutorialHabilidadLuz : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CargasLuz cargasLuz;
    [SerializeField] private CanvasGroup tituloHabilidad;
    [SerializeField] private CanvasGroup panelTutorial;
    [SerializeField] private AudioSource sonidoDesbloqueo;

    [Header("Tiempos de presentación")]
    [SerializeField, Min(0.01f)]
    private float entradaTitulo = 0.8f;

    [SerializeField, Min(0f)]
    private float duracionTitulo = 2f;

    [SerializeField, Min(0.01f)]
    private float salidaTitulo = 0.8f;

    [SerializeField, Min(0.01f)]
    private float entradaTutorial = 1f;

    private bool habilidadAnterior;
    private bool tutorialEnCurso;

    private bool cursorModificado;
    private bool cursorVisibleAnterior;
    private CursorLockMode bloqueoCursorAnterior;

    private void Start()
    {
        if (cargasLuz == null ||
            tituloHabilidad == null ||
            panelTutorial == null)
        {
            Debug.LogError(
                "Faltan referencias en TutorialHabilidadLuz.",
                this
            );

            return;
        }

        Ocultar(tituloHabilidad);
        Ocultar(panelTutorial);

        habilidadAnterior = cargasLuz.Desbloqueada;
        cargasLuz.AlCambiar += ComprobarDesbloqueo;
    }

    private void ComprobarDesbloqueo()
    {
        bool desbloqueada = cargasLuz.Desbloqueada;
        bool nuevaHabilidad = desbloqueada && !habilidadAnterior;

        habilidadAnterior = desbloqueada;

        if (nuevaHabilidad &&
            isActiveAndEnabled &&
            !tutorialEnCurso)
        {
            StartCoroutine(MostrarTutorial());
        }
    }

    private IEnumerator MostrarTutorial()
    {
        tutorialEnCurso = true;

        // Sonido de nueva habilidad.
        if (sonidoDesbloqueo != null &&
            sonidoDesbloqueo.clip != null)
        {
            sonidoDesbloqueo.Play();
        }

        // Aparece el título.
        tituloHabilidad.alpha = 0f;
        tituloHabilidad.gameObject.SetActive(true);

        yield return Fundir(
            tituloHabilidad, 0f, 1f, entradaTitulo
        );

        yield return new WaitForSecondsRealtime(duracionTitulo);

        // Desaparece el título.
        yield return Fundir(
            tituloHabilidad, 1f, 0f, salidaTitulo
        );

        Ocultar(tituloHabilidad);

        // Espera a que termine el sonido.
        while (sonidoDesbloqueo != null &&
               sonidoDesbloqueo.isPlaying)
        {
            yield return null;
        }

        // Aparece suavemente la ventana.
        panelTutorial.alpha = 0f;
        panelTutorial.interactable = false;
        panelTutorial.blocksRaycasts = false;
        panelTutorial.gameObject.SetActive(true);

        cursorVisibleAnterior = Cursor.visible;
        bloqueoCursorAnterior = Cursor.lockState;
        cursorModificado = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        yield return Fundir(
            panelTutorial, 0f, 1f, entradaTutorial
        );

        panelTutorial.interactable = true;
        panelTutorial.blocksRaycasts = true;
    }

    private IEnumerator Fundir(
        CanvasGroup grupo,
        float inicio,
        float destino,
        float duracion)
    {
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;

            float progreso = Mathf.Clamp01(tiempo / duracion);

            grupo.alpha = Mathf.SmoothStep(
                inicio, destino, progreso
            );

            yield return null;
        }

        grupo.alpha = destino;
    }

    private void Ocultar(CanvasGroup grupo)
    {
        if (grupo == null)
            return;

        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
        grupo.gameObject.SetActive(false);
    }

    public void CerrarTutorial()
    {
        if (!tutorialEnCurso)
            return;

        StopAllCoroutines();

        Ocultar(tituloHabilidad);
        Ocultar(panelTutorial);

        if (sonidoDesbloqueo != null)
            sonidoDesbloqueo.Stop();

        if (cursorModificado)
        {
            Cursor.visible = cursorVisibleAnterior;
            Cursor.lockState = bloqueoCursorAnterior;
            cursorModificado = false;
        }

        tutorialEnCurso = false;
    }

    private void OnDisable()
    {
        CerrarTutorial();
    }

    private void OnDestroy()
    {
        if (cargasLuz != null)
            cargasLuz.AlCambiar -= ComprobarDesbloqueo;
    }

    [ContextMenu("Probar tutorial")]
    private void ProbarTutorial()
    {
        if (Application.isPlaying &&
            isActiveAndEnabled &&
            !tutorialEnCurso &&
            tituloHabilidad != null &&
            panelTutorial != null)
        {
            StartCoroutine(MostrarTutorial());
        }
    }
}