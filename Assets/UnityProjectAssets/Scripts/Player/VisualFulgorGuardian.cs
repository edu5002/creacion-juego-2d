using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FulgorGuardian))]
public sealed class VisualFulgorGuardian : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visualJugador;
    [Tooltip("Material transparente sin iluminación, con soporte de color de vértices. Si queda vacío se usa Sprites/Default.")]
    [SerializeField] private Material materialEfecto;
    [SerializeField] private Color dorado = new Color(1f, .75f, .15f);
    [SerializeField, Min(.1f)] private float tallaHalo = 1.5f;
    [SerializeField, Min(0f)] private float chispasPorSegundo = 16f;

    private FulgorGuardian habilidad;
    private SpriteRenderer halo;
    private ParticleSystem chispas;
    private Texture2D textura;
    private Sprite spriteHalo;
    private Material materialCreado;
    private bool mostrando;
    private float tiempoVisible;

    private void Awake()
    {
        habilidad = GetComponent<FulgorGuardian>();
        if (visualJugador == null) visualJugador = GetComponentInChildren<SpriteRenderer>();
        if (visualJugador == null)
        {
            Debug.LogWarning("Asigna el SpriteRenderer de Eliám en VisualFulgorGuardian.", this);
            enabled = false;
            return;
        }

        if (materialEfecto == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("Asigna un material sin iluminación en VisualFulgorGuardian.", this);
                enabled = false;
                return;
            }
            materialCreado = new Material(shader);
            materialEfecto = materialCreado;
        }

        CrearHalo();
        CrearChispas();
    }

    private void CrearHalo()
    {
        // Halo pequeño de píxeles; no modifica el color ni las animaciones del héroe.
        textura = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        textura.filterMode = FilterMode.Point;
        textura.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float radio = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16f, 16f)) / 16f;
                float alpha = radio < 1f ? Mathf.Pow(1f - radio, 1.5f) : 0f;
                alpha = Mathf.Floor(alpha * 6f) / 6f;
                textura.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        textura.Apply();
        spriteHalo = Sprite.Create(textura, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 32f);
        var objeto = new GameObject("Halo Fulgor (automático)");
        objeto.transform.SetParent(transform, false);
        halo = objeto.AddComponent<SpriteRenderer>();
        halo.sprite = spriteHalo;
        halo.sharedMaterial = materialEfecto;
        halo.enabled = false;
    }

    private void CrearChispas()
    {
        var objeto = new GameObject("Chispas Fulgor (automáticas)");
        objeto.transform.SetParent(transform, false);
        chispas = objeto.AddComponent<ParticleSystem>();
        chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var principal = chispas.main;
        principal.playOnAwake = false;
        principal.loop = true;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .7f);
        principal.startSize = new ParticleSystem.MinMaxCurve(.025f, .055f);
        principal.startSpeed = 0f;
        principal.startColor = new ParticleSystem.MinMaxGradient(dorado, new Color(1f, .95f, .65f));
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.scalingMode = ParticleSystemScalingMode.Shape;
        principal.maxParticles = 48;
        principal.useUnscaledTime = false;
        var emision = chispas.emission;
        emision.rateOverTime = chispasPorSegundo;
        var forma = chispas.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(.6f, 1f, .01f);
        var velocidad = chispas.velocityOverLifetime;
        velocidad.enabled = true;
        velocidad.space = ParticleSystemSimulationSpace.World;
        velocidad.x = new ParticleSystem.MinMaxCurve(-.15f, .15f);
        velocidad.y = new ParticleSystem.MinMaxCurve(.45f, .8f);
        velocidad.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var color = chispas.colorOverLifetime;
        color.enabled = true;
        var gradiente = new Gradient();
        gradiente.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradiente;
        var renderer = chispas.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = materialEfecto;
    }

    private void LateUpdate()
    {
        if (halo == null || chispas == null) return;
        bool activo = habilidad.Activo;
        if (activo && !mostrando)
        {
            tiempoVisible = 0f;
            chispas.transform.position = visualJugador.bounds.center;
            chispas.Play();
            chispas.Emit(18);
        }
        else if (!activo && mostrando)
            chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        mostrando = activo;
        halo.enabled = activo;
        if (!activo) return;

        tiempoVisible += Time.deltaTime;
        Bounds limites = visualJugador.bounds;
        halo.transform.position = limites.center;
        Vector3 escalaPadre = transform.lossyScale;
        float pulso = 1f + .045f * Mathf.Sin(tiempoVisible * 7f);
        float talla = Mathf.Max(.5f, Mathf.Max(limites.size.x, limites.size.y)) * tallaHalo * pulso;
        halo.transform.localScale = new Vector3(talla / Mathf.Max(.001f, Mathf.Abs(escalaPadre.x)),
            talla / Mathf.Max(.001f, Mathf.Abs(escalaPadre.y)), 1f);
        halo.sortingLayerID = visualJugador.sortingLayerID;
        halo.sortingOrder = visualJugador.sortingOrder - 1;
        Color color = dorado;
        color.a = .45f + .4f * Mathf.Clamp01(1f - tiempoVisible / .25f);
        halo.color = color;
        chispas.transform.position = limites.center;
        var renderer = chispas.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = visualJugador.sortingLayerID;
        renderer.sortingOrder = visualJugador.sortingOrder + 1;
    }

    private void OnDisable()
    {
        mostrando = false;
        if (halo != null) halo.enabled = false;
        if (chispas != null) chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDestroy()
    {
        if (spriteHalo != null) Destroy(spriteHalo);
        if (textura != null) Destroy(textura);
        if (materialCreado != null) Destroy(materialCreado);
    }
}
