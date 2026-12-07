using System;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RapRoundTests
    {
        [Test]
        public void Press_OnTimeOnRightLane_ScoresPerfect()
        {
            var round = new RapRound(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 1.02);

            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(0, result.Value.NoteIndex);
            Assert.AreEqual(Judgement.Perfect, result.Value.Judgement);
            Assert.AreEqual(100, round.PlayerScore);
        }

        [Test]
        public void Press_SlightlyLate_ScoresOk()
        {
            var round = new RapRound(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 1.1);

            Assert.AreEqual(Judgement.Ok, result.Value.Judgement);
            Assert.AreEqual(50, round.PlayerScore);
        }

        [Test]
        public void Press_SameNoteTwice_OnlyScoresOnce()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Press(Lane.Left, 1.0);
            PressResult? second = round.Press(Lane.Left, 1.01);

            Assert.IsFalse(second.Value.ConsumedNote);
            Assert.AreEqual(Judgement.Miss, second.Value.Judgement);
            Assert.AreEqual(100, round.PlayerScore);
        }

        [Test]
        public void Press_WrongArrow_ConsumesExpectedNoteAsMiss()
        {
            var round = new RapRound(TestRounds.Rules());
            PressResult? wrong = round.Press(Lane.Down, 1.0);
            PressResult? late = round.Press(Lane.Left, 1.02);

            Assert.AreEqual(0, wrong.Value.NoteIndex);
            Assert.AreEqual(Judgement.Miss, wrong.Value.Judgement);
            Assert.AreEqual(Judgement.Miss, round.JudgementOf(0));
            Assert.IsFalse(late.Value.ConsumedNote);
            Assert.AreEqual(0, round.PlayerScore);
        }

        [Test]
        public void Press_WithNoNoteNearby_IsAMissWithoutEffect()
        {
            var round = new RapRound(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 0.5);

            Assert.IsFalse(result.Value.ConsumedNote);
            Assert.IsNull(round.JudgementOf(0));
        }

        [Test]
        public void Advance_PastOkWindow_MarksNoteMissed()
        {
            var round = new RapRound(TestRounds.Rules());
            CollectionAssert.IsEmpty(round.Advance(1.1));
            CollectionAssert.AreEqual(new[] { 0 }, round.Advance(1.2));
            Assert.AreEqual(Judgement.Miss, round.JudgementOf(0));
        }

        [Test]
        public void Advance_ToQteStart_OpensQteAndIgnoresArrows()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Advance(5.0);

            Assert.AreEqual(RoundPhase.Qte, round.Phase);
            Assert.IsNull(round.Press(Lane.Left, 5.0));
        }

        [Test]
        public void PressQte_InsideWindow_GivesBonusAndFinishes()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Advance(5.2);

            Assert.IsTrue(round.PressQte(5.2));
            Assert.IsTrue(round.QteSucceeded);
            Assert.AreEqual(300, round.PlayerScore);
            Assert.AreEqual(RoundPhase.Finished, round.Phase);
        }

        [Test]
        public void PressQte_BeforeQte_IsIgnored()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Advance(2.0);

            Assert.IsFalse(round.PressQte(2.0));
            Assert.AreEqual(0, round.PlayerScore);
        }

        [Test]
        public void QteNotPressed_FinishesWithoutBonusAfterWindow()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Advance(5.5);
            round.Advance(6.01);

            Assert.AreEqual(RoundPhase.Finished, round.Phase);
            Assert.IsFalse(round.QteSucceeded);
        }

        [Test]
        public void AllPerfectAndQte_BeatsCpu()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Press(Lane.Left, 1.0);
            round.Press(Lane.Up, 2.0);
            round.Press(Lane.Right, 3.0);
            round.Advance(5.1);
            round.PressQte(5.1);

            Assert.AreEqual(600, round.Result.PlayerScore);
            Assert.AreEqual(RoundOutcome.PlayerWins, round.Result.Outcome);
        }

        [Test]
        public void NoPress_CpuWins()
        {
            var round = new RapRound(TestRounds.Rules());
            round.Advance(5.0);
            round.Advance(7.0);

            Assert.AreEqual(0, round.Result.PlayerScore);
            Assert.AreEqual(RoundOutcome.CpuWins, round.Result.Outcome);
        }

        [Test]
        public void Tie_GoesToCpu()
        {
            Assert.AreEqual(RoundOutcome.CpuWins, new RoundResult(250, 250).Outcome);
            Assert.AreEqual(RoundOutcome.PlayerWins, new RoundResult(251, 250).Outcome);
        }

        [Test]
        public void Rules_RejectQteStartingBeforeLastNoteEnds()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoundRules(
                new[] { new Note(1.0, Lane.Left) },
                new TimingWindows(0.05, 0.12),
                new ScoringRules(100, 50, 300),
                qteStart: 1.1,
                qteDuration: 1.0,
                cpuScore: 100));
        }
    }
}
