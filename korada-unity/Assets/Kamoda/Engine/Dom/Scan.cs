// The browser's own way from outlines to coverage (after Skia's analytic anti-aliasing): edges in 16.16 whose ends lie on quarter lines, trapezoids between them, grey steps computed with the same integer arithmetic.
using System;

namespace Korada.Dom
{
    internal sealed class Scan
    {
        const int ONE = 65536, MAX = int.MaxValue;
        struct Edge
        {
            public int next, prev, x, dx, ux, y, uy, ly, dY, w; // the straight piece in work: x at y, slope, upper x and y, lower y, 1/slope, direction
            public int cnt, shift, dshift, qx, qy, d1x, d1y, d2x, d2y, d3x, d3y, lx, ly2, sx, sy; // the curve behind it
        }
        Edge[] E = new Edge[128]; int n; int[] order = new int[128]; float mx, my, cx, cy; int points, contours; float bx0, by0, bx1, by1; // 0 head, 1 tail
        // convexity
        float px, py, vx, vy, fx, fy; int turn, flips; bool conv; int nv; int xs, ys;

        // ---- numbers
        static int Mul(int a, int b) => (int)((long)a * b >> 16);
        static int Div6(int a, int b) { if ((short)a == a) return (a << 16) / b; long q = ((long)a << 16) / b; return q > MAX ? MAX : q < int.MinValue ? int.MinValue : (int)q; }
        static int Inv(int v) => (1 << 22) / v; // 1/v of a 26.6 number
        static int QDiv(int a, int b) { int A = Math.Abs(a), B = Math.Abs(b); if (B >= 8 && B < 1024 && A < 1 << 12) return a * Inv(b) >> 6; return Div6(a, b); }
        static int Snap(int y) => (int)((uint)y + (ONE >> 3) >> 14 << 14);
        static int CeilF(int v) => (int)((v + 65535L) & ~65535L); static int CeilI(int v) => (int)(v + 65535L >> 16);
        static int Lz(uint v) { if (v == 0) return 32; int r = 0; if (v <= 0xffff) { r += 16; v <<= 16; } if (v <= 0xffffff) { r += 8; v <<= 8; } if (v <= 0xfffffff) { r += 4; v <<= 4; } if (v <= 0x3fffffff) { r += 2; v <<= 2; } if (v <= 0x7fffffff) r++; return r; }
        static int Shift(int dx, int dy) { dx = Math.Abs(dx); dy = Math.Abs(dy); int d = dx > dy ? dx + (dy >> 1) : dy + (dx >> 1); d = d + 16 >> 5; return (32 - Lz((uint)d)) / 2; }

        // ---- edges
        int New() { if (n == E.Length) Array.Resize(ref E, n * 2); E[n] = default; return n++; }
        static int F(float v) => (int)(v * 256f); // quarter pixels in 26.6

