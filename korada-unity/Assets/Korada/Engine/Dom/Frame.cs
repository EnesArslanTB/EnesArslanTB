// What goes to the graphics card: quads, and the pages of pictures they are cut from.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    /// <summary>One corner: pixels from the top left of the window, place in the texture (0..1), colour as premultiplied RGBA8 (red in the lowest byte).</summary>
    public struct UiVertex { public float x, y, u, v; public uint color; }
    /// <summary>A stretch of the index list that uses one texture.</summary>
    public struct UiBatch { public UiTexture texture; public int first, count; }

    /// <summary>A picture: rows from top to bottom, premultiplied RGBA8. The host copies it to the card when version has changed; only the dirty rectangle is new.</summary>
    public sealed class UiTexture
    {
        public string name; public int width, height, version = 1; public byte[] rgba; public int dirtyX, dirtyY, dirtyW, dirtyH;
        /// <summary>For the host: its own texture object, or whatever it wants to remember.</summary>
        public object tag;
        public UiTexture() { }
        /// <summary>rgba may be null when the picture only exists on the card (canvas and paper repeat is still right then; icons look best when the pixels are given).</summary>
        public UiTexture(string name, int width, int height, byte[] rgba = null) { this.name = name; this.width = width; this.height = height; this.rgba = rgba; dirtyW = width; dirtyH = height; }
        /// <summary>Tells that pixels have changed.</summary>
        public void Changed(int x, int y, int w, int h) { if (w <= 0 || h <= 0) return; version++; if (dirtyW <= 0 || dirtyH <= 0) { dirtyX = x; dirtyY = y; dirtyW = w; dirtyH = h; return; } int x1 = Math.Max(dirtyX + dirtyW, x + w), y1 = Math.Max(dirtyY + dirtyH, y + h); dirtyX = Math.Min(dirtyX, x); dirtyY = Math.Min(dirtyY, y); dirtyW = x1 - dirtyX; dirtyH = y1 - dirtyY; }
        public void Changed() => Changed(0, 0, width, height);
        /// <summary>The host calls it after copying.</summary>
        public void Clean() { dirtyX = dirtyY = dirtyW = dirtyH = 0; }
    }

    /// <summary>One picture of the interface. The arrays are longer than what counts and are used again for the next frame.</summary>
    public sealed class UiFrame
    {
        public UiVertex[] vertices = new UiVertex[4096]; public int vertexCount; public int[] indices = new int[0]; public int indexCount; public UiBatch[] batches = new UiBatch[8]; public int batchCount;
        /// <summary>Counts up when anything in here has changed.</summary>
        public int version;
        internal void Room(int quads) { int n = quads * 4; if (vertices.Length < n) Array.Resize(ref vertices, Math.Max(n, vertices.Length * 2)); int m = vertices.Length / 4 * 6; if (indices.Length < m) { int a = indices.Length / 6; Array.Resize(ref indices, m); for (int q = a, i = a * 6, v = a * 4; q < m / 6; q++, v += 4) { indices[i++] = v; indices[i++] = v + 1; indices[i++] = v + 2; indices[i++] = v; indices[i++] = v + 2; indices[i++] = v + 3; } } }
    }

    /// <summary>A piece of a page. tex is null once its place was given to something else.</summary>
    internal sealed class Tile
    {
        public UiTexture tex; public int x, y, w, h, used, id, rev, full, none; public Shelf shelf; public Key key; public bool keyed, one, void_; public int held; // one: only coverage, the colour comes from the vertices; rev: counts changes made in place; full, none: which of the nine parts are all covered or empty; void_: nothing to see; held: how many canvas quads show it, which keeps it here
        static int ids; public Tile() { id = ++ids; }
    }
    /// <summary>What a tile shows, as a number of 128 bits.</summary>
    internal struct Key : IEquatable<Key> { public ulong a, b; public bool Equals(Key o) => a == o.a && b == o.b; public override bool Equals(object o) => o is Key k && Equals(k); public override int GetHashCode() => (int)(a ^ a >> 32); }
    /// <summary>Builds such a number from the things a picture depends on.</summary>
    internal struct Hash
    {
        ulong a, b; public Hash(int kind) { a = 14695981039346656037UL ^ (ulong)(uint)kind * 0x9E3779B97F4A7C15UL; b = 0xC2B2AE3D27D4EB4FUL + (ulong)(uint)kind; }
        public void Add(ulong v) { unchecked { a = (a ^ v) * 0x9FB21C651E98DF25UL; a ^= a >> 32; b = (b + v) * 0xD6E8FEB86659FD93UL; b ^= b >> 29; } }
        public void Add(int v) => Add((ulong)(uint)v); public void Add(uint v) => Add((ulong)v); public void Add(double v) => Add((ulong)BitConverter.DoubleToInt64Bits(v)); public void Add(bool v) => Add(v ? 1UL : 2UL);
        public void Add(string s) { if (s == null) { Add(7UL); return; } Add((ulong)s.Length); ulong w = 0; for (int i = 0; i < s.Length; i++) { w = w << 16 | s[i]; if ((i & 3) == 3) { Add(w); w = 0; } } Add(w); }
        public Key Done => new Key { a = a, b = b };
    }
    internal sealed class Shelf { public int y, h, page; public readonly List<int> free = new List<int>(); } // free: pairs from, to

    /// <summary>The pages all small pictures are kept on.</summary>
    internal sealed class Atlas
    {
        public const int Size = 2048; sealed class Page { public UiTexture tex; public readonly List<Shelf> shelves = new List<Shelf>(); public int low = 8; }
        readonly List<Page> pages = new List<Page>(); readonly List<Tile> all = new List<Tile>(); readonly Dictionary<Key, Tile> byKey = new Dictionary<Key, Tile>(); public int now = 1, epoch, made; // now: number of the frame being put together; epoch: counts when tiles go
        public UiTexture Main => pages.Count > 0 ? pages[0].tex : More().tex; public int Count => all.Count; public int Pages => pages.Count;
        /// <summary>Middle of the white spot that every page has in its corner.</summary>
        public const float White = 2f / Size;
        Page More()
        {
            var p = new Page { tex = new UiTexture("atlas" + pages.Count, Size, Size, new byte[Size * Size * 4]) }; pages.Add(p); var a = p.tex.rgba; for (int y = 0; y < 4; y++) for (int x = 0; x < 16; x++) a[y * Size * 4 + x] = 255; p.tex.dirtyX = p.tex.dirtyY = 0; p.tex.dirtyW = Size; p.tex.dirtyH = 8; return p;
        }
        public bool IsPage(UiTexture t) { for (int i = 0; i < pages.Count; i++) if (pages[i].tex == t) return true; return false; }
        public Tile Find(in Key k) { if (byKey.TryGetValue(k, out var t)) { t.used = now; return t; } return null; }

        /// <summary>A free place of w x h pixels, one empty pixel all around it. Makes room by throwing out what was not seen lately.</summary>
        public Tile Get(int w, int h)
        {
            made++; var t = new Tile { w = w, h = h, used = now }; int W = w + 2, H = h + 2; if (W > Size || H > Size - 8) return Alone(t); if (Place(t, W, H)) return t; Sweep(now - 1); if (Place(t, W, H)) return t; More(); if (Place(t, W, H)) return t; return Alone(t);
        }
        public Tile Get(int w, int h, in Key k) { var t = Get(w, h); t.key = k; t.keyed = true; byKey[k] = t; return t; }
        /// <summary>A texture of its own, for shapes that would waste a page.</summary>
        public Tile Own(int w, int h, in Key k) { made++; var t = Alone(new Tile { w = w, h = h, used = now }); t.key = k; t.keyed = true; byKey[k] = t; return t; }
        /// <summary>Remembers that there is nothing to see.</summary>
        public Tile Void(in Key k) { var t = new Tile { void_ = true, used = now, key = k, keyed = true, tex = Main }; all.Add(t); byKey[k] = t; return t; }
        /// <summary>Too big for a page: a texture of its own.</summary>
        Tile Alone(Tile t) { t.tex = new UiTexture("big", t.w, t.h, new byte[t.w * t.h * 4]); all.Add(t); return t; }
        bool Place(Tile t, int W, int H)
        {
            for (int p = 0; p < pages.Count; p++)
            {
                var g = pages[p]; Shelf best = null; int bi = 0; foreach (var s in g.shelves) { if (s.h < H || s.h > H + (H >> 2) + 6 || best != null && s.h >= best.h) continue; for (int i = 0; i < s.free.Count; i += 2) if (s.free[i + 1] - s.free[i] >= W) { best = s; bi = i; break; } }
                if (best == null) { int sh = H <= 8 ? 8 : H <= 64 ? H + 3 & ~3 : H + 7 & ~7; if (g.low + sh > Size) { foreach (var s in g.shelves) if (s.h >= H && s.free.Count == 2 && s.free[1] - s.free[0] == Size && (best == null || s.h < best.h)) { best = s; bi = 0; } if (best == null) continue; } else { best = new Shelf { y = g.low, h = sh, page = p }; best.free.Add(0); best.free.Add(Size); g.shelves.Add(best); g.low += sh; bi = 0; } }
                int x = best.free[bi]; best.free[bi] = x + W; if (best.free[bi] == best.free[bi + 1]) best.free.RemoveRange(bi, 2); t.shelf = best; t.tex = g.tex; t.x = x + 1; t.y = best.y + 1; all.Add(t); return true;
            }
            return false;
        }
        void Free(Tile t)
        {
            var s = t.shelf; if (t.keyed && byKey.TryGetValue(t.key, out var o) && o == t) byKey.Remove(t.key); t.tex = null; if (s == null) return; int a = t.x - 1, b = a + t.w + 2, i = 0; while (i < s.free.Count && s.free[i] < a) i += 2; s.free.Insert(i, b); s.free.Insert(i, a); if (i + 2 < s.free.Count && s.free[i + 1] == s.free[i + 2]) s.free.RemoveRange(i + 1, 2); if (i > 0 && s.free[i - 1] == s.free[i]) s.free.RemoveRange(i - 1, 2);
        }
        /// <summary>Throws out every tile that was last used before the given frame.</summary>
        public void Sweep(int before)
        {
            int n = 0; bool any = false; for (int i = 0; i < all.Count; i++) { var t = all[i]; if (t.used < before && t.held <= 0) { Free(t); any = true; } else all[n++] = t; } all.RemoveRange(n, all.Count - n); if (!any) return; epoch++;
            foreach (var g in pages) while (g.shelves.Count > 0) { var s = g.shelves[g.shelves.Count - 1]; if (s.y + s.h != g.low || s.free.Count != 2 || s.free[1] - s.free[0] != Size) break; g.low = s.y; g.shelves.RemoveAt(g.shelves.Count - 1); }
        }
        public void Drop(Tile t) { if (t == null || t.tex == null) return; t.used = -1; Free(t); all.Remove(t); epoch++; }

        // ---- filling
        /// <summary>Writes coverage: white with that opacity.</summary>
        public static void Put(Tile t, byte[] a, int at, int stride) { var d = t.tex.rgba; int W = t.tex.width * 4; for (int y = 0; y < t.h; y++) { int o = (t.y + y) * W + t.x * 4, i = at + y * stride; for (int x = 0; x < t.w; x++) { byte v = a[i++]; d[o] = v; d[o + 1] = v; d[o + 2] = v; d[o + 3] = v; o += 4; } } Done(t); }
        /// <summary>The same, sent through a table first.</summary>
        public static void Put(Tile t, byte[] a, byte[] map) { var d = t.tex.rgba; int W = t.tex.width * 4, i = 0; for (int y = 0; y < t.h; y++) { int o = (t.y + y) * W + t.x * 4; for (int x = 0; x < t.w; x++) { byte v = map[a[i++]]; d[o] = v; d[o + 1] = v; d[o + 2] = v; d[o + 3] = v; o += 4; } } Done(t); }
        /// <summary>Writes a premultiplied picture.</summary>
        public static void Put(Tile t, Pix p) { for (int y = 0; y < t.h; y++) Buffer.BlockCopy(p.a, y * p.w * 4, t.tex.rgba, ((t.y + y) * t.tex.width + t.x) * 4, t.w * 4); Done(t); }
        static void Done(Tile t)
        {
            t.rev++; var d = t.tex.rgba; int W = t.tex.width * 4; if (t.shelf == null) { t.tex.Changed(t.x, t.y, t.w, t.h); return; } // the empty rim, which may still show what lay here before
            Array.Clear(d, (t.y - 1) * W + (t.x - 1) * 4, (t.w + 2) * 4); Array.Clear(d, (t.y + t.h) * W + (t.x - 1) * 4, (t.w + 2) * 4); for (int y = 0; y < t.h; y++) { int o = (t.y + y) * W + t.x * 4; d[o - 4] = d[o - 3] = d[o - 2] = d[o - 1] = 0; o += t.w * 4; d[o] = d[o + 1] = d[o + 2] = d[o + 3] = 0; } t.tex.Changed(t.x - 1, t.y - 1, t.w + 2, t.h + 2);
        }
        public static void Read(Tile t, Pix p) { for (int y = 0; y < t.h; y++) Buffer.BlockCopy(t.tex.rgba, ((t.y + y) * t.tex.width + t.x) * 4, p.a, y * p.w * 4, t.w * 4); }
    }

    /// <summary>A picture in memory, premultiplied RGBA, for everything that is put together before it goes to a page.</summary>
    internal sealed class Pix
    {
        public int w, h; public byte[] a = new byte[0]; public Pix() { } public Pix(int w, int h) { Set(w, h); }
        public Pix Set(int W, int H) { w = W; h = H; int n = W * H * 4; if (a.Length < n) a = new byte[Math.Max(n, a.Length * 2)]; else Array.Clear(a, 0, n); return this; }
        static int Div(int v) { v += 128; return v + (v >> 8) >> 8; } // v / 255, rounded
        /// <summary>Lays a colour (premultiplied) under coverage over the picture.</summary>
        public void Ink(byte[] m, int at, int stride, int mw, int mh, int x0, int y0, uint c)
        {
            int cr = (int)(c & 255), cg = (int)(c >> 8 & 255), cb = (int)(c >> 16 & 255), ca = (int)(c >> 24); if (ca == 0 && cr + cg + cb == 0) return; int xa = Math.Max(0, -x0), xe = Math.Min(mw, w - x0), ya = Math.Max(0, -y0), ye = Math.Min(mh, h - y0);
            for (int y = ya; y < ye; y++) { int i = at + y * stride + xa, o = ((y0 + y) * w + x0 + xa) * 4; for (int x = xa; x < xe; x++, o += 4) { int v = m[i++]; if (v == 0) continue; if (v == 255) { if (ca == 255) { a[o] = (byte)cr; a[o + 1] = (byte)cg; a[o + 2] = (byte)cb; a[o + 3] = 255; continue; } int k = 255 - ca; a[o] = (byte)(cr + Div(a[o] * k)); a[o + 1] = (byte)(cg + Div(a[o + 1] * k)); a[o + 2] = (byte)(cb + Div(a[o + 2] * k)); a[o + 3] = (byte)(ca + Div(a[o + 3] * k)); } else { int sa = Div(ca * v), k = 255 - sa; a[o] = (byte)Math.Min(255, Div(cr * v) + Div(a[o] * k)); a[o + 1] = (byte)Math.Min(255, Div(cg * v) + Div(a[o + 1] * k)); a[o + 2] = (byte)Math.Min(255, Div(cb * v) + Div(a[o + 2] * k)); a[o + 3] = (byte)Math.Min(255, sa + Div(a[o + 3] * k)); } } }
        }
        /// <summary>One premultiplied pixel over another.</summary>
        public void Over(int o, int r, int g, int b, int al) { if (al == 0 && r + g + b == 0) return; if (al == 255) { a[o] = (byte)r; a[o + 1] = (byte)g; a[o + 2] = (byte)b; a[o + 3] = 255; return; } int k = 255 - al; a[o] = (byte)Math.Min(255, r + Div(a[o] * k)); a[o + 1] = (byte)Math.Min(255, g + Div(a[o + 1] * k)); a[o + 2] = (byte)Math.Min(255, b + Div(a[o + 2] * k)); a[o + 3] = (byte)Math.Min(255, al + Div(a[o + 3] * k)); }
        /// <summary>Takes away what lies outside of the coverage.</summary>
        public void Cut(byte[] m, int at, int stride) { for (int y = 0; y < h; y++) { int i = at + y * stride, o = y * w * 4; for (int x = 0; x < w; x++, o += 4) { int v = m[i++]; if (v == 255) continue; if (v == 0) { a[o] = a[o + 1] = a[o + 2] = a[o + 3] = 0; continue; } a[o] = (byte)Div(a[o] * v); a[o + 1] = (byte)Div(a[o + 1] * v); a[o + 2] = (byte)Div(a[o + 2] * v); a[o + 3] = (byte)Div(a[o + 3] * v); } } }

        /// <summary>Draws a quad the way the graphics card would: texture times colour, laid over. Pixel centres inside of the quad count.</summary>
        public void Quad(in Q q, float dx, float dy)
        {
            float x0 = q.x0 + dx, y0 = q.y0 + dy, x1 = q.x1 + dx, y1 = q.y1 + dy; int xa = Math.Max(0, (int)Math.Ceiling(x0 - 0.5f)), xe = Math.Min(w, (int)Math.Ceiling(x1 - 0.5f)), ya = Math.Max(0, (int)Math.Ceiling(y0 - 0.5f)), ye = Math.Min(h, (int)Math.Ceiling(y1 - 0.5f)); if (xa >= xe || ya >= ye) return; int cr = (int)(q.c & 255), cg = (int)(q.c >> 8 & 255), cb = (int)(q.c >> 16 & 255), ca = (int)(q.c >> 24);
            if (q.t == null) { for (int y = ya; y < ye; y++) { int o = (y * w + xa) * 4; for (int x = xa; x < xe; x++, o += 4) Over(o, cr, cg, cb, ca); } return; }
            Tex(q.t.tex, q.t.x + q.u0, q.t.y + q.v0, (q.u1 - q.u0) / (x1 - x0), (q.v1 - q.v0) / (y1 - y0), x0, y0, xa, ya, xe, ye, cr, cg, cb, ca);
        }
        internal void Tex(UiTexture t, float u0, float v0, float du, float dv, float x0, float y0, int xa, int ya, int xe, int ye, int cr, int cg, int cb, int ca)
        {
            var s = t.rgba; if (s == null) return; int W = t.width, H = t.height; bool white = cr == 255 && cg == 255 && cb == 255 && ca == 255; for (int y = ya; y < ye; y++)
            {
                float v = v0 + (y + 0.5f - y0) * dv - 0.5f; int iy = (int)Math.Floor(v), fy = (int)((v - iy) * 256 + 0.5f); if (fy == 256) { iy++; fy = 0; } int o = (y * w + xa) * 4; for (int x = xa; x < xe; x++, o += 4)
                {
                    float u = u0 + (x + 0.5f - x0) * du - 0.5f; int ix = (int)Math.Floor(u), fx = (int)((u - ix) * 256 + 0.5f); if (fx == 256) { ix++; fx = 0; } int r, g, b, al, i = (Math.Max(0, Math.Min(H - 1, iy)) * W + Math.Max(0, Math.Min(W - 1, ix))) * 4;
                    if (fx == 0 && fy == 0) { r = s[i]; g = s[i + 1]; b = s[i + 2]; al = s[i + 3]; }
                    else { int jx = ix + 1 >= W || ix < 0 ? 0 : 4, jy = iy + 1 >= H || iy < 0 ? 0 : W * 4, p = (256 - fx) * (256 - fy), q = fx * (256 - fy), m = (256 - fx) * fy, n = fx * fy; r = s[i] * p + s[i + jx] * q + s[i + jy] * m + s[i + jx + jy] * n + 32768 >> 16; g = s[i + 1] * p + s[i + 1 + jx] * q + s[i + 1 + jy] * m + s[i + 1 + jx + jy] * n + 32768 >> 16; b = s[i + 2] * p + s[i + 2 + jx] * q + s[i + 2 + jy] * m + s[i + 2 + jx + jy] * n + 32768 >> 16; al = s[i + 3] * p + s[i + 3 + jx] * q + s[i + 3 + jy] * m + s[i + 3 + jx + jy] * n + 32768 >> 16; }
                    if (white) Over(o, r, g, b, al); else Over(o, Div(r * cr), Div(g * cg), Div(b * cb), Div(al * ca));
                }
            }
        }
    }
    /// <summary>A rectangle to draw: piece u0..v1 (pixels) of a tile, or plain colour without one. c is premultiplied. glyph: letters, which may touch each other.</summary>
    internal struct Q { public Tile t; public float x0, y0, x1, y1, u0, v0, u1, v1; public uint c; public bool glyph; }

    /// <summary>Draws a frame without a graphics card: for tests, and for a host without a window.</summary>
    public static class UiSoft
    {
        /// <summary>Lays the frame over a picture (premultiplied RGBA, rows from top to bottom).</summary>
        public static void Draw(UiFrame f, byte[] rgba, int width, int height)
        {
            var p = new Pix { w = width, h = height, a = rgba }; for (int b = 0; b < f.batchCount; b++) { var t = f.batches[b].texture; for (int i = f.batches[b].first; i < f.batches[b].first + f.batches[b].count; i += 6) { var A = f.vertices[f.indices[i]]; var C = f.vertices[f.indices[i + 2]]; int xa = Math.Max(0, (int)Math.Ceiling(A.x - 0.5f)), xe = Math.Min(width, (int)Math.Ceiling(C.x - 0.5f)), ya = Math.Max(0, (int)Math.Ceiling(A.y - 0.5f)), ye = Math.Min(height, (int)Math.Ceiling(C.y - 0.5f)); if (xa >= xe || ya >= ye) continue; float W = t.width, H = t.height; p.Tex(t, A.u * W, A.v * H, (C.u - A.u) * W / (C.x - A.x), (C.v - A.v) * H / (C.y - A.y), A.x, A.y, xa, ya, xe, ye, (int)(A.color & 255), (int)(A.color >> 8 & 255), (int)(A.color >> 16 & 255), (int)(A.color >> 24)); } }
        }
    }
}
