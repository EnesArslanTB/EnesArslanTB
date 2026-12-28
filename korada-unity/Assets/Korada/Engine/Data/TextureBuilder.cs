// Turns tiles of picture sheets into layers of texture arrays, with all their smaller levels and block compressed (BC3), the way the browser version does it on the graphics card.
// Layout: A = colour (sRGB) + roughness (or coverage), N = normal xy + metal (or height). Colour sheets are ordinary pictures.
// The other sheets are grey planes, [ normal x | normal y ] above [ roughness/2 | metal or height/2 | empty ].
// A tile is worked through in strips: four rows of a level are kept, packed as soon as they are complete, and every two rows give one row of the next level.
using System;

namespace Korada
{
    /// <summary>The finished bytes of a texture array: BC3, mip[m] holds all layers of level m one after another, top row of blocks first.</summary>
    public sealed class Blocks
    {
        public int size, layers, mips; public bool srgb, clamp; public byte[][] mip;
        /// <summary>Bytes of one layer of a level.</summary>
        public int LayerBytes(int m) { int n = Math.Max(1, size >> m >> 2); return n * n * 16; }
    }

    internal static unsafe class TextureBuilder
    {
        /// <summary>Size of the first level: the full one times scale, always a power of two.</summary>
        public static int Size(double size, double scale) { int want = (int)Math.Floor(size * scale + 0.5), s = 4; while (s * 3 / 2 <= want) s *= 2; return s; }
        public static Blocks Empty(int size, int layers, bool srgb, bool clamp)
        {
            int m = 1; while (size >> m > 0) m++; var o = new Blocks { size = size, layers = layers, mips = m, srgb = srgb, clamp = clamp, mip = new byte[m][] }; for (int i = 0; i < m; i++) o.mip[i] = new byte[o.LayerBytes(i) * layers]; return o;
        }

        // ---- reading a tile in the size it gets
        /// <summary>For each row or column: the texel before it and how much of the next one belongs to it (of 256). Beyond the edge of the sheet the last texel goes on.</summary>
        static int Axis(int n, double from, double len, int max, double edge, int* at, int* part)
        {
            bool all0 = true, all128 = true; for (int i = 0; i < n; i++)
            {
                double u = (i + 0.5) / n; u = u < edge ? edge : u > 1 - edge ? 1 - edge : u; double t = from + u * len - 0.5, f = Math.Floor(t); int k = (int)f, p = (int)((t - f) * 256 + 0.5); if (p == 256) { k++; p = 0; } if (k < 0) { k = 0; p = 0; } if (k >= max - 1) { k = max - 1; p = 0; }
                at[i] = k; part[i] = p; if (p != 0 || k != at[0] + i) all0 = false; if (p != 128) all128 = false;
            }
            return all0 ? 0 : all128 ? 1 : 2;
        }

        /// <summary>One grey plane of a sheet or a colour sheet, row by row.</summary>
        struct Reader
        {
            byte* src; int stride, n, kind, r0, r1; int* at, part, atY, partY; int* h0, h1; byte* line; // kind 0: as it is, 1: the middle of four texels, 2: anything else
            public Reader(Raw s, double x, double y, double w, double h, int n, double edge, bool colour, ref byte* mem) : this()
            {
                this.n = n; src = s.p; stride = s.stride; at = (int*)mem; part = at + n; atY = part + n; partY = atY + n; mem += n * 16; int a = Axis(n, x * s.width, w * s.width, s.width, edge, at, part), b = Axis(n, y * s.height, h * s.height, s.height, edge, atY, partY); kind = a == b ? a : 2; r0 = r1 = -1;
                if (kind != 0) { line = mem; mem += n * (colour ? 4 : 1) + 15 & ~15; } if (kind == 2) { h0 = (int*)mem; mem += n * (colour ? 16 : 4); h1 = (int*)mem; mem += n * (colour ? 16 : 4); }
            }

