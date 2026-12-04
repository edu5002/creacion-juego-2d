using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[Serializable]
public sealed class SonidoGuardian
{
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volumen = 0.75f;
    [SerializeField, Range(0f, 0.25f)] private float variacionTono = 0.04f;

    internal AudioClip Clip => clip;
    internal float Volumen => Mathf.Clamp01(volumen);
    internal float VariacionTono => Mathf.Clamp(variacionTono, 0f, 0.25f);
}

public abstract class EmisorAudioGuardian : MonoBehaviour
{
    [Header("Mezclador y alcance de los sonidos espaciales")]
    [SerializeField] private AudioMixerGroup grupoEfectos;
    [Tooltip("Transform del Audio Listener. En 2D se usa su coordenada Z para medir la distancia en el plano del juego.")]
    [SerializeField] private Transform planoOyente;
    [SerializeField, Min(0.01f)] private float distanciaCercana = 2f;
    [SerializeField, Min(0.01f)] private float distanciaLejana = 16f;

    private readonly List<AudioSource> fuentes = new();
    private readonly System.Random variacion = new();

    protected void Reproducir(SonidoGuardian sonido, Vector2 posicion, bool espacial = true)
    {
        if (!PuedeReproducir(sonido))
            return;

        // Una fuente por voz mantiene independientes la posición y el tono de los sonidos superpuestos.
        AudioSource fuente = fuentes.Find(o => o != null && !o.isPlaying);
        if (fuente == null)
        {
            fuente = CrearFuente("Efecto");
            fuentes.Add(fuente);
        }

        ReproducirEn(fuente, sonido, posicion, espacial, false);
    }

    protected bool PuedeReproducir(SonidoGuardian sonido) =>
        isActiveAndEnabled && sonido?.Clip != null && sonido.Volumen > 0f;

    protected AudioSource CrearFuente(string nombre)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(transform, false);
        var fuente = objeto.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.dopplerLevel = 0f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        return fuente;
    }

    protected void ReproducirEn(AudioSource fuente, SonidoGuardian sonido, Vector2 posicion,
        bool espacial, bool bucle)
    {
        fuente.outputAudioMixerGroup = grupoEfectos;
        fuente.spatialBlend = espacial ? 1f : 0f;
        fuente.minDistance = Mathf.Max(0.01f, distanciaCercana);
        fuente.maxDistance = Mathf.Max(fuente.minDistance, distanciaLejana);
        fuente.volume = sonido.Volumen;
        fuente.pitch = 1f + (2f * (float)variacion.NextDouble() - 1f) * sonido.VariacionTono;
        fuente.loop = bucle;
        fuente.clip = sonido.Clip;
        Posicionar(fuente, posicion);
        fuente.Play();
    }

    protected void Posicionar(AudioSource fuente, Vector2 posicion)
    {
        float z = planoOyente != null ? planoOyente.position.z : transform.position.z;
        fuente.transform.position = new Vector3(posicion.x, posicion.y, z);
    }

    protected void DetenerEfectos()
    {
        foreach (AudioSource fuente in fuentes)
        {
            if (fuente == null)
                continue;
            fuente.Stop();
            fuente.clip = null;
        }
    }

    protected virtual void OnDisable() => DetenerEfectos();
}
