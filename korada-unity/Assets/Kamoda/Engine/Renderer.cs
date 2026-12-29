// Draws a scene of meshes: decides what is drawn in which order and hands it to the graphics card through IGpu.
// Two backends exist: one for Unity (Gpu*.cs in the Unity folder) and one for OpenGL ES, used only for tests outside Unity.
using System;
using System.Collections.Generic;

namespace Korada.Three
{
    /// <summary>One vertex input of a shader and where its numbers come from. Null block: a fixed value for every vertex.</summary>
    public struct VertexInput { public string name; public BufferAttribute at; public float x, y, z, w; }

    /// <summary>Everything one draw call needs. The object is reused: read it at once, keep nothing of it.</summary>
    public sealed class DrawCall
    {
        public Material material; public GpuProgram program; public Mesh mesh; public BufferGeometry geometry; public Camera camera;
        public VertexInput[] inputs; public int inputCount; public BufferAttribute index; // index null: vertices in order
        public int first, count, instances; // instances 0: a plain draw
        public bool blend; public int src, dst; // factors of THREE; colour and alpha use the same ones
        public bool depthTest, depthWrite, colorWrite; public int depthFunc, side;
    }

    /// <summary>A pair of shader texts. The same texts always give the same program.</summary>
    public sealed class GpuProgram
    {
        public string vs, fs, key; public object gpu; public string[] inputs; // names of the vertex inputs, in the order of the text
        public string FullVs => "#version 300 es\n" + vs; public string FullFs => "#version 300 es\n" + fs;
    }

    public interface IGpu
    {
        string Name { get; }
        int MaxAnisotropy { get; }
        /// <summary>True while the program is still being built; what needs it is then skipped this time.</summary>
        bool Building(GpuProgram p);
        void Prepare(GpuProgram p); // starts to build it
        void SetTarget(RenderTarget t, int layer); // null: the picture that goes to the screen
        void Viewport(int x, int y, int w, int h); // from the bottom left, as everywhere in here
        void Scissor(bool on, int x, int y, int w, int h);
        void Clear(bool color, float r, float g, float b, float a, bool depth);
        void Draw(DrawCall d);
        void CopyDepth(RenderTarget from, RenderTarget to);
        void Mipmaps(Texture t); // called after a target with generateMipmaps was drawn
        /// <summary>Reads RGBA bytes, bottom row first; the answer may come some frames later.</summary>
        void Read(RenderTarget t, int x, int y, int w, int h, Action<byte[]> done);
        void Free(BufferGeometry g); void Free(Texture t); void Free(RenderTarget t);
        void BeginFrame(); void EndFrame();
    }

    public sealed class RenderInfo { public int calls, triangles, points, lines; public bool autoReset = true; public void reset() { calls = triangles = 0; } public RenderInfo render => this; }

    public sealed class WebGLRenderer
    {
        public readonly IGpu gpu; public bool autoClear, sortObjects = true; public string outputColorSpace; public int toneMapping; public readonly RenderInfo info = new RenderInfo(); public RenderTarget target; public int layer, width, height;
        float cr, cg, cb, ca; readonly DrawCall d = new DrawCall { inputs = new VertexInput[32] }; readonly Frustum frustum = new Frustum(); readonly Matrix4 pv = new Matrix4(); readonly Sphere ball = new Sphere(); readonly Vector3 v = new Vector3(); readonly List<Item> solid = new List<Item>(256), clear_ = new List<Item>(64); Item[] pool = new Item[0]; int used;
        readonly Dictionary<string, GpuProgram> programs = new Dictionary<string, GpuProgram>(); readonly Vector4 view = new Vector4();
        sealed class Item { public Mesh m; public double z, order; public int mat, id; }

        public WebGLRenderer(IGpu gpu) { this.gpu = gpu; BufferGeometry.onDispose = gpu.Free; Texture.onDispose = gpu.Free; RenderTarget.onDispose = gpu.Free; }
        public IEnumerable<GpuProgram> Programs => programs.Values;

