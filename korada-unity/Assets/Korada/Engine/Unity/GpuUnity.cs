// The graphics card side of the game inside Unity: draws what WebGLRenderer hands over with the shaders in Resources/golge.
// Everything is kept the way OpenGL has it (first row of a target = bottom, depth 0 near and 1 far), only the last step to the screen turns to Unity's way.
// Files: this one (targets, clearing, drawing), GpuUnity.Data.cs (buffers, textures), GpuUnity.Shaders.cs (programs, values), GpuUnity.Measure.cs (how this machine behaves).
using System;
using System.Collections.Generic;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UE = UnityEngine;

namespace Korada.Three.Host
{
    /// <summary>
    /// IGpu for Unity. Use it from the main thread: BeginFrame, let the game draw, EndFrame; Picture then holds the finished frame.
    /// Before the first real frame call WarmUp once per frame until it says true.
    /// </summary>
    public sealed partial class GpuUnity : IGpu, IDisposable
    {
        const RenderBufferLoadAction Load = RenderBufferLoadAction.Load; const RenderBufferStoreAction Store = RenderBufferStoreAction.Store;

        /// <summary>Size of the picture for the screen in pixels; Resize changes it.</summary>
        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>The finished picture: sRGB encoded values in an ordinary target, bottom row first, just as Unity's own targets.</summary>
        public UE.RenderTexture Picture => screen;
        public string Name => "Unity " + UE.Application.unityVersion + " (" + UE.SystemInfo.graphicsDeviceType + ", " + UE.SystemInfo.graphicsDeviceName + ")";
        public int MaxAnisotropy => 16;
        /// <summary>Counted since BeginFrame.</summary>
        public int Draws { get; private set; }
        public long Triangles { get; private set; }
        public int Batches { get; private set; }
        public Action<string> Log = s => UE.Debug.Log("[KORADA] " + s), Warn = s => UE.Debug.LogWarning("[KORADA] " + s), Fail = s => UE.Debug.LogError("[KORADA] " + s);

        /// <summary>For tests: also tells about things that are the same in the browser and do no harm, such as values a shader knows but the game never gives.</summary>
        public bool Chatty;

        readonly CommandBuffer cmd = new CommandBuffer { name = "KORADA" }; readonly HashSet<string> said = new HashSet<string>();
        int serial = 1, waiting; bool dead; // serial: number of the batch that is being collected; waiting: commands in it
        UE.RenderTexture screen; Tex screenTex; readonly UE.Material wipe, depthCopy;

        static readonly HashSet<GpuUnity> living = new HashSet<GpuUnity>();
        /// <summary>For the editor, just before it reloads all scripts: what is on the graphics card would be lost for good otherwise.</summary>
        public static void DisposeAll() { foreach (var g in new List<GpuUnity>(living)) g.Dispose(); }

        public GpuUnity(int width, int height)
        {
            living.Add(this); wipe = Own("temizle"); depthCopy = Own("derinlik"); LoadIndex(); MakeEmpty(); Measure(); Resize(width, height);
        }
        UE.Material Own(string name)
        {
            var s = UE.Resources.Load<UE.Shader>("golge/" + name) ?? UE.Shader.Find("Hidden/Korada/" + name); if (s == null || !s.isSupported) { Fail("Gölgelendirici eksik ya da bu ekran kartında çalışmıyor: Assets/Korada/Resources/golge/" + name + ".shader. Dosyalar eksikse projeyi yeniden kopyalayın."); return null; }
            return Keep(new UE.Material(s) { hideFlags = UE.HideFlags.HideAndDontSave });
        }
        void Once(string s) { if (said.Add(s)) Warn(s); }

