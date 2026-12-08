using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Domain
{
    /// <summary>Tout ce qui définit un tour : notes, fenêtres de timing, points et QTE. Les deux tours d'un round partagent les mêmes règles.</summary>
    public sealed class RoundRules
    {
        public RoundRules(
            IEnumerable<Note> notes,
            TimingWindows windows,
            ScoringRules scoring,
            double qteStart,
            double qteDuration)
        {
            if (notes == null) throw new ArgumentNullException(nameof(notes));
            Notes = notes.OrderBy(n => n.Time).ToList();
            if (Notes.Count == 0) throw new ArgumentException("Un round doit contenir au moins une note.", nameof(notes));
            Windows = windows ?? throw new ArgumentNullException(nameof(windows));
            Scoring = scoring ?? throw new ArgumentNullException(nameof(scoring));
            if (qteDuration <= 0) throw new ArgumentOutOfRangeException(nameof(qteDuration), "Le QTE doit durer plus de 0 s.");

            double lastNoteEnd = Notes[Notes.Count - 1].Time + windows.Ok;
            if (qteStart <= lastNoteEnd)
                throw new ArgumentOutOfRangeException(nameof(qteStart), "Le QTE doit commencer après la dernière note.");

            QteStart = qteStart;
            QteDuration = qteDuration;
        }

        public IReadOnlyList<Note> Notes { get; }
        public TimingWindows Windows { get; }
        public ScoringRules Scoring { get; }
        public double QteStart { get; }
        public double QteDuration { get; }
        public double QteEnd => QteStart + QteDuration;

        /// <summary>Score maximal d'un tour : toutes les notes en Parfait et le QTE réussi.</summary>
        public int MaxScore => Notes.Count * Scoring.PerfectPoints + Scoring.QteBonus;
    }
}
