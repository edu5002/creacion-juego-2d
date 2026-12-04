using TMPro;
using UnityEngine;

public class CristalesNivel : MonoBehaviour
{
    [Header("Objetivo del nivel")]
    [Min(1)]
    public int cristalesNecesarios = 5;
    [SerializeField] private string[] idsDelObjetivo = System.Array.Empty<string>();

    [Header("Interfaz")]
    public TMP_Text textoCristales;
    public TMP_Text textoTotal;

    private string NombreNivel => gameObject.scene.name;

    public int CristalesRecogidos
    {
        get
        {
            if (idsDelObjetivo == null || idsDelObjetivo.Length == 0)
                return GuardadoPartida.ObtenerCristalesNivel(NombreNivel);

            int recogidos = 0;
            foreach (string id in idsDelObjetivo)
                if (GuardadoPartida.CristalRecogido(NombreNivel, id))
                    recogidos++;
            return recogidos;
        }
    }

    public bool ObjetivoCompletado =>
        CristalesRecogidos >= cristalesNecesarios;

    private void Start()
    {
        ActualizarTexto();
    }

    public bool RegistrarCristal(string idCristal)
    {
        bool registrado = GuardadoPartida.GuardarCristal(
            NombreNivel,
            idCristal
        );

        ActualizarTexto();
        return registrado;
    }

    public void ActualizarTexto()
    {
        if (textoCristales != null)
        {
            textoCristales.text =
                $"Cristales: {CristalesRecogidos}/{cristalesNecesarios}";
        }

        if (textoTotal != null)
        {
            textoTotal.text =
                $"Total recogido: {GuardadoPartida.ObtenerTotalCristales()}";
        }
    }
}