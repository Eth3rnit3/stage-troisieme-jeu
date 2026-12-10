using System.Collections;
using Game.Application;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.DualShock.LowLevel;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// DualSense virtuelle (même classe d'appareil que la vraie manette en USB, <see cref="DualSenseGamepadHID"/>) dans la scène Round,
    /// avec un Input System isolé par <see cref="InputTestFixture"/> : aucune manette ni clavier réel ne perturbe le test.
    /// Vérifie la correspondance de <see cref="GameControls"/> : croix directionnelle → lanes, Croix → QTE / valider / Rejouer,
    /// Rond → retour / Menu, Create → muet ; maintien = un seul appui ; débranchement pendant un tour sans exception, clavier
    /// utilisable, puis reprise à la reconnexion. Ne remplace pas l'essai sur la vraie manette (doc/CONTROLES.md).
    /// </summary>
    public class DualSenseTests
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
            keyboard = InputSystem.AddDevice<Keyboard>("ClavierTestManette");
            pad = new VirtualDualSense();
            pad.Plug();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // La scène (EventSystem, vues abonnées à l'Input System) disparaît avant que l'Input System réel soit restauré.
            Scene old = SceneManager.GetActiveScene();
            Scene empty = SceneManager.CreateScene("VideApresTestManette" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(old);
            input.TearDown();
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Dpad_FourDirections_WrongDirection_Hold_AndCrossQte()
        {
            RoundController controller = null;
            yield return StartManualMatch(c => controller = c);
            PlayRoundUseCase round = controller.UseCase;
            Assert.AreEqual(Lane.Left, round.Notes[0].Lane, "Motif du round 1 : gauche, bas, haut, droite.");

            // Les quatre directions de la croix directionnelle jugent la note de leur lane.
            GamepadButton[] directions = { GamepadButton.DpadLeft, GamepadButton.DpadDown, GamepadButton.DpadUp, GamepadButton.DpadRight };
            for (int i = 0; i < 4; i++)
            {
                yield return WaitForNote(controller, i);
                yield return pad.Press(directions[i]);
                Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(i), $"Croix directionnelle {directions[i]} sur la note {i} ({round.Notes[i].Lane}).");
            }
            Assert.Greater(round.Battle.PlayerTurn.Score, 0);

            // Mauvaise direction : même jugement qu'au clavier (la note attendue est ratée).
            Assert.AreEqual(Lane.Left, round.Notes[4].Lane);
            yield return WaitForNote(controller, 4);
            yield return pad.Press(GamepadButton.DpadRight);
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(4), "Mauvaise direction à la manette = Raté.");
            Assert.AreEqual(Lane.Left, round.Notes[5].Lane);
            yield return WaitForNote(controller, 5);
            yield return PressKey(Key.DownArrow);
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(5), "Mauvaise direction au clavier = Raté, comme à la manette.");

            // Maintien : la note 6 (haut) est jouée, la note 7 (haut, un demi-temps plus tard) n'est pas validée par le maintien.
            Assert.AreEqual(Lane.Up, round.Notes[6].Lane);
            Assert.AreEqual(Lane.Up, round.Notes[7].Lane);
            yield return WaitForNote(controller, 6);
            pad.Hold(GamepadButton.DpadUp);
            double note7Passed = round.Notes[7].Time + round.Rules.Windows.Ok + 0.05;
            yield return WaitUntil(() => round.Now > note7Passed, "note 7 dépassée");
            pad.ReleaseAll();
            yield return null;
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(6), "L'appui compte une fois…");
            Assert.AreEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(7), "…et le maintien ne valide pas la note suivante.");

            // Le clavier reste utilisable, manette branchée.
            Assert.AreEqual(Lane.Right, round.Notes[8].Lane);
            yield return WaitForNote(controller, 8);
            yield return PressKey(Key.RightArrow);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(8), "Flèche droite du clavier.");

            // QTE à la Croix, consigne affichée avec la manette.
            yield return WaitUntil(() => round.ActiveSide == Side.Player && round.CurrentTurn.Phase == TurnPhase.Qte, "QTE du joueur", 60f);
            StringAssert.Contains("CROIX", controller.Hud.QteLabel);
            StringAssert.Contains("ESPACE", controller.Hud.QteLabel);
            yield return pad.Press(GamepadButton.Cross);
            Assert.IsTrue(round.Battle.PlayerTurn.QteSucceeded, "Croix pendant le QTE = bonus.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Unplug_DuringTurn_KeyboardContinues_ThenReplugResumes_QteMissed()
        {
            RoundController controller = null;
            yield return StartManualMatch(c => controller = c);
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            PlayRoundUseCase round = controller.UseCase;

            yield return WaitForNote(controller, 0);
            yield return pad.Press(GamepadButton.DpadLeft);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(0));

            // Débranchement en plein tour (bouton maintenu) : pas d'exception (le test échoue sur toute erreur de la Console).
            pad.Hold(GamepadButton.DpadDown);
            yield return null;
            pad.Unplug();
            yield return null;
            yield return null;
            Assert.AreEqual(0, Gamepad.all.Count);
            Assert.AreEqual(GamepadStatusView.DisconnectedMessage, bootstrap.GamepadStatus.LastMessage);
            Assert.IsTrue(bootstrap.GamepadStatus.MessageVisible);

            // Le clavier prend le relais.
            yield return WaitForNote(controller, 1);
            yield return PressKey(Key.DownArrow);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(1), "Flèche bas au clavier après le débranchement.");

            // Reconnexion : la manette reprend.
            pad.Plug();
            yield return null;
            StringAssert.StartsWith(GamepadStatusView.ConnectedMessage, bootstrap.GamepadStatus.LastMessage);
            yield return WaitForNote(controller, 2);
            yield return pad.Press(GamepadButton.DpadUp);
            Assert.AreNotEqual(Judgement.Miss, round.CurrentTurn.JudgementOf(2), "Croix directionnelle après la reconnexion.");

            // QTE raté : aucun appui, la main passe à l'ordi sans bonus.
            yield return WaitUntil(() => round.ActiveSide == Side.Cpu, "tour de l'ordi", 60f);
            Assert.IsFalse(round.Battle.PlayerTurn.QteSucceeded, "Sans appui, le QTE est raté.");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Menus_CrossConfirms_CircleGoesBack_DpadMoves_CreateMutes()
        {
            pad.Unplug();
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;
            Assert.AreEqual(SetupStep.Title, menu.Step);

            // Build Web : consigne tant qu'aucune manette n'est détectée (forcée ici hors Web).
            bootstrap.GamepadStatus.ShowWebHintOnAnyPlatform = true;
            yield return null;
            Assert.IsTrue(bootstrap.GamepadStatus.ConnectHintVisible, "Consigne « appuie sur un bouton » sans manette.");
            pad.Plug();
            yield return null;
            yield return null;
            Assert.IsFalse(bootstrap.GamepadStatus.ConnectHintVisible, "La consigne disparaît quand la manette est détectée.");

            // Create = couper / remettre le son.
            bool muted = bootstrap.Volume.Setting.Muted;
            yield return pad.Press(GamepadButton.Select);
            Assert.AreEqual(!muted, bootstrap.Volume.Setting.Muted, "Create coupe ou remet le son.");
            yield return pad.Press(GamepadButton.Select);
            Assert.AreEqual(muted, bootstrap.Volume.Setting.Muted);

            yield return pad.Press(GamepadButton.Circle);
            Assert.AreEqual(SetupStep.Title, menu.Step, "Rond sur le titre ne fait rien.");
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.Mode, menu.Step, "Croix valide.");
            yield return pad.Press(GamepadButton.Circle);
            Assert.AreEqual(SetupStep.Title, menu.Step, "Rond revient en arrière.");
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.Mode, menu.Step);
            yield return pad.Press(GamepadButton.DpadRight);
            Assert.AreEqual((int)GameMode.PlayerVsCpu, menu.Flow.Cursor);
            yield return pad.Press(GamepadButton.Cross);

            Assert.AreEqual(SetupStep.PlayerCharacter, menu.Step);
            yield return pad.Press(GamepadButton.DpadRight);
            Assert.AreEqual("MESSI", menu.LeftPreviewName, "La croix directionnelle déplace le curseur.");
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.PlayerOutfit, menu.Step);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.CpuCharacter, menu.Step);
            yield return pad.Press(GamepadButton.DpadLeft);
            Assert.AreEqual("RONALDO", menu.RightPreviewName);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.CpuOutfit, menu.Step);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.Map, menu.Step);
            yield return pad.Press(GamepadButton.Cross);

            Assert.AreEqual(SetupStep.Song, menu.Step);
            yield return pad.Press(GamepadButton.DpadDown);
            Assert.AreEqual(1, bootstrap.SongMenu.Highlighted, "Choix du morceau à la croix directionnelle.");
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.Difficulty, menu.Step);
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreEqual(SetupStep.Versus, menu.Step);
            yield return pad.Press(GamepadButton.Cross);

            RoundController controller = bootstrap.Controller;
            Assert.IsNotNull(controller, "Croix sur « VS » lance le match.");
            Assert.AreEqual("messi", bootstrap.CurrentSetup.Player.Character.Id);
            Assert.AreEqual(1, bootstrap.SelectedSongIndex, "Second morceau choisi à la croix directionnelle.");
            Assert.IsFalse(bootstrap.GamepadStatus.ConnectHintVisible, "Pas de consigne en jeu.");

            // En jeu, Croix et Rond hors QTE ne relancent rien et ne reviennent pas au menu.
            yield return pad.Press(GamepadButton.Cross);
            yield return pad.Press(GamepadButton.Circle);
            Assert.AreSame(controller, bootstrap.Controller);
            Assert.IsNull(bootstrap.Menu);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ResultScreen_CrossReplays_CircleReturnsToMenu_PressIgnoredWhenScreenAppears()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController first = bootstrap.Controller;

            yield return WaitUntil(() => first.IsMatchComplete, "fin du premier match", 240f);
            StringAssert.Contains("Croix", first.Hud.ResultHints);
            StringAssert.Contains("Rond", first.Hud.ResultHints);
            // Appui dès l'apparition de l'écran de fin (Croix martelée pendant le but) : ignoré.
            yield return pad.Press(GamepadButton.Cross);
            Assert.AreSame(first, bootstrap.Controller, "Un appui à l'apparition de l'écran de fin ne relance pas le match.");

            yield return new WaitForSecondsRealtime(RoundController.ResultInputDelaySeconds + 0.1f);
            yield return pad.Press(GamepadButton.Cross);
            RoundController second = bootstrap.Controller;
            Assert.IsNotNull(second);
            Assert.AreNotSame(first, second, "Croix = Rejouer.");
            Assert.IsFalse(second.IsMatchComplete);
            Assert.AreEqual(0, second.Hud.DisplayedPlayerGoals + second.Hud.DisplayedCpuGoals, "Nouveau match à 0–0.");
            Assert.IsNull(bootstrap.Menu);

            yield return WaitUntil(() => second.IsMatchComplete, "fin du second match", 240f);
            yield return new WaitForSecondsRealtime(RoundController.ResultInputDelaySeconds + 0.1f);
            yield return pad.Press(GamepadButton.Circle);
            Assert.IsNull(bootstrap.Controller, "Rond = Menu : le match est fermé.");
            Assert.IsNotNull(bootstrap.Menu);
            Assert.AreEqual(SetupStep.Title, bootstrap.Menu.Step, "Retour à l'écran titre.");
        }

        IEnumerator StartManualMatch(System.Action<RoundController> found)
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.Restart(AutoPlayMode.Off);
            Assert.IsNotNull(bootstrap.Controller);
            found(bootstrap.Controller);
        }

        /// <summary>Attend le tour du joueur et l'instant de la note <paramref name="index"/> (l'appui arrive à la frame suivante).</summary>
        static IEnumerator WaitForNote(RoundController controller, int index)
        {
            PlayRoundUseCase round = controller.UseCase;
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

    /// <summary>
    /// DualSense virtuelle : rapport d'état DualSense (format « DSVS ») envoyé tel quel à un <see cref="DualSenseGamepadHID"/>.
    /// La croix directionnelle de la DualSense est un chapeau à 9 positions (0 = haut, 2 = droite, 4 = bas, 6 = gauche, 8 = neutre),
    /// que l'Input System ne sait pas écrire bouton par bouton : on écrit donc le rapport complet.
    /// </summary>
    sealed class VirtualDualSense
    {
        DualSenseHIDInputReport state;

        public DualSenseGamepadHID Device { get; private set; }

        public void Plug()
        {
            Device = InputSystem.AddDevice<DualSenseGamepadHID>("DualSenseTest");
            ReleaseAll();
        }

        public void Unplug()
        {
            if (Device != null) InputSystem.RemoveDevice(Device);
            Device = null;
        }

        /// <summary>Appuie puis relâche (une frame chacun).</summary>
        public IEnumerator Press(GamepadButton button)
        {
            Hold(button);
            yield return null;
            ReleaseAll();
            yield return null;
        }

        /// <summary>Enfonce et garde le bouton jusqu'à <see cref="ReleaseAll"/>.</summary>
        public void Hold(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.DpadUp: SetDpad(0); break;
                case GamepadButton.DpadRight: SetDpad(2); break;
                case GamepadButton.DpadDown: SetDpad(4); break;
                case GamepadButton.DpadLeft: SetDpad(6); break;
                case GamepadButton.Square: state.buttons0 |= 1 << 4; break;
                case GamepadButton.Cross: state.buttons0 |= 1 << 5; break;
                case GamepadButton.Circle: state.buttons0 |= 1 << 6; break;
                case GamepadButton.Triangle: state.buttons0 |= 1 << 7; break;
                case GamepadButton.Select: state.buttons1 |= 1 << 4; break;
                case GamepadButton.Start: state.buttons1 |= 1 << 5; break;
                default: Assert.Fail("Bouton non simulé : " + button); break;
            }
            Send();
        }

        public void ReleaseAll()
        {
            state = new DualSenseHIDInputReport
            {
                leftStickX = 128, leftStickY = 128, rightStickX = 128, rightStickY = 128,
                buttons0 = 8, // croix directionnelle au neutre
            };
            Send();
        }

        void SetDpad(int position) => state.buttons0 = (byte)((state.buttons0 & 0xF0) | position);

        void Send()
        {
            if (Device != null) InputSystem.QueueStateEvent(Device, state);
        }
    }
}
