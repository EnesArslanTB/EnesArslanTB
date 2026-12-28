// Reverb: the input convolved with a room, that is a sound of some seconds, without any delay. A room of 2.4 s has more than 100000 samples, far too many to go through one by one;
// so it is cut into pieces, short ones at its beginning and long ones behind, and the pieces are applied by Fourier transforms:
//   the first 2048 samples in 16 pieces of 128, at once;  up to 16384 in pieces of 1024;  the rest in pieces of 8192.
// The work for the long pieces is spread evenly over the time they last. That a piece of length M may only begin 2 M samples into the room leaves just enough time for this.
using System;

namespace Korada.Sound
{
    public sealed class ConvolverNode : AudioNode
    {
        const int DoBuffer = 30;
        internal ConvolverNode(AudioContext c) : base(c) { width = 2; }

        AudioBuffer sound;
        public bool normalize = true; // must be set before the buffer, as in the browser
        public AudioBuffer buffer { get => sound; set { sound = value; context.Send(this, DoBuffer, value == null ? null : new ReverbRoom(ReverbImpulse.Of(value.Clean(), normalize), context.rooms++)); } } // one or two channels

        // ---- audio thread
        ReverbRoom room; long quiet; // samples since there was sound

        internal override void Do(ref AudioCommand c) { if (c.what == DoBuffer) { room = (ReverbRoom)c.with; quiet = 0; } else base.Do(ref c); }
        internal override void Make()
        {
            int n = Gather(out var a, out var b), w = width; if (room == null) { if (n > 0) context.Give(a); if (n == 2) context.Give(b); if (ins == null) Tire(); return; }
            width = room.stereo ? 2 : w;
            if (n > 0) quiet = 0; else if ((quiet += N) >= room.length + N) { room.Clear(); if (ins == null) Tire(); return; }
            float[] x = context.Take(), y = null; bool two = room.stereo || room.wide || n == 2; if (two) y = context.Take(); room.Step(a, b, x, y); if (n > 0) context.Give(a); if (n == 2) context.Give(b); l = x; r = y; ch = two ? 2 : 1;
        }
    }

    internal sealed class ReverbImpulse // the spectra of the pieces of a room
    {
        internal static readonly int[] Size = { 128, 1024, 8192 }, From = { 0, 2048, 16384, int.MaxValue };
        internal readonly int length; internal readonly float[][][][] part = new float[3][][][]; readonly double power; readonly bool normal; // part: kind of piece, channel, piece; null for silence

        internal static ReverbImpulse Of(AudioBuffer b, bool normalize)
        {
            double p = 0; foreach (var d in b.data) for (int i = 0; i < d.Length; i++) p += (double)d[i] * d[i]; // two reverbs share one room, unless its samples were changed in between
            var h = b.impulse; return h != null && h.power == p && h.normal == normalize ? h : b.impulse = new ReverbImpulse(b, p, normalize);
        }
        ReverbImpulse(AudioBuffer b, double p, bool normalize)
        {
            power = p; normal = normalize; length = b.size; int channels = Math.Min(2, b.data.Length); double scale = 1;
            if (normalize) scale = 1 / Math.Max(Math.Sqrt(p / b.data.Length / b.size), 0.000125) * Math.Pow(10, -58 * 0.05) * 44100 / b.sampleRate; // Chromium's idea of a loudness like that of the dry sound
            for (int k = 0; k < 3; k++)
            {
                int m = Size[k], n = (Math.Max(0, Math.Min(length, From[k + 1]) - From[k]) + m - 1) / m; var f = Fourier.Of(m); part[k] = new float[channels][][];
                for (int c = 0; c < channels; c++)
                {
                    var d = b.data[c]; var list = part[k][c] = new float[n][];
                    for (int i = 0; i < n; i++)
                    {
                        int at = From[k] + i * m, e = Math.Min(m, length - at); bool any = false; for (int j = 0; j < e && !any; j++) any = d[at + j] != 0; if (!any) continue;
                        var x = new float[m]; for (int j = 0; j < e; j++) x[j] = (float)(d[at + j] * scale / m); var z = list[i] = new float[2 * m]; f.Turn(x, z, 0, m); f.Forward(z); // the 1/m is what the way back leaves over
                    }
                }
            }
        }
    }

    internal sealed class ReverbRoom // what is still ringing
    {
        readonly ReverbBand[] band = new ReverbBand[3]; internal readonly bool stereo; internal readonly int length; internal bool wide; // wide: a stereo sound came in, so that the channels differ
        int step;

