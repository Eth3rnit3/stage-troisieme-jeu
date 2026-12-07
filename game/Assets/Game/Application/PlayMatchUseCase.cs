using System;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// Cas d'usage « jouer un match » : enchaîne les rounds (un motif différent à chaque round),
    /// relance le beat au début de chacun, jusqu'à ce qu'un camp atteigne le nombre de buts requis.
    /// </summary>
    public sealed class PlayMatchUseCase
    {
        readonly RoundSettings settings;
        readonly IMusicClock clock;

        public PlayMatchUseCase(RoundSettings settings, IMusicClock clock)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Match = new Match(settings.GoalsToWin);
        }

        public Match Match { get; }
        /// <summary>Round en cours (ou dernier round joué), null avant le premier.</summary>
        public PlayRoundUseCase CurrentRound { get; private set; }

        public bool CanStartNextRound =>
            !Match.IsOver && (CurrentRound == null || CurrentRound.Round.Phase == RoundPhase.Finished);

        /// <summary>Prépare le round suivant et relance le beat après <paramref name="delaySeconds"/>.</summary>
        public PlayRoundUseCase StartNextRound(double delaySeconds)
        {
            if (Match.IsOver) throw new InvalidOperationException("Le match est terminé.");
            if (!CanStartNextRound) throw new InvalidOperationException("Le round en cours n'est pas terminé.");

            RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(Match.RoundsPlayed));
            CurrentRound = new PlayRoundUseCase(rules, clock, Match);
            clock.Start(delaySeconds);
            return CurrentRound;
        }
    }
}
