// Samples in memory, one array per channel, and the conversion of a clip to the rate of the context, done the way Chromium's decodeAudioData does it (a windowed sinc over 32 samples).
using System;

namespace Korada.Sound
{
    public sealed class AudioBuffer
    {
        internal readonly float[][] data; internal readonly int size; internal ReverbImpulse impulse; // the spectra of this sound, if it served a convolver
        public AudioBuffer(int numberOfChannels, int length, double sampleRate) { data = new float[Math.Max(1, numberOfChannels)][]; size = Math.Max(1, length); for (int i = 0; i < data.Length; i++) data[i] = new float[size]; this.sampleRate = sampleRate; }
        internal AudioBuffer(float[] mono, double sampleRate) { data = new[] { mono }; size = mono.Length; this.sampleRate = sampleRate; }
        public double sampleRate { get; }
        public double length => size;
        public double duration => size / sampleRate;
        public double numberOfChannels => data.Length;
        public float[] getChannelData(double channel) => data[(int)channel]; // the samples themselves, not a copy

        // Numbers that are none, and those so small (-300 dB) that processors calculate with them a hundred times slower than with others, become 0
        bool clean; internal AudioBuffer Clean() { if (!clean) { clean = true; foreach (var d in data) Clean(d); } return this; }
        internal static void Clean(float[] a)
        {
            const int Tiny = 0x26901d7d, Huge = 0x4e6e6b28; // the bits of 1e-15f and 1e9f; those of positive numbers are in the same order as the numbers
            for (int i = 0; i < a.Length; i++) if ((uint)((BitConverter.SingleToInt32Bits(a[i]) & int.MaxValue) - Tiny) > Huge - Tiny) a[i] = 0;
        }
    }

    internal static class Resampler
    {
        const int Taps = 32, Fine = 32; static readonly object gate = new object(); static float[] table; static int tableUp, tableDown; // kernels of the last pair of rates

        static double[,] Kernels(double ratio) // 33 kernels, each shifted by another 1/32 of a sample
        {
            var k = new double[Fine + 1, Taps]; double cut = 0.9 * (ratio > 1 ? 1 / ratio : 1);
            for (int o = 0; o <= Fine; o++) for (int i = 0; i < Taps; i++)
            {
                double shift = o / (double)Fine, p = Math.PI * (i - Taps / 2 - shift), x = (i - shift) / Taps, w = 0.42 - 0.5 * Math.Cos(2 * Math.PI * x) + 0.08 * Math.Cos(4 * Math.PI * x);
                k[o, i] = w * (p != 0 ? Math.Sin(cut * p) / p : cut);
            }
            return k;
        }

        static float[] Table(int up, int down) // one kernel for each of the `up` places an output sample can have between two input samples
        {
            lock (gate)
            {
                if (table != null && tableUp == up && tableDown == down) return table; var k = Kernels(down / (double)up); var t = new float[up * Taps];
                for (int n = 0; n < up; n++) { double f = n / (double)up * Fine; int o = (int)f; f -= o; for (int i = 0; i < Taps; i++) t[n * Taps + i] = (float)(k[o, i] * (1 - f) + k[o + 1, i] * f); }
                table = t; tableUp = up; tableDown = down; return t;
            }
        }

        public static float[] Convert(float[] x, double from, double to)
        {
            if (from == to || x.Length == 0) return x; int a = (int)Math.Round(from), b = (int)Math.Round(to), g = a; for (int r = b; r != 0;) { int m = g % r; g = r; r = m; } // rates are whole numbers
            int down = a / g, up = b / g, n = (int)(x.Length / (from / to)); var y = new float[n]; if (up > 4096) return Odd(x, y, from / to);
            var t = Table(up, down); int at = -Taps / 2, phase = 0, step = down / up, rest = down % up, last = x.Length - Taps;
            for (int i = 0; i < n; i++)
            {
                int k = phase * Taps; float s = 0;
                if (at >= 0 && at <= last)
                {
                    float s0 = 0, s1 = 0, s2 = 0, s3 = 0;
                    for (int j = at, e = at + Taps; j < e; j += 4, k += 4) { s0 += x[j] * t[k]; s1 += x[j + 1] * t[k + 1]; s2 += x[j + 2] * t[k + 2]; s3 += x[j + 3] * t[k + 3]; }
                    s = s0 + s1 + (s2 + s3);
                }
                else for (int j = 0; j < Taps; j++) if (at + j >= 0 && at + j < x.Length) s += x[at + j] * t[k + j]; // nothing before and after the sound
                y[i] = s; at += step; phase += rest; if (phase >= up) { phase -= up; at++; }
            }
            return y;
        }

        static float[] Odd(float[] x, float[] y, double ratio) // rates without a small common step
        {
            var k = Kernels(ratio);
            for (int i = 0; i < y.Length; i++)
            {
                double p = i * ratio; int at = (int)p; double f = (p - at) * Fine; int o = (int)f; f -= o; at -= Taps / 2; double s = 0;
                for (int j = 0; j < Taps; j++) if (at + j >= 0 && at + j < x.Length) s += x[at + j] * (k[o, j] * (1 - f) + k[o + 1, j] * f); y[i] = (float)s;
            }
            return y;
        }
    }
}