        internal ReverbRoom(ReverbImpulse h, int number)
        {
            length = h.length; stereo = h.part[0].Length == 2; for (int k = 0; k < 3; k++) if (h.part[k][0].Length > 0) band[k] = new ReverbBand(h.part[k], ReverbImpulse.Size[k]);
            step = (number & 1) * 37; // two reverbs do their heavy work at different times
        }
        internal void Clear() { wide = false; foreach (var b in band) b?.Clear(); }
        internal void Step(float[] a, float[] b, float[] x, float[] y) // one block: a, b in (null: silence, one or two channels), x, y out
        {
            Array.Clear(x, 0, x.Length); if (y != null) Array.Clear(y, 0, y.Length); if (a != null) AudioBuffer.Clean(a); if (b != null) AudioBuffer.Clean(b); if (b != null && !wide) { wide = true; if (!stereo) foreach (var k in band) k?.Widen(); }
            foreach (var k in band) k?.Step(step, a, b, x, y); step++;
        }
    }

    internal sealed class ReverbBand // the pieces of one length
    {
        const int N = AudioContext.Block; readonly int m, blocks, count, slots; readonly Fourier f; readonly float[][][] h; // length of a piece, the same in blocks; number of pieces; spectra kept
        readonly float[][] past, side; readonly byte[] has; int now; // the input, cut into blocks of m, as spectra (left or both, right); 0: silent, 1: both channels the same, 2: they differ; the slot that is being filled
        readonly float[][] sum, over, next, heard; // for each channel: the spectrum of the outcome, its half that belongs to the block after, the finished block, the block that is being heard
        readonly bool[] ring = new bool[2], tail = new bool[2], ready = new bool[2], play = new bool[2]; bool wide; readonly int units; int done; // whether there is anything in these; whether the channels differ; the steps of the work for one block, and how many have been done

        internal ReverbBand(float[][][] h, int m)
        {
            this.h = h; this.m = m; blocks = m / N; count = h[0].Length; slots = blocks == 1 ? count : count + 1; f = Fourier.Of(m); wide = h.Length == 2;
            past = New(slots, 2 * m); side = New(slots, 2 * m); has = new byte[slots]; sum = New(2, 2 * m); over = New(2, m); next = New(2, m); heard = New(2, m); units = 2 * (2 + (count + 1) / 2);
        }
        static float[][] New(int n, int size) { var a = new float[n][]; for (int i = 0; i < n; i++) a[i] = new float[size]; return a; }

        internal void Clear() { Array.Clear(has, 0, slots); for (int c = 0; c < 2; c++) ring[c] = tail[c] = ready[c] = play[c] = false; wide = h.Length == 2; }
        internal void Widen() // from now on the right channel goes its own way
        {
            Work(units); wide = true; tail[1] = tail[0]; ready[1] = ready[0]; play[1] = play[0]; Array.Copy(over[0], over[1], m); Array.Copy(next[0], next[1], m); Array.Copy(heard[0], heard[1], m);
        }

        internal void Step(int step, float[] a, float[] b, float[] x, float[] y)
        {
            int q = step % blocks; if (blocks == 1) { now = now + 1 == slots ? 0 : now + 1; has[now] = 0; }
            else if (q == 0) { Work(units); Swap(); now = now + 1 == slots ? 0 : now + 1; has[now] = 0; done = 0; }
            Collect(q * N, a, b); if (blocks == 1) { done = 0; Work(units); Swap(); } else Work(units * (q + 1) / blocks);
            if (play[0]) Add(heard[0], q * N, x); if (y != null) { int c = wide ? 1 : 0; if (play[c]) Add(heard[c], q * N, y); }
        }
        void Swap() { for (int c = 0; c < 2; c++) { var t = heard[c]; heard[c] = next[c]; next[c] = t; play[c] = ready[c]; } }
        static void Add(float[] s, int at, float[] x) { for (int i = 0; i < x.Length; i += 4) { int k = at + i; x[i] += s[k]; x[i + 1] += s[k + 1]; x[i + 2] += s[k + 2]; x[i + 3] += s[k + 3]; } }

        void Collect(int at, float[] a, float[] b)
        {
            float[] p = past[now], s = side[now]; if (a == null) { if (has[now] > 0) Array.Clear(p, 2 * at, 2 * N); if (has[now] == 2) Array.Clear(s, 2 * at, 2 * N); return; }
            if (has[now] == 0) { has[now] = 1; Array.Clear(p, 0, 2 * at); } if (b != null && has[now] == 1) { has[now] = 2; Array.Copy(p, s, 2 * at); }
            f.Turn(a, p, at, N); if (has[now] == 2) f.Turn(b ?? a, s, at, N);
        }

