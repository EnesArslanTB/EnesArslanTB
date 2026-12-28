// The lossless half of WebP: whole pictures (the masks) and the alpha planes of lossy ones.
using System;
using System.Collections.Generic;

namespace Korada
{
    static unsafe class Lossless
    {
        /// <summary>Bits from the lowest up. After Fill at least 56 are there.</summary>
        struct Bits
        {
            public byte* p, e; public ulong v; public int n, over;
            public void Fill()
            {
                if (e - p >= 8) { v |= *(ulong*)p << n; p += 63 - n >> 3; n |= 56; return; }
                while (n <= 56) { if (p < e) v |= (ulong)*p++ << n; else if (++over > 16) throw new FormatException("the picture ends too early"); n += 8; }
            }
            public int Get(int k) { if (n < k) Fill(); int x = (int)v & (1 << k) - 1; v >>= k; n -= k; return x; }
        }

        /// <summary>What was done to the picture before it was packed, undone in reverse order.</summary>
        struct Step { public int kind, bits, w; public uint[] data; }

        // A prefix code is a list of numbers: 256 for the next 8 bits (value * 16 + length, -1: longer than that), then for each length its first code, how many there are and where they start, then the values.
        const int Quick = 256, First = 256, Count = 272, Start = 288, Sorted = 304;
        static readonly int[] Sizes = { 280, 256, 256, 256, 40 }; // green and lengths, red, blue, alpha, distances
        static readonly byte[] Order = { 17, 18, 0, 1, 2, 3, 4, 5, 16, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        static readonly byte[] Near =
        {
            0x18, 0x07, 0x17, 0x19, 0x28, 0x06, 0x27, 0x29, 0x16, 0x1a, 0x26, 0x2a, 0x38, 0x05, 0x37, 0x39, 0x15, 0x1b, 0x36, 0x3a, 0x25, 0x2b, 0x48, 0x04, 0x47, 0x49, 0x14, 0x1c, 0x35, 0x3b, 0x46, 0x4a, 0x24, 0x2c, 0x58, 0x45, 0x4b, 0x34, 0x3c, 0x03,
            0x57, 0x59, 0x13, 0x1d, 0x56, 0x5a, 0x23, 0x2d, 0x44, 0x4c, 0x55, 0x5b, 0x33, 0x3d, 0x68, 0x02, 0x67, 0x69, 0x12, 0x1e, 0x66, 0x6a, 0x22, 0x2e, 0x54, 0x5c, 0x43, 0x4d, 0x65, 0x6b, 0x32, 0x3e, 0x78, 0x01, 0x77, 0x79, 0x53, 0x5d, 0x11, 0x1f,
            0x64, 0x6c, 0x42, 0x4e, 0x76, 0x7a, 0x21, 0x2f, 0x75, 0x7b, 0x31, 0x3f, 0x63, 0x6d, 0x52, 0x5e, 0x00, 0x74, 0x7c, 0x41, 0x4f, 0x10, 0x20, 0x62, 0x6e, 0x30, 0x73, 0x7d, 0x51, 0x5f, 0x40, 0x72, 0x7e, 0x61, 0x6f, 0x50, 0x71, 0x7f, 0x60, 0x70,
        }; // the short distances: rows up * 16 + 8 - columns

        static int Sub(int n, int bits) => n + (1 << bits) - 1 >> bits;

        /// <summary>Alpha, red, green, blue from the top bits down. w and h are given for alpha planes, which have no header.</summary>
        public static uint* Decode(byte* p, int size, int w, int h, Room m, out int W, out int H, out bool alpha)
        {
            var r = new Bits { p = p, e = p + size }; alpha = false; if (w == 0) { if (r.Get(8) != 0x2f) throw new FormatException("not a lossless picture"); w = r.Get(14) + 1; h = r.Get(14) + 1; alpha = r.Get(1) != 0; if (r.Get(3) != 0) throw new FormatException("unknown version"); }
            W = w; H = h; var steps = new List<Step>(); int seen = 0, x = w; while (r.Get(1) != 0)
            {
                var s = new Step { kind = r.Get(2), w = x }; if ((seen & 1 << s.kind) != 0) throw new FormatException("damaged picture"); seen |= 1 << s.kind;
                if (s.kind < 2) { s.bits = r.Get(3) + 2; int tw = Sub(x, s.bits), th = Sub(h, s.bits); s.data = new uint[tw * th]; fixed (uint* d = s.data) Image(ref r, d, tw, th, false); }
                else if (s.kind == 3)
                {
                    int n = r.Get(8) + 1; s.bits = n > 16 ? 0 : n > 4 ? 1 : n > 2 ? 2 : 3; s.data = new uint[256]; fixed (uint* d = s.data) { Image(ref r, d, n, 1, false); for (int i = 1; i < n; i++) d[i] = Sum(d[i], d[i - 1]); } x = Sub(x, s.bits);
                }
                steps.Add(s);
            }
            var o = (uint*)m.Take((long)w * h * 4); Image(ref r, o, x, h, true); for (int i = steps.Count; i-- > 0;) Undo(steps[i], o, h); return o;
        }

        // ---- codes
        static void Build(byte[] len, int n, int* t)
        {
            int* next = stackalloc int[16]; for (int i = 0; i < 16; i++) t[Count + i] = 0; int used = 0, one = 0; for (int i = 0; i < n; i++) if (len[i] != 0) { t[Count + len[i]]++; used++; one = i; }
            if (used == 1) { for (int i = 0; i < Quick; i++) t[i] = one << 4; return; } // only one value: takes no bits at all
            for (int i = 0; i < Quick; i++) t[i] = -1; int code = 0, sum = 0; for (int l = 1; l < 16; l++) { code = code + (l > 1 ? t[Count + l - 1] : 0) << 1; t[First + l] = code; t[Start + l] = next[l] = sum; sum += t[Count + l]; if (code + t[Count + l] > 1 << l) throw new FormatException("damaged code"); } if (used == 0) throw new FormatException("damaged code");
            for (int i = 0; i < n; i++) { int l = len[i]; if (l == 0) continue; int k = next[l]++; t[Sorted + k] = i; if (l > 8) continue; int c = t[First + l] + k - t[Start + l], q = 0; for (int j = 0; j < l; j++) q |= (c >> j & 1) << l - 1 - j; for (int e = i << 4 | l; q < Quick; q += 1 << l) t[q] = e; }
        }
        static int Long(int* t, uint v) { int c = 0; for (int l = 1; l < 16; l++) { c = c << 1 | (int)(v >> l - 1 & 1); int k = c - t[First + l]; if (k >= 0 && k < t[Count + l]) return t[Sorted + t[Start + l] + k] << 4 | l; } throw new FormatException("damaged code"); }

        static void ReadCode(ref Bits r, int n, byte[] len, int* t, int* help)
        {
            Array.Clear(len, 0, len.Length); if (r.Get(1) != 0) { int two = r.Get(1); int a = r.Get(r.Get(1) != 0 ? 8 : 1); if (a >= n) throw new FormatException("damaged code"); len[a] = 1; if (two != 0) { a = r.Get(8); if (a >= n) throw new FormatException("damaged code"); len[a] = 1; } }
            else
            {
                int c = r.Get(4) + 4; var cl = new byte[19]; for (int i = 0; i < c; i++) cl[Order[i]] = (byte)r.Get(3); Build(cl, 19, help); int max = n; if (r.Get(1) != 0) { max = r.Get(2 + 2 * r.Get(3)) + 2; if (max > n) throw new FormatException("damaged code"); }
                byte prev = 8; for (int k = 0; k < n && max-- > 0;)
                {
                    r.Fill(); int e = help[(int)r.v & 255]; if (e < 0) throw new FormatException("damaged code"); r.v >>= e & 15; r.n -= e & 15; e >>= 4; if (e < 16) { len[k++] = (byte)e; if (e != 0) prev = (byte)e; continue; }
                    int m = e == 16 ? 3 + r.Get(2) : e == 17 ? 3 + r.Get(3) : 11 + r.Get(7); if (k + m > n) throw new FormatException("damaged code"); byte z = e == 16 ? prev : (byte)0; while (m-- > 0) len[k++] = z;
                }
            }
            Build(len, n, t);
        }

        // ---- the pixels
        static void Image(ref Bits r, uint* o, int w, int h, bool top)
        {
            int cb = r.Get(1) != 0 ? r.Get(4) : 0; if (cb > 11) throw new FormatException("damaged picture"); int bits = 0, groups = 1, mw = 0; uint[] meta = null;
            if (top && r.Get(1) != 0) { bits = r.Get(3) + 2; mw = Sub(w, bits); int mh = Sub(h, bits); meta = new uint[mw * mh]; fixed (uint* m = meta) Image(ref r, m, mw, mh, false); for (int i = 0; i < meta.Length; i++) { meta[i] = meta[i] >> 8 & 0xffff; groups = Math.Max(groups, (int)meta[i] + 1); } if (groups > 20000) throw new FormatException("damaged picture"); }
            int cs = cb > 0 ? 1 << cb : 0, G = Sorted + 280 + cs, C = Sorted + 256, all = G + 3 * C + Sorted + 40; var len = new byte[280 + cs]; var flat = new uint[groups]; var simple = new bool[groups]; uint* cache = stackalloc uint[cs + 1]; for (int i = 0; i < cs; i++) cache[i] = 0;
            int* help = stackalloc int[Sorted + 19]; fixed (int* t0 = new int[groups * all]) fixed (byte* near = Near)
            {
                for (int g = 0; g < groups; g++) { int* t = t0 + g * all; for (int k = 0; k < 5; k++) { ReadCode(ref r, Sizes[k] + (k == 0 ? cs : 0), len, t, help); t += k == 0 ? G : C; } int* a = t0 + g * all + G; if (((a[0] | a[C] | a[2 * C]) & 15) == 0) { simple[g] = true; flat[g] = (uint)(a[0] >> 4 << 16 | a[C] >> 4 | a[2 * C] >> 4 << 24); } }
                uint* d = o, end = o + w * h, known = o; int x = 0, y = 0, mask = meta != null ? (1 << bits) - 1 : -1; int* now = t0; bool one = simple[0]; uint rest = flat[0]; while (d < end)
                {
                    if ((x & mask) == 0 && meta != null) { int g = (int)meta[(y >> bits) * mw + (x >> bits)]; now = t0 + g * all; one = simple[g]; rest = flat[g]; }
                    r.Fill(); int e = now[(int)r.v & 255]; if (e < 0) e = Long(now, (uint)r.v); r.v >>= e & 15; r.n -= e & 15; e >>= 4;
                    if (e < 256)
                    {
                        if (one) *d = rest | (uint)e << 8;
                        else
                        {
                            uint c = (uint)e << 8; int* t = now + G; e = t[(int)r.v & 255]; if (e < 0) e = Long(t, (uint)r.v); r.v >>= e & 15; r.n -= e & 15; c |= (uint)(e >> 4) << 16; t += C; e = t[(int)r.v & 255]; if (e < 0) e = Long(t, (uint)r.v); r.v >>= e & 15; r.n -= e & 15; c |= (uint)(e >> 4);
                            t += C; if (r.n < 15) r.Fill(); e = t[(int)r.v & 255]; if (e < 0) e = Long(t, (uint)r.v); r.v >>= e & 15; r.n -= e & 15; *d = c | (uint)(e >> 4) << 24;
                        }
                    }
                    else if (e < 280)
                    {
                        int n = Value(ref r, e - 256); r.Fill(); int* t = now + G + 3 * C; e = t[(int)r.v & 255]; if (e < 0) e = Long(t, (uint)r.v); r.v >>= e & 15; r.n -= e & 15; int far = Value(ref r, e >> 4); if (far > 120) far -= 120; else { int c = near[far - 1]; far = (c >> 4) * w + 8 - (c & 15); if (far < 1) far = 1; }
                        if (far > d - o || n > end - d) throw new FormatException("damaged picture"); if (far == 1) { uint c = d[-1]; for (uint* q = d + n; d < q;) *d++ = c; } else for (uint* q = d + n; d < q; d++) *d = d[-far];
                        x += n; while (x >= w) { x -= w; y++; } if (meta != null && (x & mask) != 0 && d < end) { int g = (int)meta[(y >> bits) * mw + (x >> bits)]; now = t0 + g * all; one = simple[g]; rest = flat[g]; } if (cs > 0) for (; known < d; known++) cache[0x1e35a7bdu * *known >> 32 - cb] = *known; continue;
                    }
                    else { if (cs > 0) for (; known < d; known++) cache[0x1e35a7bdu * *known >> 32 - cb] = *known; *d = cache[e - 280]; }
                    d++; if (++x == w) { x = 0; y++; }
                }
            }
        }
        static int Value(ref Bits r, int s) { if (s < 4) return s + 1; int k = s - 2 >> 1; return (2 + (s & 1) << k) + r.Get(k) + 1; }

        // ---- undoing the steps
        static uint Sum(uint a, uint b) => (a & 0xff00ff00) + (b & 0xff00ff00) & 0xff00ff00 | (a & 0x00ff00ff) + (b & 0x00ff00ff) & 0x00ff00ff;
        static void Undo(Step s, uint* d, int h)
        {
            int w = s.w, bits = s.bits, mask = (1 << bits) - 1, tw = Sub(w, bits); if (s.kind == 2) { for (uint* e = d + w * h; d < e; d++) { uint c = *d, g = c >> 8 & 255; *d = c & 0xff00ff00 | (c & 0x00ff00ff) + (g << 16 | g) & 0x00ff00ff; } return; }
            fixed (uint* t0 = s.data)
            {
                if (s.kind == 3) { int xs = Sub(w, bits), bpp = 8 >> bits, m = (1 << bpp) - 1; for (int y = h - 1; y >= 0; y--) { uint* o = d + y * w, q = d + y * xs; for (int x = w - 1; x >= 0; x--) o[x] = t0[(int)(q[x >> bits] >> 8 & 255) >> (x & mask) * bpp & m]; } return; } // from the end, because the packed pixels stand at the front of the same list
                for (int y = 0; y < h; y++, d += w)
                {
                    uint* t = t0 + (y >> bits) * tw; if (s.kind == 1) { for (int x = 0; x < w; x++) { uint m = t[x >> bits], c = d[x]; int g = (sbyte)(c >> 8), a = (int)(c >> 16) + ((sbyte)m * g >> 5) & 255, b = (int)c + ((sbyte)(m >> 8) * g >> 5) + ((sbyte)(m >> 16) * (sbyte)a >> 5) & 255; d[x] = c & 0xff00ff00 | (uint)a << 16 | (uint)b; } continue; }
                    if (y == 0) { d[0] = Sum(d[0], 0xff000000); for (int x = 1; x < w; x++) d[x] = Sum(d[x], d[x - 1]); continue; } uint* u = d - w; d[0] = Sum(d[0], u[0]); for (int x = 1; x < w; x++) d[x] = Sum(d[x], Guess((int)(t[x >> bits] >> 8 & 15), d[x - 1], u + x));
                }
            }
        }
        static uint Guess(int kind, uint l, uint* t)
        {
            switch (kind)
            {
                case 1: return l; case 2: return t[0]; case 3: return t[1]; case 4: return t[-1]; case 5: return Avg(Avg(l, t[1]), t[0]); case 6: return Avg(l, t[-1]); case 7: return Avg(l, t[0]); case 8: return Avg(t[-1], t[0]); case 9: return Avg(t[0], t[1]); case 10: return Avg(Avg(l, t[-1]), Avg(t[0], t[1]));
                case 11: { uint a = t[0], c = t[-1]; int d = 0; for (int s = 0; s < 32; s += 8) { int k = (int)(c >> s & 255); d += Math.Abs((int)(l >> s & 255) - k) - Math.Abs((int)(a >> s & 255) - k); } return d <= 0 ? a : l; }
                case 12: { uint a = t[0], c = t[-1], o = 0; for (int s = 0; s < 32; s += 8) { int v = (int)(l >> s & 255) + (int)(a >> s & 255) - (int)(c >> s & 255); o |= (uint)(v < 0 ? 0 : v > 255 ? 255 : v) << s; } return o; }
                case 13: { uint a = Avg(l, t[0]), c = t[-1], o = 0; for (int s = 0; s < 32; s += 8) { int k = (int)(a >> s & 255), v = k + (k - (int)(c >> s & 255)) / 2; o |= (uint)(v < 0 ? 0 : v > 255 ? 255 : v) << s; } return o; }
                default: return 0xff000000;
            }
        }
        static uint Avg(uint a, uint b) => ((a ^ b) & 0xfefefefe) / 2 + (a & b);
    }
}
