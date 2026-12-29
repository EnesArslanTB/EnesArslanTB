// The pieces a box is made of: areas with round corners, edges, shadows, gradients, pictures, letters, scroll bars and the controls a browser draws by itself.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    /// <summary>A rectangle with corners: radii a b top left, c d top right, e f bottom right, g h bottom left (across, down).</summary>
    internal struct RR
    {
        public double x0, y0, x1, y1, a, b, c, d, e, f, g, h; public RR(double x0, double y0, double x1, double y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; a = b = c = d = e = f = g = h = 0; }
        public RR(double x0, double y0, double x1, double y1, double r) : this(x0, y0, x1, y1) { a = b = c = d = e = f = g = h = Math.Min(r, Math.Min(x1 - x0, y1 - y0) / 2); }
        public bool Round => a > 0 && b > 0 || c > 0 && d > 0 || e > 0 && f > 0 || g > 0 && h > 0; public bool Empty => x1 <= x0 || y1 <= y0;
        public double Left => x0 + Math.Max(a, g); public double Right => x1 - Math.Max(c, e); public double Top => y0 + Math.Max(b, d); public double Bottom => y1 - Math.Max(f, h);
        public RR Move(double x, double y) { var r = this; r.x0 += x; r.x1 += x; r.y0 += y; r.y1 += y; return r; }
        /// <summary>Smaller by the widths of the edges; the corners lose the same.</summary>
        public RR In(double t, double r, double b, double l) { var q = this; q.x0 += l; q.x1 -= r; q.y0 += t; q.y1 -= b; q.a = Math.Max(0, a - l); q.b = Math.Max(0, this.b - t); q.c = Math.Max(0, c - r); q.d = Math.Max(0, d - t); q.e = Math.Max(0, e - r); q.f = Math.Max(0, f - b); q.g = Math.Max(0, g - l); q.h = Math.Max(0, h - b); if (q.a <= 0 || q.b <= 0) q.a = q.b = 0; if (q.c <= 0 || q.d <= 0) q.c = q.d = 0; if (q.e <= 0 || q.f <= 0) q.e = q.f = 0; if (q.g <= 0 || q.h <= 0) q.g = q.h = 0; return q; }
        static double Out(double r, double s) { if (r <= 0) return 0; if (r >= s) return r + s; double k = 1 - r / s; return r + s * (1 - k * k * k); }
        /// <summary>Larger all around, as shadows and outlines grow.</summary>
        public RR Spread(double sx, double sy) { if (sx < 0 || sy < 0) return In(-sy, -sx, -sy, -sx); if (sx == 0 && sy == 0) return this; return new RR(x0 - sx, y0 - sy, x1 + sx, y1 + sy) { a = Out(a, sx), b = Out(b, sy), c = Out(c, sx), d = Out(d, sy), e = Out(e, sx), f = Out(f, sy), g = Out(g, sx), h = Out(h, sy) }; }
        public void Into(PathData p) { if (Round) p.Round(x0, y0, x1 - x0, y1 - y0, a, b, c, d, e, f, g, h); else p.Rect(x0, y0, x1 - x0, y1 - y0); }
        public void Tell(ref Hash q) { q.Add(x0); q.Add(y0); q.Add(x1); q.Add(y1); if (!Round) return; q.Add(a); q.Add(b); q.Add(c); q.Add(d); q.Add(e); q.Add(f); q.Add(g); q.Add(h); }
    }

    internal sealed partial class Painter
    {
        readonly Scan scan = new Scan(); readonly PathData path = new PathData(); byte[] mA = new byte[4096], mB = new byte[4096]; static byte[] Big(ref byte[] a, int n) { if (a.Length < n) a = new byte[n + (n >> 1)]; return a; }
        static int Mul(int a, int b) { int v = a * b + 128; return v + (v >> 8) >> 8; }

        static bool Rounded(Style s) => !(s.radTLx.IsZero && s.radTRx.IsZero && s.radBRx.IsZero && s.radBLx.IsZero);
        /// <summary>Gives a rectangle the corners of a style. w, h: true size in 1/64, which percentages speak of; sx, sy: scale.</summary>
        static RR Radii(Style s, double x0, double y0, double x1, double y1, int w, int h, double sx, double sy)
        {
            var r = new RR(x0, y0, x1, y1); if (!Rounded(s)) return r; float W = w / 64f, H = h / 64f; r.a = s.radTLx.Get(W); r.b = s.radTLy.Get(H); r.c = s.radTRx.Get(W); r.d = s.radTRy.Get(H); r.e = s.radBRx.Get(W); r.f = s.radBRy.Get(H); r.g = s.radBLx.Get(W); r.h = s.radBLy.Get(H); double k = 1, X = (x1 - x0) / sx, Y = (y1 - y0) / sy;
            if (r.a + r.c > X) k = Math.Min(k, X / (r.a + r.c)); if (r.g + r.e > X) k = Math.Min(k, X / (r.g + r.e)); if (r.b + r.h > Y) k = Math.Min(k, Y / (r.b + r.h)); if (r.d + r.f > Y) k = Math.Min(k, Y / (r.d + r.f)); double u = k * sx, v = k * sy; r.a *= u; r.c *= u; r.e *= u; r.g *= u; r.b *= v; r.d *= v; r.f *= v; r.h *= v; return r;
        }

        // ---- pictures cut into nine: corners as they are, edges and middle stretched from one pixel
        const int Area_ = 0, Ring = 1, Outer = 2, Inner = 3;
        void Cover(in RR r, double ox, double oy, int w, int h, byte[] dst) { path.Clear(); r.Into(path); scan.Begin(); scan.Add(path, Mat.Id, ox, oy); scan.Sweep(w, h, dst, 0, w, false); }
        /// <summary>Area: o. Ring: o without i. Outer: the shadow of shape o, not under i. Inner: the shadow that everything outside of i throws into o.</summary>
        void Nine(Drawn d, int kind, in RR o, in RR i, double sigma, uint color)
        {
            uint c = Col.Pre(color); if (c == 0 || o.Empty) return; if (kind == Area_ && !o.Round) { d.Fill(o.x0, o.y0, o.x1, o.y1, c); return; }
            int R = kind >= Outer ? Blur.Reach(sigma) : 0, m = kind == Outer ? R : 0; int x0 = (int)Math.Floor(o.x0 + 1e-4) - m, y0 = (int)Math.Floor(o.y0 + 1e-4) - m, x1 = (int)Math.Ceiling(o.x1 - 1e-4) + m, y1 = (int)Math.Ceiling(o.y1 - 1e-4) + m; double l = o.Left + m, r = o.Right - m, t = o.Top + m, b = o.Bottom - m; if (kind != Area_ && !i.Empty) { int k = kind == Inner ? R : 0; l = Math.Max(l, i.Left + k); r = Math.Min(r, i.Right - k); t = Math.Max(t, i.Top + k); b = Math.Min(b, i.Bottom - k); }
            int L = (int)Math.Ceiling(l - 1e-4), E = (int)Math.Floor(r + 1e-4), T = (int)Math.Ceiling(t - 1e-4), B = (int)Math.Floor(b + 1e-4), cx = E - L > 1 ? E - L - 1 : 0, cy = B - T > 1 ? B - T - 1 : 0, w = x1 - x0 - cx, h = y1 - y0 - cy; if (w <= 0 || h <= 0) return;
            var O = o.Move(-x0, -y0); O.x1 -= cx; O.y1 -= cy; var I = i.Move(-x0, -y0); I.x1 -= cx; I.y1 -= cy; var q = new Hash(100 + kind); O.Tell(ref q); if (kind != Area_) I.Tell(ref q); q.Add(sigma); q.Add(w); q.Add(h); q.Add(cx > 0 ? L - x0 : -1); q.Add(cy > 0 ? T - y0 : -1); var key = q.Done; var tile = atlas.Find(key);
            if (tile == null)
            {
                Big(ref mA, w * h); if (kind == Area_) Cover(O, 0, 0, w, h, mA);
                else if (kind == Ring) { path.Clear(); O.Into(path); if (!I.Empty) I.Into(path); scan.Begin(); scan.Add(path, Mat.Id, 0, 0); scan.Sweep(w, h, mA, 0, w, true); }
                else if (kind == Outer) { Cover(O, 0, 0, w, h, mA); Blur.Run(mA, w, h, sigma); if (!i.Empty) { Big(ref mB, w * h); Cover(I, 0, 0, w, h, mB); for (int k = w * h - 1; k >= 0; k--) if (mB[k] != 0) mA[k] = (byte)Mul(mA[k], 255 - mB[k]); } }
                else if (sigma <= 0)
                { // a sharp one is a ring from the edge inwards, cut once more by the edge (whole pixels if the corners are square)
                    Cover(O, 0, 0, w, h, mA); Big(ref mB, w * h); if (I.Empty) Array.Clear(mB, 0, w * h); else Cover(I, 0, 0, w, h, mB); int rx0 = (int)Math.Floor(O.x0 + 0.5), rx1 = (int)Math.Floor(O.x1 + 0.5), ry0 = (int)Math.Floor(O.y0 + 0.5), ry1 = (int)Math.Floor(O.y1 + 0.5); bool curve = O.Round;
                    for (int y = 0, k = 0; y < h; y++) for (int x = 0; x < w; x++, k++) { int z = Math.Max(0, mA[k] - mB[k]); mA[k] = (byte)(curve ? Mul(z, mA[k]) : x >= rx0 && x < rx1 && y >= ry0 && y < ry1 ? z : 0); }
                }
                else { int W = w + 2 * R, H = h + 2 * R; Big(ref mB, W * H); if (I.Empty) Array.Clear(mB, 0, W * H); else Cover(I, -R, -R, W, H, mB); for (int k = W * H - 1; k >= 0; k--) mB[k] = (byte)(255 - mB[k]); Blur.Run(mB, W, H, sigma); Cover(O, 0, 0, w, h, mA); for (int y = 0; y < h; y++) for (int x = 0, k = y * w, z = (y + R) * W + R; x < w; x++, k++, z++) mA[k] = (byte)Mul(mA[k], mB[z]); }
                tile = atlas.Get(w, h, key); Atlas.Put(tile, mA, 0, w); tile.one = true; tile.full = tile.none = 0; for (int v = 0; v < 3; v++) for (int u = 0; u < 3; u++) { Part(u, cx, L - x0, w, out int a, out int e); Part(v, cy, T - y0, h, out int f, out int g); int lo = 255, hi = 0; for (int y = f; y < g; y++) for (int x = a; x < e; x++) { int z = mA[y * w + x]; if (z < lo) lo = z; if (z > hi) hi = z; } if (hi == 0) tile.none |= 1 << v * 3 + u; else if (lo == 255) tile.full |= 1 << v * 3 + u; }
            }
            for (int v = 0; v < 3; v++)
            {
                if (cy == 0 && v > 0) break; double Y0 = v == 0 ? y0 : v == 1 ? T : B, Y1 = cy == 0 ? y1 : v == 0 ? T : v == 1 ? B : y1, v0 = v == 0 ? 0 : v == 1 ? T - y0 + 0.5 : T - y0 + 1, v1 = cy == 0 ? h : v == 0 ? T - y0 : v == 1 ? v0 : h;
                for (int u = 0; u < 3; u++) { if (cx == 0 && u > 0) break; int bit = 1 << v * 3 + u; if ((tile.none & bit) != 0) continue; double X0 = u == 0 ? x0 : u == 1 ? L : E, X1 = cx == 0 ? x1 : u == 0 ? L : u == 1 ? E : x1, u0 = u == 0 ? 0 : u == 1 ? L - x0 + 0.5 : L - x0 + 1, u1 = cx == 0 ? w : u == 0 ? L - x0 : u == 1 ? u0 : w; if (X1 <= X0 || Y1 <= Y0) continue; if ((tile.full & bit) != 0) d.Add(null, X0, Y0, X1, Y1, 0, 0, 0, 0, c); else d.Add(tile, X0, Y0, X1, Y1, u0, v0, u1, v1, c); }
            }
        }
        static void Part(int u, int cut, int at, int w, out int a, out int e) { if (cut == 0) { a = 0; e = u == 0 ? w : 0; } else if (u == 0) { a = 0; e = at; } else if (u == 1) { a = at; e = at + 1; } else { a = at + 1; e = w; } }

        // ---- the clothes of a box
        /// <summary>Everything a box shows by itself. o: its snapped edges in pixels from the place the quads count from; w, h: true size.</summary>
        void Clothe(Drawn d, Style s, Element e, double x0, double y0, double x1, double y1, int w, int h, double sx, double sy, bool first = true, bool last = true)
        {
            if (x1 <= x0 || y1 <= y0) return; var o = Radii(s, x0, y0, x1, y1, w, h, sx, sy); if (!first) { o.a = o.b = o.g = o.h = 0; } if (!last) { o.c = o.d = o.e = o.f = 0; } bool solid = s.bg >> 24 == 255; var sh = s.shadow; uint cur = s.ink.color;
            for (int i = sh.Length - 1; i >= 0; i--) { ref var q = ref sh[i]; if (q.inset || q.x == 0 && q.y == 0 && q.blur == 0 && q.spread == 0) continue; var a = o.Spread(q.spread * sx, q.spread * sy).Move(q.x * sx, q.y * sy); if (!a.Empty) Nine(d, Outer, a, solid ? o.In(1, 1, 1, 1) : o, q.blur / 2 * Math.Sqrt(sx * sy), q.color); }
            double bt = s.BT / 64.0 * sy, br = s.BR / 64.0 * sx, bb = s.BB / 64.0 * sy, bl = s.BL / 64.0 * sx; bool edge = bt + br + bb + bl > 0; if (!first) bl = 0; if (!last) br = 0; var inner = edge ? o.In(bt, br, bb, bl) : o; uint ct = s.borTC.Get(cur), cr = s.borRC.Get(cur), cb = s.borBC.Get(cur), cl = s.borLC.Get(cur); bool even = edge && bt == br && bt == bb && bt == bl && s.borTS == s.borRS && s.borTS == s.borBS && s.borTS == s.borLS && ct == cr && ct == cb && ct == cl;
            if (s.bg >> 24 != 0) { var a = o; if (edge && o.Round && even && s.borTS == Line.Solid && ct >> 24 == 255) a = o.In(bt / 2, br / 2, bb / 2, bl / 2); Nine(d, Area_, a, default, 0, s.bg); }
            for (int i = s.layers.Length - 1; i >= 0; i--) if (s.layers[i].img != null) Paper(d, s.layers[i], o, inner, w - s.BL - s.BR, h - s.BT - s.BB, sx, sy);
            for (int i = sh.Length - 1; i >= 0; i--) { ref var q = ref sh[i]; if (!q.inset || q.x == 0 && q.y == 0 && q.blur == 0 && q.spread == 0) continue; var a = inner.Spread(-q.spread * sx, -q.spread * sy).Move(q.x * sx, q.y * sy); Nine(d, Inner, inner, a, q.blur / 2 * Math.Sqrt(sx * sy), q.color); }
            if (!edge) return; if (even) { if (s.borTS == Line.Dashed || s.borTS == Line.Dotted) { Dashes(d, o, bt, s.borTS == Line.Dotted, ct); return; } if (s.borTS != Line.Double) { Nine(d, Ring, o, inner, 0, ct); return; } }
            if (bt > 0) d.Fill(o.x0, o.y0, o.x1, o.y0 + bt, Col.Pre(ct)); if (bb > 0) d.Fill(o.x0, o.y1 - bb, o.x1, o.y1, Col.Pre(cb)); if (bl > 0) d.Fill(o.x0, o.y0 + bt, o.x0 + bl, o.y1 - bb, Col.Pre(cl)); if (br > 0) d.Fill(o.x1 - br, o.y0 + bt, o.x1, o.y1 - bb, Col.Pre(cr));
        }
        void Dress(Drawn d, Style s, Box b, Look v, int w, int h)
        {
            if (b.k == BK.Row && s.ink.collapse) { Lined(d, s, v, w, h); return; }
            var m = v.sp.m; int px = v.px >> 6, py = v.py >> 6; double ox, oy; if (v.sp.flat) { ox = m.e - Math.Floor(m.e); oy = m.f - Math.Floor(m.f); } else { ox = px * m.a + m.e; oy = py * m.d + m.f; ox -= Math.Floor(ox); oy -= Math.Floor(oy); }
            int x0 = Lu.Round(v.px) - px, y0 = Lu.Round(v.py) - py, x1 = Lu.Round(v.px + w) - px, y1 = Lu.Round(v.py + h) - py; Clothe(d, s, b.el, ox + x0 * m.a, oy + y0 * m.d, ox + x1 * m.a, oy + y1 * m.d, w, h, m.a, m.d);
        }
        /// <summary>A row of a table whose cells share their edges: the lines lie on the edges between the rows.</summary>
        void Lined(Drawn d, Style s, Look v, int w, int h)
        {
            var m = v.sp.m; int px = v.px >> 6, py = v.py >> 6; double ox, oy; if (v.sp.flat) { ox = m.e - Math.Floor(m.e); oy = m.f - Math.Floor(m.f); } else { ox = px * m.a + m.e; oy = py * m.d + m.f; ox -= Math.Floor(ox); oy -= Math.Floor(oy); } double x0 = ox + (Lu.Round(v.px) - px) * m.a, x1 = ox + (Lu.Round(v.px + w) - px) * m.a; uint cur = s.ink.color;
            if (s.bg >> 24 != 0) d.Fill(x0, oy + (Lu.Round(v.py) - py) * m.d, x1, oy + (Lu.Round(v.py + h) - py) * m.d, Col.Pre(s.bg)); void Edge(int y, int t, uint c) { if (t <= 0) return; double a = oy + (Lu.Round(y - t / 2) - py) * m.d; d.Fill(x0, a, x1, a + (t >> 6) * m.d, Col.Pre(c)); } Edge(v.py, s.BT, s.borTC.Get(cur)); Edge(v.py + h, s.BB, s.borBC.Get(cur));
        }
        /// <summary>The ring around something that has the focus of the keyboard.</summary>
        void Outline(Box b)
        {
            var s = b.s; var v = b.view; var m = v.sp.m; if (!s.ink.visible) return; var r = Radii(s, Lu.Round(v.px) * m.a + m.e, Lu.Round(v.py) * m.d + m.f, Lu.Round(v.px + b.w) * m.a + m.e, Lu.Round(v.py + b.h) * m.d + m.f, b.w, b.h, m.a, m.d); double f = s.outOff, w = Math.Max(1, Math.Floor(s.outW)); double X = Math.Floor(r.x0), Y = Math.Floor(r.y0); r = r.Move(-X, -Y); var d = Loose(); Nine(d, Ring, r.Spread((f + w) * m.a, (f + w) * m.d), r.Spread(f * m.a, f * m.d), 0, s.outC.Get(s.ink.color)); Show(d, X + v.sp.mx, Y + v.sp.my, v.clip); loose = d;
        }
        Drawn loose; Drawn Loose() { var d = loose ?? new Drawn(); loose = null; d.Clear(); return d; }

        /// <summary>A dashed or dotted edge that goes around in one line. The browser counts whole pixels of its length to choose the gaps.</summary>
        void Dashes(Drawn d, in RR o, double w, bool dots, uint color)
        {
            uint c = Col.Pre(color); double on = dots ? w : w * (w >= 3 ? 2 : 3), gap = dots ? w : w * (w >= 3 ? 1 : 2); path.Clear(); o.In(w / 2, w / 2, w / 2, w / 2).Into(path); double len = Math.Floor(stroker.Length(path, 1)), n = Math.Floor(len / (on + gap)), g0 = (len - n * on) / n, g1 = (len - (n + 1) * on) / (n + 1); if (n < 1) return; if (pat.Length < 2) pat = new double[8]; pat[0] = on; pat[1] = g1 <= 0 || Math.Abs(g0 - gap) < Math.Abs(g1 - gap) ? g0 : g1; stroker.Dash(path, cuts, pat, 2, 0, 1);
            // straight pieces are rectangles, the corners get small pictures
            static double Q(double y) => Math.Floor(y * 4 + 0.5) / 4; var pt = cuts.pt; int k = 0; for (int i = 0; i < cuts.n;)
            {
                int j = i + 1, e = k + 2; bool line = true; for (; j < cuts.n && cuts.ops[j] != PathData.Op.Move; j++) { var q = cuts.ops[j]; if (q != PathData.Op.Line) line = false; e += q == PathData.Op.Line ? 2 : q == PathData.Op.Quad ? 4 : q == PathData.Op.Conic ? 5 : q == PathData.Op.Cubic ? 6 : 0; } double x0 = pt[k], y0 = pt[k + 1], x1 = pt[e - 2], y1 = pt[e - 1]; if (line && Math.Abs(x1 - x0) < 1e-4) d.Fill(x0 - w / 2, Q(Math.Min(y0, y1)), x0 + w / 2, Q(Math.Max(y0, y1)), c); else if (line && Math.Abs(y1 - y0) < 1e-4) d.Fill(Math.Min(x0, x1), Q(y0 - w / 2), Math.Max(x0, x1), Q(y0 + w / 2), c); else { path.Clear(); path.Part(cuts, i, j, k); Stroke(d, path, w, Cap.Butt, Join.Miter, 4, c); } i = j; k = e;
            }
        }
        readonly Poly flat = new Poly();
        /// <summary>A line in pixels, as a small picture of its own.</summary>
        void Stroke(Drawn d, PathData p, double w, Cap cap, Join join, double miter, uint c)
        {
            stroker.Run(p, rim, w, cap, join, miter, 1); if (!rim.Around(Mat.Id, out double x0, out double y0, out double x1, out double y1)) return; int X = (int)Math.Floor(x0), Y = (int)Math.Floor(y0), W = (int)Math.Ceiling(x1) - X, H = (int)Math.Ceiling(y1) - Y; if (W <= 0 || H <= 0 || W > 2000 || H > 2000) return; var q = new Hash(110); q.Add(W); q.Add(H); q.Add(w); q.Add((int)cap * 8 + (int)join); q.Add(p.Hash()); q.Add(p.pt[0] - X); q.Add(p.pt[1] - Y); var k = q.Done; var t = atlas.Find(k); if (t == null) { Big(ref mA, W * H); scan.Begin(); scan.Add(rim, Mat.Id, X, Y); scan.Sweep(W, H, mA, 0, W, false); t = atlas.Get(W, H, k); t.one = true; Atlas.Put(t, mA, 0, W); } d.Add(t, X, Y, c);
        }

        // ---- pictures and gradients behind things
        readonly Dictionary<string, Tile> pics = new Dictionary<string, Tile>(); readonly Dictionary<string, UiTexture> given = new Dictionary<string, UiTexture>();
        /// <summary>The host hands over a picture. It is found under its whole address and under the name after the last slash.</summary>
        public void SetImage(string url, UiTexture t)
        {
            void Put(string k) { if (t == null) given.Remove(k); else given[k] = t; } Put(url); int i = url.LastIndexOf('/'); if (i >= 0 && !url.StartsWith("data:", StringComparison.Ordinal)) Put(url.Substring(i + 1)); foreach (var x in pics.Values) if (x != null) x.tex = null; pics.Clear(); rows.Clear(); atlas.epoch++; stale = true;
        }
        Tile Picture(string url) { if (url == null) return null; if (pics.TryGetValue(url, out var t)) return t; if (!given.TryGetValue(url, out var x)) { int i = url.LastIndexOf('/'); if (i < 0 || !given.TryGetValue(url.Substring(i + 1), out x)) x = null; } if (x != null) t = new Tile { tex = x, w = x.width, h = x.height }; pics[url] = t; return t; }

        /// <summary>One background picture. area: where it may be seen; at: the box it is measured by; w, h: the true size of that in 1/64.</summary>
        void Paper(Drawn d, in Layer l, in RR area, in RR at, int w, int h, double sx, double sy)
        {
            var g = l.img; double W = at.x1 - at.x0, H = at.y1 - at.y0; if (W <= 0 || H <= 0) return; if (g.kind != Pic.Url) { Shade(d, g, area, at, w, h, sx, sy); return; } var t = Picture(g.url); if (t == null) return; float fw = w / 64f, fh = h / 64f; double iw = t.w, ih = t.h, tw, th;
            if (l.fit != 0) { double k = l.fit == 1 ? Math.Max(fw / iw, fh / ih) : Math.Min(fw / iw, fh / ih); tw = iw * k; th = ih * k; } else { bool ax = !l.sx.Sized, ay = !l.sy.Sized; tw = ax ? iw : l.sx.At(w) / 64.0; th = ay ? ih : l.sy.At(h) / 64.0; if (ax && !ay) tw = iw * th / ih; else if (ay && !ax) th = ih * tw / iw; } if (tw <= 0 || th <= 0) return;
            double px = Lu.F(l.px.Get((float)(fw - tw))) / 64.0, py = Lu.F(l.py.Get((float)(fh - th))) / 64.0, ox = at.x0 + px * sx, oy = at.y0 + py * sy, X = tw * sx, Y = th * sy, ax0 = area.x0, ay0 = area.y0, ax1 = area.x1, ay1 = area.y1; bool rx = (l.rep & 1) != 0, ry = (l.rep & 2) != 0;
            if (px <= 0 && py <= 0 && px + tw >= fw - 0.02 && py + th >= fh - 0.02 && (tw > fw * 1.01 || th > fh * 1.01))
            { // a cell of a sheet
                double u = iw / tw, z = ih / th; Cell(d, t, -px * u, -py * z, fw * u, fh * z, at, area); return;
            }
            if (!rx) { ax0 = Math.Max(ax0, ox); ax1 = Math.Min(ax1, ox + X); } if (!ry) { ay0 = Math.Max(ay0, oy); ay1 = Math.Min(ay1, oy + Y); } if (rx) { ox += Math.Floor((ax0 - ox) / X) * X; } if (ry) { oy += Math.Floor((ay0 - oy) / Y) * Y; } int from = d.n;
            for (double y = oy; y < ay1 - 1e-6; y += Y) for (double x = ox; x < ax1 - 1e-6; x += X) { double a = Math.Max(x, ax0), b = Math.Max(y, ay0), c = Math.Min(x + X, ax1), e = Math.Min(y + Y, ay1); if (c > a && e > b) d.Add(t, a, b, c, e, (a - x) / X * iw, (b - y) / Y * ih, (c - x) / X * iw, (e - y) / Y * ih, Col.White); }
            if (area.Round && t.tex.rgba != null) Corners(d, from, area);
        }
        /// <summary>Takes the round corners out of quads that were already laid down and puts small finished pictures there.</summary>
        void Corners(Drawn d, int from, in RR r)
        {
            int n = d.n - from; if (n <= 0) return; var bag_ = new Q[n]; Array.Copy(d.q, from, bag_, 0, n); d.n = from; Trim(bag_, n, r, (in Q q) => d.Add(q), null);
        }

        // resampled cells of a sheet, kept by place and size
        struct CellAt : IEquatable<CellAt> { public Tile t; public float u, v, a, b, x, y; public int w, h; public bool Equals(CellAt o) => t == o.t && u == o.u && v == o.v && a == o.a && b == o.b && x == o.x && y == o.y && w == o.w && h == o.h; public override bool Equals(object o) => o is CellAt c && Equals(c); public override int GetHashCode() => (((int)(u * 64) * 31 + (int)(v * 64)) * 31 + w) * 31 + h + t.id * 7919; } readonly Dictionary<CellAt, Tile> rows = new Dictionary<CellAt, Tile>();
        /// <summary>Part of a big picture (from u, v, sized sw x sh) at the size of a box. With its pixels at hand it is scaled here the way the browser does it: the whole pixels it touches are halved while they stay larger than wanted, then mixed from four neighbours.</summary>
        void Cell(Drawn d, Tile t, double u, double v, double sw, double sh, in RR at, in RR area)
        {
            int W = (int)Math.Round(at.x1 - at.x0), H = (int)Math.Round(at.y1 - at.y0); double X = Math.Floor(at.x0 + 0.004), Y = Math.Floor(at.y0 + 0.004), fx = Math.Max(0, at.x0 - X), fy = Math.Max(0, at.y0 - Y); if (fx < 0.008) fx = 0; if (fy < 0.008) fy = 0; if (t.tex.rgba == null || W <= 0 || H <= 0 || W > 1024 || H > 1024 || Math.Abs(at.x1 - at.x0 - W) > 1e-3 || Math.Abs(at.y1 - at.y0 - H) > 1e-3) { d.Add(t, at.x0, at.y0, at.x1, at.y1, u, v, u + sw, v + sh, Col.White); return; }
            var k = new CellAt { t = t, u = (float)u, v = (float)v, a = (float)sw, b = (float)sh, x = (float)fx, y = (float)fy, w = W, h = H }; if (!rows.TryGetValue(k, out var r) || r.tex == null && !r.void_)
            {
                int x0 = Math.Max(0, (int)Math.Floor(u + 1e-6)), y0 = Math.Max(0, (int)Math.Floor(v + 1e-6)), w = Math.Min(t.w, (int)Math.Ceiling(u + sw - 1e-6)) - x0, h = Math.Min(t.h, (int)Math.Ceiling(v + sh - 1e-6)) - y0; if (w <= 0 || h <= 0) return; var a = new Pix(w, h); bool any = false; int S = t.tex.width; for (int y = 0; y < h; y++) { Buffer.BlockCopy(t.tex.rgba, ((y0 + y) * S + x0) * 4, a.a, y * w * 4, w * 4); for (int x = 0; x < w && !any; x++) any = a.a[(y * w + x) * 4 + 3] != 0; }
                if (!any) r = new Tile { void_ = true }; else { a = Smaller(a, w * W / sw, h * H / sh); double kx = (double)a.w / w, ky = (double)a.h / h, du = sw * kx / W, dv = sh * ky / H; int nw = fx > 0 ? W + 1 : W, nh = fy > 0 ? H + 1 : H; var p = Pick(a, (u - x0) * kx - fx * du, (v - y0) * ky - fy * dv, du, dv, nw, nh); if (nw > W) for (int y = 0; y < nh; y++) { Pale(p, y * nw, 1 - fx); Pale(p, y * nw + W, fx); } if (nh > H) for (int x = 0; x < nw; x++) { Pale(p, x, 1 - fy); Pale(p, H * nw + x, fy); } r = atlas.Get(nw, nh); Atlas.Put(r, p); } if (rows.Count > 4000) rows.Clear(); rows[k] = r;
            }
            if (r.void_) return; int f = d.n; d.Add(r, X, Y, Col.White); if (area.Round) Corners(d, f, area);
        }
        static void Pale(Pix p, int i, double k) { i *= 4; for (int c = 0; c < 4; c++) p.a[i + c] = (byte)(p.a[i + c] * k + 0.5); }
        /// <summary>A picture made smaller for a wanted size: to the next power of two that is not below it.</summary>
        internal static Pix Smaller(Pix a, double tw, double th)
        {
            int w = a.w, h = a.h, W = Math.Max(1, (int)Math.Floor(tw + 0.5)), H = Math.Max(1, (int)Math.Floor(th + 0.5)), n = 0; while (w >= (long)W << n + 1 && h >= (long)H << n + 1) n++; if (n == 0) return a; W = w + (1 << n) - 1 >> n; H = h + (1 << n) - 1 >> n; for (double q = Math.Sqrt((double)W / w * H / h); q <= 0.5 + 1e-9; q *= 2) a = Half(a); if (a.w == W && a.h == H) return a;
            var r = new Pix(W, H); double kx = (double)a.w / W, ky = (double)a.h / H; int s = a.w * 4; for (int y = 0; y < H; y++) { double v = (y + 0.5) * ky - 0.5; int iy = (int)Math.Floor(v); float fy = (float)(v - iy); int y0 = Math.Max(0, Math.Min(a.h - 1, iy)) * s, y1 = Math.Max(0, Math.Min(a.h - 1, iy + 1)) * s; for (int x = 0; x < W; x++) { double u = (x + 0.5) * kx - 0.5; int ix = (int)Math.Floor(u); float fx = (float)(u - ix); int x0 = Math.Max(0, Math.Min(a.w - 1, ix)) * 4, x1 = Math.Max(0, Math.Min(a.w - 1, ix + 1)) * 4; for (int c = 0; c < 4; c++) r.a[(y * W + x) * 4 + c] = (byte)((a.a[y0 + x0 + c] * (1 - fx) + a.a[y0 + x1 + c] * fx) * (1 - fy) + (a.a[y1 + x0 + c] * (1 - fx) + a.a[y1 + x1 + c] * fx) * fy + 0.5f); } } return r;
        }
        /// <summary>Reads a picture from u, v on in steps, mixing four neighbours in sixteenths.</summary>
        internal static Pix Pick(Pix a, double u, double v, double du, double dv, int W, int H)
        {
            var r = new Pix(W, H); int s = a.w * 4; var p = a.a; for (int y = 0; y < H; y++) { double q = v + (y + 0.5) * dv - 0.5; int iy = (int)Math.Floor(q + 1e-7), fy = (int)((q + 1e-7 - iy) * 16), y0 = Math.Max(0, Math.Min(a.h - 1, iy)) * s, y1 = Math.Max(0, Math.Min(a.h - 1, iy + 1)) * s; for (int x = 0; x < W; x++) { q = u + (x + 0.5) * du - 0.5; int ix = (int)Math.Floor(q + 1e-7), fx = (int)((q + 1e-7 - ix) * 16), x0 = Math.Max(0, Math.Min(a.w - 1, ix)) * 4, x1 = Math.Max(0, Math.Min(a.w - 1, ix + 1)) * 4, xy = fx * fy, k = 256 - 16 * fx - 16 * fy + xy, l = 16 * fx - xy, m = 16 * fy - xy, o = (y * W + x) * 4; for (int c = 0; c < 4; c++) r.a[o + c] = (byte)(p[y0 + x0 + c] * k + p[y0 + x1 + c] * l + p[y1 + x0 + c] * m + p[y1 + x1 + c] * xy >> 8); } } return r;
        }
        /// <summary>Half as large. An odd count of pixels is mixed in threes.</summary>
        internal static Pix Half(Pix a)
        {
            int w = Math.Max(1, a.w / 2), h = Math.Max(1, a.h / 2), s = a.w * 4; bool ox = (a.w & 1) != 0 && a.w > 1, oy = (a.h & 1) != 0 && a.h > 1; int nx = a.w == 1 ? 1 : ox ? 3 : 2, ny = a.h == 1 ? 1 : oy ? 3 : 2, sh = (nx == 1 ? 0 : nx - 1) + (ny == 1 ? 0 : ny - 1); var r = new Pix(w, h); var p = a.a;
            if (nx == 2 && ny == 2) { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * 2 * s + x * 8, o = (y * w + x) * 4; for (int c = 0; c < 4; c++) r.a[o + c] = (byte)(p[i + c] + p[i + c + 4] + p[i + c + s] + p[i + c + s + 4] >> 2); } return r; }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * 2 * s + x * 8, o = (y * w + x) * 4; for (int c = 0; c < 4; c++) { int q = 0; for (int j = 0; j < ny; j++) for (int g = 0; g < nx; g++) q += p[i + j * s + g * 4 + c] * (g == 1 && nx == 3 ? 2 : 1) * (j == 1 && ny == 3 ? 2 : 1); r.a[o + c] = (byte)(q >> sh); } } return r;
        }

        /// <summary>Colours along a line, premultiplied between the stops as style sheets want it.</summary>
        sealed class Ramp
        {
            public int n; public double[] at = new double[8]; public float[] c = new float[32]; public bool plain; // plain: mixed before the opacity is multiplied in (svg)
            public void Add(double t, uint col) { if (n == at.Length) { Array.Resize(ref at, n * 2); Array.Resize(ref c, n * 8); } at[n] = n > 0 ? Math.Max(t, at[n - 1]) : t; float a = (col >> 24) / 255f, k = plain ? 1 : a; c[n * 4] = (col & 255) / 255f * k; c[n * 4 + 1] = (col >> 8 & 255) / 255f * k; c[n * 4 + 2] = (col >> 16 & 255) / 255f * k; c[n * 4 + 3] = a; n++; }
            public uint At(double t)
            {
                int i = 0; while (i < n && at[i] <= t) i++; float r, g, b, a; if (i == 0) { r = c[0]; g = c[1]; b = c[2]; a = c[3]; } else if (i == n) { int q = (n - 1) * 4; r = c[q]; g = c[q + 1]; b = c[q + 2]; a = c[q + 3]; } else { float k = (float)((t - at[i - 1]) / (at[i] - at[i - 1])); int p = (i - 1) * 4, q = i * 4; r = c[p] + (c[q] - c[p]) * k; g = c[p + 1] + (c[q + 1] - c[p + 1]) * k; b = c[p + 2] + (c[q + 2] - c[p + 2]) * k; a = c[p + 3] + (c[q + 3] - c[p + 3]) * k; }
                if (plain) { r *= a; g *= a; b *= a; } return (uint)(r * 255 + 0.5f) | (uint)(g * 255 + 0.5f) << 8 | (uint)(b * 255 + 0.5f) << 16 | (uint)(a * 255 + 0.5f) << 24;
            }
            public void Tell(ref Hash h) { h.Add(plain); for (int i = 0; i < n; i++) { h.Add(at[i]); for (int k = 0; k < 4; k++) h.Add((double)c[i * 4 + k]); } }
        }
        /// <summary>The stops of a gradient on a line of the given length.</summary>
        static Ramp Stops(Image g, double len)
        {
            int n = g.col.Length; var t = new double[n]; for (int i = 0; i < n; i++) t[i] = g.has[i] ? g.at[i].Get((float)len) / (len == 0 ? 1 : len) : double.NaN; if (double.IsNaN(t[0])) t[0] = 0; if (double.IsNaN(t[n - 1])) t[n - 1] = 1; double hi = t[0]; for (int i = 1; i < n; i++) if (!double.IsNaN(t[i])) { if (t[i] < hi) t[i] = hi; hi = t[i]; } for (int i = 1; i < n; i++) if (double.IsNaN(t[i])) { int j = i; while (double.IsNaN(t[j])) j++; for (int k = i; k < j; k++) t[k] = t[i - 1] + (t[j] - t[i - 1]) * (k - i + 1) / (j - i + 1); i = j; } var r = new Ramp(); for (int i = 0; i < n; i++) r.Add(t[i], g.col[i]); return r;
        }
        /// <summary>Start point and step of a straight gradient over a box: t = (x - sx) * kx + (y - sy) * ky.</summary>
        static double Slope(Image g, double W, double H, out double sx, out double sy, out double kx, out double ky)
        {
            double a = g.angle * Math.PI / 180, dx = Math.Sin(a), dy = -Math.Cos(a); if (g.toX != 0 && g.toY != 0) { dx = g.toX * H; dy = g.toY * W; double q = Math.Sqrt(dx * dx + dy * dy); dx /= q; dy /= q; } else if (g.toX != 0 || g.toY != 0) { dx = g.toX; dy = g.toY; } if (Math.Abs(dx) < 1e-9) dx = 0; if (Math.Abs(dy) < 1e-9) dy = 0;
            double len = Math.Abs(W * dx) + Math.Abs(H * dy); sx = W / 2 - dx * len / 2; sy = H / 2 - dy * len / 2; kx = len == 0 ? 0 : dx / len; ky = len == 0 ? 0 : dy / len; return len;
        }
        void Shade(Drawn d, Image g, in RR area, in RR at, int w, int h, double sx, double sy)
        {
            double W = (at.x1 - at.x0) / sx, H = (at.y1 - at.y0) / sy; int x0 = (int)Math.Floor(area.x0 + 1e-4), y0 = (int)Math.Floor(area.y0 + 1e-4), iw = (int)Math.Ceiling(area.x1 - 1e-4) - x0, ih = (int)Math.Ceiling(area.y1 - 1e-4) - y0; if (iw <= 0 || ih <= 0) return; double ax = at.x0 - x0, ay = at.y0 - y0; if (g.kind == Pic.Linear)
            {
                double len = Slope(g, W, H, out double px, out double py, out double kx, out double ky); var r = Stops(g, len); bool sharp = area.x0 == x0 && area.y0 == y0 && area.x1 == x0 + iw && area.y1 == y0 + ih; if (!area.Round && sharp && (kx == 0 || ky == 0))
                { // one row or one column is enough
                    int n = kx == 0 ? ih : iw, step = 1; while (n / step > Atlas.Size - 2) step *= 2; int k = (n + step - 1) / step; var q = new Hash(kx == 0 ? 121 : 120); q.Add(n); q.Add(kx); q.Add(ky); q.Add(ax); q.Add(ay); q.Add(px); q.Add(py); q.Add(sx); q.Add(sy); r.Tell(ref q); var key = q.Done; var t = atlas.Find(key); if (t == null) { var p = kx == 0 ? new Pix(1, k) : new Pix(k, 1); for (int i = 0; i < k; i++) { double z = (i + 0.5) * step; Set(p.a, i * 4, r.At(kx == 0 ? ((z - ay) / sy - py) * ky : ((z - ax) / sx - px) * kx)); } t = kx == 0 && k > 300 ? atlas.Own(1, k, key) : atlas.Get(p.w, p.h, key); Atlas.Put(t, p); }
                    if (kx == 0) d.Add(t, x0, y0, x0 + iw, y0 + ih, 0.5, 0, 0.5, (double)n / step, Col.White); else d.Add(t, x0, y0, x0 + iw, y0 + ih, 0, 0.5, (double)n / step, 0.5, Col.White); return;
                }
                Whole(d, area, x0, y0, iw, ih, 122, (ref Hash q) => { q.Add(kx); q.Add(ky); q.Add(px); q.Add(py); q.Add(ax); q.Add(ay); q.Add(sx); q.Add(sy); r.Tell(ref q); }, (x, y) => r.At(((x - ax) / sx - px) * kx + ((y - ay) / sy - py) * ky)); return;
            }
            double cx = g.cx.Get((float)W), cy = g.cy.Get((float)H), rx = Math.Max(cx, W - cx), ry = Math.Max(cy, H - cy); if (g.size == "circle") rx = ry = Math.Sqrt(rx * rx + ry * ry); else if (g.size == "closest-side") rx = ry = Math.Min(Math.Min(cx, W - cx), Math.Min(cy, H - cy)); else { rx *= Math.Sqrt(2); ry *= Math.Sqrt(2); } var z0 = Stops(g, rx);
            Whole(d, area, x0, y0, iw, ih, 123, (ref Hash q) => { q.Add(cx); q.Add(cy); q.Add(rx); q.Add(ry); q.Add(ax); q.Add(ay); q.Add(sx); q.Add(sy); z0.Tell(ref q); }, (x, y) => { double u = ((x - ax) / sx - cx) / rx, v = ((y - ay) / sy - cy) / ry; return z0.At(Math.Sqrt(u * u + v * v)); });
        }
        delegate void Teller(ref Hash h); static void Set(byte[] a, int o, uint c) { a[o] = (byte)c; a[o + 1] = (byte)(c >> 8); a[o + 2] = (byte)(c >> 16); a[o + 3] = (byte)(c >> 24); }
        /// <summary>A small area worked out pixel by pixel.</summary>
        void Whole(Drawn d, in RR area, int x0, int y0, int w, int h, int kind, Teller tell, Func<double, double, uint> at)
        {
            int step = 1; while (w / step * (long)(h / step) > 300000) step *= 2; int W = (w + step - 1) / step, H = (h + step - 1) / step; var o = area.Move(-x0, -y0); var q = new Hash(kind); tell(ref q); o.Tell(ref q); q.Add(w); q.Add(h); var key = q.Done; var t = atlas.Find(key); if (t == null) { var p = new Pix(W, H); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Set(p.a, (y * W + x) * 4, at((x + 0.5) * step, (y + 0.5) * step)); if (step == 1 && (o.Round || o.x0 != 0 || o.y0 != 0 || o.x1 != w || o.y1 != h)) { Big(ref mA, w * h); Cover(o, 0, 0, w, h, mA); p.Cut(mA, 0, w); } t = atlas.Get(W, H, key); Atlas.Put(t, p); } d.Add(t, x0, y0, x0 + w, y0 + h, 0, 0, (double)w / step, (double)h / step, Col.White);
        }

        // ---- letters
        sealed class Letter { public Tile t; public int x, y; } readonly Dictionary<Key, Letter> letters = new Dictionary<Key, Letter>();
        /// <summary>A letter ready to be laid down: at a quarter of a pixel, for a colour of a certain brightness, or as its blurred shadow, or as the outline of a pen.</summary>
        Letter Get(FontInst f, int face, int g, int sub, int lum, double sigma, double width = 0)
        {
            var k = new Key { a = (ulong)(uint)f.id << 32 | (ulong)(uint)(g << 8 | sub << 4 | lum), b = (ulong)(uint)face << 56 ^ (ulong)BitConverter.DoubleToInt64Bits(sigma + width * 1024) }; if (letters.TryGetValue(k, out var l) && (l.t == null || l.t.tex != null)) return l; l = new Letter(); if (letters.Count > 20000) letters.Clear(); letters[k] = l;
            if (width > 0) { Outlined(l, f, face, g, sub, lum, width); return l; } var m = doc.fonts.Draw(f.set[face], g, f.size, sub, f.oblique); if (m.w == 0) return l; bool soft = !Blur.None(sigma); if (!soft) { l.t = atlas.Get(m.w, m.h); l.t.one = true; Atlas.Put(l.t, m.a, FontBook.Curve(lum)); l.x = m.x; l.y = m.y; return l; }
            int r = Blur.Reach(sigma), w = m.w + 2 * r, h = m.h + 2 * r; Big(ref mA, w * h); Array.Clear(mA, 0, w * h); for (int y = 0; y < m.h; y++) Buffer.BlockCopy(m.a, y * m.w, mA, (y + r) * w + r, m.w); Blur.Run(mA, w, h, sigma); l.t = atlas.Get(w, h); l.t.one = true; Atlas.Put(l.t, mA, 0, w); l.x = m.x - r; l.y = m.y - r; return l;
        }
        void Outlined(Letter l, FontInst f, int face, int g, int sub, int lum, double width)
        {
            path.Clear(); f.set[face].AddTo(path, g, f.size, 0, 0, f.oblique ? 0.25 : 0); stroker.Run(path, rim, width, Cap.Butt, Join.Round, 10, 1); var at = Mat.Move(sub * 0.25, 0); if (!rim.Around(at, out double x0, out double y0, out double x1, out double y1)) return; int X = (int)Math.Floor(x0), Y = (int)Math.Floor(y0), W = (int)Math.Ceiling(x1) - X, H = (int)Math.Ceiling(y1) - Y; Big(ref mA, W * H); scan.Begin(); scan.Add(rim, at, X, Y); scan.Sweep(W, H, mA, 0, W, false); l.t = atlas.Get(W, H); l.t.one = true; var c = FontBook.Curve(lum); for (int i = W * H - 1; i >= 0; i--) mA[i] = c[mA[i]]; Atlas.Put(l.t, mA, 0, W); l.x = X; l.y = Y;
        }
        /// <summary>Lays letters down. X: place of the pen for x = 0 of the run, y: whole pixel of the base line.</summary>
        void Type(Drawn d, Run r, int a, int e, double X, int y, uint color, in Shadow[] shadow, double fade)
        {
            var f = r.font; float x0 = (float)X, off = r.x[a]; int lum = FontBook.Bright(color); uint c = Col.Fade(Col.Pre(color), fade); for (int s = shadow.Length - 1; s >= 0; s--) { ref var q = ref shadow[s]; uint k = Col.Fade(Col.Pre(q.color), fade); if (k == 0) continue; double sig = q.blur / 2; bool soft = !Blur.None(sig); if (!soft) sig = 0; int dy = (int)Math.Floor(q.y + 0.5), sl = soft ? 0 : FontBook.Bright(q.color); for (int i = a; i < e; i++) Lay(d, f, r, i, x0 + (r.x[i] - off) + q.x, y + dy, sl, sig, k); }
            if (c != 0) for (int i = a; i < e; i++) Lay(d, f, r, i, x0 + (r.x[i] - off), y, lum, 0, c);
        }
        void Lay(Drawn d, FontInst f, Run r, int i, float X, int y, int lum, double sigma, uint c)
        {
            if (r.f[i] == 255 || r.g[i] == 0 && false) return; float p = X + 0.125f; int ix = (int)Math.Floor(p), sub = (int)((p - ix) * 4); if (sub > 3) sub = 3; var l = Get(f, r.f[i], r.g[i], sub, lum, sigma); if (l.t != null) d.Add(l.t, ix + l.x, y + l.y, c, true);
        }

        /// <summary>The lines of a box: letters and the pieces of boxes that stand in them.</summary>
        void Write(Box b, Look v, Lines ln)
        {
            var d = (Drawn)ln.drawn; if (d == null) { d = new Drawn(); ln.drawn = d; } if (draw && !Good(d, ln, v.ksp, v.kx, v.ky, b.w, b.h)) { d.epoch = atlas.epoch; Letters(d, b, v, ln); }
            if (draw) { Corner(v.ksp, v.kx, v.ky, out double x, out double y); Show(d, x, y, v.kclip); }
            for (int i = 0; i < ln.fn; i++)
            { // inline boxes, and text that stands out of its box, can be under the pointer
                ref var f = ref ln.f[i]; if (f.k == 1) Spots(null, f.b.el, Exact(v.ksp, v.kx + f.x, v.ky + f.y, v.kx + f.x + f.w, v.ky + f.y + f.h).And(v.khit)); else if (f.k == 0 && f.b.up != null && (f.x < 0 || f.y < 0 || f.x + f.w > b.w || f.y + f.h > b.h)) Spots(null, Holder(f.b), Area(v.ksp, v.kx + f.x, v.ky + f.y, v.kx + f.x + f.w, v.ky + f.y + f.h).And(v.khit));
            }
        }
        static Element Holder(Box t) { t = t.up; while (t.anon) t = t.up; return t.el; }
        void Letters(Drawn d, Box b, Look v, Lines ln)
        {
            var m = v.ksp.m; int px = v.kx >> 6, py = v.ky >> 6; double ox, oy; if (v.ksp.flat) { ox = m.e - Math.Floor(m.e); oy = m.f - Math.Floor(m.f); } else { ox = px * m.a + m.e; oy = py * m.d + m.f; ox -= Math.Floor(ox); oy -= Math.Floor(oy); } double fx = (v.kx & 63) / 64.0, fy = (v.ky & 63) / 64.0;
            for (int i = 0; i < ln.fn; i++)
            {
                ref var f = ref ln.f[i]; if (f.k == 3) continue; var s = f.b.s; double op = 1; for (var q = f.k == 1 ? f.b : f.b.up; q != null && q != b && q.inline; q = q.up) op *= q.s.opacity; if (!s.ink.visible || op <= 0) continue;
                if (f.k == 1)
                {
                    if (s.bg >> 24 == 0 && s.layers.Length == 0 && s.shadow.Length == 0 && s.BT + s.BR + s.BB + s.BL == 0) continue; int X0 = (v.kx & 63) + f.x, Y0 = (v.ky & 63) + f.y; int from = d.n; Clothe(d, s, f.b.el, ox + Lu.Round(X0) * m.a, oy + Lu.Round(Y0) * m.d, ox + Lu.Round(X0 + f.w) * m.a, oy + Lu.Round(Y0 + f.h) * m.d, f.w, f.h, m.a, m.d, f.start, f.end); if (op < 1) for (int j = from; j < d.n; j++) d.q[j].c = Col.Fade(d.q[j].c, op); continue;
                }
                ref var t = ref ln.it[f.it]; var r = t.r; var font = r.font; double x = fx + f.x / 64.0, y = Math.Floor(fy + f.y / 64.0 + 0.5) + font.ascent; int a = f.a - t.a, e = f.e - t.a; if (m.a == 1 && m.d == 1 || v.ksp.turned) Type(d, r, a, e, ox + x, (int)Math.Floor(oy + y + 0.5), s.ink.color, s.ink.shadow, op);
                else { var big = FontInst.Exact(font, (float)(font.size * m.d)); var z = big.Piece(ln.t.Substring(f.a, f.e - f.a), s.ink.spacing * (float)m.a); var sh = s.ink.shadow; if (sh.Length > 0) { sh = (Shadow[])sh.Clone(); for (int j = 0; j < sh.Length; j++) { sh[j].x *= (float)m.a; sh[j].y *= (float)m.d; sh[j].blur *= (float)m.d; } } Type(d, z, 0, z.n, ox + x * m.a, (int)Math.Floor(oy + y * m.d + 0.5), s.ink.color, sh, op); }
                byte deco = 0; for (var q = f.b.up; q != null; q = q.up) { if (!q.anon) deco |= q.s.deco; if (q == b) break; } if (deco != 0) { double wide = Math.Max(1, Math.Round(font.size * 0.05)), Y = Math.Floor(oy + y * m.d + 0.5); if ((deco & 1) != 0) d.Fill(ox + x * m.a, Y + Math.Max(1, Math.Round(font.size * 0.1)), ox + (x + f.w / 64.0) * m.a, Y + Math.Max(1, Math.Round(font.size * 0.1)) + wide, Col.Pre(s.ink.color)); if ((deco & 2) != 0) { double z = Y - Math.Round(font.size * 0.29); d.Fill(ox + x * m.a, z, ox + (x + f.w / 64.0) * m.a, z + wide, Col.Pre(s.ink.color)); } }
            }
        }
    }
}