        bool Straight(ref Edge e, int x0, int y0, int x1, int y1, int slope)
        {
            if (y0 > y1) { int t = x0; x0 = x1; x1 = t; t = y0; y0 = y1; y1 = t; e.w = -e.w; } int dy = y1 - y0 >> 10; if (dy == 0) return false; int dx = x1 - x0 >> 10, a = Math.Abs(slope);
            e.x = e.ux = x0; e.dx = slope; e.y = e.uy = y0; e.ly = y1; e.dY = dx == 0 || slope == 0 ? MAX : a < 1024 ? Inv(a) : Math.Abs(QDiv(dy, dx)); return true;
        }
        void AddLine(float ax, float ay, float bx, float by)
        {
            int x0 = F(ax) << 10 >> 2, y0 = Snap(F(ay) << 10 >> 2), x1 = F(bx) << 10 >> 2, y1 = Snap(F(by) << 10 >> 2), w = 1; if (y0 > y1) { int t = x0; x0 = x1; x1 = t; t = y0; y0 = y1; y1 = t; w = -1; }
            int dy = y1 - y0 >> 10; if (dy == 0) return; int i = New(); E[i].w = w; Straight(ref E[i], x0, y0, x1, y1, QDiv(x1 - x0 >> 10, dy));
        }
        void AddQuad(float ax, float ay, float bx, float by, float c, float d)
        {
            int x0 = F(ax), y0 = F(ay), x1 = F(bx), y1 = F(by), x2 = F(c), y2 = F(d), w = 1; if (y0 > y2) { int t = x0; x0 = x2; x2 = t; t = y0; y0 = y2; y2 = t; w = -1; }
            if (y0 + 32 >> 6 == y2 + 32 >> 6) return; int s = Shift((x1 << 1) - x0 - x2 >> 2, (y1 << 1) - y0 - y2 >> 2); if (s == 0) s = 1; else if (s > 6) s = 6;
            int i = New(); ref var e = ref E[i]; e.w = w; e.cnt = 1 << s; e.shift = s - 1; int A = x0 - x1 - x1 + x2 << 9, B = x1 - x0 << 10; e.qx = x0 << 10 >> 2; e.d1x = B + (A >> s) >> 2; e.d2x = A >> s - 1 >> 2; A = y0 - y1 - y1 + y2 << 9; B = y1 - y0 << 10; e.qy = Snap(y0 << 10 >> 2); e.d1y = B + (A >> s) >> 2; e.d2y = A >> s - 1 >> 2; e.lx = x2 << 10 >> 2; e.ly2 = Snap(y2 << 10 >> 2); e.sx = e.qx; e.sy = e.qy;
            if (!NextQuad(ref e)) n--;
        }
        static bool NextQuadStep(ref Edge e, out int slope, out int nsx, out int nsy)
        {
            int nx, ny; if (--e.cnt > 0)
            {
                nx = e.qx + (e.d1x >> e.shift); ny = e.qy + (e.d1y >> e.shift); if (Math.Abs(e.d1y >> e.shift) >= ONE * 2) { int df = ny - e.sy >> 10; slope = df != 0 ? QDiv(nx - e.sx >> 10, df) : MAX; nsy = ny + 0x8000 & ~65535; nsx = nx - Mul(slope, ny - nsy); }
                else { nsy = Snap(ny); nsx = nx; int df = nsy - e.sy >> 10; slope = df != 0 ? QDiv(nx - e.sx >> 10, df) : MAX; } e.d1x += e.d2x; e.d1y += e.d2y;
            }
            else { nx = e.lx; ny = e.ly2; nsy = ny; nsx = nx; int df = ny - e.sy >> 10; slope = df != 0 ? QDiv(nx - e.sx >> 10, df) : MAX; }
            e.qx = nx; e.qy = ny; return slope < MAX;
        }
        bool NextQuad(ref Edge e)
        {
            bool ok = false; int nsx, nsy; do { bool go = NextQuadStep(ref e, out int slope, out nsx, out nsy); if (go) ok = Straight(ref e, e.sx, e.sy, nsx, nsy, slope); } while (e.cnt > 0 && !ok); e.sx = nsx; e.sy = nsy; return ok; // pieces without height are skipped: the next one starts at the old point
        }
        static int Off(int a, int b, int c, int d) => Math.Max(Math.Abs((8 * a - 15 * b + 6 * c + d) * 19 >> 9), Math.Abs((a + 6 * b - 15 * c + 8 * d) * 19 >> 9));
        void AddCubic(float ax, float ay, float bx, float by, float c, float d, float ex, float ey)
        {
            int x0 = F(ax), y0 = F(ay), x1 = F(bx), y1 = F(by), x2 = F(c), y2 = F(d), x3 = F(ex), y3 = F(ey), w = 1; if (y0 > y3) { int t = x0; x0 = x3; x3 = t; t = x1; x1 = x2; x2 = t; t = y0; y0 = y3; y3 = t; t = y1; y1 = y2; y2 = t; w = -1; }
            if (y0 + 32 >> 6 == y3 + 32 >> 6) return; int s = Shift(Off(x0, x1, x2, x3), Off(y0, y1, y2, y3)) + 1; if (s > 6) s = 6; int up = 6, down = s + up - 10; if (down < 0) { down = 0; up = 10 - s; }
            int i = New(); ref var e = ref E[i]; e.w = w; e.cnt = -(1 << s); e.shift = s; e.dshift = down; int B = 3 * (x1 - x0) << up, C = 3 * (x0 - x1 - x1 + x2) << up, D = x3 + 3 * (x1 - x2) - x0 << up; e.qx = x0 << 10 >> 2; e.d1x = B + (C >> s) + (D >> 2 * s) >> 2; e.d2x = 2 * C + (3 * D >> s - 1) >> 2; e.d3x = 3 * D >> s - 1 >> 2;
            B = 3 * (y1 - y0) << up; C = 3 * (y0 - y1 - y1 + y2) << up; D = y3 + 3 * (y1 - y2) - y0 << up; e.qy = Snap(y0 << 10 >> 2); e.d1y = B + (C >> s) + (D >> 2 * s) >> 2; e.d2y = 2 * C + (3 * D >> s - 1) >> 2; e.d3y = 3 * D >> s - 1 >> 2; e.lx = x3 << 10 >> 2; e.ly2 = Snap(y3 << 10 >> 2); e.sy = e.qy; if (!NextCubic(ref e)) n--;
        }
        bool NextCubic(ref Edge e)
        {
            bool ok; do
            {
                int ox = e.qx, oy = e.qy, nx, ny; if (++e.cnt < 0) { nx = ox + (e.d1x >> e.dshift); e.d1x += e.d2x >> e.shift; e.d2x += e.d3x; ny = oy + (e.d1y >> e.dshift); e.d1y += e.d2y >> e.shift; e.d2y += e.d3y; } else { nx = e.lx; ny = e.ly2; }
                if (ny < oy) ny = oy; int sn = Snap(ny); if (e.ly2 < sn) { sn = e.ly2; e.cnt = 0; } int df = sn - e.sy >> 10, slope = df == 0 ? MAX : Div6(nx - ox >> 10, df); ok = Straight(ref e, ox, e.sy, nx, sn, slope); e.qx = nx; e.qy = ny; e.sy = sn;
            } while (e.cnt < 0 && !ok); return ok;
        }
        bool Next(ref Edge e) => e.cnt < 0 ? NextCubic(ref e) : e.cnt > 0 && NextQuad(ref e);
        static void GoY(ref Edge e, int y) { if (y == e.y + ONE) { e.x += e.dx; e.y = y; } else if (y != e.y) { e.x = e.ux + Mul(e.dx, y - e.uy); e.y = y; } }

