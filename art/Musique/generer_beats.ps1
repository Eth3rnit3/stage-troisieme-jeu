$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;

public static class CityNightBeats
{
    const int Rate = 48000;
    const int Beats = 24;
    const double Tau = 2 * Math.PI;

    public static void Render(string path, int bpm, bool fast)
    {
        int beatSamples = Rate * 60 / bpm;
        int count = beatSamples * Beats;
        var mix = new double[count];
        var random = new Random(bpm);
        int[] roots = fast ? new[] { 38, 41, 36, 43 } : new[] { 33, 33, 36, 31 };
        for (int beat = 0; beat < Beats; beat++)
        {
            int start = beat * beatSamples;
            int barBeat = beat % 4;
            int root = roots[(beat / 4) % roots.Length];
            if (barBeat == 0 || barBeat == 2 || fast && barBeat == 3)
                Add(mix, start, .24, t => .55 * Sin(49 * t + 2.4 * (1 - Math.Exp(-42 * t))) * Math.Exp(-16 * t));
            if (barBeat % 2 == 1)
                Add(mix, start, .16, t => (.22 * Noise(random) + .13 * Sin(182 * t)) * Math.Exp(-29 * t));

            AddHat(mix, start, .10, random);
            AddHat(mix, start + beatSamples / 2, .073, random);
            if (fast && barBeat == 3)
                AddHat(mix, start + 3 * beatSamples / 4, .055, random);

            if (barBeat != 3 || fast)
                Add(mix, start, (double)beatSamples / Rate * .88, t =>
                    (.22 * Sin(Freq(root) * t) + .045 * Sin(2 * Freq(root) * t)) * Math.Exp(-6 * t));

            if (barBeat == 0 || barBeat == 2)
            {
                int[] chord = { root + 24, root + (barBeat == 0 ? 27 : 31), root + 31 };
                foreach (int note in chord)
                {
                    double hz = Freq(note);
                    Add(mix, start + (barBeat == 0 ? 0 : beatSamples / 2), .34, t =>
                        .075 * (Sin(hz * t + .18 * Sin(hz * 2 * t)) + .15 * Sin(3 * hz * t)) * Math.Exp(-11 * t));
                }
            }

            // The sixth bar opens on the QTE with the current 4 + 14 + 2 beat timing.
            if (beat == 20)
                Add(mix, start, .22, t => .14 * (Sin(660 * t) + .5 * Sin(990 * t)) * Math.Exp(-13 * t));
        }

        double peak = 0;
        foreach (double sample in mix) peak = Math.Max(peak, Math.Abs(sample));
        using (var wav = new BinaryWriter(File.Create(path), Encoding.ASCII))
        {
            wav.Write(Encoding.ASCII.GetBytes("RIFF"));
            wav.Write(36 + count * 2);
            wav.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            wav.Write(16);
            wav.Write((short)1);
            wav.Write((short)1);
            wav.Write(Rate);
            wav.Write(Rate * 2);
            wav.Write((short)2);
            wav.Write((short)16);
            wav.Write(Encoding.ASCII.GetBytes("data"));
            wav.Write(count * 2);
            foreach (double sample in mix) wav.Write((short)Math.Round(sample / peak * 27000));
        }
    }

    static double Sin(double cycles) { return Math.Sin(Tau * cycles); }
    static double Freq(int midi) { return 440 * Math.Pow(2, (midi - 69) / 12.0); }
    static double Noise(Random random) { return random.NextDouble() * 2 - 1; }

    static void AddHat(double[] mix, int start, double gain, Random random)
    {
        double previous = 0;
        Add(mix, start, .09, t =>
        {
            double sample = Noise(random);
            double high = (sample - previous) * .5;
            previous = sample;
            return gain * high * Math.Exp(-59 * t);
        });
    }

    static void Add(double[] mix, int start, double duration, Func<double, double> voice)
    {
        int length = Math.Min((int)(duration * Rate), mix.Length - start);
        for (int i = 0; i < length; i++)
        {
            double envelope = Math.Min(1, Math.Min(i / 48.0, (length - 1 - i) / 480.0));
            mix[start + i] += voice((double)i / Rate) * envelope;
        }
    }
}
'@
[CityNightBeats]::Render((Join-Path $PSScriptRoot 'Bitume_90BPM.wav'), 90, $false)
[CityNightBeats]::Render((Join-Path $PSScriptRoot 'DernierRound_125BPM.wav'), 125, $true)
