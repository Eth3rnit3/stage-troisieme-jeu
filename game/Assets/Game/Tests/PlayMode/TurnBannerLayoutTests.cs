using System.Collections;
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
    /// Le bandeau de début de tour (« À toi ! », « Au tour de l'ordi ») ne doit recouvrir ni la piste de notes
    /// ni le tableau des buts, à son échelle maximale (punch), pendant tout le temps où il est affiché.
    /// Rendu dans une image 1920 × 1080 (comme les captures), quel que soit l'écran du lancement en batch.
    /// </summary>
    public class TurnBannerLayoutTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 60f;

        [UnityTest, Timeout(240000)]
        public IEnumerator TurnBanners_DoNotOverlapTrackOrScoreboard()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap, "RoundBootstrap introuvable dans la scène Round.");
            bootstrap.Restart(AutoPlayMode.PerfectPlayer);
            RoundController controller = bootstrap.Controller;

            Camera camera = Camera.main;
            var target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            camera.aspect = 16f / 9f;
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            // Une frame pour que le jeu replace le bandeau dans ce rendu 1920 × 1080 (il l'a placé pour l'écran du batch).
            yield return null;

            try
            {
                yield return CheckTurnBanner(controller, camera, BattlePhase.PlayerTurn, "À toi");
                yield return CheckTurnBanner(controller, camera, BattlePhase.CpuTurn, "l'ordi");
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                target.Release();
            }
        }

        static IEnumerator CheckTurnBanner(RoundController controller, Camera camera, BattlePhase phase, string expected)
        {
            float start = Time.realtimeSinceStartup;
            while (!(controller.UseCase.Phase == phase && controller.Hud.BannerText.Contains(expected)))
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds) Assert.Fail("Bandeau « " + expected + " » jamais affiché.");
                yield return null;
            }

            int frames = 0;
            var screen = new Rect(0f, 0f, camera.pixelWidth, camera.pixelHeight);
            while (controller.Hud.BannerText.Contains(expected))
            {
                Canvas.ForceUpdateCanvases();
                Rect banner = MaxPunchRect(controller.Hud.BannerRect, camera);
                Rect track = controller.Track.ScreenRect(camera);
                Rect board = ScreenRect(controller.Hud.ScoreboardRect, camera);
                string where = $"{expected}, frame {frames} : bandeau {banner}, piste {track}, tableau {board}";
                Assert.IsFalse(banner.Overlaps(track), "Le bandeau recouvre la piste. " + where);
                Assert.IsFalse(banner.Overlaps(board), "Le bandeau recouvre le tableau. " + where);
                Assert.IsTrue(screen.Contains(banner.min) && screen.Contains(banner.max), "Le bandeau sort de l'écran. " + where);
                frames++;
                yield return null;
            }
            Assert.Greater(frames, 0);
            Debug.Log($"[Bandeau] « {expected} » contrôlé sur {frames} frames.");
        }

        /// <summary>Rectangle écran du bandeau, agrandi à l'échelle maximale de son punch.</summary>
        static Rect MaxPunchRect(RectTransform rect, Camera camera)
        {
            Rect current = ScreenRect(rect, camera);
            float factor = HudView.BannerMaxScale / Mathf.Max(0.01f, rect.localScale.x);
            var size = current.size * factor;
            return new Rect(current.center - size * 0.5f, size);
        }

        static Rect ScreenRect(RectTransform rect, Camera camera)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Vector3 corner in corners)
            {
                Vector2 point = camera.WorldToScreenPoint(corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