        // ---- the batch of commands
        void Touch() { if (waiting++ == 0) EditorAsync?.Invoke(cmd, false); }
        /// <summary>Sends everything collected so far to the graphics card.</summary>
        public void Flush()
        {
            if (waiting > 0) { cmd.DisableScissorRect(); var old = UE.RenderTexture.active; UE.Graphics.ExecuteCommandBuffer(cmd); UE.RenderTexture.active = old; cmd.Clear(); waiting = 0; serial++; Batches++; bound = false; } Empty();
        }
        public void BeginFrame() { Draws = 0; Triangles = 0; Batches = 0; Pump(); }
        public void EndFrame() { Flush(); Pump(); }

        // ---- targets
        sealed class Target { public Tex[] tex; public Tex depth; public RenderTargetIdentifier[] ids; public RenderTargetIdentifier depthId; public int w, h, layers; public bool volume; }
        Target cur; RenderTarget curT; int curLayer; bool bound, viewSet, cutSet, cutOn; int vx, vy, vw, vh, cx, cy, cw, ch;
        int TargetW => cur != null ? cur.w : Width; int TargetH => cur != null ? cur.h : Height;

        /// <summary>The size the game wants for its picture (setSize of the renderer). It may be smaller than the view and is stretched then. From now on only the game changes it, a new size of the view alone does not.</summary>
        public void Size(int width, int height) { Sized = true; Resize(width, height); }
        /// <summary>Whether the game has chosen the size of its picture itself.</summary>
        public bool Sized { get; private set; }
        /// <summary>Changes the size of the picture for the screen. What was drawn before is lost.</summary>
        public void Resize(int width, int height)
        {
            width = Math.Max(1, width); height = Math.Max(1, height); if (screen != null && width == Width && height == Height) return; if (screenTex != null) Kill(screenTex);
            Width = width; Height = height; screen = NewTarget(width, height, 1, Pick(GraphicsFormatUsage.Render, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.B8G8R8A8_UNorm), 1, "KORADA resim"); screen.filterMode = UE.FilterMode.Bilinear; screen.wrapMode = UE.TextureWrapMode.Clamp; screenTex = new Tex(this, screen); Wipe(screen); if (cur == null) bound = false;
        }
        Target Make(RenderTarget t)
        {
            var g = new Target { w = t.width, h = t.height, layers = Math.Max(1, t.depth), volume = t.depth > 1, tex = new Tex[t.textures.Length], ids = new RenderTargetIdentifier[t.textures.Length] };
            for (int i = 0; i < g.tex.Length; i++)
            {
                var c = t.textures[i]; int steps = c.generateMipmaps && WantsMips(c) ? Steps(g.w, g.h, g.volume ? g.layers : 1) : 1; var rt = NewTarget(g.w, g.h, g.volume ? g.layers : 1, TargetFormat(c), steps, "KORADA hedef " + g.w + "x" + g.h); Sampling(c, rt); g.tex[i] = new Tex(this, rt); g.ids[i] = new RenderTargetIdentifier(rt); Wipe(rt);
            }
            if (t.depthTexture != null || t.depthBuffer)
            {
                var rt = NewDepth(g.w, g.h, "KORADA derinlik " + g.w + "x" + g.h); if (t.depthTexture != null) Sampling(t.depthTexture, rt); g.depth = new Tex(this, rt); g.depthId = new RenderTargetIdentifier(rt); WipeDepth(rt);
            }
            t.gpu = g; return g;
        }
        UE.RenderTexture NewTarget(int w, int h, int layers, GraphicsFormat f, int steps, string name)
        {
            var d = new UE.RenderTextureDescriptor(w, h) { graphicsFormat = f, depthStencilFormat = GraphicsFormat.None, msaaSamples = 1, dimension = layers > 1 ? TextureDimension.Tex3D : TextureDimension.Tex2D, volumeDepth = layers, useMipMap = steps > 1, autoGenerateMips = false, mipCount = steps, sRGB = false };
            var rt = Keep(new UE.RenderTexture(d) { name = name, hideFlags = UE.HideFlags.HideAndDontSave }); if (!rt.Create()) Fail("Ekran kartı belleğinde yer açılamadı: " + name + " (" + f + "). Kaliteyi düşürün ya da başka programları kapatın."); return rt;
        }
        UE.RenderTexture NewDepth(int w, int h, string name)
        {
            var d = new UE.RenderTextureDescriptor(w, h, GraphicsFormat.None, depthFormat) { msaaSamples = 1, shadowSamplingMode = ShadowSamplingMode.None, useMipMap = false, autoGenerateMips = false };
            var rt = Keep(new UE.RenderTexture(d) { name = name, hideFlags = UE.HideFlags.HideAndDontSave }); if (!rt.Create()) Fail("Ekran kartı belleğinde yer açılamadı: " + name + " (" + depthFormat + "). Kaliteyi düşürün ya da başka programları kapatın."); rt.filterMode = UE.FilterMode.Point; rt.wrapMode = UE.TextureWrapMode.Clamp; return rt;
        }
        /// <summary>A new target starts black and empty, as in the browser.</summary>
        void Wipe(UE.RenderTexture rt)
        {
            Touch(); if (rt.dimension == TextureDimension.Tex3D) for (int z = 0; z < rt.volumeDepth; z++) { cmd.SetRenderTarget(new RenderTargetIdentifier(rt), 0, UE.CubemapFace.Unknown, z); cmd.ClearRenderTarget(false, true, UE.Color.clear); }
            else for (int m = 0; m < Math.Max(1, rt.mipmapCount); m++) { cmd.SetRenderTarget(new RenderTargetIdentifier(rt), m); cmd.ClearRenderTarget(false, true, UE.Color.clear); } bound = false;
        }
        void WipeDepth(UE.RenderTexture rt) { Touch(); cmd.SetRenderTarget(new RenderTargetIdentifier(rt)); bound = false; if (far >= 0) cmd.ClearRenderTarget(true, false, UE.Color.clear, far); else WipeDraw(false, true, 0, 0, 0, 0); }
        void WipeDraw(bool color, bool depth, float r, float g, float b, float a)
        {
            if (wipe == null) return; var m = Variant(ref wipes, wipe, (color ? 1 : 0) | (depth ? 2 : 0), x => { x.SetFloat("k_Maske", color ? 15 : 0); x.SetFloat("k_DYaz", depth ? 1 : 0); }); wipeBlock.SetVector(idWipe, new UE.Vector4(r, g, b, a)); cmd.DrawProcedural(UE.Matrix4x4.identity, m, 0, UE.MeshTopology.Triangles, 3, 1, wipeBlock);
        }
        Dictionary<int, UE.Material> wipes; readonly UE.MaterialPropertyBlock wipeBlock = new UE.MaterialPropertyBlock(); static readonly int idWipe = UE.Shader.PropertyToID("k_Renk"), idSource = UE.Shader.PropertyToID("k_Kaynak"), idScale = UE.Shader.PropertyToID("k_Olcek");
        UE.Material Variant(ref Dictionary<int, UE.Material> all, UE.Material from, int key, Action<UE.Material> set) { all ??= new Dictionary<int, UE.Material>(); if (!all.TryGetValue(key, out var m)) { m = Keep(new UE.Material(from) { hideFlags = UE.HideFlags.HideAndDontSave }); set(m); all[key] = m; } return m; }