        public void setSize(double w, double h, bool style = true) { width = (int)w; height = (int)h; view.set(0, 0, w, h); }
        public void setPixelRatio(double r) { }
        public void setViewport(double x, double y, double w, double h) { view.set(x, y, w, h); if (target == null) gpu.Viewport((int)x, (int)y, (int)w, (int)h); }
        public void setClearColor(double rgb, double alpha) { int c = (int)rgb; cr = ((c >> 16) & 255) / 255f; cg = ((c >> 8) & 255) / 255f; cb = (c & 255) / 255f; ca = (float)alpha; }
        public void clear(bool color = true, bool depth = true, bool stencil = true) => gpu.Clear(color, cr * ca, cg * ca, cb * ca, ca, depth);
        public void resetState() { }
        public void setRenderTarget(RenderTarget t, double layer = 0)
        {
            target = t; this.layer = (int)layer; gpu.SetTarget(t, this.layer); var p = t == null ? view : t.viewport; gpu.Viewport((int)p.x, (int)p.y, (int)p.z, (int)p.w);
            if (t != null && t.scissorTest) gpu.Scissor(true, (int)t.scissor.x, (int)t.scissor.y, (int)t.scissor.z, (int)t.scissor.w); else gpu.Scissor(false, 0, 0, 0, 0);
        }

        public GpuProgram Program(Material m)
        {
            if (m.gpu is GpuProgram g) return g; string def = ""; if (m.defines != null) foreach (var k in m.defines.keys()) def += "#define " + k + " " + m.defines[k] + "\n"; string vs = def + m.vertexShader, fs = def + m.fragmentShader, key = vs + "\u0001" + fs;
            if (!programs.TryGetValue(key, out g)) { programs[key] = g = new GpuProgram { vs = vs, fs = fs, key = key, inputs = Inputs(vs) }; gpu.Prepare(g); } m.gpu = g; return g;
        }
        /// <summary>Names of the "in" variables of a vertex shader.</summary>
        public static string[] Inputs(string vs)
        {
            var o = new List<string>(); int i = 0, n = vs.Length, depth = 0; while (i < n)
            {
                char c = vs[i]; if (c == '/' && i + 1 < n && vs[i + 1] == '/') { while (i < n && vs[i] != '\n') i++; continue; } if (c == '{') depth++; else if (c == '}') depth--; else if (c == '(') depth++; else if (c == ')') depth--;
                if (depth == 0 && c == 'i' && i + 2 < n && vs[i + 1] == 'n' && char.IsWhiteSpace(vs[i + 2]) && (i == 0 || !(char.IsLetterOrDigit(vs[i - 1]) || vs[i - 1] == '_'))) { int e = vs.IndexOf(';', i); if (e < 0) break; var w = vs.Substring(i + 3, e - i - 3).Trim(); int sp = w.IndexOfAny(new[] { ' ', '\t', '\n' }); if (sp > 0) { var t = w.Substring(0, sp); if (t == "highp" || t == "mediump" || t == "lowp") { w = w.Substring(sp).Trim(); sp = w.IndexOf(' '); } foreach (var k in w.Substring(sp).Split(',')) o.Add(k.Trim()); } i = e; }
                i++;
            } return o.ToArray();
        }
        public void compile(Scene s, Camera c) { foreach (var o in s.children) if (o is Mesh m && m.material != null) Program(m.material); }

