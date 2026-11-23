using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxMovement : MonoBehaviour
{
    [SerializeField] private Camera camara;
    [SerializeField, Range(0f, 1f)] private float factorX = 0.5f;
    [SerializeField, Range(0f, 1f)] private float factorY = 0f;

    private Vector3 posicionInicial;
    private Vector3 posicionInicialCamara;

    private void Start()
    {
        if (camara == null)
            camara = Camera.main;

        if (camara == null)
        {
            Debug.LogWarning("Asigna la cámara en ParallaxMovement.", this);
            enabled = false;
            return;
        }

        posicionInicial = transform.position;
        posicionInicialCamara = camara.transform.position;
    }

    private void LateUpdate()
    {
        Vector3 desplazamiento = camara.transform.position - posicionInicialCamara;

        transform.position = posicionInicial + new Vector3(
            desplazamiento.x * factorX,
            desplazamiento.y * factorY,
            0f
        );
    }
}