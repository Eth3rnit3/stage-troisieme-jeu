using Game.Application;

namespace Game.Tests.EditMode
{
    /// <summary>Horloge pilotée par le test.</summary>
    sealed class FakeClock : IMusicClock
    {
        public double Now { get; set; }
        public int StartCount { get; private set; }

        public void Start(double delaySeconds)
        {
            Now = -delaySeconds;
            StartCount++;
        }
    }
}
