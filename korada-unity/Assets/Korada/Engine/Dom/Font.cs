// TrueType: reads the faces of the pack, measures and shapes text (kerning, figures of one width) and draws the letters at their real pixel size.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Korada.Dom
{
    /// <summary>Numbers and text without the culture of the machine.</summary>
    internal static class Txt
    {
        static readonly double[] P10 = { 1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19, 1e20, 1e21, 1e22 };
        public static double Num(string s, int a, int b)
        {
            if (a >= b) return double.NaN; int i = a; bool neg = false; if (s[i] == '-') { neg = true; i++; } else if (s[i] == '+') i++; long m = 0; int dig = 0, exp = 0; bool any = false;
            for (; i < b; i++) { int c = s[i] - '0'; if ((uint)c > 9) break; any = true; if (dig < 18) { m = m * 10 + c; if (m != 0) dig++; } else exp++; }
            if (i < b && s[i] == '.') { i++; for (; i < b; i++) { int c = s[i] - '0'; if ((uint)c > 9) break; any = true; if (dig < 18) { m = m * 10 + c; if (m != 0) dig++; exp--; } } }
            if (!any) return double.NaN;
            if (i < b && (s[i] == 'e' || s[i] == 'E')) { int j = i + 1; bool en = false; if (j < b && (s[j] == '-' || s[j] == '+')) en = s[j++] == '-'; int e = 0; bool ok = false; for (; j < b; j++) { int c = s[j] - '0'; if ((uint)c > 9) break; ok = true; if (e < 10000) e = e * 10 + c; } if (ok) { exp += en ? -e : e; i = j; } }
            if (i != b) return double.NaN; double v = m; if (exp < 0) v = exp >= -22 ? v / P10[-exp] : v * Math.Pow(10, exp); else if (exp > 0) v = exp <= 22 ? v * P10[exp] : v * Math.Pow(10, exp); return neg ? -v : v;
        }
        public static double Num(string s) { if (s == null) return double.NaN; int a = 0, b = s.Length; while (a < b && s[a] <= ' ') a++; while (b > a && s[b - 1] <= ' ') b--; return Num(s, a, b); }
        /// <summary>Reads the number that starts at i and moves i behind it.</summary>
        public static bool Num(string s, ref int i, out double v)
        {
            int n = s.Length, e = i; if (e < n && (s[e] == '-' || s[e] == '+')) e++; int d = e; while (e < n && s[e] >= '0' && s[e] <= '9') e++; bool any = e > d; if (e + 1 < n && s[e] == '.' && s[e + 1] >= '0' && s[e + 1] <= '9') { e++; while (e < n && s[e] >= '0' && s[e] <= '9') e++; any = true; }
            if (!any) { v = 0; return false; } if (e + 1 < n && (s[e] | 32) == 'e') { int j = e + 1; if (s[j] == '-' || s[j] == '+') j++; if (j < n && s[j] >= '0' && s[j] <= '9') { while (j < n && s[j] >= '0' && s[j] <= '9') j++; e = j; } } v = Num(s, i, e); i = e; return true;
        }
        public static string Str(double v) => JS.Str(v);
        public static bool Space(char c) => c == ' ' || c == '\n' || c == '\t' || c == '\r' || c == '\f';
    }

    /// <summary>One static face: outlines, widths, kerning.</summary>
    internal sealed class FontFace
    {
        public string family; public int weight; public int[] ranges; public int upem, ascent, descent, lineGap, glyphs, index;
        readonly byte[] d; int glyf, loca, hmtx, nh, cm; bool longLoca; readonly ushort[][] page = new ushort[256][]; Dictionary<int, ushort> far; ushort[] tnum; List<Pairs> kern = new List<Pairs>();

        sealed class Pairs { public Dictionary<int, int> cov; public byte[] c1, c2; public int n1, n2; public short[] v; public Dictionary<int, short>[] sets; }

        int U16(int o) => d[o] << 8 | d[o + 1]; int S16(int o) => (short)(d[o] << 8 | d[o + 1]); int U32(int o) => d[o] << 24 | d[o + 1] << 16 | d[o + 2] << 8 | d[o + 3];

        public FontFace(byte[] data, string fam, int w, int[] rng)
        {
            d = data; family = fam; weight = w; ranges = rng; int n = U16(4), gpos = 0, gsub = 0, head = 0, hhea = 0, maxp = 0; for (int i = 0; i < n; i++) { int o = 12 + i * 16, at = U32(o + 8); switch (Encoding.ASCII.GetString(d, o, 4)) { case "glyf": glyf = at; break; case "loca": loca = at; break; case "hmtx": hmtx = at; break; case "cmap": cm = at; break; case "GPOS": gpos = at; break; case "GSUB": gsub = at; break; case "head": head = at; break; case "hhea": hhea = at; break; case "maxp": maxp = at; break; } }
            upem = U16(head + 18); longLoca = U16(head + 50) != 0; ascent = S16(hhea + 4); descent = -S16(hhea + 6); lineGap = S16(hhea + 8); nh = U16(hhea + 34); glyphs = U16(maxp + 4); Cmap(); if (gpos != 0) Gpos(gpos); if (gsub != 0) Gsub(gsub); outl = new Outline[glyphs];
        }
        void Cmap()
        {
            int n = U16(cm + 2), best = 0, fmt = 0; for (int i = 0; i < n; i++) { int o = cm + U32(cm + 8 + i * 8), f = U16(o); if (f == 12 || (f == 4 && fmt != 12)) { best = o; fmt = f; } } if (best == 0) return;
            if (fmt == 12) { int g = U32(best + 12); for (int i = 0; i < g; i++) { int o = best + 16 + i * 12, a = U32(o), b = U32(o + 4), s = U32(o + 8); for (int c = a; c <= b; c++) Map(c, s + c - a); } }
            else { int sc = U16(best + 6) / 2, e = best + 14, st = e + sc * 2 + 2, de = st + sc * 2, ro = de + sc * 2; for (int i = 0; i < sc; i++) { int a = U16(st + i * 2), b = U16(e + i * 2), dl = U16(de + i * 2), r = U16(ro + i * 2); for (int c = a; c <= b && c != 0xffff; c++) { int g = r == 0 ? c + dl & 0xffff : U16(ro + i * 2 + r + (c - a) * 2); if (r != 0 && g != 0) g = g + dl & 0xffff; Map(c, g); } } }
        }
        void Map(int c, int g) { if (g == 0) return; if (c < 0x10000) (page[c >> 8] ??= new ushort[256])[c & 255] = (ushort)g; else (far ??= new Dictionary<int, ushort>())[c] = (ushort)g; }
        public int Glyph(int c) { if (c < 0x10000) { var p = page[c >> 8]; return p == null ? 0 : p[c & 255]; } return far != null && far.TryGetValue(c, out var g) ? g : 0; }
        public bool Covers(int c) { for (int i = 0; i < ranges.Length; i += 2) if (c >= ranges[i] && c <= ranges[i + 1]) return true; return false; }
        public int Adv(int g) => U16(hmtx + (g < nh ? g : nh - 1) * 4);
        public int Lsb(int g) => g < nh ? S16(hmtx + g * 4 + 2) : S16(hmtx + nh * 4 + (g - nh) * 2);
        public int Tnum(int g) => tnum == null || tnum[g] == 0 ? g : tnum[g];

        Dictionary<int, int> Coverage(int o) { var r = new Dictionary<int, int>(); int f = U16(o), n = U16(o + 2); if (f == 1) for (int i = 0; i < n; i++) r[U16(o + 4 + i * 2)] = i; else for (int i = 0; i < n; i++) { int q = o + 4 + i * 6, a = U16(q), b = U16(q + 2), s = U16(q + 4); for (int g = a; g <= b; g++) r[g] = s + g - a; } return r; }
        byte[] Classes(int o) { var r = new byte[glyphs]; int f = U16(o); if (f == 1) { int a = U16(o + 2), n = U16(o + 4); for (int i = 0; i < n; i++) if (a + i < glyphs) r[a + i] = (byte)U16(o + 6 + i * 2); } else { int n = U16(o + 2); for (int i = 0; i < n; i++) { int q = o + 4 + i * 6, a = U16(q), b = U16(q + 2), c = U16(q + 4); for (int g = a; g <= b && g < glyphs; g++) r[g] = (byte)c; } } return r; }
        static int Bits(int v) { int n = 0; while (v != 0) { n += v & 1; v >>= 1; } return n; }
        List<int> Lookups(int t, string tag) { var r = new List<int>(); int fl = t + U16(t + 6), n = U16(fl); for (int i = 0; i < n; i++) { int o = fl + 2 + i * 6; if (Encoding.ASCII.GetString(d, o, 4) != tag) continue; int f = fl + U16(o + 4), m = U16(f + 2); for (int j = 0; j < m; j++) { int l = U16(f + 4 + j * 2); if (!r.Contains(l)) r.Add(l); } } r.Sort(); return r; }
        void Gpos(int t)
        {
            int ll = t + U16(t + 8); foreach (int li in Lookups(t, "kern"))
            {
                int l = ll + U16(ll + 2 + li * 2), type = U16(l), n = U16(l + 4); for (int i = 0; i < n; i++)
                {
                    int s = l + U16(l + 6 + i * 2), ty = type; if (ty == 9) { ty = U16(s + 2); s += U32(s + 4); } if (ty != 2) continue; int f = U16(s), f1 = U16(s + 4), f2 = U16(s + 6), z = (Bits(f1) + Bits(f2)) * 2, xa = Bits(f1 & 3) * 2; if ((f1 & 4) == 0) continue; var p = new Pairs { cov = Coverage(s + U16(s + 2)) };
                    if (f == 1) { int m = U16(s + 8); p.sets = new Dictionary<int, short>[m]; for (int j = 0; j < m; j++) { int q = s + U16(s + 10 + j * 2), k = U16(q); var h = p.sets[j] = new Dictionary<int, short>(k); for (int a = 0; a < k; a++) { int e = q + 2 + a * (2 + z); h[U16(e)] = (short)S16(e + 2 + xa); } } }
                    else { p.c1 = Classes(s + U16(s + 8)); p.c2 = Classes(s + U16(s + 10)); p.n1 = U16(s + 12); p.n2 = U16(s + 14); p.v = new short[p.n1 * p.n2]; for (int a = 0; a < p.v.Length; a++) p.v[a] = (short)S16(s + 16 + a * z + xa); }
                    kern.Add(p);
                }
            }
        }
        void Gsub(int t)
        {
            int ll = t + U16(t + 8); foreach (int li in Lookups(t, "tnum"))
            {
                int l = ll + U16(ll + 2 + li * 2), type = U16(l), n = U16(l + 4); for (int i = 0; i < n; i++) { int s = l + U16(l + 6 + i * 2), ty = type; if (ty == 7) { ty = U16(s + 2); s += U32(s + 4); } if (ty != 1) continue; tnum ??= new ushort[glyphs]; int f = U16(s); foreach (var c in Coverage(s + U16(s + 2))) tnum[c.Key] = (ushort)(f == 1 ? c.Key + S16(s + 4) : U16(s + 6 + c.Value * 2)); }
            }
        }
        readonly Dictionary<int, short> kc = new Dictionary<int, short>();
        /// <summary>Kerning of a pair in font units.</summary>
        public int Kern(int a, int b)
        {
            if (kern.Count == 0) return 0; int key = a << 16 | b; if (kc.TryGetValue(key, out short r)) return r; r = 0;
            foreach (var p in kern) { if (!p.cov.TryGetValue(a, out int i)) continue; if (p.sets != null) { if (p.sets[i].TryGetValue(b, out short v)) { r = v; break; } } else { r = p.v[p.c1[a] * p.n2 + p.c2[b]]; break; } } kc[key] = r; return r;
        }

        // ---- outlines
        public sealed class Outline { public short[] x, y; public bool[] on; public int[] end; }
        readonly Outline[] outl; static readonly Outline Empty = new Outline { x = new short[0], y = new short[0], on = new bool[0], end = new int[0] };
        public Outline Shape(int g) => (uint)g >= (uint)glyphs ? Empty : outl[g] ??= Read(g, 0);
        Outline Read(int g, int depth)
        {
            int a = longLoca ? U32(loca + g * 4) : U16(loca + g * 2) * 2, b = longLoca ? U32(loca + g * 4 + 4) : U16(loca + g * 2 + 2) * 2; if (a == b || depth > 5) return Empty; int o = glyf + a, nc = S16(o); o += 10;
            if (nc >= 0)
            {
                var r = new Outline { end = new int[nc] }; for (int i = 0; i < nc; i++) { r.end[i] = U16(o) + 1; o += 2; } int n = nc == 0 ? 0 : r.end[nc - 1]; o += 2 + U16(o); var fl = new byte[n]; for (int i = 0; i < n;) { byte f = d[o++]; fl[i++] = f; if ((f & 8) != 0) { int k = d[o++]; while (k-- > 0 && i < n) fl[i++] = f; } }
                r.x = new short[n]; r.y = new short[n]; r.on = new bool[n]; int v = 0; for (int i = 0; i < n; i++) { int f = fl[i]; if ((f & 2) != 0) { int q = d[o++]; v += (f & 16) != 0 ? q : -q; } else if ((f & 16) == 0) { v += S16(o); o += 2; } r.x[i] = (short)v; r.on[i] = (f & 1) != 0; } v = 0; for (int i = 0; i < n; i++) { int f = fl[i]; if ((f & 4) != 0) { int q = d[o++]; v += (f & 32) != 0 ? q : -q; } else if ((f & 32) == 0) { v += S16(o); o += 2; } r.y[i] = (short)v; } return r;
            }
            var X = new List<short>(); var Y = new List<short>(); var N = new List<bool>(); var E = new List<int>(); int fla;
            do
            {
                fla = U16(o); int gi = U16(o + 2); o += 4; int e, f; if ((fla & 1) != 0) { e = S16(o); f = S16(o + 2); o += 4; } else { e = (sbyte)d[o]; f = (sbyte)d[o + 1]; o += 2; } double m0 = 1, m1 = 0, m2 = 0, m3 = 1; if ((fla & 8) != 0) { m0 = m3 = S16(o) / 16384.0; o += 2; } else if ((fla & 64) != 0) { m0 = S16(o) / 16384.0; m3 = S16(o + 2) / 16384.0; o += 4; } else if ((fla & 128) != 0) { m0 = S16(o) / 16384.0; m1 = S16(o + 2) / 16384.0; m2 = S16(o + 4) / 16384.0; m3 = S16(o + 6) / 16384.0; o += 8; }
                var c = Read(gi, depth + 1); int at = X.Count; if ((fla & 2) == 0) e = f = 0; // matching points are not used by these faces
                for (int i = 0; i < c.x.Length; i++) { double x = c.x[i], y = c.y[i]; X.Add((short)Math.Round(x * m0 + y * m2 + e)); Y.Add((short)Math.Round(x * m1 + y * m3 + f)); N.Add(c.on[i]); } foreach (int q in c.end) E.Add(at + q);
            } while ((fla & 32) != 0);
            return new Outline { x = X.ToArray(), y = Y.ToArray(), on = N.ToArray(), end = E.ToArray() };
        }
        /// <summary>The letter as a path, y down, in pixels at the given size.</summary>
        public void AddTo(PathData p, int g, double size, double x, double y, double skew)
        {
            var o = Shape(g); double k = size / upem; int s = 0; foreach (int e in o.end) { int n = e - s; if (n >= 2) Contour(o, s, n, (a, b, c, d2, t) => { double X0 = x + (a + b * skew) * k, Y0 = y - b * k, X1 = x + (c + d2 * skew) * k, Y1 = y - d2 * k; if (t == 0) p.MoveTo(X0, Y0); else if (t == 1) p.LineTo(X0, Y0); else p.QuadTo(X0, Y0, X1, Y1); }); if (n >= 2) p.Close(); s = e; }
        }
        static void Contour(Outline o, int s, int n, Action<double, double, double, double, int> f)
        {
            int st = 0; while (st < n && !o.on[s + st]) st++; double sx, sy; if (st == n) { st = 0; sx = (o.x[s] + o.x[s + n - 1]) / 2.0; sy = (o.y[s] + o.y[s + n - 1]) / 2.0; f(sx, sy, 0, 0, 0); st = -1; } else { sx = o.x[s + st]; sy = o.y[s + st]; f(sx, sy, 0, 0, 0); }
            int cnt = st < 0 ? n : n - 1, i = 1; bool ctl = false; double cx = 0, cy = 0; for (; i <= cnt; i++) { int q = s + (st + i) % n; double x = o.x[q], y = o.y[q]; if (o.on[q]) { if (ctl) f(cx, cy, x, y, 2); else f(x, y, 0, 0, 1); ctl = false; } else { if (ctl) f(cx, cy, (cx + x) / 2, (cy + y) / 2, 2); cx = x; cy = y; ctl = true; } } if (ctl) f(cx, cy, sx, sy, 2);
        }
    }

    /// <summary>Coverage of one letter and where it lies relative to the pen, y down.</summary>
    internal struct Mask { public byte[] a; public int w, h, x, y; }

    /// <summary>All faces, and the drawing of letters.</summary>
    internal sealed class FontBook
    {
        public readonly List<FontFace> faces = new List<FontFace>(); public int version; public string license = "";
        readonly Raster ras = new Raster(); readonly Scan scan = new Scan(); int[] vx = new int[256], vy = new int[256]; float lean, ox, oy;

        /// <summary>Reads a pack: Jost in its static weights and the face that stands in for missing letters.</summary>
        public void Load(byte[] b)
        {
            int o = 4; int I() { int v = b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24; o += 4; return v; }
            if (b.Length < 8 || b[0] != 'K' || b[1] != 'F' || b[2] != 'N' || b[3] != 'T') { Add(b, "Jost", 400); return; }
            int n = I(); for (int i = 0; i < n; i++) { int ln = I(), w = I(); string fam = Encoding.UTF8.GetString(b, o, ln); o += ln; int m = I(); var r = new int[m * 2]; for (int k = 0; k < r.Length; k++) r[k] = I(); int z = I(); var f = new byte[z]; Buffer.BlockCopy(b, o, f, 0, z); o += z; faces.Add(new FontFace(f, fam, w, r) { index = faces.Count }); }
            if (o < b.Length) license = Encoding.UTF8.GetString(b, o, b.Length - o); version++; sets.Clear();
        }
        public void Add(byte[] ttf, string family, int weight) { faces.Add(new FontFace(ttf, family, weight, new[] { 0, 0x10ffff }) { index = faces.Count }); version++; sets.Clear(); }

        readonly Dictionary<string, FontFace[]> sets = new Dictionary<string, FontFace[]>();
        /// <summary>Faces to ask in order for a list of families and a weight.</summary>
        public FontFace[] Set(string families, int weight)
        {
            string key = weight + "|" + families; if (sets.TryGetValue(key, out var r)) return r; var l = new List<FontFace>(); var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Fam(string f) { if (!done.Add(f)) return; int best = -1; foreach (var x in faces) if (string.Equals(x.family, f, StringComparison.OrdinalIgnoreCase) && (best < 0 || Better(x.weight, best, weight))) best = x.weight; if (best >= 0) foreach (var x in faces) if (x.weight == best && string.Equals(x.family, f, StringComparison.OrdinalIgnoreCase)) l.Add(x); }
            foreach (var f in families.Split(',')) Fam(f.Trim().Trim('"', '\'')); foreach (var x in faces.ToArray()) if (x.ranges.Length == 2 && x.ranges[0] == 0) Fam(x.family); foreach (var x in faces.ToArray()) Fam(x.family); r = l.ToArray(); sets[key] = r; return r;
        }
        static bool Better(int a, int b, int w) { if (a == b) return false; int Rank(int x) => w >= 400 && w <= 500 ? (x >= w && x <= 500 ? x - w : x < w ? 1000 + w - x : 2000 + x - w) : w < 400 ? (x <= w ? w - x : 1000 + x - w) : (x >= w ? x - w : 1000 + w - x); return Rank(a) < Rank(b); }

        /// <summary>One letter as grey coverage. sub: quarter pixels to the right. The outline is rounded to 1/64 pixel first and in-between points are cut to that grid, like the browser's font reader does.</summary>
        public Mask Draw(FontFace f, int g, float size, int sub, bool oblique)
        {
            var o = f.Shape(g); int n = o.x.Length; var m = new Mask(); if (n == 0) return m; if (vx.Length < n) { vx = new int[n * 2]; vy = new int[n * 2]; }
            float k = size / f.upem * 64f; lean = oblique ? 0.25f : 0; ox = sub * 0.25f; oy = 0; for (int i = 0; i < n; i++) { vx[i] = (int)Math.Floor(o.x[i] * k + 0.5f); vy[i] = (int)Math.Floor(o.y[i] * k + 0.5f); }
            float x0 = 1e30f, y0 = 1e30f, x1 = -1e30f, y1 = -1e30f; for (int i = 0; i < n; i++) { float x = PX(vx[i], vy[i]), y = PY(vy[i]); if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            int l = (int)Math.Floor(x0), t = (int)Math.Floor(y0), r = (int)Math.Ceiling(x1), b = (int)Math.Ceiling(y1); m.w = r - l; m.h = b - t; m.x = l; m.y = t; if (m.w <= 0 || m.h <= 0 || m.w > 2000 || m.h > 2000) { m.w = m.h = 0; return m; }
            m.a = new byte[m.w * m.h]; ox -= l; oy = -t; bool box = o.end.Length == 1 && n == 4 && !oblique && ((vx[0] == vx[1] && vy[1] == vy[2] && vx[2] == vx[3] && vy[3] == vy[0]) || (vy[0] == vy[1] && vx[1] == vx[2] && vy[2] == vy[3] && vx[3] == vx[0])); int s = 0;
            if (box && m.w >= 3) { ras.Begin(m.w, m.h); foreach (int e in o.end) { Loop(o, s, e, false); s = e; } ras.Sweep(m.a, 0, m.w); } else { scan.Begin(); foreach (int e in o.end) { Loop(o, s, e, true); s = e; } scan.Sweep(m.w, m.h, m.a, 0, m.w, false); } return m;
        }
        float PX(int x, int y) => (x + y * lean) / 64f + ox; float PY(int y) => y / -64f + oy; static int Q(float v) => (int)Math.Floor(v * 256 + 0.5f);
        void Loop(FontFace.Outline o, int s, int e, bool sc)
        {
            int n = e - s; if (n < 2) return; int st = s; while (st < e && !o.on[st]) st++; int sx, sy, first, cnt; if (st == e) { sx = (vx[s] + vx[e - 1]) / 2; sy = (vy[s] + vy[e - 1]) / 2; first = s; cnt = n; } else { sx = vx[st]; sy = vy[st]; first = st + 1; cnt = n - 1; }
            if (sc) scan.Move(PX(sx, sy), PY(sy)); else ras.MoveTo(Q(PX(sx, sy)), Q(PY(sy))); bool ctl = false; int cx = 0, cy = 0;
            for (int j = 0; j < cnt; j++) { int i = s + (first - s + j) % n, x = vx[i], y = vy[i]; if (o.on[i]) { if (ctl) Bend(sc, cx, cy, x, y); else if (sc) scan.Line(PX(x, y), PY(y)); else ras.LineTo(Q(PX(x, y)), Q(PY(y))); ctl = false; } else { if (ctl) Bend(sc, cx, cy, (cx + x) / 2, (cy + y) / 2); cx = x; cy = y; ctl = true; } }
            if (ctl) Bend(sc, cx, cy, sx, sy); if (sc) scan.Shut(); else ras.Close();
        }
        void Bend(bool sc, int a, int b, int x, int y) { if (sc) scan.Bend(PX(a, b), PY(b), PX(x, y), PY(y)); else ras.ConicTo(Q(PX(a, b)), Q(PY(b)), Q(PX(x, y)), Q(PY(y))); }

        // ---- the browser strengthens light text on dark and thins dark text a little, by the brightness of the colour in eight steps
        public static double Contrast = 0.2, Gamma = 1.2; static byte[][] lut;
        public static byte[] Curve(int lum3)
        {
            lut ??= new byte[8][]; var t = lut[lum3]; if (t != null) return t; t = new byte[256]; int l = lum3 << 5 | lum3 << 2 | lum3 >> 1; double src = l / 255.0, lin = Math.Pow(src, Gamma), dst = 1 - src, ld = Math.Pow(dst, Gamma), adj = Contrast * ld;
            for (int i = 0; i < 256; i++) { double raw = i / 255.0, a = raw + (1 - raw) * adj * raw; if (Math.Abs(dst - src) < 1.0 / 256) t[i] = (byte)Math.Floor(255 * a + 0.5); else { double o = Math.Pow(lin * a + ld * (1 - a), 1 / Gamma); t[i] = (byte)Math.Max(0, Math.Min(255, Math.Floor(255 * (o - dst) / (src - dst) + 0.5))); } } lut[lum3] = t; return t;
        }
        public static void ResetCurves() { lut = null; }
        public static int Bright(uint rgba) { double r = Math.Pow((rgba & 255) / 255.0, Gamma), g = Math.Pow((rgba >> 8 & 255) / 255.0, Gamma), b = Math.Pow((rgba >> 16 & 255) / 255.0, Gamma), l = Math.Pow(r * 0.2126 + g * 0.7152 + b * 0.0722, 1 / Gamma); return (int)Math.Floor(l * 255 + 0.5) >> 5; }
    }

    /// <summary>A face set at one size: what layout and painting ask for.</summary>
    internal sealed class FontInst
    {
        public readonly FontBook book; public readonly FontFace[] set; public readonly float size; public readonly bool oblique, tnum; public readonly int ascent, descent, id; public readonly float lineGap, zero, ex;
        readonly long[] scale; readonly long[] mult; static int ids;
        FontInst(FontBook b, FontFace[] s, float z, bool ob, bool tn)
        {
            float full = z; z = (float)Math.Floor((float)(z * 100f)) / 100f; /* sizes are cut to hundredths, and to 1/64 for the letters themselves */ int px = (int)(z * 64f); if (px < 1) px = 1; book = b; set = s; size = px / 64f; oblique = ob; tnum = tn; id = ++ids; scale = new long[s.Length]; mult = new long[s.Length]; for (int i = 0; i < s.Length; i++) { int up = s[i].upem == 16000 ? 1000 : s[i].upem; scale[i] = (((long)px << 16) + up / 2) / up; mult[i] = ((long)(z * 65536.0) << 16) / s[i].upem; }
            if (s.Length > 0) { var f = s[0]; double a = f.ascent * (double)z / f.upem, d = f.descent * (double)z / f.upem; ascent = (int)Math.Floor(a + 0.5); descent = z == 36 ? 13 : (int)Math.Floor(d + 0.5); /* 13.5 at 36 pixels: the browser comes out one lower there, and only there */ lineGap = f.lineGap * z / f.upem; zero = 0; int g = f.Glyph('0'); zero = g != 0 ? Advance(0, tn ? f.Tnum(g) : g) : z / 2; ex = full * 0.46f; }
        }
        static readonly Dictionary<(string, int, float, bool, bool, int), FontInst> all = new Dictionary<(string, int, float, bool, bool, int), FontInst>();
        public static FontInst Get(FontBook b, string families, int weight, float size, bool oblique, bool tnum) { var k = (families, weight, size, oblique, tnum, b.version); if (!all.TryGetValue(k, out var r) || r.book != b) { r = new FontInst(b, b.Set(families, weight), size, oblique, tnum); all[k] = r; } return r; }

        /// <summary>The same letters in another size, for drawings and scaled things.</summary>
        public static FontInst Exact(FontInst f, float size) { var k = ("#" + f.id, 0, size, f.oblique, f.tnum, f.book.version); if (!all.TryGetValue(k, out var r)) all[k] = r = new FontInst(f.book, f.set, size, f.oblique, f.tnum); return r; }

        /// <summary>Width of a letter the way FreeType rounds it (16.16).</summary>
        public float Advance(int face, int g) { var f = set[face]; long u = f.Adv(g); if (f.upem == 16000) u /= 16; return (u * scale[face] + 32 >> 6) / 65536f; }
        public float KernOf(int face, int a, int b) { int k = set[face].Kern(a, b); return k == 0 ? 0 : (k * mult[face] + 32768 >> 16) / 65536f; }

        /// <summary>Face for a character: the first one that lists and has it. The last resort is the empty box of the first face.</summary>
        public int Find(int c, out int g)
        {
            if (c < 0x300) { int q = quick[c]; if (q != 0) { g = q & 0xffff; return (q >> 16) - 1; } }
            int r = 0; g = 0; for (int i = 0; i < set.Length; i++) { var f = set[i]; if (!f.Covers(c)) continue; int x = f.Glyph(c); if (x == 0) continue; g = tnum ? f.Tnum(x) : x; r = i; break; } if (c < 0x300) quick[c] = r + 1 << 16 | g; return r;
        }
        readonly int[] quick = new int[0x300];

        /// <summary>Places the letters of s[a..b). Returns the width. Letters beyond the plane (surrogates) take two places, the second one empty.</summary>
        public float Shape(string s, int a, int b, float spacing, Run r)
        {
            float x = 0; int pf = -1, pg = 0, n = b - a; if (r != null) { r.Room(n); r.n = n; r.font = this; } for (int i = a; i < b; i++)
            {
                int c = s[i], k = i - a; if (char.IsHighSurrogate((char)c) && i + 1 < b) { c = char.ConvertToUtf32((char)c, s[i + 1]); } else if (char.IsLowSurrogate((char)c)) { if (r != null) { r.g[k] = 0; r.f[k] = 255; r.x[k] = x; } continue; }
                if (c == '\n' || c == '\t' || c == '\r') c = ' '; if (c == 0x200b || c == 0xad) { if (r != null) { r.g[k] = 0; r.f[k] = 255; r.x[k] = x; } continue; }
                int f = Find(c, out int g); if (f == pf) { float q = KernOf(f, pg, g); if (q != 0) x += q; } if (r != null) { r.g[k] = (ushort)g; r.f[k] = (byte)f; r.x[k] = x; } x += Advance(f, g) + spacing; pf = f; pg = g;
            }
            if (r != null) { r.x[n] = x; r.width = x; } return x;
        }
        public float Measure(string s) => Shape(s, 0, s.Length, 0, null);
        readonly Dictionary<(string, float), Run> pieces = new Dictionary<(string, float), Run>();
        /// <summary>A text with its letters placed; the same text gives the same object.</summary>
        public Run Piece(string s, float spacing) { var k = (s, spacing); if (pieces.TryGetValue(k, out var r)) return r; r = new Run(); Shape(s, 0, s.Length, spacing, r); if (pieces.Count > 3000) pieces.Clear(); pieces[k] = r; return r; }
    }

    /// <summary>Placed letters of a piece of text: glyph, face and pen position from the start.</summary>
    internal sealed class Run
    {
        public ushort[] g = new ushort[16]; public byte[] f = new byte[16]; public float[] x = new float[17]; public int n; public float width; public FontInst font;
        public void Room(int k) { if (g.Length < k) { k = Math.Max(k, g.Length * 2); g = new ushort[k]; f = new byte[k]; x = new float[k + 1]; } }
    }
}
