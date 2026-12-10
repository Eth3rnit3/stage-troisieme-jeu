using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>
    /// Prestation d'un rappeur pendant son tour : jugement des appuis, notes ratées, QTE et score.
    /// Le joueur et l'ordinateur passent par les mêmes règles. Le temps est toujours fourni par
    /// l'appelant (secondes depuis le début du beat de ce tour).
    /// </summary>
    public sealed class RapTurn
    {
        readonly RoundRules rules;
        readonly Judgement?[] judgements;

        public RapTurn(RoundRules rules)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            judgements = new Judgement?[rules.Notes.Count];
            Phase = TurnPhase.Rhythm;
        }

        public RoundRules Rules => rules;
        public IReadOnlyList<Note> Notes => rules.Notes;
        public TurnPhase Phase { get; private set; }
        public int Score { get; private set; }
        public bool QteSucceeded { get; private set; }
        public bool IsFinished => Phase == TurnPhase.Finished;

        public Judgement? JudgementOf(int noteIndex) => judgements[noteIndex];

        /// <summary>
        /// Fait avancer le round jusqu'à <paramref name="time"/> : marque les notes dépassées comme ratées,
        /// ouvre puis ferme le QTE. Renvoie les indices des notes ratées pendant cet appel.
        /// </summary>
        public IReadOnlyList<int> Advance(double time)
        {
            var missed = new List<int>();
            if (Phase == TurnPhase.Rhythm)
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
                if (qteOpen) Phase = TurnPhase.Qte;
            }

            if (Phase == TurnPhase.Qte && time > rules.QteEnd)
                Finish();

            return missed;
        }

        /// <summary>
        /// Appui sur une action (flèche, Passe ou Dribble). La note la plus proche de cette action dans la fenêtre OK est jugée.
        /// Une mauvaise action consomme la note attendue comme ratée ; un appui sans note proche est un Raté sans effet.
        /// Les six actions suivent exactement la même règle : rien ici ne dépend de la difficulté.
        /// Renvoie null hors de la phase de rythme.
        /// </summary>
        public PressResult? Press(Lane lane, double time)
        {
            if (Phase != TurnPhase.Rhythm) return null;

            int sameLane = ClosestPendingNote(time, lane, sameLane: true);
            if (sameLane >= 0)
            {
                double offset = time - rules.Notes[sameLane].Time;
                Judgement judgement = rules.Windows.Judge(offset);
                int points = rules.Scoring.PointsFor(judgement);
                judgements[sameLane] = judgement;
                Score += points;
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

        /// <summary>Appui sur Espace. Accorde le bonus si le QTE est ouvert ; le tour se termine alors.</summary>
        public bool PressQte(double time)
        {
            if (Phase != TurnPhase.Qte) return false;
            if (time < rules.QteStart || time > rules.QteEnd) return false;

            QteSucceeded = true;
            Score += rules.Scoring.QteBonus;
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

        void Finish() => Phase = TurnPhase.Finished;
    }
}