        public void SetTarget(RenderTarget t, int layer)
        {
            var g = t == null ? null : t.gpu as Target ?? Make(t); if (g != null && (g.w != t.width || g.h != t.height || g.tex.Length != t.textures.Length)) { Free(t); g = Make(t); } if (g != cur || layer != curLayer) bound = false; cur = g; curT = t; curLayer = layer;
        }
        public void Viewport(int x, int y, int w, int h)
        {
            if (cur == null && (x + w > Width || y + h > Height)) { Resize(Math.Max(Width, x + w), Math.Max(Height, y + h)); } if (viewSet && x == vx && y == vy && w == vw && h == vh) return; vx = x; vy = y; vw = w; vh = h; viewSet = false;
        }
        public void Scissor(bool on, int x, int y, int w, int h) { if (cutSet && on == cutOn && (!on || (x == cx && y == cy && w == cw && h == ch))) return; cutOn = on; cx = x; cy = y; cw = w; ch = h; cutSet = false; }
        void Bind()
        {
            Touch();
            if (!bound)
            {
                if (cur == null) cmd.SetRenderTarget(new RenderTargetIdentifier(screen), Load, Store);
                else if (cur.volume) cmd.SetRenderTarget(cur.ids[0], 0, UE.CubemapFace.Unknown, curLayer);
                else if (cur.ids.Length > 1) cmd.SetRenderTarget(cur.ids, cur.depth != null ? cur.depthId : cur.ids[0]);
                else if (cur.depth != null) cmd.SetRenderTarget(cur.ids[0], Load, Store, cur.depthId, Load, Store);
                else cmd.SetRenderTarget(cur.ids[0], Load, Store);
                bound = true; viewSet = cutSet = false; if (cur != null) { foreach (var x in cur.tex) x.used = serial; if (cur.depth != null) cur.depth.used = serial; } else screenTex.used = serial;
            }
            if (!viewSet) { cmd.SetViewport(Place(vx, vy, vw, vh, turnView)); viewSet = true; }
            if (!cutSet) { if (cutOn) cmd.EnableScissorRect(Place(cx, cy, cw, ch, turnCut)); else cmd.DisableScissorRect(); cutSet = true; }
        }
        UE.Rect Place(int x, int y, int w, int h, bool turn) => new UE.Rect(x, turn ? TargetH - y - h : y, w, h);

