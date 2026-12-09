using UnityEngine;

namespace Game.Unity.Presentation
{
    /// <summary>
    /// Effet visuel joué une seule fois par but, là où le ballon entre dans la cage.
    /// L'effet par défaut est <see cref="GoalParticles"/> (gerbe de particules) ; un flash local ou un texte « BUT ! »
    /// peut le remplacer en implémentant cette interface et en changeant la ligne qui le crée dans <see cref="StageView"/>.
    /// Pur affichage : le score est déjà compté par le cœur du jeu quand l'effet est joué.
    /// </summary>
    public interface IGoalEffect
    {
        /// <summary>Joue l'effet une fois, centré sur <paramref name="position"/>, à la couleur du buteur.</summary>
        void Play(Vector3 position, Color scorerColor);

        /// <summary>Fait disparaître immédiatement l'effet en cours (round suivant).</summary>
        void Clear();

        /// <summary>Nombre de fois où l'effet a été joué depuis sa création (un par but).</summary>
        int PlayCount { get; }

        /// <summary>Vrai tant que quelque chose de l'effet est encore à l'écran.</summary>
        bool IsVisible { get; }
    }
}
