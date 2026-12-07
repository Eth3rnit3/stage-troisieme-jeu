namespace Game.Domain
{
    public enum RoundOutcome
    {
        PlayerWins,
        CpuWins
    }

    /// <summary>Résultat d'un round terminé.</summary>
    public sealed class RoundResult
    {
        public RoundResult(int playerScore, int cpuScore)
        {
            PlayerScore = playerScore;
            CpuScore = cpuScore;
            // Le joueur doit battre le score adverse : une égalité donne le round à l'ordinateur.
            Outcome = playerScore > cpuScore ? RoundOutcome.PlayerWins : RoundOutcome.CpuWins;
        }

        public int PlayerScore { get; }
        public int CpuScore { get; }
        public RoundOutcome Outcome { get; }
    }
}
