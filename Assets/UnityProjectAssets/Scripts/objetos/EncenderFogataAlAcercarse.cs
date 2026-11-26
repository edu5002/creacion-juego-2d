using UnityEngine;

public class EncenderFogataAlAcercarse : MonoBehaviour
{
    [SerializeField] private BraseroCueva brasero;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (brasero != null && otro.GetComponentInParent<PlayerController>() != null)
            brasero.Encender();
    }
}