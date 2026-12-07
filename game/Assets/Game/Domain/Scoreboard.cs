namespace Game.Domain
{
    /// <summary>Tableau des buts : chaque round gagné vaut un but.</summary>
    public sealed class Scoreboard
    {
        public int PlayerGoals { get; private set; }
        public int CpuGoals { get; private set; }

        public void Record(RoundOutcome outcome)
        {
            if (outcome == RoundOutcome.PlayerWins) PlayerGoals++;
            else CpuGoals++;
        }
    }
}
