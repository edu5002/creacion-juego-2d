using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class ZonaManantialFinal : MonoBehaviour
{
    [SerializeField] private ControlFinalManantial controlador;
    private readonly HashSet<Collider2D> contactos = new();

    private void Awake()
    {
        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning("Activa Is Trigger en la zona del Manantial final.", this);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (controlador == null || controlador.Jugador == null ||
            !otro.transform.IsChildOf(controlador.Jugador)) return;
        contactos.Add(otro);
        controlador.EstablecerJugadorEnZona(true);
    }

    private void OnTriggerExit2D(Collider2D otro)
    {
        contactos.Remove(otro);
        if (controlador != null) controlador.EstablecerJugadorEnZona(contactos.Count > 0);
    }

    private void Update()
    {
        contactos.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (controlador != null) controlador.EstablecerJugadorEnZona(contactos.Count > 0);
    }

    private void OnDisable()
    {
        contactos.Clear();
        if (controlador != null) controlador.EstablecerJugadorEnZona(false);
    }
}