        public void render(Scene s, Camera c)
        {
            if (s.matrixWorldAutoUpdate) s.updateMatrixWorld(); if (c.parent == null && c.matrixWorldAutoUpdate && c.matrixAutoUpdate) c.updateMatrixWorld(); // the shadow cameras are placed by hand
            pv.multiplyMatrices(c.projectionMatrix, c.matrixWorldInverse); frustum.setFromProjectionMatrix(pv); used = 0; solid.Clear(); clear_.Clear(); Collect(s); if (sortObjects) { Sort(solid, true); Sort(clear_, false); }
            foreach (var i in solid) DrawMesh(i.m, c); foreach (var i in clear_) DrawMesh(i.m, c);
            if (target != null) foreach (var t in target.textures) if (t.generateMipmaps && t.minFilter != THREE.LinearFilter && t.minFilter != THREE.NearestFilter) gpu.Mipmaps(t);
        }
        void Collect(Object3D o)
        {
            if (!o.visible) return; if (o is Mesh m && m.material != null && (!m.frustumCulled || InView(m)) && m.material.visible)
            {
                if (used == pool.Length) { int k = pool.Length; Array.Resize(ref pool, Math.Max(256, k * 2)); for (; k < pool.Length; k++) pool[k] = new Item(); } var i = pool[used++]; i.m = m; i.order = m.renderOrder; i.mat = m.material.id; i.id = m.id;
                if (sortObjects) { var e = m.matrixWorld.elements; var p = pv.elements; double x = e[12], y = e[13], z = e[14], w = 1 / (p[3] * x + p[7] * y + p[11] * z + p[15]); i.z = (p[2] * x + p[6] * y + p[10] * z + p[14]) * w; } else i.z = 0; (m.material.transparent ? clear_ : solid).Add(i);
            }
            for (int k = 0; k < o.children.length; k++) Collect(o.children.a[k]);
        }
        bool InView(Mesh m) { var g = m.geometry; if (g.boundingSphere == null) g.computeBoundingSphere(); var e = m.matrixWorld.elements; ball.center.copy(g.boundingSphere.center).applyMatrix4(m.matrixWorld); double sx = e[0] * e[0] + e[1] * e[1] + e[2] * e[2], sy = e[4] * e[4] + e[5] * e[5] + e[6] * e[6], sz = e[8] * e[8] + e[9] * e[9] + e[10] * e[10]; ball.radius = g.boundingSphere.radius * Math.Sqrt(Math.Max(sx, Math.Max(sy, sz))); return frustum.intersectsSphere(ball); }
        static readonly Comparison<Item> Front = (a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.mat != b.mat ? a.mat - b.mat : a.z != b.z ? a.z.CompareTo(b.z) : a.id - b.id, Back = (a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.z != b.z ? b.z.CompareTo(a.z) : a.id - b.id;
        static void Sort(List<Item> l, bool front) { if (l.Count > 1) l.Sort(front ? Front : Back); }

        void DrawMesh(Mesh m, Camera c)
        {
            var g = m.geometry; var mat = m.material; var p = Program(mat); if (gpu.Building(p)) return; int inst = 0; d.inputCount = 0; int total = int.MaxValue;
            foreach (var name in p.inputs)
            {
                var a = g.attributes.get(name); var i = new VertexInput { name = name, at = a };
                if (a == null) { var v = mat.defaultAttributeValues; var q = v == null ? null : name == "color" ? v.color : name == "layer" ? v.layer : name == "uv" ? v.uv : null; i.w = 1; if (q != null) { i.x = (float)q[0]; if (q.Length > 1) i.y = (float)q[1]; if (q.Length > 2) i.z = (float)q[2]; if (q.Length > 3) i.w = (float)q[3]; } }
                else if (a.divisor > 0) inst = Math.Max(inst, 1); else if (g.index == null) total = Math.Min(total, a.count); d.inputs[d.inputCount++] = i;
            }
            if (g.index != null) total = g.index.count; else if (total == int.MaxValue) total = g.attributes.get("position")?.count ?? 0; int first = (int)Math.Max(0, g.drawRange.start), end = (int)Math.Min(total, g.drawRange.start + g.drawRange.count); if (end <= first) return;
            if (g is InstancedBufferGeometry) { inst = double.IsInfinity(g.instanceCount) ? int.MaxValue : (int)g.instanceCount; if (inst == int.MaxValue) { foreach (var kv in g.attributes) if (kv._1.divisor > 0) inst = Math.Min(inst, kv._1.count * kv._1.divisor); if (inst == int.MaxValue) inst = 1; } if (inst <= 0) return; }
            d.material = mat; d.program = p; d.mesh = m; d.geometry = g; d.camera = c; d.index = g.index; d.first = first; d.count = end - first; d.instances = inst; d.depthTest = mat.depthTest; d.depthWrite = mat.depthWrite; d.colorWrite = mat.colorWrite; d.depthFunc = mat.depthFunc; d.side = mat.side;
            switch (mat.blending) { case THREE.NoBlending: d.blend = false; break; case THREE.NormalBlending: d.blend = mat.transparent; d.src = THREE.SrcAlphaFactor; d.dst = THREE.OneMinusSrcAlphaFactor; break; case THREE.AdditiveBlending: d.blend = true; d.src = THREE.SrcAlphaFactor; d.dst = THREE.OneFactor; break; default: d.blend = true; d.src = mat.blendSrc; d.dst = mat.blendDst; break; }
            info.calls++; info.triangles += (end - first) / 3 * Math.Max(1, inst); gpu.Draw(d);
        }
        public void copyDepth(RenderTarget from, RenderTarget to) => gpu.CopyDepth(from, to);
        /// <summary>Copies the picture into the given bytes; the task ends when they have arrived.</summary>
        public System.Threading.Tasks.Task readRenderTargetPixelsAsync(RenderTarget t, double x, double y, double w, double h, byte[] into) { var c = new System.Threading.Tasks.TaskCompletionSource<bool>(); gpu.Read(t, (int)x, (int)y, (int)w, (int)h, b => { Buffer.BlockCopy(b, 0, into, 0, Math.Min(b.Length, into.Length)); c.SetResult(true); }); return c.Task; }
        public void readPixels(RenderTarget t, double x, double y, double w, double h, Action<byte[]> done) => gpu.Read(t, (int)x, (int)y, (int)w, (int)h, done);
    }
}
