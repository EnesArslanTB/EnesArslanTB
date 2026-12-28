// What the browser draws by itself: scroll bars, sliders, check boxes.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal sealed partial class Painter
    {
        Element barEl; int barPart = -9; // the scroll bar under the pointer and which part of it: 0 thumb, -1 +1 arrows, -2 +2 the way before and after the thumb
        /// <summary>Measures of a scroll bar that stands: a box of w x h, thumb from a to b.</summary>
        void Thumb(Box b, bool thin, double h, out double end, out double a, out double len) { end = thin ? 12 : 18; double least = thin ? 11 : 17; if (h < 2 * end) { end = h / 2; a = end; len = 0; return; } double track = h - 2 * end, view = b.ClientH, all = b.ScrollH; len = Math.Min(track, Math.Max(least, Math.Round(view / all * track))); double max = all - view; a = end + (max > 0 ? Math.Round((track - len) * Math.Min(1, b.el.top / max)) : 0); }
        bool Thin(Box b) => b.sbw <= 10 * 64 && b.sbw > 0 || b.sbw == 0 && b.sbh <= 10 * 64;
        /// <summary>How far the page scrolls when the thumb moves by one pixel.</summary>
        public double BarScale(Box b) { if (b == null || b.sbw == 0) return 0; double h = Lu.Round(b.h - b.bt - b.bb - b.sbh); Thumb(b, Thin(b), h, out double end, out _, out double len); double room = h - 2 * end - len; return room <= 0 ? 0 : (b.ScrollH - b.ClientH) / room; }
        /// <summary>The scrolling element whose bar lies at this place.</summary>
        public Element HitBar(double x, double y, out int part)
        {
            part = 0; Sure(); for (int i = bars.Count - 1; i >= 0; i--)
            {
                if (!bars[i].r.Has(x, y)) continue; var b = bars[i].b; var top = Hit(x, y); if (top != null && top != b.el && !b.el.contains(top)) return null; if (!b.s.ink.visible) return null; var v = b.view; var r = Area(v.sp, v.px + b.w - b.br - b.sbw, v.py + b.bt, v.px + b.w - b.br, v.py + b.h - b.bb - b.sbh); if (x < r.x0 || y >= r.y1) return null; Thumb(b, Thin(b), r.y1 - r.y0, out double end, out double a, out double len); double q = y - r.y0; part = q < end ? -1 : q >= r.y1 - r.y0 - end ? 1 : q < a ? -2 : q < a + len ? 0 : 2; return b.el;
            }
            return null;
        }
        /// <summary>The pointer is here now: bars light up under it.</summary>
        public void Point(double x, double y, bool inside) { if (bars.Count == 0 && barEl == null) return; int p = -9; var e = inside ? HitBar(x, y, out p) : null; if (e == null) p = -9; if (e == barEl && p == barPart) return; barEl = e; barPart = p; stale = true; }

        static uint Lit(uint c)
        { // a thumb that is touched loses its transparency and moves towards the dark until it stands out from itself
            uint o = c | 0xff000000; double L(uint q) { double f(uint v) { double s = v / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); } return 0.2126 * f(q & 255) + 0.7152 * f(q >> 8 & 255) + 0.0722 * f(q >> 16 & 255); }
            uint M(int a) { uint r = 0xff000000; for (int s = 0; s < 24; s += 8) { double u = (o >> s & 255), w = (0xff242120u >> s & 255); r |= (uint)Math.Round(u + (w - u) * a / 255.0) << s; } return r; } double l0 = L(o); int lo = 0, hi = 256, best = 255; while (lo + 8 < hi) { int a = (lo + hi) / 2; if ((l0 + 0.05) / (L(M(a)) + 0.05) >= 1.8) { best = a; hi = a; } else lo = a + 1; } return M(best);
        }
        void Bars(Box b, Look v, in Rect whole)
        {
            Rect r = Area(v.sp, v.px + b.bl, v.py + b.bt, v.px + b.w - b.br, v.py + b.h - b.bb); bars.Add(new BarAt { b = b, r = r.And(v.clip) }); if (!draw || !b.s.ink.visible) return; bool thin = Thin(b); var s = b.s.ink; uint thumb = 0xff9f9f9f, track = 0xff2c2c2c, lit = 0xffd1d1d1; if (s.bar.Length > 1) { thumb = s.bar[0].Get(s.color); track = s.bar[1].Get(s.color); lit = Lit(thumb); }
            var d = Loose(); double sw = Lu.Round(b.sbw), sh = Lu.Round(b.sbh); if (b.sbw > 0)
            {
                double h = r.y1 - r.y0 - sh; Thumb(b, thin, h, out double end, out double a, out double len); d.Fill(0, 0, sw, h, Col.Pre(track)); bool me = barEl == b.el, held = doc.BarHeld(b.el); uint up = Col.Pre(me && barPart == -1 && barHot ? lit : thumb), dn = Col.Pre(me && barPart == 1 && barHot ? lit : thumb), th = held || me && barPart == 0 ? lit : thumb; bool pu = doc.BarPressed(b.el) == -1, pd = doc.BarPressed(b.el) == 1;
                if (h >= 2 * end && end > 0) { if (thin) { for (int i = 0; i < 3; i++) { d.Add(null, 4 - i, 4 + i, 6 + i, 5 + i, 0, 0, 0, 0, up); d.Add(null, 4 - i, h - 5 - i, 6 + i, h - 4 - i, 0, 0, 0, 0, dn); } } else { for (int i = 0; i < (pu ? 4 : 5); i++) d.Add(null, 7 - i, 6 + i, 8 + i, 7 + i, 0, 0, 0, 0, up); for (int i = 0; i < (pd ? 4 : 5); i++) d.Add(null, 7 - i, h - 8 - i, 8 + i, h - 7 - i, 0, 0, 0, 0, dn); } }
                if (len > 0) Nine(d, Area_, thin ? new RR(2, a, 8, a + len, 3) : new RR(3, a, 12, a + len, 4.5), default, 0, th); Show(d, r.x1 - sw, r.y0, v.clip);
            }
            if (b.sbh > 0)
            {
                d.Clear(); double w = r.x1 - r.x0 - sw, end = thin ? 12 : 18, view = b.ClientW, all = b.ScrollW; d.Fill(0, 0, w, sh, Col.Pre(track)); if (w >= 2 * end) { double way = w - 2 * end, len = Math.Min(way, Math.Max(thin ? 11 : 17, Math.Round(view / all * way))), max = all - view, a = end + (max > 0 ? Math.Round((way - len) * Math.Min(1, b.el.left / max)) : 0); uint c = Col.Pre(thumb); if (thin) { for (int i = 0; i < 3; i++) { d.Add(null, 4 + i, 4 - i, 5 + i, 6 + i, 0, 0, 0, 0, c); d.Add(null, w - 5 - i, 4 - i, w - 4 - i, 6 + i, 0, 0, 0, 0, c); } } else for (int i = 0; i < 5; i++) { d.Add(null, 6 + i, 7 - i, 7 + i, 8 + i, 0, 0, 0, 0, c); d.Add(null, w - 8 - i, 7 - i, w - 7 - i, 8 + i, 0, 0, 0, 0, c); } Nine(d, Area_, thin ? new RR(a, 2, a + len, 8, 3) : new RR(a, 3, a + len, 12, 4.5), default, 0, thumb); }
                Show(d, r.x0, r.y1 - sh, v.clip); if (sw > 0) { d.Clear(); d.Fill(0, 0, sw, sh, Col.Pre(track)); Show(d, r.x1 - sw, r.y1 - sh, v.clip); }
            }
            loose = d;
        }
        const bool barHot = true;

        /// <summary>Lighter or darker by a part of the whole scale, the hue stays.</summary>
        static uint Lighter(uint c, double by)
        {
            double r = (c & 255) / 255.0, g = (c >> 8 & 255) / 255.0, b = (c >> 16 & 255) / 255.0, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), l = (hi + lo) / 2, d = hi - lo, s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1)), h = d == 0 ? 0 : hi == r ? ((g - b) / d + 6) % 6 : hi == g ? (b - r) / d + 2 : (r - g) / d + 4; l = Math.Max(0, Math.Min(1, l + by)); double C = (1 - Math.Abs(2 * l - 1)) * s, X = C * (1 - Math.Abs(h % 2 - 1)), m = l - C / 2, R = 0, G = 0, B = 0; if (h < 1) { R = C; G = X; } else if (h < 2) { R = X; G = C; } else if (h < 3) { G = C; B = X; } else if (h < 4) { G = X; B = C; } else if (h < 5) { R = X; B = C; } else { R = C; B = X; } return Vals.Pack((R + m) * 255, (G + m) * 255, (B + m) * 255, c >> 24);
        }
        /// <summary>Input elements.</summary>
        void Field(Box b, Look v)
        {
            var e = b.el; var q = e.input; if (q == null) return; double x0 = Lu.Round(v.px + b.bl + b.pl) - (v.px >> 6), y0 = Lu.Round(v.py + b.bt + b.pt) - (v.py >> 6), x1 = Lu.Round(v.px + b.w - b.br - b.pr) - (v.px >> 6), y1 = Lu.Round(v.py + b.h - b.bb - b.pb) - (v.py >> 6), w = x1 - x0, h = y1 - y0; if (w <= 0 || h <= 0) return; var d = Loose(); bool hov = e.hover && !e.disabled, act = e.active && hov; uint acc = b.s.ink.accent; if (acc >> 24 == 0) acc = 0xffffc899; if (act) acc = Lighter(acc, -0.11); else if (hov) acc = Lighter(acc, 0.11); uint rim = act ? 0xff6e6e6e : hov ? 0xffacacac : 0xff858585; if (e.disabled) { acc = 0xff757575; rim = 0xff585858; }
            if (q.kind == "range")
            {
                double ty = y0 + Math.Floor((h - 8) / 2), tx = x0 + Math.Round(q.Part * (w - 16)), mid = tx + 8; var t = new RR(x0 + 1, ty, x1 - 1, ty + 8, 4); Nine(d, Area_, t, default, 0, 0xff3b3b3b); int n = d.n; Nine(d, Area_, t, default, 0, acc); Cut(d, n, mid); Nine(d, Ring, t, t.In(1, 1, 1, 1), 0, rim); double cy = y0 + Math.Floor((h - 16) / 2); Nine(d, Area_, new RR(tx + .5, cy + .5, tx + 15.5, cy + 15.5, 7.5), default, 0, acc);
            }
            else if (q.kind == "checkbox" || q.kind == "radio")
            {
                bool ball = q.kind == "radio"; double r = ball ? Math.Min(w, h) / 2 : 2; if (q.on) { Nine(d, Area_, new RR(x0, y0, x1, y1, r), default, 0, acc); if (ball) Nine(d, Area_, new RR(x0 + w * .3, y0 + h * .3, x1 - w * .3, y1 - h * .3, r), default, 0, 0xff3b3b3b); else { path.Clear(); path.MoveTo(x0 + .2 * w, y0 + h / 2); path.LineTo(x0 + .4 * w, y0 + .7 * h); path.LineTo(x1 - .2 * w, y0 + .2 * h); Stroke(d, path, .16 * h, Cap.Butt, Join.Miter, 10, 0xff3b3b3b); } }
                else { Nine(d, Area_, new RR(x0 + .2, y0 + .2, x1 - .2, y1 - .2, r), default, 0, 0xff3b3b3b); var o = new RR(x0, y0, x1, y1, r + .5); Nine(d, Ring, o, o.In(1, 1, 1, 1), 0, rim); }
            }
            Corner(v.sp, v.px, v.py, out double X, out double Y); Show(d, X, Y, v.clip); loose = d;
        }
        /// <summary>Takes away what lies right of a line.</summary>
        static void Cut(Drawn d, int from, double x)
        {
            int n = from; for (int i = from; i < d.n; i++) { var q = d.q[i]; if (q.x0 >= x) continue; if (q.x1 > x) { if (q.u1 != q.u0) q.u1 = (float)(q.u0 + (q.u1 - q.u0) * (x - q.x0) / (q.x1 - q.x0)); q.x1 = (float)x; } d.q[n++] = q; } d.n = n;
        }
    }
}
