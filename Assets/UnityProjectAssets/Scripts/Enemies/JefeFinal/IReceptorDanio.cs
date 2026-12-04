using UnityEngine;

/// <summary>Un objetivo con varias zonas de impacto puede escoger la más específica.</summary>
public interface IReceptorDanio
{
    int PrioridadImpacto(Collider2D zona);
    void RecibirImpacto(int cantidad, Vector2 origen, Collider2D zona);
}