        // ---- input: whole contours, in pixels of the picture
        public void Begin() { n = 2; points = contours = 0; bx0 = by0 = 1e30f; bx1 = by1 = -1e30f; conv = true; turn = 0; nv = 0; }
        void See(float x, float y) { points++; if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y; }
        void Dir(float x, float y) // does the outline always turn the same way, and only once round?
        {
            float dx = x - px, dy = y - py; if (dx == 0 && dy == 0) return; px = x; py = y; if (!conv) return; if (nv++ == 0) { fx = vx = dx; fy = vy = dy; xs = dx < 0 ? -1 : dx > 0 ? 1 : 0; ys = dy < 0 ? -1 : dy > 0 ? 1 : 0; flips = 0; return; }
            float c = vx * dy - vy * dx; float big = Math.Max(Math.Abs(vx) + Math.Abs(vy), Math.Abs(dx) + Math.Abs(dy)); if (Math.Abs(c) > big * big * 1e-7f) { int t = c > 0 ? 1 : -1; if (turn == 0) turn = t; else if (turn != t) { conv = false; return; } } else if (vx * dx + vy * dy < 0) { flips++; }
            int sx = dx < 0 ? -1 : dx > 0 ? 1 : 0, sy = dy < 0 ? -1 : dy > 0 ? 1 : 0; if (sx != 0 && sx != xs) { if (xs != 0) flips += 8; xs = sx; } if (sy != 0 && sy != ys) { if (ys != 0) flips += 8; ys = sy; } if (flips > 48) conv = false; vx = dx; vy = dy;
        }
        public void Move(float x, float y) { contours++; if (contours > 1) conv = false; See(x, y); cx = mx = px = x; cy = my = py = y; }
        public void Line(float x, float y) { See(x, y); Dir(x, y); AddLine(cx, cy, x, y); cx = x; cy = y; }
        public void Bend(float a, float b, float x, float y) { See(a, b); See(x, y); Dir(a, b); Dir(x, y); Quad(cx, cy, a, b, x, y); cx = x; cy = y; }
        public void Conic(float a, float b, float x, float y, float w) { See(a, b); See(x, y); Dir(a, b); Dir(x, y); Halve(cx, cy, a, b, x, y, w, PathData.Steps(cx, cy, a, b, x, y, w)); cx = x; cy = y; }
        public void Cubic(float a, float b, float c, float d, float x, float y) { See(a, b); See(c, d); See(x, y); Dir(a, b); Dir(c, d); Dir(x, y); Cub(cx, cy, a, b, c, d, x, y); cx = x; cy = y; }
        public void Shut() { if (cx != mx || cy != my) { Dir(mx, my); AddLine(cx, cy, mx, my); } if (nv > 0) Dir(mx + fx, my + fy); cx = mx; cy = my; } // the corner at the start counts too

        void Quad(float ax, float ay, float bx, float by, float c, float d)
        { // cut where it turns in y
            if (!((ay <= by && by <= d) || (ay >= by && by >= d))) { float t = (ay - by) / (ay - by - by + d); if (t > 0 && t < 1) { float x01 = ax + (bx - ax) * t, x12 = bx + (c - bx) * t, y01 = ay + (by - ay) * t, y12 = by + (d - by) * t, xm = x01 + (x12 - x01) * t, ym = y01 + (y12 - y01) * t; AddQuad(ax, ay, x01, ym, xm, ym); AddQuad(xm, ym, x12, ym, c, d); return; } by = Math.Abs(ay - by) < Math.Abs(by - d) ? ay : d; }
            AddQuad(ax, ay, bx, by, c, d);
        }
        void Halve(float ax, float ay, float bx, float by, float c, float d, float w, int level)
        { // a piece of a circle: halved until a plain curve is near enough
            if (level == 0) { Quad(ax, ay, bx, by, c, d); return; } float s = 1f / (1f + w), wx = w * bx, wy = w * by, qx = (ax + 2 * wx + c) * s * 0.5f, qy = (ay + 2 * wy + d) * s * 0.5f, nw = (float)Math.Sqrt(0.5 + w * 0.5), y1 = (ay + wy) * s, y2 = (wy + d) * s;
            if ((ay <= by && by <= d) || (ay >= by && by >= d)) { float lo = Math.Min(ay, d), hi = Math.Max(ay, d); if (qy < lo || qy > hi) qy = Math.Abs(qy - ay) < Math.Abs(qy - d) ? ay : d; float a = Math.Min(ay, qy), b = Math.Max(ay, qy); if (y1 < a || y1 > b) y1 = ay; a = Math.Min(qy, d); b = Math.Max(qy, d); if (y2 < a || y2 > b) y2 = d; }
            Halve(ax, ay, (ax + wx) * s, y1, qx, qy, nw, level - 1); Halve(qx, qy, (wx + c) * s, y2, c, d, nw, level - 1);
        }
        void Cub(float ax, float ay, float bx, float by, float c, float d, float ex, float ey)
        {
            double A = ey - ay + 3 * (by - (double)d), B = 2 * (ay - by - (double)by + d), C = by - ay, t0 = -1, t1 = -1; void Put(double v) { if (v > 0 && v < 1) { if (t0 < 0) t0 = v; else if (Math.Abs(v - t0) > 1e-7) t1 = v; } } if (Math.Abs(A) < 1e-12) { if (B != 0) Put(-C / B); } else { double D = B * B - 4 * A * C; if (D >= 0) { D = Math.Sqrt(D); double q = B < 0 ? -(B - D) / 2 : -(B + D) / 2; Put(q / A); if (q != 0) Put(C / q); } }
            if (t0 < 0) { AddCubic(ax, ay, bx, by, c, d, ex, ey); return; } if (t1 >= 0 && t1 < t0) { double t = t0; t0 = t1; t1 = t; }
            Cut(ax, ay, bx, by, c, d, ex, ey, (float)t0, out var l, out var r); AddCubic(l.a, l.b, l.c, l.d, l.e, l.h, l.g, l.h); if (t1 < 0) { AddCubic(r.a, r.b, r.c, r.b, r.e, r.f, r.g, r.h); return; } Cut(r.a, r.b, r.c, r.b, r.e, r.f, r.g, r.h, (float)((t1 - t0) / (1 - t0)), out l, out r); AddCubic(l.a, l.b, l.c, l.d, l.e, l.h, l.g, l.h); AddCubic(r.a, r.b, r.c, r.b, r.e, r.f, r.g, r.h);
        }
        struct Cu { public float a, b, c, d, e, f, g, h; }
        static void Cut(float ax, float ay, float bx, float by, float c, float d, float ex, float ey, float t, out Cu l, out Cu r) { float x01 = ax + (bx - ax) * t, y01 = ay + (by - ay) * t, x12 = bx + (c - bx) * t, y12 = by + (d - by) * t, x23 = c + (ex - c) * t, y23 = d + (ey - d) * t, p = x01 + (x12 - x01) * t, q = y01 + (y12 - y01) * t, u = x12 + (x23 - x12) * t, v = y12 + (y23 - y12) * t, m = p + (u - p) * t, o = q + (v - q) * t; l = new Cu { a = ax, b = ay, c = x01, d = y01, e = p, f = q, g = m, h = o }; r = new Cu { a = m, b = o, c = u, d = v, e = x23, f = y23, g = ex, h = ey }; }

