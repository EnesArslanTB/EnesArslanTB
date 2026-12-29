// Numbers on their way to the graphics card: vertex and index buffers, textures, and what has to be thrown away again.
using System;
using System.Collections.Generic;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UE = UnityEngine;

namespace Korada.Three.Host
{
    public sealed partial class GpuUnity
    {
        // ---- buffers
        /// <summary>A block of numbers on the graphics card. Vertex data is a raw buffer that the shaders read themselves, indices are an ordinary index buffer.</summary>
        sealed class Buf
        {
            public UE.GraphicsBuffer b; public int version, used, bytes, size, first, count; readonly GpuUnity host; public Dictionary<long, Buf> parts;
            public Buf(GpuUnity host) { this.host = host; }
            ~Buf() { if (b != null && !host.dead) lock (host.lost) host.lost.Add(b); } // the game forgot it: let go of it as the browser would
        }
        readonly List<object> trash = new List<object>(), lost = new List<object>(); readonly HashSet<UE.Object> objects = new HashSet<UE.Object>(); readonly HashSet<UE.GraphicsBuffer> buffers = new HashSet<UE.GraphicsBuffer>(); uint[] pad = new uint[1024]; ushort[] small = new ushort[1024];

        // The runtime lets an sbyte[] pass as a byte[] (and short as ushort), so only the element type tells them apart.
        static TypeCode Code(Array a) => Type.GetTypeCode(a.GetType().GetElementType());
        static int Size(Array a) { switch (Code(a)) { case TypeCode.Byte: case TypeCode.SByte: return 1; case TypeCode.UInt16: case TypeCode.Int16: return 2; case TypeCode.Single: case TypeCode.UInt32: case TypeCode.Int32: return 4; default: throw new Exception("a buffer holds " + a.GetType()); } }
        static int Format(BufferAttribute a)
        {
            int k; switch (Code(a.Store.array)) { case TypeCode.Single: k = 0; break; case TypeCode.Byte: k = a.normalized ? 1 : 2; break; case TypeCode.SByte: k = a.normalized ? 3 : 4; break; case TypeCode.UInt16: k = a.normalized ? 5 : 6; break; case TypeCode.Int16: k = a.normalized ? 7 : 8; break; default: throw new Exception("a vertex input holds " + a.Store.array.GetType()); } return k * 8 + a.itemSize;
        }
        UE.GraphicsBuffer NewBuffer(UE.GraphicsBuffer.Target kind, int count, int stride) { var b = new UE.GraphicsBuffer(kind, Math.Max(1, count), stride); buffers.Add(b); return b; }

        /// <summary>Brings a block of vertex data up to date; only the changed part is sent if the game says which part that is.</summary>
        Buf Send(GpuArray s)
        {
            var b = s.gpu as Buf; if (b != null && b.version == s.version && b.b != null) return b; int size = Size(s.array), bytes = s.array.Length * size, words = Math.Max(4, (bytes + 3) / 4); if (b == null) s.gpu = b = new Buf(this) { size = size };
            bool all = b.b == null || b.bytes != bytes || s.upto < 0; int from = all ? 0 : Math.Max(0, s.from), to = all ? s.array.Length : Math.Min(s.array.Length, s.upto);
            if (b.b == null || b.bytes != bytes) { if (b.b != null) Kill(b.b); b.b = NewBuffer(UE.GraphicsBuffer.Target.Raw, words, 4); b.bytes = bytes; } else if (b.used == serial && waiting > 0 && to > from) Flush();
            if (to > from)
            {
                if (size == 4) b.b.SetData(s.array, from, from, to - from);
                else { int w0 = from * size / 4, w1 = Math.Min(words, (to * size + 3) / 4), n = w1 - w0; if (pad.Length < n) pad = new uint[Math.Max(n, pad.Length * 2)]; int take = Math.Min(bytes - w0 * 4, n * 4); pad[n - 1] = 0; Buffer.BlockCopy(s.array, w0 * 4, pad, 0, take); b.b.SetData(pad, 0, w0, n); }
            }
            s.clearUpdateRanges(); b.version = s.version; return b;
        }

