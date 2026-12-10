using System;
using System.Collections.Generic;
using System.Linq;
using Game.Application;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Mode Difficile (six actions) : motifs, jugement de chaque action, tour de l'ordinateur, match complet, et mode Normal
    /// inchangé. Tout est en C# pur : la touche ou le bouton qui déclenche une action n'apparaît nulle part ici.
    /// </summary>
    public class HardModeTests
    {
        static readonly Lane[] AllSix = { Lane.Left, Lane.Down, Lane.Up, Lane.Right, Lane.Pass, Lane.Dribble };

        static IEnumerable<int> Rounds() => Enumerable.Range(0, 3);

        // ---------------------------------------------------------------- Actions disponibles

        [Test]
        public void LaneSet_Normal_HasTheFourDirections_Hard_AddsPassThenDribble()
        {
            CollectionAssert.AreEqual(new[] { Lane.Left, Lane.Down, Lane.Up, Lane.Right }, LaneSet.For(Difficulty.Normal));
            CollectionAssert.AreEqual(AllSix, LaneSet.For(Difficulty.Hard));
            Assert.AreEqual(6, AllSix.Distinct().Count(), "Six actions logiques distinctes.");
            Assert.IsFalse(LaneSet.Contains(Difficulty.Normal, Lane.Pass));
            Assert.IsTrue(LaneSet.Contains(Difficulty.Hard, Lane.Dribble));
            Assert.Throws<ArgumentOutOfRangeException>(() => LaneSet.For((Difficulty)7));
        }

        // ---------------------------------------------------------------- Motifs

        [Test]
        public void NormalPatterns_AreExactlyTheFormerOnes_AndUseOnlyTheFourDirections([ValueSource(nameof(Rounds))] int round)
        {
            IReadOnlyList<BeatStep> former = round == 0 ? BeatPattern.Default : round == 1 ? BeatPattern.Round2 : BeatPattern.Round3;
            Assert.AreSame(former, BeatPattern.ForRound(round), "ForRound(i) sans difficulté = Normal.");
            Assert.AreSame(former, BeatPattern.ForRound(round, Difficulty.Normal));
            Assert.IsTrue(former.All(step => LaneSet.Contains(Difficulty.Normal, step.Lane)));
        }

        [Test]
        public void HardPatterns_UseAllSixActions_OnTheSameBeatsAsNormal_NeverTwoAtOnce([ValueSource(nameof(Rounds))] int round)
        {
            IReadOnlyList<BeatStep> hard = BeatPattern.ForRound(round, Difficulty.Hard);
            IReadOnlyList<BeatStep> normal = BeatPattern.ForRound(round, Difficulty.Normal);

            CollectionAssert.AreEqual(normal.Select(s => s.Beat), hard.Select(s => s.Beat),
                "Mêmes instants qu'en Normal : la difficulté vient du nombre d'actions, pas du tempo ni de la densité.");
            Assert.AreEqual(hard.Count, hard.Select(s => s.Beat).Distinct().Count(), "Aucun appui simultané.");
            CollectionAssert.IsOrdered(hard.Select(s => s.Beat).ToList());
            CollectionAssert.IsSubsetOf(AllSix, hard.Select(s => s.Lane).Distinct().ToList(), "Les six actions apparaissent dans chaque round.");
        }

        [Test]
        public void HardRound1_IntroducesPass_ThenDribble_Progressively()
        {
            IReadOnlyList<BeatStep> steps = BeatPattern.ForRound(0, Difficulty.Hard);
            double firstPass = steps.First(s => s.Lane == Lane.Pass).Beat;
            double firstDribble = steps.First(s => s.Lane == Lane.Dribble).Beat;

            Assert.IsTrue(steps.Where(s => s.Beat < 4).All(s => LaneSet.Contains(Difficulty.Normal, s.Lane)),
                "1re mesure : seulement les flèches déjà connues.");
            Assert.That(firstPass, Is.GreaterThanOrEqualTo(4).And.LessThan(8), "Passe arrive en 2e mesure, seule nouveauté.");
            Assert.That(firstDribble, Is.GreaterThanOrEqualTo(8), "Dribble arrive après Passe, en 3e mesure.");
            Assert.AreEqual(1, steps.Count(s => s.Beat < 8 && s.Lane == Lane.Pass), "Une seule Passe pendant son introduction.");
            Assert.AreEqual(Math.Floor(firstPass), firstPass, "Première Passe sur un temps (pas un contretemps).");
            Assert.AreEqual(Math.Floor(firstDribble), firstDribble, "Premier Dribble sur un temps.");

            int NewActions(int round) => BeatPattern.ForRound(round, Difficulty.Hard).Count(s => s.Lane == Lane.Pass || s.Lane == Lane.Dribble);
            Assert.Less(NewActions(0), NewActions(1), "Plus de Passe/Dribble au round 2 qu'au round 1.");
            Assert.LessOrEqual(NewActions(1), NewActions(2));
        }

        [Test]
        public void HardRules_KeepTheSameQteTiming_AsNormal_OnTheSameSong()
        {
            var settings = new RoundSettings { Bpm = 92, BeatOffsetSeconds = 0.12 };
            for (int round = 0; round < 3; round++)
            {
                RoundRules normal = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round, Difficulty.Normal));
                RoundRules hard = RoundRulesFactory.Create(settings, BeatPattern.ForRound(round, Difficulty.Hard));
                Assert.AreEqual(normal.QteStart, hard.QteStart, 1e-9);
                Assert.AreEqual(normal.QteEnd, hard.QteEnd, 1e-9);
                Assert.AreEqual(normal.MaxScore, hard.MaxScore, "Même nombre de notes, même score maximal.");
                Assert.Less(hard.Notes.Last().Time + hard.Windows.Ok, hard.QteStart,
                    "La dernière note (Passe ou Dribble compris) est jugée avant l'ouverture du QTE : Croix ne peut pas servir aux deux.");
            }
        }

        // ---------------------------------------------------------------- Jugement des six actions

        static RoundRules SingleNote(Lane lane, Lane? decoy = null)
        {
            var steps = new List<BeatStep> { new BeatStep(0, lane) };
            if (decoy.HasValue) steps.Add(new BeatStep(4, decoy.Value));
            return RoundRulesFactory.Create(new RoundSettings(), steps);
        }

        [Test]
        public void EachAction_RightActionOnTime_IsPerfect([ValueSource(nameof(AllSix))] Lane lane)
        {
            RoundRules rules = SingleNote(lane);
            var turn = new RapTurn(rules);
            PressResult? result = turn.Press(lane, rules.Notes[0].Time);
            Assert.IsTrue(result.HasValue);
            Assert.AreEqual(Judgement.Perfect, result.Value.Judgement);
            Assert.AreEqual(rules.Scoring.PerfectPoints, turn.Score);
        }

        [Test]
        public void EachAction_EveryOtherAction_DoesNotValidateTheNote([ValueSource(nameof(AllSix))] Lane lane)
        {
            foreach (Lane wrong in AllSix.Where(l => l != lane))
            {
                RoundRules rules = SingleNote(lane);
                var turn = new RapTurn(rules);
                PressResult? result = turn.Press(wrong, rules.Notes[0].Time);
                Assert.AreEqual(Judgement.Miss, result.Value.Judgement, $"{wrong} sur une note {lane}.");
                Assert.AreEqual(Judgement.Miss, turn.JudgementOf(0), "La note est consommée comme ratée.");
                Assert.AreEqual(0, turn.Score);
                Assert.AreEqual(Judgement.Miss, turn.Press(lane, rules.Notes[0].Time).Value.Judgement,
                    "La bonne action juste après ne rattrape pas la note.");
                Assert.AreEqual(0, turn.Score);
            }
        }

        [Test]
        public void EachAction_NoteLeftToPass_IsMissed([ValueSource(nameof(AllSix))] Lane lane)
        {
            RoundRules rules = SingleNote(lane);
            var turn = new RapTurn(rules);
            CollectionAssert.IsEmpty(turn.Advance(rules.Notes[0].Time + rules.Windows.Ok - 0.001), "Encore jouable au bord de la fenêtre.");
            CollectionAssert.AreEqual(new[] { 0 }, turn.Advance(rules.Notes[0].Time + rules.Windows.Ok + 0.001));
            Assert.AreEqual(Judgement.Miss, turn.JudgementOf(0));
            Assert.AreEqual(Judgement.Miss, turn.Press(lane, rules.Notes[0].Time + rules.Windows.Ok + 0.01).Value.Judgement);
            Assert.AreEqual(0, turn.Score);
        }

        [Test]
        public void Pass_DuringQtePhase_IsIgnored_AndQteStillWorks()
        {
            RoundRules rules = SingleNote(Lane.Pass);
            var turn = new RapTurn(rules);
            turn.Press(Lane.Pass, rules.Notes[0].Time);
            turn.Advance(rules.QteStart);
            Assert.AreEqual(TurnPhase.Qte, turn.Phase);
            Assert.IsNull(turn.Press(Lane.Pass, rules.QteStart + 0.1), "Pendant le QTE, une action de rythme n'a aucun effet.");
            Assert.IsTrue(turn.PressQte(rules.QteStart + 0.1));
            Assert.AreEqual(rules.Scoring.PerfectPoints + rules.Scoring.QteBonus, turn.Score);
        }

        // ---------------------------------------------------------------- Ordinateur et match complet

        [Test]
        public void Cpu_PlaysHardPatterns_WithPassAndDribble_JudgedByTheSameRules([ValueSource(nameof(Rounds))] int round)
        {
            RoundRules rules = RoundRulesFactory.Create(new RoundSettings(), BeatPattern.ForRound(round, Difficulty.Hard));
            var perfect = new CpuSkill(1, 0, 1);
            CpuPlan plan = CpuRapper.Plan(rules, perfect, new Random(7));

            CollectionAssert.IsSubsetOf(new[] { Lane.Pass, Lane.Dribble }, plan.Presses.Select(p => p.Lane).ToList());
            var turn = new RapTurn(rules);
            foreach (CpuPress press in plan.Presses)
            {
                turn.Advance(press.Time);
                PressResult? result = turn.Press(press.Lane, press.Time);
                Assert.AreNotEqual(Judgement.Miss, result.Value.Judgement, $"Appui {press.Lane} de l'ordinateur.");
            }
            turn.Advance(plan.QtePressTime.Value);
            turn.PressQte(plan.QtePressTime.Value);
            Assert.Less(turn.Score, rules.MaxScore, "Même en Difficile, l'ordinateur n'atteint jamais le score maximal.");
            Assert.Greater(turn.Score, rules.MaxScore / 2);
        }

        static void PlayRound(PlayRoundUseCase round, FakeClock clock, bool playerPerfect)
        {
            if (playerPerfect)
            {
                foreach (Note note in round.Notes)
                {
                    clock.Now = note.Time;
                    round.Update();
                    Assert.AreEqual(Judgement.Perfect, round.Press(note.Lane).Value.Judgement);
                }
                clock.Now = round.Rules.QteStart;
                round.Update();
                Assert.IsTrue(round.PressQte());
            }
            else
            {
                clock.Now = round.Rules.QteEnd + 0.1;
                round.Update();
            }
            for (double t = clock.Now; round.Phase != BattlePhase.Finished; t += 0.01)
            {
                Assert.Less(t, round.Rules.QteEnd + 1, "Le tour de l'ordinateur doit se terminer.");
                clock.Now = t;
                round.PlayDueCpuPresses();
                round.Update();
                round.PlayDueCpuQte();
            }
        }

        [Test]
        public void HardMatch_PerfectPlayer_WinsTwoRounds_WithSixActionPatterns_AndConsistentScores()
        {
            var clock = new FakeClock();
            var match = new PlayMatchUseCase(new RoundSettings(), clock, new Random(1234), Difficulty.Hard);
            Assert.AreEqual(Difficulty.Hard, match.Difficulty);

            while (match.CanStartNextRound)
            {
                PlayRoundUseCase round = match.StartNextRound(0);
                CollectionAssert.IsSubsetOf(AllSix, round.Notes.Select(n => n.Lane).Distinct().ToList());
                PlayRound(round, clock, playerPerfect: true);
                Assert.AreEqual(round.Rules.MaxScore, round.Battle.PlayerTurn.Score, "Le joueur parfait fait le score maximal.");
                Assert.Less(round.Battle.CpuTurn.Score, round.Battle.PlayerTurn.Score);
            }

            Assert.IsTrue(match.Match.IsOver);
            Assert.AreEqual(2, match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(2, match.Match.RoundsPlayed);
        }

        [Test]
        public void HardMatch_PlayerWhoPlaysNothing_Loses_EveryNoteMissed()
        {
            var clock = new FakeClock();
            var match = new PlayMatchUseCase(new RoundSettings(), clock, new Random(99), Difficulty.Hard);
            while (match.CanStartNextRound)
            {
                PlayRoundUseCase round = match.StartNextRound(0);
                PlayRound(round, clock, playerPerfect: false);
                Assert.AreEqual(0, round.Battle.PlayerTurn.Score);
                for (int i = 0; i < round.Notes.Count; i++)
                    Assert.AreEqual(Judgement.Miss, round.Battle.PlayerTurn.JudgementOf(i));
            }
            Assert.AreEqual(2, match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(0, match.Match.Scoreboard.PlayerGoals);
        }

        [Test]
        public void NormalMatch_ByDefault_StillPlaysTheFourDirectionPatterns()
        {
            var match = new PlayMatchUseCase(new RoundSettings(), new FakeClock(), new Random(1));
            Assert.AreEqual(Difficulty.Normal, match.Difficulty);
            PlayRoundUseCase round = match.StartNextRound(0);
            Assert.IsTrue(round.Notes.All(n => LaneSet.Contains(Difficulty.Normal, n.Lane)));
            CollectionAssert.AreEqual(BeatPattern.Default.Select(s => s.Lane), round.Notes.Select(n => n.Lane));
        }

        // ---------------------------------------------------------------- Choix avant le match, Rejouer

        [Test]
        public void Flow_DifficultyIsChosenAfterTheSong_AndKeptInTheSetup()
        {
            var flow = new MatchSetupFlow(MatchSetupTests.Catalog());
            while (flow.Step != SetupStep.Difficulty) Assert.IsTrue(flow.Confirm());
            Assert.AreEqual(2, flow.OptionCount);
            Assert.AreEqual(0, flow.Cursor, "Normal proposé par défaut.");
            flow.MoveCursorInGrid(1, 0, MatchSetupFlow.DifficultyCount);
            Assert.AreEqual((int)Difficulty.Hard, flow.Cursor);
            flow.Confirm();
            Assert.AreEqual(SetupStep.Versus, flow.Step);
            Assert.IsTrue(flow.Back());
            Assert.AreEqual(SetupStep.Difficulty, flow.Step);
            Assert.AreEqual((int)Difficulty.Hard, flow.Cursor, "Retour : le curseur reste sur le choix fait.");
            flow.Confirm();
            flow.Confirm();
            Assert.AreEqual(Difficulty.Hard, flow.Result.Difficulty);
        }

        [Test]
        public void ReturnToMenu_ProposesTheLastDifficulty_AndNormalCanBeChosenAgain()
        {
            GameCatalog catalog = MatchSetupTests.Catalog();
            MatchSetup previous = catalog.CreateSetup(0, 0, 1, 0, 0, 1, Difficulty.Hard);
            var flow = new MatchSetupFlow(catalog, previous: previous);
            Assert.AreEqual((int)Difficulty.Hard, flow.CursorOf(SetupStep.Difficulty));

            while (flow.Step != SetupStep.Difficulty) flow.Confirm();
            flow.MoveCursor(1);
            Assert.AreEqual((int)Difficulty.Normal, flow.Cursor, "Les deux options sont en boucle.");
            while (flow.Step != SetupStep.Ready) flow.Confirm();
            Assert.AreEqual(Difficulty.Normal, flow.Result.Difficulty);
            Assert.AreEqual(1, flow.Result.SongIndex, "Même morceau.");
        }

        [Test]
        public void Setup_Difficulty_IsPartOfTheChoices_AndCopiedByWithDifficulty()
        {
            GameCatalog catalog = MatchSetupTests.Catalog();
            MatchSetup normal = catalog.CreateSetup(0, 0, 1, 0, 0, 1);
            Assert.AreEqual(Difficulty.Normal, normal.Difficulty, "Normal par défaut.");
            MatchSetup hard = normal.WithDifficulty(Difficulty.Hard);
            Assert.AreEqual(Difficulty.Hard, hard.Difficulty);
            Assert.AreEqual(normal.SongIndex, hard.SongIndex);
            Assert.IsFalse(hard.SameChoicesAs(normal));
            Assert.IsTrue(hard.SameChoicesAs(catalog.CreateSetup(0, 0, 1, 0, 0, 1, Difficulty.Hard)));
            Assert.Throws<ArgumentOutOfRangeException>(() => normal.WithDifficulty((Difficulty)5));
        }
    }
}
