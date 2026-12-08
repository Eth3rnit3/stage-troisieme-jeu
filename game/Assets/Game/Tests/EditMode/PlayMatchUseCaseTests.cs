using System;
using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class PlayMatchUseCaseTests
    {
        /// <summary>Joue les deux tours : le joueur tout parfait (gagne toujours) ou sans rien toucher (perd toujours).</summary>
        static void PlayRound(PlayRoundUseCase round, FakeClock clock, bool playerPerfect)
        {
            if (playerPerfect)
            {
                foreach (Note note in round.Notes)
                {
                    clock.Now = note.Time;
                    round.Update();
                    round.Press(note.Lane);
                }
                clock.Now = round.Rules.QteStart;
                round.Update();
                round.PressQte();
            }
            else
            {
                clock.Now = round.Rules.QteEnd + 0.1;
                round.Update();
            }

            Assert.AreEqual(BattlePhase.CpuTurn, round.Phase);
            for (double t = clock.Now; round.Phase != BattlePhase.Finished; t += 0.01)
            {
                Assert.Less(t, round.Rules.QteEnd + 1, "Le tour de l'ordinateur doit se terminer.");
                clock.Now = t;
                round.PlayDueCpuPresses();
                round.Update();
                round.PlayDueCpuQte();
            }
        }

        static void WinCurrentRound(PlayRoundUseCase round, FakeClock clock) => PlayRound(round, clock, true);

        static void LoseCurrentRound(PlayRoundUseCase round, FakeClock clock) => PlayRound(round, clock, false);

        static PlayMatchUseCase NewMatch(FakeClock clock) => new PlayMatchUseCase(new RoundSettings(), clock, new Random(1234));

        [Test]
        public void StartNextRound_RestartsTheBeatAndUsesANewPattern()
        {
            var clock = new FakeClock();
            var useCase = NewMatch(clock);

            PlayRoundUseCase first = useCase.StartNextRound(0.3);
            Assert.AreEqual(1, clock.StartCount);
            Assert.AreEqual(1, first.RoundNumber);
            WinCurrentRound(first, clock);
            Assert.AreEqual(2, clock.StartCount, "Le beat repart aussi pour le tour de l'ordinateur.");

            PlayRoundUseCase second = useCase.StartNextRound(0.3);
            Assert.AreEqual(3, clock.StartCount);
            Assert.AreEqual(2, second.RoundNumber);
            Assert.AreEqual(-0.3, clock.Now, 1e-9, "Le beat repart de zéro.");
            Assert.AreNotEqual(first.Notes[0].Lane, second.Notes[0].Lane, "Le round 2 a son propre motif.");
        }

        [Test]
        public void StartNextRound_BeforeCurrentRoundEnds_Throws()
        {
            var useCase = NewMatch(new FakeClock());
            useCase.StartNextRound(0);

            Assert.Throws<InvalidOperationException>(() => useCase.StartNextRound(0));
        }

        [Test]
        public void PlayerWinsTwoRounds_WinsMatchTwoZero()
        {
            var clock = new FakeClock();
            var useCase = NewMatch(clock);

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
            var useCase = NewMatch(clock);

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
