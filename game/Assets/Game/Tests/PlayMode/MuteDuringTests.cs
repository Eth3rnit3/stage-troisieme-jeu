using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(Game.Tests.PlayMode.MuteDuringTests))]

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// Silence pendant les tests PlayMode (demande de Kenzo, 10/12) : chaque frame, toutes les sources audio de la scène
    /// sont passées en <c>AudioSource.mute</c>. La lecture continue (l'horloge de la musique avance normalement) et rien de
    /// logique ne change : ni le réglage de volume (PlayerPrefs), ni <c>AudioListener.volume</c> vérifié par VolumeTests,
    /// ni le volume de Windows. Actif seulement pendant une exécution de tests (rappel du Test Runner), jamais en Play normal.
    /// Les vidéos de but n'ont pas de son (<c>VideoAudioOutputMode.None</c>).
    /// </summary>
    public sealed class MuteDuringTests : ITestRunCallback
    {
        public void RunStarted(ITest testsToRun) { }

        public void RunFinished(ITestResult testResults) => SilentAudio.Stop();

        public void TestStarted(ITest test)
        {
            if (UnityEngine.Application.isPlaying) SilentAudio.Ensure();
        }

        public void TestFinished(ITestResult result) { }
    }

    sealed class SilentAudio : MonoBehaviour
    {
        static SilentAudio instance;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("SilenceDesTests") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SilentAudio>();
        }

        public static void Stop()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        void Update() => MuteAll();
        void LateUpdate() => MuteAll();

        static void MuteAll()
        {
            foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!source.mute) source.mute = true;
        }
    }
}
