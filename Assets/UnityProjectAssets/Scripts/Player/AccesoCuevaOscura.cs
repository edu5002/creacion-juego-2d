using System.Collections.Generic;
using UnityEngine;

public sealed class AccesoCuevaOscura : MonoBehaviour
{
    [SerializeField] private CargasLuz cargasLuz;
    [SerializeField] private Collider2D bloqueo;
    [SerializeField] private GameObject mensaje;

    private readonly HashSet<Collider2D> contactos = new();

    private void OnEnable()
    {
        cargasLuz.AlCambiar += ActualizarAcceso;
        ActualizarAcceso();
    }

    private void Start()
    {
        // Lee el estado después de que CargasLuz haya cargado la partida.
        ActualizarAcceso();
    }

    private void OnDisable()
    {
        if (cargasLuz != null)
            cargasLuz.AlCambiar -= ActualizarAcceso;

        contactos.Clear();

        if (mensaje != null)
            mensaje.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!isActiveAndEnabled || otro.GetComponentInParent<CargasLuz>() != cargasLuz)
            return;

        contactos.Add(otro);
        ActualizarAcceso();
    }

    private void OnTriggerExit2D(Collider2D otro)
    {
        if (contactos.Remove(otro))
            ActualizarAcceso();
    }

    private void ActualizarAcceso()
    {
        bool cerrado = !cargasLuz.Desbloqueada;
        bloqueo.enabled = cerrado;
        mensaje.SetActive(cerrado && contactos.Count > 0);
    }
}