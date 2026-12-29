// Shapes to coverage: an area rasteriser that counts the way FreeType's smooth one does (same cells, same rounding, so text comes out as in the browser), path flattening, the pen, dashes and blur.
using System;

namespace Korada.Dom
{
    /// <summary>Accumulates signed area per pixel for one small picture; coordinates are 1/256 pixel, y may point either way.</summary>
    internal sealed class Raster
    {
        const int ONE = 256;
        int w, h, px, py, sx, sy; int[] cov = new int[4096], area = new int[4096], lo = new int[64], hi = new int[64]; bool open;
        public int W => w; public int H => h;

        public void Begin(int width, int height)
        {
            w = width; h = height; int n = (w + 1) * h; if (cov.Length < n) { cov = new int[n + (n >> 1)]; area = new int[cov.Length]; }
            if (lo.Length < h) { lo = new int[h + 64]; hi = new int[h + 64]; } for (int i = 0; i < h; i++) { lo[i] = int.MaxValue; hi[i] = -1; } open = false;
        }

        void Cell(int ex, int ey, int dy, int fx) // fx: sum of both x fractions
        {
            if ((uint)ey >= (uint)h) return; int x = ex; if (x < 0) { x = 0; fx = 0; } else if (x >= w) return; // left of the picture counts fully, right of it not at all
            int i = ey * (w + 1) + x; if (x < lo[ey]) { if (lo[ey] == int.MaxValue) { hi[ey] = x; } lo[ey] = x; } if (x > hi[ey]) hi[ey] = x; cov[i] += dy; area[i] += dy * fx;
        }

        public void MoveTo(int x, int y) { if (open) Close(); px = sx = x; py = sy = y; open = true; }
        public void Close() { if (open && (px != sx || py != sy)) LineTo(sx, sy); open = false; }

        public void LineTo(int tx, int ty)
        {
            int ex = px >> 8, ey = py >> 8, ex2 = tx >> 8, ey2 = ty >> 8, fx1 = px & 255, fy1 = py & 255; long dx = tx - px, dy = ty - py;
            if ((ey >= h && ey2 >= h) || (ey < 0 && ey2 < 0) || dy == 0) { px = tx; py = ty; return; }
            if (ey < 0 || ey2 < 0 || ey >= h || ey2 >= h) { Clip(tx, ty); return; }
            if (ex == ex2 && ey == ey2) { Cell(ex, ey, (int)dy, fx1 + (tx & 255)); px = tx; py = ty; return; }
            if (dx == 0)
            {
                int f = fx1 * 2; if (dy > 0) { while (ey != ey2) { Cell(ex, ey, ONE - fy1, f); fy1 = 0; ey++; } } else while (ey != ey2) { Cell(ex, ey, -fy1, f); fy1 = ONE; ey--; }
                Cell(ex, ey, (ty & 255) - fy1, f); px = tx; py = ty; return;
            }
            long prod = dx * fy1 - dy * fx1, dx1 = dx * ONE, dy1 = dy * ONE; int fx2, fy2, guard = Math.Abs(ex2 - ex) + Math.Abs(ey2 - ey) + 4;
            do
            {
                if (prod - dx1 > 0 && prod <= 0) { fx2 = 0; fy2 = (int)(-prod / -dx); prod -= dy1; Cell(ex, ey, fy2 - fy1, fx1 + fx2); fx1 = ONE; fy1 = fy2; ex--; }
                else if (prod - dx1 + dy1 > 0 && prod - dx1 <= 0) { prod -= dx1; fx2 = (int)(-prod / dy); fy2 = ONE; Cell(ex, ey, fy2 - fy1, fx1 + fx2); fx1 = fx2; fy1 = 0; ey++; }
                else if (prod + dy1 >= 0 && prod - dx1 + dy1 <= 0) { prod += dy1; fx2 = ONE; fy2 = (int)(prod / dx); Cell(ex, ey, fy2 - fy1, fx1 + fx2); fx1 = 0; fy1 = fy2; ex++; }
                else { fx2 = (int)(prod / -dy); fy2 = 0; prod += dx1; Cell(ex, ey, fy2 - fy1, fx1 + fx2); fx1 = fx2; fy1 = ONE; ey--; }
            } while ((ex != ex2 || ey != ey2) && --guard > 0);
            Cell(ex, ey, (ty & 255) - fy1, fx1 + (tx & 255)); px = tx; py = ty;
        }

        void Clip(int tx, int ty) // cut at the upper and lower edge, then go on
        {
            double x0 = px, y0 = py, x1 = tx, y1 = ty, H = h * ONE; double a = 0, b = 1, d = y1 - y0; if (d > 0) { if (y0 < 0) a = -y0 / d; if (y1 > H) b = (H - y0) / d; } else { if (y0 > H) a = (H - y0) / d; if (y1 < 0) b = -y0 / d; }
            int X0 = (int)Math.Round(x0 + (x1 - x0) * a), Y0 = Math.Min(h * ONE - 1, Math.Max(0, (int)Math.Round(y0 + d * a))), X1 = (int)Math.Round(x0 + (x1 - x0) * b), Y1 = Math.Min(h * ONE - 1, Math.Max(0, (int)Math.Round(y0 + d * b)));
            bool lowEnd = (d > 0 ? y1 : y0) > H; px = X0; py = Y0; if (Y1 != Y0) { bool o = open; LineTo(X1, Y1); open = o; }
            if (lowEnd) { int ex = (d > 0 ? X1 : X0) >> 8, fx = (d > 0 ? X1 : X0) & 255; Cell(ex, h - 1, d > 0 ? 1 : -1, fx * 2); } // the last 1/256 lost by staying inside
            px = tx; py = ty;
        }

