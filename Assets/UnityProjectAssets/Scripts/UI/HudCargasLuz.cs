using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class HudCargasLuz : MonoBehaviour
{
    [SerializeField] private CargasLuz cargas;
    [SerializeField] private Image prefabIcono;
    [SerializeField] private Sprite iconoLleno;
    [SerializeField] private Sprite iconoVacio;

    private readonly List<Image> iconos = new List<Image>();

    private void OnEnable()
    {
        if (cargas == null)
            return;

        cargas.AlCambiar += ActualizarIconos;
        ActualizarIconos();
    }

    private void OnDisable()
    {
        if (cargas != null)
            cargas.AlCambiar -= ActualizarIconos;
    }

    private void ActualizarIconos()
    {
        if (!cargas.Desbloqueada || prefabIcono == null ||
            iconoLleno == null || iconoVacio == null)
        {
            return;
        }

        while (iconos.Count < cargas.CapacidadMaxima)
        {
            Image icono = Instantiate(prefabIcono, transform);
            icono.raycastTarget = false;
            iconos.Add(icono);
        }

        for (int i = 0; i < iconos.Count; i++)
        {
            iconos[i].gameObject.SetActive(i < cargas.CapacidadMaxima);
            iconos[i].sprite = i < cargas.Restantes ? iconoLleno : iconoVacio;
        }
    }
}
