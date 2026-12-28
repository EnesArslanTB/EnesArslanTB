// The nodes of the mixer. A node is built and connected by the game thread; everything below "audio thread" is only touched while a block is made.
// A block is pulled from the destination backwards. A node without a playing sound behind it takes itself out of the lists of its readers and comes back when something is
// connected or started, so that finished sounds cost nothing and are free for the garbage collector even if the game never disconnects them.
using System;

namespace Korada.Sound
{
    public abstract class AudioPart // whatever takes commands
    {
        public readonly AudioContext context;
        internal AudioPart(AudioContext c) { context = c; }
        internal abstract void Do(ref AudioCommand c);
    }
    internal struct AudioCommand { public AudioPart who; public int what; public object with; public double x, y, z; }

    internal sealed class AudioLink // one connection
    {
        public readonly AudioNode from, to; public AudioLink next, before, after; public bool on; // the next connection of the same source; neighbours in the list of the reader, while the source has something to say
        public AudioLink(AudioNode from, AudioNode to) { this.from = from; this.to = to; }
    }

    public abstract class AudioNode : AudioPart
    {
        internal const int N = AudioContext.Block; const int DoConnect = 1, DoDisconnect = 2;
        internal AudioNode(AudioContext c) : base(c) { }

        public T connect<T>(T to) where T : AudioNode { if (to != null && to.context == context) context.Send(this, DoConnect, new AudioLink(this, to)); return to; }
        public void disconnect() => context.Send(this, DoDisconnect, null);
        public void disconnect(AudioNode to) => context.Send(this, DoDisconnect, to);

        // ---- audio thread
        internal AudioLink ins, outs; internal bool live; internal AudioNode sleeper; internal bool tired; // open connections to this node, all from it; whether it is in the lists of its readers; list of nodes that want to leave
        internal float[] l, r; internal int ch, width = 1; internal long made = -1; int fan, users; // what it put out in the last block: samples, channels with sound (0: silence), channels it stands for; readers left; open connections from it

        internal override void Do(ref AudioCommand c)
        {
            if (c.what == DoConnect)
            {
                var k = (AudioLink)c.with; for (var o = outs; o != null; o = o.next) if (o.to == k.to) return; // connecting twice changes nothing
                k.next = outs; outs = k; if (live) Open(k);
            }
            else if (c.what == DoDisconnect)
            {
                AudioLink p = null; for (var k = outs; k != null; k = k.next) if (c.with == null || c.with == k.to) { Close(k); if (p == null) outs = k.next; else p.next = k.next; } else p = k;
            }
        }

        void Open(AudioLink k)
        {
            if (k.on) return; k.on = true; fan++; var t = k.to; k.after = t.ins; if (t.ins != null) t.ins.before = k; t.ins = k; t.Wake();
        }
        void Close(AudioLink k)
        {
            if (!k.on) return; k.on = false; fan--; if (k.after != null) k.after.before = k.before; if (k.before != null) k.before.after = k.after; else k.to.ins = k.after; k.before = k.after = null;
        }
        internal void Wake() { if (live) return; live = true; for (var k = outs; k != null; k = k.next) Open(k); }
        internal void Tire() { if (tired) return; tired = true; sleeper = context.sleepers; context.sleepers = this; } // called while a block is made: nothing comes in and nothing is left to ring
        internal virtual void Sleep() { tired = false; if (ins != null || !live) return; live = false; for (var k = outs; k != null; k = k.next) Close(k); if (l != null) Drop(); }

        internal void Pull() { if (made == context.frame) return; made = context.frame; users = fan; if (l != null) Drop(); ch = 0; try { Make(); } catch (Exception e) { context.Wrong(e); Fail(); } }
        internal virtual void Fail() { l = r = null; ch = 0; } // something unforeseen happened in Make: this node is silent for a block, the others are not
        internal abstract void Make(); // fills l, r, ch and width
        internal void Done() { if (--users <= 0 && l != null) Drop(); }
        internal void Drop() { context.Give(l); if (r != null) context.Give(r); l = r = null; }