        void Work(int until) // transform the newest block, left and right; multiply, two pieces at a time; transform back
        {
            int pairs = (count + 1) / 2;
            for (; done < until; done++)
            {
                int newest = blocks == 1 ? now : now == 0 ? slots - 1 : now - 1, u = done;
                if (u < 2) { if (has[newest] > u) f.Forward(u == 0 ? past[newest] : side[newest]); continue; }
                u -= 2; int c = u < 2 * pairs ? u / pairs : u - 2 * pairs; if (c == 1 && !wide) continue;
                if (u < 2 * pairs)
                {
                    int i = u % pairs * 2; if (i == 0) ring[c] = false; float[] x0 = Spectrum(newest, i, c, out var h0), x1 = null, h1 = null; if (i + 1 < count) x1 = Spectrum(newest, i + 1, c, out h1); if (x0 == null) { x0 = x1; h0 = h1; x1 = null; } if (x0 == null) continue;
                    if (!ring[c]) { ring[c] = true; Array.Clear(sum[c], 0, 2 * m); } if (x1 == null) Multiply(sum[c], x0, h0); else Multiply(sum[c], x0, h0, x1, h1);
                }
                else Back(c);
            }
        }
        float[] Spectrum(int newest, int i, int c, out float[] room) { room = h[Math.Min(c, h.Length - 1)][i]; int s = newest - i; if (s < 0) s += slots; return room == null || has[s] == 0 ? null : c == 1 && has[s] == 2 ? side[s] : past[s]; }

        void Back(int c)
        {
            float[] z = sum[c], o = over[c], y = next[c]; ready[c] = ring[c] || tail[c]; if (ring[c]) { f.Backward(z); f.Return(z, y, o, tail[c]); tail[c] = true; } else if (tail[c]) { Array.Copy(o, y, m); tail[c] = false; }
        }

        static void Multiply(float[] s, float[] x, float[] h) { for (int i = 0; i < s.Length; i += 2) { float a = x[i], b = x[i + 1], c = h[i], d = h[i + 1]; s[i] += a * c - b * d; s[i + 1] += a * d + b * c; } }
        static void Multiply(float[] s, float[] x, float[] h, float[] u, float[] g)
        {
            for (int i = 0; i < s.Length; i += 4)
            {
                float a = x[i], b = x[i + 1], c = h[i], d = h[i + 1], p = u[i], q = u[i + 1], v = g[i], w = g[i + 1]; s[i] += a * c - b * d + (p * v - q * w); s[i + 1] += a * d + b * c + (p * w + q * v);
                a = x[i + 2]; b = x[i + 3]; c = h[i + 2]; d = h[i + 3]; p = u[i + 2]; q = u[i + 3]; v = g[i + 2]; w = g[i + 3]; s[i + 2] += a * c - b * d + (p * v - q * w); s[i + 3] += a * d + b * c + (p * w + q * v);
            }
        }
    }

    // Transforms for convolution. m real numbers are turned by a quarter circle, spread over the block, before an ordinary complex transform of length m: a product of two such spectra, transformed
    // and turned back, has the first m samples of the convolution in its real part and the m samples after them in its imaginary part. Nothing is wasted on padding, and as spectra are only ever
    // multiplied with each other, they may stay in the scrambled order in which the transform leaves them.
    internal sealed class Fourier
    {
        static readonly Fourier[] known = new Fourier[16]; readonly int m; readonly float[] turn, w; readonly bool odd; // cosines and sines of the quarter circle; those of the transform, stage by stage; whether a stage of two is left over

        internal static Fourier Of(int m) { lock (known) { int k = 0; while (1 << k < m) k++; return known[k] ?? (known[k] = new Fourier(m)); } }
        Fourier(int m)
        {
            this.m = m; turn = new float[2 * m]; for (int i = 0; i < m; i++) { double a = Math.PI * i / (2 * m); turn[2 * i] = (float)Math.Cos(a); turn[2 * i + 1] = (float)Math.Sin(a); }
            int n = 0, s; for (s = m; s > 4; s >>= 2) n += s / 4 * 6; odd = s == 2; w = new float[n]; n = 0;
            for (s = m; s > 4; s >>= 2) for (int j = 0; j < s / 4; j++) for (int k = 1; k <= 3; k++) { double a = -2 * Math.PI * j * k / s; w[n++] = (float)Math.Cos(a); w[n++] = (float)Math.Sin(a); }
        }

        internal void Turn(float[] x, float[] z, int at, int n) { var t = turn; for (int i = 0, k = 2 * at; i < n; i++, k += 2) { float v = x[i]; z[k] = v * t[k]; z[k + 1] = v * t[k + 1]; } } // n numbers of x go to places at, at + 1 ... of z
        internal void Return(float[] z, float[] first, float[] second, bool add) // first: what belongs to this block, together with what was left from the one before; second: what belongs to the next
        {
            var t = turn;
            for (int i = 0, k = 0; i < first.Length && i < second.Length; i++, k += 2) { float a = z[k], b = z[k + 1], c = t[k], s = t[k + 1], o = add ? second[i] : 0; first[i] = a * c + b * s + o; second[i] = b * c - a * s; }
        }

