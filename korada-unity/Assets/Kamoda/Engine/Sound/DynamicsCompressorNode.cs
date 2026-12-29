// The compressor. The Web Audio standard only sketches it; curve, times and constants are those of Chromium, so that the mix is as loud and as dense as in the browser.
// A level curve decides how much each sample should be turned down, a follower smooths that, and the gain runs after it: fast down, and up the faster the more there is to go.
// The sound itself is held back by 6 ms, so that the gain is already down when a peak arrives.
using System;

namespace Korada.Sound
{
    public sealed class DynamicsCompressorNode : AudioNode
    {
        public readonly AudioParam threshold, knee, ratio, attack, release;
        internal DynamicsCompressorNode(AudioContext c) : base(c)
        {
            AudioParam P(double v, double lo, double hi) => new AudioParam(c, v, lo, hi, false);
            threshold = P(-24, -100, 0); knee = P(30, 0, 40); ratio = P(12, 1, 20); attack = P(0.003, 0, 1); release = P(0.25, 0, 1); width = 2; live = true; // it listens from the start, as in the browser, and has come to rest by the time of the first sound
            delay = (int)(0.006f * (float)c.sampleRate); holdL = new float[delay + N]; holdR = new float[delay + N]; tail = (long)(c.sampleRate * 5 * 0.325) + delay;
        }

        // ---- audio thread
        const float Warp = 1.5707963267948966f; const int Huge = 0x4e6e6b28; // a quarter turn; the bits of 1e9f
        readonly float[] holdL, holdR; readonly int delay; readonly long tail; long quiet; // samples on their way through; samples since there was sound
        float level, gain = 1, deepest = -1; // the follower; the gain before the last bend; the largest step down of the attack that is going on
        float forT = float.NaN, forK, forR, lin, slope, bend, kneeLin, makeup; double lnTop; // the curve, and what it was made for: straight up to lin, bent up to kneeLin, then steady in decibels

        static float Db(double x) => (float)(20 * Math.Log10(x));
        static float Lin(float db) => (float)Math.Pow(10, 0.05f * db);
        float Knee(float x, float k) => x < lin ? x : lin + (1 - (float)Math.Exp(-k * (x - lin))) / k;

        void Curve(float t, float w, float r)
        {
            if (t == forT && w == forK && r == forR) return; forT = t; forK = w; forR = r; lin = Lin(t); slope = 1 / r;
            float x = Lin(t + w), x2 = 1, d2 = 0, lo = 0.1f, hi = 10000, k = 5, s = 1; bool above = !(x < lin); if (above) { x2 = (float)(x * 1.001); d2 = Db(x2); }
            for (int i = 0; i < 15; i++) { if (above) s = (Db(Knee(x2, k)) - Db(Knee(x, k))) / (d2 - (t + w)); if (s < slope) hi = k; else lo = k; k = (float)Math.Sqrt(lo * hi); } // so bent that it is as steep as the ratio at the end of the knee
            bend = k; kneeLin = Lin(t + w); float o = Db(Knee(kneeLin, k)); lnTop = (o - slope * (t + w)) * (Math.Log(10) / 20); makeup = (float)Math.Pow(1 / (1 < kneeLin ? Knee(1, k) : Math.Exp(lnTop)), 0.6f);
        }

