using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>
    /// Difficulté choisie avant le match. Elle change le nombre d'actions des motifs, pas le tempo :
    /// les deux modes jouent les mêmes instants sur le même morceau.
    /// </summary>
    public enum Difficulty
    {
        /// <summary>Quatre directions.</summary>
        Normal = 0,
        /// <summary>Quatre directions + Passe + Dribble (six actions, jamais deux à la fois).</summary>
        Hard = 1,
    }

    /// <summary>Actions disponibles dans chaque difficulté, dans l'ordre des colonnes de la piste.</summary>
    public static class LaneSet
    {
        static readonly Lane[] Normal = { Lane.Left, Lane.Down, Lane.Up, Lane.Right };
        static readonly Lane[] Hard = { Lane.Left, Lane.Down, Lane.Up, Lane.Right, Lane.Pass, Lane.Dribble };

        public static IReadOnlyList<Lane> For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Normal: return Normal;
                case Difficulty.Hard: return Hard;
                default: throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        /// <summary>Nombre de colonnes de la piste.</summary>
        public static int Count(Difficulty difficulty) => For(difficulty).Count;

        /// <summary>Vrai si <paramref name="lane"/> peut apparaître dans un motif de cette difficulté.</summary>
        public static bool Contains(Difficulty difficulty, Lane lane)
        {
            foreach (Lane candidate in For(difficulty))
                if (candidate == lane) return true;
            return false;
        }
    }
}
