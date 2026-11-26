using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class RecargaCueva : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D otro)
    {
        PlayerVida jugador = otro.GetComponentInParent<PlayerVida>();
        if (jugador == null || jugador.EstaMuerto || !jugador.TryGetComponent(out CargasLuz cargas))
            return;

        if (cargas.Desbloqueada)
            cargas.Recargar(cargas.CapacidadMaxima);
        else
            cargas.Desbloquear();
    }
}
