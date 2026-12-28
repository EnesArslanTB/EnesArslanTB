// Puts the picture together: walks through the boxes in the order the browser paints them, cuts at the clips, keeps what was drawn, and knows afterwards what lies under the pointer.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    /// <summary>A rectangle on the screen.</summary>
    internal struct Rect
    {
        public float x0, y0, x1, y1; public Rect(float a, float b, float c, float d) { x0 = a; y0 = b; x1 = c; y1 = d; }
        public Rect And(in Rect o) => new Rect(Math.Max(x0, o.x0), Math.Max(y0, o.y0), Math.Min(x1, o.x1), Math.Min(y1, o.y1)); public bool Empty => x1 <= x0 || y1 <= y0; public bool Has(double x, double y) => x >= x0 && x < x1 && y >= y0 && y < y1;
    }
    /// <summary>Where a group of boxes under one transform lies. mx, my: a part of a pixel by which things in motion are pushed as a whole instead of being drawn anew.</summary>
    internal sealed class Space { public Mat m; public float mx, my; public bool flat, turned; }
    /// <summary>What the last walk found out about a box. px, py: its corner in 1/64 pixel within the space; k…: the same for what is in it.</summary>
    internal sealed class Look { public int at, px, py, kx, ky; public Space sp, ksp; public Rect clip, kclip, hit, khit; public Kept kept; } // hit, khit: the clips without rounding, for the pointer
    /// <summary>The finished pictures of a group (filter, opacity, round corners) and what they were made from.</summary>
    internal sealed class Kept { public Key key; public Tile tile, shade; public bool plain; public byte[] alpha; public int w, h; public readonly Tile[] corner = new Tile[4]; public readonly Key[] keys = new Key[4]; }

    /// <summary>Quads of one thing, kept until it looks different. Places count from a whole pixel.</summary>
    internal sealed class Drawn
    {
        public Q[] q = new Q[2]; public int n, w, h, fx, fy, epoch; public bool stale = true; public object of; public double sx, sy, fe, ff;
        public void Clear() { n = 0; }
        public void Add(in Q x) { if (n == q.Length) Array.Resize(ref q, n * 2); q[n++] = x; }
        public void Add(Tile t, double x0, double y0, double x1, double y1, double u0, double v0, double u1, double v1, uint c, bool glyph = false) { if (n == q.Length) Array.Resize(ref q, n * 2); ref var a = ref q[n++]; a.t = t; a.x0 = (float)x0; a.y0 = (float)y0; a.x1 = (float)x1; a.y1 = (float)y1; a.u0 = (float)u0; a.v0 = (float)v0; a.u1 = (float)u1; a.v1 = (float)v1; a.c = c; a.glyph = glyph; }
        /// <summary>A whole tile at its own size.</summary>
        public void Add(Tile t, double x, double y, uint c, bool glyph = false) { if (t.w > 0) Add(t, x, y, x + t.w, y + t.h, 0, 0, t.w, t.h, c, glyph); }
        /// <summary>A plain rectangle; edges between pixels are softened.</summary>
        public void Fill(double x0, double y0, double x1, double y1, uint c)
        {
            if (c == 0 || x1 <= x0 || y1 <= y0) return; double a = Math.Floor(x0 + 1 / 512.0), b = Math.Floor(y0 + 1 / 512.0), e = Math.Ceiling(x1 - 1 / 512.0), f = Math.Ceiling(y1 - 1 / 512.0), l = x0 - a, t = y0 - b, r = e - x1, o = f - y1; if (l < 1 / 256.0) l = 0; if (t < 1 / 256.0) t = 0; if (r < 1 / 256.0) r = 0; if (o < 1 / 256.0) o = 0; if (l + t + r + o == 0) { Add(null, a, b, e, f, 0, 0, 0, 0, c); return; }
            double[] xs = { a, a + (l > 0 ? 1 : 0), e - (r > 0 ? 1 : 0), e }, ys = { b, b + (t > 0 ? 1 : 0), f - (o > 0 ? 1 : 0), f }; double Cov(double p0, double p1, double lo, double hi) => Math.Max(0, Math.Min(p1, hi) - Math.Max(p0, lo)) / (p1 - p0); if (xs[2] < xs[1]) xs[2] = xs[1]; if (ys[2] < ys[1]) ys[2] = ys[1]; if (e - a == 1) { xs[1] = a; xs[2] = e; } if (f - b == 1) { ys[1] = b; ys[2] = f; }
            for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) if (xs[i + 1] > xs[i] && ys[j + 1] > ys[j]) { uint k = Col.Fade(c, Cov(xs[i], xs[i + 1], x0, x1) * Cov(ys[j], ys[j + 1], y0, y1)); if (k != 0) Add(null, xs[i], ys[j], xs[i + 1], ys[j + 1], 0, 0, 0, 0, k); }
        }
    }

    internal static class Col
    {
        static uint D(uint v) { v += 128; return v + (v >> 8) >> 8; }
        /// <summary>From a colour with separate opacity to one that is multiplied with it.</summary>
        public static uint Pre(uint c) { uint a = c >> 24; if (a == 255) return c; if (a == 0) return 0; return D((c & 255) * a) | D((c >> 8 & 255) * a) << 8 | D((c >> 16 & 255) * a) << 16 | a << 24; }
        public static uint Fade(uint c, double o) { if (o >= 1) return c; if (o <= 0) return 0; uint k = (uint)(o * 65536 + 0.5); uint F(uint v) => v * k + 32768 >> 16; return F(c & 255) | F(c >> 8 & 255) << 8 | F(c >> 16 & 255) << 16 | F(c >> 24) << 24; }
        public const uint White = 0xffffffff;
    }

    internal sealed partial class Painter
    {
        readonly Document doc; readonly Atlas atlas = new Atlas(); readonly UiFrame frame = new UiFrame(); bool old = true, lost = true; public Painter(Document d) { doc = d; }
        /// <summary>True: the picture has to be put together again.</summary>
        public bool stale { get => old; set { if (value) old = lost = true; } }
        internal Atlas Pages => atlas; public UiFrame Last => frame; public int quads => frame.vertexCount / 4;

        // ---- what others tell
        /// <summary>A box looks different.</summary>
        public void Stale(Box b)
        {
            old = lost = true; while (b.Textual && b.up != null) b = b.up; if (b.drawn != null) b.drawn.stale = true; Fresh(b);
        }
        static void Fresh(Box b) { if (b.lines != null) b.lines.drawn = null; foreach (var q in b.kids) if (q.anon) { if (q.drawn != null) q.drawn.stale = true; Fresh(q); } }
        /// <summary>A box is somewhere else or shines through more or less.</summary>
        public void Moved(Box b) { old = lost = true; }

        // ---- transforms
        /// <summary>The transform of a box in its own coordinates: around its origin point.</summary>
        public static Mat Matrix(Box b) => Matrix(b, b.s);
        public static Mat Matrix(Box b, Style s)
        {
            double w = b.w / 64.0, h = b.h / 64.0, ox = s.ox.Get(b.w / 64f), oy = s.oy.Get(b.h / 64f); var m = new Mat(1, 0, 0, 1, ox, oy); foreach (var t in s.transform) m = m.Of(One(t, w, h)); return m.Of(Mat.Move(-ox, -oy));
        }
        static Mat One(in Tf t, double w, double h) { switch (t.op) { case TOp.Move: return new Mat(1, 0, 0, 1, t.x.Get((float)w), t.y.Get((float)h)); case TOp.Scale: return new Mat(t.a, 0, 0, t.b, 0, 0); case TOp.Turn: return Mat.Turn(t.a * Math.PI / 180); case TOp.SkewX: return new Mat(1, 0, Math.Tan(t.a * Math.PI / 180), 1, 0, 0); case TOp.SkewY: return new Mat(1, Math.Tan(t.a * Math.PI / 180), 0, 1, 0, 0); default: return t.m != null ? new Mat(t.m[0], t.m[1], t.m[2], t.m[3], t.m[4], t.m[5]) : new Mat(1, 0, 0, 1, 0, 0); } }

        // ---- one walk
        int pass; bool draw; float op; Rect window; readonly List<Space> spaces = new List<Space>(); int spaceN; Space Room() { if (spaceN == spaces.Count) spaces.Add(new Space()); var s = spaces[spaceN++]; s.mx = s.my = 0; s.turned = false; return s; }
        struct Spot { public Box b; public Element e; public Rect r; } Spot[] spots = new Spot[256]; int spotN; struct BarAt { public Box b; public Rect r; } readonly List<BarAt> bars = new List<BarAt>();
        void Spots(Box b, Element e, in Rect r) { if (r.Empty) return; if (spotN == spots.Length) Array.Resize(ref spots, spotN * 2); spots[spotN].b = b; spots[spotN].e = e; spots[spotN++].r = r; }

        /// <summary>The picture. Nothing new: the same object with the same version.</summary>
        public UiFrame Render() { if (old) { Walk(true); old = false; frame.version++; } return frame; }
        void Walk(bool on)
        {
            pass++; draw = on; spotN = spaceN = 0; bars.Clear(); window = new Rect(0, 0, (float)doc.width, (float)doc.height); lost = false; if (on) { atlas.now++; frame.vertexCount = frame.indexCount = frame.batchCount = 0; cur = null; bag = null; op = 1; }
            var r = doc.flow.root; if (r == null) return; var s = Room(); s.m = Mat.Id; s.flat = true; Layer(r, null); if (on && frame.batchCount > 0) { ref var b = ref frame.batches[frame.batchCount - 1]; b.count = frame.vertexCount / 4 * 6 - b.first; frame.indexCount = frame.vertexCount / 4 * 6; }
        }

        /// <summary>Works out where a box lies; the host has been seen before.</summary>
        Look View(Box b)
        {
            var v = b.view ??= new Look(); if (v.at == pass) return v; v.at = pass; var h = b.host; if (h == null || h == b) { v.px = b.x; v.py = b.y; v.sp = spaces[0]; v.clip = v.hit = window; } else { var u = View(h); v.px = u.kx + b.x; v.py = u.ky + b.y; v.sp = u.ksp; v.clip = u.kclip; v.hit = u.khit; }
            if (b.anon) { v.kx = v.px; v.ky = v.py; v.ksp = v.sp; v.kclip = v.clip; v.khit = v.hit; return v; }
            var s = b.s; if (s.transform.Length > 0 && !b.inline)
            {
                var m = Matrix(b); var p = v.sp; var q = Room(); int rx = Lu.Round(v.px), ry = Lu.Round(v.py); bool only = m.OnlyMoves; q.m = p.m.Of(Mat.Move(rx, ry)).Of(m); q.flat = p.flat && only; q.turned = q.m.b != 0 || q.m.c != 0; q.mx = p.mx; q.my = p.my; v.px = only ? v.px - rx * 64 : 0; v.py = only ? v.py - ry * 64 : 0; v.sp = q;
                if (q.flat && Moving(b.el, P.Transform)) { double e = Math.Floor(q.m.e + 1e-6), f = Math.Floor(q.m.f + 1e-6); q.mx += (float)(q.m.e - e); q.my += (float)(q.m.f - f); q.m.e = e; q.m.f = f; if (q.mx >= 1) { q.mx -= 1; q.m.e += 1; } if (q.my >= 1) { q.my -= 1; q.m.f += 1; } }
            }
            v.kx = v.px; v.ky = v.py; v.ksp = v.sp; v.kclip = v.clip; v.khit = v.hit; if (s.Clips && !b.inline) { v.khit = v.hit.And(Exact(v.sp, v.px + b.bl, v.py + b.bt, v.px + b.w - b.br - b.sbw, v.py + b.h - b.bb - b.sbh)); var r = Area(v.sp, v.px + b.bl, v.py + b.bt, v.px + b.w - b.br - b.sbw, v.py + b.h - b.bb - b.sbh); r.x0 = (float)Math.Round(r.x0); r.y0 = (float)Math.Round(r.y0); r.x1 = (float)Math.Round(r.x1); r.y1 = (float)Math.Round(r.y1); v.kclip = v.clip.And(r); v.kx -= (int)(b.el.left * 64); v.ky -= (int)(b.el.top * 64); }
            return v;
        }
        /// <summary>From places in a space to the screen, on whole pixels of the space.</summary>
        static Rect Area(Space s, int x0, int y0, int x1, int y1)
        {
            double a = Lu.Round(x0), b = Lu.Round(y0), c = Lu.Round(x1), d = Lu.Round(y1); if (!s.turned) return new Rect((float)(a * s.m.a + s.m.e + s.mx), (float)(b * s.m.d + s.m.f + s.my), (float)(c * s.m.a + s.m.e + s.mx), (float)(d * s.m.d + s.m.f + s.my));
            var r = new Rect(1e9f, 1e9f, -1e9f, -1e9f); for (int i = 0; i < 4; i++) { s.m.Map((i & 1) != 0 ? c : a, i > 1 ? d : b, out double X, out double Y); r.x0 = Math.Min(r.x0, (float)X); r.x1 = Math.Max(r.x1, (float)X); r.y0 = Math.Min(r.y0, (float)Y); r.y1 = Math.Max(r.y1, (float)Y); } return r;
        }
        /// <summary>The same without rounding.</summary>
        static Rect Exact(Space s, int x0, int y0, int x1, int y1)
        {
            double a = x0 / 64.0, b = y0 / 64.0, c = x1 / 64.0, d = y1 / 64.0; if (!s.turned) return new Rect((float)(a * s.m.a + s.m.e + s.mx), (float)(b * s.m.d + s.m.f + s.my), (float)(c * s.m.a + s.m.e + s.mx), (float)(d * s.m.d + s.m.f + s.my)); return Area(s, x0, y0, x1, y1);
        }
        static bool Moving(Element e, P p) { var m = e?.motion; if (m == null || !m.busy) return false; foreach (var t in m.tr) if (t.p == p) return true; return m.an.Count > 0; }
        static bool Coloured(Element e) { var m = e?.motion; if (m == null || !m.busy) return false; foreach (var t in m.tr) if (t.p == P.BgColor || t.p == P.BoxShadow) return true; return false; }

        readonly Stack<List<Box>> lists = new Stack<List<Box>>(); List<Box> Take() => lists.Count > 0 ? lists.Pop() : new List<Box>(); void Give(List<Box> l) { l.Clear(); lists.Push(l); } readonly List<Box> rings = new List<Box>();
        static bool Apart(Box q) => !q.anon && !q.inline && (q.s.pos != Pos.Static || q.s.Stack);

        /// <summary>A box that is painted as one: itself, what stands in it, then what is placed freely in it. top: boxes with a z-index for a layer further out.</summary>
        void Layer(Box b, List<Box> top)
        {
            var s = b.s; var v = View(b); bool own = b.host == null || s.Stack; float was = op; bool still = draw; if (s.opacity < 1 && !b.anon) { if (s.opacity <= 0) draw = false; else op *= s.opacity; }
            bool pack = draw && !b.anon && (s.filter.Length > 0 || s.mask != null || (s.opacity < 1 && !Moving(b.el, P.Opacity) && b.kids.Count > 0)); if (pack) { Open(); op = 1; }
            var later = Take(); var high = own ? Take() : top; int r0 = rings.Count; Whole(b, v, later, high); for (int i = r0; i < rings.Count; i++) Outline(rings[i]); rings.RemoveRange(r0, rings.Count - r0); for (int i = 0; i < later.Count; i++) Layer(later[i], later[i].s.Stack ? null : high); Give(later);
            if (own) { if (high.Count > 1) for (int i = 1; i < high.Count; i++) { var q = high[i]; int j = i - 1; while (j >= 0 && high[j].s.z > q.s.z) { high[j + 1] = high[j]; j--; } high[j + 1] = q; } for (int i = 0; i < high.Count; i++) Layer(high[i], null); Give(high); }
            if (pack) Close(b, v, was); op = was; draw = still;
        }
        /// <summary>The box, its backgrounds and its content.</summary>
        void Whole(Box b, Look v, List<Box> later, List<Box> top)
        {
            Own(b, v); bool round = draw && !b.anon && b.s.Clips && Rounded(b.s) && b.kids.Count > 0; if (round) Open(); Behind(b); Front(b, v, later, top); if (round) RoundOff(b, v); if (!b.anon && b.s.outS != Line.None && draw && b.s.outW > 0) rings.Add(b);
        }
        /// <summary>Backgrounds of the blocks that simply stand below each other come before all text.</summary>
        void Behind(Box b) { if (b.k == BK.Flex || b.k == BK.Grid || b.Replaced || b.kids.Count == 0) return; var l = b.kids; for (int i = 0; i < l.Count; i++) { var q = l[i]; if (q.lvl || q.oof || q.Textual || Apart(q) || q.k == BK.Flex && false) continue; if (q.s.Clips) continue; Own(q, View(q)); Behind(q); } }
        void Front(Box b, Look v, List<Box> later, List<Box> top)
        {
            if (b.Replaced) { if (draw && b.s.ink.visible) { if (b.k == BK.Svg) Svg(b, v); else if (b.k == BK.Canvas) Canvas(b, v); else Field(b, v); } return; }
            var ln = b.lines; if (ln != null && ln.rn >= 0 && Lined(b)) { Write(b, v, ln); for (int i = 0; i < ln.it.Length; i++) { ref var t = ref ln.it[i]; if (t.k == 3) Kid(t.b, later, top, true); else if (t.k == 5) Later(t.b, later, top); } return; }
            bool loose = b.k == BK.Flex || b.k == BK.Grid; var l = b.kids; for (int i = 0; i < l.Count; i++) { var q = l[i]; if (q.oof) Later(q, later, top); else Kid(q, later, top, loose || q.s.Clips); }
        }
        void Kid(Box q, List<Box> later, List<Box> top, bool one) { if (Apart(q)) { Later(q, later, top); return; } var v = View(q); if (one) Whole(q, v, later, top); else Front(q, v, later, top); }
        static void Later(Box q, List<Box> later, List<Box> top) { if (q.host == null) return; if (top != null && q.s.z > 0) top.Add(q); else later.Add(q); }
        static bool Lined(Box b) { var l = b.kids; for (int i = 0; i < l.Count; i++) if (l[i].lvl) return true; return false; }

        // ---- out into the frame, or into a bag when a group is being put together
        sealed class Bag { public Q[] q = new Q[32]; public int n; public void Add(in Q x) { if (n == q.Length) Array.Resize(ref q, n * 2); q[n++] = x; } }
        readonly Stack<Bag> bags = new Stack<Bag>(), spare = new Stack<Bag>(); Bag bag; UiTexture cur; float kx, ky;
        void Open() { bags.Push(bag); bag = spare.Count > 0 ? spare.Pop() : new Bag(); bag.n = 0; } Bag Shut() { var g = bag; bag = bags.Pop(); return g; } void Free(Bag g) { for (int i = 0; i < g.n; i++) g.q[i].t = null; g.n = 0; spare.Push(g); }

        void Show(Drawn d, double ox, double oy, in Rect c)
        {
            int n = d.n; if (n == 0 || c.Empty) return; float X = (float)ox, Y = (float)oy; if (bag == null) frame.Room(frame.vertexCount / 4 + n); var q = d.q; for (int i = 0; i < n; i++) Put(q[i], X, Y, c, op);
        }
        /// <summary>One quad: moved, cut, faded, written down.</summary>
        void Put(in Q q, float ox, float oy, in Rect c, float o)
        {
            float x0 = q.x0 + ox, y0 = q.y0 + oy, x1 = q.x1 + ox, y1 = q.y1 + oy; if (x1 <= c.x0 || x0 >= c.x1 || y1 <= c.y0 || y0 >= c.y1) return; float u0 = q.u0, v0 = q.v0, u1 = q.u1, v1 = q.v1; if (x0 < c.x0) { if (u1 != u0) u0 += (u1 - u0) * (c.x0 - x0) / (x1 - x0); x0 = c.x0; } if (x1 > c.x1) { if (u1 != u0) u1 -= (u1 - u0) * (x1 - c.x1) / (x1 - x0); x1 = c.x1; } if (y0 < c.y0) { if (v1 != v0) v0 += (v1 - v0) * (c.y0 - y0) / (y1 - y0); y0 = c.y0; } if (y1 > c.y1) { if (v1 != v0) v1 -= (v1 - v0) * (y1 - c.y1) / (y1 - y0); y1 = c.y1; }
            uint k = o >= 1 ? q.c : Col.Fade(q.c, o); if (k == 0) return; var t = q.t; if (bag != null) { if (bag.n == bag.q.Length) Array.Resize(ref bag.q, bag.n * 2); ref var g = ref bag.q[bag.n++]; g.t = t; g.x0 = x0; g.y0 = y0; g.x1 = x1; g.y1 = y1; g.u0 = u0; g.v0 = v0; g.u1 = u1; g.v1 = v1; g.c = k; g.glyph = q.glyph; if (t != null) t.used = atlas.now; return; }
            if (t == null) { if (cur == null || !white) Use(atlas.Main); u0 = u1 = v0 = v1 = Atlas.White; } else { t.used = atlas.now; if (t.tex != cur) Use(t.tex); u0 = (t.x + u0) * kx; u1 = (t.x + u1) * kx; v0 = (t.y + v0) * ky; v1 = (t.y + v1) * ky; }
            int i = frame.vertexCount; if (i + 4 > frame.vertices.Length) frame.Room(i / 4 + 64); var V = frame.vertices; frame.vertexCount = i + 4; ref var a = ref V[i]; a.x = x0; a.y = y0; a.u = u0; a.v = v0; a.color = k; ref var b = ref V[i + 1]; b.x = x1; b.y = y0; b.u = u1; b.v = v0; b.color = k; ref var e = ref V[i + 2]; e.x = x1; e.y = y1; e.u = u1; e.v = v1; e.color = k; ref var f = ref V[i + 3]; f.x = x0; f.y = y1; f.u = u0; f.v = v1; f.color = k;
        }
        bool white; // the texture in use has the white spot
        void Use(UiTexture t)
        {
            int at = frame.vertexCount / 4 * 6; if (frame.batchCount > 0) { ref var l = ref frame.batches[frame.batchCount - 1]; l.count = at - l.first; if (l.count == 0) frame.batchCount--; } if (frame.batchCount == frame.batches.Length) Array.Resize(ref frame.batches, frame.batchCount * 2); frame.Room(frame.vertexCount / 4 + 1); ref var b = ref frame.batches[frame.batchCount++]; b.texture = t; b.first = at; b.count = 0; cur = t; white = atlas.IsPage(t); kx = 1f / t.width; ky = 1f / t.height;
        }
        /// <summary>True when kept quads are still good: nothing changed and no tile has lost its place.</summary>
        bool Good(Drawn d, object of, Space sp, int px, int py, int w, int h)
        {
            var m = sp.m; double X = sp.flat ? m.e - Math.Floor(m.e) : (px >> 6) * m.a + m.e, Y = sp.flat ? m.f - Math.Floor(m.f) : (py >> 6) * m.d + m.f; if (!sp.flat) { X -= Math.Floor(X); Y -= Math.Floor(Y); } if (sp.turned) { X += m.b; Y += m.c; }
            int fx = px & 63, fy = py & 63; if (d.stale || d.of != of || d.w != w || d.h != h || d.fx != fx || d.fy != fy || d.fe != X || d.ff != Y || d.sx != m.a || d.sy != m.d) { d.stale = false; d.of = of; d.w = w; d.h = h; d.fx = fx; d.fy = fy; d.fe = X; d.ff = Y; d.sx = m.a; d.sy = m.d; d.epoch = atlas.epoch; d.Clear(); return false; }
            if (d.epoch != atlas.epoch) { for (int i = 0; i < d.n; i++) if (d.q[i].t != null && d.q[i].t.tex == null) { d.Clear(); d.epoch = atlas.epoch; return false; } d.epoch = atlas.epoch; } return true;
        }
        /// <summary>The whole pixel that the places of kept quads count from.</summary>
        static void Corner(Space sp, int px, int py, out double x, out double y) { var m = sp.m; if (sp.flat) { x = (px >> 6) + Math.Floor(m.e) + sp.mx; y = (py >> 6) + Math.Floor(m.f) + sp.my; } else { x = Math.Floor((px >> 6) * m.a + m.e) + sp.mx; y = Math.Floor((py >> 6) * m.d + m.f) + sp.my; } }

        // ---- the parts of a box
        void Own(Box b, Look v)
        {
            if (b.anon || b.Textual) return; var s = b.s; Rect r = Area(v.sp, v.px, v.py, v.px + b.w, v.py + b.h); Spots(b, b.el, Exact(v.sp, v.px, v.py, v.px + b.w, v.py + b.h).And(v.hit)); if (draw && s.ink.visible && !((s.bg >> 24) == 0 && s.layers.Length == 0 && s.shadow.Length == 0 && (b.bt | b.br | b.bb | b.bl) == 0 && (b.k != BK.Row || (s.BT | s.BB) == 0)) && (doc.PaintPage || b.el.up != null && b.el != doc.body)) { var d = b.drawn ??= new Drawn(); if (!Good(d, s, v.sp, v.px, v.py, b.w, b.h)) Dress(d, s, b, v, b.w, b.h); Corner(v.sp, v.px, v.py, out double x, out double y); Show(d, x, y, v.clip); }
            if (b.sbw > 0 || b.sbh > 0) Bars(b, v, r);
        }

        // ---- under the pointer
        void Sure() { if (lost) Walk(false); }
        /// <summary>The element a click at this place would go to. As in the browser a place is a pixel, not a point: what reaches into it counts.</summary>
        public Element Hit(double x, double y)
        {
            Sure(); for (int i = spotN - 1; i >= 0; i--) { ref var p = ref spots[i]; if (!(p.r.x0 < x + 1 && p.r.x1 > x && p.r.y0 < y + 1 && p.r.y1 > y)) continue; var k = p.b != null ? p.b.s.ink : p.e.look?.ink; if (k == null || !k.pointer || !k.visible) continue; if (p.b != null) { if (Rounded(p.b.s) && !Within(p.b, x, y)) continue; if (p.b.k == BK.Svg) return Shape(p.b, x, y) ?? p.e; } return p.e; } return null;
        }
        bool Within(Box b, double x, double y)
        {
            var v = b.view; if (v == null) return true; var r = Area(v.sp, v.px, v.py, v.px + b.w, v.py + b.h); if (!(r.x0 <= x + 1 && r.x1 >= x && r.y0 <= y + 1 && r.y1 >= y)) return false; var o = Radii(b.s, r.x0, r.y0, r.x1, r.y1, b.w, b.h, 1, 1);
            bool Out(double cx, double cy, double rx, double ry, bool left, bool top) { if (rx <= 0 || ry <= 0 || (left ? x >= cx : x + 1 <= cx) || (top ? y >= cy : y + 1 <= cy)) return false; double u = Math.Max(0, Math.Max(x - cx, cx - x - 1)) / rx, w = Math.Max(0, Math.Max(y - cy, cy - y - 1)) / ry; return u * u + w * w > 1; }
            return !(Out(o.x0 + o.a, o.y0 + o.b, o.a, o.b, true, true) || Out(o.x1 - o.c, o.y0 + o.d, o.c, o.d, false, true) || Out(o.x1 - o.e, o.y1 - o.f, o.e, o.f, false, false) || Out(o.x0 + o.g, o.y1 - o.h, o.g, o.h, true, false));
        }
    }
}
