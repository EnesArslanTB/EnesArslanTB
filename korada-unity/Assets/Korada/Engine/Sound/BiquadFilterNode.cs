// The filters of the Web Audio API (the formulas of the Audio EQ Cookbook; Q in decibels for lowpass and highpass).
using System;

namespace Korada.Sound
{
    public sealed class BiquadFilterNode : AudioNode
    {
        const int DoType = 20; static readonly string[] Names = { "lowpass", "highpass", "bandpass", "lowshelf", "highshelf", "peaking", "notch", "allpass" };
        public readonly AudioParam frequency, detune, Q, gain;
        internal BiquadFilterNode(AudioContext c) : base(c) { frequency = new AudioParam(c, 350, 0, c.sampleRate / 2, true); detune = new AudioParam(c, 0, -153600, 153600, true); Q = new AudioParam(c, 1, float.MinValue, float.MaxValue, true); gain = new AudioParam(c, 0, float.MinValue, 1541, true); }

        int kind;
        public string type { get => Names[kind]; set { int i = Array.IndexOf(Names, value); if (i < 0) return; kind = i; context.Send(this, DoType, null, i); } }

        // ---- audio thread
        internal struct Form { public double b0, b1, b2, a1, a2; } // y = b0 x + b1 x1 + b2 x2 - a1 y1 - a2 y2
        struct Past { public double x1, x2, y1, y2; public double Size => Math.Abs(x1) + Math.Abs(x2) + Math.Abs(y1) + Math.Abs(y2); } // the last samples of one channel
        Form now; int mode, nowMode = -1; float nowF, nowD, nowQ, nowG; // the numbers in use and what they were made for
        Past left, right; bool rings, two; // rings: the past is not silent; two: the channels differ

        internal override void Do(ref AudioCommand c) { if (c.what == DoType) mode = (int)c.x; else base.Do(ref c); }

        internal override void Make()
        {
            int n = Gather(out var a, out var b);
            if (n == 0) { if (!rings) { if (ins == null) Tire(); return; } a = context.Take(); Array.Clear(a, 0, N); n = 1; }
            if (n == 2 && !two) { two = true; right = left; } else if (n == 1 && two) { b = context.Take(); Array.Copy(a, b, N); n = 2; }
            var w = context.work; bool mf = frequency.Fill(w[0]), mq = Q.Fill(w[1]), md = detune.Fill(w[2]), mg = gain.Fill(w[3]);
            if (!mf && !mq && !md && !mg) { Set(frequency.level, detune.level, Q.level, gain.level); Steady(a, ref left); if (n == 2) Steady(b, ref right); }
            else
            {
                var form = context.form; int step = Plan(mf ? w[0] : null, md ? w[2] : null, mq ? w[1] : null, mg ? w[3] : null, form); nowMode = -1;
                Moving(a, form, step, ref left); if (n == 2) Moving(b, form, step, ref right);
            }
            double size = left.Size + (two ? right.Size : 0); if (!(size < 1e15)) { Array.Clear(a, 0, N); if (n == 2) Array.Clear(b, 0, N); size = 0; } // a broken number came in; do not keep it going round
            rings = size > 1e-9; if (!rings) { left = right = default; two = false; }
            l = a; r = b; ch = n;
        }

        void Set(float f, float d, float q, float g) { if (nowMode == mode && f == nowF && d == nowD && q == nowQ && g == nowG) return; Work(f, d, q, g, out now); nowMode = mode; nowF = f; nowD = d; nowQ = q; nowG = g; }

        void Steady(float[] a, ref Past m) // four samples at a time: that saves much of the moving to and fro of numbers
        {
            double b0 = now.b0, b1 = now.b1, b2 = now.b2, a1 = now.a1, a2 = now.a2, x1 = m.x1, x2 = m.x2, y1 = m.y1, y2 = m.y2;
            for (int i = 0; i < a.Length; i += 4)
            {
                double p = a[i], q = a[i + 1], r = a[i + 2], s = a[i + 3], u = b0 * p + b1 * x1 + b2 * x2 - a2 * y2 - a1 * y1, v = b0 * q + b1 * p + b2 * x1 - a2 * y1 - a1 * u;
                a[i] = (float)u; a[i + 1] = (float)v; y2 = b0 * r + b1 * q + b2 * p - a2 * u - a1 * v; y1 = b0 * s + b1 * r + b2 * q - a2 * v - a1 * y2; a[i + 2] = (float)y2; a[i + 3] = (float)y1; x2 = r; x1 = s;
            }
            m.x1 = x1; m.x2 = x2; m.y1 = y1; m.y2 = y2;
        }

