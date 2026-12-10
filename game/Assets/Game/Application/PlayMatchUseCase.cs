using System;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// Cas d'usage « jouer un match » : enchaîne les rounds (un motif différent à chaque round, joué
    /// par le joueur puis par l'ordinateur), relance le beat au début de chacun, jusqu'à ce qu'un camp atteigne le nombre de buts requis.
    /// </summary>
    public sealed class PlayMatchUseCase
    {
        readonly RoundSettings settings;
        readonly IMusicClock clock;
        readonly Random random;

        /// <param name="random">Tirage du jeu de l'ordinateur ; passer une graine fixe pour un match reproductible.</param>
        /// <param name="difficulty">Choisit les motifs (4 ou 6 actions) ; le tempo et le morceau restent ceux de <paramref name="settings"/>.</param>
        public PlayMatchUseCase(RoundSettings settings, IMusicClock clock, Random random = null, Difficulty difficulty = Difficulty.Normal)
        {
            LaneSet.For(difficulty); // Valide la valeur.
            Difficulty = difficulty;
            this.random = random ?? new Random();
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Match = new Match(settings.GoalsToWin);
        }

        public Match Match { get; }
        public Difficulty Difficulty { get; }
        /// <summary>Round en cours (ou dernier round joué), null avant le premier.</summary>
        public PlayRoundUseCase CurrentRound { get; private set; }

        public bool CanStartNextRound =>
            !Match.IsOver && (CurrentRound == null || CurrentRound.Phase == BattlePhase.Finished);

        /// <summary>Prépare le round suivant et relance le beat après <paramref name="delaySeconds"/>.</summary>
        public PlayRoundUseCase StartNextRound(double delaySeconds)
        {
            if (Match.IsOver) throw new InvalidOperationException("Le match est terminé.");
            if (!CanStartNextRound) throw new InvalidOperationException("Le round en cours n'est pas terminé.");

            RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(Match.RoundsPlayed, Difficulty));
            CpuPlan cpuPlan = CpuRapper.Plan(rules, settings.CpuSkill, random);
            CurrentRound = new PlayRoundUseCase(rules, clock, Match, cpuPlan, settings.PauseBetweenTurnsSeconds, delaySeconds);
            clock.Start(delaySeconds);
            return CurrentRound;
        }
    }
}