        public void ConicTo(int cx, int cy, int tx, int ty)
        {
            long bx = cx - px, by = cy - py, ax = tx - cx - bx, ay = ty - cy - by; long d = Math.Max(Math.Abs(ax), Math.Abs(ay)); if (d <= ONE / 4) { LineTo(tx, ty); return; }
            int s = 0; do { d >>= 2; s++; } while (d > ONE / 4); long rx = ax << (33 - 2 * s), ry = ay << (33 - 2 * s), qx = (bx << (33 - s)) + (ax << (32 - 2 * s)), qy = (by << (33 - s)) + (ay << (32 - 2 * s)), X = (long)px << 32, Y = (long)py << 32;
            for (int n = 1 << s; n > 0; n--) { X += qx; Y += qy; qx += rx; qy += ry; LineTo((int)(X >> 32), (int)(Y >> 32)); }
        }

        /// <summary>Writes the coverage and empties the cells. flip: row 0 of the cells is the lowest line of the picture.</summary>
        public void Sweep(byte[] dst, int at, int stride, bool evenOdd = false, bool flip = false)
        {
            if (open) Close(); int W1 = w + 1;
            for (int y = 0; y < h; y++)
            {
                int o = at + (flip ? h - 1 - y : y) * stride, i = y * W1, a = lo[y], b = hi[y]; if (a > b) { Array.Clear(dst, o, w); continue; }
                if (a > 0) Array.Clear(dst, o, a); int cover = 0, x = a;
                for (; x <= b; x++) { int q = i + x; cover += cov[q] * (ONE * 2); int ar = cover - area[q]; cov[q] = 0; area[q] = 0; int c = ar >> 9; if (evenOdd) { if ((c & 256) != 0) c = ~c; } else { if (c < 0) c = ~c; if (c > 255) c = 255; } dst[o + x] = (byte)c; }
                if (x < w) { int c = cover >> 9; if (evenOdd) { if ((c & 256) != 0) c = ~c; } else { if (c < 0) c = ~c; if (c > 255) c = 255; } if (c == 0) Array.Clear(dst, o + x, w - x); else for (; x < w; x++) dst[o + x] = (byte)c; }
            }
        }
    }

    /// <summary>A path in floating point: moves, lines, curves. Curves are kept so that the pen and any scale work on the true shape.</summary>
    internal sealed class PathData
    {
        public enum Op : byte { Move, Line, Quad, Cubic, Close, Conic }
        public Op[] ops = new Op[16]; public double[] pt = new double[64]; public int n, m; double cx, cy, mx, my; bool has;
        public double CX => cx; public double CY => cy; public bool Has => has;
        void Room(int k) { if (n == ops.Length) Array.Resize(ref ops, n * 2); if (m + k > pt.Length) Array.Resize(ref pt, pt.Length * 2); }
        public void Clear() { n = m = 0; has = false; cx = cy = mx = my = 0; }
        public void MoveTo(double x, double y) { Room(2); ops[n++] = Op.Move; pt[m++] = x; pt[m++] = y; cx = mx = x; cy = my = y; has = true; }
        public void LineTo(double x, double y) { if (!has) { MoveTo(x, y); return; } Again(); Room(2); ops[n++] = Op.Line; pt[m++] = x; pt[m++] = y; cx = x; cy = y; }
        public void QuadTo(double a, double b, double x, double y) { if (!has) MoveTo(a, b); Again(); Room(4); ops[n++] = Op.Quad; pt[m++] = a; pt[m++] = b; pt[m++] = x; pt[m++] = y; cx = x; cy = y; }
        public void CubicTo(double a, double b, double c, double d, double x, double y) { if (!has) MoveTo(a, b); Again(); Room(6); ops[n++] = Op.Cubic; pt[m++] = a; pt[m++] = b; pt[m++] = c; pt[m++] = d; pt[m++] = x; pt[m++] = y; cx = x; cy = y; }
        /// <summary>A weighted curve: with w = cos of half the angle an exact piece of a circle.</summary>
        public void ConicTo(double a, double b, double x, double y, double w) { if (!has) MoveTo(a, b); Again(); Room(5); ops[n++] = Op.Conic; pt[m++] = a; pt[m++] = b; pt[m++] = x; pt[m++] = y; pt[m++] = w; cx = x; cy = y; }
        /// <summary>How often a weighted curve has to be halved until plain curves are within a quarter pixel.</summary>
        public static int Steps(double ax, double ay, double bx, double by, double c, double d, double w) { double a = w - 1, k = a / (4 * (2 + a)), x = k * (ax - 2 * bx + c), y = k * (ay - 2 * by + d), e = Math.Sqrt(x * x + y * y); int n = 0; for (; n < 5; n++) { if (e <= 0.25) break; e *= 0.25; } return n; }
        public void Close() { if (!has || (n > 0 && ops[n - 1] == Op.Close)) return; Room(0); ops[n++] = Op.Close; cx = mx; cy = my; }
        void Again() { if (n > 0 && ops[n - 1] == Op.Close) { Room(2); ops[n++] = Op.Move; pt[m++] = mx; pt[m++] = my; } }

        public void Rect(double x, double y, double w, double h) { MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); Close(); }
        const double Q = 0.70710678118654752;
        public void Ellipse(double x, double y, double rx, double ry) { MoveTo(x + rx, y); ConicTo(x + rx, y + ry, x, y + ry, Q); ConicTo(x - rx, y + ry, x - rx, y, Q); ConicTo(x - rx, y - ry, x, y - ry, Q); ConicTo(x + rx, y - ry, x + rx, y, Q); Close(); }
        /// <summary>Rounded rectangle; radii in the order top left, top right, bottom right, bottom left (x and y each).</summary>
        public void Round(double x, double y, double w, double h, double tlx, double tly, double trx, double try_, double brx, double bry, double blx, double bly)
        {
            MoveTo(x + tlx, y); LineTo(x + w - trx, y); if (trx > 0 && try_ > 0) ConicTo(x + w, y, x + w, y + try_, Q); LineTo(x + w, y + h - bry); if (brx > 0 && bry > 0) ConicTo(x + w, y + h, x + w - brx, y + h, Q);
            LineTo(x + blx, y + h); if (blx > 0 && bly > 0) ConicTo(x, y + h, x, y + h - bly, Q); LineTo(x, y + tly); if (tlx > 0 && tly > 0) ConicTo(x, y, x + tlx, y, Q); Close();
        }
        public void Round(double x, double y, double w, double h, double r) { r = Math.Min(r, Math.Min(w, h) / 2); if (r <= 0) Rect(x, y, w, h); else Round(x, y, w, h, r, r, r, r, r, r, r, r); }