            public byte* Grey(int y)
            {
                byte* s = src + (long)atY[y] * stride; if (kind == 0) return s + at[0]; byte* o = line; int* a = at, p = part; int m = n; if (kind == 1) { byte* t = s + stride; for (int x = 0; x < m; x++) { int i = a[x]; o[x] = (byte)(s[i] + s[i + 1] + t[i] + t[i + 1] + 2 >> 2); } return o; }
                int k = partY[y]; Rows(atY[y], k, false); int* f = h0, g = h1; if (k == 0) for (int x = 0; x < m; x++) o[x] = (byte)(f[x] + 128 >> 8); else { ulong j = (ulong)(256 - k), l = (ulong)k; for (int x = 0; x < m; x += 2) { ulong v = *(ulong*)(f + x) * j + *(ulong*)(g + x) * l + 0x800000008000; o[x] = (byte)(v >> 16); o[x + 1] = (byte)(v >> 48); } } return o; // two at a time
            }
            public uint* Colour(int y)
            {
                uint* s = (uint*)src + (long)atY[y] * stride; if (kind == 0) return s + at[0]; uint* o = (uint*)line; int m = n;
                if (kind == 1) { uint* t = s + stride; for (int x = 0; x < m; x++) { int i = at[x]; uint a = s[i], b = s[i + 1], c = t[i], d = t[i + 1]; o[x] = Quarter(a, b, c, d); } return o; }
                int k = partY[y]; Rows(atY[y], k, true); byte* q = line; for (int x = 0; x < m * 4; x++) q[x] = (byte)(k == 0 ? h0[x] + 128 >> 8 : (h0[x] << 8) + (h1[x] - h0[x]) * k + 32768 >> 16); return o;
            }
            // two neighbouring rows of the sheet, already stretched sideways (values * 256)
            void Rows(int r, int k, bool colour)
            {
                if (r == r1) { var t = h0; h0 = h1; h1 = t; r1 = r0; r0 = r; } if (r != r0) { Stretch(r, h0, colour); r0 = r; } if (k != 0 && r1 != r + 1) { Stretch(r + 1, h1, colour); r1 = r + 1; }
            }
            void Stretch(int r, int* o, bool colour)
            {
                int* a = at, p = part; int m = n; if (!colour) { byte* s = src + (long)r * stride; for (int x = 0; x < m; x++) { byte* q = s + a[x]; int v = q[0], k = p[x]; o[x] = k == 0 ? v << 8 : (v << 8) + (q[1] - v) * k; } return; }
                for (int x = 0; x < m; x++) { byte* q = src + ((long)r * stride + a[x]) * 4; int k = p[x]; for (int c = 0; c < 4; c++) o[x * 4 + c] = k == 0 ? q[c] << 8 : (q[c] << 8) + (q[c + 4] - q[c]) * k; }
            }
        }
        /// <summary>Mean of four pixels, halves go up: on the graphics card they mostly do as well.</summary>
        static uint Quarter(uint a, uint b, uint c, uint d) => (a & 0xff00ff) + (b & 0xff00ff) + (c & 0xff00ff) + (d & 0xff00ff) + 0x20002 >> 2 & 0xff00ff | ((a >> 8 & 0xff00ff) + (b >> 8 & 0xff00ff) + (c >> 8 & 0xff00ff) + (d >> 8 & 0xff00ff) + 0x20002 >> 2 & 0xff00ff) << 8;

