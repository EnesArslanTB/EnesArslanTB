// Reads WebP pictures: lossy ones (a key frame of VP8, RFC 6386, with or without an alpha plane) and lossless ones (WebPLossless.cs).
// The result is the same as in a browser, bit for bit, the smooth enlarging of the colour planes included.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Korada
{
    /// <summary>A picture: 4 bytes a pixel (red, green, blue, alpha, not multiplied), top row first.</summary>
    public sealed class Pixels { public byte[] data; public int width, height; }

    /// <summary>A picture in working memory: the value at x, y is at p + y * stride + x, in 4 byte pixels or in single bytes.</summary>
    internal unsafe struct Raw { public byte* p; public void* memory; public int stride, width, height; }

    /// <summary>Large working memory outside of the managed heap. Pieces are used again and again; all of it goes back to the system at the end.</summary>
    internal sealed unsafe class Room : IDisposable
    {
        readonly Dictionary<IntPtr, long> size = new Dictionary<IntPtr, long>(); readonly List<IntPtr> free = new List<IntPtr>(); long total; public long peak; bool closed;
        /// <summary>What is in it is whatever was there before.</summary>
        public byte* Take(long n)
        {
            n = Math.Max(n, 1); lock (size)
            {
                if (closed) throw new ObjectDisposedException("Room"); int best = -1; for (int i = 0; i < free.Count; i++) { long k = size[free[i]]; if (k >= n && k <= n * 3 / 2 + 4096 && (best < 0 || k < size[free[best]])) best = i; }
                if (best >= 0) { var p = free[best]; free.RemoveAt(best); return (byte*)p; }
                for (int i = free.Count - 1; i >= 0 && total + n > peak && peak > 0; i--) { Drop(free[i]); free.RemoveAt(i); } // rather than growing: nobody asks for pieces of that size at the moment
                var q = Marshal.AllocHGlobal((IntPtr)n); size[q] = n; total += n; peak = Math.Max(peak, total); return (byte*)q;
            }
        }
        public void Give(void* p) { if (p != null) lock (size) if (size.ContainsKey((IntPtr)p)) free.Add((IntPtr)p); }
        void Drop(IntPtr p) { total -= size[p]; size.Remove(p); Marshal.FreeHGlobal(p); }
        public void Dispose() { lock (size) { closed = true; foreach (var p in new List<IntPtr>(size.Keys)) Drop(p); free.Clear(); } GC.SuppressFinalize(this); }
        ~Room() { Dispose(); }
    }

    /// <summary>Safe on any thread, any number at a time.</summary>
    public static unsafe class WebP
    {
        public static Pixels Decode(byte[] file)
        {
            using (var m = new Room()) fixed (byte* f = file) { var c = new Opened(f, file.Length, m); var o = new Pixels { data = new byte[c.W * c.H * 4], width = c.W, height = c.H }; fixed (byte* d = o.data) c.ToRgba(d); return o; }
        }
        /// <summary>The whole picture, 4 bytes a pixel, in working memory.</summary>
        internal static Raw Rgba(byte[] file, Room m)
        {
            fixed (byte* f = file) { var c = new Opened(f, file.Length, m); byte* d = m.Take((long)c.W * c.H * 4); c.ToRgba(d); c.Free(); return new Raw { p = d, memory = d, stride = c.W, width = c.W, height = c.H }; }
        }
        /// <summary>Only the green channel. For grey pictures: a quarter of the memory and half the time.</summary>
        internal static Raw Green(byte[] file, Room m)
        {
            fixed (byte* f = file)
            {
                var c = new Opened(f, file.Length, m); if (c.lossy != null && c.lossy.ToGreen()) return new Raw { p = c.lossy.Y, memory = c.lossy.luma, stride = c.lossy.ys, width = c.W, height = c.H };
                byte* d = m.Take((long)c.W * c.H * 4); c.ToRgba(d); c.Free(); for (int i = 0, n = c.W * c.H; i < n; i++) d[i] = d[i * 4 + 1]; return new Raw { p = d, memory = d, stride = c.W, width = c.W, height = c.H };
            }
        }

        /// <summary>An unpacked file, before it is turned into red, green and blue.</summary>
        struct Opened
        {
            public int W, H; public Lossy lossy; Room m; uint* plain; byte* alpha; bool solid;
            public Opened(byte* f, int size, Room m) : this()
            {
                this.m = m; var c = new Parts(f, size); if (c.lossless) { plain = Lossless.Decode(c.vp8, c.size, 0, 0, m, out W, out H, out bool a); solid = !a; return; }
                lossy = new Lossy(m); lossy.Run(c.vp8, c.size); W = lossy.W; H = lossy.H; if (c.alph != null && c.alphSize > 1) alpha = Alpha(c, W, H, m);
            }
            public void ToRgba(byte* o) { if (plain == null) { lossy.ToRgba((uint*)o, alpha); return; } var q = (uint*)o; uint s = solid ? 0xff000000 : 0; for (int i = 0, n = W * H; i < n; i++) { uint v = plain[i]; q[i] = (v & 0xff00ff00) | (v >> 16 & 255) | (v & 255) << 16 | s; } }
            public void Free() { m.Give(plain); m.Give(alpha); if (lossy != null) { m.Give(lossy.luma); m.Give(lossy.chroma); } }
        }

        /// <summary>The parts of the file that matter.</summary>
        struct Parts
        {
            public byte* vp8, alph; public int size, alphSize; public bool lossless;
            public Parts(byte* f, int n) : this()
            {
                uint Four(byte* p) => (uint)(p[0] | p[1] << 8 | p[2] << 16 | p[3] << 24); if (n < 20 || Four(f) != 0x46464952 || Four(f + 8) != 0x50424557) throw new FormatException("not a WebP picture");
                for (int i = 12; i + 8 <= n;) { uint k = Four(f + i), len = Four(f + i + 4); if (len > n - i - 8) throw new FormatException("the picture ends too early"); if (k == 0x20385056 || k == 0x4c385056) { vp8 = f + i + 8; size = (int)len; lossless = k == 0x4c385056; break; } if (k == 0x48504c41) { alph = f + i + 8; alphSize = (int)len; } i += 8 + (int)(len + (len & 1)); }
                if (vp8 == null) throw new FormatException("no picture in the file");
            }
        }

        static byte* Alpha(Parts c, int w, int h, Room m)
        {
            int kind = c.alph[0] & 3, filter = c.alph[0] >> 2 & 3, n = w * h; byte* o = m.Take(n); if (kind == 0) { if (c.alphSize - 1 < n) throw new FormatException("the alpha plane ends too early"); Buffer.MemoryCopy(c.alph + 1, o, n, n); }
            else if (kind == 1) { uint* s = Lossless.Decode(c.alph + 1, c.alphSize - 1, w, h, m, out _, out _, out _); for (int i = 0; i < n; i++) o[i] = (byte)(s[i] >> 8); m.Give(s); } else throw new FormatException("unknown alpha plane");
            if (filter == 0) return o; for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++) // every value is the difference to its neighbours
                {
                    int l = x > 0 ? o[i - 1] : y > 0 ? o[i - w] : 0, t = y > 0 ? o[i - w] : l, p = l; if (y > 0 && x > 0) p = filter == 1 ? l : filter == 2 ? t : Math.Max(0, Math.Min(255, l + t - o[i - w - 1])); o[i] = (byte)(o[i] + p);
                }
            return o;
        }

        /// <summary>A key frame of VP8.</summary>
        sealed class Lossy
        {
            public int W, H, ys; public byte* luma, chroma, Y; readonly Room m; int mw, mh, cs; bool grey = true; // grey: both colour planes are 128 everywhere, nothing has been written to them
            byte* U, V, prob, info; int* lim; int sharp, kind; int* tmp; public Lossy(Room m) { this.m = m; }

            /// <summary>Arithmetic decoder: the next bits stand at the top of v, n + 8 of them are real, r is the range.</summary>
            struct Bits
            {
                public byte* p, e, z; public ulong v; public int n; public uint r;
                public void Open(byte* a, byte* end, byte* norm) { p = a; e = end; z = norm; v = 0; n = -8; r = 255; }
                public void Fill() { if (e - p >= 4) { v |= (ulong)((uint)p[0] << 24 | (uint)p[1] << 16 | (uint)p[2] << 8 | p[3]) << 24 - n; p += 4; n += 32; } else { if (p < e) v |= (ulong)*p << 48 - n; p++; n += 8; } }
                public int Bit(int prob) { if (n < 0) Fill(); uint s = 1 + ((r - 1) * (uint)prob >> 8); ulong q = (ulong)s << 56; int b = 0; if (v >= q) { v -= q; r -= s; b = 1; } else r = s; int k = z[r]; r <<= k; v <<= k; n -= k; return b; }
                public int Get(int bits) { int x = 0; while (bits-- > 0) x = x << 1 | Bit(128); return x; }
                public int Signed(int bits) { if (Bit(128) == 0) return 0; int x = Get(bits); return Bit(128) != 0 ? -x : x; } // nothing there: 0
            }

            public void Run(byte* d, int size)
            {
                if (size < 10) throw new FormatException("the picture ends too early"); int tag = d[0] | d[1] << 8 | d[2] << 16, first = tag >> 5; if ((tag & 1) != 0 || (tag >> 1 & 7) > 3 || d[3] != 0x9d || d[4] != 1 || d[5] != 0x2a) throw new FormatException("not a key frame");
                W = (d[6] | d[7] << 8) & 0x3fff; H = (d[8] | d[9] << 8) & 0x3fff; if (W == 0 || H == 0 || first > size - 10) throw new FormatException("the picture ends too early"); mw = W + 15 >> 4; mh = H + 15 >> 4; ys = mw * 16 + 32; cs = mw * 8 + 16;
                luma = m.Take((long)ys * (mh * 16 + 1)); Y = luma + ys + 16; var work = new byte[2048 * 4]; var ctx = new byte[mw * 13 + 32]; var inf = new byte[mw * mh];
                fixed (byte* w = work, c = ctx, i = inf, norm = Norm) { info = i; prob = w; tmp = (int*)(w + 4 * 561 + 4); lim = tmp + 32; Frame(d + 10, d + 10 + first, d + size, norm, c, (short*)(lim + 32)); }
            }
            void Colour() // memory for the colour planes, 128 everywhere
            {
                grey = false; long n = (long)cs * (mh * 8 + 1); chroma = m.Take(2 * n); U = chroma + cs + 8; V = U + n; ulong* p = (ulong*)chroma, e = p + (2 * n >> 3); while (p < e) *p++ = 0x8080808080808080UL;
                for (int i = -8; i < cs - 8; i++) U[i - cs] = V[i - cs] = 127; for (int y = 0; y < mh * 8; y++) U[y * cs - 1] = V[y * cs - 1] = 129;
            }

            // ---- the frame
            void Frame(byte* d, byte* rest, byte* end, byte* norm, byte* top, short* co)
            {
                Bits m = default; m.Open(d, rest, norm); m.Get(2); // colour space and clamping: nothing depends on them
                int* seg = stackalloc int[12], quant = stackalloc int[24]; bool segs = m.Bit(128) != 0, map = false, absolute = true; int p0 = 255, p1 = 255, p2 = 255; for (int i = 0; i < 12; i++) seg[i] = 0;
                if (segs) { map = m.Bit(128) != 0; if (m.Bit(128) != 0) { absolute = m.Bit(128) != 0; for (int i = 0; i < 4; i++) seg[i] = m.Signed(7); for (int i = 4; i < 8; i++) seg[i] = m.Signed(6); } if (map) { p0 = m.Bit(128) != 0 ? m.Get(8) : 255; p1 = m.Bit(128) != 0 ? m.Get(8) : 255; p2 = m.Bit(128) != 0 ? m.Get(8) : 255; } }
                bool simple = m.Bit(128) != 0; int level = m.Get(6); sharp = m.Get(3); int dRef = 0, dMode = 0; if (m.Bit(128) != 0 && m.Bit(128) != 0) { for (int i = 0; i < 4; i++) { int v = m.Signed(6); if (i == 0) dRef = v; } for (int i = 0; i < 4; i++) { int v = m.Signed(6); if (i == 0) dMode = v; } } kind = level == 0 ? 0 : simple ? 1 : 2;

                int np = 1 << m.Get(2); if (end - rest < 3 * (np - 1)) throw new FormatException("the picture ends too early"); Bits* part = stackalloc Bits[8]; { byte* s = rest, a = rest + 3 * (np - 1); for (int i = 0; i < np; i++, s += 3) { byte* e = end; if (i < np - 1) { int n = s[0] | s[1] << 8 | s[2] << 16; if (n < end - a) e = a + n; } part[i].Open(a, e, norm); a = e; } }
                { int q0 = m.Get(7), y1 = m.Signed(4), d2 = m.Signed(4), a2 = m.Signed(4), dc = m.Signed(4), ac = m.Signed(4); for (int s = 0; s < 4; s++) { int q = segs ? seg[s] + (absolute ? 0 : q0) : q0; int* o = quant + s * 6; int At(int x, int max) => x < 0 ? 0 : x > max ? max : x; o[0] = Dc[At(q + y1, 127)]; o[1] = Ac[At(q, 127)]; o[2] = Dc[At(q + d2, 127)] * 2; o[3] = Math.Max(8, Ac[At(q + a2, 127)] * 101581 >> 16); o[4] = Dc[At(q + dc, 117)]; o[5] = Ac[At(q + ac, 127)]; } }
                m.Bit(128); for (int t = 0, i = 0; t < 4; t++) { byte* o = prob + t * 561; for (int b = 0; b < 8; b++) for (int k = 0; k < 33; k++, i++) { byte v = m.Bit(ProbUpdate[i]) != 0 ? (byte)m.Get(8) : Prob0[i]; for (int j = 0; j < 17; j++) if (Band[j] == b) o[j * 33 + k] = v; } } // spread out: 33 values for each of the 16 places in a block
                bool canSkip = m.Bit(128) != 0; int pSkip = canSkip ? m.Get(8) : 0;
                for (int s = 0; s < 4; s++) for (int small = 0; small < 2; small++) // how strongly the edges are smoothed: limit, limit inside, threshold
                    { int l = segs ? seg[4 + s] + (absolute ? 0 : level) : level; l += dRef + small * dMode; l = l < 0 ? 0 : l > 63 ? 63 : l; int i = l; if (sharp > 0) { i >>= sharp > 4 ? 2 : 1; if (i > 9 - sharp) i = 9 - sharp; } if (i < 1) i = 1; int* o = lim + (s * 2 + small) * 3; o[0] = l > 0 ? 2 * l + i : 0; o[1] = i; o[2] = l >= 40 ? 2 : l >= 15 ? 1 : 0; }

                for (int i = -16; i < ys - 16; i++) Y[i - ys] = 127; for (int y = 0; y < mh * 16; y++) Y[y * ys - 1] = 129; for (int i = 0; i < 400; i++) co[i] = 0; byte* left = stackalloc byte[13]; byte* modes = stackalloc byte[16]; int* ends = stackalloc int[25]; // top: 9 flags (which blocks above had numbers) and 4 modes for every macroblock
                for (int y = 0; y < mh; y++)
                {
                    Bits* tb = part + (y & np - 1); for (int i = 0; i < 13; i++) left[i] = 0;
                    for (int x = 0; x < mw; x++)
                    {
                        byte* t = top + x * 13; int sg = map ? m.Bit(p0) == 0 ? m.Bit(p1) : 2 + m.Bit(p2) : 0; bool skip = canSkip && m.Bit(pSkip) != 0, small = m.Bit(145) == 0; int mode = 0;
                        if (!small) { mode = m.Bit(156) != 0 ? m.Bit(128) != 0 ? 1 : 3 : m.Bit(163) != 0 ? 2 : 0; for (int i = 9; i < 13; i++) t[i] = left[i] = (byte)mode; }
                        else for (int j = 0; j < 4; j++) { int l = left[9 + j]; for (int i = 0; i < 4; i++) { int b = (t[9 + i] * 10 + l) * 9, k = Tree[m.Bit(ModeProb[b])]; while (k > 0) k = Tree[2 * k + m.Bit(ModeProb[b + k])]; l = -k; t[9 + i] = modes[j * 4 + i] = (byte)l; } left[9 + j] = (byte)l; }
                        int uv = m.Bit(142) == 0 ? 0 : m.Bit(114) == 0 ? 2 : m.Bit(183) != 0 ? 1 : 3;
                        bool any = false; if (!skip) any = Numbers(tb, t, left, quant + sg * 6, !small, co, ends); else { for (int i = 0; i < 8; i++) t[i] = left[i] = 0; if (!small) t[8] = left[8] = 0; }
                        Luma(x, y, small, mode, modes, any, co, ends); Chroma(x, y, uv, any, co, ends); info[y * mw + x] = (byte)(sg << 1 | (small ? 1 : 0) | (small || any ? 8 : 0));
                    }
                    if (tb->p - tb->e > 16 || m.p - m.e > 16) throw new FormatException("the picture ends too early"); if (kind != 0 && y > 0) Smooth(y - 1); // one row late: the next one is predicted from pixels that are not smoothed yet
                }
                if (kind != 0) Smooth(mh - 1);
            }

            /// <summary>Reads the numbers of one macroblock. ends: for each block the place behind its last number. Returns whether there is anything to add.</summary>
            bool Numbers(Bits* b, byte* t, byte* l, int* q, bool big, short* co, int* ends)
            {
                byte* p = b->p, e = b->e, z = b->z; ulong v = b->v; int n = b->n; uint r = b->r; bool any = false;
                fixed (byte* zig = Zig, tx = TopAt, lx = LeftAt) for (int k = big ? 24 : 0; ;)
                {
                    byte* set = prob + 561 * (k == 24 ? 1 : k >= 16 ? 2 : big ? 0 : 3); int first = big && k < 16 ? 1 : 0, dc = q[k == 24 ? 2 : k < 16 ? 0 : 4], ac = q[k == 24 ? 3 : k < 16 ? 1 : 5], j = first; short* o = co + k * 16; byte* c = set + j * 33 + (t[tx[k]] + l[lx[k]]) * 11;
                    for (; ; )
                    {
                        // an end?
                        if (n < 0) { b->p = p; b->v = v; b->n = n; b->Fill(); p = b->p; v = b->v; n = b->n; } uint s = 1 + ((r - 1) * c[0] >> 8); ulong w = (ulong)s << 56; int h; if (v < w) { r = s; h = z[r]; r <<= h; v <<= h; n -= h; break; } v -= w; r -= s; h = z[r]; r <<= h; v <<= h; n -= h;
                        // zeros
                        for (; ; ) { if (n < 0) { b->p = p; b->v = v; b->n = n; b->Fill(); p = b->p; v = b->v; n = b->n; } s = 1 + ((r - 1) * c[1] >> 8); w = (ulong)s << 56; if (v >= w) { v -= w; r -= s; h = z[r]; r <<= h; v <<= h; n -= h; break; } r = s; h = z[r]; r <<= h; v <<= h; n -= h; c = set + ++j * 33; if (j == 16) goto done; }
                        // a number
                        int x = 1; if (n < 0) { b->p = p; b->v = v; b->n = n; b->Fill(); p = b->p; v = b->v; n = b->n; } s = 1 + ((r - 1) * c[2] >> 8); w = (ulong)s << 56;
                        if (v < w) { r = s; h = z[r]; r <<= h; v <<= h; n -= h; c = set + j * 33 + 44; }
                        else
                        {
                            v -= w; r -= s; h = z[r]; r <<= h; v <<= h; n -= h; b->p = p; b->v = v; b->n = n; b->r = r;
                            if (b->Bit(c[3]) == 0) x = b->Bit(c[4]) == 0 ? 2 : 3 + b->Bit(c[5]); else if (b->Bit(c[6]) == 0) { if (b->Bit(c[7]) == 0) x = 5 + b->Bit(159); else { x = 7 + 2 * b->Bit(165); x += b->Bit(145); } }
                            else { int g = b->Bit(c[8]); g = 2 * g + b->Bit(c[9 + g]); x = 0; for (int i = CatAt[g]; Cat[i] != 0; i++) x += x + b->Bit(Cat[i]); x += 3 + (8 << g); } p = b->p; v = b->v; n = b->n; r = b->r; c = set + j * 33 + 55;
                        }
                        // its sign
                        if (n < 0) { b->p = p; b->v = v; b->n = n; b->Fill(); p = b->p; v = b->v; n = b->n; } s = r + 1 >> 1; w = (ulong)s << 56; if (v >= w) { v -= w; r -= s; x = -x; } else r = s; h = z[r]; r <<= h; v <<= h; n -= h;
                        o[zig[j]] = (short)(x * (j > 0 ? ac : dc)); if (++j == 16) break;
                    }
                    done: t[tx[k]] = l[lx[k]] = (byte)(j > first ? 1 : 0); ends[k] = j; if (k == 24) { if (j > 1) Spread(o, co); else { short a = (short)(o[0] + 3 >> 3); for (int i = 0; i < 16; i++) co[i * 16] = a; } for (int i = 0; i < 16; i++) o[i] = 0; k = 0; continue; }
                    if (j > 1 || o[0] != 0) any = true; if (++k == 24) break;
                }
                b->p = p; b->v = v; b->n = n; b->r = r; return any;
            }

            /// <summary>The first numbers of the 16 blocks come from a block of their own.</summary>
            void Spread(short* c, short* o)
            {
                int* t = tmp; for (int i = 0; i < 4; i++) { int a = c[i] + c[12 + i], b = c[4 + i] + c[8 + i], d = c[4 + i] - c[8 + i], e = c[i] - c[12 + i]; t[i] = a + b; t[8 + i] = a - b; t[4 + i] = e + d; t[12 + i] = e - d; }
                for (int i = 0; i < 4; i++, t += 4, o += 64) { int s = t[0] + 3, a = s + t[3], b = t[1] + t[2], d = t[1] - t[2], e = s - t[3]; o[0] = (short)(a + b >> 3); o[16] = (short)(e + d >> 3); o[32] = (short)(a - b >> 3); o[48] = (short)(e - d >> 3); }
            }

            // ---- from numbers to pixels
            /// <summary>Adds what a block's numbers stand for to the prediction and clears them.</summary>
            void Add(short* c, int end, byte* d, int s)
            {
                if (end <= 1)
                {
                    int v = c[0] + 4 >> 3; c[0] = 0; if (v == 0) return; for (int y = 0; y < 4; y++, d += s) { int a = d[0] + v, b = d[1] + v, e = d[2] + v, f = d[3] + v; if ((uint)(a | b | e | f) > 255) { a = a < 0 ? 0 : a > 255 ? 255 : a; b = b < 0 ? 0 : b > 255 ? 255 : b; e = e < 0 ? 0 : e > 255 ? 255 : e; f = f < 0 ? 0 : f > 255 ? 255 : f; } *(uint*)d = (uint)(a | b << 8 | e << 16 | f << 24); }
                    return;
                }
                int* t = tmp; if (end <= 3) { int a = c[0] + 4, k = c[4], g = k + (k * 20091 >> 16); k = k * 35468 >> 16; int f = c[1]; int e = f * 35468 >> 16; f += f * 20091 >> 16; c[0] = c[1] = c[4] = 0; t[0] = a + g; t[1] = a + k; t[2] = a - k; t[3] = a - g; for (int y = 0; y < 4; y++, d += s) Row(d, t[y] + f, t[y] + e, t[y] - e, t[y] - f); return; }
                for (int i = 0; i < 4; i++, c++, t += 4) { int x = c[0], y = c[8], a = x + y, b = x - y; x = c[4]; y = c[12]; int e = (x * 35468 >> 16) - y - (y * 20091 >> 16), f = x + (x * 20091 >> 16) + (y * 35468 >> 16); t[0] = a + f; t[1] = b + e; t[2] = b - e; t[3] = a - f; c[0] = c[4] = c[8] = c[12] = 0; }
                t = tmp; for (int i = 0; i < 4; i++, t++, d += s) { int x = t[0] + 4, y = t[8], a = x + y, b = x - y; x = t[4]; y = t[12]; int e = (x * 35468 >> 16) - y - (y * 20091 >> 16), f = x + (x * 20091 >> 16) + (y * 35468 >> 16); Row(d, a + f, b + e, b - e, a - f); }
            }
            static void Row(byte* d, int a, int b, int e, int f)
            {
                a = d[0] + (a >> 3); b = d[1] + (b >> 3); e = d[2] + (e >> 3); f = d[3] + (f >> 3); if ((uint)(a | b | e | f) > 255) { a = a < 0 ? 0 : a > 255 ? 255 : a; b = b < 0 ? 0 : b > 255 ? 255 : b; e = e < 0 ? 0 : e > 255 ? 255 : e; f = f < 0 ? 0 : f > 255 ? 255 : f; } *(uint*)d = (uint)(a | b << 8 | e << 16 | f << 24);
            }

            void Luma(int mx, int my, bool small, int mode, byte* modes, bool any, short* co, int* ends)
            {
                int s = ys; byte* d = Y + my * 16 * s + mx * 16; if (!small) { Block(d, s, 16, mode, mx, my); if (any) for (int k = 0; k < 16; k++, co += 16) if (ends[k] > 1 || co[0] != 0) Add(co, ends[k], d + (k >> 2) * 4 * s + (k & 3) * 4, s); return; }
                byte* tr = d - s + 16; if (my > 0 && mx == mw - 1) *(uint*)tr = 0x01010101u * tr[-1]; uint far = *(uint*)tr; *(uint*)(tr + 4 * s) = far; *(uint*)(tr + 8 * s) = far; *(uint*)(tr + 12 * s) = far; // what stands to the right above is the same for all four rows; the next macroblock writes over it
                for (int k = 0; k < 16; k++, co += 16) { byte* o = d + (k >> 2) * 4 * s + (k & 3) * 4; Block4(o, s, modes[k]); if (any && (ends[k] > 1 || co[0] != 0)) Add(co, ends[k], o, s); }
            }
            void Chroma(int mx, int my, int mode, bool any, short* co, int* ends)
            {
                bool num = false; if (any) for (int k = 16; k < 24; k++) if (ends[k] > 1 || co[k * 16] != 0) num = true;
                if (grey) { if (!num && (mode == 0 || (mode == 2 && my > 0) || (mode == 3 && mx > 0) || (mode == 1 && mx + my > 0))) return; Colour(); }
                int at = my * 8 * cs + mx * 8; Block(U + at, cs, 8, mode, mx, my); Block(V + at, cs, 8, mode, mx, my); if (num) for (int k = 16; k < 24; k++) if (ends[k] > 1 || co[k * 16] != 0) Add(co + k * 16, ends[k], (k < 20 ? U : V) + at + (k >> 1 & 1) * 4 * cs + (k & 1) * 4, cs);
            }

            /// <summary>Guesses a whole block of 16 or 8 pixels from the row above and the column to the left.</summary>
            static void Block(byte* d, int s, int n, int mode, int mx, int my)
            {
                byte* t = d - s; if (mode == 1) { for (int y = 0; y < n; y++, d += s) { int k = d[-1] - t[-1]; for (int x = 0; x < n; x++) { int v = t[x] + k; if ((uint)v > 255) v = v < 0 ? 0 : 255; d[x] = (byte)v; } } return; }
                if (mode == 3) { for (int y = 0; y < n; y++, d += s) { ulong v = 0x0101010101010101UL * d[-1]; *(ulong*)d = v; if (n == 16) *(ulong*)(d + 8) = v; } return; }
                ulong a, b; if (mode == 2) { a = *(ulong*)t; b = n == 16 ? *(ulong*)(t + 8) : 0; }
                else { int v = 0, h = n == 16 ? 4 : 3; if (my > 0) for (int x = 0; x < n; x++) v += t[x]; if (mx > 0) for (int y = 0; y < n; y++) v += d[y * s - 1]; v = mx > 0 && my > 0 ? v + n >> h + 1 : mx > 0 || my > 0 ? v + n / 2 >> h : 128; a = b = 0x0101010101010101UL * (uint)v; }
                for (int y = 0; y < n; y++, d += s) { *(ulong*)d = a; if (n == 16) *(ulong*)(d + 8) = b; }
            }
            static uint A2(int a, int b) => (uint)(a + b + 1 >> 1);
            static uint A3(int a, int b, int c) => (uint)(a + 2 * b + c + 2 >> 2);
            static void Block4(byte* d, int s, int mode)
            {
                byte* t = d - s; int X = t[-1], A = t[0], B = t[1], C = t[2], D = t[3], I = d[-1], J = d[s - 1], K = d[2 * s - 1], L = d[3 * s - 1]; uint a, b, c, e; ulong v;
                switch (mode)
                {
                    case 0: a = b = c = e = 0x01010101u * (uint)(A + B + C + D + I + J + K + L + 4 >> 3); break;
                    case 1: for (int y = 0; y < 4; y++, d += s) { int k = d[-1] - X, p = A + k, q = B + k, r = C + k, u = D + k; if ((uint)(p | q | r | u) > 255) { p = p < 0 ? 0 : p > 255 ? 255 : p; q = q < 0 ? 0 : q > 255 ? 255 : q; r = r < 0 ? 0 : r > 255 ? 255 : r; u = u < 0 ? 0 : u > 255 ? 255 : u; } *(uint*)d = (uint)(p | q << 8 | r << 16 | u << 24); } return;
                    case 2: a = b = c = e = A3(X, A, B) | A3(A, B, C) << 8 | A3(B, C, D) << 16 | A3(C, D, t[4]) << 24; break;
                    case 3: a = 0x01010101u * A3(X, I, J); b = 0x01010101u * A3(I, J, K); c = 0x01010101u * A3(J, K, L); e = 0x01010101u * A3(K, L, L); break;
                    case 4: v = A3(J, K, L) | A3(I, J, K) << 8 | A3(X, I, J) << 16 | A3(A, X, I) << 24 | (ulong)(A3(B, A, X) | A3(C, B, A) << 8 | A3(D, C, B) << 16) << 32; e = (uint)v; c = (uint)(v >> 8); b = (uint)(v >> 16); a = (uint)(v >> 24); break;
                    case 5: a = A2(X, A) | A2(A, B) << 8 | A2(B, C) << 16 | A2(C, D) << 24; b = A3(I, X, A) | A3(X, A, B) << 8 | A3(A, B, C) << 16 | A3(B, C, D) << 24; c = a << 8 | A3(J, I, X); e = b << 8 | A3(K, J, I); break;
                    case 6: { int E = t[4], F = t[5], G = t[6], M = t[7]; v = A3(A, B, C) | A3(B, C, D) << 8 | A3(C, D, E) << 16 | A3(D, E, F) << 24 | (ulong)(A3(E, F, G) | A3(F, G, M) << 8 | A3(G, M, M) << 16) << 32; a = (uint)v; b = (uint)(v >> 8); c = (uint)(v >> 16); e = (uint)(v >> 24); break; }
                    case 7: { int E = t[4], F = t[5], G = t[6], M = t[7]; a = A2(A, B) | A2(B, C) << 8 | A2(C, D) << 16 | A2(D, E) << 24; b = A3(A, B, C) | A3(B, C, D) << 8 | A3(C, D, E) << 16 | A3(D, E, F) << 24; c = a >> 8 | A3(E, F, G) << 24; e = b >> 8 | A3(F, G, M) << 24; break; }
                    case 8: e = A2(L, K) | A3(L, K, J) << 8 | A2(K, J) << 16 | A3(K, J, I) << 24; b = A2(J, I) | A3(J, I, X) << 8 | A2(I, X) << 16 | A3(I, X, A) << 24; c = e >> 16 | b << 16; a = b >> 16 | A3(X, A, B) << 16 | A3(A, B, C) << 24; break;
                    default: a = A2(I, J) | A3(I, J, K) << 8 | A2(J, K) << 16 | A3(J, K, L) << 24; c = A2(K, L) | A3(K, L, L) << 8 | (uint)L << 16 | (uint)L << 24; b = a >> 16 | c << 16; e = 0x01010101u * (uint)L; break;
                }
                *(uint*)d = a; *(uint*)(d + s) = b; *(uint*)(d + 2 * s) = c; *(uint*)(d + 3 * s) = e;
            }

            // ---- smoothing across the edges of blocks
            void Smooth(int my)
            {
                for (int mx = 0; mx < mw; mx++)
                {
                    int f = info[my * mw + mx]; int* l = lim + (f & 7) * 3; int e = l[0], i = l[1], h = l[2], s = ys; bool inside = (f & 8) != 0; if (e == 0) continue; byte* d = Y + my * 16 * s + mx * 16;
                    if (kind == 1)
                    {
                        if (mx > 0) Simple(d, 1, s, e + 4); if (inside) for (int k = 4; k < 16; k += 4) Simple(d + k, 1, s, e);
                        if (my > 0) Simple(d, s, 1, e + 4); if (inside) for (int k = 4; k < 16; k += 4) Simple(d + k * s, s, 1, e); continue;
                    }
                    int at = my * 8 * cs + mx * 8; bool col = !grey; byte* u = U + at, v = V + at;
                    if (mx > 0) { Edge(d, 1, s, 16, e + 4, i, h); if (col) { Edge(u, 1, cs, 8, e + 4, i, h); Edge(v, 1, cs, 8, e + 4, i, h); } }
                    if (inside) { for (int k = 4; k < 16; k += 4) Inner(d + k, 1, s, 16, e, i, h); if (col) { Inner(u + 4, 1, cs, 8, e, i, h); Inner(v + 4, 1, cs, 8, e, i, h); } }
                    if (my > 0) { Edge(d, s, 1, 16, e + 4, i, h); if (col) { Edge(u, cs, 1, 8, e + 4, i, h); Edge(v, cs, 1, 8, e + 4, i, h); } }
                    if (inside) { for (int k = 4; k < 16; k += 4) Inner(d + k * s, s, 1, 16, e, i, h); if (col) { Inner(u + 4 * cs, cs, 1, 8, e, i, h); Inner(v + 4 * cs, cs, 1, 8, e, i, h); } }
                }
            }
            static int Abs(int x) => x < 0 ? -x : x;
            static int S8(int x) => x < -128 ? -128 : x > 127 ? 127 : x;
            static int S5(int x) => x < -16 ? -16 : x > 15 ? 15 : x;
            static byte U8(int x) => (uint)x > 255 ? x < 0 ? (byte)0 : (byte)255 : (byte)x;

            static void Simple(byte* p, long s, long d, int e)
            {
                e = 2 * e + 1; for (int n = 16; n > 0; n--, p += d) { int p1 = p[-2 * s], p0 = p[-s], q0 = p[0], q1 = p[s]; if (4 * Abs(p0 - q0) + Abs(p1 - q1) > e) continue; int a = 3 * (q0 - p0) + S8(p1 - q1); p[-s] = U8(p0 + S5(a + 3 >> 3)); p[0] = U8(q0 - S5(a + 4 >> 3)); }
            }
            /// <summary>Between two macroblocks: three pixels on each side change. s: step across the edge, d: along it.</summary>
            static void Edge(byte* p, long s, long d, int n, int e, int i, int h)
            {
                e = 2 * e + 1; uint i2 = (uint)(2 * i), h2 = (uint)(2 * h); long s2 = 2 * s, s3 = 3 * s; for (; n > 0; n--, p += d)
                {
                    int p0 = p[-s], q0 = p[0], p1 = p[-s2], q1 = p[s], a = q0 - p0, b = p1 - q1; if ((a | b) == 0) continue; if (4 * Abs(a) + Abs(b) > e) continue; int p2 = p[-s3], q2 = p[s2]; // nothing to do where it is flat
                    if ((uint)(p1 - p0 + i) > i2 || (uint)(q1 - q0 + i) > i2 || (uint)(p2 - p1 + i) > i2 || (uint)(q2 - q1 + i) > i2 || (uint)(p[-s2 - s2] - p2 + i) > i2 || (uint)(p[s3] - q2 + i) > i2) continue;
                    a = 3 * a + S8(b); if ((uint)(p1 - p0 + h) > h2 || (uint)(q1 - q0 + h) > h2) { p[-s] = U8(p0 + S5(a + 3 >> 3)); p[0] = U8(q0 - S5(a + 4 >> 3)); continue; }
                    a = S8(a); int k = 27 * a + 63 >> 7; p0 += k; q0 -= k; k = 18 * a + 63 >> 7; p1 += k; q1 -= k; k = 9 * a + 63 >> 7; p2 += k; q2 -= k; if ((uint)(p0 | q0 | p1 | q1 | p2 | q2) > 255) { p0 = U8(p0); q0 = U8(q0); p1 = U8(p1); q1 = U8(q1); p2 = U8(p2); q2 = U8(q2); }
                    p[-s] = (byte)p0; p[0] = (byte)q0; p[-s2] = (byte)p1; p[s] = (byte)q1; p[-s3] = (byte)p2; p[s2] = (byte)q2;
                }
            }
            /// <summary>Between two blocks of one macroblock: two pixels on each side.</summary>
            static void Inner(byte* p, long s, long d, int n, int e, int i, int h)
            {
                e = 2 * e + 1; uint i2 = (uint)(2 * i), h2 = (uint)(2 * h); long s2 = 2 * s, s3 = 3 * s; for (; n > 0; n--, p += d)
                {
                    int p0 = p[-s], q0 = p[0], p1 = p[-s2], q1 = p[s], a = q0 - p0, b = p1 - q1; if ((a | b) == 0) continue; if (4 * Abs(a) + Abs(b) > e) continue; int p2 = p[-s3], q2 = p[s2];
                    if ((uint)(p1 - p0 + i) > i2 || (uint)(q1 - q0 + i) > i2 || (uint)(p2 - p1 + i) > i2 || (uint)(q2 - q1 + i) > i2 || (uint)(p[-s2 - s2] - p2 + i) > i2 || (uint)(p[s3] - q2 + i) > i2) continue;
                    a *= 3; if ((uint)(p1 - p0 + h) > h2 || (uint)(q1 - q0 + h) > h2) { a += S8(b); p[-s] = U8(p0 + S5(a + 3 >> 3)); p[0] = U8(q0 - S5(a + 4 >> 3)); continue; }
                    int k = a + 4 >> 3, m = a + 3 >> 3; if ((uint)(k + 16) > 31 || (uint)(m + 16) > 31) { k = S5(k); m = S5(m); } p0 += m; q0 -= k; k = k + 1 >> 1; p1 += k; q1 -= k; if ((uint)(p0 | q0 | p1 | q1) > 255) { p0 = U8(p0); q0 = U8(q0); p1 = U8(p1); q1 = U8(q1); }
                    p[-s] = (byte)p0; p[0] = (byte)q0; p[-s2] = (byte)p1; p[s] = (byte)q1;
                }
            }

            // ---- to red, green and blue
            public void ToRgba(uint* data, byte* alpha)
            {
                int cw = W + 1 >> 1, ch = H + 1 >> 1; if (grey) Colour();
                fixed (byte* clip = Clip) fixed (uint* line = new uint[cw + 2]) fixed (int* tab = Table)
                    for (int y = 0; y < H; y++)
                    {
                        int near = y >> 1, far = (y & 1) != 0 ? Math.Min(near + 1, ch - 1) : Math.Max(near - 1, 0); byte* u = U + near * cs, v = V + near * cs, u2 = U + far * cs, v2 = V + far * cs, l = Y + y * ys, al = alpha == null ? null : alpha + y * W; uint* o = data + y * W, a = line + 1;
                        for (int x = 0; x < cw; x++) a[x] = (uint)(3 * u[x] + u2[x] | (3 * v[x] + v2[x]) << 16); a[-1] = a[0]; a[cw] = a[cw - 1]; // both at once, u in the lower half
                        for (int k = 0, x = -1; k <= cw; k++, x += 2) // the pixels between one colour value and the next one
                        {
                            uint c0 = a[k - 1], c1 = a[k], c = 3 * c0 + c1 + 0x80008; c1 = 3 * c1 + c0 + 0x80008; if (x >= 0 && x < W) { int q = tab[l[x]]; int* cv = tab + (c >> 20 & 255), cu = tab + (c >> 4 & 255); o[x] = clip[288 + (q + cv[256] >> 6)] | (uint)clip[288 + (q + cu[512] + cv[768] >> 6)] << 8 | (uint)clip[288 + (q + cu[1024] >> 6)] << 16 | 0xff000000; }
                            if (x + 1 < W) { int q = tab[l[x + 1]]; int* cv = tab + (c1 >> 20 & 255), cu = tab + (c1 >> 4 & 255); o[x + 1] = clip[288 + (q + cv[256] >> 6)] | (uint)clip[288 + (q + cu[512] + cv[768] >> 6)] << 8 | (uint)clip[288 + (q + cu[1024] >> 6)] << 16 | 0xff000000; }
                        }
                        if (al != null) for (int x = 0; x < W; x++) o[x] = o[x] & 0xffffff | (uint)al[x] << 24;
                    }
            }
            /// <summary>Turns the brightness into the green channel in place. Only for grey pictures, false: this is none.</summary>
            public bool ToGreen()
            {
                if (!grey) return false; byte* q = stackalloc byte[256]; for (int i = 0; i < 256; i++) q[i] = Clip[288 + (Table[i] + Table[512 + 128] + Table[768 + 128] >> 6)]; for (int y = 0; y < H; y++) { byte* l = Y + y * ys; for (int x = 0; x < W; x++) l[x] = q[l[x]]; } return true;
            }
            static readonly byte[] Clip = MakeClip(); static byte[] MakeClip() { var o = new byte[832]; for (int i = 0; i < o.Length; i++) o[i] = (byte)Math.Max(0, Math.Min(255, i - 288)); return o; }
            static readonly int[] Table = MakeTable(); static int[] MakeTable() { var o = new int[1280]; for (int i = 0; i < 256; i++) { o[i] = i * 19077 >> 8; o[256 + i] = (i * 26149 >> 8) - 14234; o[512 + i] = -(i * 6419 >> 8); o[768 + i] = 8708 - (i * 13320 >> 8); o[1024 + i] = (i * 33050 >> 8) - 17685; } return o; }

            // ---- fixed numbers of the format
            static readonly byte[] Norm = MakeNorm(); static byte[] MakeNorm() { var o = new byte[256]; for (int i = 1; i < 256; i++) while (i << o[i] < 128) o[i]++; return o; }
            static readonly byte[] Zig = { 0, 1, 4, 8, 5, 2, 3, 6, 9, 12, 13, 10, 7, 11, 14, 15 }, Band = { 0, 1, 2, 3, 6, 4, 5, 6, 6, 6, 6, 6, 6, 6, 6, 7, 0 }, Cat = { 173, 148, 140, 0, 176, 155, 140, 135, 0, 180, 157, 141, 134, 130, 0, 254, 254, 243, 230, 196, 177, 153, 140, 133, 130, 129, 0 }, CatAt = { 0, 4, 9, 15 };
            static readonly byte[] TopAt = { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 4, 5, 6, 7, 6, 7, 8 }, LeftAt = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8 };
            static readonly sbyte[] Tree = { 0, 1, -1, 2, -2, 3, 4, 6, -3, 5, -4, -5, -6, 7, -7, 8, -8, -9 };
            static readonly byte[] Dc = // steps of the first number of a block
            {
                4, 5, 6, 7, 8, 9, 10, 10, 11, 12, 13, 14, 15, 16, 17, 17, 18, 19, 20, 20, 21, 21, 22, 22, 23, 23, 24, 25, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58,
                59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 91, 93, 95, 96, 98, 100, 101, 102, 104, 106, 108, 110, 112, 114, 116, 118, 122, 124, 126, 128, 130, 132, 134, 136, 138, 140, 143, 145, 148, 151, 154, 157
            };
            static readonly short[] Ac = // steps of the others
            {
                4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 60, 62, 64, 66, 68, 70, 72, 74, 76,
                78, 80, 82, 84, 86, 88, 90, 92, 94, 96, 98, 100, 102, 104, 106, 108, 110, 112, 114, 116, 119, 122, 125, 128, 131, 134, 137, 140, 143, 146, 149, 152, 155, 158, 161, 164, 167, 170, 173, 177, 181, 185, 189, 193, 197, 201, 205, 209, 213, 217, 221, 225, 229, 234, 239, 245, 249, 254, 259, 264, 269, 274, 279, 284
            };
            static readonly byte[] ModeProb = // 9 for each mode above (rows) and mode to the left
            {
                231, 120, 48, 89, 115, 113, 120, 152, 112, 152, 179, 64, 126, 170, 118, 46, 70, 95, 175, 69, 143, 80, 85, 82, 72, 155, 103, 56, 58, 10, 171, 218, 189, 17, 13, 152, 114, 26, 17, 163, 44, 195, 21, 10, 173, 121, 24, 80, 195, 26, 62, 44, 64, 85, 144, 71, 10, 38, 171, 213, 144, 34, 26, 170, 46, 55, 19, 136, 160, 33, 206, 71, 63, 20, 8, 114, 114, 208, 12, 9, 226, 81, 40, 11, 96, 182, 84, 29, 16, 36,
                134, 183, 89, 137, 98, 101, 106, 165, 148, 72, 187, 100, 130, 157, 111, 32, 75, 80, 66, 102, 167, 99, 74, 62, 40, 234, 128, 41, 53, 9, 178, 241, 141, 26, 8, 107, 74, 43, 26, 146, 73, 166, 49, 23, 157, 65, 38, 105, 160, 51, 52, 31, 115, 128, 104, 79, 12, 27, 217, 255, 87, 17, 7, 87, 68, 71, 44, 114, 51, 15, 186, 23, 47, 41, 14, 110, 182, 183, 21, 17, 194, 66, 45, 25, 102, 197, 189, 23, 18, 22,
                88, 88, 147, 150, 42, 46, 45, 196, 205, 43, 97, 183, 117, 85, 38, 35, 179, 61, 39, 53, 200, 87, 26, 21, 43, 232, 171, 56, 34, 51, 104, 114, 102, 29, 93, 77, 39, 28, 85, 171, 58, 165, 90, 98, 64, 34, 22, 116, 206, 23, 34, 43, 166, 73, 107, 54, 32, 26, 51, 1, 81, 43, 31, 68, 25, 106, 22, 64, 171, 36, 225, 114, 34, 19, 21, 102, 132, 188, 16, 76, 124, 62, 18, 78, 95, 85, 57, 50, 48, 51,
                193, 101, 35, 159, 215, 111, 89, 46, 111, 60, 148, 31, 172, 219, 228, 21, 18, 111, 112, 113, 77, 85, 179, 255, 38, 120, 114, 40, 42, 1, 196, 245, 209, 10, 25, 109, 88, 43, 29, 140, 166, 213, 37, 43, 154, 61, 63, 30, 155, 67, 45, 68, 1, 209, 100, 80, 8, 43, 154, 1, 51, 26, 71, 142, 78, 78, 16, 255, 128, 34, 197, 171, 41, 40, 5, 102, 211, 183, 4, 1, 221, 51, 50, 17, 168, 209, 192, 23, 25, 82,
                138, 31, 36, 171, 27, 166, 38, 44, 229, 67, 87, 58, 169, 82, 115, 26, 59, 179, 63, 59, 90, 180, 59, 166, 93, 73, 154, 40, 40, 21, 116, 143, 209, 34, 39, 175, 47, 15, 16, 183, 34, 223, 49, 45, 183, 46, 17, 33, 183, 6, 98, 15, 32, 183, 57, 46, 22, 24, 128, 1, 54, 17, 37, 65, 32, 73, 115, 28, 128, 23, 128, 205, 40, 3, 9, 115, 51, 192, 18, 6, 223, 87, 37, 9, 115, 59, 77, 64, 21, 47,
                104, 55, 44, 218, 9, 54, 53, 130, 226, 64, 90, 70, 205, 40, 41, 23, 26, 57, 54, 57, 112, 184, 5, 41, 38, 166, 213, 30, 34, 26, 133, 152, 116, 10, 32, 134, 39, 19, 53, 221, 26, 114, 32, 73, 255, 31, 9, 65, 234, 2, 15, 1, 118, 73, 75, 32, 12, 51, 192, 255, 160, 43, 51, 88, 31, 35, 67, 102, 85, 55, 186, 85, 56, 21, 23, 111, 59, 205, 45, 37, 192, 55, 38, 70, 124, 73, 102, 1, 34, 98,
                125, 98, 42, 88, 104, 85, 117, 175, 82, 95, 84, 53, 89, 128, 100, 113, 101, 45, 75, 79, 123, 47, 51, 128, 81, 171, 1, 57, 17, 5, 71, 102, 57, 53, 41, 49, 38, 33, 13, 121, 57, 73, 26, 1, 85, 41, 10, 67, 138, 77, 110, 90, 47, 114, 115, 21, 2, 10, 102, 255, 166, 23, 6, 101, 29, 16, 10, 85, 128, 101, 196, 26, 57, 18, 10, 102, 102, 213, 34, 20, 43, 117, 20, 15, 36, 163, 128, 68, 1, 26,
                102, 61, 71, 37, 34, 53, 31, 243, 192, 69, 60, 71, 38, 73, 119, 28, 222, 37, 68, 45, 128, 34, 1, 47, 11, 245, 171, 62, 17, 19, 70, 146, 85, 55, 62, 70, 37, 43, 37, 154, 100, 163, 85, 160, 1, 63, 9, 92, 136, 28, 64, 32, 201, 85, 75, 15, 9, 9, 64, 255, 184, 119, 16, 86, 6, 28, 5, 64, 255, 25, 248, 1, 56, 8, 17, 132, 137, 255, 55, 116, 128, 58, 15, 20, 82, 135, 57, 26, 121, 40,
                164, 50, 31, 137, 154, 133, 25, 35, 218, 51, 103, 44, 131, 131, 123, 31, 6, 158, 86, 40, 64, 135, 148, 224, 45, 183, 128, 22, 26, 17, 131, 240, 154, 14, 1, 209, 45, 16, 21, 91, 64, 222, 7, 1, 197, 56, 21, 39, 155, 60, 138, 23, 102, 213, 83, 12, 13, 54, 192, 255, 68, 47, 28, 85, 26, 85, 85, 128, 128, 32, 146, 171, 18, 11, 7, 63, 144, 171, 4, 4, 246, 35, 27, 10, 146, 174, 171, 12, 26, 128,
                190, 80, 35, 99, 180, 80, 126, 54, 45, 85, 126, 47, 87, 176, 51, 41, 20, 32, 101, 75, 128, 139, 118, 146, 116, 128, 85, 56, 41, 15, 176, 236, 85, 37, 9, 62, 71, 30, 17, 119, 118, 255, 17, 18, 138, 101, 38, 60, 138, 55, 70, 43, 26, 142, 146, 36, 19, 30, 171, 255, 97, 27, 20, 138, 45, 61, 62, 219, 1, 81, 188, 64, 32, 41, 20, 117, 151, 142, 20, 21, 163, 112, 19, 12, 61, 195, 128, 48, 4, 24
            };
            static readonly byte[] Prob0 = // 11 for each kind of block, band and number of neighbours
            {
                128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 253, 136, 254, 255, 228, 219, 128, 128, 128, 128, 128, 189, 129, 242, 255, 227, 213, 255, 219, 128, 128, 128, 106, 126, 227, 252, 214, 209, 255, 255, 128, 128, 128,
                1, 98, 248, 255, 236, 226, 255, 255, 128, 128, 128, 181, 133, 238, 254, 221, 234, 255, 154, 128, 128, 128, 78, 134, 202, 247, 198, 180, 255, 219, 128, 128, 128, 1, 185, 249, 255, 243, 255, 128, 128, 128, 128, 128, 184, 150, 247, 255, 236, 224, 128, 128, 128, 128, 128, 77, 110, 216, 255, 236, 230, 128, 128, 128, 128, 128,
                1, 101, 251, 255, 241, 255, 128, 128, 128, 128, 128, 170, 139, 241, 252, 236, 209, 255, 255, 128, 128, 128, 37, 116, 196, 243, 228, 255, 255, 255, 128, 128, 128, 1, 204, 254, 255, 245, 255, 128, 128, 128, 128, 128, 207, 160, 250, 255, 238, 128, 128, 128, 128, 128, 128, 102, 103, 231, 255, 211, 171, 128, 128, 128, 128, 128,
                1, 152, 252, 255, 240, 255, 128, 128, 128, 128, 128, 177, 135, 243, 255, 234, 225, 128, 128, 128, 128, 128, 80, 129, 211, 255, 194, 224, 128, 128, 128, 128, 128, 1, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 246, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 255, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
                198, 35, 237, 223, 193, 187, 162, 160, 145, 155, 62, 131, 45, 198, 221, 172, 176, 220, 157, 252, 221, 1, 68, 47, 146, 208, 149, 167, 221, 162, 255, 223, 128, 1, 149, 241, 255, 221, 224, 255, 255, 128, 128, 128, 184, 141, 234, 253, 222, 220, 255, 199, 128, 128, 128, 81, 99, 181, 242, 176, 190, 249, 202, 255, 255, 128,
                1, 129, 232, 253, 214, 197, 242, 196, 255, 255, 128, 99, 121, 210, 250, 201, 198, 255, 202, 128, 128, 128, 23, 91, 163, 242, 170, 187, 247, 210, 255, 255, 128, 1, 200, 246, 255, 234, 255, 128, 128, 128, 128, 128, 109, 178, 241, 255, 231, 245, 255, 255, 128, 128, 128, 44, 130, 201, 253, 205, 192, 255, 255, 128, 128, 128,
                1, 132, 239, 251, 219, 209, 255, 165, 128, 128, 128, 94, 136, 225, 251, 218, 190, 255, 255, 128, 128, 128, 22, 100, 174, 245, 186, 161, 255, 199, 128, 128, 128, 1, 182, 249, 255, 232, 235, 128, 128, 128, 128, 128, 124, 143, 241, 255, 227, 234, 128, 128, 128, 128, 128, 35, 77, 181, 251, 193, 211, 255, 205, 128, 128, 128,
                1, 157, 247, 255, 236, 231, 255, 255, 128, 128, 128, 121, 141, 235, 255, 225, 227, 255, 255, 128, 128, 128, 45, 99, 188, 251, 195, 217, 255, 224, 128, 128, 128, 1, 1, 251, 255, 213, 255, 128, 128, 128, 128, 128, 203, 1, 248, 255, 255, 128, 128, 128, 128, 128, 128, 137, 1, 177, 255, 224, 255, 128, 128, 128, 128, 128,
                253, 9, 248, 251, 207, 208, 255, 192, 128, 128, 128, 175, 13, 224, 243, 193, 185, 249, 198, 255, 255, 128, 73, 17, 171, 221, 161, 179, 236, 167, 255, 234, 128, 1, 95, 247, 253, 212, 183, 255, 255, 128, 128, 128, 239, 90, 244, 250, 211, 209, 255, 255, 128, 128, 128, 155, 77, 195, 248, 188, 195, 255, 255, 128, 128, 128,
                1, 24, 239, 251, 218, 219, 255, 205, 128, 128, 128, 201, 51, 219, 255, 196, 186, 128, 128, 128, 128, 128, 69, 46, 190, 239, 201, 218, 255, 228, 128, 128, 128, 1, 191, 251, 255, 255, 128, 128, 128, 128, 128, 128, 223, 165, 249, 255, 213, 255, 128, 128, 128, 128, 128, 141, 124, 248, 255, 255, 128, 128, 128, 128, 128, 128,
                1, 16, 248, 255, 255, 128, 128, 128, 128, 128, 128, 190, 36, 230, 255, 236, 255, 128, 128, 128, 128, 128, 149, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 1, 226, 255, 128, 128, 128, 128, 128, 128, 128, 128, 247, 192, 255, 128, 128, 128, 128, 128, 128, 128, 128, 240, 128, 255, 128, 128, 128, 128, 128, 128, 128, 128,
                1, 134, 252, 255, 255, 128, 128, 128, 128, 128, 128, 213, 62, 250, 255, 255, 128, 128, 128, 128, 128, 128, 55, 93, 255, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
                202, 24, 213, 235, 186, 191, 220, 160, 240, 175, 255, 126, 38, 182, 232, 169, 184, 228, 174, 255, 187, 128, 61, 46, 138, 219, 151, 178, 240, 170, 255, 216, 128, 1, 112, 230, 250, 199, 191, 247, 159, 255, 255, 128, 166, 109, 228, 252, 211, 215, 255, 174, 128, 128, 128, 39, 77, 162, 232, 172, 180, 245, 178, 255, 255, 128,
                1, 52, 220, 246, 198, 199, 249, 220, 255, 255, 128, 124, 74, 191, 243, 183, 193, 250, 221, 255, 255, 128, 24, 71, 130, 219, 154, 170, 243, 182, 255, 255, 128, 1, 182, 225, 249, 219, 240, 255, 224, 128, 128, 128, 149, 150, 226, 252, 216, 205, 255, 171, 128, 128, 128, 28, 108, 170, 242, 183, 194, 254, 223, 255, 255, 128,
                1, 81, 230, 252, 204, 203, 255, 192, 128, 128, 128, 123, 102, 209, 247, 188, 196, 255, 233, 128, 128, 128, 20, 95, 153, 243, 164, 173, 255, 203, 128, 128, 128, 1, 222, 248, 255, 216, 213, 128, 128, 128, 128, 128, 168, 175, 246, 252, 235, 205, 255, 255, 128, 128, 128, 47, 116, 215, 255, 211, 212, 255, 255, 128, 128, 128,
                1, 121, 236, 253, 212, 214, 255, 255, 128, 128, 128, 141, 84, 213, 252, 201, 202, 255, 219, 128, 128, 128, 42, 80, 160, 240, 162, 185, 255, 205, 128, 128, 128, 1, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 244, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 238, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128
            };
            static readonly byte[] ProbUpdate = // how likely each of them is replaced
            {
                255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 176, 246, 255, 255, 255, 255, 255, 255, 255, 255, 255, 223, 241, 252, 255, 255, 255, 255, 255, 255, 255, 255, 249, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 244, 252, 255, 255, 255, 255, 255, 255, 255, 255, 234, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 246, 254, 255, 255, 255, 255, 255, 255, 255, 255, 239, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 248, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 254, 253, 255, 254, 255, 255, 255, 255, 255, 255, 250, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                217, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 225, 252, 241, 253, 255, 255, 254, 255, 255, 255, 255, 234, 250, 241, 250, 253, 255, 253, 254, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 223, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 238, 253, 254, 254, 255, 255, 255, 255, 255, 255, 255,
                255, 248, 254, 255, 255, 255, 255, 255, 255, 255, 255, 249, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 247, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 252, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 254, 253, 255, 255, 255, 255, 255, 255, 255, 255, 250, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                186, 251, 250, 255, 255, 255, 255, 255, 255, 255, 255, 234, 251, 244, 254, 255, 255, 255, 255, 255, 255, 255, 251, 251, 243, 253, 254, 255, 254, 255, 255, 255, 255, 255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 236, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 253, 253, 254, 254, 255, 255, 255, 255, 255, 255,
                255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                248, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 250, 254, 252, 254, 255, 255, 255, 255, 255, 255, 255, 248, 254, 249, 253, 255, 255, 255, 255, 255, 255, 255, 255, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255, 246, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255, 252, 254, 251, 254, 254, 255, 255, 255, 255, 255, 255,
                255, 254, 252, 255, 255, 255, 255, 255, 255, 255, 255, 248, 254, 253, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 254, 255, 255, 255, 255, 255, 255, 255, 255, 245, 251, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 251, 253, 255, 255, 255, 255, 255, 255, 255, 255, 252, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 252, 255, 255, 255, 255, 255, 255, 255, 255, 255, 249, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 250, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255
            };
        }
    }
}
