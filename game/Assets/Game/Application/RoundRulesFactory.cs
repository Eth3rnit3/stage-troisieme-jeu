using System.Collections.Generic;
using System.Linq;
using Game.Domain;

namespace Game.Application
{
    /// <summary>Construit les règles du round à partir des réglages et d'un motif rythmique.</summary>
    public static class RoundRulesFactory
    {
        public static RoundRules Create(RoundSettings settings) => Create(settings, BeatPattern.Default);

        public static RoundRules Create(RoundSettings settings, IReadOnlyList<BeatStep> pattern)
        {
            List<Note> notes = BeatPattern.ToNotes(pattern, settings.Bpm, settings.FirstNoteTime);
            double lastBeat = pattern.Max(step => step.Beat);
            double qteStart = settings.FirstNoteTime + (lastBeat + settings.BeatsBeforeQte) * settings.SecondsPerBeat;

            return new RoundRules(
                notes,
                new TimingWindows(settings.PerfectWindowSeconds, settings.OkWindowSeconds),
                new ScoringRules(settings.PerfectPoints, settings.OkPoints, settings.QteBonus),
                qteStart,
                settings.QteDurationSeconds,
                settings.CpuScore);
        }
    }
}
