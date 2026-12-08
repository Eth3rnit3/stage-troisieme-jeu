using System;
using System.Linq;
using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class CpuRapperTests
    {
        static RoundRules RealRules(int roundIndex) =>
            RoundRulesFactory.Create(new RoundSettings(), BeatPattern.ForRound(roundIndex));

        static readonly CpuSkill DefaultSkill = new RoundSettings().CpuSkill;

        /// <summary>Joue un plan avec les règles de jugement, comme le cas d'usage.</summary>
        static RapTurn Perform(RoundRules rules, CpuPlan plan)
        {
            var turn = new RapTurn(rules);
            foreach (CpuPress press in plan.Presses)
            {
                turn.Advance(press.Time);
                turn.Press(press.Lane, press.Time);
            }
            turn.Advance(rules.QteStart);
            if (plan.QtePressTime.HasValue) turn.PressQte(plan.QtePressTime.Value);
            turn.Advance(rules.QteEnd + 1);
            return turn;
        }

        [Test]
        public void SameSeed_GivesTheSamePlan()
        {
            RoundRules rules = RealRules(0);
            CpuPlan a = CpuRapper.Plan(rules, DefaultSkill, new Random(42));
            CpuPlan b = CpuRapper.Plan(rules, DefaultSkill, new Random(42));

            CollectionAssert.AreEqual(a.Presses.Select(p => p.Time), b.Presses.Select(p => p.Time));
            CollectionAssert.AreEqual(a.Presses.Select(p => p.Lane), b.Presses.Select(p => p.Lane));
            Assert.AreEqual(a.QtePressTime, b.QtePressTime);
        }

        [Test]
        public void PerfectSkill_GetsPerfectsButNeverTheMaxScore()
        {
            var flawless = new CpuSkill(1, 0, 1);
            for (int round = 0; round < 3; round++)
            for (int seed = 1; seed <= 50; seed++)
            {
                RoundRules rules = RealRules(round);
                RapTurn turn = Perform(rules, CpuRapper.Plan(rules, flawless, new Random(seed)));
                Assert.Less(turn.Score, rules.MaxScore, "Un joueur parfait doit toujours gagner.");
                int perfects = Enumerable.Range(0, rules.Notes.Count).Count(i => turn.JudgementOf(i) == Judgement.Perfect);
                Assert.AreEqual(rules.Notes.Count - 1, perfects);
            }
        }

        [Test]
        public void DefaultSkill_NeverReachesTheMaxScore()
        {
            for (int round = 0; round < 3; round++)
            for (int seed = 1; seed <= 300; seed++)
            {
                RoundRules rules = RealRules(round);
                Assert.Less(Perform(rules, CpuRapper.Plan(rules, DefaultSkill, new Random(seed))).Score, rules.MaxScore);
            }
        }

        [Test]
        public void OkSkill_IsJudgedOkByTheRules()
        {
            RoundRules rules = RealRules(2);
            RapTurn turn = Perform(rules, CpuRapper.Plan(rules, new CpuSkill(0, 1, 0), new Random(7)));
            for (int i = 0; i < rules.Notes.Count; i++)
                Assert.AreEqual(Judgement.Ok, turn.JudgementOf(i), $"Note {i}");
            Assert.AreEqual(rules.Notes.Count * rules.Scoring.OkPoints, turn.Score);
        }

        [Test]
        public void MissSkill_PlaysNothingAndScoresZero()
        {
            RoundRules rules = RealRules(1);
            CpuPlan plan = CpuRapper.Plan(rules, new CpuSkill(0, 0, 0), new Random(3));
            CollectionAssert.IsEmpty(plan.Presses);
            Assert.IsNull(plan.QtePressTime);
            RapTurn turn = Perform(rules, plan);
            Assert.AreEqual(0, turn.Score);
            Assert.AreEqual(Judgement.Miss, turn.JudgementOf(0));
        }

        [Test]
        public void DefaultSkill_MatchesItsCalibration()
        {
            RoundRules rules = RealRules(0);
            int perfect = 0, ok = 0, miss = 0, qte = 0;
            const int Rounds = 400;
            for (int seed = 1; seed <= Rounds; seed++)
            {
                RapTurn turn = Perform(rules, CpuRapper.Plan(rules, DefaultSkill, new Random(seed)));
                for (int i = 0; i < rules.Notes.Count; i++)
                {
                    Judgement? j = turn.JudgementOf(i);
                    if (j == Judgement.Perfect) perfect++;
                    else if (j == Judgement.Ok) ok++;
                    else miss++;
                }
                if (turn.QteSucceeded) qte++;
            }
            double total = perfect + ok + miss;
            Assert.AreEqual(0.55, perfect / total, 0.03);
            Assert.AreEqual(0.30, ok / total, 0.03);
            Assert.AreEqual(0.15, miss / total, 0.03);
            Assert.AreEqual(0.70, qte / (double)Rounds, 0.06);
        }

        [Test]
        public void Skill_RejectsImpossibleChances()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CpuSkill(0.8, 0.3, 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CpuSkill(0.5, 0.3, 1.5));
        }
    }
}
