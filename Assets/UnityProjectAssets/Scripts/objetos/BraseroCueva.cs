using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class BraseroCueva : MonoBehaviour
{
    [SerializeField] private GameObject llama;
    [SerializeField] private Light2D resplandor;
    [SerializeField] private string idGuardado;

    private void Awake()
    {
        MostrarEncendido(GuardadoPartida.EstadoConseguido(gameObject.scene.name, "brasero", idGuardado));
    }

    public void Encender()
    {
        if (llama.activeSelf)
            return;

        GuardadoPartida.GuardarEstado(gameObject.scene.name, "brasero", idGuardado);
        MostrarEncendido(true);
    }

    private void MostrarEncendido(bool encendido)
    {
        llama.SetActive(encendido);
        resplandor.enabled = encendido;
    }
}
