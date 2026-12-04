using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AudioArenaGuardian : EmisorAudioGuardian
{
    [SerializeField] private AudioGuardianRaiz audioJefe;
    [Header("Música del combate")]
    [SerializeField] private AudioSource musicaCombate;

    [Header("Raíces emergentes")]
    [SerializeField] private SonidoGuardian avisoRaiz = new();
    [SerializeField] private SonidoGuardian aparicionRaiz = new();
    [SerializeField] private SonidoGuardian retiradaRaiz = new();

    [Header("Cristales")]
    [SerializeField] private SonidoGuardian avisoCaidaCristal = new();
    [SerializeField] private SonidoGuardian aterrizajeCristal = new();
    [SerializeField] private SonidoGuardian aparicionCristalesFinales = new();

    [Header("Arena")]
    [SerializeField] private SonidoGuardian cierrePuerta = new();
    [SerializeField] private SonidoGuardian aperturaPuerta = new();
    [SerializeField] private SonidoGuardian inicioCombate = new();
    [SerializeField] private SonidoGuardian victoria = new();

    private enum Evento
    {
        AvisoRaiz, AparicionRaiz, RetiradaRaiz, AvisoCristal, AterrizajeCristal,
        CristalesFinales, CierrePuerta, AperturaPuerta, Inicio, Victoria
    }

    private readonly HashSet<(Evento, int)> reproducidos = new();

    // Usa el mismo ID para las etapas de cada raíz o cristal; asigna un ID distinto a cada aparición.
    public void AvisarRaiz(int id, Vector2 posicion) =>
        Notificar(Evento.AvisoRaiz, id, avisoRaiz, posicion);

    public void RaizAparecida(int id, Vector2 posicion) =>
        Notificar(Evento.AparicionRaiz, id, aparicionRaiz, posicion);

    public void RaizRetirada(int id, Vector2 posicion) =>
        Notificar(Evento.RetiradaRaiz, id, retiradaRaiz, posicion);

    public void AvisarCaidaCristal(int id, Vector2 posicion) =>
        Notificar(Evento.AvisoCristal, id, avisoCaidaCristal, posicion);

    public void CristalAterrizado(int id, Vector2 posicion) =>
        Notificar(Evento.AterrizajeCristal, id, aterrizajeCristal, posicion);

    public void CristalesFinalesAparecidos(Vector2 posicion) =>
        Notificar(Evento.CristalesFinales, 0, aparicionCristalesFinales, posicion);

    public void PuertaCerrada(Vector2 posicion) =>
        Notificar(Evento.CierrePuerta, 0, cierrePuerta, posicion);

    public void PuertaAbierta(Vector2 posicion) =>
        Notificar(Evento.AperturaPuerta, 0, aperturaPuerta, posicion);

    public void CombateIniciado()
    {
        if (!isActiveAndEnabled ||
            musicaCombate == null ||
            musicaCombate.clip == null)
            return;

        musicaCombate.loop = true;

        if (!musicaCombate.isPlaying)
            musicaCombate.Play();
    }
    public void VictoriaConfirmada() =>
        Notificar(Evento.Victoria, 0, victoria, transform.position, false);

    public void CombateTerminado()
    {
        if (musicaCombate != null)
            musicaCombate.Stop();

        DetenerEfectos();
    }

    public void ReiniciarIntento()
    {
        if (musicaCombate != null)
            musicaCombate.Stop();

        DetenerEfectos();
        reproducidos.Clear();

        if (audioJefe != null)
            audioJefe.ReiniciarIntento();
    }

    private void Notificar(Evento evento, int id, SonidoGuardian sonido, Vector2 posicion, bool espacial = true)
    {
        if (isActiveAndEnabled && reproducidos.Add((evento, id)))
            Reproducir(sonido, posicion, espacial);
    }
}
