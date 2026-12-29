// A number of a node that can move along a timeline: the rules of the Web Audio API with the arithmetic of Chromium.
// The game thread only makes events and sends them; the timeline itself belongs to the audio thread.
using System;

namespace Korada.Sound
{
    public sealed class AudioParam : AudioPart
    {
        const int Set = 0, Line = 1, Expo = 2, Near = 3; // kinds of events: a value, the end of a straight or exponential ramp, the start of an approach
        internal sealed class Event { public int kind; public float v, step; public double t, tc; public bool young; public Event next; } // young: not looked at yet

        const int DoValue = 1, DoAdd = 2, DoCancel = 3; const int N = AudioContext.Block;
        public double defaultValue { get; }
        public double minValue => lo;
        public double maxValue => hi;
        readonly float lo, hi; readonly double rate; readonly bool slow; // limits; values per second; one value for each block instead of one for every sample

        internal AudioParam(AudioContext c, double value, double min, double max, bool everySample) : base(c) { defaultValue = value; now = shown = (float)value; lo = (float)min; hi = (float)max; slow = !everySample; rate = everySample ? c.sampleRate : c.sampleRate / N; done = c.Seen; }

        // ---- game thread
        float asked; int asks; volatile int heard; volatile float shown;
        public double value
        {
            get => heard != asks ? asked : shown; // what was set last, or else what the last block worked with
            set { if (!Ok(value, 0)) return; asked = Clamp((float)value); asks++; context.Send(this, DoValue, new Event { v = asked, t = context.currentTime }, asks); }
        }
        public AudioParam setValueAtTime(double value, double time) => Add(Set, value, time, 0);
        public AudioParam linearRampToValueAtTime(double value, double time) => Add(Line, value, time, 0);
        public AudioParam exponentialRampToValueAtTime(double value, double time) => (float)value == 0 ? this : Add(Expo, value, time, 0);
        public AudioParam setTargetAtTime(double target, double time, double timeConstant) => Add(timeConstant == 0 ? Set : Near, target, time, timeConstant);
        public AudioParam cancelScheduledValues(double time) { if (Ok(0, time)) context.Send(this, DoCancel, null, Math.Max(time, context.currentTime)); return this; }

        AudioParam Add(int kind, double v, double t, double tc)
        {
            if (!Ok(v, t) || !(tc >= 0) || tc > 1e300) return this; // the browser throws here; a sound is no reason to stop the game
            var e = new Event { kind = kind, v = (float)v, t = Math.Max(t, context.currentTime), tc = tc, step = kind == Near ? (float)(1 - Math.Exp(-1 / (rate * tc))) : 0 };
            if (kind == Line || kind == Expo) e.next = new Event(); // in case the ramp needs a starting point; the audio thread makes no objects
            context.Send(this, DoAdd, e); return this;
        }
        static bool Ok(double v, double t) => Math.Abs(v) <= float.MaxValue && t >= 0 && t < 1e300; // also false for NaN
        float Clamp(float v) => v < lo ? lo : v > hi ? hi : v;

        // ---- audio thread
        internal float level; // the value for the whole block, when it has only one
        float now; internal float Peek => now; // where the timeline was at the end of the last block that was worked out
        long done; Event first, last; bool rest = true, wild, young; // the frame after that block; the timeline; nothing moves any more; some value lies outside the limits; there are new events

        internal override void Do(ref AudioCommand c)
        {
            switch (c.what)
            {
                case DoValue: now = ((Event)c.with).v; Put((Event)c.with); shown = now; heard = (int)c.x; break;
                case DoAdd: Put((Event)c.with); break;
                case DoCancel: { if (done < context.frame) Pass(context.frame); Event p = null, e = first; while (e != null && e.t < c.x) { p = e; e = e.next; } if (e == null) break; if (p == null) first = last = null; else { p.next = null; last = p; } rest = first == null; break; }
            }
        }

        void Put(Event e)
        {
            double t0 = context.frame / context.sampleRate; var spare = e.next; e.next = null; if (done < context.frame) Pass(context.frame);
            if (e.t < t0) e.t = t0; if (e.v < lo || e.v > hi) wild = true; if (slow) young = e.young = true;
            if (first == null && spare != null) { spare.v = now; spare.t = t0; first = last = spare; }
            if (e.kind == Set && e.t <= t0 && (last == null || last.t <= t0)) { first = last = e; now = Clamp(e.v); rest = true; return; } // from here on constant
            if (last == null) first = last = e;
            else if (last.t <= e.t) { last.next = e; last = e; }
            else if (first.t > e.t) { e.next = first; first = e; }
            else { var p = first; while (p.next.t <= e.t) p = p.next; e.next = p.next; p.next = e; }
            rest = false;
        }

        // the time up to frame f passed without anybody asking for this number: work out where it is now
        void Pass(long f)
        {
            if (!rest)
            {
                double sr = context.sampleRate, from = (done - 1) / sr, to = (f - 1) / sr, v = now;
                for (var e = first; e != null && e.t <= to; e = e.next)
                {
                    first = e; var n = e.next; if (n != null && n.t <= from) continue; double end = n != null && n.t < to ? n.t : to, start = Math.Max(e.t, from);
                    if (n != null && (n.kind == Line || n.kind == Expo)) { if (e.kind == Near) { e.kind = Set; e.v = (float)v; e.t = start; } v = Ramp(e, n, end); }
                    else v = e.kind == Near ? e.v + (v - e.v) * Math.Exp(-(end - start) / e.tc) : e.v;
                }
                now = Clamp((float)v);
            }
            done = f;
        }
        static double Ramp(Event a, Event b, double t)
        {
            double d = b.t - a.t, x = d > 1e-30 ? (t - a.t) / d : 0; if (b.kind == Line) return a.v + x * ((double)b.v - a.v);
            return (double)a.v * b.v <= 0 || d <= 0 ? a.v : a.v * Math.Pow(b.v / (double)a.v, x);
        }

