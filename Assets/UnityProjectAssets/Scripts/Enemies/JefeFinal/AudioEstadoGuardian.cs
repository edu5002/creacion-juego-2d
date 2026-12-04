using System;
using UnityEngine;

public sealed class AudioEstadoGuardian : StateMachineBehaviour
{
    public enum Tipo
    {
        Paso,
        PreparacionMaza,
        ImpactoMaza,
        PreparacionEmbestida,
        DesplazamientoEmbestida,
        ChoqueEmbestida,
        Muerte
    }

    [Serializable]
    private struct Marca
    {
        public Tipo tipo;
        [Range(0f, 1f)] public float momento;
    }

    [SerializeField] private Marca[] marcas = Array.Empty<Marca>();
    [SerializeField] private bool repetirPorCiclo;

    private AudioGuardianRaiz audioGuardian;
    private float anterior;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo estado, int capa)
    {
        audioGuardian = animator.GetComponent<AudioGuardianRaiz>();
        anterior = -0.001f;
        Avanzar(animator, estado, capa);
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo estado, int capa) =>
        Avanzar(animator, estado, capa);

    private void Avanzar(Animator animator, AnimatorStateInfo estado, int capa)
    {
        if (audioGuardian == null || capa != 0)
            return;

        // En una mezcla solo el estado entrante emite marcas.
        if (animator.IsInTransition(capa) &&
            animator.GetNextAnimatorStateInfo(capa).fullPathHash != estado.fullPathHash)
            return;

        float ahora = estado.normalizedTime;
        if (ahora < anterior)
            anterior = -0.001f;

        foreach (Marca marca in marcas)
        {
            bool cruzada = repetirPorCiclo
                ? Mathf.FloorToInt(ahora - marca.momento) > Mathf.FloorToInt(anterior - marca.momento)
                : anterior < marca.momento && ahora >= marca.momento;
            if (cruzada)
                audioGuardian.ReproducirMarca(marca.tipo);
        }

        anterior = ahora;
    }
}
