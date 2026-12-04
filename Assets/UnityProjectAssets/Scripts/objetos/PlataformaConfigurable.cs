using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
[DefaultExecutionOrder(100)]
public sealed class PlataformaConfigurable : MonoBehaviour
{
    private enum Eje { Horizontal, Vertical }

    [Header("Movimiento")]
    [SerializeField] private bool mover = true;
    [SerializeField] private Eje eje = Eje.Horizontal;
    [Tooltip("Distancia desde la posición inicial. Negativo = izquierda o abajo.")]
    [SerializeField] private float desplazamiento = 2f;
    [SerializeField, Min(0.01f)] private float velocidad = 1.3f;

    [Header("Aparición y desaparición")]
    [SerializeField] private bool alternarVisibilidad;
    [SerializeField, Min(0.1f)] private float tiempoVisible = 3f;
    [SerializeField, Min(0.1f)] private float tiempoOculta = 1.2f;
    [Tooltip("El aviso se incluye en el tiempo visible. Pon 0 para quitarlo.")]
    [SerializeField, Min(0f)] private float avisoParpadeo = 0.6f;
    [Tooltip("Asigna el dibujo de esta plataforma. Si está vacío, busca un Sprite Renderer en el objeto o sus hijos.")]
    [SerializeField] private SpriteRenderer visual;

    [Header("Desaparicion permanente al pisarla")]
    [Tooltip("Tiene prioridad sobre Alternar Visibilidad. Se activa al aterrizar encima.")]
    [SerializeField] private bool desaparecerAlPisar;
    [SerializeField, Min(0.1f)] private float tiempoAntesDeDesaparecer = 1.5f;
    [SerializeField, Min(0.02f)] private float intervaloParpadeo = 0.12f;
    [Tooltip("Deja 0 para que la plataforma permanezca ca?da hasta volver a cargar la escena.")]
    [SerializeField, Min(0f)] private float tiempoRegeneracion;

    [Header("Transporte del jugador")]
    [Tooltip("Arrastra el objeto raíz de Elián. Si está vacío, se busca el tag Player en el objeto que tiene el Rigidbody 2D.")]
    [SerializeField] private Rigidbody2D jugador;

    private Rigidbody2D cuerpo;
    private BoxCollider2D superficie;
    private Vector2 inicio;
    private Vector2 fin;
    private bool haciaFin = true;
    private bool visible = true;
    private float tiempoEnEstado;
    private Rigidbody2D pasajero;
    private float velocidadVerticalAnterior;
    public float VelocidadVertical => velocidadVerticalAnterior;
    private SpriteRenderer[] visuales;
    private bool pisadaActivada;
    private bool consumida;
    private float tiempoDesdePisada;
    private readonly HashSet<Collider2D> apoyos = new HashSet<Collider2D>();

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        superficie = GetComponent<BoxCollider2D>();
        if (visual == null)
            visual = GetComponentInChildren<SpriteRenderer>();

        List<SpriteRenderer> dibujos = new List<SpriteRenderer>(
            GetComponentsInChildren<SpriteRenderer>(true)
        );
        if (visual != null && !dibujos.Contains(visual))
            dibujos.Add(visual);
        visuales = dibujos.ToArray();