        // every sample its own value: true if they differ within the block that is being made, then v holds them; otherwise `level` is the value of the whole block
        internal bool Fill(float[] v)
        {
            long f = context.frame; if (done < f) Pass(f); bool moves = !rest && Run(v, f, N); done = f + N; shown = level = now;
            if (moves) { float a = v[0]; int i = 1; while (i < N && v[i] == a) i++; if (i == N) { moves = false; level = a; } } return moves;
        }

        // one value for the whole block
        internal float Once()
        {
            long f = context.frame; double t = f / context.sampleRate; if (done < f) Pass(f);
            if (!rest && t >= first.t) { if (young) { young = false; for (var e = first; e != null; e = e.next) { if (e.young && e.t < t) e.t = t; e.young = false; } } Run(context.one, f, 1); } // whatever is new starts at the beginning of a block
            done = f + N; return shown = level = now;
        }

        bool Run(float[] v, long f0, int n)
        {
            double sr = context.sampleRate, t0 = f0 / sr; long f1 = f0 + n; if (f1 / sr <= first.t) return false;
            if (last.t + 1.5 * N / sr < t0 && (last.kind != Near || There(now, last, t0))) { if (last.kind == Near) now = Clamp(last.v); first = last; rest = true; return false; } // all of it is over
            long f = f0; int i = 0; float x = now; if (first.t > t0) { f = Math.Min(f1, (long)Math.Ceiling(first.t * sr)); for (; i < f - f0; i++) v[i] = x; }
            Event keep = null;
            for (var e = first; e != null && i < n; e = e.next)
            {
                var m = e.next; double r = e.t * sr; if (m != null && m.t * sr < f && !(e.kind == Set && r <= f && f < r + 1)) continue; if (keep == null) keep = e;
                bool ramp = m != null && (m.kind == Line || m.kind == Expo);
                if (e.kind == Near && ramp) // the ramp starts from wherever the approach has got to
                {
                    if (Math.Abs(2 * r - 2 * f + 1) <= 1) x = (float)(e.v + (x - e.v) * Math.Exp(-(f / sr - e.t) / e.tc)); else x += (e.v - x) * e.step;
                    e.kind = Set; e.v = x; e.t = f / sr;
                }
                double t2 = m != null ? m.t : f1 / sr + 1; long stop = f1 > t2 * sr ? (long)Math.Ceiling(t2 * sr) : f1; int to = (int)Math.Min(stop - f0, n); if (to < i) to = i;
                if (ramp && m.kind == Line) { double d = t2 - e.t, k = d > 1e-38 ? ((double)m.v - e.v) / d : 0; for (; i < to; i++, f++) v[i] = x = (float)(e.v + (f / sr - e.t) * k); }
                else if (ramp)
                {
                    if ((double)e.v * m.v <= 0 || e.t >= t2) { x = e.v; for (; i < to; i++) v[i] = x; f = stop; } // no such ramp
                    else { double d = t2 - e.t, k = m.v / (double)e.v, a = e.v * Math.Pow(k, (f / sr - e.t) / d), b = Math.Pow(k, 1 / (d * sr)); for (; i < to; i++, f++) { v[i] = x = (float)a; a *= b; } if (f > t2 * sr - 0.5) x = m.v; }
                }
                else if (e.kind != Near) { x = e.v; for (; i < to; i++) v[i] = x; f = stop; }
                else
                {
                    if (r <= f && f < r + 1) x = (float)(e.v + (x - e.v) * Math.Exp(-(f / sr - e.t) / e.tc)); else x += (e.v - x) * e.step;
                    if (There(x, e, f / sr)) { f += to - i; for (; i < to; i++) v[i] = e.v; }
                    else
                    {
                        float a = e.v, c = e.step, c1 = c * (2 - c), c2 = c * ((c - 3) * c + 3), c3 = c * (c * ((4 - c) * c - 6) + 4); // four steps at a time
                        for (int cut = i + (to - i & ~3); i < cut; i += 4) { float d = a - x; v[i] = x; v[i + 1] = x + d * c; v[i + 2] = x + d * c1; v[i + 3] = x + d * c2; x += d * c3; }
                        for (; i < to; i++) { v[i] = x; x += (a - x) * c; } if (to > 0) x = v[to - 1]; f = stop;
                    }
                }
            }
            for (; i < n; i++) v[i] = x; if (keep != null) first = keep;
            if (wild) for (i = 0; i < n; i++) v[i] = Clamp(v[i]); now = v[n - 1]; return true;
        }
        static bool There(float x, Event e, double t) => t > e.t + 10 * e.tc || (e.v == 0 ? Math.Abs(x) < 4.539992976248485e-5f : Math.Abs(e.v - x) < 4.539992976248485e-5f * Math.Abs(x)); // close enough to the target
    }
}