        /// <summary>
        /// Index buffer for a range of an index list. The corners of every triangle are sent one place round (c a b instead of a b c): values that are not
        /// blended over a triangle ("flat") come from the last corner in OpenGL but from the first one in Direct3D. The way round of the triangle stays the same.
        /// </summary>
        Buf Indices(GpuArray s, int first, int count)
        {
            var b = s.gpu as Buf; int n = s.array.Length; if (b != null && b.version != s.version) { DropParts(b); if (b.b != null && b.bytes != n * Size(s.array)) { Kill(b.b); b.b = null; } } if (b == null) s.gpu = b = new Buf(this);
            if (first != 0) // a part from the middle: a buffer of its own, there is no simple call that starts later
            {
                b.parts ??= new Dictionary<long, Buf>(); long key = (long)first << 32 | (uint)count; if (!b.parts.TryGetValue(key, out var q)) { q = new Buf(this) { first = first }; Fill(q, s.array, first, Math.Min(count, n - first)); b.parts[key] = q; } b.version = s.version; return q;
            }
            if (b.b == null || b.version != s.version) { if (b.used == serial && waiting > 0) Flush(); Fill(b, s.array, 0, n); b.version = s.version; s.clearUpdateRanges(); } return b;
        }
        void Fill(Buf b, Array a, int first, int n)
        {
            int size = Size(a) == 4 ? 4 : 2; if (b.b == null) { b.b = NewBuffer(UE.GraphicsBuffer.Target.Index, n + (n & 1), size); b.bytes = n * Size(a); } int all = n + (n & 1); // an even number: whole words
            if (size == 4) { if (pad.Length < all) pad = new uint[all]; if (n > 0) pad[all - 1] = 0; if (Code(a) == TypeCode.UInt32) { var u = (uint[])a; for (int i = 0; i < n; i++) pad[Round(i, n)] = u[first + i]; } else { var u = (int[])a; for (int i = 0; i < n; i++) pad[Round(i, n)] = (uint)u[first + i]; } if (n > 0) b.b.SetData(pad, 0, 0, all); }
            else { if (small.Length < all) small = new ushort[all]; if (n > 0) small[all - 1] = 0; if (Size(a) == 2) { var u = (ushort[])a; for (int i = 0; i < n; i++) small[Round(i, n)] = u[first + i]; } else { var u = (byte[])a; for (int i = 0; i < n; i++) small[Round(i, n)] = u[first + i]; } if (n > 0) b.b.SetData(small, 0, 0, all); }
        }
        static int Round(int i, int n) { int t = i / 3 * 3; return t + 2 >= n ? i : t + (i - t + 1) % 3; } // corner 0 1 2 goes to place 1 2 0
        Buf plain; /// <summary>Indices for a shape without an index list whose shader has flat values.</summary>
        Buf Plain(int count) { if (plain == null || plain.count < count) { if (plain?.b != null) Kill(plain.b); int n = Math.Max(count, 3072); var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; plain = new Buf(this) { count = n }; Fill(plain, a, 0, n); } return plain; }

        void Free(GpuArray a) { if (a?.gpu is Buf b) { DropParts(b); if (b.b != null) { Kill(b.b); b.b = null; } a.gpu = null; } }
        void DropParts(Buf b) { if (b.parts == null) return; foreach (var q in b.parts.Values) { Kill(q.b); q.b = null; } b.parts = null; }
        public void Free(BufferGeometry g) { if (dead) return; foreach (var k in g.attributes) Free(k._1.Store); Free(g.index?.Store); } // other shapes may share a block: it is sent again when they are drawn

        // ---- textures
        sealed class Tex
        {
            public UE.Texture t; public bool own = true, warned; public int version, used, w, h, d, steps; public GraphicsFormat format; readonly GpuUnity host;
            public Tex(GpuUnity host, UE.Texture t) { this.host = host; this.t = t; if (t != null) { w = t.width; h = t.height; } }
            ~Tex() { if (own && !(t is null) && !host.dead) lock (host.lost) host.lost.Add(t); }
        }
        Tex black2, blackA, black3, noDepth; UE.GraphicsBuffer noBuffer; GraphicsFormat depthFormat;

