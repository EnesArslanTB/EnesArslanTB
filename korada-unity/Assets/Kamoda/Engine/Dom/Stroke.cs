// From a line to its outline, the way the browser's raster library does it (after Skia's path stroker): the two sides of a curve are followed by plain curves
// that stay within a quarter of a pixel, corners run through the corner point on their inner side, round ends are pieces of circles.
// Dashes are cut out of the curves themselves. Lines of one pixel or less are drawn as hairlines with less colour.
using System;

namespace Korada.Dom
{
    internal struct F2
    {
        public float x, y; public F2(float a, float b) { x = a; y = b; } public static F2 operator +(F2 a, F2 b) => new F2(a.x + b.x, a.y + b.y); public static F2 operator -(F2 a, F2 b) => new F2(a.x - b.x, a.y - b.y); public static F2 operator *(F2 a, float k) => new F2(a.x * k, a.y * k); public static F2 operator -(F2 a) => new F2(-a.x, -a.y);
        public float Dot(F2 b) => x * b.x + y * b.y; public float Cross(F2 b) => x * b.y - y * b.x; public bool Zero => x == 0 && y == 0; public bool Is(F2 b) => x == b.x && y == b.y; public float Far(F2 b) { float u = x - b.x, v = y - b.y; return u * u + v * v; } public bool Near(F2 b, float tol) => Math.Abs(x - b.x) <= tol && Math.Abs(y - b.y) <= tol;
        /// <summary>The same direction with this length; false for no direction.</summary>
        public bool Long(float l) { double d = Math.Sqrt((double)x * x + (double)y * y); if (!(d > 0)) return false; d = l / d; float a = (float)(x * d), b = (float)(y * d); if (a == 0 && b == 0 || float.IsInfinity(a) || float.IsInfinity(b)) return false; x = a; y = b; return true; }
        public static F2 Mid(F2 a, F2 b, float t) => new F2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
    }

    internal sealed class Stroker
    {
        const float Tiny = 1f / 4096, Root = 0.707106781f;
        struct Q { public F2 a, b, c, ta, tc; public float t0, tm, t1; public bool s0, s1, opp; public bool Init(float p, float q) { t0 = p; tm = (p + q) * 0.5f; t1 = q; s0 = s1 = false; return t0 < tm && tm < t1; } }
        readonly PathData inner = new PathData(); PathData outer; float R, invMiter, inv, inv2, res; int seg, depth; bool prevLine, joined, found, left; F2 n0, u0, np, up, first, prev, out0; Cap cap; Join join;
        F2 c0, c1, c2, c3; float w; int kind; // the curve in work: 2 plain, 3 cubic, 4 weighted

