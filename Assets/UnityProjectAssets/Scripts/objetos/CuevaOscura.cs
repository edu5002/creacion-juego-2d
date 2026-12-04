using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class CuevaOscura : MonoBehaviour
{
    [SerializeField] private Transform jugador;
    [SerializeField] private Light2D luzGlobal;
    [SerializeField] private Light2D luzBaston;
    [SerializeField] private MeshRenderer[] capasFondo = { };
    [SerializeField] private Rect zonaOscura;
    [SerializeField] private Rect zonaPozoProfundo;
    [SerializeField, Min(0.1f)] private float distanciaFundido = 3f;
    [SerializeField, Range(0f, 1f)] private float intensidadInterior = 0.22f;
    [SerializeField] private CargasLuz cargasLuz;

    private const float BrilloInteriorFondo = 0.4f;
    private static readonly int ColorFondo = Shader.PropertyToID("_Color");

    private Color[] coloresOriginales;
    private MaterialPropertyBlock propiedadesFondo;
    private float brilloFondo = 1f;
    private float intensidadExterior;
    private float intensidadBaston;

    private void Awake()
    {
        intensidadExterior = luzGlobal.intensity;
        intensidadBaston = luzBaston.intensity;

        propiedadesFondo = new MaterialPropertyBlock();
        coloresOriginales = new Color[capasFondo.Length];
        for (int i = 0; i < capasFondo.Length; i++)
        {
            MeshRenderer capa = capasFondo[i];
            if (capa == null)
                continue;

            capa.GetPropertyBlock(propiedadesFondo);
            coloresOriginales[i] = propiedadesFondo.HasColor(ColorFondo)
                ? propiedadesFondo.GetColor(ColorFondo)
                : capa.sharedMaterial.GetColor(ColorFondo);
        }
    }

    private void LateUpdate()
    {
        Vector2 posicion = jugador.position;
        float margen = Mathf.Max(
            MargenInterior(posicion, zonaOscura),
            MargenInterior(posicion, zonaPozoProfundo));
        float oscuridad = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(margen / distanciaFundido));

        luzGlobal.intensity = Mathf.Lerp(intensidadExterior, intensidadInterior, oscuridad);
        bool iluminar = cargasLuz != null &&
                cargasLuz.Desbloqueada &&
                cargasLuz.Restantes > 0 &&
                oscuridad > 0f;
        luzBaston.intensity = iluminar ? intensidadBaston * oscuridad : 0f;
        luzBaston.enabled = iluminar;
        CambiarBrilloFondo(Mathf.Lerp(1f, BrilloInteriorFondo, oscuridad));
    }

    private static float MargenInterior(Vector2 posicion, Rect zona)
    {
        return Mathf.Min(
            Mathf.Min(posicion.x - zona.xMin, zona.xMax - posicion.x),
            Mathf.Min(posicion.y - zona.yMin, zona.yMax - posicion.y));
    }

    private void CambiarBrilloFondo(float brillo)
    {
        if (brillo == brilloFondo)
            return;

        brilloFondo = brillo;
        for (int i = 0; i < capasFondo.Length; i++)
        {
            MeshRenderer capa = capasFondo[i];
            if (capa == null)
                continue;

            Color original = coloresOriginales[i];
            Color tinte = new Color(original.r * brillo, original.g * brillo, original.b * brillo, original.a);
            capa.GetPropertyBlock(propiedadesFondo);
            propiedadesFondo.SetColor(ColorFondo, tinte);
            capa.SetPropertyBlock(propiedadesFondo);
        }
    }

    private void OnDisable()
    {
        CambiarBrilloFondo(1f);
        if (luzGlobal != null)
            luzGlobal.intensity = intensidadExterior;
        if (luzBaston != null)
            luzBaston.enabled = false;
    }
}