        /// <summary>Takes a path under a matrix; (ox, oy) is the corner of the picture. Returns false for nothing to draw.</summary>
        public void Add(PathData p, in Mat t, double ox, double oy)
        {
            // single precision step by step like the browser: it decides on which side of a quarter pixel an edge falls
            int k = 0; var v = p.pt; bool open = false; float x, y, a, b, c, d, ma = (float)t.a, mb = (float)t.b, mc = (float)t.c, md = (float)t.d, e = (float)(t.e - ox), f = (float)(t.f - oy); bool turned = mb != 0 || mc != 0;
            void At(int i, out float X, out float Y) { float u = (float)v[i], w = (float)v[i + 1]; if (turned) { X = (float)((float)((float)(u * ma) + (float)(w * mc)) + e); Y = (float)((float)((float)(u * mb) + (float)(w * md)) + f); } else { X = (float)((float)(u * ma) + e); Y = (float)((float)(w * md) + f); } }
            for (int i = 0; i < p.n; i++) switch (p.ops[i])
                {
                    case PathData.Op.Move: if (open) Shut(); if (i + 1 < p.n && p.ops[i + 1] != PathData.Op.Move) { At(k, out x, out y); Move(x, y); open = true; } k += 2; break;
                    case PathData.Op.Line: At(k, out x, out y); k += 2; Line(x, y); break;
                    case PathData.Op.Quad: At(k, out a, out b); At(k + 2, out x, out y); k += 4; Bend(a, b, x, y); break;
                    case PathData.Op.Conic: At(k, out a, out b); At(k + 2, out x, out y); Conic(a, b, x, y, (float)v[k + 4]); k += 5; break;
                    case PathData.Op.Cubic: At(k, out a, out b); At(k + 2, out c, out d); At(k + 4, out x, out y); k += 6; Cubic(a, b, c, d, x, y); break;
                    case PathData.Op.Close: Shut(); break;
                }
            if (open) Shut();
        }
        /// <summary>Takes polylines in pixels.</summary>
        public void Add(Poly p, double ox, double oy) { for (int s = 0; s < p.sub; s++) { int a = p.from[s], b = p.End(s); if (b - a < 2) continue; Move((float)(p.x[a] - ox), (float)(p.y[a] - oy)); for (int i = a + 1; i < b; i++) Line((float)(p.x[i] - ox), (float)(p.y[i] - oy)); Shut(); } }

