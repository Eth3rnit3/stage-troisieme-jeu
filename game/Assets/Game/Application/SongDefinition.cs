using System;
using System.Globalization;

namespace Game.Application
{
    /// <summary>
    /// Un morceau jouable : nom affiché, tempo et instant du premier temps dans le fichier audio.
    /// Le fichier audio lui-même reste côté Unity ; les motifs des rounds sont en temps, ce tempo les place en secondes.
    /// </summary>
    public sealed class SongDefinition
    {
        public SongDefinition(string displayName, double bpm, double beatOffsetSeconds)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Le morceau doit avoir un nom.", nameof(displayName));
            if (double.IsNaN(bpm) || double.IsInfinity(bpm) || bpm <= 0)
                throw new ArgumentOutOfRangeException(nameof(bpm), "Le tempo doit être positif.");
            if (double.IsNaN(beatOffsetSeconds) || double.IsInfinity(beatOffsetSeconds) || beatOffsetSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(beatOffsetSeconds), "Le décalage du premier temps doit être positif ou nul.");

            DisplayName = displayName.Trim();
            Bpm = bpm;
            BeatOffsetSeconds = beatOffsetSeconds;
        }

        public string DisplayName { get; }
        /// <summary>Tempo du morceau.</summary>
        public double Bpm { get; }
        /// <summary>Instant (s) du premier temps dans le fichier audio.</summary>
        public double BeatOffsetSeconds { get; }
        public double SecondsPerBeat => 60.0 / Bpm;

        /// <summary>Texte du bouton de choix, par exemple « Bitume — 90 BPM ».</summary>
        public string Label => $"{DisplayName} — {Bpm.ToString("0.##", CultureInfo.InvariantCulture)} BPM";

        /// <summary>Reporte le tempo et le décalage du morceau dans les réglages, avant de construire le match.</summary>
        public void ApplyTo(RoundSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            settings.Bpm = Bpm;
            settings.BeatOffsetSeconds = BeatOffsetSeconds;
        }
    }
}