        internal override void Make()
        {
            int n = Gather(out var a, out var b); width = 2;
            if (n == 0) { if (quiet > tail) { if (ins == null) Tire(); return; } quiet += N; a = context.Take(); b = context.Take(); Array.Clear(a, 0, N); Array.Clear(b, 0, N); }
            else { quiet = 0; if (n == 1) { b = context.Take(); Array.Copy(a, b, N); } }

            Curve(threshold.Once(), knee.Once(), ratio.Once()); float sr = (float)context.sampleRate, attackFrames = Math.Max(0.001f, attack.Once()) * sr, releaseFrames = sr * release.Once(); double fall = Math.Log(10) / 20 / (0.0025f * sr);
            var top = context.work[0]; // the louder channel, found without a branch: the bits of positive numbers are in the same order as the numbers
            for (int i = 0; i < N; i++)
            {
                int x = BitConverter.SingleToInt32Bits(a[i]) & int.MaxValue, y = BitConverter.SingleToInt32Bits(b[i]) & int.MaxValue, d = x - y; x -= d & d >> 31; if (x > Huge) { x = 0; a[i] = b[i] = 0; } top[i] = BitConverter.Int32BitsToSingle(x);
            }
            Array.Copy(a, 0, holdL, delay, N); Array.Copy(b, 0, holdR, delay, N);
            for (int i = 0; i < N; i += 32)
            {
                if (!(Math.Abs(level) < 1e9f)) level = 1; if (!(Math.Abs(gain) < 1e9f)) gain = 1;
                float want = (float)Math.Asin(level) / Warp, rate; bool up = want > gain; float step = want == 0 ? (up ? -1 : 1) : Db(gain / want);
                if (up)
                {
                    deepest = -1; if (!(Math.Abs(step) < 1e9f)) step = -1; float x = 0.25f * (Math.Min(0, Math.Max(-12, step)) + 12), x2 = x * x; // -12 dB ... 0 dB: 0 ... 3
                    rate = Lin(5 / (releaseFrames * (0.09f + 0.005988750244256711f * x + 0.05040951344108522f * x2 + 0.012655416910923136f * x2 * x + 0.0009463194037350337f * x2 * x2)));
                }
                else
                {
                    if (!(Math.Abs(step) < 1e9f)) step = 1; if (deepest == -1 || deepest < step) deepest = step;
                    rate = 1 - (float)Math.Pow(0.25f / Math.Max(0.5f, deepest), 1 / attackFrames);
                }
                level = Follow(top, i, level, fall); gain = Glide(top, i, gain, want, rate);
            }
            for (int i = 0; i < N; i += 4) { float p = top[i], q = top[i + 1], r = top[i + 2], s = top[i + 3]; a[i] = holdL[i] * p; a[i + 1] = holdL[i + 1] * q; a[i + 2] = holdL[i + 2] * r; a[i + 3] = holdL[i + 3] * s; b[i] = holdR[i] * p; b[i + 1] = holdR[i + 1] * q; b[i + 2] = holdR[i + 2] * r; b[i + 3] = holdR[i + 3] * s; }
            Array.Copy(holdL, N, holdL, 0, delay); Array.Copy(holdR, N, holdR, 0, delay); l = a; r = b; ch = 2;
        }

        float Follow(float[] top, int i, float v, double fall) // what each sample asks for goes down at once and comes back slowly
        {
            float idle = Rise(2 * fall), low = Math.Max(lin, 0.0001f);
            for (int e = i + 32; i < e; i++)
            {
                float x = top[i]; if (x < low) { v += (1 - v) * idle; if (v > 1) v = 1; continue; }
                double y; float cut; if (x < kneeLin) { cut = (lin + (1 - (float)Math.Exp(-bend * (x - lin))) / bend) / x; y = 0; } else { y = lnTop + (slope - 1.0) * Math.Log(x); cut = (float)Math.Exp(y); }
                if (cut > v) { if (y == 0) y = Math.Log(cut); v += (cut - v) * (cut == 1 ? idle : Rise(Math.Max(2, y * (-20 / Math.Log(10))) * fall)); } else v = cut; if (v > 1) v = 1;
            }
            return Math.Abs(v) < 1e-30f ? 0 : v;
        }
        static float Rise(double u) => (float)(u * (1 + u * (1 / 2.0 + u * (1 / 6.0 + u * (1 / 24.0 + u * (1 / 120.0)))))); // e^u - 1 for small u

        float Glide(float[] o, int i, float g, float want, float rate) // the gain for 32 samples, bent by a quarter of a sine
        {
            bool down = rate < 1; float m = makeup;
            for (int e = i + 32; i < e; i += 2)
            {
                float h; if (down) { h = g + (want - g) * rate; g = h + (want - h) * rate; } else { h = g * rate; if (h > 1) h = 1; g = h * rate; if (g > 1) g = 1; }
                float x = h * h, y = g * g;
                o[i] = m * h * (1.5707963266f + x * (-0.6459640927f + x * (0.0796925873f + x * (-0.0046816204f + x * (0.0001602172f - x * 0.0000034182f))))); o[i + 1] = m * g * (1.5707963266f + y * (-0.6459640927f + y * (0.0796925873f + y * (-0.0046816204f + y * (0.0001602172f - y * 0.0000034182f)))));
            }
            return Math.Abs(g) < 1e-30f ? 0 : g;
        }
    }
}
