using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class AltarFulgorGuardian : MonoBehaviour
{
    [SerializeField] private GameObject avisoInteraccion;
    [Tooltip("Ventana explicativa opcional. Puede tener un botón Entendido que la cierre.")]
    [SerializeField] private GameObject ventanaDesbloqueo;
    [SerializeField] private UnityEvent alDesbloquear;
    private readonly HashSet<Collider2D> contactos = new();
    private FulgorGuardian habilidad;

    private void Awake()
    {
        if (avisoInteraccion != null) avisoInteraccion.SetActive(false);
        if (ventanaDesbloqueo != null) ventanaDesbloqueo.SetActive(false);
        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning("Activa Is Trigger en el collider del Altar Fulgor.", this);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        FulgorGuardian encontrada = otro.GetComponentInParent<FulgorGuardian>();
        if (encontrada == null || (habilidad != null && encontrada != habilidad)) return;
        habilidad = encontrada;
        contactos.Add(otro);
    }

    private void OnTriggerExit2D(Collider2D otro)
    {
        contactos.Remove(otro);
        if (contactos.Count == 0) habilidad = null;
    }

    private void Update()
    {
        contactos.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        bool disponible = contactos.Count > 0 && habilidad != null && habilidad.PuedeDesbloquear;
        if (avisoInteraccion != null) avisoInteraccion.SetActive(disponible);
        if (!disponible || Time.timeScale <= 0f || !Input.GetKeyDown(KeyCode.E)) return;
        habilidad.Desbloquear();
        if (avisoInteraccion != null) avisoInteraccion.SetActive(false);
        if (ventanaDesbloqueo != null) ventanaDesbloqueo.SetActive(true);
        alDesbloquear?.Invoke();
    }

    private void OnDisable()
    {
        contactos.Clear();
        habilidad = null;
        if (avisoInteraccion != null) avisoInteraccion.SetActive(false);
    }
}