        void MakeEmpty()
        {
            // what a shader reads when the game has not given it a texture yet: zero everywhere, as in the browser
            UE.Texture2D a = Keep(new UE.Texture2D(1, 1, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None) { name = "KORADA bos", hideFlags = UE.HideFlags.HideAndDontSave }); a.SetPixelData(new byte[4], 0); a.Apply(false, false); black2 = new Tex(this, a);
            var b = Keep(new UE.Texture2DArray(1, 1, 1, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None) { name = "KORADA bos dizi", hideFlags = UE.HideFlags.HideAndDontSave }); b.SetPixelData(new byte[4], 0, 0); b.Apply(false, false); blackA = new Tex(this, b);
            var c = Keep(new UE.Texture3D(1, 1, 1, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None) { name = "KORADA bos hacim", hideFlags = UE.HideFlags.HideAndDontSave }); c.SetPixelData(new byte[4], 0); c.Apply(false, false); black3 = new Tex(this, c);
            depthFormat = Pick(GraphicsFormatUsage.Render, GraphicsFormat.D32_SFloat, GraphicsFormat.D32_SFloat_S8_UInt, GraphicsFormat.D24_UNorm, GraphicsFormat.D24_UNorm_S8_UInt); noDepth = new Tex(this, NewDepth(1, 1, "KORADA bos derinlik"));
            noBuffer = NewBuffer(UE.GraphicsBuffer.Target.Raw, 4, 4); noBuffer.SetData(new uint[4], 0, 0, 4);
        }
        /// <summary>The first format of a list that this graphics card can use in the given way.</summary>
        GraphicsFormat Pick(GraphicsFormatUsage use, params GraphicsFormat[] l) { foreach (var f in l) if (UE.SystemInfo.IsFormatSupported(f, use)) return f; Once("Ekran kartı " + l[0] + " biçimini desteklemiyor görünüyor; yine de denenecek."); return l[0]; }
        GraphicsFormat TargetFormat(Texture t)
        {
            var f = Exact(t); switch (f)
            {
                case GraphicsFormat.R8_UNorm: return Pick(GraphicsFormatUsage.Render, f, GraphicsFormat.R8G8B8A8_UNorm); case GraphicsFormat.R8G8_UNorm: return Pick(GraphicsFormatUsage.Render, f, GraphicsFormat.R8G8B8A8_UNorm);
                case GraphicsFormat.R16_SFloat: return Pick(GraphicsFormatUsage.Render, f, GraphicsFormat.R16G16B16A16_SFloat); case GraphicsFormat.R16G16_SFloat: return Pick(GraphicsFormatUsage.Render, f, GraphicsFormat.R16G16B16A16_SFloat); case GraphicsFormat.R32_SFloat: return Pick(GraphicsFormatUsage.Render, f, GraphicsFormat.R32G32B32A32_SFloat); default: return Pick(GraphicsFormatUsage.Render, f);
            }
        }
        static GraphicsFormat Exact(Texture t)
        {
            int k = t.type == THREE.UnsignedByteType ? 0 : t.type == THREE.HalfFloatType ? 1 : t.type == THREE.FloatType ? 2 : throw new Exception("texture type " + t.type);
            switch (t.format)
            {
                case THREE.RGBAFormat: return k == 0 ? GraphicsFormat.R8G8B8A8_UNorm : k == 1 ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.R32G32B32A32_SFloat; case THREE.RedFormat: return k == 0 ? GraphicsFormat.R8_UNorm : k == 1 ? GraphicsFormat.R16_SFloat : GraphicsFormat.R32_SFloat;
                case THREE.RGFormat: return k == 0 ? GraphicsFormat.R8G8_UNorm : k == 1 ? GraphicsFormat.R16G16_SFloat : GraphicsFormat.R32G32_SFloat; default: throw new Exception("texture format " + t.format);
            }
        }
        static bool WantsMips(Texture t) => t.minFilter != THREE.NearestFilter && t.minFilter != THREE.LinearFilter;
        static int Steps(int w, int h, int d = 1) { int m = Math.Max(w, Math.Max(h, d)), n = 1; while (m > 1) { m >>= 1; n++; } return n; }
        static UE.TextureWrapMode Wrap(int w) => w == THREE.RepeatWrapping ? UE.TextureWrapMode.Repeat : w == THREE.MirroredRepeatWrapping ? UE.TextureWrapMode.Mirror : UE.TextureWrapMode.Clamp;
        static void Sampling(Texture t, UE.Texture n)
        {
            bool near = t.magFilter == THREE.NearestFilter; n.filterMode = near ? UE.FilterMode.Point : t.minFilter == THREE.LinearMipmapLinearFilter && n.mipmapCount > 1 ? UE.FilterMode.Trilinear : UE.FilterMode.Bilinear;
            n.wrapModeU = Wrap(t.wrapS); n.wrapModeV = Wrap(t.wrapT); n.wrapModeW = Wrap(t.wrapR);
            int slant = !near && WantsMips(t) ? Math.Max(1, Math.Min(16, (int)t.anisotropy)) : 1; if (slant > 1 || !(n is UE.RenderTexture)) n.anisoLevel = slant; // Unity does not like it on depth targets, not even when it changes nothing
        }