        // adds up everything that is connected. Returns the number of channels with sound (0: silence); the samples belong to the caller
        internal int Gather(out float[] a, out float[] b)
        {
            a = b = null; int n = 0, w = 1;
            for (var k = ins; k != null; k = k.after)
            {
                var s = k.from; s.Pull(); if (s.width > w) w = s.width;
                if (s.ch > 0)
                {
                    if (n == 0)
                    {
                        n = s.ch; if (s.users == 1) { a = s.l; b = s.r; s.l = s.r = null; }
                        else { a = context.Take(); Array.Copy(s.l, a, N); if (n == 2) { b = context.Take(); Array.Copy(s.r, b, N); } }
                    }
                    else
                    {
                        if (n == 1 && s.ch == 2) { b = context.Take(); Array.Copy(a, b, N); n = 2; }
                        Add(a, s.l); if (n == 2) Add(b, s.ch == 2 ? s.r : s.l);
                    }
                }
                s.Done();
            }
            width = w; return n;
        }
        // four samples in one turn of a loop: the compiler inside Unity spends most of its time on what happens between two turns
        static void Add(float[] a, float[] x) { for (int i = 0; i < a.Length; i += 4) { a[i] += x[i]; a[i + 1] += x[i + 1]; a[i + 2] += x[i + 2]; a[i + 3] += x[i + 3]; } }
        internal static void Scale(float[] a, float g) { for (int i = 0; i < a.Length; i += 4) { a[i] *= g; a[i + 1] *= g; a[i + 2] *= g; a[i + 3] *= g; } }
        internal static void Scale(float[] a, float[] v) { for (int i = 0; i < a.Length; i += 4) { a[i] *= v[i]; a[i + 1] *= v[i + 1]; a[i + 2] *= v[i + 2]; a[i + 3] *= v[i + 3]; } }

        // Numbers made from moving values are worked out only now and then, with a line between them. How far apart may that be: 128, 32 or 8 samples, or 1 where something jumps; at most `s`.
        // Over 128 or 32 samples the values may change by no more than `part` of themselves plus `whole`, and must follow the line
        internal static int Smooth(float[] v, int s, float part, float whole)
        {
            for (; s > 8; s >>= 2)
            {
                bool ok = true; for (int i = 0; i < N && ok; i += s) { int j = Math.Min(i + s, N - 1); double d = (double)v[j] - v[i], most = part * Math.Abs(v[i]) + whole; ok = Math.Abs(d) <= most; for (int k = i + 8; k < j && ok; k += 8) ok = Math.Abs(v[i] + d * (k - i) / (j - i) - v[k]) <= 0.002 * most; }
                if (ok) return s;
            }
            for (int i = 0; i < N && s > 1; i += 8) { int j = Math.Min(i + 8, N - 1); double d = (double)v[j] - v[i]; if (Math.Abs(v[i] + d * 4 / (j - i) - v[i + 4]) > 0.02 * Math.Abs(d) + 1e-9 * Math.Abs(v[i])) return 1; } return s;
        }
    }

    public sealed class AudioDestinationNode : AudioNode
    {
        internal AudioDestinationNode(AudioContext c) : base(c) { live = true; }
        public double maxChannelCount => 2;
        internal override void Make() { ch = Gather(out l, out r); }
        internal override void Sleep() { tired = false; }
    }

    public sealed class GainNode : AudioNode
    {
        public readonly AudioParam gain;
        internal GainNode(AudioContext c) : base(c) { gain = new AudioParam(c, 1, float.MinValue, float.MaxValue, true); }

        internal override void Make()
        {
            int n = Gather(out var a, out var b); if (n == 0) { if (ins == null) Tire(); return; } var v = context.work[0];
            if (gain.Fill(v)) { Scale(a, v); if (n == 2) Scale(b, v); }
            else { float g = gain.level; if (Math.Abs(g) < 1e-15f) { context.Give(a); if (n == 2) context.Give(b); return; } if (g != 1) { Scale(a, g); if (n == 2) Scale(b, g); } }
            l = a; r = b; ch = n;
        }
    }

    public sealed class StereoPannerNode : AudioNode
    {
        public readonly AudioParam pan; float at = float.NaN, gl, gr; int law;
        internal StereoPannerNode(AudioContext c) : base(c) { pan = new AudioParam(c, 0, -1, 1, true); }

