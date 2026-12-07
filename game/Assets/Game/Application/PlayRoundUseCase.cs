using System;
using System.Collections.Generic;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// Cas d'usage « jouer un round contre l'ordinateur » : relie les règles du round à l'horloge musicale
    /// et inscrit le but au match une seule fois, à la fin du round.
    /// </summary>
    public sealed class PlayRoundUseCase
    {
        readonly IMusicClock clock;
        readonly Match match;
        bool resultRecorded;

        public PlayRoundUseCase(RoundRules rules, IMusicClock clock, Match match)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.match = match ?? throw new ArgumentNullException(nameof(match));
            Round = new RapRound(rules);
            RoundNumber = match.CurrentRoundNumber;
        }

        public RapRound Round { get; }
        /// <summary>Numéro du round dans le match (à partir de 1).</summary>
        public int RoundNumber { get; }
        public Scoreboard Scoreboard => match.Scoreboard;
        public double Now => clock.Now;

        /// <summary>À appeler à chaque frame avant les appuis. Renvoie les notes ratées depuis l'appel précédent.</summary>
        public IReadOnlyList<int> Update()
        {
            IReadOnlyList<int> missed = Round.Advance(clock.Now);
            RecordResultIfFinished();
            return missed;
        }

        public PressResult? Press(Lane lane) => Round.Press(lane, clock.Now);

        public bool PressQte()
        {
            bool success = Round.PressQte(clock.Now);
            RecordResultIfFinished();
            return success;
        }

        void RecordResultIfFinished()
        {
            if (resultRecorded || Round.Phase != RoundPhase.Finished) return;
            match.RecordRound(Round.Result.Outcome);
            resultRecorded = true;
        }
    }
}
