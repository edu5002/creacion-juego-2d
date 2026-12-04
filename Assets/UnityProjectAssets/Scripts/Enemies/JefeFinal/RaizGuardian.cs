using UnityEngine;

public sealed class RaizGuardian : MonoBehaviour
{
    [SerializeField] private SpriteRenderer aviso;
    [SerializeField] private SpriteRenderer raiz;
    [SerializeField] private Sprite[] fotogramas;
    [SerializeField] private Vector2 zonaDanio = new Vector2(.86f, 1.38f);

    private ArenaGuardian arena;
    private AudioArenaGuardian audioArena;
    private int id;
    private float tiempo;
    private float avisoSegundos;
    private float activoSegundos;
    private float retiradaSegundos;
    private int danio;
    private Vector2 retroceso;
    private bool emergida;
    private bool retirada;
    private bool golpeada;

    public void Preparar(ArenaGuardian controlador, AudioArenaGuardian sonidos, int nuevaId,
        float espera, float activo, float retiradaVisual, int dano, Vector2 impulso)
    {
        arena = controlador;
        audioArena = sonidos;
        id = nuevaId;
        avisoSegundos = espera;
        activoSegundos = activo;
        retiradaSegundos = retiradaVisual;
        danio = dano;
        retroceso = impulso;
        aviso.color = new Color(1f, .21f, .69f);
        aviso.enabled = true;
        raiz.enabled = false;
        audioArena?.AvisarRaiz(id, transform.position);
    }

    private void FixedUpdate()
    {
        if (arena == null || !arena.EnCombate)
            return;

        tiempo += Time.fixedDeltaTime;
        if (tiempo < avisoSegundos)
        {
            Color tono = aviso.color;
            tono.a = Mathf.Lerp(.50f, 1f, Mathf.PingPong(tiempo * 6, 1f));
            aviso.color = tono;
            return;
        }

        if (!emergida)
        {
            emergida = true;
            aviso.enabled = false;
            raiz.enabled = true;
            audioArena?.RaizAparecida(id, transform.position);
        }

        float visible = tiempo - avisoSegundos;
        if (visible < activoSegundos)
        {
            float ascenso = Mathf.Clamp01(visible / Mathf.Min(.13f, activoSegundos * .45f));
            int ultimoEmergente = Mathf.Max(0, fotogramas.Length - 2);
            raiz.sprite = fotogramas[Mathf.FloorToInt(ascenso * ultimoEmergente)];
            if (!golpeada && ascenso >= .75f)
            {
                Vector2 baseRaiz = transform.position;
                golpeada = arena.HerirJugador(baseRaiz + Vector2.up * zonaDanio.y * .5f, zonaDanio, danio, baseRaiz, retroceso);
            }
            return;
        }

        if (!retirada)
        {
            retirada = true;
            raiz.sprite = fotogramas[^1];
            audioArena?.RaizRetirada(id, transform.position);
        }

        if (visible >= activoSegundos + retiradaSegundos)
            Destroy(gameObject);
    }
}