        public void Clear(bool color, float r, float g, float b, float a, bool depth)
        {
            depth = depth && cur?.depth != null; if (dead || (!color && !depth)) return; Bind(); cmd.SetViewport(new UE.Rect(0, 0, TargetW, TargetH)); viewSet = false; // only the scissor limits it, never the viewport
            if (!cutOn && (!color || rawClear || (Whole(r) && Whole(g) && Whole(b) && Whole(a))) && (!depth || far >= 0)) { cmd.ClearRenderTarget(depth, color, new UE.Color(r, g, b, a), far >= 0 ? far : 1); return; }
            if (!color && cur.ids.Length > 1) { cmd.SetRenderTarget(cur.depthId); bound = false; if (cutOn) cmd.EnableScissorRect(Place(cx, cy, cw, ch, turnCut)); } // the colour mask of a shader is only sure to reach the first colour target
            WipeDraw(color, depth, r, g, b, a);
        }
        static bool Whole(float x) => x == 0 || x == 1;

        public void CopyDepth(RenderTarget from, RenderTarget to)
        {
            if (dead || depthCopy == null) return; var a = from.gpu as Target ?? Make(from); var b = to.gpu as Target ?? Make(to); if (a.depth == null || b.depth == null) { Once("Derinliği kopyalanacak hedefte derinlik yok."); return; }
            Touch(); cmd.SetRenderTarget(b.depthId); cmd.DisableScissorRect(); cmd.SetViewport(new UE.Rect(0, 0, b.w, b.h)); a.depth.used = b.depth.used = serial; depthBlock.SetTexture(idSource, a.depth.t); depthBlock.SetVector(idScale, new UE.Vector4((float)a.w / b.w, (float)a.h / b.h, 0, 0));
            cmd.DrawProcedural(UE.Matrix4x4.identity, depthCopy, 0, UE.MeshTopology.Triangles, 3, 1, depthBlock); bound = false;
        }
        readonly UE.MaterialPropertyBlock depthBlock = new UE.MaterialPropertyBlock();
        public void Mipmaps(Texture t) { if (dead || !(t.target?.gpu is Target g)) return; int i = Array.IndexOf(t.target.textures, t); if (i < 0 || g.tex[i].t.mipmapCount < 2) return; Touch(); cmd.GenerateMips((UE.RenderTexture)g.tex[i].t); g.tex[i].used = serial; bound = false; }

