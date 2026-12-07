namespace Game.Application
{
    /// <summary>Horloge musicale : secondes écoulées depuis le début du beat (négatif avant son départ).</summary>
    public interface IMusicClock
    {
        double Now { get; }
    }
}