        /// <summary>Takes the part of polylines that matters for a window of w x h pixels with its corner at (ox, oy). False: nothing in it.</summary>
        public bool Window(Poly p, double ox, double oy, int w, int h)
        {
            conv = false; contours = 2; int was = n; for (int s = 0; s < p.sub; s++) { int a = p.from[s], b = p.End(s); if (b - a < 2) continue; double x0 = p.x[b - 1] - ox, y0 = p.y[b - 1] - oy; for (int i = a; i < b; i++) { double x1 = p.x[i] - ox, y1 = p.y[i] - oy; Piece(x0, y0, x1, y1, w, h); x0 = x1; y0 = y1; } } bx0 = by0 = 0; bx1 = w; by1 = h; points = 1 << 20; return n > was;
        }
        void Piece(double x0, double y0, double x1, double y1, int w, int h)
        {
            if (y0 <= 0 && y1 <= 0 || y0 >= h && y1 >= h || y0 == y1 || x0 >= w && x1 >= w) return; if (y0 < 0) { x0 += (x1 - x0) * (0 - y0) / (y1 - y0); y0 = 0; } else if (y0 > h) { x0 += (x1 - x0) * (h - y0) / (y1 - y0); y0 = h; } if (y1 < 0) { x1 += (x0 - x1) * (0 - y1) / (y0 - y1); y1 = 0; } else if (y1 > h) { x1 += (x0 - x1) * (h - y1) / (y0 - y1); y1 = h; }
            if (x0 >= w && x1 >= w) return; if (x0 <= 0 && x1 <= 0) { AddLine(0, (float)y0, 0, (float)y1); return; } if (x0 < 0) { double y = y0 + (y1 - y0) * (0 - x0) / (x1 - x0); AddLine(0, (float)y0, 0, (float)y); x0 = 0; y0 = y; } if (x1 < 0) { double y = y1 + (y0 - y1) * (0 - x1) / (x0 - x1); AddLine(0, (float)y, 0, (float)y1); x1 = 0; y1 = y; } if (x0 > w) { double y = y0 + (y1 - y0) * (w - x0) / (x1 - x0); x0 = w; y0 = y; } if (x1 > w) { double y = y1 + (y0 - y1) * (w - x1) / (x0 - x1); x1 = w; y1 = y; } AddLine((float)x0, (float)y0, (float)x1, (float)y1);
        }

        // ---- output
        byte[] D; int at, stride, W, H; bool mask, rowSoft; int softY;
        /// <summary>Fills what was put in. The picture must hold the whole shape.</summary>
        public void Sweep(int w, int h, byte[] dst, int start, int st, bool evenOdd)
        {
            for (int y = 0; y < h; y++) Array.Clear(dst, start + y * st, w); int cnt = n - 2; if (cnt <= 0 || w <= 0 || h <= 0) return; D = dst; at = start; stride = st; W = w; H = h; int bw = (int)Math.Ceiling(bx1) - (int)Math.Floor(bx0), y0 = Math.Max(0, (int)Math.Floor(by0)), y1 = Math.Min(h, (int)Math.Ceiling(by1)); mask = bw <= 32 && (bw + 3 & ~3) * ((int)Math.Ceiling(by1) - (int)Math.Floor(by0)) <= 1024; rowSoft = false; softY = -1;
            if (order.Length < n) order = new int[n * 2]; for (int i = 0; i < cnt; i++) order[i] = i + 2; Sort(0, cnt - 1); int p = 0; for (int i = 0; i < cnt; i++) { int e = order[i]; E[p].next = e; E[e].prev = p; p = e; } E[p].next = 1; E[1].prev = p; E[0].prev = -1; E[1].next = -1;
            E[0].uy = E[0].ly = int.MinValue; E[0].x = E[0].ux = int.MinValue; E[0].dx = 0; E[0].dY = MAX; E[1].uy = E[1].ly = MAX; E[1].x = E[1].ux = MAX; E[1].dx = 0; E[1].dY = MAX;
            int left = Math.Max(0, (int)Math.Floor(bx0)) << 16, right = Math.Min(w, (int)Math.Ceiling(bx1)) << 16;
            if (conv && contours == 1 && cnt >= 2) Convex(y0, y1, left, right); else Walk(y0, y1, left, right, evenOdd ? 1 : -1, points > (y1 - y0) * 2); Flush(); n = 2;
        }
        bool Less(int a, int b) { ref var p = ref E[a]; ref var q = ref E[b]; return p.uy != q.uy ? p.uy < q.uy : p.x != q.x ? p.x < q.x : p.dx < q.dx; }
        void Sort(int lo, int hi)
        {
            while (hi - lo > 12) { int m = order[lo + hi >> 1], i = lo, j = hi; while (i <= j) { while (Less(order[i], m)) i++; while (Less(m, order[j])) j--; if (i <= j) { int t = order[i]; order[i++] = order[j]; order[j--] = t; } } if (j - lo < hi - i) { Sort(lo, j); lo = i; } else { Sort(i, hi); hi = j; } }
            for (int i = lo + 1; i <= hi; i++) { int v = order[i], j = i - 1; while (j >= lo && Less(v, order[j])) { order[j + 1] = order[j]; j--; } order[j + 1] = v; }
        }
        void Remove(int i) { E[E[i].prev].next = E[i].next; E[E[i].next].prev = E[i].prev; }
        void After(int i, int a) { E[i].prev = a; E[i].next = E[a].next; E[E[a].next].prev = i; E[a].next = i; }
        static void Later(int y, int now, ref int nn) { if (y > now && y < nn) nn = y; }
        void Cross(int i, int nextY, ref int nn) { int p = E[i].prev; if (E[p].prev >= 0 && E[p].x + (long)E[p].dx > E[i].x + (long)E[i].dx) nn = nextY + (ONE >> 2); }

