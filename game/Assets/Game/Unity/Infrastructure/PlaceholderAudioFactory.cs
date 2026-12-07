using System;
using UnityEngine;

namespace Game.Unity.Infrastructure
{
    /// <summary>
    /// Sons provisoires synthétisés au lancement. Ils ne servent que si aucun fichier audio
    /// n'est renseigné dans l'Inspecteur du RoundBootstrap.
    /// </summary>
    public static class PlaceholderAudioFactory
    {
        const int SampleRate = 44100;

        /// <summary>Boucle kick / caisse claire / charleston de <paramref name="bars"/> mesures en 4/4.</summary>
        public static AudioClip CreateBeatLoop(double bpm, int bars)
        {
            double secondsPerBeat = 60.0 / bpm;
            int beats = bars * 4;
            int length = (int)Math.Round(beats * secondsPerBeat * SampleRate);
            var data = new float[length];
            var random = new System.Random(7);

            for (int halfBeat = 0; halfBeat < beats * 2; halfBeat++)
            {
                int start = (int)Math.Round(halfBeat * 0.5 * secondsPerBeat * SampleRate);
                int beatInBar = (halfBeat / 2) % 4;
                bool onBeat = halfBeat % 2 == 0;

                AddHat(data, start, onBeat ? 0.18f : 0.12f, random);
                if (onBeat && (beatInBar == 0 || beatInBar == 2)) AddKick(data, start, 0.9f);
                if (onBeat && (beatInBar == 1 || beatInBar == 3)) AddSnare(data, start, 0.55f, random);
                // Petit kick fantôme sur le « et » du 3e temps pour un groove plus hip-hop.
                if (!onBeat && beatInBar == 2) AddKick(data, start, 0.5f);
            }

            Normalize(data, 0.85f);
            return Create("Beat provisoire", data);
        }

        public static AudioClip CreateTone(string name, float frequency, float duration, float volume)
        {
            int length = (int)(duration * SampleRate);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Exp(-t * 18f) * Mathf.Clamp01(i / 80f);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
            }
            return Create(name, data);
        }

        public static AudioClip CreateMissBuzz()
        {
            int length = (int)(0.15f * SampleRate);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 110f * t));
                data[i] = square * Mathf.Exp(-t * 14f) * 0.25f;
            }
            return Create("Raté", data);
        }

        public static AudioClip CreateBallKick()
        {
            var data = new float[(int)(0.2f * SampleRate)];
            AddKick(data, 0, 1f);
            AddSnare(data, 0, 0.2f, new System.Random(3));
            Normalize(data, 0.8f);
            return Create("Frappe", data);
        }

        /// <summary>Coup de sifflet suivi d'une clameur de foule (bruit filtré qui monte puis retombe).</summary>
        public static AudioClip CreateGoalCheer()
        {
            float duration = 2.2f;
            int length = (int)(duration * SampleRate);
            var data = new float[length];
            var random = new System.Random(11);
            float smoothed = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                smoothed += (noise - smoothed) * 0.08f;
                float crowd = smoothed * Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((duration - t) / 1.2f) * 1.6f;
                float whistle = t < 0.35f
                    ? Mathf.Sin(2f * Mathf.PI * (2800f + 60f * Mathf.Sin(2f * Mathf.PI * 30f * t)) * t) * 0.25f
                    : 0f;
                data[i] = crowd + whistle;
            }
            Normalize(data, 0.8f);
            return Create("But", data);
        }

        static void AddKick(float[] data, int start, float volume)
        {
            int length = (int)(0.25f * SampleRate);
            double phase = 0;
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float frequency = 45f + 90f * Mathf.Exp(-t * 30f);
                phase += 2 * Math.PI * frequency / SampleRate;
                data[start + i] += (float)Math.Sin(phase) * Mathf.Exp(-t * 12f) * volume;
            }
        }

        static void AddSnare(float[] data, int start, float volume, System.Random random)
        {
            int length = (int)(0.18f * SampleRate);
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                float tone = Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.5f;
                data[start + i] += (noise * Mathf.Exp(-t * 22f) + tone * Mathf.Exp(-t * 30f)) * volume;
            }
        }

        static void AddHat(float[] data, int start, float volume, System.Random random)
        {
            int length = (int)(0.05f * SampleRate);
            float previous = 0f;
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                float highPassed = noise - previous;
                previous = noise;
                data[start + i] += highPassed * Mathf.Exp(-t * 90f) * volume;
            }
        }

        static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (float sample in data) max = Mathf.Max(max, Mathf.Abs(sample));
            if (max <= 0f) return;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        static AudioClip Create(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
