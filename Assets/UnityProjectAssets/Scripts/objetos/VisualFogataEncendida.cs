using UnityEngine;

public class VisualFogataEncendida : MonoBehaviour
{
    [SerializeField] private GameObject visualApagado;

    private void OnEnable()
    {
        if (visualApagado != null)
            visualApagado.SetActive(false);
    }

    private void OnDisable()
    {
        if (visualApagado != null)
            visualApagado.SetActive(true);
    }
}