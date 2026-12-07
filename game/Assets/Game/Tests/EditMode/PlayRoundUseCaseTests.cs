using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class PlayRoundUseCaseTests
    {
        sealed class FakeClock : IMusicClock
        {
            public double Now { get; set; }
        }

        [Test]
        public void WinningRound_RecordsOneGoalForPlayer()
        {
            var clock = new FakeClock();
            var scoreboard = new Scoreboard();
            var useCase = new PlayRoundUseCase(TestRounds.Rules(), clock, scoreboard);

            foreach (Note note in useCase.Round.Notes)
            {
                clock.Now = note.Time;
                useCase.Update();
                useCase.Press(note.Lane);
            }
            clock.Now = 5.3;
            useCase.Update();
            Assert.IsTrue(useCase.PressQte());
            useCase.Update();

            Assert.AreEqual(1, scoreboard.PlayerGoals);
            Assert.AreEqual(0, scoreboard.CpuGoals);
        }

        [Test]
        public void LosingRound_RecordsOneGoalForCpu_OnlyOnce()
        {
            var clock = new FakeClock();
            var scoreboard = new Scoreboard();
            var useCase = new PlayRoundUseCase(TestRounds.Rules(), clock, scoreboard);

            clock.Now = 5.0;
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, useCase.Update());
            clock.Now = 6.5;
            useCase.Update();
            useCase.Update();

            Assert.AreEqual(RoundOutcome.CpuWins, useCase.Round.Result.Outcome);
            Assert.AreEqual(0, scoreboard.PlayerGoals);
            Assert.AreEqual(1, scoreboard.CpuGoals);
        }

        [Test]
        public void DefaultRound_CanBeWonButNotWithOnlyOkHits()
        {
            RoundRules rules = RoundRulesFactory.Create(new RoundSettings());

            Assert.AreEqual(16, rules.Notes.Count);
            Assert.Greater(rules.MaxPlayerScore, rules.CpuScore);
            int allOkWithQte = rules.Notes.Count * rules.Scoring.OkPoints + rules.Scoring.QteBonus;
            Assert.LessOrEqual(allOkWithQte, rules.CpuScore);
        }
    }
}