        internal void Forward(float[] z)
        {
            var w = this.w; int t = 0, s = m;
            for (; s > 4; s >>= 2) // blocks of s numbers; q: floats in a quarter of one
            {
                int q = s >> 1; for (int o = 0; o < z.Length; o += 2 * s) for (int a = o, e = o + q, k = t; a < e; a += 2, k += 6)
                {
                    int b = a + q, c = b + q, d = c + q; float ar = z[a], ai = z[a + 1], br = z[b], bi = z[b + 1], cr = z[c], ci = z[c + 1], dr = z[d], di = z[d + 1];
                    float er = ar + cr, ei = ai + ci, fr = ar - cr, fi = ai - ci, gr = br + dr, gi = bi + di, hr = bi - di, hi = dr - br;
                    z[a] = er + gr; z[a + 1] = ei + gi; ar = fr + hr; ai = fi + hi; br = er - gr; bi = ei - gi; cr = fr - hr; ci = fi - hi;
                    float x = w[k], y = w[k + 1]; z[c] = ar * x - ai * y; z[c + 1] = ar * y + ai * x; x = w[k + 2]; y = w[k + 3]; z[b] = br * x - bi * y; z[b + 1] = br * y + bi * x; x = w[k + 4]; y = w[k + 5]; z[d] = cr * x - ci * y; z[d + 1] = cr * y + ci * x;
                }
                t += 3 * q;
            }
            if (odd) for (int a = 0; a + 3 < z.Length; a += 4) { float x = z[a], y = z[a + 1], u = z[a + 2], v = z[a + 3]; z[a] = x + u; z[a + 1] = y + v; z[a + 2] = x - u; z[a + 3] = y - v; }
            else for (int a = 0; a + 7 < z.Length; a += 8)
            {
                float ar = z[a], ai = z[a + 1], br = z[a + 2], bi = z[a + 3], cr = z[a + 4], ci = z[a + 5], dr = z[a + 6], di = z[a + 7], er = ar + cr, ei = ai + ci, fr = ar - cr, fi = ai - ci, gr = br + dr, gi = bi + di, hr = bi - di, hi = dr - br;
                z[a] = er + gr; z[a + 1] = ei + gi; z[a + 2] = er - gr; z[a + 3] = ei - gi; z[a + 4] = fr + hr; z[a + 5] = fi + hi; z[a + 6] = fr - hr; z[a + 7] = fi - hi;
            }
        }

        internal void Backward(float[] z) // the same steps the other way round; the result is m times too large
        {
            var w = this.w; int t = w.Length, s = odd ? 8 : 16;
            if (odd) for (int a = 0; a + 3 < z.Length; a += 4) { float x = z[a], y = z[a + 1], u = z[a + 2], v = z[a + 3]; z[a] = x + u; z[a + 1] = y + v; z[a + 2] = x - u; z[a + 3] = y - v; }
            else for (int a = 0; a + 7 < z.Length; a += 8)
            {
                float ar = z[a], ai = z[a + 1], br = z[a + 2], bi = z[a + 3], cr = z[a + 4], ci = z[a + 5], dr = z[a + 6], di = z[a + 7], er = ar + br, ei = ai + bi, fr = ar - br, fi = ai - bi, gr = cr + dr, gi = ci + di, hr = di - ci, hi = cr - dr;
                z[a] = er + gr; z[a + 1] = ei + gi; z[a + 2] = fr + hr; z[a + 3] = fi + hi; z[a + 4] = er - gr; z[a + 5] = ei - gi; z[a + 6] = fr - hr; z[a + 7] = fi - hi;
            }
            for (; s <= m; s <<= 2)
            {
                int q = s >> 1; t -= 3 * q; for (int o = 0; o < z.Length; o += 2 * s) for (int a = o, e = o + q, k = t; a < e; a += 2, k += 6)
                {
                    int b = a + q, c = b + q, d = c + q; float x = z[c], y = z[c + 1], u = w[k], v = w[k + 1], ar = z[a], ai = z[a + 1], cr = x * u + y * v, ci = y * u - x * v; x = z[b]; y = z[b + 1]; u = w[k + 2]; v = w[k + 3];
                    float br = x * u + y * v, bi = y * u - x * v; x = z[d]; y = z[d + 1]; u = w[k + 4]; v = w[k + 5]; float dr = x * u + y * v, di = y * u - x * v;
                    float er = ar + br, ei = ai + bi, fr = ar - br, fi = ai - bi, gr = cr + dr, gi = ci + di, hr = di - ci, hi = cr - dr;
                    z[a] = er + gr; z[a + 1] = ei + gi; z[b] = fr + hr; z[b + 1] = fi + hi; z[c] = er - gr; z[c + 1] = ei - gi; z[d] = fr - hr; z[d + 1] = fi - hi;
                }
            }
        }
    }
}
