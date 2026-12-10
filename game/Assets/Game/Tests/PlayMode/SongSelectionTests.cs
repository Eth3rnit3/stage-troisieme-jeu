using System;
using System.Collections;
using Game.Application;
using Game.Domain;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Écran de choix du morceau (avant-dernier écran des menus) dans la scène Round : les deux morceaux sont proposés
    /// avant le match, le morceau choisi impose son clip, son tempo et son décalage, et Rejouer le conserve.
    /// </summary>
    public class SongSelectionTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 150f;
        const double Millisecond = 0.001;

        [SetUp]
        public void ResetTime()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Menu_OffersBothSongs_BeforeAnyMatch()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);

            Assert.IsNotNull(bootstrap.Menu, "Les menus s'affichent au lancement.");
            Assert.AreEqual(SetupStep.Title, bootstrap.Menu.Step);
            Assert.IsNull(bootstrap.SongMenu, "Le morceau se choisit après les personnages et la map.");
            yield return GoToSongStep(bootstrap);

            SongSelectView menu = bootstrap.SongMenu;
            Assert.IsNotNull(menu, "L'écran de choix du morceau doit s'afficher.");
            Assert.IsNull(bootstrap.Controller, "Aucun match avant le choix du morceau.");
            Assert.AreEqual(-1, bootstrap.SelectedSongIndex);
            Assert.AreEqual(2, menu.Count);
            Assert.AreEqual("Bitume — 90 BPM", menu.LabelAt(0));
            Assert.AreEqual("Dernier Round — 125 BPM", menu.LabelAt(1));
            Assert.AreEqual(0, menu.Highlighted);

            // Les flèches bouclent sur la liste.
            menu.Navigate(-1);
            Assert.AreEqual(1, menu.Highlighted);
            menu.Navigate(1);
            Assert.AreEqual(0, menu.Highlighted);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ArrowAndEnter_OnSecondSong_AppliesClipBpmAndOffset()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);

            yield return GoToSongStep(bootstrap);
            bootstrap.SongMenu.Navigate(1);
            bootstrap.SongMenu.ConfirmHighlighted();
            yield return null;
            Assert.AreEqual(SetupStep.Difficulty, bootstrap.Menu.Step, "Choix de la difficulté après le morceau.");
            Assert.IsNull(bootstrap.SongMenu, "La carte des morceaux disparaît une fois le morceau choisi.");
            bootstrap.Menu.Confirm();
            yield return null;
            Assert.AreEqual(SetupStep.Versus, bootstrap.Menu.Step, "Écran « VS » après la difficulté.");
            bootstrap.Menu.Confirm();
            yield return null;

            AssertFastSongMatchAtZeroZero(bootstrap);
            Assert.IsNull(bootstrap.Menu, "Les menus disparaissent au début du match.");
            Assert.IsNull(Object.FindAnyObjectByType<SongSelectView>(), "L'écran de choix est détruit.");
            Assert.IsNull(Object.FindAnyObjectByType<MenuView>(), "Les menus sont détruits.");
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator SecondSongButton_PlayToTheEnd_ThenReplayKeepsSongAndTempo()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);

            yield return GoToSongStep(bootstrap);
            bootstrap.SongMenu.ButtonAt(1).onClick.Invoke();
            yield return null;
            bootstrap.Menu.Confirm(); // difficulté : Normal
            yield return null;
            bootstrap.Menu.Confirm(); // écran « VS »
            yield return null;
            RoundController previous = bootstrap.Controller;
            AssertFastSongMatchAtZeroZero(bootstrap);
            AudioClip clip = bootstrap.CurrentClip;

            previous.SetAutoPlay(AutoPlayMode.PerfectPlayer);
            yield return WaitUntil(() => previous.IsMatchComplete, "fin du match à 125 BPM");
            Assert.AreEqual(RoundOutcome.PlayerWins, previous.Match.Match.Winner);
            StringAssert.Contains("2 - 0", previous.Hud.ScoreboardText);
            Assert.IsTrue(previous.Hud.ReplayVisible);

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;

            RoundController current = bootstrap.Controller;
            Assert.AreNotSame(previous, current);
            Assert.IsNull(bootstrap.Menu, "Rejouer ne repasse pas par les menus.");
            Assert.AreSame(clip, bootstrap.CurrentClip, "Même clip après Rejouer.");
            AssertFastSongMatchAtZeroZero(bootstrap);
            Assert.IsFalse(current.Hud.ReplayVisible);
        }

        static void AssertFastSongMatchAtZeroZero(RoundBootstrap bootstrap)
        {
            RoundController controller = bootstrap.Controller;
            Assert.IsNotNull(controller, "Le match est construit après le choix.");
            Assert.AreEqual(1, bootstrap.SelectedSongIndex);
            Assert.AreEqual("Dernier Round", bootstrap.CurrentSong.DisplayName);
            Assert.AreEqual(125, bootstrap.CurrentSong.Bpm);
            Assert.AreEqual(0, bootstrap.CurrentSong.BeatOffsetSeconds);
            Assert.IsNotNull(bootstrap.CurrentClip);
            Assert.AreEqual("DernierRound_125BPM", bootstrap.CurrentClip.name);
            Assert.AreEqual(11.52f, bootstrap.CurrentClip.length, 0.001f);

            AudioSource music = controller.GetComponent<AudioSource>();
            Assert.AreSame(bootstrap.CurrentClip, music.clip, "Le clip choisi est celui que joue l'horloge.");

            Assert.AreEqual(1, controller.UseCase.RoundNumber);
            Assert.AreEqual(BattlePhase.PlayerTurn, controller.UseCase.Phase);
            Assert.AreEqual(0, controller.Hud.DisplayedPlayerGoals);
            Assert.AreEqual(0, controller.Hud.DisplayedCpuGoals);
            StringAssert.Contains("0 - 0", controller.Hud.ScoreboardText);
            Assert.AreEqual(1.92, controller.UseCase.Notes[0].Time, Millisecond, "Premier appui après 4 temps à 125 BPM.");
            Assert.AreEqual(9.6, controller.UseCase.Rules.QteStart, Millisecond, "QTE au temps 20 à 125 BPM.");
        }

        /// <summary>Entrée sur chaque écran (Ronaldo vs Messi, City Night) jusqu'au choix du morceau.</summary>
        internal static IEnumerator GoToSongStep(RoundBootstrap bootstrap)
        {
            int guard = 20;
            while (bootstrap.Menu.Step != SetupStep.Song && guard-- > 0)
            {
                bootstrap.Menu.Confirm();
                yield return null;
            }
            Assert.AreEqual(SetupStep.Song, bootstrap.Menu.Step);
        }

        static IEnumerator LoadRound(Action<RoundBootstrap> found)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap, "RoundBootstrap introuvable dans " + ScenePath);
            found(bootstrap);
        }

        static IEnumerator WaitUntil(Func<bool> condition, string step)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds) Assert.Fail("Délai dépassé : " + step);
                yield return null;
            }
        }
    }
}
