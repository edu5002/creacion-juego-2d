using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class AudioGuardianRaiz : EmisorAudioGuardian
{
    [Header("Movimiento")]
    [SerializeField] private SonidoGuardian pasoPesado = new();

    [Header("Golpe de maza")]
    [SerializeField] private SonidoGuardian prepararMaza = new();
    [SerializeField] private SonidoGuardian impactoMaza = new();

    [Header("Embestida")]
    [SerializeField] private SonidoGuardian prepararEmbestida = new();
    [SerializeField] private SonidoGuardian desplazamientoEmbestida = new();
    [SerializeField] private SonidoGuardian choqueEmbestida = new();

    [Header("Núcleo")]
    [SerializeField] private SonidoGuardian aperturaNucleo = new();
    [SerializeField] private SonidoGuardian cierreNucleo = new();

    [Header("Reacciones")]
    [SerializeField] private SonidoGuardian danio = new();
    [SerializeField] private SonidoGuardian segundaFase = new();
    [SerializeField] private SonidoGuardian muerte = new();

    private static readonly int EstadoEmbestida = Animator.StringToHash("Embestida_J");
    private readonly HashSet<int> golpesConfirmados = new();
    private Animator animador;
    private AudioSource bucle;
    private bool buclePausado;
    private bool nucleoAbierto;
    private bool segundaFaseNotificada;
    private bool muerteNotificada;

    private void Awake() => animador = GetComponent<Animator>();

    internal void ReproducirMarca(AudioEstadoGuardian.Tipo tipo)
    {
        if (!isActiveAndEnabled || muerteNotificada)
            return;

        switch (tipo)
        {
            case AudioEstadoGuardian.Tipo.Paso:
                Reproducir(pasoPesado, transform.position);
                break;
            case AudioEstadoGuardian.Tipo.PreparacionMaza:
                Reproducir(prepararMaza, transform.position);
                break;
            case AudioEstadoGuardian.Tipo.ImpactoMaza:
                Reproducir(impactoMaza, transform.position);
                break;
            case AudioEstadoGuardian.Tipo.PreparacionEmbestida:
                Reproducir(prepararEmbestida, transform.position);
                break;
            case AudioEstadoGuardian.Tipo.DesplazamientoEmbestida:
                IniciarEmbestida();
                break;
            case AudioEstadoGuardian.Tipo.ChoqueEmbestida:
                DetenerEmbestida();
                Reproducir(choqueEmbestida, transform.position);
                break;
            case AudioEstadoGuardian.Tipo.Muerte:
                muerteNotificada = true;
                DetenerEmbestida();
                Reproducir(muerte, transform.position);
                break;
        }
    }

    private void IniciarEmbestida()
    {
        if ((bucle != null && bucle.clip != null) || !PuedeReproducir(desplazamientoEmbestida))
            return;

        if (bucle == null)
            bucle = CrearFuente("Bucle de embestida");

        ReproducirEn(bucle, desplazamientoEmbestida, transform.position, true, true);
    }

    private void LateUpdate()
    {
        if (bucle == null || bucle.clip == null)
            return;

        if (animador == null || !animador.isActiveAndEnabled || !animador.isInitialized)
        {
            DetenerEmbestida();
            return;
        }

        AnimatorStateInfo estado = animador.IsInTransition(0)
            ? animador.GetNextAnimatorStateInfo(0)
            : animador.GetCurrentAnimatorStateInfo(0);
        if (estado.shortNameHash != EstadoEmbestida)
        {
            DetenerEmbestida();
            return;
        }

        Posicionar(bucle, transform.position);
        bool pausado = Time.timeScale <= 0f;
        if (pausado == buclePausado)
            return;

        buclePausado = pausado;
        if (pausado)
            bucle.Pause();
        else
            bucle.UnPause();
    }

    public void DetenerEmbestida()
    {
        if (bucle != null)
        {
            bucle.Stop();
            bucle.clip = null;
            bucle.loop = false;
        }
        buclePausado = false;
    }

    public void NucleoAbierto()
    {
        if (!isActiveAndEnabled || muerteNotificada || nucleoAbierto)
            return;

        nucleoAbierto = true;
        Reproducir(aperturaNucleo, transform.position);
    }

    public void NucleoCerrado()
    {
        if (!isActiveAndEnabled || muerteNotificada || !nucleoAbierto)
            return;

        nucleoAbierto = false;
        Reproducir(cierreNucleo, transform.position);
    }

    // El ID identifica el ataque confirmado, incluso si tocó varios colliders del jefe.
    public void DanioConfirmado(int idGolpe)
    {
        if (isActiveAndEnabled && !muerteNotificada && golpesConfirmados.Add(idGolpe))
            Reproducir(danio, transform.position);
    }

    public void SegundaFaseIniciada()
    {
        if (!isActiveAndEnabled || muerteNotificada || segundaFaseNotificada)
            return;

        segundaFaseNotificada = true;
        Reproducir(segundaFase, transform.position);
    }

    public void RestaurarDerrotado()
    {
        DetenerEmbestida();
        muerteNotificada = true;
    }

    public void ReiniciarIntento()
    {
        DetenerEmbestida();
        DetenerEfectos();
        golpesConfirmados.Clear();
        nucleoAbierto = false;
        segundaFaseNotificada = false;
        muerteNotificada = false;
    }

    protected override void OnDisable()
    {
        DetenerEmbestida();
        base.OnDisable();
    }
}
