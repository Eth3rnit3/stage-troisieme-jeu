using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>
    /// Règles d'un round de battle : jugement des appuis, notes ratées, QTE et résultat.
    /// Le temps est toujours fourni par l'appelant (secondes depuis le début du morceau).
    /// </summary>
    public sealed class RapRound
    {
        readonly RoundRules rules;
        readonly Judgement?[] judgements;

        public RapRound(RoundRules rules)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            judgements = new Judgement?[rules.Notes.Count];
            Phase = RoundPhase.Rhythm;
        }

        public RoundRules Rules => rules;
        public IReadOnlyList<Note> Notes => rules.Notes;
        public RoundPhase Phase { get; private set; }
        public int PlayerScore { get; private set; }
        public int CpuScore => rules.CpuScore;
        public bool QteSucceeded { get; private set; }
        /// <summary>Connu uniquement quand <see cref="Phase"/> vaut Finished.</summary>
        public RoundResult Result { get; private set; }

        public Judgement? JudgementOf(int noteIndex) => judgements[noteIndex];

        /// <summary>
        /// Fait avancer le round jusqu'à <paramref name="time"/> : marque les notes dépassées comme ratées,
        /// ouvre puis ferme le QTE. Renvoie les indices des notes ratées pendant cet appel.
        /// </summary>
        public IReadOnlyList<int> Advance(double time)
        {
            var missed = new List<int>();
            if (Phase == RoundPhase.Rhythm)
            {
                bool qteOpen = time >= rules.QteStart;
                for (int i = 0; i < judgements.Length; i++)
                {
                    if (judgements[i].HasValue) continue;
                    if (qteOpen || time > rules.Notes[i].Time + rules.Windows.Ok)
                    {
                        judgements[i] = Judgement.Miss;
                        missed.Add(i);
                    }
                }
                if (qteOpen) Phase = RoundPhase.Qte;
            }

            if (Phase == RoundPhase.Qte && time > rules.QteEnd)
                Finish();

            return missed;
        }

        /// <summary>
        /// Appui sur une flèche. La note la plus proche de cette flèche dans la fenêtre OK est jugée.
        /// Une mauvaise flèche consomme la note attendue comme ratée ; un appui sans note proche est un Raté sans effet.
        /// Renvoie null hors de la phase de rythme.
        /// </summary>
        public PressResult? Press(Lane lane, double time)
        {
            if (Phase != RoundPhase.Rhythm) return null;

            int sameLane = ClosestPendingNote(time, lane, sameLane: true);
            if (sameLane >= 0)
            {
                double offset = time - rules.Notes[sameLane].Time;
                Judgement judgement = rules.Windows.Judge(offset);
                int points = rules.Scoring.PointsFor(judgement);
                judgements[sameLane] = judgement;
                PlayerScore += points;
                return new PressResult(sameLane, judgement, offset, points);
            }

            int otherLane = ClosestPendingNote(time, lane, sameLane: false);
            if (otherLane >= 0)
            {
                judgements[otherLane] = Judgement.Miss;
                return new PressResult(otherLane, Judgement.Miss, time - rules.Notes[otherLane].Time, 0);
            }

            return new PressResult(-1, Judgement.Miss, 0, 0);
        }

        /// <summary>Appui sur Espace. Accorde le bonus si le QTE est ouvert ; le round se termine alors.</summary>
        public bool PressQte(double time)
        {
            if (Phase != RoundPhase.Qte) return false;
            if (time < rules.QteStart || time > rules.QteEnd) return false;

            QteSucceeded = true;
            PlayerScore += rules.Scoring.QteBonus;
            Finish();
            return true;
        }

        int ClosestPendingNote(double time, Lane lane, bool sameLane)
        {
            int best = -1;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < judgements.Length; i++)
            {
                if (judgements[i].HasValue) continue;
                Note note = rules.Notes[i];
                if ((note.Lane == lane) != sameLane) continue;
                double distance = Math.Abs(time - note.Time);
                if (distance <= rules.Windows.Ok && distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }
            return best;
        }

        void Finish()
        {
            Phase = RoundPhase.Finished;
            Result = new RoundResult(PlayerScore, rules.CpuScore);
        }
    }
}
