using System;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class RapTurnTests
    {
        [Test]
        public void Press_OnTimeOnRightLane_ScoresPerfect()
        {
            var round = new RapTurn(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 1.02);

            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(0, result.Value.NoteIndex);
            Assert.AreEqual(Judgement.Perfect, result.Value.Judgement);
            Assert.AreEqual(100, round.Score);
        }

        [Test]
        public void Press_SlightlyLate_ScoresOk()
        {
            var round = new RapTurn(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 1.1);

            Assert.AreEqual(Judgement.Ok, result.Value.Judgement);
            Assert.AreEqual(50, round.Score);
        }

        [Test]
        public void Press_SameNoteTwice_OnlyScoresOnce()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Press(Lane.Left, 1.0);
            PressResult? second = round.Press(Lane.Left, 1.01);

            Assert.IsFalse(second.Value.ConsumedNote);
            Assert.AreEqual(Judgement.Miss, second.Value.Judgement);
            Assert.AreEqual(100, round.Score);
        }

        [Test]
        public void Press_WrongArrow_ConsumesExpectedNoteAsMiss()
        {
            var round = new RapTurn(TestRounds.Rules());
            PressResult? wrong = round.Press(Lane.Down, 1.0);
            PressResult? late = round.Press(Lane.Left, 1.02);

            Assert.AreEqual(0, wrong.Value.NoteIndex);
            Assert.AreEqual(Judgement.Miss, wrong.Value.Judgement);
            Assert.AreEqual(Judgement.Miss, round.JudgementOf(0));
            Assert.IsFalse(late.Value.ConsumedNote);
            Assert.AreEqual(0, round.Score);
        }

        [Test]
        public void Press_WithNoNoteNearby_IsAMissWithoutEffect()
        {
            var round = new RapTurn(TestRounds.Rules());
            PressResult? result = round.Press(Lane.Left, 0.5);

            Assert.IsFalse(result.Value.ConsumedNote);
            Assert.IsNull(round.JudgementOf(0));
        }

        [Test]
        public void Advance_PastOkWindow_MarksNoteMissed()
        {
            var round = new RapTurn(TestRounds.Rules());
            CollectionAssert.IsEmpty(round.Advance(1.1));
            CollectionAssert.AreEqual(new[] { 0 }, round.Advance(1.2));
            Assert.AreEqual(Judgement.Miss, round.JudgementOf(0));
        }

        [Test]
        public void Advance_ToQteStart_OpensQteAndIgnoresArrows()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Advance(5.0);

            Assert.AreEqual(TurnPhase.Qte, round.Phase);
            Assert.IsNull(round.Press(Lane.Left, 5.0));
        }

        [Test]
        public void PressQte_InsideWindow_GivesBonusAndFinishes()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Advance(5.2);

            Assert.IsTrue(round.PressQte(5.2));
            Assert.IsTrue(round.QteSucceeded);
            Assert.AreEqual(300, round.Score);
            Assert.AreEqual(TurnPhase.Finished, round.Phase);
        }

        [Test]
        public void PressQte_BeforeQte_IsIgnored()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Advance(2.0);

            Assert.IsFalse(round.PressQte(2.0));
            Assert.AreEqual(0, round.Score);
        }

        [Test]
        public void QteNotPressed_FinishesWithoutBonusAfterWindow()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Advance(5.5);
            round.Advance(6.01);

            Assert.AreEqual(TurnPhase.Finished, round.Phase);
            Assert.IsFalse(round.QteSucceeded);
        }

        [Test]
        public void AllPerfectAndQte_ReachesMaxScore()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Press(Lane.Left, 1.0);
            round.Press(Lane.Up, 2.0);
            round.Press(Lane.Right, 3.0);
            round.Advance(5.1);
            round.PressQte(5.1);

            Assert.AreEqual(600, round.Score);
            Assert.AreEqual(round.Rules.MaxScore, round.Score);
            Assert.IsTrue(round.IsFinished);
        }

        [Test]
        public void NoPress_FinishesWithZero()
        {
            var round = new RapTurn(TestRounds.Rules());
            round.Advance(5.0);
            round.Advance(7.0);

            Assert.IsTrue(round.IsFinished);
            Assert.AreEqual(0, round.Score);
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
                qteDuration: 1.0));
        }
    }
}
