using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class PlayRoundUseCaseTests
    {
        const double Pause = 1.0;
        const double Delay = 0.3;

        static readonly CpuPlan CpuDoesNothing = new CpuPlan(new CpuPress[0], null);

        static PlayRoundUseCase Create(FakeClock clock, Match match, CpuPlan plan) =>
            new PlayRoundUseCase(TestRounds.Rules(), clock, match, plan, Pause, Delay);

        static void PlayerHitsEverything(PlayRoundUseCase useCase, FakeClock clock, bool qte)
        {
            foreach (Note note in useCase.Notes)
            {
                clock.Now = note.Time;
                useCase.Update();
                useCase.Press(note.Lane);
            }
            clock.Now = 5.3;
            useCase.Update();
            if (qte) Assert.IsTrue(useCase.PressQte());
            else
            {
                clock.Now = 6.1;
                useCase.Update();
            }
        }

        /// <summary>Fait avancer le tour de l'ordinateur pas à pas, comme l'affichage le ferait.</summary>
        static void RunCpuTurn(PlayRoundUseCase useCase, FakeClock clock)
        {
            for (double t = clock.Now; t <= 6.5; t += 0.01)
            {
                clock.Now = t;
                useCase.PlayDueCpuPresses();
                useCase.Update();
                useCase.PlayDueCpuQte();
            }
        }

        [Test]
        public void PlayerTurnEnds_RestartsTheBeatForTheCpu_WithoutScoringYet()
        {
            var clock = new FakeClock();
            var match = new Match(2);
            var useCase = Create(clock, match, CpuDoesNothing);
            Assert.AreEqual(BattlePhase.PlayerTurn, useCase.Phase);
            Assert.AreEqual(Side.Player, useCase.ActiveSide);

            PlayerHitsEverything(useCase, clock, qte: true);

            Assert.AreEqual(BattlePhase.CpuTurn, useCase.Phase);
            Assert.AreEqual(Side.Cpu, useCase.ActiveSide);
            Assert.AreEqual(1, clock.StartCount, "Le beat repart pour le tour de l'ordinateur.");
            Assert.AreEqual(-(Pause + Delay), clock.Now, 1e-9);
            Assert.AreEqual(600, useCase.Battle.PlayerTurn.Score);
            Assert.AreEqual(0, match.Scoreboard.PlayerGoals + match.Scoreboard.CpuGoals, "Pas de but avant la fin des deux tours.");
        }

        [Test]
        public void PlayerBeatsCpu_RecordsOneGoalForPlayer_OnlyOnce()
        {
            var clock = new FakeClock();
            var match = new Match(2);
            var useCase = Create(clock, match, CpuDoesNothing);

            PlayerHitsEverything(useCase, clock, qte: true);
            RunCpuTurn(useCase, clock);
            useCase.Update();

            Assert.AreEqual(BattlePhase.Finished, useCase.Phase);
            Assert.AreEqual(RoundOutcome.PlayerWins, useCase.Battle.Result.Outcome);
            Assert.AreEqual(600, useCase.Battle.Result.PlayerScore);
            Assert.AreEqual(0, useCase.Battle.Result.CpuScore);
            Assert.AreEqual(1, match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, match.Scoreboard.CpuGoals);
        }

        [Test]
        public void EqualScores_GiveTheRoundToTheCpu()
        {
            var clock = new FakeClock();
            var match = new Match(2);
            var cpuPlan = new CpuPlan(new[]
            {
                new CpuPress(1.0, Lane.Left), new CpuPress(2.0, Lane.Up), new CpuPress(3.0, Lane.Right),
            }, null);
            var useCase = Create(clock, match, cpuPlan);

            PlayerHitsEverything(useCase, clock, qte: false);
            RunCpuTurn(useCase, clock);

            Assert.AreEqual(300, useCase.Battle.Result.PlayerScore);
            Assert.AreEqual(300, useCase.Battle.Result.CpuScore);
            Assert.AreEqual(RoundOutcome.CpuWins, useCase.Battle.Result.Outcome);
            Assert.AreEqual(1, match.Scoreboard.CpuGoals);
        }

        [Test]
        public void CpuPresses_AreJudgedWithTheSameRules()
        {
            var clock = new FakeClock();
            var cpuPlan = new CpuPlan(new[] { new CpuPress(1.01, Lane.Left), new CpuPress(2.1, Lane.Up) }, 5.3);
            var useCase = Create(clock, new Match(2), cpuPlan);
            clock.Now = 6.5;
            useCase.Update();
            Assert.AreEqual(BattlePhase.CpuTurn, useCase.Phase);

            clock.Now = 2.2;
            var results = useCase.PlayDueCpuPresses();
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(Judgement.Perfect, results[0].Judgement);
            Assert.AreEqual(Judgement.Ok, results[1].Judgement);
            CollectionAssert.IsEmpty(useCase.PlayDueCpuPresses(), "Chaque appui n'est joué qu'une fois.");

            clock.Now = 3.2;
            CollectionAssert.AreEqual(new[] { 2 }, useCase.Update(), "La note non jouée par l'ordi est ratée.");

            clock.Now = 5.3;
            useCase.Update();
            Assert.IsTrue(useCase.PlayDueCpuQte());
            Assert.AreEqual(100 + 50 + 300, useCase.Battle.CpuTurn.Score);
            Assert.AreEqual(BattlePhase.Finished, useCase.Phase);
        }

        [Test]
        public void PlayerInput_IsIgnoredDuringTheCpuTurn()
        {
            var clock = new FakeClock();
            var useCase = Create(clock, new Match(2), CpuDoesNothing);
            clock.Now = 6.5;
            useCase.Update();

            clock.Now = 1.0;
            Assert.IsNull(useCase.Press(Lane.Left));
            clock.Now = 5.3;
            useCase.Update();
            Assert.IsFalse(useCase.PressQte());
            Assert.AreEqual(0, useCase.Battle.CpuTurn.Score);
        }
    }
}
