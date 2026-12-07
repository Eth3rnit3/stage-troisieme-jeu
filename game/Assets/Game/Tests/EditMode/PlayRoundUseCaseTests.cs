using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class PlayRoundUseCaseTests
    {
        [Test]
        public void WinningRound_RecordsOneGoalForPlayer()
        {
            var clock = new FakeClock();
            var match = new Match(2);
            var useCase = new PlayRoundUseCase(TestRounds.Rules(), clock, match);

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

            Assert.AreEqual(1, match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, match.Scoreboard.CpuGoals);
        }

        [Test]
        public void LosingRound_RecordsOneGoalForCpu_OnlyOnce()
        {
            var clock = new FakeClock();
            var match = new Match(2);
            var useCase = new PlayRoundUseCase(TestRounds.Rules(), clock, match);

            clock.Now = 5.0;
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, useCase.Update());
            clock.Now = 6.5;
            useCase.Update();
            useCase.Update();

            Assert.AreEqual(RoundOutcome.CpuWins, useCase.Round.Result.Outcome);
            Assert.AreEqual(0, match.Scoreboard.PlayerGoals);
            Assert.AreEqual(1, match.Scoreboard.CpuGoals);
        }

        [Test]
        public void EveryRoundPattern_CanBeWonButNotWithOnlyOkHits()
        {
            var settings = new RoundSettings();
            for (int roundIndex = 0; roundIndex < 3; roundIndex++)
            {
                RoundRules rules = RoundRulesFactory.Create(settings, BeatPattern.ForRound(roundIndex));

                Assert.AreEqual(16, rules.Notes.Count, $"Round {roundIndex + 1}");
                Assert.Greater(rules.MaxPlayerScore, rules.CpuScore, $"Round {roundIndex + 1}");
                int allOkWithQte = rules.Notes.Count * rules.Scoring.OkPoints + rules.Scoring.QteBonus;
                Assert.LessOrEqual(allOkWithQte, rules.CpuScore, $"Round {roundIndex + 1}");
            }
        }
    }
}