        void Walk(int startY, int stopY, int lc, int rc, int wm, bool skip)
        {
            E[0].x = E[0].ux = lc; E[1].x = E[1].ux = rc; int y = Math.Max(E[E[0].next].uy, startY << 16), nn = MAX, i; for (i = E[0].next; E[i].uy <= y; i = E[i].next) { if (i == 1) break; GoY(ref E[i], y); Later(E[i].ly, y, ref nn); } Later(E[i].uy, y, ref nn); int guard = 0;
            while (++guard < 400000)
            {
                int w = 0, prevX = E[0].x, nextY = Math.Min(nn, CeilF(y + 1)), c = E[0].next, le = 0, left = lc, ldy = 0, prevR = lc >> 16; bool inside = false; nn = MAX; int ys = 0; if ((nextY - y & ONE >> 2) != 0) { ys = 2; nextY = y + (ONE >> 2); } else if ((nextY - y & ONE >> 1) != 0) ys = 1; int full = nextY - y == ONE ? 255 : 255 * (nextY - y) + 0x8000 >> 16; int row = y >> 16;
                while (E[c].uy <= y && c != 1)
                {
                    w += E[c].w; bool was = inside; inside = (w & wm) != 0; bool isL = inside && !was, isR = !inside && was;
                    if (isR) { int r = E[c].x; E[c].y = nextY; E[c].x += E[c].dx >> ys; int nl = Math.Max(lc, E[le].x), nr = Math.Min(rc, E[c].x); r = Math.Min(rc, r); bool soft = full == 255 && (prevR > left >> 16 || prevR > E[le].x >> 16 || Close(c, E[c].next, nextY)); Trap(row, left, r, nl, nr, ldy, E[c].dY, full, soft); prevR = CeilI(Math.Max(r, E[c].x)); }
                    else { if (isL) { left = Math.Max(E[c].x, lc); ldy = E[c].dY; le = c; } E[c].y = nextY; E[c].x += E[c].dx >> ys; }
                    int nx = E[c].next; while (E[c].ly <= nextY) { if (E[c].cnt < 0) { E[c].qx = E[c].x; E[c].sy = E[c].y; if (!NextCubic(ref E[c])) break; } else if (E[c].cnt > 0) { E[c].sx = E[c].x; E[c].sy = E[c].y; if (!NextQuad(ref E[c])) break; } else break; }
                    if (E[c].ly <= nextY) Remove(c); else { Later(E[c].ly, nextY, ref nn); int X = E[c].x; if (X < prevX) { int q = E[c].prev; while (q != 0 && E[q].x > X) q = E[q].prev; if (E[q].next != c) { Remove(c); After(c, q); } } else prevX = X; if (!skip) Cross(c, nextY, ref nn); }
                    c = nx;
                }
                if (inside) Trap(row, left, rc, Math.Max(lc, E[le].x), rc, ldy, 0, full, full == 255);
                y = nextY; if (y >= stopY << 16) break; Insert(c, y, ref nn); if (E[0].next == 1) break; if (E[E[0].next].uy > y && nn == MAX) nn = E[E[0].next].uy; if (nn == MAX) { }
            }
        }
        bool Close(int p, int q, int lower) => q > 1 && p > 1 && E[q].uy < lower && E[p].x + ONE >= E[q].x - Math.Abs(E[q].dx);
        void Insert(int e, int y, ref int nn)
        {
            if (E[e].uy > y || e == 1) { Later(E[e].uy, y, ref nn); return; } int p = E[e].prev; if (E[p].x <= E[e].x) { int last = E[p].x; bool sorted = true; for (int k = e; k != 1 && E[k].uy <= y; k = E[k].next) { if (E[k].x < last) { sorted = false; break; } last = E[k].x; } if (sorted) { while (e != 1 && E[e].uy <= y) { Cross(e, y, ref nn); Later(E[e].ly, y, ref nn); e = E[e].next; } Later(E[e].uy, y, ref nn); return; } }
            while (e != 1 && E[e].uy <= y) { int nx = E[e].next, q = E[e].prev; while (q != 0 && E[q].x > E[e].x) q = E[q].prev; if (E[q].next != e) { Remove(e); After(e, q); } Cross(e, y, ref nn); Later(E[e].ly, y, ref nn); e = nx; } Later(E[e].uy, y, ref nn);
        }

        static bool Smooth(in Edge a, in Edge b)
        {
            if (a.cnt < 0) return Math.Abs(a.d1x) >> 1 >= Math.Abs(a.d2x) >> a.shift && Math.Abs(a.d1y) >> 1 >= Math.Abs(a.d2y) >> a.shift && a.d1y - (a.d2y >> a.shift) >> a.dshift >= ONE;
            if (a.cnt > 0) return Math.Abs(a.d1x) >> 1 >= Math.Abs(a.d2x) && Math.Abs(a.d1y) >> 1 >= Math.Abs(a.d2y) && a.d1y - a.d2y >> a.shift >= ONE;
            return Math.Abs((long)b.dx - a.dx) <= ONE && (long)b.ly - b.uy >= ONE;
        }
        bool Smooth(int l, int r, int c, int stop) { if (E[c].uy >= stop << 16) return false; if (E[l].ly + (long)ONE < E[r].ly) return Smooth(E[l], E[c]); if (E[l].ly > E[r].ly + (long)ONE) return Smooth(E[r], E[c]); int nc = E[c].next; if (nc < 0 || E[nc].uy >= stop << 16) return false; if (E[nc].ux < E[c].ux) { int t = c; c = nc; nc = t; } return Smooth(E[l], E[c]) && Smooth(E[r], E[nc]); }
        static int Alpha(int f) => 255 * f + 0x8000 >> 16;