        /// <summary>Writes the outline of src, drawn with a pen of this width, to dst. scale: pixels per unit, for the exactness.</summary>
        public void Run(PathData src, PathData dst, double width, Cap c, Join j, double miter, double scale)
        {
            dst.Clear(); R = (float)(width / 2); if (!(R > 0)) return; outer = dst; cap = c; join = j; invMiter = 0; if (j == Join.Miter) { if (miter <= 1) join = Join.Bevel; else invMiter = (float)(1 / miter); } res = (float)scale; inv = 1f / (res * 4); inv2 = inv * inv; seg = -1; depth = 0; prevLine = false; inner.Clear();
            var p = src.pt; int k = 0; F2 at = default, start = default; bool line = false; for (int i = 0; i < src.n; i++) switch (src.ops[i])
                {
                    case PathData.Op.Move: at = start = P(p, k); k += 2; if (seg > 0) Finish(false, false); seg = 0; first = prev = at; joined = false; break;
                    case PathData.Op.Line: at = P(p, k); k += 2; LineTo(at, src, i + 1, k); line = true; break;
                    case PathData.Op.Quad: { F2 a = P(p, k), b = P(p, k + 2); k += 4; Curve(2, a, b, default, 1); at = b; line = false; break; }
                    case PathData.Op.Conic: { F2 a = P(p, k), b = P(p, k + 2); float q = (float)p[k + 4]; k += 5; Curve(4, a, b, default, q); at = b; line = false; break; }
                    case PathData.Op.Cubic: { F2 a = P(p, k), b = P(p, k + 2), d = P(p, k + 4); k += 6; Curve(3, a, b, d, 1); at = d; line = false; break; }
                    case PathData.Op.Close: if (!at.Is(start)) { LineTo(start, src, i, k); line = true; at = start; } if (seg == 0 && cap != Cap.Butt) { LineTo(first, null, 0, 0); line = true; break; } Finish(true, line); break;
                }
            Finish(false, line); outer = null;
        }
        static F2 P(double[] p, int k) => new F2((float)p[k], (float)p[k + 1]);
        bool Normal(F2 a, F2 b, out F2 n, out F2 u) { u = (b - a) * res; if (!u.Long(1)) { n = default; return false; } u = new F2(u.y, -u.x); n = u * R; return true; }
        bool Pre(F2 p, out F2 n, out F2 u, bool line)
        {
            if (!Normal(prev, p, out n, out u)) { if (cap == Cap.Butt) return false; n = new F2(R, 0); u = new F2(1, 0); } // a point has no direction: upright
            if (seg == 0) { n0 = n; u0 = u; out0 = prev + n; outer.MoveTo(out0.x, out0.y); F2 i = prev - n; inner.MoveTo(i.x, i.y); } else Corner(outer, inner, up, prev, u, prevLine, line, join); prevLine = line; return true;
        }
        void Post(F2 p, F2 n, F2 u) { joined = true; prev = p; up = u; np = n; seg++; }
        void Finish(bool close, bool line)
        {
            if (seg > 0)
            {
                if (close) { Corner(outer, inner, up, prev, u0, prevLine, line, join); outer.Close(); double x = inner.CX, y = inner.CY; outer.MoveTo(x, y); outer.Back(inner); outer.Close(); }
                else { End(prev, np, new F2((float)inner.CX, (float)inner.CY), line); outer.Back(inner); End(first, -n0, out0, prevLine); outer.Close(); }
            }
            inner.Clear(); seg = -1;
        }
        void LineTo(F2 p, PathData src, int op, int k)
        {
            if (seg < 0) return; bool teeny = prev.Near(p, Tiny * inv); if (teeny && (cap == Cap.Butt || joined || src != null && Ahead(src, op, k, p))) return; if (!Pre(p, out F2 n, out F2 u, true)) return; F2 a = p + n, b = p - n; outer.LineTo(a.x, a.y); inner.LineTo(b.x, b.y); Post(p, n, u);
        }
        /// <summary>Does the line go on to somewhere else?</summary>
        static bool Ahead(PathData s, int i, int k, F2 at) { for (; i < s.n; i++) { int c; switch (s.ops[i]) { case PathData.Op.Line: c = 1; break; case PathData.Op.Quad: case PathData.Op.Conic: c = 2; break; case PathData.Op.Cubic: c = 3; break; default: return false; } for (int j = 0; j < c; j++) if (!P(s.pt, k + j * 2).Is(at)) return true; k += s.ops[i] == PathData.Op.Conic ? 5 : c * 2; } return false; }

