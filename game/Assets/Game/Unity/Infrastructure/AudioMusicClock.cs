using Game.Application;
using UnityEngine;

namespace Game.Unity.Infrastructure
{
    /// <summary>
    /// Horloge calée sur l'audio (AudioSettings.dspTime) et lecture programmée du beat.
    /// Si le moteur audio est inactif (ex. Unity en mode batch sans carte son), bascule sur le temps réel.
    /// </summary>
    public sealed class AudioMusicClock : IMusicClock
    {
        const double FrozenAudioThreshold = 0.5;

        readonly AudioSource source;
        double startDsp;
        double startReal;
        double probeDsp;
        double probeReal;
        bool started;
        bool useRealtime;

        public AudioMusicClock(AudioSource source)
        {
            this.source = source;
        }

        /// <summary>(Re)lance le beat depuis son début après <paramref name="delaySeconds"/> ; Now vaut 0 à cet instant.</summary>
        public void Start(double delaySeconds)
        {
            probeDsp = AudioSettings.dspTime;
            probeReal = Time.realtimeSinceStartupAsDouble;
            startDsp = probeDsp + delaySeconds;
            startReal = probeReal + delaySeconds;
            if (source != null && source.clip != null)
            {
                source.Stop();
                source.time = 0f;
                source.PlayScheduled(startDsp);
            }
            started = true;
        }

        public void Stop()
        {
            if (source != null) source.Stop();
        }

        public double Now
        {
            get
            {
                if (!started) return double.NegativeInfinity;
                double real = Time.realtimeSinceStartupAsDouble;
                double dsp = AudioSettings.dspTime;
                if (!useRealtime && real - probeReal > FrozenAudioThreshold && dsp <= probeDsp)
                    useRealtime = true;
                return useRealtime ? real - startReal : dsp - startDsp;
            }
        }
    }
}