        internal override void Make()
        {
            int n = Gather(out var a, out var b), w = width; width = 2; if (n == 0) { if (ins == null) Tire(); return; } var v = context.work[0];
            if (n == 1) { b = context.Take(); if (w == 2) Array.Copy(a, b, N); } // a silent stereo sound beside this one still makes the input stereo
            if (!pan.Fill(v))
            {
                float p = pan.level; if (p != at || w != law) { at = p; law = w; Turn(p, w, out double x, out double y); gl = (float)x; gr = (float)y; }
                if (w == 1) { float x = gl, y = gr; for (int i = 0; i < a.Length; i += 4) { float s = a[i], t = a[i + 1], q = a[i + 2], k = a[i + 3]; a[i] = s * x; a[i + 1] = t * x; a[i + 2] = q * x; a[i + 3] = k * x; b[i] = s * y; b[i + 1] = t * y; b[i + 2] = q * y; b[i + 3] = k * y; } }
                else if (p <= 0) for (int i = 0; i < a.Length; i++) { float y = b[i]; a[i] += y * gl; b[i] = y * gr; }
                else for (int i = 0; i < a.Length; i++) { float x = a[i]; a[i] = x * gl; b[i] += x * gr; }
            }
            else
            {
                at = float.NaN; int s = Smooth(v, 128, 0, 0.01f); if (w == 2 && s > 1 && v[0] <= 0 != v[N - 1] <= 0) s = 1; Turn(v[0], w, out double x, out double y); float[] g = context.work[1], h = context.work[2]; // the two gains for every sample
                for (int i = 0; i < N; i += s)
                {
                    if (s == 1) { Turn(v[i], w, out x, out y); g[i] = (float)x; h[i] = (float)y; continue; }
                    int j = Math.Min(i + s, N - 1); Turn(v[j], w, out double x1, out double y1); Line(g, i, s, x, (x1 - x) / (j - i)); Line(h, i, s, y, (y1 - y) / (j - i)); x = x1; y = y1;
                }
                if (w == 1) { Array.Copy(a, b, N); Scale(a, g); Scale(b, h); } else for (int i = 0; i < N; i++) { float p = a[i], q = b[i]; if (v[i] <= 0) { a[i] = p + q * g[i]; b[i] = q * h[i]; } else { a[i] = p * g[i]; b[i] = q + p * h[i]; } }
            }
            l = a; r = b; ch = 2;
        }
        static void Line(float[] g, int i, int n, double x, double d) { float d4 = (float)(4 * d), p = (float)x, q = (float)(x + d), r = (float)(x + 2 * d), s = (float)(x + 3 * d); for (int e = i + n; i < e; i += 4) { g[i] = p; g[i + 1] = q; g[i + 2] = r; g[i + 3] = s; p += d4; q += d4; r += d4; s += d4; } }
        // equal power; with a stereo input the side that is panned away moves into the other one
        static void Turn(float p, int w, out double x, out double y) { double t = Math.PI / 2 * (w == 1 ? p * 0.5 + 0.5 : p <= 0 ? p + 1.0 : p); x = Math.Cos(t); y = Math.Sin(t); }
    }

    public sealed class AudioBufferSourceNode : AudioNode
    {
        const int DoStart = 10, DoStop = 11, DoBuffer = 12, DoLoop = 13;
        public readonly AudioParam playbackRate, detune;
        public Action onended; // called by AudioContext.Pump
        internal AudioBufferSourceNode(AudioContext c) : base(c) { playbackRate = new AudioParam(c, 1, float.MinValue, float.MaxValue, false); detune = new AudioParam(c, 0, -153600, 153600, false); }

        AudioBuffer sound; bool round; double from, to;
        public AudioBuffer buffer { get => sound; set { sound = value; context.Send(this, DoBuffer, value?.Clean()); } }
        public bool loop { get => round; set { round = value; context.Send(this, DoLoop, null, round ? 1 : 0, from, to); } }
        public double loopStart { get => from; set { from = value; context.Send(this, DoLoop, null, round ? 1 : 0, from, to); } }
        public double loopEnd { get => to; set { to = value; context.Send(this, DoLoop, null, round ? 1 : 0, from, to); } }
        // when: time of the context, at once if it has passed; offset and duration in seconds of the sound
        public void start(double when = 0, double offset = double.NaN, double duration = double.NaN) { if (when >= 0) context.Send(this, DoStart, null, Math.Max(when, context.currentTime), offset, duration); }
        public void stop(double when = 0) { if (when >= 0) context.Send(this, DoStop, null, when); }