        /// <summary>
        /// Gives a texture of the game a Unity texture made elsewhere, for example the block compressed layers of a DataArrayTexture (a UnityEngine.Texture2DArray filled with SetPixelData
        /// in the byte order that the browser gives to WebGL: what comes first lies at v = 0). Filter, repeat and anisotropy are taken over from the game's texture.
        /// The Unity texture stays the property of whoever made it.
        /// </summary>
        public void Bind(Texture t, UE.Texture native)
        {
            if (t.gpu is Tex old && old.own) Kill(old); if (native == null) { t.gpu = null; return; } Sampling(t, native); t.gpu = new Tex(this, native) { own = false, version = t.version };
        }
        /// <summary>
        /// Makes the Unity texture for the layers of a DataArrayTexture and binds it: BC3 blocks, mip[m] holds all layers of step m one after another, in the byte order WebGL gets.
        /// It goes away with the game's texture or with this object.
        /// </summary>
        public UE.Texture2DArray Fill(DataArrayTexture t, int size, int layers, bool srgb, byte[][] mip)
        {
            var f = srgb ? GraphicsFormat.RGBA_DXT5_SRGB : GraphicsFormat.RGBA_DXT5_UNorm; Pick(GraphicsFormatUsage.Sample, f); var n = Keep(new UE.Texture2DArray(size, size, layers, f, mip.Length > 1 ? TextureCreationFlags.MipChain : TextureCreationFlags.None, mip.Length) { name = "KORADA katmanlar " + (t.name ?? ""), hideFlags = UE.HideFlags.HideAndDontSave });
            for (int m = 0; m < mip.Length; m++) { int blocks = Math.Max(1, ((size >> m) + 3) / 4), one = blocks * blocks * 16; if (mip[m].Length < one * layers) throw new Exception("step " + m + " of a texture array has " + mip[m].Length + " bytes instead of " + one * layers); for (int i = 0; i < layers; i++) n.SetPixelData(mip[m], m, i, i * one); }
            n.Apply(false, true); if (t.gpu is Tex old && old.own) Kill(old); Sampling(t, n); t.gpu = new Tex(this, n) { version = t.version, w = size, h = size, d = layers, steps = mip.Length, format = f }; return n;
        }
        /// <summary>The Unity texture behind one of the game's textures, or null while there is none.</summary>
        public UE.Texture Native(Texture t) => t == null ? null : Get(t)?.t;

