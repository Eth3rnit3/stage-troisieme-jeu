using System;
using System.Collections;
using System.IO;
using Game.Unity.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>Outils communs des tests PlayMode : chargement de la scène Round, attente, clic souris, captures.</summary>
    static class PlayModeSupport
    {
        public const string ScenePath = "Assets/Game/Scenes/Round.unity";

        public static IEnumerator LoadRound(Action<RoundBootstrap> found)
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

        public static IEnumerator WaitUntil(Func<bool> condition, string step, float timeoutSeconds = 150f)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > timeoutSeconds) Assert.Fail("Délai dépassé : " + step);
                yield return null;
            }
        }

        /// <summary>Clic souris complet (appui, relâchement, clic) envoyé par le système d'événements de l'UI.</summary>
        public static void Click(Selectable target)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            GameObject go = target.gameObject;
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerExitHandler);
        }

        /// <summary>Survol souris (sans clic).</summary>
        public static void Hover(Component target)
        {
            var data = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerEnterHandler);
        }

        public static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }

    /// <summary>
    /// Clavier virtuel de l'Input System : les touches simulées arrivent au jeu même sans fenêtre au premier plan.
    /// À créer dans [SetUp] et à libérer dans [TearDown].
    /// </summary>
    sealed class VirtualKeyboard : IDisposable
    {
        readonly InputSettings savedSettings;
        readonly InputSettings testSettings;
        readonly Keyboard keyboard;

        public VirtualKeyboard(string name)
        {
            // Copie de sauvegarde : l'Input System détruit l'objet de réglages remplacé s'il n'est pas un asset du projet.
            savedSettings = Object.Instantiate(InputSystem.settings);
            testSettings = Object.Instantiate(InputSystem.settings);
            testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = testSettings;
            keyboard = InputSystem.AddDevice<Keyboard>(name);
        }

        /// <summary>Appuie puis relâche une touche (une frame chacun).</summary>
        public IEnumerator Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        public void Dispose()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (savedSettings != null) InputSystem.settings = savedSettings;
            if (testSettings != null) Object.DestroyImmediate(testSettings);
        }
    }

    /// <summary>Captures 1920 × 1080 rendues par la caméra du jeu (canevas passés en espace caméra) dans %TEMP%/RoundCaptures.</summary>
    sealed class CaptureRig : IDisposable
    {
        readonly Camera camera;
        readonly RenderTexture target;

        public CaptureRig()
        {
            Folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(Folder);
            camera = Camera.main;
            target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
        }

        public string Folder { get; }

        /// <summary>Rend tous les canevas de <paramref name="root"/> par la caméra (l'ordre d'affichage suit leur sortingOrder).</summary>
        public void RenderCanvases(Component root)
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>())
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                // Plus le canevas est devant (sortingOrder), plus il est proche de la caméra.
                canvas.planeDistance = 1f - canvas.sortingOrder * 0.005f;
            }
        }

        public void Capture(string fileName)
        {
            var previous = RenderTexture.active;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(Folder, fileName), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        public void Dispose()
        {
            camera.targetTexture = null;
            target.Release();
        }
    }
}