        // Parameters on the move. The exact filter is worked out at every 128th, 32nd or 8th sample, whatever is close enough, with a line between them, or for every sample where something jumps
        int Plan(float[] f, float[] d, float[] q, float[] g, Form[] form)
        {
            float F = frequency.level, D = detune.level, K = Q.level, G = gain.level; int s = 128; if (f != null) s = Smooth(f, s, 0.005f, 0); if (d != null) s = Smooth(d, s, 0, 8); if (q != null) s = Smooth(q, s, 0, 0.05f); if (g != null) s = Smooth(g, s, 0, 0.05f);
            for (int k = 0, i = 0; i < N || s > 1 && i == N; k++, i += s) { int j = Math.Min(i, N - 1); Work(f != null ? f[j] : F, d != null ? d[j] : D, q != null ? q[j] : K, g != null ? g[j] : G, out form[k]); } return s;
        }
        static void Moving(float[] a, Form[] form, int s, ref Past m)
        {
            double x1 = m.x1, x2 = m.x2, y1 = m.y1, y2 = m.y2;
            for (int k = 0, i = 0; i < N; k++)
            {
                Form p = form[k]; double b0 = p.b0, b1 = p.b1, b2 = p.b2, a1 = p.a1, a2 = p.a2; if (s == 1) { double x = a[i], y = b0 * x + b1 * x1 + b2 * x2 - a2 * y2 - a1 * y1; a[i++] = (float)y; x2 = x1; x1 = x; y2 = y1; y1 = y; continue; }
                Form e = form[k + 1]; double t = 1.0 / (Math.Min(i + s, N - 1) - i), c0 = (e.b0 - b0) * t, c1 = (e.b1 - b1) * t, c2 = (e.b2 - b2) * t, d1 = (e.a1 - a1) * t, d2 = (e.a2 - a2) * t;
                for (int end = i + s; i < end; i += 2)
                {
                    double x = a[i], z = a[i + 1], y = b0 * x + b1 * x1 + b2 * x2 - a2 * y2 - a1 * y1; y2 = y; a[i] = (float)y; b0 += c0; b1 += c1; b2 += c2; a1 += d1; a2 += d2;
                    y = b0 * z + b1 * x + b2 * x1 - a2 * y1 - a1 * y2; a[i + 1] = (float)y; y1 = y; x2 = x; x1 = z; b0 += c0; b1 += c1; b2 += c2; a1 += d1; a2 += d2;
                }
            }
            m.x1 = x1; m.x2 = x2; m.y1 = y1; m.y2 = y2;
        }

        float powQ = float.NaN; double pow; // 10^(Q / 20) of the last Q
        void Work(float f, float d, float q, float g, out Form o)
        {
            double c = f / (0.5 * context.sampleRate); if (d != 0) c *= Math.Pow(2, d / 1200); double lim = c < 0 ? 0 : c > 1 ? 1 : c, w = Math.PI * lim, sin = Math.Sin(w), cos = Math.Cos(w), b0 = 1, b1 = 0, b2 = 0, a0 = 1, a1 = 0, a2 = 0;
            bool inside = lim > 0 && lim < 1;
            if (mode < 2)
            {
                if (q != powQ) { powQ = q; pow = Math.Pow(10, q / 20.0); }
                if (inside) { double al = sin / (2 * pow), s = mode == 0 ? 1 - cos : 1 + cos; b0 = b2 = s / 2; b1 = mode == 0 ? s : -s; a0 = 1 + al; a1 = -2 * cos; a2 = 1 - al; } else b0 = lim == 1 == (mode == 0) ? 1 : 0;
            }
            else if (mode == 3 || mode == 4)
            {
                double A = Math.Pow(10, g / 40.0), al = 0.5 * sin * Math.Sqrt(2), k = 2 * Math.Sqrt(A) * al, s = mode == 3 ? 1 : -1, p = A + 1, m = (A - 1) * s;
                if (inside) { b0 = A * (p - m * cos + k); b1 = 2 * A * s * (A - 1 - p * cos * s); b2 = A * (p - m * cos - k); a0 = p + m * cos + k; a1 = -2 * s * (A - 1 + p * cos * s); a2 = p + m * cos - k; } else b0 = lim == 1 == (mode == 3) ? A * A : 1;
            }
            else
            {
                double Z = Math.Max(0, (double)q), al = Z > 0 ? sin / (2 * Z) : 0, A = mode == 5 ? Math.Pow(10, g / 40.0) : 1;
                if (inside && Z > 0)
                {
                    a0 = 1 + al / A; a1 = -2 * cos; a2 = 1 - al / A;
                    if (mode == 2) { b0 = al; b1 = 0; b2 = -al; } else if (mode == 5) { b0 = 1 + al * A; b1 = a1; b2 = 1 - al * A; } else if (mode == 6) { b0 = b2 = 1; b1 = a1; } else { b0 = 1 - al; b1 = a1; b2 = 1 + al; }
                }
                else if (inside) b0 = mode == 5 ? A * A : mode == 6 ? 0 : mode == 7 ? -1 : 1; else b0 = mode == 2 ? 0 : 1;
            }
            double v = 1 / a0; o.b0 = b0 * v; o.b1 = b1 * v; o.b2 = b2 * v; o.a1 = a1 * v; o.a2 = a2 * v;
        }
    }
}
