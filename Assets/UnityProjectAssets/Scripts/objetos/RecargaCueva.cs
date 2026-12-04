using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class RecargaCueva : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float tiempoRegeneracion = 10f;
    [SerializeField, Min(0)] private int cargasPorUso;
    [SerializeField] private GameObject cristalVisible;

    private readonly HashSet<Collider2D> jugadoresDentro = new();
    private float disponibleDesde;

    private void Update()
    {
        if (Time.timeScale <= 0f || Time.time < disponibleDesde)
            return;

        if (cristalVisible != null && !cristalVisible.activeSelf)
            cristalVisible.SetActive(true);

        foreach (Collider2D contacto in jugadoresDentro)
        {
            if (contacto == null || !contacto.enabled || !contacto.gameObject.activeInHierarchy ||
                !IntentarRecargar(contacto))
                continue;

            disponibleDesde = Time.time + Mathf.Max(0.1f, tiempoRegeneracion);
            if (cristalVisible != null)
                cristalVisible.SetActive(false);
            break;
        }
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (isActiveAndEnabled && otro.GetComponentInParent<PlayerVida>() != null)
            jugadoresDentro.Add(otro);
    }

    private void OnTriggerExit2D(Collider2D otro) => jugadoresDentro.Remove(otro);
    private void OnDisable() => jugadoresDentro.Clear();

    private bool IntentarRecargar(Collider2D otro)
    {
        PlayerVida jugador = otro.GetComponentInParent<PlayerVida>();
        if (jugador == null || jugador.EstaMuerto || !jugador.TryGetComponent(out CargasLuz cargas))
            return false;

        int cantidad = cargasPorUso > 0 ? cargasPorUso : cargas.CapacidadMaxima;
        return cargas.Recargar(cantidad);
    }
}
