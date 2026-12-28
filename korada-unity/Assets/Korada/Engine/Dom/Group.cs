// Things that have to be put together before they go to the screen: groups that shine through as one, filters, masks, and content behind round corners.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal sealed partial class Painter
    {
        delegate void Adder(in Q q); static readonly Rect Everywhere = new Rect(-1e6f, -1e6f, 1e6f, 1e6f); readonly Pix pix = new Pix(), pix2 = new Pix();
        static bool Touch(in Q a, float x0, float y0, float x1, float y1) => a.x0 < x1 && a.x1 > x0 && a.y0 < y1 && a.y1 > y0;
        internal static bool Slice(in Q q, float x0, float y0, float x1, float y1, out Q r)
        {
            r = q; if (x0 < q.x0) x0 = q.x0; if (y0 < q.y0) y0 = q.y0; if (x1 > q.x1) x1 = q.x1; if (y1 > q.y1) y1 = q.y1; if (x1 <= x0 || y1 <= y0) return false; r.x0 = x0; r.y0 = y0; r.x1 = x1; r.y1 = y1; if (q.u1 != q.u0) { float k = (q.u1 - q.u0) / (q.x1 - q.x0); r.u0 = q.u0 + (x0 - q.x0) * k; r.u1 = q.u1 - (q.x1 - x1) * k; } if (q.v1 != q.v0) { float k = (q.v1 - q.v0) / (q.y1 - q.y0); r.v0 = q.v0 + (y0 - q.y0) * k; r.v1 = q.v1 - (q.y1 - y1) * k; } return true;
        }
        static void Tell(ref Hash h, in Q q, float x, float y) { h.Add(q.t == null ? 0 : q.t.id); h.Add(q.t == null ? 0 : q.t.rev); h.Add((double)(q.x0 - x)); h.Add((double)(q.y0 - y)); h.Add((double)(q.x1 - x)); h.Add((double)(q.y1 - y)); h.Add((double)q.u0); h.Add((double)q.v0); h.Add((double)q.u1); h.Add((double)q.v1); h.Add(q.c); }

        /// <summary>Lets quads through that lie in the straight parts of a rectangle with round corners; what lies in the corner squares is put together here and cut round. keep: pictures of the corners from the last time.</summary>
        void Trim(Q[] q, int n, in RR r, Adder add, Kept keep)
        {
            Span<float> cx0 = stackalloc float[4], cy0 = stackalloc float[4], cx1 = stackalloc float[4], cy1 = stackalloc float[4]; void Sq(Span<float> a, Span<float> b, Span<float> c, Span<float> d, int i, double x0, double y0, double x1, double y1) { a[i] = (float)Math.Floor(x0 + 1e-4); b[i] = (float)Math.Floor(y0 + 1e-4); c[i] = (float)Math.Ceiling(x1 - 1e-4); d[i] = (float)Math.Ceiling(y1 - 1e-4); }
            Sq(cx0, cy0, cx1, cy1, 0, r.x0, r.y0, r.x0 + r.a, r.y0 + r.b); Sq(cx0, cy0, cx1, cy1, 1, r.x1 - r.c, r.y0, r.x1, r.y0 + r.d); Sq(cx0, cy0, cx1, cy1, 2, r.x1 - r.e, r.y1 - r.f, r.x1, r.y1); Sq(cx0, cy0, cx1, cy1, 3, r.x0, r.y1 - r.h, r.x0 + r.g, r.y1);
            for (int i = 0; i < n; i++)
            {
                ref var a = ref q[i]; bool hit = false; for (int k = 0; k < 4; k++) hit |= cx1[k] > cx0[k] && cy1[k] > cy0[k] && Touch(a, cx0[k], cy0[k], cx1[k], cy1[k]); if (!hit) { add(a); continue; }
                float y = a.y0; while (y < a.y1) { float e = a.y1, l = a.x0, z = a.x1; for (int k = 0; k < 4; k++) { if (cx1[k] <= cx0[k] || cy1[k] <= cy0[k]) continue; if (cy0[k] > y) { if (cy0[k] < e) e = cy0[k]; } else if (cy1[k] > y) { if (cy1[k] < e) e = cy1[k]; if (k == 0 || k == 3) l = Math.Max(l, cx1[k]); else z = Math.Min(z, cx0[k]); } } if (Slice(a, l, y, z, e, out var s)) add(s); y = e; }
            }
            for (int k = 0; k < 4; k++)
            {
                int w = (int)(cx1[k] - cx0[k]), h = (int)(cy1[k] - cy0[k]); if (w <= 0 || h <= 0) continue; var id = new Hash(150 + k); int some = 0; for (int i = 0; i < n; i++) if (Touch(q[i], cx0[k], cy0[k], cx1[k], cy1[k])) { some++; Tell(ref id, q[i], cx0[k], cy0[k]); } if (some == 0) continue; r.Move(-cx0[k], -cy0[k]).Tell(ref id); var key = id.Done; Tile t = keep?.corner[k];
                if (t == null || t.tex == null || !keep.keys[k].Equals(key))
                {
                    pix.Set(w, h); for (int i = 0; i < n; i++) if (Touch(q[i], cx0[k], cy0[k], cx1[k], cy1[k])) pix.Quad(q[i], -cx0[k], -cy0[k]); Big(ref mA, w * h); Cover(r, cx0[k], cy0[k], w, h, mA); pix.Cut(mA, 0, w); if (t == null || t.tex == null || t.w != w || t.h != h) t = atlas.Get(w, h); Atlas.Put(t, pix); if (keep != null) { keep.corner[k] = t; keep.keys[k] = key; }
                }
                var c = new Q { t = t, x0 = cx0[k], y0 = cy0[k], x1 = cx1[k], y1 = cy1[k], u1 = w, v1 = h, c = Col.White }; add(c);
            }
        }
        /// <summary>The content of a box with round corners that hides what sticks out.</summary>
        void RoundOff(Box b, Look v)
        {
            var g = Shut(); if (g.n > 0) { var m = v.sp.m; var o = Radii(b.s, Lu.Round(v.px) * m.a + m.e + v.sp.mx, Lu.Round(v.py) * m.d + m.f + v.sp.my, Lu.Round(v.px + b.w) * m.a + m.e + v.sp.mx, Lu.Round(v.py + b.h) * m.d + m.f + v.sp.my, b.w, b.h, m.a, m.d).In(b.bt / 64.0 * m.d, b.br / 64.0 * m.a, b.bb / 64.0 * m.d, b.bl / 64.0 * m.a); if (!o.Round) for (int i = 0; i < g.n; i++) Put(g.q[i], 0, 0, Everywhere, 1); else Trim(g.q, g.n, o, (in Q q) => Put(q, 0, 0, Everywhere, 1), v.kept ??= new Kept()); } Free(g);
        }

        /// <summary>A group is complete: it goes out as it is where that looks the same, else as one picture.</summary>
        void Close(Box b, Look v, float was) { var g = Shut(); if (g.n > 0 && !b.anon) Finish(g, b.s, v.kept ??= new Kept(), b, v, was * b.s.opacity); Free(g); }
        void Finish(Bag g, Style s, Kept k, Box b, Look v, float o)
        {
            float mx = v.sp.mx, my = v.sp.my, X0 = 1e9f, Y0 = 1e9f, X1 = -1e9f, Y1 = -1e9f; for (int i = 0; i < g.n; i++) { ref var q = ref g.q[i]; if (q.x0 < X0) X0 = q.x0; if (q.y0 < Y0) Y0 = q.y0; if (q.x1 > X1) X1 = q.x1; if (q.y1 > Y1) Y1 = q.y1; } int X = (int)Math.Floor(X0 - mx + 1e-3), Y = (int)Math.Floor(Y0 - my + 1e-3), W = (int)Math.Ceiling(X1 - mx - 1e-3) - X, H = (int)Math.Ceiling(Y1 - my - 1e-3) - Y; if (W <= 0 || H <= 0) return; float bx = X + mx, by = Y + my;
            bool shade = s.filter.Length > 0 && s.mask == null; foreach (var f in s.filter) shade &= f.op == FOp.Drop; if (shade && o >= 1) { Shades(g, s, k, bx, by, W, H); for (int i = 0; i < g.n; i++) Put(g.q[i], 0, 0, Everywhere, 1); return; }
            bool easy = s.filter.Length == 0 && s.mask == null; if (easy && (g.n == 1 || W * (long)H > 400000)) { for (int i = 0; i < g.n; i++) Put(g.q[i], 0, 0, Everywhere, o); return; }
            var h = new Hash(160); h.Add(easy); for (int i = 0; i < g.n; i++) Tell(ref h, g.q[i], bx, by); if (!easy) { foreach (var f in s.filter) { h.Add((int)f.op); h.Add((double)f.v); if (f.op == FOp.Drop) { h.Add((double)f.s.x); h.Add((double)f.s.y); h.Add((double)f.s.blur); h.Add(f.s.color); } } if (s.mask != null) { h.Add(b.w); h.Add(b.h); h.Add((double)(v.px - X * 64)); h.Add((double)(v.py - Y * 64)); h.Add(v.sp.m.a); } } var key = h.Done; bool same = k.key.Equals(key); k.key = key;
            if (easy) { if (!same) k.plain = Loose_(g); if (k.plain) { for (int i = 0; i < g.n; i++) Put(g.q[i], 0, 0, Everywhere, o); return; } } int pad = 0; foreach (var f in s.filter) if (f.op == FOp.Drop) pad = Math.Max(pad, Blur.Reach(f.s.blur) + (int)Math.Ceiling(Math.Max(Math.Abs(f.s.x), Math.Abs(f.s.y)))); X -= pad; Y -= pad; W += 2 * pad; H += 2 * pad; bx -= pad; by -= pad;
            if (!same || k.tile == null || k.tile.tex == null)
            {
                pix2.Set(W, H); for (int i = 0; i < g.n; i++) pix2.Quad(g.q[i], -bx, -by); foreach (var f in s.filter) Sieve(pix2, f, v.sp.m); if (s.mask != null) Mask_(pix2, s, b, v, X, Y); if (k.tile == null || k.tile.tex == null || k.tile.w != W || k.tile.h != H) { if (k.tile != null) atlas.Drop(k.tile); k.tile = atlas.Get(W, H); } Atlas.Put(k.tile, pix2);
            }
            var r = new Q { t = k.tile, x0 = bx, y0 = by, x1 = bx + W, y1 = by + H, u1 = W, v1 = H, c = Col.White }; Put(r, 0, 0, Everywhere, o);
        }
        /// <summary>True when no two quads lie over each other, letters next to letters aside.</summary>
        static bool Loose_(Bag g) { if (g.n > 400) return false; for (int i = 0; i < g.n; i++) for (int j = i + 1; j < g.n; j++) { if (g.q[i].glyph && g.q[j].glyph && g.q[i].c == g.q[j].c) continue; if (Touch(g.q[i], g.q[j].x0 + .01f, g.q[j].y0 + .01f, g.q[j].x1 - .01f, g.q[j].y1 - .01f)) return false; } return true; }

        /// <summary>The shadow a group throws, made from the outline of everything in it.</summary>
        void Shades(Bag g, Style s, Kept k, float bx, float by, int W, int H)
        {
            var id = new Hash(170); for (int i = 0; i < g.n; i++) Tell(ref id, g.q[i], bx, by); id.Add(W); id.Add(H); var key = id.Done; bool fresh = k.shade == null || k.shade.tex == null; if (fresh || !k.key.Equals(key))
            { // new content: when it leaves the outline alone, the shadow stays
                k.key = key; Big(ref mB, W * H); Array.Clear(mB, 0, W * H); for (int i = 0; i < g.n; i++) Veil(mB, W, H, g.q[i], -bx, -by); bool same = !fresh && k.w == W && k.h == H && k.alpha != null; for (int i = W * H - 1; i >= 0 && same; i--) same = k.alpha[i] == mB[i];
                if (!same) { k.w = W; k.h = H; if (k.alpha == null || k.alpha.Length < W * H) k.alpha = new byte[W * H]; Buffer.BlockCopy(mB, 0, k.alpha, 0, W * H); var f = s.filter[0].s; int r = Blur.Reach(f.blur), w = W + 2 * r, h = H + 2 * r; Big(ref mA, w * h); Array.Clear(mA, 0, w * h); for (int y = 0; y < H; y++) Buffer.BlockCopy(mB, y * W, mA, (y + r) * w + r, W); Blur.Run(mA, w, h, f.blur); if (k.shade != null && k.shade.tex != null && (k.shade.w != w || k.shade.h != h)) { atlas.Drop(k.shade); k.shade = null; } if (k.shade == null || k.shade.tex == null) k.shade = atlas.Get(w, h); k.shade.one = true; Atlas.Put(k.shade, mA, 0, w); }
            }
            var q = s.filter[0].s; int R = Blur.Reach(q.blur); float x = bx - R + (float)Math.Round(q.x), z = by - R + (float)Math.Round(q.y); var t = k.shade; Put(new Q { t = t, x0 = x, y0 = z, x1 = x + t.w, y1 = z + t.h, u1 = t.w, v1 = t.h, c = Col.Pre(q.color) }, 0, 0, Everywhere, 1);
        }
        /// <summary>Adds the coverage of a quad to a mask.</summary>
        static void Veil(byte[] m, int w, int h, in Q q, float dx, float dy)
        {
            float x0 = q.x0 + dx, y0 = q.y0 + dy, x1 = q.x1 + dx, y1 = q.y1 + dy; int xa = Math.Max(0, (int)Math.Ceiling(x0 - .5f)), xe = Math.Min(w, (int)Math.Ceiling(x1 - .5f)), ya = Math.Max(0, (int)Math.Ceiling(y0 - .5f)), ye = Math.Min(h, (int)Math.Ceiling(y1 - .5f)), c = (int)(q.c >> 24); if (xa >= xe || ya >= ye || c == 0) return; var t = q.t; var a = t?.tex.rgba; int W = t == null ? 0 : t.tex.width; float du = t == null ? 0 : (q.u1 - q.u0) / (x1 - x0), dv = t == null ? 0 : (q.v1 - q.v0) / (y1 - y0);
            for (int y = ya; y < ye; y++)
            {
                int o = y * w + xa; if (a == null) { for (int x = xa; x < xe; x++, o++) { int v = m[o]; if (v != 255) m[o] = (byte)(c + Mul(v, 255 - c)); } continue; } int row = (int)(t.y + q.v0 + (y + .5f - y0) * dv); if (row >= t.tex.height) row = t.tex.height - 1; row *= W; float u = t.x + q.u0 + (xa + .5f - x0) * du;
                if (du == 1) { int i = (row + (int)u) * 4 + 3; for (int x = xa; x < xe; x++, o++, i += 4) { int s = a[i]; if (s == 0) continue; int v = m[o]; if (v == 255) continue; if (c != 255) s = Mul(s, c); m[o] = (byte)(s + Mul(v, 255 - s)); } } else for (int x = xa; x < xe; x++, o++, u += du) { int s = a[(row + (int)u) * 4 + 3], v = m[o]; if (s == 0 || v == 255) continue; if (c != 255) s = Mul(s, c); m[o] = (byte)(s + Mul(v, 255 - s)); }
            }
        }

        // ---- filters
        static void Sieve(Pix p, in Fil f, in Mat m)
        {
            if (f.op == FOp.Drop)
            {
                int w = p.w, h = p.h, n = w * h; var a = new byte[n]; int dx = (int)Math.Round(f.s.x * m.a), dy = (int)Math.Round(f.s.y * m.d); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int u = x - dx, z = y - dy; if (u >= 0 && z >= 0 && u < w && z < h) a[y * w + x] = p.a[(z * w + u) * 4 + 3]; } Blur.Run(a, w, h, f.s.blur * m.a); var over = (byte[])p.a.Clone(); Array.Clear(p.a, 0, n * 4); p.Ink(a, 0, w, w, h, 0, 0, Col.Pre(f.s.color)); for (int i = 0; i < n; i++) p.Over(i * 4, over[i * 4], over[i * 4 + 1], over[i * 4 + 2], over[i * 4 + 3]); return;
            }
            double v = f.v; double[] k; switch (f.op)
            {
                case FOp.Sepia: { double q = 1 - Math.Min(1, v); k = new[] { .393 + .607 * q, .769 - .769 * q, .189 - .189 * q, .349 - .349 * q, .686 + .314 * q, .168 - .168 * q, .272 - .272 * q, .534 - .534 * q, .131 + .869 * q }; } break;
                case FOp.Gray: { double q = 1 - Math.Min(1, v); k = new[] { .2126 + .7874 * q, .7152 - .7152 * q, .0722 - .0722 * q, .2126 - .2126 * q, .7152 + .2848 * q, .0722 - .0722 * q, .2126 - .2126 * q, .7152 - .7152 * q, .0722 + .9278 * q }; } break;
                case FOp.Saturate: k = new[] { .213 + .787 * v, .715 - .715 * v, .072 - .072 * v, .213 - .213 * v, .715 + .285 * v, .072 - .072 * v, .213 - .213 * v, .715 - .715 * v, .072 + .928 * v }; break;
                case FOp.Hue: { double c = Math.Cos(v * Math.PI / 180), s = Math.Sin(v * Math.PI / 180); k = new[] { .213 + c * .787 - s * .213, .715 - c * .715 - s * .715, .072 - c * .072 + s * .928, .213 - c * .213 + s * .143, .715 + c * .285 + s * .14, .072 - c * .072 - s * .283, .213 - c * .213 - s * .787, .715 - c * .715 + s * .715, .072 + c * .928 + s * .072 }; } break;
                case FOp.Bright: k = new[] { v, 0, 0, 0, v, 0, 0, 0, v }; break; default: k = null; break;
            }
            int N = p.w * p.h * 4; var b = p.a; for (int i = 0; i < N; i += 4)
            {
                int al = b[i + 3]; if (al == 0) continue; double r = (double)b[i] / al, g = (double)b[i + 1] / al, c = (double)b[i + 2] / al, R, G, B, A = al / 255.0; if (k != null) { R = k[0] * r + k[1] * g + k[2] * c; G = k[3] * r + k[4] * g + k[5] * c; B = k[6] * r + k[7] * g + k[8] * c; } else { R = r; G = g; B = c; switch (f.op) { case FOp.Contrast: R = (r - .5) * v + .5; G = (g - .5) * v + .5; B = (c - .5) * v + .5; break; case FOp.Invert: R = r + (1 - 2 * r) * v; G = g + (1 - 2 * g) * v; B = c + (1 - 2 * c) * v; break; case FOp.Opacity: A *= Math.Min(1, v); break; } } byte P(double x) => (byte)Math.Floor(Math.Max(0, Math.Min(1, x)) * A * 255 + .5); b[i] = P(R); b[i + 1] = P(G); b[i + 2] = P(B); b[i + 3] = (byte)Math.Floor(A * 255 + .5);
            }
        }
        /// <summary>Keeps of a picture what the mask gradient of its box lets through.</summary>
        static void Mask_(Pix p, Style s, Box b, Look v, int X, int Y)
        {
            var g = s.mask; if (g.kind == Pic.Url) return; double W = b.w / 64.0, H = b.h / 64.0; var m = v.sp.m; double ox = Lu.Round(v.px) * m.a + m.e, oy = Lu.Round(v.py) * m.d + m.f; double sx = 0, sy = 0, kx = 0, ky = 0, cx = 0, cy = 0, rx = 1, ry = 1; Ramp r; if (g.kind == Pic.Linear) r = Stops(g, Slope(g, W, H, out sx, out sy, out kx, out ky)); else { cx = g.cx.Get((float)W); cy = g.cy.Get((float)H); rx = Math.Max(cx, W - cx); ry = Math.Max(cy, H - cy); if (g.size == "circle") rx = ry = Math.Sqrt(rx * rx + ry * ry); else { rx *= Math.Sqrt(2); ry *= Math.Sqrt(2); } r = Stops(g, rx); }
            for (int y = 0; y < p.h; y++) for (int x = 0; x < p.w; x++) { int o = (y * p.w + x) * 4; if (p.a[o + 3] == 0) continue; double u = (x + X + .5 - ox) / m.a, z = (y + Y + .5 - oy) / m.d, t = g.kind == Pic.Linear ? (u - sx) * kx + (z - sy) * ky : Math.Sqrt((u - cx) * (u - cx) / (rx * rx) + (z - cy) * (z - cy) / (ry * ry)); int a = (int)(r.At(t) >> 24); if (u < 0 || z < 0 || u >= W || z >= H) a = 0; if (a == 255) continue; for (int i = 0; i < 4; i++) p.a[o + i] = (byte)Mul(p.a[o + i], a); }
        }
    }
}
