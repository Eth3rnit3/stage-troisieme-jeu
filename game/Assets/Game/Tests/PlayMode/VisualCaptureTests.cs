using System;
using System.Collections;
using System.IO;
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
    /// Captures d'écran 1920 × 1080 d'un match joué par le joueur automatique, pour contrôler le visuel
    /// (personnages, piste, décor, interface). Exclu des lancements habituels ([Explicit]) ; à lancer par son nom :
    /// -runTests -testPlatform PlayMode -testFilter Game.Tests.PlayMode.VisualCaptureTests
    /// Les PNG sont écrits dans %TEMP%/RoundCaptures.
    /// </summary>
    [Explicit("Captures d'écran à la demande, pas un test de règle.")]
    public class VisualCaptureTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 150f;

        Camera camera;
        RenderTexture target;
        string folder;

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureMatch()
        {
            folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            try
            {
                yield return Wait(() => controller.UseCase.Battle.PlayerTurn.Score >= 300, "tour du joueur");
                yield return new WaitForSecondsRealtime(0.15f);
                Capture("1_tour_joueur.png");

                yield return Wait(() => controller.UseCase.Phase == BattlePhase.CpuTurn
                    && controller.UseCase.Battle.CpuTurn.Score >= 200, "tour de l'ordi");
                yield return new WaitForSecondsRealtime(0.15f);
                Capture("2_tour_ordi.png");

                yield return Wait(() => controller.Hud.DisplayedPlayerGoals >= 1, "premier but");
                yield return new WaitForSecondsRealtime(0.5f);
                Capture("3_but.png");

                yield return Wait(() => controller.IsMatchComplete, "fin du match");
                yield return new WaitForSecondsRealtime(0.5f);
                Capture("4_fin_du_match.png");
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
            }
            Debug.Log("[Captures] Dossier : " + folder);
        }

        /// <summary>Poses de réussite du QTE de Ronaldo : A au round 1, B au round 2 (5_reussite_A.png, 6_reussite_B.png).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureSuccessPoses()
        {
            folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;
            PoseSwitcher player = controller.Stage.Player.Poses;

            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            try
            {
                yield return Wait(() => controller.UseCase.Phase != BattlePhase.PlayerTurn, "QTE réussi, round 1");
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual(0, player.CurrentSuccessPoseIndex, "Pose A attendue.");
                Capture("5_reussite_A.png");

                yield return Wait(() => controller.UseCase.RoundNumber == 2
                    && controller.UseCase.Phase != BattlePhase.PlayerTurn, "QTE réussi, round 2");
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.AreEqual(1, player.CurrentSuccessPoseIndex, "Pose B attendue.");
                Capture("6_reussite_B.png");
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
            }
            Debug.Log("[Captures] Dossier : " + folder);
        }

        /// <summary>
        /// Bandeau de début de tour : juste après son apparition (punch, recadrage en cours) et une fois le cadrage posé
        /// (7_debut_tour_joueur.png, 8_tour_joueur_cadre.png, 9_debut_tour_ordi.png, 10_tour_ordi_cadre.png).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureTurnBanners()
        {
            folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap);
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            try
            {
                yield return Wait(() => controller.Hud.BannerText.Contains("À toi"), "bandeau du joueur");
                yield return new WaitForSecondsRealtime(0.05f);
                Capture("7_debut_tour_joueur.png");
                yield return new WaitForSecondsRealtime(0.7f);
                Capture("8_tour_joueur_cadre.png");

                yield return Wait(() => controller.Hud.BannerText.Contains("l'ordi"), "bandeau de l'ordi");
                yield return new WaitForSecondsRealtime(0.05f);
                Capture("9_debut_tour_ordi.png");
                yield return new WaitForSecondsRealtime(0.7f);
                Capture("10_tour_ordi_cadre.png");
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
            }
            Debug.Log("[Captures] Dossier : " + folder);
        }

        /// <summary>Écran de choix du morceau (11_choix_morceau.png), puis tour du joueur sur « Dernier Round » à 125 BPM (12_jeu_125bpm.png).</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureSongMenuAndFastSong()
        {
            folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap);
            yield return SongSelectionTests.GoToSongStep(bootstrap);
            Assert.IsNotNull(bootstrap.SongMenu, "L'écran de choix doit être affiché.");

            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            try
            {
                RenderCanvasInCapture(bootstrap);
                yield return null;
                Capture("11_choix_morceau.png");

                bootstrap.SongMenu.Navigate(1);
                bootstrap.SongMenu.ConfirmHighlighted();
                yield return null;
                bootstrap.Menu.Confirm();
                yield return null;
                RoundController controller = bootstrap.Controller;
                Assert.AreEqual(125, bootstrap.CurrentSong.Bpm);
                controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
                RenderCanvasInCapture(bootstrap);

                yield return Wait(() => controller.UseCase.Battle.PlayerTurn.Score >= 500, "tour du joueur à 125 BPM");
                yield return new WaitForSecondsRealtime(0.1f);
                Capture("12_jeu_125bpm.png");
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
            }
            Debug.Log("[Captures] Dossier : " + folder);
        }

        void RenderCanvasInCapture(RoundBootstrap bootstrap)
        {
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
        }

        void Capture(string fileName)
        {
            var previous = RenderTexture.active;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, fileName), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        static IEnumerator Wait(Func<bool> condition, string step)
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
