using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class PresentacionNivelUI : MonoBehaviour
{
    [Header("Contenido")]
    [Min(1)] public int numeroNivel = 1;
    public string nombreNivel = "Bosque Encantado";
    public TMP_Text textoNivel;

    [Header("Imagen de este nivel")]
    [Tooltip("Arrastra la UI Image hija que contiene la ilustración del nivel.")]
    public Image imagenPresentacion;

    [Header("Duración")]
    [Min(.01f)] public float tiempoAparicion = .6f;
    [Min(0f)] public float tiempoVisible = 5f;
    [Min(.01f)] public float tiempoDesaparicion = .8f;

    [Header("Bloqueo durante la presentación")]
    public bool detenerJuego = true;
    [Tooltip("Componentes de movimiento, ataque, lanzamiento, Fulgor y pausa. Arrastra cada componente, no todo el objeto.")]
    public Behaviour[] controlesABloquear = new Behaviour[0];

    private readonly List<(Behaviour componente, bool habilitado)> controlesPrevios = new();
    private CanvasGroup grupo;
    private float tiempoAnterior;
    private bool tieneBloqueo;
    private bool textoConfigurado;
    private bool textoHabilitadoAnterior;

    private void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
    }

    private IEnumerator Start()
    {
        bool usarImagen = imagenPresentacion != null && imagenPresentacion.sprite != null;
        if (!usarImagen && textoNivel == null)
        {
            Debug.LogWarning("Asigna Imagen Presentacion con un sprite o Texto Nivel.", this);
            yield break;
        }

        if (textoNivel != null)
        {
            textoConfigurado = true;
            textoHabilitadoAnterior = textoNivel.enabled;
            textoNivel.enabled = !usarImagen;
            if (!usarImagen)
                textoNivel.text = $"<size=65%>NIVEL {numeroNivel}</size>\n{nombreNivel}";
        }

        if (usarImagen)
        {
            imagenPresentacion.enabled = true;
            imagenPresentacion.raycastTarget = true;
        }
        grupo.blocksRaycasts = true;

        if (detenerJuego)
            BloquearJuego();

        yield return Desvanecer(0f, 1f, tiempoAparicion);
        // El tiempo de lectura y los fundidos avanzan aunque Time.timeScale sea cero.
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, tiempoVisible));
        yield return Desvanecer(1f, 0f, tiempoDesaparicion);

        grupo.blocksRaycasts = false;
        RestaurarJuego();
    }

    private void BloquearJuego()
    {
        tiempoAnterior = Time.timeScale;
        tieneBloqueo = true;
        controlesPrevios.Clear();
        if (controlesABloquear != null)
            foreach (Behaviour control in controlesABloquear)
            {
                if (control == null || control == this || control == grupo ||
                    controlesPrevios.Exists(c => c.componente == control)) continue;
                controlesPrevios.Add((control, control.enabled));
                control.enabled = false;
            }
        Time.timeScale = 0f;
    }

    private void RestaurarJuego()
    {
        if (!tieneBloqueo) return;
        tieneBloqueo = false;
        Time.timeScale = tiempoAnterior;
        foreach (var anterior in controlesPrevios)
            if (anterior.componente != null)
                anterior.componente.enabled = anterior.habilitado;
        controlesPrevios.Clear();
    }

    private IEnumerator Desvanecer(float inicio, float final, float duracion)
    {
        float transcurrido = 0f;
        while (transcurrido < duracion)
        {
            transcurrido += Time.unscaledDeltaTime;
            grupo.alpha = Mathf.Lerp(inicio, final,
                transcurrido / Mathf.Max(.01f, duracion));
            yield return null;
        }
        grupo.alpha = final;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        RestaurarJuego();
        if (grupo != null)
        {
            grupo.alpha = 0f;
            grupo.interactable = false;
            grupo.blocksRaycasts = false;
        }
        if (textoConfigurado && textoNivel != null)
            textoNivel.enabled = textoHabilitadoAnterior;
    }
}