        // ---- ends and corners
        void End(F2 pivot, F2 n, F2 stop, bool line)
        {
            var o = outer; if (cap == Cap.Butt) { o.LineTo(stop.x, stop.y); return; } F2 q = new F2(-n.y, n.x), c = pivot + q, a = c + n, b = c - n;
            if (cap == Cap.Round) { o.ConicTo(a.x, a.y, c.x, c.y, Root); o.ConicTo(b.x, b.y, stop.x, stop.y, Root); return; } if (line) { o.SetLast(a.x, a.y); o.LineTo(b.x, b.y); } else { o.LineTo(a.x, a.y); o.LineTo(b.x, b.y); o.LineTo(stop.x, stop.y); }
        }
        void Corner(PathData o, PathData i, F2 before, F2 pivot, F2 after, bool wasLine, bool isLine, Join j)
        {
            float dot = before.Dot(after); bool cw = before.x * after.y > before.y * after.x, straight = dot >= 0 && Math.Abs(1 - dot) <= Tiny, back = dot < 0 && Math.Abs(1 + dot) <= Tiny; if (j != Join.Bevel && straight) return; if (!cw && !(j == Join.Miter && back)) { var t = o; o = i; i = t; before = -before; after = -after; }
            if (j == Join.Round) { if (!Arc(o, before, after, !cw, pivot)) return; Inner(i, pivot, after * R); return; }
            if (j == Join.Miter && !back)
            {
                F2 mid; bool ok = true; if (dot == 0 && invMiter <= Root) mid = (before + after) * R; else { float s = (float)Math.Sqrt((1 + dot) * 0.5f); mid = default; if (s < invMiter) ok = false; else { if (dot < 0) { mid = new F2(after.y - before.y, before.x - after.x); if (!cw) mid = -mid; } else mid = before + after; mid.Long(R / s); } }
                if (ok) { mid = pivot + mid; if (wasLine) o.SetLast(mid.x, mid.y); else o.LineTo(mid.x, mid.y); } else isLine = false; F2 e = after * R; if (!isLine) o.LineTo(pivot.x + e.x, pivot.y + e.y); Inner(i, pivot, e); return;
            }
            F2 d = after * R; o.LineTo(pivot.x + d.x, pivot.y + d.y); Inner(i, pivot, d);
        }
        static void Inner(PathData i, F2 pivot, F2 after) { i.LineTo(pivot.x, pivot.y); i.LineTo(pivot.x - after.x, pivot.y - after.y); }
        /// <summary>A piece of a circle between two directions, a quarter at a time.</summary>
        bool Arc(PathData o, F2 a, F2 b, bool ccw, F2 pivot)
        {
            float x = a.Dot(b), y = a.Cross(b); if (Math.Abs(y) <= Tiny && x > 0 && (y >= 0 && !ccw || y <= 0 && ccw)) return false; if (ccw) y = -y; int q = 0; if (y == 0) q = 2; else if (x == 0) q = y > 0 ? 1 : 3; else { if (y < 0) q += 2; if (x < 0 != y < 0) q++; }
            float s = ccw ? -1 : 1; void Put(float cx, float cy, float ex, float ey, float ww) { cy *= s; ey *= s; o.ConicTo((a.x * cx - a.y * cy) * R + pivot.x, (a.y * cx + a.x * cy) * R + pivot.y, (a.x * ex - a.y * ey) * R + pivot.x, (a.y * ex + a.x * ey) * R + pivot.y, ww); }
            for (int i = 0; i < q; i++) switch (i) { case 0: Put(1, 1, 0, 1, Root); break; case 1: Put(-1, 1, -1, 0, Root); break; default: Put(-1, -1, 0, -1, Root); break; }
            F2 l = q == 0 ? new F2(1, 0) : q == 1 ? new F2(0, 1) : q == 2 ? new F2(-1, 0) : new F2(0, -1); float d = l.x * x + l.y * y; if (d < 1) { F2 off = new F2(l.x + x, l.y + y); float h = (float)Math.Sqrt((1 + d) / 2); off.Long(1 / h); if (!l.Near(off, Tiny)) { Put(off.x, off.y, x, y, h); q++; } } return q > 0;
        }

