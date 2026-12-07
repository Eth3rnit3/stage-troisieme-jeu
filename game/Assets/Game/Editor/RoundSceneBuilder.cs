using System.IO;
using Game.Unity.Bootstrap;
using Game.Unity.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Crée la scène Round : une caméra orthographique et un objet « Round » portant le RoundBootstrap.
    /// Menu : Jeu > Créer la scène Round. En ligne de commande : -executeMethod Game.EditorTools.RoundSceneBuilder.BuildFromCommandLine
    /// </summary>
    public static class RoundSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Round.unity";

        [MenuItem("Jeu/Créer la scène Round")]
        public static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Scène Round",
                    "La scène existe déjà. La recréer efface les réglages faits dans l'Inspecteur. Continuer ?", "Recréer", "Annuler"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BuildFromCommandLine() => Build();

        static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.2f);
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<CameraFitter>();

            new GameObject("Round").AddComponent<RoundBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            AssetDatabase.SaveAssets();
            Debug.Log("[RoundSceneBuilder] Scène créée : " + ScenePath);
        }
    }
}
