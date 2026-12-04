using System.Collections;
using UnityEngine;

public class AvisoPalancas : MonoBehaviour
{
    [Header("Palancas")]
    [SerializeField] private PalancaInteractiva palancaAntorcha;
    [SerializeField] private PalancaInteractiva palancaAla;
    [SerializeField] private PalancaInteractiva palancaGota;

    [Header("Control de avisos")]
    [SerializeField] private AvisoObjetivo controlAvisos;

    [SerializeField, TextArea]
    private string mensaje = "Regresa a la sala central";

    [SerializeField, Min(0f)]
    private float retraso = 2.5f;

    private bool avisoMostrado;

    public void ComprobarPalancas()
    {
        if (avisoMostrado ||
            palancaAntorcha == null ||
            palancaAla == null ||
            palancaGota == null ||
            controlAvisos == null)
            return;

        if (palancaAntorcha.Activada &&
            palancaAla.Activada &&
            palancaGota.Activada)
        {
            avisoMostrado = true;
            StartCoroutine(MostrarMensajeFinal());
        }
    }

    private IEnumerator MostrarMensajeFinal()
    {
        yield return new WaitForSeconds(retraso);

        controlAvisos.MostrarMensaje(mensaje);
    }
}