        void Convex(int startY, int stopY, int lb, int rb)
        {
            int l = E[0].next, r = E[l].next, c = E[r].next, y = Math.Max(E[l].uy, E[r].uy), guard = 0; const int HALF = ONE >> 5, M = ~((ONE >> 4) - 1);
            while (++guard < 100000)
            {
                while (E[l].ly <= y) if (!Next(ref E[l])) { if (E[c].uy >> 16 >= stopY) return; l = c; c = E[c].next; } while (E[r].ly <= y) if (!Next(ref E[r])) { if (E[c].uy >> 16 >= stopY) return; r = c; c = E[c].next; }
                if (y >> 16 >= stopY) return; GoY(ref E[l], y); GoY(ref E[r], y); if (E[l].x > E[r].x || (E[l].x == E[r].x && E[l].dx > E[r].dx)) { int t = l; l = r; r = t; }
                int bot = Math.Min(E[l].ly, E[r].ly); if (Smooth(l, r, c, stopY)) bot = CeilF(bot); bot = Math.Min(bot, stopY << 16); int left = Math.Max(lb, E[l].x), dl = E[l].dx, rite = Math.Min(rb, E[r].x), dr = E[r].dx;
                if ((dl | dr) == 0)
                {
                    int fl = CeilI(left), fr = rite >> 16, pl = (fl << 16) - left, pr = rite - (fr << 16), ft = CeilI(y), fb = bot >> 16, pt = (ft << 16) - y, pb = bot - (fb << 16); if (ft > fb) { pt -= ONE - pb; pb = 0; }
                    if (fr >= fl)
                    {
                        if (pt > 0) { int q = ft - 1; if (pl > 0) Put(q, fl - 1, Alpha(Mul(pt, pl)), true); Row(q, fl, fr - fl, Alpha(pt), true); if (pr > 0) Put(q, fr, Alpha(Mul(pt, pr)), true); }
                        for (int q = ft; q < fb; q++) { if (pl > 0) Put(q, fl - 1, Alpha(pl), false); Row(q, fl, fr - fl, 255, false); if (pr > 0) Put(q, fr, Alpha(pr), false); }
                        if (pb > 0) { if (pl > 0) Put(fb, fl - 1, Alpha(Mul(pb, pl)), true); Row(fb, fl, fr - fl, Alpha(pb), true); if (pr > 0) Put(fb, fr, Alpha(Mul(pb, pr)), true); }
                    }
                    else { int w = rite - left; if (w > 0) { if (pt > 0) Put(ft - 1, fl - 1, Alpha(Mul(pt, w)), true); for (int q = ft; q < fb; q++) Put(q, fl - 1, Alpha(w), false); if (pb > 0) Put(fb, fl - 1, Alpha(Mul(pb, w)), true); } }
                    y = bot;
                }
                else
                {
                    left += HALF; rite += HALF; int count = CeilI(bot) - (y >> 16), dly = E[l].dY, dry = E[r].dY;
                    if (count > 1)
                    {
                        if ((y & 65535) != 0) { count--; int ny = CeilF(y + 1), d = ny - y, nl = left + Mul(dl, d), nr = rite + Mul(dr, d); Trap(y >> 16, left & M, rite & M, nl & M, nr & M, dly, dry, Alpha(d), false); left = nl; rite = nr; y = ny; }
                        while (count > 1) { count--; int nl = left + dl, nr = rite + dr; Trap(y >> 16, left & M, rite & M, nl & M, nr & M, dly, dry, 255, false); left = nl; rite = nr; y += ONE; }
                    }
                    { int d = bot - y, nl = Math.Max(left + Mul(dl, d), lb + HALF), nr = Math.Min(rite + Mul(dr, d), rb + HALF); Trap(y >> 16, left & M, rite & M, nl & M, nr & M, dly, dry, Alpha(d), false); left = nl; rite = nr; y = bot; } left -= HALF; rite -= HALF;
                }
                E[l].x = left; E[r].x = rite; E[l].y = E[r].y = y;
            }
        }

        // ---- grey steps
        static int TrapA(int a, int b) => (a + b) / 2 >> 8;
        static int Tri(int a, int b) { int area = (a >> 11) * (a >> 11) * (b >> 11); return area >> 8 & 255; }

