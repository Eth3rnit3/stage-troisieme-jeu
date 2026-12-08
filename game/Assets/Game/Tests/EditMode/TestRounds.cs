using Game.Domain;

namespace Game.Tests.EditMode
{
    /// <summary>Tour de test : 3 notes à 1 s, 2 s, 3 s ; QTE de 5 s à 6 s ; score max 600.</summary>
    static class TestRounds
    {
        public static RoundRules Rules() => new RoundRules(
            new[]
            {
                new Note(1.0, Lane.Left),
                new Note(2.0, Lane.Up),
                new Note(3.0, Lane.Right),
            },
            new TimingWindows(0.05, 0.12),
            new ScoringRules(100, 50, 300),
            qteStart: 5.0,
            qteDuration: 1.0);
    }
}
