using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>Une flèche placée sur un temps de la mesure (1 = un temps, 0.5 = un demi-temps).</summary>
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