        void Trap(int y, int ul, int ur, int ll, int lr, int ldy, int rdy, int full, bool soft)
        {
            if (ul > ur) return; if (ll > lr) { int a = Math.Min(ul, ll), b = Math.Max(ul, ll), c = Math.Min(ur, lr), d = Math.Max(ur, lr); ll = lr = (Math.Max(a, c) + Math.Min(b, d)) / 2; } if (ul == ur && ll == lr) return; if (ul > ll) { int t = ul; ul = ll; ll = t; } if (ur > lr) { int t = ur; ur = lr; lr = t; }
            int jl = CeilF(ll), jr = ur & ~65535; bool add = full != 255 || soft;
            if (jl <= jr)
            {
                if (ul < jl) { int len = CeilI(jl - ul); if (len == 1) One(y, ul >> 16, TrapA(jl - ul, jl - ll), full, add); else if (len == 2) { int f = jl - ONE - ul, s = ll - ul - f; Put(y, ul >> 16, Tri(f, ldy), add); Put(y, (ul >> 16) + 1, full - Tri(s, ldy), add); } else Wide(y, ul, jl, ll, jl, ldy, MAX, full, add); }
                if (jl < jr) Row(y, jl >> 16, jr - jl >> 16, full, add);
                if (lr > jr) { int len = CeilI(lr - jr); if (len == 1) One(y, jr >> 16, TrapA(ur - jr, lr - jr), full, add); else if (len == 2) { int f = jr + ONE - ur, s = lr - ur - f; Put(y, jr >> 16, full - Tri(f, rdy), add); Put(y, (jr >> 16) + 1, Tri(s, rdy), add); } else Wide(y, jr, ur, jr, lr, MAX, rdy, full, add); }
            }
            else Wide(y, ul, ur, ll, lr, ldy, rdy, full, add);
        }
        int[] al = new int[256], te = new int[256];
        void Wide(int y, int ul, int ur, int ll, int lr, int ldy, int rdy, int full, bool add)
        {
            int L = ul >> 16, R = CeilI(lr), len = R - L; if (len == 1) { One(y, L, TrapA(ur - ul, lr - ll), full, add); return; } if (al.Length < len + 2) { al = new int[len * 2]; te = new int[len * 2]; } for (int i = 0; i < len; i++) { al[i] = full; te[i] = 0; }
            int uL = ul >> 16, lL = CeilI(ll); if (uL + 2 == lL) { int f = (uL << 16) + ONE - ul, s = ll - ul - f, a1 = full - Tri(f, ldy), a2 = Tri(s, ldy); al[0] = Math.Max(0, al[0] - a1); al[1] = Math.Max(0, al[1] - a2); } else { Below(ul - (uL << 16), ll - (uL << 16), ldy, full); for (int i = 0; i < lL - uL; i++) al[i] = Math.Max(0, al[i] - te[i]); }
            int uR = ur >> 16, lR = CeilI(lr); if (uR + 2 == lR) { int f = (uR << 16) + ONE - ur, s = lr - ur - f, a1 = Tri(f, rdy), a2 = full - Tri(s, rdy); al[len - 2] = Math.Max(0, al[len - 2] - a1); al[len - 1] = Math.Max(0, al[len - 1] - a2); } else { Above(ur - (uR << 16), lr - (uR << 16), rdy, full); int o = uR - L; for (int i = 0; i < lR - uR; i++) al[o + i] = Math.Max(0, al[o + i] - te[i]); }
            for (int i = 0; i < len; i++) Put(y, L + i, al[i], add);
        }
        void Above(int l, int r, int dY, int full) { int R = CeilI(r); if (R == 0) return; if (R == 1) { te[0] = ((R << 17) - l - r >> 9 & 255) * full >> 8; return; } int f = ONE - l, z = r - (R - 1 << 16), fh = Mul(f, dY); te[0] = Mul(f, fh) >> 9 & 255; int a = fh + (dY >> 1); for (int i = 1; i < R - 1; i++) { te[i] = a >> 8 & 255; a += dY; } te[R - 1] = full - Tri(z, dY); }
        void Below(int l, int r, int dY, int full) { int R = CeilI(r); if (R == 0) return; if (R == 1) { te[0] = TrapA(l, r) * full >> 8; return; } int f = ONE - l, z = r - (R - 1 << 16), lh = Mul(z, dY); te[R - 1] = Mul(z, lh) >> 9 & 255; int a = lh + (dY >> 1); for (int i = R - 2; i > 0; i--) { te[i] = a >> 8 & 255; a += dY; } te[0] = full - Tri(f, dY); }

        void One(int y, int x, int a, int full, bool add) { if (!add) { if ((uint)x >= (uint)W || (uint)y >= (uint)H) return; NewRow(y, false); D[at + y * stride + x] = (byte)Math.Min(255, a); } else Put(y, x, a * full >> 8, true); }
        void Put(int y, int x, int a, bool add) { if ((uint)x >= (uint)W || (uint)y >= (uint)H) return; NewRow(y, add); int i = at + y * stride + x, v = D[i] + a; D[i] = (byte)(v > 255 ? 255 : v < 0 ? 0 : v); }
        void Row(int y, int x, int k, int a, bool add) { if (k <= 0 || (uint)y >= (uint)H) return; if (x < 0) { k += x; x = 0; } if (x + k > W) k = W - x; NewRow(y, add); int i = at + y * stride + x; if (a == 255) { for (; k > 0; k--) D[i++] = 255; } else for (; k > 0; k--) { int v = D[i] + a; D[i++] = (byte)(v > 255 ? 255 : v); } }
        void NewRow(int y, bool add) { if (y != softY) { Flush(); softY = y; rowSoft = false; } if (add) rowSoft = true; }
        void Flush() { if (mask || softY < 0 || !rowSoft) return; int i = at + softY * stride, e = i + W; for (; i < e; i++) { int v = D[i]; if (v > 247) D[i] = 255; else if (v < 8) D[i] = 0; } }

        public int Points => points; public float X0 => bx0; public float X1 => bx1; public float Y0 => by0; public float Y1 => by1;
    }
}
