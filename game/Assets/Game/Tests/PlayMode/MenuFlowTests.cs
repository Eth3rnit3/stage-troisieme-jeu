using System.Collections;
using Game.Application;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static Game.Tests.PlayMode.PlayModeSupport;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Menus de la scène Round, joués au clavier virtuel et à la souris : JOUER → mode → personnage et tenue du joueur
    /// → personnage et tenue de l'ordi → map → morceau → « VS » → match ; Échap revient en arrière à chaque écran ;
    /// Rejouer garde la configuration ; Menu ramène au titre ; aucun focus d'interface en jeu.
    /// </summary>
    public class MenuFlowTests
    {
        VirtualKeyboard keys;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            keys = new VirtualKeyboard("ClavierTestMenus");
        }

        [TearDown]
        public void TearDown() => keys.Dispose();

        [UnityTest, Timeout(90000)]
        public IEnumerator Keyboard_FromPlayToMatch_MessiVsRonaldo_OnDernierRound()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;
            Assert.IsNotNull(menu, "Les menus s'affichent au lancement.");
            Assert.IsNull(bootstrap.Controller, "Aucun match avant les menus.");
            Assert.AreEqual(SetupStep.Title, menu.Step);
            Assert.IsFalse(menu.BackButton.gameObject.activeSelf, "Pas de bouton Retour sur le titre.");
            Assert.IsNotNull(menu.PlayButton);

            yield return keys.Press(Key.Enter);
            Assert.AreEqual(SetupStep.Mode, menu.Step);
            Assert.IsTrue(menu.BackButton.gameObject.activeSelf);
            yield return keys.Press(Key.RightArrow);
            Assert.AreEqual((int)GameMode.PlayerVsCpu, menu.Flow.Cursor, "La carte « Bientôt » ne prend pas le curseur.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.PlayerCharacter, menu.Step);
            Assert.AreEqual("RONALDO", menu.LeftPreviewName, "Aperçu du personnage survolé, à gauche.");
            yield return keys.Press(Key.RightArrow);
            Assert.AreEqual("MESSI", menu.LeftPreviewName, "L'aperçu suit le curseur.");
            Assert.Greater(menu.LeftPreviewScaleX * NativeRawDirection("messi"), 0f, "Aperçu du joueur tourné vers la droite.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.PlayerOutfit, menu.Step);
            Assert.AreEqual(1, menu.OptionCount, "Messi n'a qu'une tenue.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.CpuCharacter, menu.Step);
            Assert.AreEqual("MESSI", menu.LeftPreviewName, "Le choix du joueur reste visible à gauche (face-à-face).");
            Assert.AreEqual("MESSI", menu.RightPreviewName, "L'ordi part sur le second personnage.");
            yield return keys.Press(Key.LeftArrow);
            Assert.AreEqual("RONALDO", menu.RightPreviewName);
            Assert.Less(menu.RightPreviewScaleX * NativeRawDirection("ronaldo"), 0f, "Aperçu de l'ordi tourné vers la gauche.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.CpuOutfit, menu.Step);
            yield return keys.Press(Key.Enter);
            Assert.AreEqual(SetupStep.Map, menu.Step);
            Assert.AreEqual(1, menu.OptionCount, "Une seule map pour l'instant.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.Song, menu.Step);
            Assert.IsNotNull(bootstrap.SongMenu);
            yield return keys.Press(Key.DownArrow);
            Assert.AreEqual(1, bootstrap.SongMenu.Highlighted);
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.Difficulty, menu.Step);
            Assert.AreEqual(2, menu.OptionCount, "Normal et Difficile.");
            yield return keys.Press(Key.Enter);

            Assert.AreEqual(SetupStep.Versus, menu.Step);
            yield return keys.Press(Key.Enter);

            RoundController controller = bootstrap.Controller;
            Assert.IsNotNull(controller, "Entrée sur « VS » lance le match.");
            Assert.IsNull(bootstrap.Menu);
            MatchSetup setup = bootstrap.CurrentSetup;
            Assert.AreEqual("messi", setup.Player.Character.Id);
            Assert.AreEqual("Real Madrid 2016", setup.Player.Outfit.Label);
            Assert.AreEqual("ronaldo", setup.Cpu.Character.Id);
            Assert.AreEqual("Real Madrid 2017", setup.Cpu.Outfit.Label);
            Assert.AreEqual("City Night", setup.Map.DisplayName);
            StringAssert.StartsWith("Messi", PrefabName(controller.Stage.Player), "Messi joue à gauche.");
            StringAssert.StartsWith("Ronaldo", PrefabName(controller.Stage.Cpu), "Ronaldo joue à droite.");
            Assert.AreEqual(125, bootstrap.CurrentSong.Bpm);
            Assert.AreEqual("DernierRound_125BPM", bootstrap.CurrentClip.name);
            Assert.AreEqual(1.92, controller.UseCase.Notes[0].Time, 0.001);
            Assert.AreEqual(0, controller.Hud.DisplayedPlayerGoals + controller.Hud.DisplayedCpuGoals);

            // Aucun focus d'interface : les flèches et Espace vont au gameplay.
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Focus null en jeu.");
            yield return keys.Press(Key.Space);
            yield return keys.Press(Key.LeftArrow);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject);
            Assert.AreSame(controller, bootstrap.Controller, "Les touches de jeu ne relancent rien.");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Escape_ReturnsToPreviousScreen_AtEveryStep()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;

            yield return keys.Press(Key.Escape);
            Assert.AreEqual(SetupStep.Title, menu.Step, "Échap sur le titre ne fait rien.");

            SetupStep[] path =
            {
                SetupStep.Title, SetupStep.Mode, SetupStep.PlayerCharacter, SetupStep.PlayerOutfit, SetupStep.CpuCharacter,
                SetupStep.CpuOutfit, SetupStep.Map, SetupStep.Song, SetupStep.Difficulty, SetupStep.Versus,
            };
            for (int i = 1; i < path.Length; i++)
            {
                yield return keys.Press(Key.Enter);
                Assert.AreEqual(path[i], menu.Step, "Entrée depuis " + path[i - 1]);
                Assert.IsTrue(menu.BackButton.gameObject.activeSelf, "Bouton Retour visible sur " + path[i]);
                // Retour arrière une fois sur deux : les deux touches reviennent en arrière.
                yield return keys.Press(i % 2 == 0 ? Key.Backspace : Key.Escape);
                Assert.AreEqual(path[i - 1], menu.Step, "Échap sur " + path[i]);
                yield return keys.Press(Key.Enter);
                Assert.AreEqual(path[i], menu.Step);
            }
            Assert.IsNull(bootstrap.Controller, "Aucun match lancé pendant les allers-retours.");

            // Bouton Retour à la souris.
            Click(menu.BackButton);
            yield return null;
            Assert.AreEqual(SetupStep.Difficulty, menu.Step);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Le bouton Retour ne garde pas le focus.");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Mouse_HoverPreviews_ClickChooses_AndVersusStartsTheMatchByItself()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;

            Click(menu.PlayButton);
            yield return null;
            Click(menu.OptionAt(0));
            yield return null;
            Assert.AreEqual(SetupStep.PlayerCharacter, menu.Step);

            Hover(menu.OptionAt(1));
            Assert.AreEqual("MESSI", menu.LeftPreviewName, "Le survol met le personnage en aperçu.");
            Click(menu.OptionAt(1));
            yield return null;
            Click(menu.OptionAt(0));
            yield return null;
            Assert.AreEqual(SetupStep.CpuCharacter, menu.Step);
            Click(menu.OptionAt(1));
            yield return null;
            Assert.AreEqual("MESSI", menu.RightPreviewName, "Le même personnage est autorisé des deux côtés.");
            Click(menu.OptionAt(0));
            yield return null;
            Click(menu.OptionAt(0));
            yield return null;
            Assert.AreEqual(SetupStep.Song, menu.Step);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Aucun focus après les clics.");
            Click(bootstrap.SongMenu.ButtonAt(0));
            yield return null;
            Assert.AreEqual(SetupStep.Difficulty, menu.Step);
            Click(menu.OptionAt(0));
            yield return null;

            Assert.AreEqual(SetupStep.Versus, menu.Step);
            float start = Time.realtimeSinceStartup;
            yield return WaitUntil(() => bootstrap.Controller != null, "fin de l'écran VS", 10f);
            Assert.That(Time.realtimeSinceStartup - start, Is.InRange(1.0f, 3.0f), "L'écran « VS » dure environ 1,5 s.");
            Assert.IsTrue(bootstrap.CurrentSetup.IsMirrorMatch);
            StringAssert.StartsWith("Messi", PrefabName(bootstrap.Controller.Stage.Player));
            StringAssert.StartsWith("Messi", PrefabName(bootstrap.Controller.Stage.Cpu));
            Assert.AreEqual(90, bootstrap.CurrentSong.Bpm);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Focus null en jeu.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Replay_KeepsTheSetupAtZeroZero_ThenMenuReturnsToTitle()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MatchSetup setup = bootstrap.Catalog.CreateSetup(bootstrap.Catalog.IndexOfCharacter("messi"), 0,
                bootstrap.Catalog.IndexOfCharacter("messi"), 0, 0, 1);
            bootstrap.StartMatch(setup);
            yield return null;
            RoundController first = bootstrap.Controller;

            // Fin de match affichée directement (le match complet est joué par SongSelectionTests).
            first.Hud.ShowMatchResult(true, 2, 1);
            yield return null;
            Assert.IsTrue(first.Hud.ReplayVisible);
            Assert.IsTrue(first.Hud.MenuButton.gameObject.activeInHierarchy, "Bouton Menu à côté de Rejouer.");
            Rect replay = ScreenRect((RectTransform)first.Hud.ReplayButton.transform);
            Rect menuButton = ScreenRect((RectTransform)first.Hud.MenuButton.transform);
            Assert.IsFalse(replay.Overlaps(menuButton), "Rejouer et Menu ne se chevauchent pas.");

            Click(first.Hud.ReplayButton);
            yield return null;
            RoundController second = bootstrap.Controller;
            Assert.AreNotSame(first, second);
            Assert.IsTrue(bootstrap.CurrentSetup.SameChoicesAs(setup), "Rejouer garde persos, tenues, map et morceau.");
            StringAssert.StartsWith("Messi", PrefabName(second.Stage.Player));
            StringAssert.StartsWith("Messi", PrefabName(second.Stage.Cpu));
            Assert.AreEqual(125, bootstrap.CurrentSong.Bpm);
            Assert.AreEqual(0, second.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, second.Hud.DisplayedCpuGoals);
            Assert.AreEqual(1, second.UseCase.RoundNumber);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject);

            second.Hud.ShowMatchResult(false, 0, 2);
            yield return null;
            Click(second.Hud.MenuButton);
            yield return null;
            Assert.IsNull(bootstrap.Controller, "Le match est fermé.");
            Assert.IsNotNull(bootstrap.Menu);
            Assert.AreEqual(SetupStep.Title, bootstrap.Menu.Step, "Menu ramène à l'écran titre.");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(bootstrap.Volume.ToggleButton.gameObject.activeInHierarchy, "Le volume reste disponible.");

            // Les curseurs repartent du dernier match.
            Assert.AreEqual(bootstrap.Catalog.IndexOfCharacter("messi"), bootstrap.Menu.Flow.CursorOf(SetupStep.CpuCharacter));
            Assert.AreEqual(1, bootstrap.Menu.Flow.CursorOf(SetupStep.Song));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator VolumeButton_StaysVisible_AndOverlapsNoMenuControl_OnEveryScreen()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            MenuView menu = bootstrap.Menu;
            VolumeView volume = bootstrap.Volume;
            Assert.Greater(volume.Canvas.sortingOrder, menu.Canvas.sortingOrder, "Le volume reste devant les menus.");

            while (menu.Step != SetupStep.Versus)
            {
                Canvas.ForceUpdateCanvases();
                Assert.IsTrue(volume.ToggleButton.gameObject.activeInHierarchy, "Volume visible sur " + menu.Step);
                Rect button = ScreenRect(volume.ButtonRect);
                foreach (RectTransform part in menu.ScreenRoot.GetComponentsInChildren<RectTransform>())
                {
                    if (part == menu.ScreenRoot || part.name == "MoitieOrdi" || part.name == "ChoixDuMorceau") continue;
                    Assert.IsFalse(button.Overlaps(ScreenRect(part)), $"Le bouton de volume chevauche « {part.name} » sur {menu.Step}.");
                }
                menu.Confirm();
                yield return null;
            }
        }

        /// <summary>Sens du regard du PNG importé : Ronaldo regarde à droite, Messi à gauche.</summary>
        internal static int NativeRawDirection(string characterId) => characterId == "messi" ? -1 : 1;

        internal static string PrefabName(ActorRig actor) => actor.Visual.GetChild(0).name;
    }
}