        Tex Get(Texture t)
        {
            if (t == null) return null; if (t.target != null) { if (!(t.target.gpu is Target g)) return null; if (ReferenceEquals(t, t.target.depthTexture)) return g.depth; int i = Array.IndexOf(t.target.textures, t); return i < 0 || i >= g.tex.Length ? null : g.tex[i]; }
            var x = t.gpu as Tex; if (x != null && (!x.own || x.version == t.version || t.data == null)) return x.t == null ? null : x; if (t.version == 0 || t.data == null) { if (t is DataArrayTexture) Once("Bir doku dizisi henüz doldurulmadı (" + t.width + "x" + t.height + "x" + t.depth + "); GpuUnity.Bind ile verilmeli."); return null; } Upload(t); return t.gpu as Tex;
        }
        /// <summary>The texture for one place of a shader; something black of the right kind if there is none.</summary>
        Tex Get(Texture t, Sam s)
        {
            var x = Get(t); if (x != null)
            {
                var d = x.t.dimension; if (d == s.shape) { if (s.noMips && !x.warned && x.t.mipmapCount > 1 && x.t.filterMode != UE.FilterMode.Point && WantsMips(t)) { x.warned = true; Warn(s.name + " dokusunun küçük adımları var ama gölgelendirici bunları okumuyor (golge.py içindeki NOMIP listesine bakın)."); } return x; }
                Once(s.name + " için yanlış türde doku verildi: " + d + ", beklenen " + s.shape + ".");
            }
            return s.shadow ? noDepth : s.shape == TextureDimension.Tex2DArray ? blackA : s.shape == TextureDimension.Tex3D ? black3 : black2;
        }
        void Upload(Texture t)
        {
            bool three = t.depth > 1; var f = Exact(t); int comps = t.format == THREE.RGBAFormat ? 4 : t.format == THREE.RGFormat ? 2 : 1, need = t.width * t.height * t.depth * comps, size = t.type == THREE.UnsignedByteType ? 1 : t.type == THREE.HalfFloatType ? 2 : 4;
            if (t.data.Length < need || Size(t.data) != size) throw new Exception("a texture of " + t.width + "x" + t.height + "x" + t.depth + " (" + f + ") cannot be made of " + t.data.GetType() + " with " + t.data.Length + " numbers");
            int steps = t.generateMipmaps && WantsMips(t) && !three ? Steps(t.width, t.height) : 1; var x = t.gpu as Tex; if (x != null && (x.w != t.width || x.h != t.height || x.d != t.depth || x.steps != steps || x.format != f)) { Kill(x); x = null; } else if (x != null && x.used == serial && waiting > 0) Flush();
            if (x == null)
            {
                Pick(GraphicsFormatUsage.Sample, f); var flags = steps > 1 ? TextureCreationFlags.MipChain : TextureCreationFlags.None; UE.Texture n = three ? (UE.Texture)Keep(new UE.Texture3D(t.width, t.height, t.depth, f, flags)) : Keep(new UE.Texture2D(t.width, t.height, f, flags));
                n.hideFlags = UE.HideFlags.HideAndDontSave; n.name = "KORADA doku " + (t.name ?? ""); x = new Tex(this, n) { w = t.width, h = t.height, d = t.depth, steps = steps, format = f }; t.gpu = x;
            }
            Sampling(t, x.t); var data = t.data; if (t.flipY && !three) { data = (Array)data.Clone(); int row = need / t.height * size; for (int y = 0; y < t.height; y++) Buffer.BlockCopy(t.data, (t.height - 1 - y) * row, data, y * row, row); }
            Put(x.t, data, 0, need); if (steps > 1) Smaller(x.t, data, t.width, t.height, comps, size, steps); if (three) ((UE.Texture3D)x.t).Apply(false, false); else ((UE.Texture2D)x.t).Apply(false, false); x.version = t.version;
        }
        static void Put(UE.Texture n, Array data, int step, int need)
        {
            switch (Code(data))
            {
                case TypeCode.Byte: Put(n, (byte[])data, step, need); break; case TypeCode.UInt16: Put(n, (ushort[])data, step, need); break; case TypeCode.Single: Put(n, (float[])data, step, need); break;
                default: { int size = Size(data); if (size == 1) { var b = new byte[need]; Buffer.BlockCopy(data, 0, b, 0, need); Put(n, b, step, need); } else if (size == 2) { var b = new ushort[need]; Buffer.BlockCopy(data, 0, b, 0, need * 2); Put(n, b, step, need); } else throw new Exception("a texture holds " + data.GetType()); break; }
            }
        }
        static void Put<T>(UE.Texture n, T[] d, int step, int need) where T : struct { if (d.Length != need) { var c = new T[need]; Array.Copy(d, c, need); d = c; } if (n is UE.Texture3D v) v.SetPixelData(d, step); else ((UE.Texture2D)n).SetPixelData(d, step); }

