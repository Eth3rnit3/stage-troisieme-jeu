using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>Une action (flèche, Passe ou Dribble) placée sur un temps de la mesure (1 = un temps, 0.5 = un demi-temps).</summary>
    public readonly struct BeatStep
    {
        public BeatStep(double beat, Lane lane)
        {
            Beat = beat;
            Lane = lane;
        }

        public double Beat { get; }
        public Lane Lane { get; }
    }

    /// <summary>Conversion d'un motif rythmique en notes datées, et motif du prototype.</summary>
    public static class BeatPattern
    {
        /// <summary>Quatre mesures de 4 temps, 16 flèches.</summary>
        public static IReadOnlyList<BeatStep> Default { get; } = new[]
        {
            new BeatStep(0, Lane.Left), new BeatStep(1, Lane.Down), new BeatStep(2, Lane.Up), new BeatStep(3, Lane.Right),
            new BeatStep(4, Lane.Left), new BeatStep(5, Lane.Left), new BeatStep(6, Lane.Up), new BeatStep(6.5, Lane.Up),
            new BeatStep(8, Lane.Right), new BeatStep(9, Lane.Down), new BeatStep(10, Lane.Left), new BeatStep(11, Lane.Right),
            new BeatStep(12, Lane.Up), new BeatStep(12.5, Lane.Down), new BeatStep(13, Lane.Left), new BeatStep(14, Lane.Right),
        };

        /// <summary>Motif du round 2 : plus de contretemps.</summary>
        public static IReadOnlyList<BeatStep> Round2 { get; } = new[]
        {
            new BeatStep(0, Lane.Up), new BeatStep(1, Lane.Up), new BeatStep(1.5, Lane.Right), new BeatStep(2, Lane.Down),
            new BeatStep(4, Lane.Left), new BeatStep(5, Lane.Right), new BeatStep(6, Lane.Left), new BeatStep(7, Lane.Right),
            new BeatStep(8, Lane.Down), new BeatStep(8.5, Lane.Down), new BeatStep(9, Lane.Up), new BeatStep(10, Lane.Left),
            new BeatStep(12, Lane.Right), new BeatStep(12.5, Lane.Up), new BeatStep(13, Lane.Left), new BeatStep(14, Lane.Down),
        };

        /// <summary>Motif du round 3 (décisif) : enchaînements rapides.</summary>
        public static IReadOnlyList<BeatStep> Round3 { get; } = new[]
        {
            new BeatStep(0, Lane.Left), new BeatStep(0.5, Lane.Down), new BeatStep(1, Lane.Up), new BeatStep(2, Lane.Right),
            new BeatStep(4, Lane.Right), new BeatStep(4.5, Lane.Up), new BeatStep(5, Lane.Down), new BeatStep(6, Lane.Left),
            new BeatStep(8, Lane.Up), new BeatStep(9, Lane.Down), new BeatStep(9.5, Lane.Up), new BeatStep(10, Lane.Down),
            new BeatStep(12, Lane.Left), new BeatStep(12.5, Lane.Right), new BeatStep(13, Lane.Left), new BeatStep(14, Lane.Right),
        };

        // ---------------------------------------------------------------- Mode Difficile (six actions)
        // Mêmes instants que les motifs du mode Normal (même morceau, même tempo, même densité) : seule l'action
        // demandée change. Jamais deux notes sur le même temps. Passe et Dribble arrivent progressivement :
        // round 1 = 1re mesure sans nouvelle action, Passe seule en 2e mesure, Dribble en 3e, les deux en 4e ;
        // rounds 2 et 3 = les six actions dès la 1re mesure, plus souvent et sur des contretemps.

        /// <summary>Round 1 en Difficile : introduction de Passe, puis de Dribble.</summary>
        public static IReadOnlyList<BeatStep> HardRound1 { get; } = new[]
        {
            new BeatStep(0, Lane.Left), new BeatStep(1, Lane.Down), new BeatStep(2, Lane.Up), new BeatStep(3, Lane.Right),
            new BeatStep(4, Lane.Left), new BeatStep(5, Lane.Pass), new BeatStep(6, Lane.Up), new BeatStep(6.5, Lane.Up),
            new BeatStep(8, Lane.Right), new BeatStep(9, Lane.Dribble), new BeatStep(10, Lane.Left), new BeatStep(11, Lane.Pass),
            new BeatStep(12, Lane.Up), new BeatStep(12.5, Lane.Down), new BeatStep(13, Lane.Pass), new BeatStep(14, Lane.Dribble),
        };

        /// <summary>Round 2 en Difficile : les six actions, Passe et Dribble aussi sur les contretemps.</summary>
        public static IReadOnlyList<BeatStep> HardRound2 { get; } = new[]
        {
            new BeatStep(0, Lane.Up), new BeatStep(1, Lane.Pass), new BeatStep(1.5, Lane.Right), new BeatStep(2, Lane.Down),
            new BeatStep(4, Lane.Dribble), new BeatStep(5, Lane.Right), new BeatStep(6, Lane.Pass), new BeatStep(7, Lane.Left),
            new BeatStep(8, Lane.Pass), new BeatStep(8.5, Lane.Down), new BeatStep(9, Lane.Up), new BeatStep(10, Lane.Dribble),
            new BeatStep(12, Lane.Right), new BeatStep(12.5, Lane.Pass), new BeatStep(13, Lane.Dribble), new BeatStep(14, Lane.Down),
        };

        /// <summary>Round 3 en Difficile (décisif) : Passe et Dribble enchaînés aux directions rapides.</summary>
        public static IReadOnlyList<BeatStep> HardRound3 { get; } = new[]
        {
            new BeatStep(0, Lane.Left), new BeatStep(0.5, Lane.Down), new BeatStep(1, Lane.Pass), new BeatStep(2, Lane.Dribble),
            new BeatStep(4, Lane.Right), new BeatStep(4.5, Lane.Up), new BeatStep(5, Lane.Pass), new BeatStep(6, Lane.Dribble),
            new BeatStep(8, Lane.Pass), new BeatStep(9, Lane.Down), new BeatStep(9.5, Lane.Dribble), new BeatStep(10, Lane.Left),
            new BeatStep(12, Lane.Dribble), new BeatStep(12.5, Lane.Right), new BeatStep(13, Lane.Pass), new BeatStep(14, Lane.Up),
        };

        /// <summary>Motif du round d'indice <paramref name="roundIndex"/> (0 = premier round) en mode Normal. Les motifs tournent en boucle.</summary>
        public static IReadOnlyList<BeatStep> ForRound(int roundIndex) => ForRound(roundIndex, Difficulty.Normal);

        /// <summary>Motif du round d'indice <paramref name="roundIndex"/> pour la difficulté choisie. Les motifs tournent en boucle.</summary>
        public static IReadOnlyList<BeatStep> ForRound(int roundIndex, Difficulty difficulty)
        {
            if (roundIndex < 0) throw new ArgumentOutOfRangeException(nameof(roundIndex));
            bool hard = difficulty == Difficulty.Hard;
            if (!hard && difficulty != Difficulty.Normal) throw new ArgumentOutOfRangeException(nameof(difficulty));
            switch (roundIndex % 3)
            {
                case 0: return hard ? HardRound1 : Default;
                case 1: return hard ? HardRound2 : Round2;
                default: return hard ? HardRound3 : Round3;
            }
        }

        /// <param name="firstBeatTime">Instant (s) du temps 0 du motif dans le morceau.</param>
        public static List<Note> ToNotes(IEnumerable<BeatStep> steps, double bpm, double firstBeatTime)
        {
            if (steps == null) throw new ArgumentNullException(nameof(steps));
            if (bpm <= 0) throw new ArgumentOutOfRangeException(nameof(bpm), "Le tempo doit être positif.");
            double secondsPerBeat = 60.0 / bpm;
            var notes = new List<Note>();
            foreach (var step in steps)
                notes.Add(new Note(firstBeatTime + step.Beat * secondsPerBeat, step.Lane));
            return notes;
        }
    }
}