        // ---- one tile
        /// <summary>
        /// Writes one tile of a sheet pair into a layer. a: colour sheet, b: plane sheet, x y w h: the tile in parts of the sheet.
        /// mode: 0 colour + rough, 1 normal + metal, 2 colour + alpha, 3 normal + rough + height, 4 normal + rough, 5 colour + alpha stored with a floor of a quarter.
        /// cover above 0: colours of the smaller levels are weighted by their alpha and the alpha gets steeper, so that leaves and hair do not fade away in the distance.
        /// Different layers can be written at the same time.
        /// </summary>
        public static void Tile(Blocks o, int layer, Raw a, Raw b, double x, double y, double w, double h, int mode, double cover, Room room)
        {
            int s = o.size; byte* mem = room.Take(s * 160L + 4096), top = mem; mem += -(long)mem & 63; uint** rows = stackalloc uint*[o.mips + 1]; for (int l = 0; l < o.mips; l++) { rows[l] = (uint*)mem; mem += Math.Max(16, (s >> l) * 16); }
            byte* steep = stackalloc byte[1024]; if (cover > 0) for (int i = 0; i <= 1020; i++) { double v = (i / 1020.0 - 0.5) * cover + 0.5; steep[i] = (byte)((v < 0 ? 0 : v > 1 ? 1 : v) * 255 + 0.5); }
            byte* cut = stackalloc byte[256]; if (mode == 5) for (int i = 0; i < 256; i++) { double v = (i / 255.0 - 0.27) / 0.7; cut[i] = (byte)((v < 0 ? 0 : v > 1 ? 1 : v) * 255 + 0.5); }
            double edge = 0.5 / (w * b.width * 0.25); const double T = 1 / 3.0; Reader c = default, r = default, e = default, nx = default, ny = default; bool colour = mode == 0 || mode == 2 || mode == 5;
            if (colour) c = new Reader(a, x, y, w, h, s, 0, true, ref mem); else { nx = new Reader(b, x * 0.5, y * 2 * T, w * 0.5, h * 2 * T, s, 0, false, ref mem); ny = new Reader(b, 0.5 + x * 0.5, y * 2 * T, w * 0.5, h * 2 * T, s, 0, false, ref mem); }
            if (mode == 0 || mode == 3 || mode == 4) r = new Reader(b, x * 0.25, 2 * T + y * T, w * 0.25, h * T, s, edge, false, ref mem); if (mode == 1 || mode == 3) e = new Reader(b, 0.25 + x * 0.25, 2 * T + y * T, w * 0.25, h * T, s, edge, false, ref mem);
            fixed (int* linear = Linear, limit = Limit) fixed (byte* coarse = Coarse) for (int i = 0; i < s; i++)
                {
                    uint* d = rows[0] + (i & 3) * s; if (colour)
                    {
                        uint* p = c.Colour(i); if (mode == 0) { byte* q = r.Grey(i); for (int k = 0; k < s; k++) d[k] = p[k] & 0xffffff | (uint)q[k] << 24; } else if (mode == 2) Buffer.MemoryCopy(p, d, s * 4, s * 4); else for (int k = 0; k < s; k++) d[k] = p[k] & 0xffffff | (uint)cut[p[k] >> 24] << 24;
                    }
                    else
                    {
                        byte* p = nx.Grey(i), q = ny.Grey(i), t = mode == 1 ? e.Grey(i) : r.Grey(i); if (mode == 3) { byte* v = e.Grey(i); for (int k = 0; k < s; k++) d[k] = (uint)(p[k] | q[k] << 8 | t[k] << 16) | (uint)v[k] << 24; } else for (int k = 0; k < s; k++) d[k] = (uint)(p[k] | q[k] << 8 | t[k] << 16) | 0xff000000;
                    }
                    for (int l = 0, j = i; ; l++, j >>= 1)
                    {
                        int n = s >> l; uint* z = rows[l]; if ((j & 3) == 3 || j == n - 1) { int bw = Math.Max(1, n >> 2); fixed (byte* to = o.mip[l]) { ulong* u = (ulong*)(to + (long)o.LayerBytes(l) * layer) + (j >> 2) * bw * 2L; if (n >= 4) for (int k = 0; k < bw; k++, u += 2) Bc3(z + k * 4, n, u); else { uint* f = stackalloc uint[16]; for (int k = 0; k < 16; k++) f[k] = z[Math.Min(k >> 2, n - 1) * n + Math.Min(k & 3, n - 1)]; Bc3(f, 4, u); } } }
                        if ((j & 1) == 0 || n == 1) break; Half(z + (j - 1 & 3) * n, z + (j & 3) * n, rows[l + 1] + (j >> 1 & 3) * (n >> 1), n >> 1, o.srgb, cover > 0 ? steep : null, linear, limit, coarse);
                    }
                }
            room.Give(top);
        }