        // ---- audio thread
        internal AudioBufferSourceNode before, after, ended; // neighbours among the playing sources; next in the list of those that have ended
        AudioBuffer buf; int state; bool looping; double loopA, loopB, first, last, pos, left, played, slowest = 1; // state: 0 new, 1 started, 2 running, 3 over
        double startTime, endTime = double.PositiveInfinity, offset = double.NaN;

        internal override void Do(ref AudioCommand c)
        {
            switch (c.what)
            {
                case DoBuffer: buf = (AudioBuffer)c.with; width = buf != null && buf.data.Length > 1 ? 2 : 1; pos = 0; played = 0; Place(); Loop(); break;
                case DoLoop: looping = c.x != 0; loopA = c.y; loopB = c.z; Loop(); break;
                case DoStart: if (state != 0) break; state = 1; startTime = c.x; offset = c.y; left = c.z >= 0 ? c.z : double.PositiveInfinity; Place(); context.Join(this); Wake(); break;
                case DoStop: if (state != 0) endTime = c.x; break;
                default: base.Do(ref c); break;
            }
        }
        void Place() // where in the sound to begin
        {
            if (buf == null || !(offset >= 0)) return; double o = Math.Min(offset, buf.duration) * buf.sampleRate;
            pos = playbackRate.Peek == 1 && detune.Peek == 0 ? Math.Round(Math.Round(o * 1024, MidpointRounding.AwayFromZero) / 1024, MidpointRounding.AwayFromZero) : o; // at its own speed a sound is copied, not interpolated
        }
        void Loop()
        {
            if (buf == null) return; first = 0; last = buf.size; if (!looping) return;
            double d = buf.duration, a = Math.Min(Math.Max(loopA, 0), d), b = loopB == 0 ? d : Math.Min(Math.Max(loopB, 0), d);
            if (a < b) { if (a > 0) first = Snap(a * buf.sampleRate); if (b < d) last = Snap(b * buf.sampleRate); } if (first >= last) { first = 0; last = buf.size; }
        }
        static double Snap(double f) { double r = Math.Round(f, MidpointRounding.AwayFromZero); return Math.Abs(f - r) <= Math.Max(r, 1) * 2.220446049250313e-15 ? r : f; } // times like 0.12 s mean whole samples
        internal static double Frame(double t, double rate) => t < 1e12 ? Math.Ceiling(Math.Round(t * rate * 1024, MidpointRounding.AwayFromZero) / 1024) : 9e18; // first frame not before t

        internal override void Sleep() { tired = false; if (state == 3) base.Sleep(); }
        void Finish() { if (state == 3) return; state = 3; context.Leave(this); Tire(); }
        internal override void Fail() { base.Fail(); if (state != 0) Finish(); }

        internal void Unheard() // nobody pulled this source: it still ends when its time has come
        {
            if (made == context.frame) return; double t = context.frame / context.sampleRate;
            if (t > endTime || buf == null || (!looping || left < 1e300) && t > startTime + Math.Min(left, buf.duration) / Math.Max(slowest, 1e-9) + 2.0 * N / context.sampleRate) Finish();
        }

