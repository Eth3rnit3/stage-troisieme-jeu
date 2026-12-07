using System;
using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class PlayMatchUseCaseTests
    {
        static void WinCurrentRound(PlayRoundUseCase round, FakeClock clock)
        {
            foreach (Note note in round.Round.Notes)
            {
                clock.Now = note.Time;
                round.Update();
                round.Press(note.Lane);
            }
            clock.Now = round.Round.Rules.QteStart;
            round.Update();
            round.PressQte();
        }

        static void LoseCurrentRound(PlayRoundUseCase round, FakeClock clock)
        {
            clock.Now = round.Round.Rules.QteEnd + 0.1;
            round.Update();
            round.Update();
        }

        [Test]
        public void StartNextRound_RestartsTheBeatAndUsesANewPattern()
        {
            var clock = new FakeClock();
            var useCase = new PlayMatchUseCase(new RoundSettings(), clock);

            PlayRoundUseCase first = useCase.StartNextRound(0.3);
            Assert.AreEqual(1, clock.StartCount);
            Assert.AreEqual(1, first.RoundNumber);
            WinCurrentRound(first, clock);

            PlayRoundUseCase second = useCase.StartNextRound(0.3);
            Assert.AreEqual(2, clock.StartCount);
            Assert.AreEqual(2, second.RoundNumber);
            Assert.AreEqual(-0.3, clock.Now, 1e-9, "Le beat repart de zéro.");
            Assert.AreNotEqual(first.Round.Notes[0].Lane, second.Round.Notes[0].Lane, "Le round 2 a son propre motif.");
        }

        [Test]
        public void StartNextRound_BeforeCurrentRoundEnds_Throws()
        {
            var useCase = new PlayMatchUseCase(new RoundSettings(), new FakeClock());
            useCase.StartNextRound(0);

            Assert.Throws<InvalidOperationException>(() => useCase.StartNextRound(0));
        }

        [Test]
        public void PlayerWinsTwoRounds_WinsMatchTwoZero()
        {
            var clock = new FakeClock();
            var useCase = new PlayMatchUseCase(new RoundSettings(), clock);

            WinCurrentRound(useCase.StartNextRound(0), clock);
            Assert.IsTrue(useCase.CanStartNextRound);
            WinCurrentRound(useCase.StartNextRound(0), clock);

            Assert.IsTrue(useCase.Match.IsOver);
            Assert.AreEqual(RoundOutcome.PlayerWins, useCase.Match.Winner);
            Assert.IsFalse(useCase.CanStartNextRound);
            Assert.Throws<InvalidOperationException>(() => useCase.StartNextRound(0));
        }

        [Test]
        public void OneAll_PlaysADecidingThirdRound()
        {
            var clock = new FakeClock();
            var useCase = new PlayMatchUseCase(new RoundSettings(), clock);

            WinCurrentRound(useCase.StartNextRound(0), clock);
            LoseCurrentRound(useCase.StartNextRound(0), clock);
            Assert.IsFalse(useCase.Match.IsOver);

            LoseCurrentRound(useCase.StartNextRound(0), clock);

            Assert.AreEqual(RoundOutcome.CpuWins, useCase.Match.Winner);
            Assert.AreEqual(1, useCase.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(2, useCase.Match.Scoreboard.CpuGoals);
        }
    }
}
