namespace Game.Application
{
    /// <summary>Horloge musicale : secondes écoulées depuis le début du beat (négatif avant son départ).</summary>
    public interface IMusicClock
    {
        double Now { get; }

        /// <summary>(Re)lance le beat depuis son début dans <paramref name="delaySeconds"/> secondes ; Now vaut 0 à cet instant.</summary>
        void Start(double delaySeconds);
    }
}
