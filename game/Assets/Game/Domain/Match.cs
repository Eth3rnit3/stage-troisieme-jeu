using System;

namespace Game.Domain
{
    /// <summary>Un match : une suite de rounds, chaque round gagné vaut un but, le premier à <see cref="GoalsToWin"/> buts gagne.</summary>
    public sealed class Match
    {
        public Match(int goalsToWin)
        {
            if (goalsToWin < 1) throw new ArgumentOutOfRangeException(nameof(goalsToWin), "Il faut au moins un but pour gagner.");
            GoalsToWin = goalsToWin;
        }

        public int GoalsToWin { get; }
        public Scoreboard Scoreboard { get; } = new Scoreboard();
        public int RoundsPlayed => Scoreboard.PlayerGoals + Scoreboard.CpuGoals;
        /// <summary>Numéro (à partir de 1) du round en cours ou du prochain round.</summary>
        public int CurrentRoundNumber => RoundsPlayed + 1;
        public bool IsOver => Scoreboard.PlayerGoals >= GoalsToWin || Scoreboard.CpuGoals >= GoalsToWin;

        /// <summary>Vainqueur du match, ou null tant qu'il n'est pas terminé.</summary>
        public RoundOutcome? Winner
        {
            get
            {
                if (Scoreboard.PlayerGoals >= GoalsToWin) return RoundOutcome.PlayerWins;
                if (Scoreboard.CpuGoals >= GoalsToWin) return RoundOutcome.CpuWins;
                return null;
            }
        }

        public void RecordRound(RoundOutcome outcome)
        {
            if (IsOver) throw new InvalidOperationException("Le match est déjà terminé.");
            Scoreboard.Record(outcome);
        }
    }
}