        internal override void Make()
        {
            if (state == 0 || state == 3) return; if (buf == null) { Finish(); return; }
            double sr = context.sampleRate; long f0 = context.frame, a = (long)Frame(startTime, sr), b = (long)Frame(endTime, sr); if (b <= f0) { Finish(); return; } if (a >= f0 + N) return;
            double shift = 0; if (state == 1) { state = 2; shift = startTime * sr - a; } // the true start lies this far before its first frame
            int i = a > f0 ? (int)(a - f0) : 0, e = b < f0 + N ? (int)(b - f0) : N; bool end = b <= f0 + N; if (e <= i) { if (end) Finish(); return; }
            double rate = buf.sampleRate / sr * playbackRate.Once(), cents = detune.Once(); if (cents != 0) rate *= Math.Pow(2, cents / 1200); rate = rate > 0 ? Math.Min(rate, 1024) : 0; if (rate < slowest) slowest = rate; // backwards is not supported
            if (rate > last - first) { if (end) Finish(); return; }
            if (looping && pos >= last) pos = Math.Min(first, buf.size - 1); if (shift < 0) { pos += -shift * rate; played += -shift * rate; }
            if (left < 1e300) { double rest = left * buf.sampleRate - played; if (rest <= 0) { Finish(); return; } if (rate > 0 && Math.Ceiling(rest / rate) < e - i) { e = i + (int)Math.Ceiling(rest / rate); end = true; } }
            if (!looping && pos >= buf.size) { Finish(); return; }
            var x = context.Take(); var y = width == 2 ? context.Take() : null; int k = Play(x, y, i, e, rate); played += (k - i) * rate;
            Array.Clear(x, 0, i); Array.Clear(x, k, N - k); if (y != null) { Array.Clear(y, 0, i); Array.Clear(y, k, N - k); }
            l = x; r = y; ch = width; if (end || k < e || !looping && pos >= last) Finish();
        }

        // writes samples i to e, fewer if the sound is over before
        int Play(float[] x, float[] y, int i, int e, double rate)
        {
            var s = buf.data[0]; var z = y != null ? buf.data[1] : null; int size = buf.size; double span = last - first; bool whole = rate == 1 && pos == Math.Floor(pos) && last == Math.Floor(last) && span == Math.Floor(span);
            while (i < e)
            {
                if (whole)
                {
                    int p = (int)pos, n = Math.Min(e - i, (int)last - p); if (n > 0) { Array.Copy(s, p, x, i, n); if (y != null) Array.Copy(z, p, y, i, n); i += n; pos += n; }
                }
                else
                {
                    // as long as both neighbours lie before the end there is nothing to look out for
                    double p = pos, room = last - 1 - p; int n = e - i; if (rate * n >= room) n = room > 0 ? (int)(room / rate) : 0; if (n > 1) n--; else n = 0; int stop = i + n;
                    if (y == null)
                    {
                        for (; i + 3 < stop; i += 4)
                        {
                            int k = (int)p; float f = (float)(p - k), a = s[k]; x[i] = a + (s[k + 1] - a) * f; double t = p + rate; k = (int)t; f = (float)(t - k); a = s[k]; x[i + 1] = a + (s[k + 1] - a) * f; t += rate;
                            k = (int)t; f = (float)(t - k); a = s[k]; x[i + 2] = a + (s[k + 1] - a) * f; t += rate; k = (int)t; f = (float)(t - k); a = s[k]; x[i + 3] = a + (s[k + 1] - a) * f; p = t + rate;
                        }
                        for (; i < stop; i++) { int k = (int)p; float f = (float)(p - k), a = s[k]; x[i] = a + (s[k + 1] - a) * f; p += rate; }
                    }
                    else for (; i < stop; i++) { int k = (int)p; float f = (float)(p - k), a = s[k], b = z[k]; x[i] = a + (s[k + 1] - a) * f; y[i] = b + (z[k + 1] - b) * f; p += rate; }
                    if (i < e)
                    {
                        int k = (int)p, m = k + 1; double f = p - k; if (looping && k < last && m >= last) m = (int)Math.Max(0, p + 1 - span); else if (m >= size) m = k; k = Math.Min(k, size - 1); m = Math.Min(m, size - 1);
                        x[i] = Mix(s, k, m, f); if (y != null) y[i] = Mix(z, k, m, f); i++; p += rate;
                    }
                    pos = p;
                }
                if (pos >= last) { if (!looping) { pos = Math.Min(pos, size); return i; } pos = last - span + (pos - last) % span; }
            }
            return i;
        }
        static float Mix(float[] s, int k, int m, double f) => k == m && k >= 1 ? (float)(s[k] + ((double)s[k] - s[k - 1]) * f) : (float)((1 - f) * s[k] + f * s[m]); // past the last sample the line goes on
    }
}
