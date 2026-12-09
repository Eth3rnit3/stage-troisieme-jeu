using System;
using System.Collections;
using System.IO;
using Game.Application;
using Game.Unity.Bootstrap;
using Game.Unity.Infrastructure;
using Game.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Bouton de volume (bas-droite) : présent sur l'écran de choix, en jeu et en fin de match, curseur qui règle
    /// AudioListener.volume, touche M, réglage gardé par Rejouer, et aucun focus clavier gardé.
    /// Les PlayerPrefs « volume » et « muted » et le volume général sont remis à leur état d'origine après chaque test.
    /// Le clavier est un clavier virtuel ajouté à l'Input System pour le test.
    /// </summary>
    public class VolumeTests
    {
        const string ScenePath = "Assets/Game/Scenes/Round.unity";

        bool hadVolume, hadMuted;
        int savedVolume, savedMuted;
        float savedListenerVolume;
        InputSettings savedInputSettings, testInputSettings;
        Keyboard keyboard;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            hadVolume = PlayerPrefs.HasKey(PlayerPrefsVolumeStore.VolumeKey);
            hadMuted = PlayerPrefs.HasKey(PlayerPrefsVolumeStore.MutedKey);
            savedVolume = PlayerPrefs.GetInt(PlayerPrefsVolumeStore.VolumeKey);
            savedMuted = PlayerPrefs.GetInt(PlayerPrefsVolumeStore.MutedKey);
            savedListenerVolume = AudioListener.volume;

            // Réglages Input System propres au test : les touches simulées arrivent au jeu même sans fenêtre au premier plan.
            // Copie de sauvegarde : l'Input System détruit l'objet de réglages remplacé s'il n'est pas un asset du projet.
            savedInputSettings = Object.Instantiate(InputSystem.settings);
            testInputSettings = Object.Instantiate(InputSystem.settings);
            testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = testInputSettings;
            keyboard = InputSystem.AddDevice<Keyboard>("ClavierTestVolume");
        }

        [TearDown]
        public void TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (savedInputSettings != null) InputSystem.settings = savedInputSettings;
            if (testInputSettings != null) Object.DestroyImmediate(testInputSettings);

            Restore(PlayerPrefsVolumeStore.VolumeKey, hadVolume, savedVolume);
            Restore(PlayerPrefsVolumeStore.MutedKey, hadMuted, savedMuted);
            PlayerPrefs.Save();
            AudioListener.volume = savedListenerVolume;
        }

        static void Restore(string key, bool had, int value)
        {
            if (had) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Button_IsVisibleOnMenu_InGame_AndAtMatchEnd_WithoutOverlappingTheHud()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);

            VolumeView volume = bootstrap.Volume;
            Assert.IsNotNull(volume, "Le bouton de volume doit exister sur les menus.");
            Assert.IsNotNull(bootstrap.Menu);
            Assert.IsTrue(volume.ToggleButton.gameObject.activeInHierarchy);
            Assert.AreEqual(Navigation.Mode.None, volume.ToggleButton.navigation.mode);
            Assert.AreEqual(Navigation.Mode.None, volume.MuteButton.navigation.mode);
            Assert.AreEqual(Navigation.Mode.None, volume.Slider.navigation.mode);
            Rect button = ScreenRect(volume.ButtonRect);
            Assert.Greater(button.center.x, Screen.width * 0.5f, "Bouton à droite.");
            Assert.Less(button.center.y, Screen.height * 0.5f, "Bouton en bas.");

            bootstrap.ChooseSong(0);
            yield return null;
            Assert.AreSame(volume, bootstrap.Volume, "Le même bouton reste en jeu.");
            Assert.IsTrue(volume.ToggleButton.gameObject.activeInHierarchy);

            volume.TogglePanel();
            Canvas.ForceUpdateCanvases();
            Rect panel = ScreenRect(volume.PanelRect);
            var hudParts = new[]
            {
                ("Tableau", bootstrap.Controller.Hud.ScoreboardRect),
                ("PointsJoueur", (RectTransform)GameObject.Find("PointsJoueur").transform),
                ("ScoreAdverse", (RectTransform)GameObject.Find("ScoreAdverse").transform),
            };
            foreach ((string name, RectTransform part) in hudParts)
            {
                Rect hud = ScreenRect(part);
                Assert.IsFalse(button.Overlaps(hud), $"Le bouton chevauche « {name} ».");
                Assert.IsFalse(panel.Overlaps(hud), $"Le curseur chevauche « {name} ».");
            }

            // Écran de fin (affiché directement) : le bouton reste visible, à côté du bouton Rejouer.
            bootstrap.Controller.Hud.ShowMatchResult(true, 2, 0);
            yield return null;
            Assert.IsTrue(volume.ToggleButton.gameObject.activeInHierarchy);
            Rect replay = ScreenRect((RectTransform)bootstrap.Controller.Hud.ReplayButton.transform);
            Assert.IsFalse(button.Overlaps(replay), "Le bouton de volume chevauche Rejouer.");
            Assert.IsFalse(panel.Overlaps(replay), "Le curseur chevauche Rejouer.");
            Assert.Greater(volume.Canvas.sortingOrder, bootstrap.Controller.Hud.ReplayButton.GetComponentInParent<Canvas>().sortingOrder,
                "Le bouton de volume reste devant le voile de fin de match.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Slider_SetsListenerVolume_SavesIt_AndReleasesFocus()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            VolumeView volume = bootstrap.Volume;

            Click(volume.ToggleButton);
            yield return null;
            Assert.IsTrue(volume.IsOpen, "Un clic ouvre le curseur.");
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Le bouton ne garde pas le focus.");

            volume.Slider.value = 35f;
            yield return null;
            Assert.AreEqual(0.35f, AudioListener.volume, 1e-4f);
            Assert.AreEqual("35 %", volume.LabelText);
            Assert.AreEqual(35, PlayerPrefs.GetInt(PlayerPrefsVolumeStore.VolumeKey));
            Assert.AreEqual(0, PlayerPrefs.GetInt(PlayerPrefsVolumeStore.MutedKey));
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Le curseur ne garde pas le focus.");

            // Clic sur l'icône du curseur ouvert : muet, puis son rétabli.
            Click(volume.MuteButton);
            yield return null;
            Assert.IsTrue(volume.Setting.Muted);
            Assert.AreEqual(0f, AudioListener.volume);
            Assert.AreEqual("Muet", volume.LabelText);
            Assert.AreEqual(1, PlayerPrefs.GetInt(PlayerPrefsVolumeStore.MutedKey));
            Click(volume.MuteButton);
            yield return null;
            Assert.AreEqual(0.35f, AudioListener.volume, 1e-4f);
            Assert.IsNull(EventSystem.current.currentSelectedGameObject);

            Click(volume.ToggleButton);
            yield return null;
            Assert.IsFalse(volume.IsOpen, "Un second clic ferme le curseur.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MKey_MutesThenRestoresSound()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.ChooseSong(0);
            yield return null;
            VolumeView volume = bootstrap.Volume;
            volume.SetPercent(70);

            yield return Press(Key.M);
            Assert.IsTrue(volume.Setting.Muted, "M coupe le son.");
            Assert.AreEqual(0f, AudioListener.volume);

            yield return Press(Key.M);
            Assert.IsFalse(volume.Setting.Muted, "M rétablit le son.");
            Assert.AreEqual(0.7f, AudioListener.volume, 1e-4f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Volume_IsKeptAfterReplay()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            bootstrap.ChooseSong(0);
            yield return null;
            VolumeView volume = bootstrap.Volume;
            volume.TogglePanel();
            volume.Slider.value = 42f;
            yield return null;
            RoundController previous = bootstrap.Controller;

            previous.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            Assert.AreNotSame(previous, bootstrap.Controller, "Rejouer reconstruit le match.");
            Assert.AreSame(volume, bootstrap.Volume);
            Assert.AreEqual(42, volume.Setting.Percent);
            Assert.AreEqual(42f, volume.Slider.value);
            Assert.AreEqual(0.42f, AudioListener.volume, 1e-4f);

            volume.ToggleMute();
            bootstrap.Controller.Hud.ReplayButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(volume.Setting.Muted, "Le muet est gardé aussi.");
            Assert.AreEqual(0f, AudioListener.volume);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ArrowsAndSpace_DoNotMoveSliderNorClickButton()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            VolumeView volume = bootstrap.Volume;

            Click(volume.ToggleButton);
            volume.Slider.value = 50f;
            yield return null;
            Assert.IsNull(EventSystem.current.currentSelectedGameObject);

            // Pire cas : le curseur se retrouve sélectionné (clic, glisser…). Il doit rendre le focus avant la frame suivante.
            EventSystem.current.SetSelectedGameObject(volume.Slider.gameObject);
            yield return null;
            Assert.IsNull(EventSystem.current.currentSelectedGameObject, "Le curseur rend le focus aussitôt.");

            yield return Press(Key.RightArrow);
            yield return Press(Key.LeftArrow);
            yield return Press(Key.UpArrow);
            Assert.AreEqual(50f, volume.Slider.value, "Les flèches ne déplacent pas le curseur.");
            Assert.AreEqual(50, volume.Setting.Percent);

            // Espace ne reclique pas le bouton (le curseur resterait sinon ouvert/fermé à tort).
            Assert.IsTrue(volume.IsOpen);
            yield return Press(Key.Space);
            Assert.IsTrue(volume.IsOpen, "Espace ne reclique pas le bouton de volume.");
            Assert.IsNull(EventSystem.current.currentSelectedGameObject);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ClickOnVolume_TriggersNoGameAction()
        {
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);
            VolumeView volume = bootstrap.Volume;

            // Menus : le clic ne valide aucun écran et ne choisit aucun morceau.
            Click(volume.ToggleButton);
            Click(volume.MuteButton);
            Click(volume.MuteButton);
            yield return null;
            Assert.IsNotNull(bootstrap.Menu, "Les menus restent affichés.");
            Assert.AreEqual(SetupStep.Title, bootstrap.Menu.Step, "Toujours sur l'écran titre.");
            Assert.AreEqual(-1, bootstrap.SelectedSongIndex, "Aucun morceau choisi.");
            Assert.IsNull(bootstrap.Controller, "Aucun match lancé.");

            // En jeu : le clic ne relance pas le match et ne change pas le score.
            bootstrap.ChooseSong(0);
            yield return null;
            RoundController controller = bootstrap.Controller;
            int goals = controller.Hud.DisplayedPlayerGoals + controller.Hud.DisplayedCpuGoals;
            Click(volume.ToggleButton);
            Click(volume.ToggleButton);
            yield return null;
            Assert.AreSame(controller, bootstrap.Controller, "Le match n'est pas relancé.");
            Assert.AreEqual(goals, controller.Hud.DisplayedPlayerGoals + controller.Hud.DisplayedCpuGoals);
            Assert.IsFalse(controller.Hud.ReplayVisible);
        }

        /// <summary>
        /// Captures 1920 × 1080 dans %TEMP%/RoundCaptures : écran titre avec le bouton (13_volume_menu.png),
        /// puis en jeu avec le curseur ouvert (14_volume_jeu.png). Lancement par son nom.
        /// </summary>
        [UnityTest, Timeout(300000), Explicit("Captures d'écran à la demande, pas un test de règle.")]
        public IEnumerator CaptureVolume()
        {
            string folder = Path.Combine(Path.GetTempPath(), "RoundCaptures");
            Directory.CreateDirectory(folder);
            RoundBootstrap bootstrap = null;
            yield return LoadRound(b => bootstrap = b);

            Camera camera = Camera.main;
            var target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            try
            {
                RenderInCapture(bootstrap.GetComponentInChildren<Canvas>(), camera);
                RenderInCapture(bootstrap.Volume.Canvas, camera);
                yield return null;
                Capture(camera, target, Path.Combine(folder, "13_volume_menu.png"));

                bootstrap.ChooseSong(0);
                yield return null;
                RoundController controller = bootstrap.Controller;
                controller.SetAutoPlay(AutoPlayMode.PerfectPlayer);
                RenderInCapture(bootstrap.GetComponentInChildren<Canvas>(), camera);
                bootstrap.Volume.TogglePanel();
                bootstrap.Volume.SetPercent(65);

                float start = Time.realtimeSinceStartup;
                while (controller.UseCase.Battle.PlayerTurn.Score < 300)
                {
                    if (Time.realtimeSinceStartup - start > 120f) Assert.Fail("Délai dépassé : tour du joueur");
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.1f);
                Capture(camera, target, Path.Combine(folder, "14_volume_jeu.png"));
            }
            finally
            {
                camera.targetTexture = null;
                target.Release();
            }
            Debug.Log("[Captures] Dossier : " + folder);
        }

        static void RenderInCapture(Canvas canvas, Camera camera)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
        }

        static void Capture(Camera camera, RenderTexture target, string path)
        {
            var previous = RenderTexture.active;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        /// <summary>Clic souris complet (appui, relâchement, clic) envoyé par le système d'événements de l'UI.</summary>
        static void Click(Selectable target)
        {
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            GameObject go = target.gameObject;
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(go, data, ExecuteEvents.pointerExitHandler);
        }

        /// <summary>Appuie puis relâche une touche du clavier virtuel (une frame chacun).</summary>
        IEnumerator Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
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
    }
}