        // ---- curves
        static float ToLine(F2 p, F2 a, F2 b) { F2 d = b - a, q = p - a; float t = d.Dot(q) / d.Dot(d); return t >= 0 && t <= 1 ? new F2(a.x * (1 - t) + b.x * t, a.y * (1 - t) + b.y * t).Far(p) : p.Far(a); }
        static float Span(F2 a, F2 b) => Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
        bool Flat()
        {
            if (kind != 3) { float a = Span(c1, c0), b = Span(c2, c0), c = Span(c2, c1), m = Math.Max(a, Math.Max(b, c)); F2 p, q, r; if (a >= b && a >= c) { p = c2; q = c0; r = c1; } else if (b >= c) { p = c1; q = c0; r = c2; } else { p = c0; q = c1; r = c2; } return ToLine(p, q, r) <= m * m * 0.000005f; }
            float best = -1; int i0 = 0, i1 = 0; for (int i = 0; i < 3; i++) for (int j = i + 1; j < 4; j++) { float d = Span(C(i), C(j)); if (best < d) { best = d; i0 = i; i1 = j; } } int m1 = 0; while (m1 == i0 || m1 == i1) m1++; int m2 = 6 - i0 - i1 - m1; float slop = best * best * 0.00001f; return ToLine(C(m1), C(i0), C(i1)) <= slop && ToLine(C(m2), C(i0), C(i1)) <= slop;
        }
        F2 C(int i) => i == 0 ? c0 : i == 1 ? c1 : i == 2 ? c2 : c3;
        void Curve(int k, F2 a, F2 b, F2 c, float ww)
        {
            if (seg < 0) return; kind = k; c0 = prev; c1 = a; c2 = b; c3 = c; w = ww; F2 end = k == 3 ? c : b, tan = a; bool d0 = c1.Is(c0), d1 = c2.Is(c1), d2 = k == 3 && c3.Is(c2);
            if (k == 3) { if (d0 && d1 && d2 || (d0 ? 1 : 0) + (d1 ? 1 : 0) + (d2 ? 1 : 0) == 2) { LineTo(end, null, 0, 0); return; } if (d0) tan = c2; } else if (d0 || d1) { LineTo(end, null, 0, 0); return; }
            if (Flat()) { Fold(end); return; } if (!Pre(tan, out F2 n, out F2 u, false)) { LineTo(end, null, 0, 0); return; }
            if (k == 3)
            {
                F2 A = c1 - c0, B = c2 - c1 * 2 + c0, D = c3 + (c1 - c2) * 3 - c0; int r = Roots(B.x * D.y - B.y * D.x, A.x * D.y - A.y * D.x, A.x * B.y - A.y * B.x, out float t0, out float t1); float last = 0; for (int i = 0; i <= r; i++) { float next = i < r ? i == 0 ? t0 : t1 : 1; for (int s = 0; s < 2; s++) { left = s == 0; found = false; var q = new Q(); q.Init(last, next); depth = 0; Cube(ref q); } last = next; }
                F2 ab = c1 - c0, cd = c3 - c2; if (ab.Zero) ab = c2 - c0; if (cd.Zero) cd = c3 - c1; if (!ab.Zero && !cd.Zero) { u = cd; u.Long(1); u = new F2(u.y, -u.x); n = u * R; }
            }
            else { for (int s = 0; s < 2; s++) { left = s == 0; var q = new Q(); q.Init(0, 1); depth = 0; Plain(ref q); } if (Normal(c1, c2, out F2 n1, out F2 v)) { n = n1; u = v; } }
            Post(end, n, u);
        }
        /// <summary>All points of the curve lie on one line: there and perhaps back.</summary>
        void Fold(F2 end)
        {
            F2 d = end - c0; float far = 0, best = -1; for (int i = 1; i < 16; i++) { At(i / 16f, out F2 p, out _); float e = ToLine(p, c0, end); if (e > far) { far = e; best = i / 16f; } } if (best < 0 || far < inv2) { LineTo(end, null, 0, 0); return; } At(best, out F2 q, out _); LineTo(q, null, 0, 0); var j = join; join = Join.Round; LineTo(end, null, 0, 0); join = j; _ = d;
        }
        void At(float t, out F2 p, out F2 d)
        {
            if (kind == 3)
            {
                F2 A = c3 + (c1 - c2) * 3 - c0, B = c2 - c1 * 2 + c0, D = c1 - c0; p = ((A * t + B * 3) * t + D * 3) * t + c0; if (t == 0 && c0.Is(c1)) { d = c2 - c0; if (d.Zero) d = c3 - c0; } else if (t == 1 && c2.Is(c3)) { d = c3 - c1; if (d.Zero) d = c3 - c0; } else d = (A * t + B * 2) * t + D; return;
            }
            if (kind == 2) { F2 B = c1 - c0, A = c2 - c1 - B; p = ((c2 - c1 * 2 + c0) * t + (c1 - c0) * 2) * t + c0; d = (A * t + B) * 2; return; }
            F2 pw = c1 * w, nA = c2 - pw * 2 + c0, nB = (pw - c0) * 2; float dB = (w - 1) * 2, dn = (-dB * t + dB) * t + 1; p = (nA * t + nB) * t + c0; p = new F2(p.x / dn, p.y / dn); F2 g = c2 - c0, h = (c1 - c0) * w; d = ((g * w - g) * t + (g - h - h)) * t + h;
        }
        /// <summary>The point of the side at t and a second one along it.</summary>
        void Ray(float t, out F2 on, out F2 side, out F2 tan)
        {
            At(t, out on, out F2 d); if (d.Zero) { if (kind != 3) d = c2 - c0; else { if (t <= Tiny) d = c2 - c0; else if (1 - t <= Tiny) d = c3 - c1; else { F2 ab = F2.Mid(c0, c1, t), bc = F2.Mid(c1, c2, t), cd = F2.Mid(c2, c3, t), abc = F2.Mid(ab, bc, t), m = F2.Mid(abc, F2.Mid(bc, cd, t), t); d = m - abc; if (d.Zero) d = m - ab; } if (d.Zero) d = c3 - c0; } }
            if (!d.Long(R)) d = new F2(R, 0); float f = left ? 1 : -1; side = new F2(on.x + f * d.y, on.y - f * d.x); tan = side + d;
        }
        void Ends(ref Q q) { if (!q.s0) { Ray(q.t0, out _, out q.a, out q.ta); q.s0 = true; } if (!q.s1) { Ray(q.t1, out _, out q.c, out q.tc); q.s1 = true; } }
        const int Split = 0, Line_ = 1, Good = 2;
        /// <summary>Where the two tangents meet lies the middle point of the plain curve.</summary>
        int Meet(ref Q q, bool set)
        {
            F2 a = q.ta - q.a, b = q.tc - q.c; float den = a.Cross(b); if (den == 0 || float.IsNaN(den) || float.IsInfinity(den)) { q.opp = a.Dot(b) < 0; return Line_; } q.opp = false; F2 ab = q.a - q.c; float na = b.Cross(ab), nb = a.Cross(ab);
            if (na >= 0 == nb >= 0) return Math.Max(ToLine(q.a, q.c, q.tc), ToLine(q.c, q.a, q.ta)) <= inv2 ? Line_ : Split; na /= den; if (na > na - 1) { if (set) q.b = new F2(q.a.x * (1 - na) + q.ta.x * na, q.a.y * (1 - na) + q.ta.y * na); return Good; } q.opp = a.Dot(b) < 0; return Line_;
        }
        static bool Sharp(in Q q) { F2 s = q.b - q.a, l = q.b - q.c; float a = s.Dot(s), b = l.Dot(l); if (a > b) { var t = s; s = l; l = t; b = a; } return s.Long(b) && s.Dot(l) > 0; }
        static F2 Mid(in Q q, float t) => ((q.c - q.b * 2 + q.a) * t + (q.b - q.a) * 2) * t + q.a;
        int Close(ref Q q)
        {
            Ray(q.tm, out F2 on, out F2 side, out _); if (side.Far(Mid(q, 0.5f)) <= inv2) return Sharp(q) ? Split : Good;
            if (side.x + inv < Math.Min(q.a.x, Math.Min(q.b.x, q.c.x)) || side.x - inv > Math.Max(q.a.x, Math.Max(q.b.x, q.c.x)) || side.y + inv < Math.Min(q.a.y, Math.Min(q.b.y, q.c.y)) || side.y - inv > Math.Max(q.a.y, Math.Max(q.b.y, q.c.y))) return Split;
            F2 v = on - side; float r0 = (q.a.y - side.y) * v.x - (q.a.x - side.x) * v.y, r1 = (q.b.y - side.y) * v.x - (q.b.x - side.x) * v.y, r2 = (q.c.y - side.y) * v.x - (q.c.x - side.x) * v.y; if (Roots(r2 + r0 - 2 * r1, 2 * (r1 - r0), r0, out float t, out _) != 1) return Split; float e = inv * (1 - Math.Abs(t - 0.5f) * 2); return side.Far(Mid(q, t)) <= e * e ? Sharp(q) ? Split : Good : Split;
        }
        static bool Part(float a, float b, out float r) { r = 0; if (a < 0) { a = -a; b = -b; } if (b == 0 || a == 0 || a >= b) return false; r = a / b; return r != 0 && !float.IsNaN(r); }
        static int Roots(float A, float B, float C, out float t0, out float t1)
        {
            t0 = t1 = 0; if (A == 0) return Part(-C, B, out t0) ? 1 : 0; double d = (double)B * B - 4 * (double)A * C; if (d < 0) return 0; float r = (float)Math.Sqrt(d), q = B < 0 ? -(B - r) / 2 : -(B + r) / 2; bool x = Part(q, A, out float a), y = Part(C, q, out float b); if (x && y) { if (a > b) { t0 = b; t1 = a; } else { t0 = a; t1 = b; if (a == b) return 1; } return 2; } if (x) { t0 = a; return 1; } if (y) { t0 = b; return 1; } return 0;
        }
        PathData Side => left ? outer : inner;
        void Straight(in Q q) => Side.LineTo(q.c.x, q.c.y);
        static Q Half(in Q q, bool second) { var h = new Q(); if (!second) { h.Init(q.t0, q.tm); h.a = q.a; h.ta = q.ta; h.s0 = true; } else { h.Init(q.tm, q.t1); h.c = q.c; h.tc = q.tc; h.s1 = true; } return h; }
        void Plain(ref Q q)
        {
            Ends(ref q); int r = Meet(ref q, true); if (r == Good) r = Close(ref q); if (r == Good) { Side.QuadTo(q.b.x, q.b.y, q.c.x, q.c.y); return; } if (r == Line_ || ++depth > 33) { Straight(q); return; } var h = Half(q, false); Plain(ref h); h = Half(q, true); Plain(ref h); depth--;
        }
        void Cube(ref Q q)
        {
            if (!found) { Ends(ref q); int r = Meet(ref q, false); if (r != Good) { if (r == Line_ || q.a.Far(q.c) <= inv2) { Ray(q.tm, out _, out F2 m, out _); if (ToLine(m, q.a, q.c) < inv2) { Straight(q); return; } } } else found = true; }
            if (found) { Ends(ref q); int r = Meet(ref q, true); if (r == Good) r = Close(ref q); if (r == Good) { Side.QuadTo(q.b.x, q.b.y, q.c.x, q.c.y); return; } if (r == Line_ && !q.opp) { Straight(q); return; } }
            if (++depth > (found ? 78 : 15) || !(q.t0 < q.tm && q.tm < q.t1)) { Straight(q); return; } var h = Half(q, false); if (!(h.t0 < h.tm && h.tm < h.t1)) { Straight(q); depth--; return; } Cube(ref h); h = Half(q, true); Cube(ref h); depth--;
        }

