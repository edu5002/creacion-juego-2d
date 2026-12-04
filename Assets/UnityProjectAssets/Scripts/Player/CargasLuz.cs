using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CargasLuz : MonoBehaviour
{
    [SerializeField, Min(1)] private int capacidadMaxima = 3;

    public int CapacidadMaxima => Mathf.Max(1, capacidadMaxima);
    public int Restantes { get; private set; }
    public bool Desbloqueada { get; private set; }
    public bool PuedeDisparar => Desbloqueada && Restantes > 0;

    public event Action AlCambiar;

#if UNITY_EDITOR
    private bool desbloqueoDePrueba;

    public void DesbloquearParaPruebas()
    {
        if (Desbloqueada)
            return;

        desbloqueoDePrueba = true;
        Desbloquear();
    }
#endif

    private void Awake()
    {
        if (GuardadoPartida.ObtenerLuz(out bool desbloqueada, out int cargas))
        {
            Desbloqueada = desbloqueada;
            Restantes = desbloqueada ? Mathf.Clamp(cargas, 0, CapacidadMaxima) : 0;
        }
    }

    private void Start()
    {
        // Actualiza los HUD que se suscriben despues de Awake.
        AlCambiar?.Invoke();
    }

    private void Guardar()
    {
#if UNITY_EDITOR
        if (desbloqueoDePrueba)
            return;
#endif
        GuardadoPartida.GuardarLuz(gameObject.scene.name, Desbloqueada, Restantes);
    }

    public bool Desbloquear()
    {
        if (Desbloqueada)
            return false;

        Desbloqueada = true;
        Restantes = CapacidadMaxima;
        Guardar();
        AlCambiar?.Invoke();
        return true;
    }

    public bool Recargar(int cantidad)
    {
        if (!Desbloqueada || cantidad <= 0 || Restantes >= CapacidadMaxima)
            return false;

        Restantes += Mathf.Min(cantidad, CapacidadMaxima - Restantes);
        Guardar();
        AlCambiar?.Invoke();
        return true;
    }

    public bool IntentarGastar()
    {
        if (!PuedeDisparar)
            return false;

        Restantes--;
        Guardar();
        AlCambiar?.Invoke();
        return true;
    }
}