        // ---- drawing
        static int Blend(int f, bool alpha) => (int)(f switch
        {
            THREE.ZeroFactor => BlendMode.Zero, THREE.OneFactor => BlendMode.One, THREE.SrcColorFactor => alpha ? BlendMode.SrcAlpha : BlendMode.SrcColor, THREE.OneMinusSrcColorFactor => alpha ? BlendMode.OneMinusSrcAlpha : BlendMode.OneMinusSrcColor, THREE.SrcAlphaFactor => BlendMode.SrcAlpha, THREE.OneMinusSrcAlphaFactor => BlendMode.OneMinusSrcAlpha,
            THREE.DstAlphaFactor => BlendMode.DstAlpha, THREE.OneMinusDstAlphaFactor => BlendMode.OneMinusDstAlpha, THREE.DstColorFactor => alpha ? BlendMode.DstAlpha : BlendMode.DstColor, 209 => alpha ? BlendMode.OneMinusDstAlpha : BlendMode.OneMinusDstColor, 210 => BlendMode.SrcAlphaSaturate, _ => BlendMode.One
        });
        int Depth(int f)
        {
            var c = f switch { 0 => CompareFunction.Never, THREE.AlwaysDepth => CompareFunction.Always, THREE.LessDepth => CompareFunction.Less, THREE.EqualDepth => CompareFunction.Equal, THREE.GreaterEqualDepth => CompareFunction.GreaterEqual, THREE.GreaterDepth => CompareFunction.Greater, 7 => CompareFunction.NotEqual, _ => CompareFunction.LessEqual };
            if (turnDepth) c = c switch { CompareFunction.Less => CompareFunction.Greater, CompareFunction.LessEqual => CompareFunction.GreaterEqual, CompareFunction.Greater => CompareFunction.Less, CompareFunction.GreaterEqual => CompareFunction.LessEqual, _ => c }; return (int)c;
        }
        /// <summary>The Unity material for a program and a drawing state; there are only a few states, so all are kept.</summary>
        UE.Material Look(Pass p, DrawCall d, bool spare)
        {
            int cull = d.side == THREE.DoubleSide ? (int)CullMode.Off : d.side == THREE.BackSide ? cullFront : cullBack, z = d.depthTest ? Depth(d.depthFunc) : (int)CompareFunction.Always, w = d.depthTest && d.depthWrite ? 1 : 0, s = 1, t = 0, sa = 1, ta = 0;
            if (d.blend) { s = Blend(d.src, false); t = Blend(d.dst, false); ta = Blend(d.dst, true); int b = d.material.blending; sa = b == THREE.NormalBlending || b == THREE.AdditiveBlending ? (int)BlendMode.One : Blend(d.src, true); } // the library adds alpha up for its two usual kinds
            int key = cull | w << 2 | z << 3 | s << 7 | t << 11 | sa << 15 | ta << 19 | (d.colorWrite ? 1 << 23 : 0) | (spare ? 1 << 24 : 0); if (p.looks.TryGetValue(key, out var m)) return m;
            m = NewMaterial(p, spare); m.SetFloat("k_Yuz", cull); m.SetFloat("k_DYaz", w); m.SetFloat("k_DBak", z); m.SetFloat("k_KR", s); m.SetFloat("k_HR", t); m.SetFloat("k_KA", sa); m.SetFloat("k_HA", ta); m.SetFloat("k_Maske", d.colorWrite ? 15 : 0); p.looks[key] = m; return m;
        }

