using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class CristalCargasLuz : MonoBehaviour
{
    private enum TipoCristal
    {
        Desbloqueo,
        Recarga
    }

    [SerializeField] private TipoCristal tipo;
    [SerializeField, Min(1)] private int cargasDeRecarga = 1;

    private bool recogido;

    public event System.Action AlRecoger;

    public void ConfigurarRecarga(int cantidad)
    {
        tipo = TipoCristal.Recarga;
        cargasDeRecarga = Mathf.Max(1, cantidad);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (recogido)
            return;

        PlayerVida vida = otro.GetComponentInParent<PlayerVida>();
        if (vida != null && vida.EstaMuerto)
            return;

        CargasLuz cargas = otro.GetComponentInParent<CargasLuz>();
        if (cargas == null)
            return;

        bool aplicado = tipo == TipoCristal.Desbloqueo
            ? cargas.Desbloquear()
            : cargas.Recargar(cargasDeRecarga);

        if (!aplicado)
            return;

        recogido = true;
        AlRecoger?.Invoke();
        Destroy(gameObject);
    }
}
