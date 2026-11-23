using UnityEngine;

public class CristalDeLuz : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D otro)
    {
        LanzamientoDeLuz habilidad =
            otro.GetComponentInParent<LanzamientoDeLuz>();

        if (habilidad == null)
            return;

        habilidad.Desbloquear();
        gameObject.SetActive(false);
    }
}