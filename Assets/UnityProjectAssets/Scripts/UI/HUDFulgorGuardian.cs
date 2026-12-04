using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class HUDFulgorGuardian : MonoBehaviour
{
    [SerializeField] private FulgorGuardian habilidad;
    [Tooltip("Grupo que contiene solo este indicador, no el HUD completo.")]
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private Image icono;
    [SerializeField] private Image duracionActiva;
    [SerializeField] private Image cubiertaRecarga;
    [SerializeField] private TMP_Text contador;
    [SerializeField] private TMP_Text estado;
    [SerializeField] private TMP_Text tecla;
    [SerializeField] private Color colorListo = Color.white;
    [SerializeField] private Color colorActivo = new Color(1f, .8f, .25f);

    private void Awake()
    {
        ConfigurarRelleno(duracionActiva);
        ConfigurarRelleno(cubiertaRecarga);
        if (grupo != null)
        {
            grupo.interactable = false;
            grupo.blocksRaycasts = false;
        }
        if (icono != null) icono.raycastTarget = false;
        if (contador != null) contador.raycastTarget = false;
        if (estado != null) estado.raycastTarget = false;
        if (tecla != null) tecla.raycastTarget = false;
    }

    private static void ConfigurarRelleno(Image imagen)
    {
        if (imagen == null) return;
        imagen.type = Image.Type.Filled;
        imagen.fillMethod = Image.FillMethod.Radial360;
        imagen.fillOrigin = (int)Image.Origin360.Top;
        imagen.fillClockwise = true;
        imagen.raycastTarget = false;
    }

    private void LateUpdate()
    {
        bool visible = habilidad != null && habilidad.Desbloqueado;
        if (grupo != null) grupo.alpha = visible ? 1f : 0f;
        if (!visible) return;

        bool activo = habilidad.EstadoActual == FulgorGuardian.Estado.Activo;
        bool recargando = habilidad.EstadoActual == FulgorGuardian.Estado.Recargando;
        if (icono != null) icono.color = activo ? colorActivo : colorListo;
        if (duracionActiva != null)
            duracionActiva.fillAmount = activo ? habilidad.ProporcionRestante : 0f;
        if (cubiertaRecarga != null)
            cubiertaRecarga.fillAmount = recargando ? habilidad.ProporcionRestante : 0f;
        if (contador != null)
            contador.text = activo || recargando ? Mathf.CeilToInt(habilidad.TiempoRestante).ToString() : "";
        if (estado != null)
            estado.text = activo ? "ACTIVO" : recargando ? "RECARGANDO" : "LISTO";
        if (tecla != null) tecla.text = "G";
    }
}