        /// <summary>The smaller steps of a texture, each the average of four pixels of the step before, as the browser's graphics card makes them.</summary>
        static void Smaller(UE.Texture n, Array data, int w, int h, int c, int size, int steps)
        {
            if (size == 1)
            {
                var a = (byte[])data; for (int s = 1; s < steps; s++) { int W = Math.Max(1, w >> 1), H = Math.Max(1, h >> 1), dx = w > 1 ? c : 0, dy = h > 1 ? w * c : 0; var b = new byte[W * H * c]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * 2 * w * c + x * 2 * c, o = (y * W + x) * c; for (int k = 0; k < c; k++, i++, o++) b[o] = (byte)((a[i] + a[i + dx] + a[i + dy] + a[i + dx + dy] + 2) >> 2); } Put(n, b, s, b.Length); a = b; w = W; h = H; }
            }
            else
            {
                float[] a; if (size == 4) a = (float[])data; else { var q = (ushort[])data; a = new float[w * h * c]; for (int i = 0; i < a.Length; i++) a[i] = UE.Mathf.HalfToFloat(q[i]); }
                for (int s = 1; s < steps; s++)
                {
                    int W = Math.Max(1, w >> 1), H = Math.Max(1, h >> 1), dx = w > 1 ? c : 0, dy = h > 1 ? w * c : 0; var b = new float[W * H * c]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * 2 * w * c + x * 2 * c, o = (y * W + x) * c; for (int k = 0; k < c; k++, i++, o++) b[o] = (a[i] + a[i + dx] + a[i + dy] + a[i + dx + dy]) * 0.25f; }
                    if (size == 4) Put(n, b, s, b.Length); else { var q = new ushort[b.Length]; for (int i = 0; i < q.Length; i++) q[i] = UE.Mathf.FloatToHalf(b[i]); Put(n, q, s, q.Length); } a = b; w = W; h = H;
                }
            }
        }

        // ---- letting go
        T Keep<T>(T o) where T : UE.Object { objects.Add(o); return o; }
        void Kill(Tex x) { if (x.own && !(x.t is null)) Kill(x.t); x.t = null; }
        void Kill(object o) { if (o == null) return; trash.Add(o); }
        /// <summary>Throws away what no waiting command needs any more.</summary>
        void Empty()
        {
            if (lost.Count > 0) lock (lost) { trash.AddRange(lost); lost.Clear(); } if (trash.Count == 0) return; foreach (var o in trash) if (o is UE.GraphicsBuffer b) { if (buffers.Remove(b)) b.Release(); } else if (o is UE.Object u && objects.Remove(u)) Destroy(u); trash.Clear();
        }
        static void Destroy(UE.Object o) { if (o == null) return; if (o is UE.RenderTexture r) { if (UE.RenderTexture.active == r) UE.RenderTexture.active = null; r.Release(); } if (UE.Application.isPlaying) UE.Object.Destroy(o); else UE.Object.DestroyImmediate(o); }
        void DestroyAll() { foreach (var b in buffers) b.Release(); buffers.Clear(); foreach (var o in objects) if (o != null) { if (o is UE.RenderTexture r) { if (UE.RenderTexture.active == r) UE.RenderTexture.active = null; r.Release(); } UE.Object.DestroyImmediate(o); } objects.Clear(); trash.Clear(); lock (lost) lost.Clear(); }
        public void Free(Texture t) { if (dead || t.target != null) return; if (t.gpu is Tex x) { Kill(x); t.gpu = null; } }
        public void Free(RenderTarget t)
        {
            if (dead || !(t.gpu is Target g)) return; if (cur == g) { cur = null; curT = null; curLayer = 0; bound = false; } foreach (var x in g.tex) Kill(x); if (g.depth != null) Kill(g.depth); t.gpu = null;
        }
    }
}
