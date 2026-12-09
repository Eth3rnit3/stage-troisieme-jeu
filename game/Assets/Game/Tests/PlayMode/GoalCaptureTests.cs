using System;
using System.Collections;
using System.IO;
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
    /// Captures 1920 × 1080 de la séquence du but (story #6) : préparation du tir, ballon en vol, célébration avec l'effet.
    /// Exclu des lancements habituels ([Explicit]) ; à lancer par son nom :
    /// -runTests -testPlatform PlayMode -testFilter Game.Tests.PlayMode.GoalCaptureTests
    /// Les PNG sont écrits dans %TEMP%/RoundCaptures.
    /// </summary>
    [Explicit("Captures d'écran à la demande, pas un test de règle.")]
    public class GoalCaptureTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";
        const float TimeoutSeconds = 150f;

        Camera camera;
        RenderTexture target;
        string folder;

        /// <summary>Le joueur marque : 13_preparation_tir.png, 14_ballon_en_vol.png, 15_celebration_effet.png.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CapturePlayerGoal()
        {
            RoundController controller = null;
            yield return Setup(AutoPlayMode.PerfectPlayer, c => controller = c);
            try
            {
                yield return CaptureSequence(controller, "13_preparation_tir.png", "14_ballon_en_vol.png", "15_celebration_effet.png");
            }
            finally
            {
                TearDownCamera();
            }
        }

        /// <summary>L'ordi marque : 16_celebration_ordi.png (gerbe orange, célébration de Messi).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureCpuGoal()
        {
            RoundController controller = null;
            yield return Setup(AutoPlayMode.MissEverything, c => controller = c);
            try
            {
                yield return CaptureSequence(controller, null, null, "16_celebration_ordi.png");
            }
            finally
            {
                TearDownCamera();
            }
        }

        IEnumerator CaptureSequence(RoundController controller, string windUp, string shot, string celebration)
        {
            yield return Wait(() => controller.GoalPhase == GoalPhase.WindUp, "préparation du tir");
            // Fin du recul, pendant la pause : buste en arrière, jambe armée.
            yield return new WaitForSeconds(GoalSequence.WindUpSeconds + GoalSequence.WindUpHoldSeconds * 0.5f);
            if (windUp != null) Capture(windUp);

            yield return Wait(() => controller.GoalPhase == GoalPhase.Shot, "tir");
            // Vers le sommet de la courbe.
            yield return new WaitForSeconds(GoalSequence.ShotSeconds * 0.45f);
            if (shot != null) Capture(shot);

            yield return Wait(() => controller.GoalPhase == GoalPhase.Celebration, "but");
            // La gerbe s'est ouverte, le gagnant est en l'air.
            yield return new WaitForSeconds(0.22f);
            Capture(celebration);
            Debug.Log("[Captures] Dossier : " + folder);
        }

        IEnumerator Setup(AutoPlayMode mode, Action<RoundController> found)
        {
            folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);
            Time.timeScale = 1f;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Round");
#endif
            yield return null;
            RoundBootstrap bootstrap = Object.FindAnyObjectByType<RoundBootstrap>();
            Assert.IsNotNull(bootstrap);
            bootstrap.Restart(mode);

            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            Canvas canvas = bootstrap.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            found(bootstrap.Controller);
        }

        void TearDownCamera()
        {
            if (camera != null) camera.targetTexture = null;
            if (target != null) target.Release();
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