        /// <summary>Circle arc as cubics, angles in radians.</summary>
        public void Arc(double x, double y, double r, double a0, double a1, bool ccw)
        {
            double sweep = a1 - a0; const double T = Math.PI * 2; if (!ccw) { if (sweep >= T) sweep = T; else { sweep %= T; if (sweep < 0) sweep += T; } } else { if (sweep <= -T) sweep = -T; else { sweep %= T; if (sweep > 0) sweep -= T; } }
            double sx = x + r * Math.Cos(a0), sy = y + r * Math.Sin(a0); if (has) LineTo(sx, sy); else MoveTo(sx, sy); int k = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-9)); double d = sweep / k, w = Math.Cos(d / 2); for (int i = 0; i < k; i++) { double p = a0 + d * (i + 0.5), q = a0 + d * (i + 1); ConicTo(x + r / w * Math.Cos(p), y + r / w * Math.Sin(p), x + r * Math.Cos(q), y + r * Math.Sin(q), w); }
        }
        void Turn(double x, double y, double rx, double ry, double phi, double a0, double sweep)
        {
            int k = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 2) - 1e-9)); double d = sweep / k, t = 4.0 / 3 * Math.Tan(d / 4), cp = Math.Cos(phi), sp = Math.Sin(phi), c = Math.Cos(a0), s = Math.Sin(a0);
            for (int i = 0; i < k; i++) { double a = a0 + d * (i + 1), c1 = Math.Cos(a), s1 = Math.Sin(a), u0 = rx * (c - t * s), v0 = ry * (s + t * c), u1 = rx * (c1 + t * s1), v1 = ry * (s1 - t * c1), u2 = rx * c1, v2 = ry * s1; CubicTo(x + u0 * cp - v0 * sp, y + u0 * sp + v0 * cp, x + u1 * cp - v1 * sp, y + u1 * sp + v1 * cp, x + u2 * cp - v2 * sp, y + u2 * sp + v2 * cp); c = c1; s = s1; }
        }
        void SvgArc(double rx, double ry, double rot, bool large, bool sweep, double x, double y)
        {
            float x0 = (float)cx, y0 = (float)cy, X = (float)x, Y = (float)y, rw = Math.Abs((float)rx), rh = Math.Abs((float)ry); if (rw == 0 || rh == 0 || x0 == X && y0 == Y) { LineTo(x, y); return; }
            double phi = rot * Math.PI / 180, cp = Math.Cos(phi), sp = Math.Sin(phi), mx = (x0 - X) / 2, my = (y0 - Y) / 2, tx = cp * mx + sp * my, ty = -sp * mx + cp * my, q = tx * tx / (rw * rw) + ty * ty / (rh * rh), W = rw, H = rh; if (q > 1) { q = Math.Sqrt(q); W *= q; H *= q; }
            double ax = (cp * x0 + sp * y0) / W, ay = (-sp * x0 + cp * y0) / H, bx = (cp * X + sp * Y) / W, by = (-sp * X + cp * Y) / H, dx = bx - ax, dy = by - ay, f = Math.Sqrt(Math.Max(1 / (dx * dx + dy * dy) - 0.25, 0)); if (!sweep != large) f = -f; dx *= f; dy *= f; double ox = (ax + bx) / 2 - dy, oy = (ay + by) / 2 + dx, a0 = Math.Atan2(ay - oy, ax - ox), d = Math.Atan2(by - oy, bx - ox) - a0; if (d < 0 && sweep) d += Math.PI * 2; else if (d > 0 && !sweep) d -= Math.PI * 2;
            if (Math.Abs(d) < Math.PI / 1e6) { LineTo(x, y); return; } int k = (int)Math.Ceiling((float)Math.Abs(d / (2 * Math.PI / 3))); double e = d / k, t = Math.Tan(e / 2), w = Math.Sqrt(0.5 + Math.Cos(e) / 2); bool whole = Math.Abs(Math.PI / 2 - Math.Abs(e)) < 1 / 4096.0 && W == Math.Floor(W) && H == Math.Floor(H) && X == Math.Floor(X) && Y == Math.Floor(Y);
            for (int i = 1; i <= k; i++) { double c = Math.Cos(a0 + e * i), s = Math.Sin(a0 + e * i); if (Math.Abs(c) < 1 / 65536.0) c = 0; if (Math.Abs(s) < 1 / 65536.0) s = 0; double u = (c + ox + t * s) * W, v = (s + oy - t * c) * H, g = (c + ox) * W, h = (s + oy) * H, px = cp * u - sp * v, py = sp * u + cp * v, ex = cp * g - sp * h, ey = sp * g + cp * h; if (whole) { px = Math.Floor(px + 0.5); py = Math.Floor(py + 0.5); ex = Math.Floor(ex + 0.5); ey = Math.Floor(ey + 0.5); } if (i == k) { ex = x; ey = y; } ConicTo(px, py, ex, ey, w); }
        }

        /// <summary>Reads the d attribute of an svg path.</summary>
        public static PathData Parse(string d)
        {
            var p = new PathData(); if (d == null) return p; int i = 0, L = d.Length; char cmd = '\0'; double qx = 0, qy = 0; char last = '\0';
            bool Num(out double v) { while (i < L && (d[i] <= ' ' || d[i] == ',')) i++; int s = i; if (i < L && (d[i] == '-' || d[i] == '+')) i++; bool dot = false, dig = false; while (i < L) { char c = d[i]; if (c >= '0' && c <= '9') { dig = true; i++; } else if (c == '.' && !dot) { dot = true; i++; } else if ((c == 'e' || c == 'E') && dig) { i++; if (i < L && (d[i] == '-' || d[i] == '+')) i++; } else break; } if (!dig) { i = s; v = 0; return false; } v = Txt.Num(d, s, i); return true; }
            bool Flag() { while (i < L && (d[i] <= ' ' || d[i] == ',')) i++; return i < L && d[i++] == '1'; }
            while (true)
            {
                while (i < L && (d[i] <= ' ' || d[i] == ',')) i++; if (i >= L) break; char c = d[i]; if (char.IsLetter(c)) { cmd = c; i++; } else if (cmd == 'M') cmd = 'L'; else if (cmd == 'm') cmd = 'l'; else if (cmd == '\0' || cmd == 'z' || cmd == 'Z') break;
                bool rel = cmd >= 'a'; double X = rel ? p.cx : 0, Y = rel ? p.cy : 0, a, b, e, f, x, y; char u = char.ToUpperInvariant(cmd);
                switch (u)
                {
                    case 'M': if (!Num(out x) || !Num(out y)) return p; p.MoveTo(X + x, Y + y); break;
                    case 'L': if (!Num(out x) || !Num(out y)) return p; p.LineTo(X + x, Y + y); break;
                    case 'H': if (!Num(out x)) return p; p.LineTo(X + x, p.cy); break;
                    case 'V': if (!Num(out y)) return p; p.LineTo(p.cx, Y + y); break;
                    case 'C': if (!Num(out a) || !Num(out b) || !Num(out e) || !Num(out f) || !Num(out x) || !Num(out y)) return p; qx = X + e; qy = Y + f; p.CubicTo(X + a, Y + b, qx, qy, X + x, Y + y); break;
                    case 'S': if (!Num(out e) || !Num(out f) || !Num(out x) || !Num(out y)) return p; { double r = p.cx, s = p.cy; if (last == 'C' || last == 'S') { r = 2 * p.cx - qx; s = 2 * p.cy - qy; } qx = X + e; qy = Y + f; p.CubicTo(r, s, qx, qy, X + x, Y + y); } break;
                    case 'Q': if (!Num(out a) || !Num(out b) || !Num(out x) || !Num(out y)) return p; qx = X + a; qy = Y + b; p.QuadTo(qx, qy, X + x, Y + y); break;
                    case 'T': if (!Num(out x) || !Num(out y)) return p; { double r = p.cx, s = p.cy; if (last == 'Q' || last == 'T') { r = 2 * p.cx - qx; s = 2 * p.cy - qy; } qx = r; qy = s; p.QuadTo(r, s, X + x, Y + y); } break;
                    case 'A': { if (!Num(out a) || !Num(out b) || !Num(out e)) return p; bool g = Flag(), w = Flag(); if (!Num(out x) || !Num(out y)) return p; p.SvgArc(a, b, e, g, w, X + x, Y + y); } break;
                    case 'Z': p.Close(); break;
                    default: return p;
                }
                last = u;
            }
            return p;
        }

        /// <summary>Moves the last point.</summary>
        public void SetLast(double x, double y) { if (m < 2 || ops[n - 1] == Op.Close) { LineTo(x, y); return; } int k = ops[n - 1] == Op.Conic ? m - 3 : m - 2; pt[k] = x; pt[k + 1] = y; cx = x; cy = y; }
        /// <summary>Runs back along the last part of another path, whose end is the current point.</summary>
        public void Back(PathData o)
        {
            int k = o.m; for (int i = o.n - 1; i > 0; i--) { double px, py; var a = o.ops[i]; int len = a == Op.Line ? 2 : a == Op.Quad ? 4 : a == Op.Cubic ? 6 : a == Op.Conic ? 5 : 0; if (a == Op.Move) return; if (a == Op.Close) continue; int s = k - len; int e = o.ops[i - 1] == Op.Conic ? s - 3 : s - 2; px = o.pt[e]; py = o.pt[e + 1]; switch (a) { case Op.Line: LineTo(px, py); break; case Op.Quad: QuadTo(o.pt[s], o.pt[s + 1], px, py); break; case Op.Conic: ConicTo(o.pt[s], o.pt[s + 1], px, py, o.pt[s + 4]); break; case Op.Cubic: CubicTo(o.pt[s + 2], o.pt[s + 3], o.pt[s], o.pt[s + 1], px, py); break; } k = s; }
        }
        /// <summary>Adds the operations i to j of another path, whose numbers start at k.</summary>
        public void Part(PathData o, int i, int j, int k)
        {
            var p = o.pt; for (; i < j; i++) switch (o.ops[i]) { case Op.Move: MoveTo(p[k], p[k + 1]); k += 2; break; case Op.Line: LineTo(p[k], p[k + 1]); k += 2; break; case Op.Quad: QuadTo(p[k], p[k + 1], p[k + 2], p[k + 3]); k += 4; break; case Op.Conic: ConicTo(p[k], p[k + 1], p[k + 2], p[k + 3], p[k + 4]); k += 5; break; case Op.Cubic: CubicTo(p[k], p[k + 1], p[k + 2], p[k + 3], p[k + 4], p[k + 5]); k += 6; break; default: Close(); break; }
        }
        /// <summary>The box around all points under a matrix, those beside the curves too.</summary>
        public bool Around(in Mat t, out double x0, out double y0, out double x1, out double y1)
        {
            x0 = y0 = 1e30; x1 = y1 = -1e30; int k = 0; for (int i = 0; i < n; i++) { int c = ops[i] == Op.Close ? 0 : ops[i] == Op.Quad || ops[i] == Op.Conic ? 2 : ops[i] == Op.Cubic ? 3 : 1; for (int j = 0; j < c; j++, k += 2) { t.Map(pt[k], pt[k + 1], out double x, out double y); if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } if (ops[i] == Op.Conic) k++; } return x1 >= x0;
        }

        /// <summary>Adds another path. join: its first point is reached by a line, as arcs do it.</summary>
        public void Append(PathData o, in Mat t, bool join = false)
        {
            int k = 0; double a, b, c, d, e, f; for (int i = 0; i < o.n; i++) switch (o.ops[i])
                {
                    case Op.Move: t.Map(o.pt[k], o.pt[k + 1], out a, out b); k += 2; if (join && i == 0 && has) LineTo(a, b); else MoveTo(a, b); break; case Op.Line: t.Map(o.pt[k], o.pt[k + 1], out a, out b); k += 2; LineTo(a, b); break;
                    case Op.Quad: t.Map(o.pt[k], o.pt[k + 1], out a, out b); t.Map(o.pt[k + 2], o.pt[k + 3], out c, out d); k += 4; QuadTo(a, b, c, d); break; case Op.Conic: t.Map(o.pt[k], o.pt[k + 1], out a, out b); t.Map(o.pt[k + 2], o.pt[k + 3], out c, out d); ConicTo(a, b, c, d, o.pt[k + 4]); k += 5; break;
                    case Op.Cubic: t.Map(o.pt[k], o.pt[k + 1], out a, out b); t.Map(o.pt[k + 2], o.pt[k + 3], out c, out d); t.Map(o.pt[k + 4], o.pt[k + 5], out e, out f); k += 6; CubicTo(a, b, c, d, e, f); break; case Op.Close: Close(); break;
                }
        }
        public void Append(PathData o) => Append(o, Mat.Id);

        /// <summary>Straight pieces under a matrix. tol is the greatest distance to the true curve in pixels.</summary>
        public void Flatten(Poly o, in Mat t, double tol = 0.02)
        {
            int k = 0; double x = 0, y = 0;
            for (int i = 0; i < n; i++)
                switch (ops[i])
                {
                    case Op.Move: t.Map(pt[k], pt[k + 1], out x, out y); k += 2; o.Start(x, y); break;
                    case Op.Line: t.Map(pt[k], pt[k + 1], out x, out y); k += 2; o.Add(x, y); break;
                    case Op.Quad: { t.Map(pt[k], pt[k + 1], out double a, out double b); t.Map(pt[k + 2], pt[k + 3], out double c, out double d); k += 4; double dd = Math.Sqrt((x - 2 * a + c) * (x - 2 * a + c) + (y - 2 * b + d) * (y - 2 * b + d)); int N = Math.Min(128, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dd / (4 * tol))))); for (int j = 1; j <= N; j++) { double s = (double)j / N, r = 1 - s; o.Add(r * r * x + 2 * r * s * a + s * s * c, r * r * y + 2 * r * s * b + s * s * d, j < N); } x = c; y = d; } break;
                    case Op.Cubic: { t.Map(pt[k], pt[k + 1], out double a, out double b); t.Map(pt[k + 2], pt[k + 3], out double c, out double d); t.Map(pt[k + 4], pt[k + 5], out double e, out double f); k += 6; double d1 = Math.Sqrt((x - 2 * a + c) * (x - 2 * a + c) + (y - 2 * b + d) * (y - 2 * b + d)), d2 = Math.Sqrt((a - 2 * c + e) * (a - 2 * c + e) + (b - 2 * d + f) * (b - 2 * d + f)); int N = Math.Min(256, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(0.75 * Math.Max(d1, d2) / tol)))); for (int j = 1; j <= N; j++) { double s = (double)j / N, r = 1 - s, A = r * r * r, B = 3 * r * r * s, C = 3 * r * s * s, D = s * s * s; o.Add(A * x + B * a + C * c + D * e, A * y + B * b + C * d + D * f, j < N); } x = e; y = f; } break;
                    case Op.Conic: { t.Map(pt[k], pt[k + 1], out double a, out double b); t.Map(pt[k + 2], pt[k + 3], out double c, out double d); double w = pt[k + 4]; k += 5; double dd = Math.Sqrt((x - 2 * a + c) * (x - 2 * a + c) + (y - 2 * b + d) * (y - 2 * b + d)); int N = Math.Min(128, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dd / (4 * tol))))); for (int j = 1; j <= N; j++) { double s = (double)j / N, r = 1 - s, A = r * r, B = 2 * r * s * w, C = s * s, D = A + B + C; o.Add((A * x + B * a + C * c) / D, (A * y + B * b + C * d) / D, j < N); } x = c; y = d; } break;
                    case Op.Close: o.Shut(); if (o.sub > 0) { x = o.x[o.from[o.sub - 1]]; y = o.y[o.from[o.sub - 1]]; } break;
                }
        }
        public long Hash() { unchecked { long h = 1469598103934665603; for (int i = 0; i < n; i++) h = (h ^ (byte)ops[i]) * 1099511628211; for (int i = 0; i < m; i++) h = (h ^ BitConverter.DoubleToInt64Bits(pt[i])) * 1099511628211; return h; } }
    }

    /// <summary>x' = a x + c y + e, y' = b x + d y + f</summary>
    public struct Mat
    {
        public double a, b, c, d, e, f;
        public Mat(double a, double b, double c, double d, double e, double f) { this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; }
        public static readonly Mat Id = new Mat(1, 0, 0, 1, 0, 0);
        public void Map(double x, double y, out double X, out double Y) { X = a * x + c * y + e; Y = b * x + d * y + f; }
        /// <summary>First m, then this.</summary>
        public Mat Of(in Mat m) => new Mat(a * m.a + c * m.b, b * m.a + d * m.b, a * m.c + c * m.d, b * m.c + d * m.d, a * m.e + c * m.f + e, b * m.e + d * m.f + f);
        public static Mat Move(double x, double y) => new Mat(1, 0, 0, 1, x, y);
        public static Mat Scale(double x, double y) => new Mat(x, 0, 0, y, 0, 0);
        public static Mat Turn(double r) { double c = Math.Cos(r), s = Math.Sin(r); if (Math.Abs(c) < 1e-15) c = 0; if (Math.Abs(s) < 1e-15) s = 0; return new Mat(c, s, -s, c, 0, 0); }
        public bool Inverse(out Mat r) { double D = a * d - b * c; if (Math.Abs(D) < 1e-12) { r = Id; return false; } D = 1 / D; r = new Mat(d * D, -b * D, -c * D, a * D, (c * f - d * e) * D, (b * e - a * f) * D); return true; }
        public bool OnlyMoves => a == 1 && b == 0 && c == 0 && d == 1;
        public bool Straight => b == 0 && c == 0;
        public bool Same(in Mat o) => a == o.a && b == o.b && c == o.c && d == o.d && e == o.e && f == o.f;
        public double Size => Math.Sqrt(Math.Abs(a * d - b * c));
    }

    /// <summary>Polylines in pixels: the result of flattening and what the pen works on.</summary>
    internal sealed class Poly
    {
        public double[] x = new double[256], y = new double[256]; public bool[] soft = new bool[256]; public int n, sub; public int[] from = new int[16]; public bool[] shut = new bool[16]; // soft: a point inside a curve, joined smoothly
        public void Clear() { n = sub = 0; }
        public int End(int s) => s + 1 < sub ? from[s + 1] : n;
        public void Start(double a, double b) { if (sub == from.Length) { Array.Resize(ref from, sub * 2); Array.Resize(ref shut, sub * 2); } from[sub] = n; shut[sub++] = false; Put(a, b, false); }
        void Put(double a, double b, bool s) { if (n == x.Length) { Array.Resize(ref x, n * 2); Array.Resize(ref y, n * 2); Array.Resize(ref soft, n * 2); } x[n] = a; y[n] = b; soft[n++] = s; }
        public void Add(double a, double b, bool s = false) { if (sub == 0) { Start(a, b); return; } Put(a, b, s); }
        public void Shut() { if (sub > 0) shut[sub - 1] = true; }

        public bool Bounds(out double x0, out double y0, out double x1, out double y1) { x0 = y0 = 1e30; x1 = y1 = -1e30; for (int i = 0; i < n; i++) { if (x[i] < x0) x0 = x[i]; if (x[i] > x1) x1 = x[i]; if (y[i] < y0) y0 = y[i]; if (y[i] > y1) y1 = y[i]; } return n > 0; }
        public void Fill(Raster r, double dx, double dy) { for (int s = 0; s < sub; s++) { int a = from[s], e = End(s); if (e - a < 2) continue; r.MoveTo(F(x[a] - dx), F(y[a] - dy)); for (int i = a + 1; i < e; i++) r.LineTo(F(x[i] - dx), F(y[i] - dy)); r.Close(); } }
        static int F(double v) => (int)Math.Floor(v * 256 + 0.5);

        /// <summary>Cuts into dashes. Lengths are measured in the units of the points.</summary>
        public void Dash(Poly o, double[] pat, double off)
        {
            double tot = 0; foreach (double v in pat) tot += v; if (!(tot > 0)) { Copy(o); return; } int np = pat.Length; bool odd = (np & 1) == 1; double cyc = odd ? tot * 2 : tot; off %= cyc; if (off < 0) off += cyc;
            for (int s = 0; s < sub; s++)
            {
                int a = from[s], e = End(s), cnt = e - a; if (cnt < 2) continue; int k = 0; double left = off; while (left >= pat[k % np]) { left -= pat[k % np]; k++; if (k > 100000) return; } double rem = pat[k % np] - left; bool on = (k & 1) == 0; int seg = shut[s] ? cnt : cnt - 1; bool began = false; int firstSub = -1; bool firstOn = on;
                if (on) { firstSub = o.sub; o.Start(x[a], y[a]); began = true; }
                for (int i = 0; i < seg; i++)
                {
                    int p = a + i, q = i + 1 < cnt ? a + i + 1 : a; double X = x[p], Y = y[p], dx = x[q] - X, dy = y[q] - Y, len = Math.Sqrt(dx * dx + dy * dy), pos = 0; if (len < 1e-12) continue;
                    while (len - pos > rem) { pos += rem; double t = pos / len, ax = X + dx * t, ay = Y + dy * t; if (on) o.Add(ax, ay); k++; on = !on; rem = pat[k % np]; if (on) { o.Start(ax, ay); began = true; } if (rem <= 0) { if (on) { } k++; on = !on; rem = pat[k % np]; if (rem <= 0) return; if (on) o.Start(ax, ay); } }
                    rem -= len - pos; if (on) o.Add(x[q], y[q], q != a && soft[q]);
                }
                if (shut[s] && on && firstOn && firstSub >= 0 && o.sub - 1 > firstSub && began) { int l = o.sub - 1, la = o.from[l], ln = o.n - la, fa = o.from[firstSub], fe = o.End(firstSub); for (int i = fa + 1; i < fe; i++) o.Add(o.x[i], o.y[i], o.soft[i]); _ = ln; o.Drop(firstSub); } // the last dash runs on into the first
            }
        }
        void Drop(int s) { int a = from[s], e = End(s), k = e - a; for (int i = e; i < n; i++) { x[i - k] = x[i]; y[i - k] = y[i]; soft[i - k] = soft[i]; } n -= k; for (int i = s + 1; i < sub; i++) { from[i - 1] = from[i] - k; shut[i - 1] = shut[i]; } sub--; }
        void Copy(Poly o) { for (int s = 0; s < sub; s++) { int a = from[s], e = End(s); o.Start(x[a], y[a]); for (int i = a + 1; i < e; i++) o.Add(x[i], y[i], soft[i]); if (shut[s]) o.Shut(); } }
    }

    internal enum Cap : byte { Butt, Round, Square }
    internal enum Join : byte { Miter, Round, Bevel }

    /// <summary>Turns polylines into the outline of a pen stroke.</summary>
    internal static class Pen
    {
        static double[] lx, ly, nx, ny; // cleaned points and unit normals of one line

        /// <summary>Works in the space the points are in; the outline is mapped with t when written (the pen may be bent by the matrix).</summary>
        public static void Stroke(Poly src, Poly dst, double width, Cap cap, Join join, double miter, in Mat t, double scale)
        {
            double r = width / 2; if (!(r > 0)) return; if (lx == null || lx.Length < src.n + 2) { int m = Math.Max(256, src.n + 64); lx = new double[m]; ly = new double[m]; nx = new double[m]; ny = new double[m]; }
            double step = Math.Acos(Math.Max(-1, 1 - Math.Min(1, 0.03 / Math.Max(0.05, r * scale)))) * 2; if (step > 0.8) step = 0.8; // angle of one piece of a round end
            for (int s = 0; s < src.sub; s++)
            {
                int a = src.from[s], e = src.End(s), n = 0; bool shut = src.shut[s];
                for (int i = a; i < e; i++) { double x = src.x[i], y = src.y[i]; if (n > 0 && Math.Abs(x - lx[n - 1]) < 1e-9 && Math.Abs(y - ly[n - 1]) < 1e-9) continue; lx[n] = x; ly[n] = y; n++; }
                if (shut && n > 1 && Math.Abs(lx[0] - lx[n - 1]) < 1e-9 && Math.Abs(ly[0] - ly[n - 1]) < 1e-9) n--;
                if (n == 1)
                { // a point: only round and square ends show
                    if (e - a < 2 && !shut) continue; if (cap == Cap.Round) { Ring(dst, lx[0], ly[0], r, t, step); } else if (cap == Cap.Square) { Put(dst, lx[0] - r, ly[0] - r, t, true); Put(dst, lx[0] + r, ly[0] - r, t, false); Put(dst, lx[0] + r, ly[0] + r, t, false); Put(dst, lx[0] - r, ly[0] + r, t, false); dst.Shut(); } continue;
                }
                if (n < 2) continue; int seg = shut && n > 2 ? n : n - 1; if (n == 2) shut = false;
                for (int i = 0; i < seg; i++) { int j = i + 1 < n ? i + 1 : 0; double dx = lx[j] - lx[i], dy = ly[j] - ly[i], l = Math.Sqrt(dx * dx + dy * dy); nx[i] = dy / l; ny[i] = -dx / l; }
                if (shut)
                {
                    bool first = true; for (int i = 0; i < n; i++) { int p = i == 0 ? n - 1 : i - 1; Corner(dst, lx[i], ly[i], nx[p], ny[p], nx[i], ny[i], r, join, miter, t, step, ref first); } dst.Shut();
                    first = true; for (int i = n - 1; i >= 0; i--) { int p = i == 0 ? n - 1 : i - 1; Corner(dst, lx[i], ly[i], -nx[i], -ny[i], -nx[p], -ny[p], r, join, miter, t, step, ref first); } dst.Shut();
                }
                else
                {
                    bool first = true; Put(dst, lx[0] + nx[0] * r, ly[0] + ny[0] * r, t, true); first = false;
                    for (int i = 1; i < n - 1; i++) Corner(dst, lx[i], ly[i], nx[i - 1], ny[i - 1], nx[i], ny[i], r, join, miter, t, step, ref first);
                    End(dst, lx[n - 1], ly[n - 1], nx[n - 2], ny[n - 2], r, cap, t, step);
                    for (int i = n - 2; i > 0; i--) Corner(dst, lx[i], ly[i], -nx[i], -ny[i], -nx[i - 1], -ny[i - 1], r, join, miter, t, step, ref first);
                    End(dst, lx[0], ly[0], -nx[0], -ny[0], r, cap, t, step); dst.Shut();
                }
            }
        }
        static void Put(Poly d, double x, double y, in Mat t, bool start) { t.Map(x, y, out double X, out double Y); if (start) d.Start(X, Y); else d.Add(X, Y); }
        static void Ring(Poly d, double x, double y, double r, in Mat t, double step) { int k = Math.Max(8, (int)Math.Ceiling(Math.PI * 2 / step)); for (int i = 0; i < k; i++) { double a = Math.PI * 2 * i / k; Put(d, x + Math.Cos(a) * r, y + Math.Sin(a) * r, t, i == 0); } d.Shut(); }
        static void End(Poly d, double x, double y, double a, double b, double r, Cap cap, in Mat t, double step)
        { // from the right side (normal a,b) round to the left one
            if (cap == Cap.Round) { double w = Math.Atan2(b, a); int k = Math.Max(4, (int)Math.Ceiling(Math.PI / step)); for (int i = 0; i <= k; i++) { double q = w + Math.PI * i / k; Put(d, x + Math.Cos(q) * r, y + Math.Sin(q) * r, t, false); } }
            else if (cap == Cap.Square) { double u = -b * r, v = a * r; Put(d, x + a * r, y + b * r, t, false); Put(d, x + a * r + u, y + b * r + v, t, false); Put(d, x - a * r + u, y - b * r + v, t, false); Put(d, x - a * r, y - b * r, t, false); }
            else { Put(d, x + a * r, y + b * r, t, false); Put(d, x - a * r, y - b * r, t, false); }
        }
        static void Corner(Poly d, double x, double y, double a0, double b0, double a1, double b1, double r, Join join, double miter, in Mat t, double step, ref bool first)
        {
            double cross = a0 * b1 - b0 * a1, dot = a0 * a1 + b0 * b1; bool f = first; first = false;
            if (cross <= 0 && !(dot < -0.999999)) { if (cross > -1e-7) { Put(d, x + a1 * r, y + b1 * r, t, f); return; } Put(d, x + a0 * r, y + b0 * r, t, f); if (dot < 0.9) Put(d, x, y, t, false); Put(d, x + a1 * r, y + b1 * r, t, false); return; } // inner side
            Put(d, x + a0 * r, y + b0 * r, t, f); if (dot > 0.9999) { Put(d, x + a1 * r, y + b1 * r, t, false); return; }
            if (join == Join.Round) { double w = Math.Atan2(b0, a0), z = Math.Atan2(cross, dot); if (z < 0) z += Math.PI * 2; int k = (int)Math.Ceiling(z / step); for (int i = 1; i < k; i++) { double q = w + z * i / k; Put(d, x + Math.Cos(q) * r, y + Math.Sin(q) * r, t, false); } }
            else if (join == Join.Miter) { double s2 = (1 + dot) / 2; /* cos² of half the turn = sin² of half the corner */ if (s2 > 1e-9 && 1 / s2 <= miter * miter) { double k = r / (1 + dot); Put(d, x + (a0 + a1) * k, y + (b0 + b1) * k, t, false); } }
            Put(d, x + a1 * r, y + b1 * r, t, false);
        }
    }

    /// <summary>The browser's blur of masks, step by step the same: up to 2 pixels a true bell curve with a few fixed factors, above that three running averages.</summary>
    internal static class Blur
    {
        static uint[] tmp, ring; static readonly System.Collections.Generic.Dictionary<int, int[]> kern = new System.Collections.Generic.Dictionary<int, int[]>();
        public static bool None(double sigma) => sigma * 3 <= 1;
        static int Window(double sigma) => Math.Max(1, (int)Math.Floor(sigma * 3 * Math.Sqrt(2 * Math.PI) / 4 + 0.5));
        /// <summary>How far a blur reaches beyond the shape.</summary>
        public static int Reach(double sigma) { if (None(sigma)) return 0; if (sigma < 2) return Kernel(sigma).Length - 1; int w = Window(sigma); return (w & 1) == 1 ? 3 * ((w - 1) / 2) : 3 * (w / 2) - 1; }
        static double Bessel(int n, double x) { double t = 1, s; for (int i = 1; i <= n; i++) t *= x / 2 / i; s = t; for (int i = 1; i < 40; i++) { t *= x * x / 4 / (i * (double)(i + n)); s += t; if (t < s * 1e-17) break; } return s; }
        /// <summary>Factors for the middle and one side, in 1/65536.</summary>
        static int[] Kernel(double sigma)
        {
            int key = (int)Math.Round(sigma * 4096); if (kern.TryGetValue(key, out var r)) return r; double v = sigma * sigma, d = Math.Exp(v); var g = new double[8]; g[0] = Bessel(0, v) / d; g[1] = Bessel(1, v) / d; int n = 1; while (g[n] > 1.0 / 255 && n < 6) { g[n + 1] = Bessel(n + 1, v) / d; n++; }
            double sum = 0; for (int i = n - 1; i >= 1; i--) sum += 2 * g[i]; sum += g[0]; for (int i = 0; i < n; i++) g[i] /= sum; sum = 0; for (int i = n - 1; i >= 1; i--) sum += 2 * g[i]; g[0] = 1 - sum; r = new int[n]; for (int i = 0; i < n; i++) r[i] = (int)Math.Floor(g[i] * 65536 + 0.5); kern[key] = r; return r;
        }
        /// <summary>Blurs one channel in place. The picture must already have room for the blur at its edges.</summary>
        public static void Run(byte[] a, int w, int h, double sigma)
        {
            if (None(sigma) || w <= 0 || h <= 0) return; if (tmp == null || tmp.Length < w * h) tmp = new uint[w * h + w * h / 2]; if (sigma < 2) { Small(a, w, h, Kernel(sigma)); return; } int win = Window(sigma), b = Reach(sigma); ulong wt = (ulong)Math.Round(1.0 / ((win & 1) == 1 ? (double)win * win * win : (double)win * win * win + (double)win * win) * 4294967296.0); int p0 = win - 1, p2 = (win & 1) == 1 ? win - 1 : win; if (ring == null || ring.Length < p0 * 2 + p2 + 3) ring = new uint[p0 * 2 + p2 + 64]; var t = tmp;
            for (int y = 0; y < h; y++) { int o = y * w, e = o + w; while (o < e && a[o] == 0) o++; if (o == e) { for (int x = 0; x < w; x++) t[x * h + y] = 0; continue; } Line(a, null, y * w, 1, w, t, y, h, b, p0, p2, wt); }
            for (int x = 0; x < w; x++) Line(null, t, x * h, 1, h, null, x, w, b, p0, p2, wt, a);
        }
        static void Line(byte[] a, uint[] s, int at, int step, int n, uint[] d, int o, int od, int b, int p0, int p2, ulong wt, byte[] da = null)
        {
            Array.Clear(ring, 0, p0 * 2 + p2 + 3); var r = ring; int c0 = 0, c1 = p0, c2 = p0 * 2, e0 = p0, e1 = p0 * 2, e2 = p0 * 2 + p2; uint s0 = 0, s1 = 0, s2 = 0; for (int i = 0; i < n + b; i++) { uint v = i < n ? a != null ? a[at + i * step] : s[at + i * step] : 0; s0 += v; s1 += s0; s2 += s1; if (i >= b) { uint q = (uint)(wt * s2 + 2147483648UL >> 32); if (d != null) d[o] = q; else da[o] = (byte)q; o += od; } s2 -= r[c2]; r[c2] = s1; if (++c2 == e2) c2 = e1; s1 -= r[c1]; r[c1] = s0; if (++c1 == e1) c1 = e0; s0 -= r[c0]; r[c0] = v; if (++c0 == e0) c0 = 0; }
        }
        static void Small(byte[] a, int w, int h, int[] k)
        {
            int r = k.Length - 1; var t = tmp; for (int y = 0; y < h; y++) { int o = y * w; bool any = false; for (int x = 0; x < w; x++) any |= a[o + x] != 0; if (!any) { Array.Clear(t, o, w); continue; } for (int x = 0; x < w; x++) { uint s = (uint)a[o + x] * 256 * (uint)k[0] >> 16; for (int i = 1; i <= r; i++) { if (x >= i) s += (uint)a[o + x - i] * 256 * (uint)k[i] >> 16; if (x + i < w) s += (uint)a[o + x + i] * 256 * (uint)k[i] >> 16; } t[o + x] = s; } }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int o = y * w + x; uint s = (uint)((ulong)t[o] * (uint)k[0] >> 16); for (int i = 1; i <= r; i++) { if (y >= i) s += (uint)((ulong)t[o - i * w] * (uint)k[i] >> 16); if (y + i < h) s += (uint)((ulong)t[o + i * w] * (uint)k[i] >> 16); } s = s + 128 >> 8; a[o] = (byte)(s > 255 ? 255 : s); }
        }
    }
}