        // ---- smaller levels: colours are averaged as light, not as numbers
        static readonly int[] Linear = MakeLinear(), Limit = MakeLimit(); static readonly byte[] Coarse = MakeCoarse(); // Linear: light * 2^24. Limit: from which sum of four on the next number is nearer. Coarse: the number at the start of each of 4096 steps
        static double Light(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static int[] MakeLinear() { var o = new int[256]; for (int i = 0; i < 256; i++) o[i] = (int)(Light(i / 255.0) * (1 << 24) + 0.5); return o; }
        static int[] MakeLimit() { var o = new int[256]; for (int i = 0; i < 255; i++) o[i] = (int)Math.Ceiling(Light((i + 0.5) / 255) * (1 << 26)); o[255] = int.MaxValue; return o; }
        static byte[] MakeCoarse() { var o = new byte[4098]; int v = 0; for (int i = 0; i < o.Length; i++) { while (i << 14 >= Limit[v]) v++; o[i] = (byte)v; } return o; }

        static void Half(uint* a, uint* b, uint* o, int n, bool srgb, byte* steep, int* lin, int* limit, byte* coarse)
        {
            if (!srgb) { for (int x = 0; x < n; x++, a += 2, b += 2) o[x] = Quarter(a[0], a[1], b[0], b[1]); return; }
            for (int x = 0; x < n; x++, a += 2, b += 2)
            {
                uint p = a[0], q = a[1], r = b[0], t = b[1], al = (p >> 24) + (q >> 24) + (r >> 24) + (t >> 24); int R, G, B; if (steep == null || ((p ^ q | p ^ r | p ^ t) >> 24) == 0)
                {
                    R = lin[p & 255] + lin[q & 255] + lin[r & 255] + lin[t & 255]; G = lin[p >> 8 & 255] + lin[q >> 8 & 255] + lin[r >> 8 & 255] + lin[t >> 8 & 255]; B = lin[p >> 16 & 255] + lin[q >> 16 & 255] + lin[r >> 16 & 255] + lin[t >> 16 & 255];
                }
                else
                {
                    long i = 51 + 10 * (p >> 24), j = 51 + 10 * (q >> 24), k = 51 + 10 * (r >> 24), m = 51 + 10 * (t >> 24); double f = 4.0 / (i + j + k + m); // weight: alpha + 0.02
                    R = (int)((lin[p & 255] * i + lin[q & 255] * j + lin[r & 255] * k + lin[t & 255] * m) * f); G = (int)((lin[p >> 8 & 255] * i + lin[q >> 8 & 255] * j + lin[r >> 8 & 255] * k + lin[t >> 8 & 255] * m) * f); B = (int)((lin[p >> 16 & 255] * i + lin[q >> 16 & 255] * j + lin[r >> 16 & 255] * k + lin[t >> 16 & 255] * m) * f);
                }
                int u = coarse[R >> 14], v = coarse[G >> 14], w = coarse[B >> 14]; if (R >= limit[u]) u++; if (G >= limit[v]) v++; if (B >= limit[w]) w++; o[x] = (uint)(u | v << 8 | w << 16) | (steep == null ? al + 2 >> 2 : steep[al]) << 24;
            }
        }

        // ---- block compression
        static int To5(double v) => (int)((v < 0 ? 0 : v > 255 ? 255 : v) * (31 / 255.0) + 0.5);
        static int To6(double v) => (int)((v < 0 ? 0 : v > 255 ? 255 : v) * (63 / 255.0) + 0.5);

        /// <summary>Packs 4 x 4 pixels into 16 bytes. The two end colours lie on the main axis of the colours (three steps of the power method), pulled in by 1/24 of its length.</summary>
        static void Bc3(uint* p, int stride, ulong* o)
        {
            uint first = p[0], same = 0, sum = 0; int sg = 0; ulong A = 0, B = 0, C = 0; uint* q = p; for (int y = 0; y < 4; y++, q += stride) for (int x = 0; x < 4; x++) { uint c = q[x]; same |= c ^ first; ulong g = c >> 8 & 255, rb = c & 255 | (ulong)(c & 0xff0000) << 16; sum += c & 0xff00ff; sg += (int)g; A += rb * (c & 255); B += rb * g; C += g * g | (rb >> 32) * (rb & 0xffffffff00000000); } // two numbers in each of A, B and C: rr rb, rg gb, gg bb
            if (same >> 24 == 0) o[0] = (first >> 24) * 257; else
            {
                int lo = 255, hi = 0; q = p; for (int y = 0; y < 4; y++, q += stride) for (int x = 0; x < 4; x++) { int a = (int)(q[x] >> 24); lo = Math.Min(lo, a); hi = Math.Max(hi, a); }
                int m = (7 << 20) / (hi - lo) + 1; ulong al = (uint)(hi | lo << 8); hi = hi * m + (1 << 19); q = p; for (int y = 0, s = 16; y < 4; y++, q += stride) for (int x = 0; x < 4; x++, s += 3) al |= (ulong)(0x17654320 >> (hi - (int)(q[x] >> 24) * m >> 20 << 2) & 7) << s; o[0] = al;
            }

            uint e0, e1, bits = 0; if ((same & 0xffffff) == 0) { e0 = e1 = (uint)(To5(first & 255) << 11 | To6(first >> 8 & 255) << 5 | To5(first >> 16 & 255)); o[1] = e0 | e1 << 16; return; }
            int sr = (int)(sum & 0xffff), sb = (int)(sum >> 16); double c00 = 16 * (int)(uint)A - sr * sr, c11 = 16 * (int)(uint)C - sg * sg, c22 = 16 * (int)(C >> 32) - sb * sb, c01 = 16 * (int)(uint)B - sr * sg, c02 = 16 * (int)(A >> 32) - sr * sb, c12 = 16 * (int)(B >> 32) - sg * sb, u, v, w; const double E = 1.0404; // E: the shader's 1e-6 in these units (16 * 255 * 255)
            if (c11 > c00 && c11 > c22) { u = c01 + E; v = c11 + E; w = c12 + E; } else if (c11 <= c00 && c00 > c22) { u = c00 + E; v = c01 + E; w = c02 + E; } else { u = c02 + E; v = c12 + E; w = c22 + E; }
            for (int i = 0; i < 3; i++) { double a = c00 * u + c01 * v + c02 * w, b = c01 * u + c11 * v + c12 * w; w = c02 * u + c12 * v + c22 * w; u = a; v = b; } double len = Math.Sqrt(u * u + v * v + w * w); if (len > 0) { len = 1 / len; u *= len; v *= len; w *= len; } else u = v = w = 0.577;
            int X = (int)(u * 1048576), Y = (int)(v * 1048576), Z = (int)(w * 1048576), mn = int.MaxValue, mx = int.MinValue; q = p; for (int y = 0; y < 4; y++, q += stride) for (int x = 0; x < 4; x++) { uint c = q[x]; int d = (int)(c & 255) * X + (int)(c >> 8 & 255) * Y + (int)(c >> 16 & 255) * Z; mn = Math.Min(mn, d); mx = Math.Max(mx, d); }
            double ar = sr / 16.0, ag = sg / 16.0, ab = sb / 16.0, mid = ar * u + ag * v + ab * w, l0 = mn / 1048576.0 - mid, l1 = mx / 1048576.0 - mid, ins = (l1 - l0) / 24; l0 += ins; l1 -= ins;
            int r0 = To5(ar + u * l1), g0 = To6(ag + v * l1), b0 = To5(ab + w * l1), r1 = To5(ar + u * l0), g1 = To6(ag + v * l0), b1 = To5(ab + w * l0); e0 = (uint)(r0 << 11 | g0 << 5 | b0); e1 = (uint)(r1 << 11 | g1 << 5 | b1); if (e0 < e1) { uint t = e0; e0 = e1; e1 = t; int k = r0; r0 = r1; r1 = k; k = g0; g0 = g1; g1 = k; k = b0; b0 = b1; b1 = k; }
            if (e0 != e1) // which of the four colours on the line is nearest: three limits, in whole numbers (1953 = 31 * 63)
            {
                X = (r1 - r0) * 63; Y = (g1 - g0) * 31; Z = (b1 - b0) * 63; const double F = 255.0 / 1953; double dd = F / 6 * ((double)X * X + (double)Y * Y + (double)Z * Z), at = F * (r0 * 63.0 * X + g0 * 31.0 * Y + b0 * 63.0 * Z) + 2097151.999999; int t1 = (int)(at + dd) - 2097152, t2 = (int)(at + dd * 3) - 2097152, t3 = (int)(at + dd * 5) - 2097152;
                q = p; for (int y = 0, s = 0; y < 4; y++, q += stride) for (int x = 0; x < 4; x++, s += 2) { uint c = q[x]; int d = (int)(c & 255) * X + (int)(c >> 8 & 255) * Y + (int)(c >> 16 & 255) * Z; bits |= (uint)(t2 - d >> 31 & 1 | (t1 - d ^ t3 - d) >> 31 & 2) << s; } // codes along the line: 0 2 3 1
            }
            o[1] = e0 | e1 << 16 | (ulong)bits << 32;
        }
    }
}
