using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Construit la version Web (WebGL) des scènes activées, avec les réglages actuels du projet.
    /// En ligne de commande :
    /// Unity.exe -batchmode -quit -projectPath game -buildTarget WebGL
    ///   -executeMethod Game.EditorTools.WebBuild.Build -webBuildOutput <dossier>
    /// Le dossier de sortie doit être hors des sources (par défaut : ../../stage-troisieme-jeu-web).
    /// </summary>
    public static class WebBuild
    {
        public static void Build()
        {
            var output = ReadArgument("-webBuildOutput")
                ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "stage-troisieme-jeu-web"));

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("WebBuild : aucune scène activée dans les Build Settings.");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"WebBuild : {scenes.Length} scène(s) [{string.Join(", ", scenes)}] vers {output}");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"WebBuild : {summary.result}, {summary.totalSize} octets, {summary.totalTime}, {summary.totalErrors} erreur(s).");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }

        static string ReadArgument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
