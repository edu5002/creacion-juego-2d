using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class RunasPuertaCueva : MonoBehaviour
{
    [Serializable]
    private sealed class Runa
    {
        public PalancaInteractiva palanca;
        public SpriteRenderer simbolo;
        public Light2D resplandor;
        public Color colorEncendido;
    }

    [SerializeField] private PuertaMecanismo puerta;
    [SerializeField] private Color colorApagado = new Color(0.30f, 0.28f, 0.34f);
    [SerializeField] private Runa[] runas;

    private void Start()
    {
        ActualizarRunas();
    }

    public void ActualizarRunas()
    {
        bool todasEncendidas = runas.Length > 0;
        foreach (Runa runa in runas)
        {
            bool encendida = runa.palanca.Activada;
            runa.simbolo.color = encendida ? runa.colorEncendido : colorApagado;
            runa.resplandor.enabled = encendida;
            todasEncendidas &= encendida;
        }

        if (todasEncendidas)
            puerta.Abrir();
    }
}