        // ---- dashes
        struct Bit { public float d, t; public int at; public byte k; } Bit[] bits = new Bit[64]; int bn; F2[] pts = new F2[64]; int pn; float tol, far;
        const int MaxT = 0x3fffffff; static float T(int t) => t * (1f / MaxT);
        int Put(F2 p) { if (pn == pts.Length) Array.Resize(ref pts, pn * 2); pts[pn] = p; return pn++; }
        void Mark(F2 a, F2 b, int t, int at, byte k) { float was = far; far += (float)Math.Sqrt(a.Far(b)); if (!(far > was)) return; if (bn == bits.Length) Array.Resize(ref bits, bn * 2); bits[bn++] = new Bit { d = far, t = T(t), at = at, k = k }; }
        void Cut2(F2 a, F2 b, F2 c, int lo, int hi, int at) { if ((hi - lo) >> 10 != 0 && Math.Max(Math.Abs(b.x / 2 - (a.x + c.x) / 4), Math.Abs(b.y / 2 - (a.y + c.y) / 4)) > tol) { int m = lo + hi >> 1; F2 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, x = (ab + bc) * 0.5f; Cut2(a, ab, x, lo, m, at); Cut2(x, bc, c, m, hi, at); } else Mark(a, c, hi, at, 2); }
        void Cut3(F2 a, F2 b, F2 c, F2 d, int lo, int hi, int at) { if ((hi - lo) >> 10 != 0 && (Span(b, F2.Mid(a, d, 1f / 3)) > tol || Span(c, F2.Mid(a, d, 2f / 3)) > tol)) { int m = lo + hi >> 1; F2 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, cd = (c + d) * 0.5f, x = (ab + bc) * 0.5f, y = (bc + cd) * 0.5f, z = (x + y) * 0.5f; Cut3(a, ab, x, z, lo, m, at); Cut3(z, y, cd, d, m, hi, at); } else Mark(a, d, hi, at, 3); }
        void Cut4(int lo, F2 a, int hi, F2 b, int at) { int m = lo + hi >> 1; At(T(m), out F2 h, out _); if ((hi - lo) >> 10 != 0 && Span(h, (a + b) * 0.5f) > tol) { Cut4(lo, a, m, h, at); Cut4(m, h, hi, b, at); } else Mark(a, b, hi, at, 4); }
        /// <summary>Cuts a line into dashes: on, off, on, off, …</summary>
        public void Dash(PathData src, PathData dst, double[] iv, int count, double phase, double scale)
        {
            dst.Clear(); tol = (float)(0.5 / scale); double len = 0; for (int i = 0; i < count; i++) len += iv[i]; if (!(len > 0)) return; if (phase < 0) { phase = -phase; if (phase > len) phase %= len; phase = len - phase; if (phase == len) phase = 0; } else if (phase >= len) phase %= len;
            int i0 = 0; double d0 = iv[0]; for (int i = 0; i < count; i++) { double g = iv[i]; if (phase > g || phase == g && g != 0) phase -= g; else { i0 = i; d0 = g - phase; break; } }
            int k = 0, o = 0; while (o < src.n)
            {
                bool shut = Measure(src, ref o, ref k); if (bn == 0) continue; double at_ = 0, dl = d0; int ix = i0, guard = 0; bool skip = shut, added = false; while (at_ < far && ++guard < 100000) { added = false; if ((ix & 1) == 0 && !skip) { added = true; Piece((float)at_, (float)(at_ + dl), dst, true); } at_ += dl; skip = false; if (++ix == count) ix = 0; dl = iv[ix]; }
                if (shut && (i0 & 1) == 0 && d0 >= 0) Piece(0, (float)d0, dst, !added);
            }
        }
        /// <summary>Takes one line of a path apart into short straight pieces.</summary>
        bool Measure(PathData src, ref int o, ref int k)
        {
            var p = src.pt; pn = bn = 0; far = 0; bool shut = false; F2 a = default, st = default; bool any = false; for (; o < src.n; o++)
            {
                var op = src.ops[o]; if (op == PathData.Op.Move) { if (any) break; a = st = P(p, k); k += 2; any = true; pn = 0; continue; } if (op == PathData.Op.Close) { shut = true; o++; break; } any = true;
                if (op == PathData.Op.Line) { F2 b = P(p, k); k += 2; int at = Put(a); Put(b); Mark(a, b, MaxT, at, 1); a = b; } else if (op == PathData.Op.Quad) { F2 b = P(p, k), c = P(p, k + 2); k += 4; int at = Put(a); Put(b); Put(c); Cut2(a, b, c, 0, MaxT, at); a = c; }
                else if (op == PathData.Op.Cubic) { F2 b = P(p, k), c = P(p, k + 2), d = P(p, k + 4); k += 6; int at = Put(a); Put(b); Put(c); Put(d); Cut3(a, b, c, d, 0, MaxT, at); a = d; } else { F2 b = P(p, k), c = P(p, k + 2); float ww = (float)p[k + 4]; k += 5; int at = Put(a); Put(new F2(ww, 0)); Put(b); Put(c); kind = 4; c0 = a; c1 = b; c2 = c; w = ww; Cut4(0, a, MaxT, c, at); a = c; }
            }
            if (shut && !a.Is(st)) { int at = Put(a); Put(st); Mark(a, st, MaxT, at, 1); } return shut;
        }
        /// <summary>The length of a path as the browser measures it: curves as a few chords.</summary>
        public double Length(PathData src, double scale) { tol = (float)(0.5 / scale); int k = 0, o = 0; double sum = 0; while (o < src.n) { Measure(src, ref o, ref k); sum += far; } return sum; }
        int Find(float d, out float t) { int lo = 0, hi = bn - 1; while (lo < hi) { int m = lo + hi >> 1; if (bits[m].d < d) lo = m + 1; else hi = m; } ref var b = ref bits[lo]; float s = 0, sd = 0; if (lo > 0) { sd = bits[lo - 1].d; if (bits[lo - 1].at == b.at) s = bits[lo - 1].t; } t = s + (b.t - s) * (d - sd) / (b.d - sd); return lo; }
        void Piece(float a, float b, PathData o, bool move)
        {
            if (a < 0) a = 0; if (b > far) b = far; if (!(a <= b)) return; int i = Find(a, out float s), j = Find(b, out float e); if (move) { F2 p = Point(bits[i], s); o.MoveTo(p.x, p.y); } if (bits[i].at == bits[j].at) { Bow(bits[i], s, e, o); return; } do { int at = bits[i].at; Bow(bits[i], s, 1, o); do i++; while (bits[i].at == at); s = 0; } while (bits[i].at < bits[j].at); Bow(bits[i], 0, e, o);
        }
        F2 Point(in Bit b, float t) { if (b.k == 1) return F2.Mid(pts[b.at], pts[b.at + 1], t); Load(b); At(t, out F2 p, out _); return p; }
        void Load(in Bit b) { kind = b.k; c0 = pts[b.at]; if (kind == 4) { w = pts[b.at + 1].x; c1 = pts[b.at + 2]; c2 = pts[b.at + 3]; } else { c1 = pts[b.at + 1]; c2 = pts[b.at + 2]; if (kind == 3) c3 = pts[b.at + 3]; } }
        /// <summary>Goes on along one curve from s to e.</summary>
        void Bow(in Bit b, float s, float e, PathData o)
        {
            if (s == e) { if (o.Has) o.LineTo(o.CX, o.CY); return; } if (b.k == 1) { F2 q = e == 1 ? pts[b.at + 1] : F2.Mid(pts[b.at], pts[b.at + 1], e); o.LineTo(q.x, q.y); return; } Load(b); float t = s > 0 ? (e - s) / (1 - s) : e;
            if (kind == 2) { if (s > 0) { F2 ab = F2.Mid(c0, c1, s), bc = F2.Mid(c1, c2, s); c0 = F2.Mid(ab, bc, s); c1 = bc; } if (e < 1) { F2 ab = F2.Mid(c0, c1, t), bc = F2.Mid(c1, c2, t); c1 = ab; c2 = F2.Mid(ab, bc, t); } o.QuadTo(c1.x, c1.y, c2.x, c2.y); return; }
            if (kind == 3) { if (s > 0) { F2 ab = F2.Mid(c0, c1, s), bc = F2.Mid(c1, c2, s), cd = F2.Mid(c2, c3, s), x = F2.Mid(ab, bc, s), y = F2.Mid(bc, cd, s); c0 = F2.Mid(x, y, s); c1 = y; c2 = cd; } if (e < 1) { F2 ab = F2.Mid(c0, c1, t), bc = F2.Mid(c1, c2, t), cd = F2.Mid(c2, c3, t), x = F2.Mid(ab, bc, t), y = F2.Mid(bc, cd, t); c1 = ab; c2 = x; c3 = F2.Mid(x, y, t); } o.CubicTo(c1.x, c1.y, c2.x, c2.y, c3.x, c3.y); return; }
            if (s > 0) Chop(s, true); if (e < 1) Chop(t, false); o.ConicTo(c1.x, c1.y, c2.x, c2.y, w);
        }
        /// <summary>Keeps the part of a weighted curve behind or before t, its ends weighing 1 again.</summary>
        void Chop(float t, bool behind)
        {
            F2 b = c1 * w, ab = F2.Mid(c0, b, t), bc = F2.Mid(b, c2, t), m = F2.Mid(ab, bc, t); float zab = 1 + (w - 1) * t, zbc = w + (1 - w) * t, z = zab + (zbc - zab) * t, r = (float)Math.Sqrt(z); m = new F2(m.x / z, m.y / z); if (behind) { c0 = m; c1 = new F2(bc.x / zbc, bc.y / zbc); w = zbc / r; } else { c1 = new F2(ab.x / zab, ab.y / zab); c2 = m; w = zab / r; }
        }
    }

