// Transitions and animations: the way from one style to the next.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal sealed class Trans { public P p; public object a, b; public double t0, dur, delay, part = 1; public Ease ease; }
    internal sealed class Anim { public AnimSpec s; public double t0; public Frame[] fr; public Style[] at; public Style of; public bool over; }
    internal sealed class Motion { public bool busy; public readonly List<Trans> tr = new List<Trans>(); public readonly List<Anim> an = new List<Anim>(); }

    public sealed partial class Document
    {
        readonly List<Element> moving = new List<Element>();

        static readonly P[] smooth = { P.Opacity, P.Transform, P.BgColor, P.BoxShadow, P.DashOff, P.Color };
        static object Get(Style s, P p) { switch (p) { case P.Opacity: return s.opacity; case P.Transform: return s.transform; case P.BgColor: return s.bg; case P.BoxShadow: return s.shadow; case P.DashOff: return s.ink.dashOff; default: return s.ink.color; } }
        static bool Same(Style a, Style b, P p) { switch (p) { case P.Opacity: return a.opacity == b.opacity; case P.Transform: return Style.Eq(a.transform, b.transform); case P.BgColor: return a.bg == b.bg; case P.BoxShadow: return Style.Eq(a.shadow, b.shadow); case P.DashOff: return a.ink.dashOff == b.ink.dashOff; default: return a.ink.color == b.ink.color; } }
        static bool Same(object a, object b, P p) { switch (p) { case P.Transform: return Style.Eq((Tf[])a, (Tf[])b); case P.BoxShadow: return Style.Eq((Shadow[])a, (Shadow[])b); default: return a.Equals(b); } }
        static void Set(Style s, P p, object v) { switch (p) { case P.Opacity: s.opacity = (float)v; break; case P.Transform: s.transform = (Tf[])v; break; case P.BgColor: s.bg = (uint)v; break; case P.BoxShadow: s.shadow = (Shadow[])v; break; case P.DashOff: s.ink = s.ink.Copy(); s.ink.dashOff = (Len)v; break; case P.Color: s.ink = s.ink.Copy(); s.ink.color = (uint)v; break; } }
        static bool Means(string n, P p) { switch (n) { case "all": return true; case "opacity": return p == P.Opacity; case "transform": return p == P.Transform; case "background": case "background-color": return p == P.BgColor; case "box-shadow": return p == P.BoxShadow; case "stroke-dashoffset": return p == P.DashOff; case "color": return p == P.Color; } return false; }

        static float Mid(float a, float b, double t) => (float)(a + (b - a) * t); static Len Mid(in Len a, in Len b, double t) => a.k == K.Pct || b.k == K.Pct ? new Len { k = K.Pct, px = Mid(a.px, b.px, t), pc = Mid(a.pc, b.pc, t) } : Len.Px(a.px + (b.px - a.px) * t);
        static object Between(object a, object b, P p, double t)
        {
            switch (p)
            {
                case P.Opacity: return Math.Max(0f, Math.Min(1f, Mid((float)a, (float)b, t))); case P.BgColor: case P.Color: return Vals.Mix((uint)a, (uint)b, t); case P.DashOff: return Mid((Len)a, (Len)b, t);
                case P.BoxShadow: { var x = (Shadow[])a; var y = (Shadow[])b; int n = Math.Max(x.Length, y.Length); var r = new Shadow[n]; for (int i = 0; i < n; i++) { var u = i < x.Length ? x[i] : new Shadow { inset = y[i].inset }; var v = i < y.Length ? y[i] : new Shadow { inset = x[i].inset }; if (u.inset != v.inset) return t < 0.5 ? x : y; r[i] = new Shadow { x = Mid(u.x, v.x, t), y = Mid(u.y, v.y, t), blur = Mid(u.blur, v.blur, t), spread = Mid(u.spread, v.spread, t), color = Vals.Mix(u.color, v.color, t), inset = u.inset }; } return r; }
                default:
                    {
                        var x = (Tf[])a; var y = (Tf[])b; if (x.Length == 0 && y.Length == 0) return x; bool ok = x.Length == 0 || y.Length == 0 || x.Length == y.Length; if (ok && x.Length > 0 && y.Length > 0) for (int i = 0; i < x.Length; i++) ok &= x[i].op == y[i].op; if (!ok) return t < 0.5 ? x : y; int n = Math.Max(x.Length, y.Length); var r = new Tf[n];
                        for (int i = 0; i < n; i++) { var u = x.Length > 0 ? x[i] : Still(y[i]); var v = y.Length > 0 ? y[i] : Still(x[i]); var w = u; w.x = Mid(u.x, v.x, t); w.y = Mid(u.y, v.y, t); w.a = u.a + (v.a - u.a) * t; w.b = u.b + (v.b - u.b) * t; if (u.m != null && v.m != null) { w.m = new double[6]; for (int k = 0; k < 6; k++) w.m[k] = u.m[k] + (v.m[k] - u.m[k]) * t; } r[i] = w; } return r;
                    }
            }
        }
        static Tf Still(in Tf o) { var r = o; r.x = o.x.k == K.Pct ? Len.Pct(0) : Len.Zero; r.y = o.y.k == K.Pct ? Len.Pct(0) : Len.Zero; r.a = r.b = o.op == TOp.Scale ? 1 : 0; if (o.m != null) r.m = new double[] { 1, 0, 0, 1, 0, 0 }; return r; }

        /// <summary>A new style came: starts what has to move and gives the look of this moment.</summary>
        Style Begin(Element e, Style old, Style s, Style up)
        {
            var m = e.motion; if (old != null && s.trans.Length > 0 && e.look != null) foreach (var p in smooth)
                {
                    TransSpec q = null; foreach (var x in s.trans) if (Means(x.prop, p)) q = x; if (q == null || Same(old, s, p)) continue; m ??= e.motion = new Motion(); Trans run = null; foreach (var x in m.tr) if (x.p == p) run = x; object to = Get(s, p), from = Get(e.look, p); if (run != null && Same(run.b, to, p)) continue; if (run != null) m.tr.Remove(run); if (q.dur + q.delay <= 0 || Same(from, to, p)) continue;
                    double part = 1; if (run != null && Same(run.a, to, p)) { double k = run.ease.At(Math.Max(0, Math.Min(1, (now - run.t0 - run.delay) / run.dur))); part = Math.Max(0, Math.Min(1, k * run.part + 1 - run.part)); } m.tr.Add(new Trans { p = p, a = from, b = to, t0 = now, dur = q.dur * part, delay = q.delay, ease = q.ease, part = part });
                }
            if (s.anim.Length > 0 || m != null && m.an.Count > 0)
            {
                m ??= e.motion = new Motion(); for (int i = m.an.Count - 1; i >= 0; i--) { bool stay = false; foreach (var x in s.anim) if (x.name == m.an[i].s.name) { stay = true; m.an[i].s = x; } if (!stay) m.an.RemoveAt(i); }
                foreach (var x in s.anim) { bool there = false; foreach (var y in m.an) there |= y.s.name == x.name; if (!there && sheet.frames.TryGetValue(x.name, out var fr)) m.an.Add(new Anim { s = x, t0 = now, fr = fr }); }
            }
            if (m == null) return s; var r = Step(e, s, up); if (e.motion != null && !moving.Contains(e)) moving.Add(e); return r;
        }
        /// <summary>The look at this moment.</summary>
        Style Step(Element e, Style s, Style up)
        {
            var m = e.motion; if (m == null) return s; Style r = null; bool busy = false; for (int i = m.tr.Count - 1; i >= 0; i--) { var t = m.tr[i]; double k = now - t.t0 - t.delay; if (k >= t.dur) { m.tr.RemoveAt(i); continue; } busy = true; r ??= s.Copy(); Set(r, t.p, k <= 0 ? t.a : Between(t.a, t.b, t.p, t.ease.At(k / t.dur))); }
            foreach (var a in m.an)
            {
                double k = now - a.t0 - a.s.delay, d = a.s.dur, whole = d * a.s.count; if (a.s.paused) k = 0; if (k < 0 && !a.s.backwards) { busy = true; continue; } if (k >= whole && !a.s.forwards) { a.over = true; continue; } if (k < whole) busy = true; double x = d <= 0 ? a.s.count : Math.Max(0, Math.Min(k, whole)) / d, it = Math.Floor(x); if (x >= a.s.count && it == x && it > 0) it--; double f = x - it; if (a.s.reverse != (a.s.alternate && it % 2 == 1)) f = 1 - f;
                if (a.of != s) { a.of = s; a.at = new Style[a.fr.Length]; for (int i = 0; i < a.fr.Length; i++) a.at[i] = cascade.Over(s, a.fr[i].d, up); }
                foreach (var p in smooth)
                {
                    int lo = -1, hi = -1; for (int i = 0; i < a.fr.Length; i++) { bool has = false; foreach (var q in a.fr[i].d) if (q.items != null) foreach (var w in q.items) has |= w.p == p; if (!has) continue; if (a.fr[i].at <= f) lo = i; else if (hi < 0) hi = i; } if (lo < 0 && hi < 0) continue;
                    float t0 = lo < 0 ? 0 : a.fr[lo].at, t1 = hi < 0 ? 1 : a.fr[hi].at; object va = Get(lo < 0 ? s : a.at[lo], p), vb = Get(hi < 0 ? s : a.at[hi], p); r ??= s.Copy(); if (r == s) r = s.Copy(); Set(r, p, t1 <= t0 ? va : Between(va, vb, p, a.s.ease.At((f - t0) / (t1 - t0))));
                }
            }
            if (!busy) { bool keep = false; foreach (var a in m.an) keep |= true; if (!keep) e.motion = null; } m.busy = busy; return r ?? s;
        }
        /// <summary>One step in time for everything that moves.</summary>
        void Move()
        {
            for (int i = moving.Count - 1; i >= 0; i--) { var e = moving[i]; if (!e.live || e.css == null || e.motion == null) { moving.RemoveAt(i); continue; } var r = Step(e, e.css, e.up?.look); if (e.motion == null || !e.motion.busy) moving.RemoveAt(i); Dress(e, r); if (e.svg && r.ink != e.css.ink) Mark(e, 4); }
        }
        /// <summary>Something is on its way: a transition, an animation, a list that rolls.</summary>
        public bool Animating => moving.Count > 0 || glides.Count > 0;
    }
}
