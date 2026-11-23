using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class RetoDesbloqueoLuz : MonoBehaviour
{
    private enum Estado { SinIniciar, Combate, EsperandoCristal, Completado }

    [Header("Enemigos del reto")]
    [SerializeField, Min(1)] private int cantidadEnemigos = 3;
    [Tooltip("Prefabs de Assets. Se alternan si hay varios tipos.")]
    [SerializeField] private EnemyVida[] prefabsEnemigos;
    [Tooltip("Un punto separado para cada enemigo que aparece al comenzar.")]
    [SerializeField] private Transform[] puntosAparicion;

    [Header("Recompensa")]
    [SerializeField] private CristalCargasLuz prefabCristal;
    [SerializeField] private Transform puntoCristal;

    [Header("Regreso y transicion")]
    [SerializeField] private PasoPorCaida salidaReto;
    [Tooltip("Solo el dibujo de la puerta, separado del trigger de salida.")]
    [SerializeField] private GameObject visualSalida;
    [SerializeField] private FundidoEntrada fundidoPuertas;

    [Header("Guardado permanente")]
    [Tooltip("ID unico del reto dentro de esta escena. Mantener al mover el objeto.")]
    [SerializeField] private string idGuardado = "reto_luz_principal";

    private readonly Dictionary<EnemyVida, Action> bajasPendientes =
        new Dictionary<EnemyVida, Action>();
    private readonly List<EnemyVida> enemigosCreados = new List<EnemyVida>();
    private PlayerVida jugador;
    private CristalCargasLuz cristalCreado;
    private Estado estado;
    private int derrotados;
    private bool configuracionValida;

    public int Derrotados => derrotados;
    public bool Completado => estado == Estado.Completado;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        ConfigurarSalida(false);
    }

    private void Start()
    {
        if (GuardadoPartida.EstadoConseguido(gameObject.scene.name, "reto", idGuardado))
        {
            estado = Estado.Completado;
            derrotados = cantidadEnemigos;
            ConfigurarSalida(true);
            return;
        }
        configuracionValida = ValidarConfiguracion();
    }

    private bool ValidarConfiguracion()
    {
        if (cantidadEnemigos < 1 || prefabsEnemigos == null ||
            prefabsEnemigos.Length == 0 || puntosAparicion == null ||
            puntosAparicion.Length < cantidadEnemigos || prefabCristal == null ||
            puntoCristal == null || salidaReto == null)
        {
            Debug.LogError(
                "Completa el reto: prefabs de enemigos, un punto por enemigo, " +
                "prefab del cristal, punto del cristal y Salida Reto.", this
            );
            return false;
        }

        foreach (EnemyVida prefab in prefabsEnemigos)
        {
            if (prefab == null)
            {
                Debug.LogError("Hay un prefab de enemigo vacio en el reto.", this);
                return false;
            }
        }

        for (int i = 0; i < cantidadEnemigos; i++)
        {
            if (puntosAparicion[i] == null)
            {
                Debug.LogError("Hay un punto de aparicion vacio en el reto.", this);
                return false;
            }
        }
        return true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        IntentarIniciar(otro);
    }

    private void OnTriggerStay2D(Collider2D otro)
    {
        // Tambien detecta al jugador si reaparece dentro de la sala.
        IntentarIniciar(otro);
    }

    private void IntentarIniciar(Collider2D otro)
    {
        if (!isActiveAndEnabled || !configuracionValida ||
            estado != Estado.SinIniciar || Time.timeScale <= 0f ||
            (fundidoPuertas != null && fundidoPuertas.EnCurso))
        {
            return;
        }

        PlayerVida candidato = otro.GetComponentInParent<PlayerVida>();
        if (candidato == null || candidato.EstaMuerto)
            return;

        if (jugador != candidato)
        {
            if (jugador != null)
                jugador.AlMorir -= ReiniciarReto;
            jugador = candidato;
            jugador.AlMorir += ReiniciarReto;
        }

        CargasLuz cargas = jugador.GetComponent<CargasLuz>();
        if (cargas == null)
        {
            Debug.LogError("Agrega CargasLuz a Elian antes de probar el reto.", this);
            configuracionValida = false;
            return;
        }

        // Permite salir si vuelve a entrar con la habilidad ya conseguida.
        if (cargas.Desbloqueada)
        {
            CompletarReto();
            return;
        }

        estado = Estado.Combate;
        derrotados = 0;
        ConfigurarSalida(false);

        for (int i = 0; i < cantidadEnemigos; i++)
        {
            EnemyVida prefab = prefabsEnemigos[i % prefabsEnemigos.Length];
            Transform punto = puntosAparicion[i];
            EnemyVida enemigo = Instantiate(prefab, punto.position, punto.rotation);
            Action notificarMuerte = () => RegistrarBaja(enemigo);
            bajasPendientes.Add(enemigo, notificarMuerte);
            enemigosCreados.Add(enemigo);
            enemigo.AlMorir += notificarMuerte;
        }
    }

    private void RegistrarBaja(EnemyVida enemigo)
    {
        if (estado != Estado.Combate ||
            !bajasPendientes.TryGetValue(enemigo, out Action notificarMuerte))
        {
            return;
        }

        enemigo.AlMorir -= notificarMuerte;
        bajasPendientes.Remove(enemigo);
        derrotados++;
        Debug.Log($"Reto de luz: {derrotados}/{cantidadEnemigos}", this);

        if (derrotados >= cantidadEnemigos)
        {
            estado = Estado.EsperandoCristal;
            cristalCreado = Instantiate(prefabCristal, puntoCristal.position, puntoCristal.rotation);
            cristalCreado.AlRecoger += CompletarReto;
        }
    }

    private void CompletarReto()
    {
        if (estado == Estado.Completado)
            return;

        if (cristalCreado != null)
            cristalCreado.AlRecoger -= CompletarReto;

        estado = Estado.Completado;
        GuardadoPartida.GuardarEstado(gameObject.scene.name, "reto", idGuardado);
        ConfigurarSalida(true);
    }

    private void ConfigurarSalida(bool abierta)
    {
        if (salidaReto != null)
            salidaReto.Habilitar(abierta);
        if (visualSalida != null)
            visualSalida.SetActive(abierta);
    }

    private void ReiniciarReto()
    {
        // Una recompensa ya recogida se conserva durante esta partida.
        if (estado == Estado.Completado)
            return;

        estado = Estado.SinIniciar;
        derrotados = 0;
        LimpiarIntento();
        ConfigurarSalida(false);
    }

    private void LimpiarIntento()
    {
        foreach (KeyValuePair<EnemyVida, Action> baja in bajasPendientes)
        {
            if (baja.Key != null)
                baja.Key.AlMorir -= baja.Value;
        }
        bajasPendientes.Clear();

        foreach (EnemyVida enemigo in enemigosCreados)
        {
            if (enemigo != null)
            {
                enemigo.gameObject.SetActive(false);
                Destroy(enemigo.gameObject);
            }
        }
        enemigosCreados.Clear();

        if (cristalCreado != null)
        {
            cristalCreado.AlRecoger -= CompletarReto;
            cristalCreado.gameObject.SetActive(false);
            Destroy(cristalCreado.gameObject);
            cristalCreado = null;
        }
    }

    private void OnDisable()
    {
        if (jugador != null)
            jugador.AlMorir -= ReiniciarReto;
        jugador = null;
        LimpiarIntento();
        if (estado != Estado.Completado)
            estado = Estado.SinIniciar;
    }
}
