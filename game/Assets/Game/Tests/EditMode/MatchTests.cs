using System;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class MatchTests
    {
        [Test]
        public void NewMatch_IsZeroZeroAndNotOver()
        {
            var match = new Match(2);

            Assert.AreEqual(0, match.RoundsPlayed);
            Assert.AreEqual(1, match.CurrentRoundNumber);
            Assert.IsFalse(match.IsOver);
            Assert.IsNull(match.Winner);
        }

        [Test]
        public void OneGoal_IsNotEnoughToWin()
        {
            var match = new Match(2);
            match.RecordRound(RoundOutcome.PlayerWins);

            Assert.IsFalse(match.IsOver);
            Assert.AreEqual(2, match.CurrentRoundNumber);
        }

        [Test]
        public void FirstToTwoGoals_WinsTheMatch()
        {
            var match = new Match(2);
            match.RecordRound(RoundOutcome.CpuWins);
            match.RecordRound(RoundOutcome.PlayerWins);
            Assert.IsFalse(match.IsOver, "1–1 : il faut un round décisif.");

            match.RecordRound(RoundOutcome.PlayerWins);

            Assert.IsTrue(match.IsOver);
            Assert.AreEqual(RoundOutcome.PlayerWins, match.Winner);
            Assert.AreEqual(2, match.Scoreboard.PlayerGoals);
            Assert.AreEqual(1, match.Scoreboard.CpuGoals);
            Assert.AreEqual(3, match.RoundsPlayed);
        }

        [Test]
        public void CpuTwoZero_WinsTheMatch()
        {
            var match = new Match(2);
            match.RecordRound(RoundOutcome.CpuWins);
            match.RecordRound(RoundOutcome.CpuWins);

            Assert.AreEqual(RoundOutcome.CpuWins, match.Winner);
        }

        [Test]
        public void RecordingAfterTheEnd_Throws()
        {
            var match = new Match(1);
            match.RecordRound(RoundOutcome.PlayerWins);

            Assert.Throws<InvalidOperationException>(() => match.RecordRound(RoundOutcome.CpuWins));
        }

        [Test]
        public void GoalsToWin_MustBePositive()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Match(0));
        }
    }
}
