using System;
using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>Réglages de l'effet de but (gerbe de particules), modifiables dans l'Inspecteur du RoundBootstrap, rubrique Visuels.</summary>
    [Serializable]
    public sealed class GoalEffectSettings
    {
        [Tooltip("Nombre de particules de la gerbe, émises en une seule fois quand le ballon entre dans la cage. Plus = gerbe plus dense.")]
        [Min(1)] public int burstCount = 60;

        [Tooltip("Taille de la gerbe : multiplie la taille des particules et la distance qu'elles parcourent (1 = normal, 1,5 = 50 % plus grand, 0,5 = moitié).")]
        [Min(0.1f)] public float effectSize = 1f;

        [Tooltip("Durée de vie maximale d'une particule, en secondes de temps réel : la gerbe a entièrement disparu au plus tard après cette durée. Garder l'effet bref (moins que la célébration, 1,3 s).")]
        [Range(0.2f, 2f)] public float effectDuration = 0.8f;
    }
}
