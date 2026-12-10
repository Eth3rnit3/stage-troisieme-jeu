using System.Collections;
using System.Linq;
using Game.Application;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Mode Difficile dans la scène Round, avec DualSense virtuelle et clavier isolés (<see cref="InputTestFixture"/>) :
    /// les deux nouvelles actions au clavier (A, E) et à la manette (Croix, Rond), bonne action / mauvaise action / note
    /// laissée passer, Croix = Passe pendant le rythme et QTE pendant la phase QTE, tour de l'ordinateur sur le motif étendu,
    /// choix dans le menu, Rejouer qui garde morceau et difficulté, retour au mode Normal, match complet.
    /// </summary>
    public class HardModePlayTests
    {
        readonly InputTestFixture input = new InputTestFixture();
        VirtualDualSense pad;
        Keyboard keyboard;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>("ClavierTestDifficile");
            pad = new VirtualDualSense();
            pad.Plug();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene old = SceneManager.GetActiveScene();
            Scene empty = SceneManager.CreateScene("VideApresTestDifficile" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(old);
            input.TearDown();
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SixActions_PadAndKeyboard_RightWrongMissed_CrossIsPassThenQte_CpuPlaysExtendedPattern()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.Off, bootstrap.DefaultSetup.WithDifficulty(Difficulty.Hard));
            RoundController controller = bootstrap.Controller;
            PlayRoundUseCase round = controller.UseCase;

            Assert.AreEqual(Difficulty.Hard, controller.Match.Difficulty);
            Assert.AreEqual(6, controller.Track.LaneCount, "Six colonnes en Difficile.");
            string labels = string.Join(" ", controller.Track.LaneLabels.Select(l => l.text));
            StringAssert.Contains("Croix", labels);
            StringAssert.Contains("Rond", labels);
            CollectionAssert.AreEqual(BeatPattern.HardRound1.Select(s => s.Lane), round.Notes.Select(n => n.Lane));

            // Notes 0 à 3 : les quatre directions à la croix directionnelle.
            GamepadButton[] directions = { GamepadButton.DpadLeft, GamepadButton.DpadDown, GamepadButton.DpadUp, GamepadButton.DpadRight };
            for (int i = 0; i < 4; i++)
            {
                yield return WaitForNote(round, i);
                yield return pad.Press(directions[i]);
                Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(i), "Direction " + round.Notes[i].Lane);
            }

            // Note 4 (gauche) : Croix est une autre action, elle ne valide pas une flèche.
            yield return WaitForNote(round, 4);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(4), "Croix sur une flèche = Raté.");

            // Note 5 : première Passe, à la Croix. Pendant le rythme, Croix n'est pas le QTE.
            Assert.AreEqual(Lane.Pass, round.Notes[5].Lane);
            yield return WaitForNote(round, 5);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(5), "Croix sur une Passe.");
            Assert.IsFalse(round.Battle.PlayerTurn.QteSucceeded, "Croix pendant le rythme ne déclenche pas le QTE.");

            // Note 6 (haut) : E (Dribble) au clavier est une autre action.
            yield return WaitForNote(round, 6);
            yield return PressKey(GameControls.KeyOf(GameAction.Dribble));
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(6), "E sur une flèche = Raté.");

            // Note 9 : premier Dribble, à la touche E.
            Assert.AreEqual(Lane.Dribble, round.Notes[9].Lane);
            yield return WaitForNote(round, 9);
            yield return PressKey(Key.E);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(9), "E sur un Dribble.");

            // Note 11 (Passe) : Rond est l'autre nouvelle action, il ne valide pas la Passe ; et il ne ramène pas au menu.
            Assert.AreEqual(Lane.Pass, round.Notes[11].Lane);
            yield return WaitForNote(round, 11);
            yield return pad.Press(GamepadButton.Circle);
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(11), "Rond sur une Passe = Raté.");
            Assert.AreSame(controller, bootstrap.Controller, "Rond en jeu ne quitte pas le match.");

            // Note 14 (Passe) : touche A d'un clavier AZERTY (position Key.Q).
            Assert.AreEqual(Lane.Pass, round.Notes[14].Lane);
            Assert.AreEqual(Key.Q, GameControls.KeyOf(GameAction.Pass));
            yield return WaitForNote(round, 14);
            yield return PressKey(Key.Q);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(14), "A (AZERTY) sur une Passe.");

            // Note 15 (Dribble) laissée passer : ratée.
            Assert.AreEqual(Lane.Dribble, round.Notes[15].Lane);
            double passed = round.Notes[15].Time + round.Rules.Windows.Ok + 0.05;
            yield return WaitUntil(() => round.Now > passed, "Dribble dépassé");
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(15), "Dribble non joué = Raté.");

            // Phase QTE : la même Croix est maintenant le QTE (et seulement lui).
            yield return WaitUntil(() => round.ActiveSide == Side.Player && round.CurrentTurn.Phase == TurnPhase.Qte, "QTE du joueur", 30f);
            int scoreBeforeQte = round.Battle.PlayerTurn.Score;
            yield return pad.Press(GamepadButton.Cross);
            Assert.IsTrue(round.Battle.PlayerTurn.QteSucceeded, "Croix pendant le QTE = bonus.");
            Assert.AreEqual(scoreBeforeQte + round.Rules.Scoring.QteBonus, round.Battle.PlayerTurn.Score);

            // Tour de l'ordinateur : même motif à six actions, mêmes règles.
            yield return WaitUntil(() => round.Phase == BattlePhase.Finished, "fin du tour de l'ordi", 60f);
            Assert.AreEqual(6, controller.Track.LaneCount, "La piste de l'ordi a aussi six colonnes.");
            Assert.IsTrue(round.CpuPlan.Presses.Any(p => p.Lane == Lane.Pass) && round.CpuPlan.Presses.Any(p => p.Lane == Lane.Dribble),
                "L'ordinateur joue Passe et Dribble.");
            int cpuJudged = Enumerable.Range(0, round.Notes.Count).Count(i => round.Battle.CpuTurn.JudgementOf(i).HasValue);
            Assert.AreEqual(round.Notes.Count, cpuJudged, "Toutes les notes de l'ordi sont jugées.");
            Assert.AreEqual(1, round.Scoreboard.PlayerGoals + round.Scoreboard.CpuGoals, "Un but inscrit pour ce round.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Menu_ChooseHard_ReplayKeepsSongAndDifficulty_ThenMenuBackToNormal()
        {
            pad.Unplug();
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;

            while (menu.Step != SetupStep.Song) yield return PressKey(Key.Enter);
            yield return PressKey(Key.DownArrow);
            yield return PressKey(Key.Enter);

            Assert.AreEqual(SetupStep.Difficulty, menu.Step);
            Assert.AreEqual("DIFFICULTÉ", menu.HeaderText);
            Assert.AreEqual(2, menu.OptionCount);
            Assert.AreEqual((int)Difficulty.Normal, menu.Flow.Cursor, "Normal par défaut.");
            // Symboles visibles : 4 sur la carte Normal, 6 sur la carte Difficile, dont la Croix et le Rond.
            Assert.AreEqual(4, menu.OptionAt(0).GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.name.StartsWith("Symbole_")));
            Assert.AreEqual(6, menu.OptionAt(1).GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.name.StartsWith("Symbole_")));
            string hardText = string.Join(" ", menu.OptionAt(1).GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text));
            StringAssert.Contains(GameControls.Label(GameAction.Pass), hardText);
            StringAssert.Contains(GameControls.Label(GameAction.Dribble), hardText);

            yield return PressKey(Key.RightArrow);
            Assert.AreEqual((int)Difficulty.Hard, menu.Flow.Cursor);
            yield return PressKey(Key.Enter);
            Assert.AreEqual(SetupStep.Versus, menu.Step);
            yield return PressKey(Key.Enter);

            RoundController first = bootstrap.Controller;
            Assert.IsNotNull(first);
            Assert.AreEqual(Difficulty.Hard, bootstrap.CurrentSetup.Difficulty);
            Assert.AreEqual(1, bootstrap.SelectedSongIndex);
            Assert.AreEqual(6, first.Track.LaneCount);

            // Rejouer : même morceau, même difficulté.
            first.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            RoundController second = bootstrap.Controller;
            Assert.AreNotSame(first, second);
            Assert.AreEqual(Difficulty.Hard, second.Match.Difficulty, "Rejouer garde la difficulté.");
            Assert.AreEqual(1, bootstrap.SelectedSongIndex, "Rejouer garde le morceau.");
            Assert.AreEqual(6, second.Track.LaneCount);

            // Menu : la difficulté du dernier match est proposée ; un nouveau choix ramène au Normal.
            second.Hud.MenuButton.onClick.Invoke();
            yield return null;
            menu = bootstrap.Menu;
            Assert.AreEqual((int)Difficulty.Hard, menu.Flow.CursorOf(SetupStep.Difficulty));
            while (menu.Step != SetupStep.Difficulty) yield return PressKey(Key.Enter);
            yield return PressKey(Key.LeftArrow);
            Assert.AreEqual((int)Difficulty.Normal, menu.Flow.Cursor);
            yield return PressKey(Key.Enter);
            yield return PressKey(Key.Enter);

            RoundController normal = bootstrap.Controller;
            Assert.AreEqual(Difficulty.Normal, normal.Match.Difficulty);
            Assert.AreEqual(1, bootstrap.SelectedSongIndex, "Même morceau pour comparer.");
            Assert.AreEqual(4, normal.Track.LaneCount, "Retour à la piste à quatre colonnes.");
            Assert.AreEqual(0, normal.Track.LaneLabels.Count);
            CollectionAssert.AreEqual(BeatPattern.Default.Select(s => s.Lane), normal.UseCase.Notes.Select(n => n.Lane));

            // En Normal, A et E ne jouent rien et Croix pendant le rythme ne consomme aucune note.
            PlayRoundUseCase round = normal.UseCase;
            yield return WaitForNote(round, 0);
            yield return PressKey(Key.Q);
            yield return PressKey(Key.E);
            Assert.IsFalse(round.CurrentTurn.JudgementOf(0).HasValue, "A et E ignorés en Normal.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HardMatch_PerfectPlayer_WinsTwoNil_ScoreAndEndScreenConsistent()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer, bootstrap.DefaultSetup.WithDifficulty(Difficulty.Hard));
            RoundController controller = bootstrap.Controller;

            int lastRound = 0;
            while (!controller.IsMatchComplete)
            {
                PlayRoundUseCase round = controller.UseCase;
                if (round.RoundNumber != lastRound)
                {
                    lastRound = round.RoundNumber;
                    CollectionAssert.AreEqual(BeatPattern.ForRound(lastRound - 1, Difficulty.Hard).Select(s => s.Lane),
                        round.Notes.Select(n => n.Lane), "Motif Difficile du round " + lastRound);
                }
                if (round.Phase == BattlePhase.Finished)
                {
                    Assert.Greater(round.Battle.PlayerTurn.Score, round.Battle.CpuTurn.Score, "Le joueur parfait gagne chaque round.");
                    Assert.LessOrEqual(round.Battle.PlayerTurn.Score, round.Rules.MaxScore);
                }
                yield return null;
            }

            Assert.AreEqual(2, controller.Match.Match.Scoreboard.PlayerGoals);
            Assert.AreEqual(0, controller.Match.Match.Scoreboard.CpuGoals);
            Assert.AreEqual(2, controller.Hud.DisplayedPlayerGoals);
            Assert.IsTrue(controller.Hud.ReplayVisible);
        }

        static IEnumerator WaitForNote(PlayRoundUseCase round, int index)
        {
            double target = round.Notes[index].Time - 0.03;
            yield return WaitUntil(() => round.ActiveSide == Side.Player && round.CurrentTurn.Phase == TurnPhase.Rhythm && round.Now >= target,
                "note " + index, 60f);
        }

        IEnumerator PressKey(Key key)
        {
            input.Press(keyboard[key]);
            yield return null;
            input.Release(keyboard[key]);
            yield return null;
        }
    }
}