        inicio = cuerpo.position;
        fin = inicio + (eje == Eje.Horizontal ? Vector2.right : Vector2.up) * desplazamiento;
    }

    private void FixedUpdate()
    {
        ActualizarVisibilidad();

        if (consumida || !mover || inicio == fin)
        {
            velocidadVerticalAnterior = 0f;
            return;
        }

        Vector2 actual = cuerpo.position;
        Vector2 destino = haciaFin ? fin : inicio;
        Vector2 siguiente = Vector2.MoveTowards(actual, destino, velocidad * Time.fixedDeltaTime);

        if (siguiente == destino)
            haciaFin = !haciaFin;

        Vector2 velocidadPlataforma = (siguiente - actual) / Time.fixedDeltaTime;
        cuerpo.MovePosition(siguiente);

        if (visible && apoyos.Count > 0 && pasajero != null)
        {
            Vector2 velocidadJugador = pasajero.linearVelocity;
            // Un salto se separa de la plataforma con velocidad relativa positiva.
            float velocidadVerticalRelativa = velocidadJugador.y - velocidadVerticalAnterior;
            if (velocidadVerticalRelativa <= 0.05f)
            {
                if (eje == Eje.Horizontal)
                {
                    // Elián fija su velocidad X antes, en su propio FixedUpdate.
                    velocidadJugador.x += velocidadPlataforma.x;
                }
                else
                {
                    // Sigue ambos sentidos y elimina el impulso anterior al invertir la marcha.
                    velocidadJugador.y = velocidadPlataforma.y;
                }
                pasajero.linearVelocity = velocidadJugador;
            }
        }

        velocidadVerticalAnterior = velocidadPlataforma.y;
    }

    private void ActualizarVisibilidad()
    {
        if (consumida)
        {
            if (tiempoRegeneracion > 0f)
            {
                tiempoEnEstado += Time.fixedDeltaTime;
                if (tiempoEnEstado >= tiempoRegeneracion)
                {
                    tiempoEnEstado = 0f;
                    tiempoDesdePisada = 0f;
                    consumida = false;
                    pisadaActivada = false;
                    CambiarVisibilidad(true);
                }
            }
            return;
        }

        if (desaparecerAlPisar)
        {
            if (!pisadaActivada)
                return;

            tiempoDesdePisada += Time.fixedDeltaTime;
            if (tiempoDesdePisada >= Mathf.Max(0.1f, tiempoAntesDeDesaparecer))
            {
                consumida = true;
                tiempoEnEstado = 0f;
                CambiarVisibilidad(false);
            }
            else
            {
                MostrarDibujos(Mathf.FloorToInt(
                    tiempoDesdePisada / Mathf.Max(0.02f, intervaloParpadeo)
                ) % 2 == 0);
            }
            return;
        }

        if (!alternarVisibilidad)
        {
            if (!visible || tiempoEnEstado > 0f)
            {
                tiempoEnEstado = 0f;
                CambiarVisibilidad(true);
            }
            return;
        }

        tiempoEnEstado += Time.fixedDeltaTime;
        float duracion = Mathf.Max(0.1f, visible ? tiempoVisible : tiempoOculta);
        if (tiempoEnEstado >= duracion)
        {
            tiempoEnEstado = 0f;
            CambiarVisibilidad(!visible);
        }

        if (visible)
        {
            float restante = Mathf.Max(0f, tiempoVisible - tiempoEnEstado);
            float ventanaAviso = Mathf.Min(avisoParpadeo, tiempoVisible);
            MostrarDibujos(restante >= ventanaAviso ||
                Mathf.FloorToInt((ventanaAviso - restante) / 0.1f) % 2 == 0);
        }
    }

    private void CambiarVisibilidad(bool mostrar)
    {
        visible = mostrar;
        superficie.enabled = mostrar;
        MostrarDibujos(mostrar);

        if (!mostrar)
        {
            apoyos.Clear();
            pasajero = null;
        }
    }

    private void MostrarDibujos(bool mostrar)
    {
        foreach (SpriteRenderer dibujo in visuales)
        {
            if (dibujo != null)
                dibujo.enabled = mostrar;
        }
    }

    private void OnCollisionEnter2D(Collision2D choque) => ActualizarApoyo(choque);
    private void OnCollisionStay2D(Collision2D choque) => ActualizarApoyo(choque);

    private void OnCollisionExit2D(Collision2D choque)
    {
        apoyos.Remove(choque.collider);
        if (apoyos.Count == 0)
            pasajero = null;
    }

    private void ActualizarApoyo(Collision2D choque)
    {
        if (!isActiveAndEnabled || !visible)
            return;

        Rigidbody2D otro = choque.rigidbody;
        if (otro == null || (jugador != null ? otro != jugador : !otro.CompareTag("Player")))
            return;

        for (int i = 0; i < choque.contactCount; i++)
        {
            ContactPoint2D contacto = choque.GetContact(i);
            // Desde la plataforma, el contacto con quien está encima apunta hacia abajo.
            if (contacto.otherCollider == superficie && contacto.normal.y < -0.5f)
            {
                pasajero = otro;
                apoyos.Add(choque.collider);
                if (desaparecerAlPisar && !pisadaActivada)
                {
                    pisadaActivada = true;
                    tiempoDesdePisada = 0f;
                }
                return;
            }
        }

        OnCollisionExit2D(choque);
    }

    private void OnDisable()
    {
        apoyos.Clear();
        pasajero = null;
        velocidadVerticalAnterior = 0f;
    }

    [ContextMenu("Ajustar collider a los sprites")]
    private void AjustarColliderALosSprites()
    {
        if (Application.isPlaying)
            return;

        BoxCollider2D caja = GetComponent<BoxCollider2D>();
        Bounds limites = new Bounds();
        bool encontrado = false;

        foreach (SpriteRenderer dibujo in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (dibujo.sprite == null)
                continue;

            Bounds dibujoLocal = dibujo.localBounds;
            for (int esquina = 0; esquina < 4; esquina++)
            {
                Vector3 punto = new Vector3(
                    (esquina & 1) == 0 ? dibujoLocal.min.x : dibujoLocal.max.x,
                    (esquina & 2) == 0 ? dibujoLocal.min.y : dibujoLocal.max.y,
                    dibujoLocal.center.z
                );
                punto = transform.InverseTransformPoint(dibujo.transform.TransformPoint(punto));
                if (!encontrado)
                {
                    limites = new Bounds(punto, Vector3.zero);
                    encontrado = true;
                }
                else
                    limites.Encapsulate(punto);
            }
        }

        if (caja == null || !encontrado)
            return;

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(caja, "Ajustar collider de plataforma");
#endif
        caja.offset = new Vector2(limites.center.x, limites.center.y);
        caja.size = new Vector2(limites.size.x, limites.size.y);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(caja);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(caja);
#endif
    }
}