        public void Draw(DrawCall d)
        {
            if (dead) return; var g = d.program.gpu as Prog ?? Find(d.program); var p = g.pass; if (p == null || p.shader == null) return; var s = StateOf(d.material, g);
            // what the draw reads has to be on the graphics card first; sending something that waiting commands still use sends those commands before it
            for (int i = 0; i < p.inputs.Length; i++) { int k = g.place[i]; if (k >= 0 && d.inputs[k].at != null) Send(d.inputs[k].at.Store); }
            for (int i = 0; i < p.textures.Length; i++) { var u = d.material.uniforms.get(p.textures[i].name); s.found[i] = Get(u?.Raw as Texture, p.textures[i]); }
            var ib = d.index != null ? Indices(d.index.Store, d.first, d.count) : p.flat ? Plain(d.count) : null;
            bool spare = Spare(p); Inputs(s, p, g, d, ref spare); Textures(s, p, d); Values(s, p, d); float first = d.index == null ? d.first : 0; if (s.first != first) { s.first = first; s.block.SetFloat(idFirst, first); }
            var m = Look(p, d, spare && p.spare); Bind(); int inst = Math.Max(1, d.instances);
            if (ib != null) cmd.DrawProcedural(ib.b, UE.Matrix4x4.identity, m, 0, UE.MeshTopology.Triangles, d.count, inst, s.block); else cmd.DrawProcedural(UE.Matrix4x4.identity, m, 0, UE.MeshTopology.Triangles, d.count, inst, s.block); if (ib != null) ib.used = serial;
            Draws++; Triangles += d.count / 3 * (long)inst; if (waiting > 20000) Flush();
        }

        // ---- reading back
        readonly Queue<Action> answers = new Queue<Action>();
        public void Read(RenderTarget t, int x, int y, int w, int h, Action<byte[]> done)
        {
            var g = t == null ? null : t.gpu as Target ?? Make(t); var rt = g == null ? screen : (UE.RenderTexture)g.tex[0].t; Flush(); if (done == null) return; int all = g?.h ?? Height, at = turnRead ? all - y - h : y;
            void Give(byte[] b) { if (turnRead) TurnRows(b, h); answers.Enqueue(() => done(b)); }
            if (UE.SystemInfo.supportsAsyncGPUReadback) AsyncGPUReadback.Request(rt, 0, x, w, at, h, 0, 1, GraphicsFormat.R8G8B8A8_UNorm, r => { if (dead) return; if (!r.hasError) Give(r.GetData<byte>().ToArray()); else if (rt != null) answers.Enqueue(() => done(ReadNow(rt, x, y, w, h))); }); else answers.Enqueue(() => done(ReadNow(rt, x, y, w, h)));
        }
        static void TurnRows(byte[] b, int h) { int row = b.Length / h; var t = new byte[row]; for (int i = 0; i < h / 2; i++) { int a = i * row, c = (h - 1 - i) * row; Buffer.BlockCopy(b, a, t, 0, row); Buffer.BlockCopy(b, c, b, a, row); Buffer.BlockCopy(t, 0, b, c, row); } }
        /// <summary>Slow way that waits for the graphics card; bottom row first.</summary>
        byte[] ReadNow(UE.RenderTexture rt, int x, int y, int w, int h)
        {
            var old = UE.RenderTexture.active; UE.RenderTexture.active = rt; var t = new UE.Texture2D(w, h, UE.TextureFormat.RGBA32, false, true); t.ReadPixels(new UE.Rect(x, y, w, h), 0, 0, false); UE.RenderTexture.active = old; var b = t.GetRawTextureData(); Destroy(t); return b;
        }
        /// <summary>Hands over what has been read. BeginFrame and EndFrame do it too.</summary>
        public void Pump() { int n = answers.Count; while (n-- > 0) { try { answers.Dequeue()(); } catch (Exception e) { UE.Debug.LogException(e); } } }

        public void Dispose()
        {
            if (dead) return; dead = true; living.Remove(this); try { if (UE.SystemInfo.supportsAsyncGPUReadback) AsyncGPUReadback.WaitAllRequests(); } catch (Exception) { }
            if (ReferenceEquals(BufferGeometry.onDispose?.Target, this)) BufferGeometry.onDispose = null; if (ReferenceEquals(Texture.onDispose?.Target, this)) Texture.onDispose = null; if (ReferenceEquals(RenderTarget.onDispose?.Target, this)) RenderTarget.onDispose = null;
            answers.Clear(); cmd.Release(); DestroyAll(); screen = null; screenTex = null; cur = null; curT = null;
        }
    }
}