    /// <summary>Lines of a pixel or less, painted column by column (or row by row) onto two pixels each.</summary>
    internal static class Hair
    {
        /// <summary>Is a pen of this width a hairline here, and how much colour does it leave?</summary>
        public static bool Is(double width, in Mat m, out double k) { double a = Len(width * m.a, width * m.b), b = Len(width * m.c, width * m.d); k = (a + b) / 2; return a <= 1 && b <= 1; }
        static double Len(double x, double y) { x = Math.Abs(x); y = Math.Abs(y); return x < y ? y + x / 2 : x + y / 2; }
        /// <summary>Straight lines only; curves come as many of them.</summary>
        public static void Draw(Pix p, Poly o, double ox, double oy, uint c)
        {
            for (int s = 0; s < o.sub; s++) { int a = o.from[s], e = o.End(s); for (int i = a + 1; i < e; i++) Line(p, (int)((o.x[i - 1] - ox) * 64), (int)((o.y[i - 1] - oy) * 64), (int)((o.x[i] - ox) * 64), (int)((o.y[i] - oy) * 64), c); if (o.shut[s] && e - a > 1) Line(p, (int)((o.x[e - 1] - ox) * 64), (int)((o.y[e - 1] - oy) * 64), (int)((o.x[a] - ox) * 64), (int)((o.y[a] - oy) * 64), c); }
        }
        static void Line(Pix p, int x0, int y0, int x1, int y1, uint c)
        {
            if (Math.Abs(x1 - x0) > 511 << 6 || Math.Abs(y1 - y0) > 511 << 6) { int hx = (x0 >> 1) + (x1 >> 1), hy = (y0 >> 1) + (y1 >> 1); Line(p, x0, y0, hx, hy, c); Line(p, hx, hy, x1, y1, c); return; } bool flat = Math.Abs(x1 - x0) > Math.Abs(y1 - y0); if (!flat) { int t = x0; x0 = y0; y0 = t; t = x1; x1 = y1; y1 = t; } if (x0 > x1) { int t = x0; x0 = x1; x1 = t; t = y0; y0 = y1; y1 = t; } if (x0 == x1) return;
            int i = x0 >> 6, end = x1 + 63 >> 6, f = y0 << 10, slope = 0, sa, sb; if (y0 != y1) { slope = (y1 - y0 << 16) / (x1 - x0); f += slope * (32 - (x0 & 63)) + 32 >> 6; } if (end - i == 1) { sa = x1 - x0; sb = 0; } else { sa = 64 - (x0 & 63); sb = (x1 - 1 & 63) + 1; }
            f += 32768; for (int n = i; n < end; n++, f += slope) { int k = n == i ? sa : n == end - 1 ? sb : 64, y = f >> 16, a = f >> 8 & 255; Dot(p, n, y - 1, (255 - a) * k >> 6, c, flat); Dot(p, n, y, a * k >> 6, c, flat); }
        }
        static void Dot(Pix p, int u, int v, int a, uint c, bool flat) { int x = flat ? u : v, y = flat ? v : u; if (a == 0 || (uint)x >= (uint)p.w || (uint)y >= (uint)p.h) return; int s = a + 1; p.Over((y * p.w + x) * 4, (int)(c & 255) * s >> 8, (int)(c >> 8 & 255) * s >> 8, (int)(c >> 16 & 255) * s >> 8, (int)(c >> 24) * s >> 8); }
    }
}
