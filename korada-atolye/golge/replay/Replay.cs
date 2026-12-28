// Plays a frame recorded in the browser through the game's own objects (Texture, RenderTarget, BufferAttribute, RawShaderMaterial, DrawCall) on any IGpu and compares every pass.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Korada; using Korada.Three;
using Korada.Three.Host;

public interface IProbe { float[] Colour(RenderTarget t, int texture, int layer, int mip); float[] Depth(RenderTarget t); byte[] Screen(int w, int h); }

public sealed class Replay
{
    public readonly JsonElement j; readonly byte[] bin; readonly IGpu gpu; readonly IProbe probe; public string pngDir; public bool isolate; public int upto = int.MaxValue; public Action<string> Out = Console.WriteLine; public double worst; public int bad; public string only; public bool quiet;
    sealed class T { public int id, w, h, d, levels, comps; public string f; public Texture tex; public RenderTarget rt; public int slot; public JsonElement first; }
    sealed class B { public byte[] bytes; public Dictionary<string, GpuArray> stores = new Dictionary<string, GpuArray>(); public Dictionary<string, BufferAttribute> ats = new Dictionary<string, BufferAttribute>(); }
    sealed class G { public GpuProgram p; public Dictionary<string, Uniform> u = new Dictionary<string, Uniform>(); public Dictionary<string, RawShaderMaterial> mats = new Dictionary<string, RawShaderMaterial>(); public Mesh mesh = new Mesh(new BufferGeometry()); public Camera cam = new Camera(); }
    readonly Dictionary<int, T> tex = new Dictionary<int, T>(); readonly Dictionary<int, RenderTarget> targets = new Dictionary<int, RenderTarget>(); readonly Dictionary<int, B> bufs = new Dictionary<int, B>(); readonly Dictionary<int, G> progs = new Dictionary<int, G>(); public int W, H; public readonly Dictionary<GpuProgram, int> ids = new Dictionary<GpuProgram, int>();
    public IEnumerable<GpuProgram> Programs => progs.Values.Select(x => x.p);

    static int Filter(int g) => g switch { 0x2600 => 1003, 0x2601 => 1006, 0x2700 => 1004, 0x2702 => 1005, 0x2701 => 1007, 0x2703 => 1008, _ => throw new Exception("filter " + g) };
    static int Wrap(int g) => g switch { 0x2901 => 1000, 0x812F => 1001, 0x8370 => 1002, _ => throw new Exception("wrap " + g) };
    static int Fac(int g) => g switch { 0 => 200, 1 => 201, 0x300 => 202, 0x301 => 203, 0x302 => 204, 0x303 => 205, 0x304 => 206, 0x305 => 207, 0x306 => 208, _ => throw new Exception("factor " + g) };
    static int Fun(int g) => g switch { 0x207 => 1, 0x201 => 2, 0x203 => 3, 0x202 => 4, 0x206 => 5, 0x204 => 6, _ => throw new Exception("func " + g) };
    static (int f, int t, int n) Fmt(string s) => s switch { "rgba8" => (1023, 1009, 4), "r8" => (1028, 1009, 1), "rg8" => (1030, 1009, 2), "rgba16f" => (1023, 1016, 4), "rg16f" => (1030, 1016, 2), "r16f" => (1028, 1016, 1), "rgba32f" => (1023, 1015, 4), "r32f" => (1028, 1015, 1), "d24" => (1026, 1014, 1), "d32f" => (1026, 1015, 1), "bc3" => (1023, 1009, 4), "bc3srgb" => (1023, 1009, 4), "srgba8" => (1023, 1009, 4), _ => throw new Exception("format " + s) };
    byte[] Bytes(JsonElement r) { int at = r[0].GetInt32(), n = r[1].GetInt32(); var b = new byte[n]; Buffer.BlockCopy(bin, at, b, 0, n); return b; }
    float[] Floats(JsonElement r) { int at = r[0].GetInt32(), n = r[1].GetInt32(); var b = new float[n / 4]; Buffer.BlockCopy(bin, at, b, 0, n); return b; }
    float[] Values(JsonElement r, string f) { if (f.EndsWith("8")) { var b = Bytes(r); var o = new float[b.Length]; for (int i = 0; i < o.Length; i++) o[i] = b[i] / 255f; return o; } return Floats(r); }

    public Replay(string path, IGpu gpu, IProbe probe)
    {
        this.gpu = gpu; this.probe = probe; j = JsonDocument.Parse(File.ReadAllBytes(path + ".json")).RootElement; bin = File.ReadAllBytes(path + ".bin"); W = j.GetProperty("w").GetInt32(); H = j.GetProperty("h").GetInt32();
        foreach (var e in j.GetProperty("textures").EnumerateArray()) { var t = new T { id = e.GetProperty("id").GetInt32(), w = e.GetProperty("w").GetInt32(), h = e.GetProperty("h").GetInt32(), d = e.GetProperty("d").GetInt32(), levels = e.GetProperty("levels").GetInt32(), f = e.GetProperty("f").GetString(), first = e.GetProperty("first") }; t.comps = Fmt(t.f).n; tex[t.id] = t; }
        foreach (var e in j.GetProperty("targets").EnumerateArray())
        {
            var c = e.GetProperty("colors").EnumerateArray().Select(x => tex[x.GetInt32()]).ToArray(); int dt = e.GetProperty("depthTex").GetInt32(); var o = Opts(c[0]); o.count = c.Length; o.depthBuffer = dt != 0 || e.GetProperty("depthRb").GetBoolean(); if (dt != 0) { var x = tex[dt]; var q = Info(x.id); var z = new DepthTexture(x.w, x.h); z.minFilter = Filter(q.GetProperty("min").GetInt32()); z.magFilter = Filter(q.GetProperty("mag").GetInt32()); z.compareFunction = q.GetProperty("cmp").GetInt32(); o.depthTexture = z; x.tex = z; }
            RenderTarget t = c[0].d > 1 ? new WebGL3DRenderTarget(c[0].w, c[0].h, c[0].d, o) : new WebGLRenderTarget(c[0].w, c[0].h, o); for (int i = 0; i < c.Length; i++) { c[i].tex = t.textures[i]; c[i].rt = t; c[i].slot = i; var q = Info(c[i].id); t.textures[i].wrapR = Wrap(q.GetProperty("r").GetInt32()); } if (dt != 0) tex[dt].rt = t; targets[e.GetProperty("id").GetInt32()] = t;
        }
        foreach (var e in j.GetProperty("buffers").EnumerateArray()) bufs[e.GetProperty("id").GetInt32()] = new B { bytes = Bytes(e.GetProperty("first")) };
        foreach (var e in j.GetProperty("programs").EnumerateArray()) { var g = new G(); string vs = Strip(e.GetProperty("vs").GetString()), fs = Strip(e.GetProperty("fs").GetString()); g.p = new GpuProgram { vs = vs, fs = fs, key = vs + "\u0001" + fs, inputs = WebGLRenderer.Inputs(vs) }; progs[e.GetProperty("id").GetInt32()] = g; ids[g.p] = e.GetProperty("id").GetInt32(); }
    }
    static string Strip(string s) => s.StartsWith("#version 300 es\n") ? s.Substring(16) : s;
    readonly Dictionary<int, JsonElement> infos = new Dictionary<int, JsonElement>(); JsonElement Info(int id) { if (infos.Count == 0) foreach (var e in j.GetProperty("textures").EnumerateArray()) infos[e.GetProperty("id").GetInt32()] = e; return infos[id]; }
    TargetOpts Opts(T t) { var q = Info(t.id); var f = Fmt(t.f); return new TargetOpts { format = f.f, type = f.t, minFilter = Filter(q.GetProperty("min").GetInt32()), magFilter = Filter(q.GetProperty("mag").GetInt32()), wrapS = Wrap(q.GetProperty("s").GetInt32()), wrapT = Wrap(q.GetProperty("t").GetInt32()), generateMipmaps = t.levels > 1 }; }
    void Load(T t, JsonElement data)
    {   // plain textures: numbers into the managed array
        var q = Info(t.id); var f = Fmt(t.f); if (t.f[0] == 'd')
        {   // a depth texture that nothing is drawn to in this frame
            var z = new DepthTexture(t.w, t.h) { minFilter = Filter(q.GetProperty("min").GetInt32()), magFilter = Filter(q.GetProperty("mag").GetInt32()), compareFunction = q.GetProperty("cmp").GetInt32() }; t.tex = z; t.rt = new WebGLRenderTarget(t.w, t.h, new TargetOpts { depthTexture = z, format = 1028 }); Fill(t.rt, 0, new Array[] { new byte[t.w * t.h] }, new[] { 1 }, Floats(data[0])); again?.Invoke(); return;
        }
        if (t.f.StartsWith("bc3"))
        {
            if (t.tex == null) { var a = new DataArrayTexture(t.w, t.h, t.d) { srgb = t.f == "bc3srgb", minFilter = Filter(q.GetProperty("min").GetInt32()), magFilter = Filter(q.GetProperty("mag").GetInt32()), wrapS = Wrap(q.GetProperty("s").GetInt32()), wrapT = Wrap(q.GetProperty("t").GetInt32()), anisotropy = q.GetProperty("an").GetDouble() }; t.tex = a; }
            var l = new List<(int, int, byte[])>(); foreach (var e in data.EnumerateArray()) l.Add((e[0].GetInt32(), e[1].GetInt32(), Bytes(e[2]))); FillArray((DataArrayTexture)t.tex, l); return;
        }
        Array v; int n = t.w * t.h * t.d * f.n; var parts = data.EnumerateArray().ToArray(); if (f.t == 1009) { var b = new byte[n]; int o = 0; foreach (var p in parts) { var x = Bytes(p); x.CopyTo(b, o); o += x.Length; } v = b; } else { var a = new float[n]; int o = 0; foreach (var p in parts) { var x = Floats(p); x.CopyTo(a, o); o += x.Length; } if (f.t == 1016) { var h = new ushort[n]; for (int i = 0; i < n; i++) h[i] = BitConverter.HalfToUInt16Bits((Half)a[i]); v = h; } else v = a; }
        if (t.tex == null) { t.tex = new DataTexture(v, t.w, t.h, f.f, f.t) { depth = t.d, minFilter = Filter(q.GetProperty("min").GetInt32()), magFilter = Filter(q.GetProperty("mag").GetInt32()), wrapS = Wrap(q.GetProperty("s").GetInt32()), wrapT = Wrap(q.GetProperty("t").GetInt32()), wrapR = Wrap(q.GetProperty("r").GetInt32()), anisotropy = q.GetProperty("an").GetDouble(), generateMipmaps = t.levels > 1 }; }
        else t.tex.data = v; t.tex.needsUpdate = true;
    }
    public Action<DataArrayTexture, List<(int level, int layer, byte[] data)>> FillArray; Action again; // sets target, viewport and scissor of the frame once more

    // ---- filling a target with what the browser had in it
    readonly BufferGeometry tri = new BufferGeometry(); readonly Dictionary<string, (GpuProgram, RawShaderMaterial)> fill = new Dictionary<string, (GpuProgram, RawShaderMaterial)>(); readonly DrawCall dc = new DrawCall { inputs = new VertexInput[32] };
    public static readonly string FillVs = "precision highp float; void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(p*2.-1.,0.,1.);}\n";
    public static string FillFs(int n, bool depth) => "precision highp float; precision highp sampler2D; uniform sampler2D " + string.Join(",", Enumerable.Range(0, Math.Max(1, n)).Select(i => "t" + i)) + "; " + (depth ? "uniform sampler2D z; " : "") + string.Concat(Enumerable.Range(0, n).Select(i => "layout(location=" + i + ") out vec4 o" + i + "; ")) + "void main(){ivec2 c=ivec2(gl_FragCoord.xy); " + string.Concat(Enumerable.Range(0, n).Select(i => "o" + i + "=texelFetch(t" + i + ",c,0); ")) + (depth ? "gl_FragDepth=texelFetch(z,c,0).r; " : "") + "}\n";
    void Fill(RenderTarget t, int layer, Array[] c, int[] comps, float[] z)
    {
        string k = c.Length + (z != null ? "z" : ""); if (!fill.TryGetValue(k, out var g)) { string vs = FillVs, fs = FillFs(c.Length, z != null); var p = new GpuProgram { vs = vs, fs = fs, key = vs + "\u0001" + fs, inputs = new string[0] }; gpu.Prepare(p); g = (p, new RawShaderMaterial(new MatOpts { vertexShader = vs, fragmentShader = fs })); fill[k] = g; } var l = new List<Texture>();
        for (int i = 0; i < c.Length; i++) { var x = new DataTexture(c[i], t.width, t.height, comps[i] == 4 ? 1023 : comps[i] == 2 ? 1030 : 1028, c[i] is byte[] ? 1009 : 1015); x.needsUpdate = true; l.Add(x); g.Item2.uniforms.set("t" + i, new Uniform<Texture>(x)); } if (z != null) { var x = new DataTexture(z, t.width, t.height, 1028, 1015); x.needsUpdate = true; l.Add(x); g.Item2.uniforms.set("z", new Uniform<Texture>(x)); }
        gpu.SetTarget(t, layer); gpu.Viewport(0, 0, t.width, t.height); gpu.Scissor(false, 0, 0, 0, 0); dc.material = g.Item2; dc.program = g.Item1; dc.mesh = progs.Values.First().mesh; dc.camera = progs.Values.First().cam; dc.geometry = tri; dc.inputCount = 0; dc.index = null; dc.first = 0; dc.count = 3; dc.instances = 0; dc.blend = false; dc.depthTest = z != null; dc.depthFunc = THREE.AlwaysDepth; dc.depthWrite = z != null; dc.colorWrite = c.Length > 0; dc.side = THREE.DoubleSide; if (!gpu.Building(g.Item1)) gpu.Draw(dc); foreach (var x in l) x.dispose(); foreach (var x in l) gpu.Free(x);
    }
    void Restore(RenderTarget t, Func<T, JsonElement> from, bool onlyDepth = false)
    {
        var c = onlyDepth ? new T[0] : tex.Values.Where(x => x.rt == t && !(x.tex is DepthTexture)).OrderBy(x => x.slot).ToArray(); var z = tex.Values.FirstOrDefault(x => x.rt == t && x.tex is DepthTexture); for (int layer = 0; layer < Math.Max(1, t.depth); layer++) { var a = c.Select(x => { var r = from(x)[layer]; return x.f.EndsWith("8") ? (Array)Bytes(r) : Floats(r); }).ToArray(); Fill(t, layer, a, c.Select(x => x.comps).ToArray(), layer == 0 && z != null ? Floats(from(z)[0]) : null); } foreach (var x in c) if (x.levels > 1) gpu.Mipmaps(x.tex);
    }

    // ---- draws
    GpuArray Store(B b, int type) { string k = type.ToString(); if (b.stores.TryGetValue(k, out var s)) return s; Array a; int n = b.bytes.Length; switch (type) { case 0x1406: a = new float[n / 4]; break; case 0x1405: a = new uint[n / 4]; break; case 0x1403: a = new ushort[n / 2]; break; case 0x1401: a = new byte[n]; break; case 0x1400: a = new sbyte[n]; break; default: throw new Exception("numbers 0x" + type.ToString("x")); } Buffer.BlockCopy(b.bytes, 0, a, 0, Buffer.ByteLength(a)); s = new InterleavedBuffer(a, 1); return b.stores[k] = s; }
    static int SizeOf(int type) => type == 0x1406 || type == 0x1405 ? 4 : type == 0x1403 || type == 0x1402 ? 2 : 1;
    BufferAttribute At(int id, int size, int type, bool norm, int stride, int off, int div)
    {
        var b = bufs[id]; string k = size + "," + type + "," + norm + "," + stride + "," + off + "," + div; if (b.ats.TryGetValue(k, out var a)) return a; int s = SizeOf(type); if (stride == 0) stride = size * s; if (stride == size * s && off == 0) { var st = Store(b, type); if (b.stores[type.ToString()] is InterleavedBuffer && b.ats.Count == 0) { a = new BufferAttribute(st.array, size, norm) { divisor = div }; b.stores[type.ToString()] = a; return b.ats[k] = a; } }
        string ik = type + "/" + stride; if (!b.stores.TryGetValue(ik, out var q)) { q = new InterleavedBuffer(Store(b, type).array, stride / s) { divisor = div, usage = THREE.DynamicDrawUsage }; b.stores[ik] = q; } a = new InterleavedBufferAttribute((InterleavedBuffer)q, size, off / s, norm); a.divisor = div; return b.ats[k] = a;
    }
    static object Val(JsonElement v) { if (v.ValueKind == JsonValueKind.Number) return v.GetDouble(); return v.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Null ? double.NaN : x.GetDouble()).ToArray(); }
    static Uniform Make(int type, int n, JsonElement v)
    {   // the kinds of objects the game itself uses
        object o = Val(v); if (o is double d) return type == 0x1404 ? new Uniform<int>((int)d) : type == 0x8B56 ? (Uniform)new Uniform<bool>(d != 0) : new Uniform<double>(d); var a = (double[])o; int c = type switch { 0x1406 => 1, 0x8B50 => 2, 0x8B51 => 3, 0x8B52 => 4, 0x8B5C => 16, 0x1404 => 1, 0x8B53 => 2, 0x8B54 => 3, 0x8B55 => 4, _ => throw new Exception("uniform type 0x" + type.ToString("x")) };
        object One(int i) { switch (c) { case 2: return new Vector2(a[i], a[i + 1]); case 3: return new Vector3(a[i], a[i + 1], a[i + 2]); case 4: return new Vector4(a[i], a[i + 1], a[i + 2], a[i + 3]); case 16: { var m = new Matrix4(); Array.Copy(a, i, m.elements, 0, 16); return m; } } throw new Exception(); }
        if (n == 1 && c > 1) { var x = One(0); return x is Vector2 q ? new Uniform<Vector2>(q) : x is Vector3 w ? new Uniform<Vector3>(w) : x is Vector4 e ? (Uniform)new Uniform<Vector4>(e) : new Uniform<Matrix4>((Matrix4)x); }
        if (c == 1) return new Uniform<Arr<double>>(new Arr<double>(a)); if (c == 3) return new Uniform<float[]>(a.Select(x => (float)x).ToArray()); if (c == 4) return new Uniform<Arr<Vector4>>(new Arr<Vector4>(Enumerable.Range(0, n).Select(i => (Vector4)One(i * 4)).ToArray())); if (c == 16) return new Uniform<Matrix4[]>(Enumerable.Range(0, n).Select(i => (Matrix4)One(i * 16)).ToArray()); return new Uniform<double[]>(a);
    }
    static void Copy(Uniform from, Uniform to) { if (from is Uniform<double> a) ((Uniform<double>)to).value = a.value; else if (from is Uniform<int> b) ((Uniform<int>)to).value = b.value; else if (from is Uniform<bool> c) ((Uniform<bool>)to).value = c.value; else if (from is Uniform<Vector2> d) ((Uniform<Vector2>)to).value.copy(d.value); else if (from is Uniform<Vector3> e) ((Uniform<Vector3>)to).value.copy(e.value); else if (from is Uniform<Vector4> f) ((Uniform<Vector4>)to).value.copy(f.value); else if (from is Uniform<Matrix4> g) ((Uniform<Matrix4>)to).value.copy(g.value); else if (from is Uniform<Arr<double>> h) ((Uniform<Arr<double>>)to).value = h.value; else if (from is Uniform<float[]> i) ((Uniform<float[]>)to).value = i.value; else if (from is Uniform<Arr<Vector4>> k) ((Uniform<Arr<Vector4>>)to).value = k.value; else if (from is Uniform<Matrix4[]> l) ((Uniform<Matrix4[]>)to).value = l.value; else ((Uniform<double[]>)to).value = ((Uniform<double[]>)from).value; }
    void Draw(JsonElement o)
    {
        var g = progs[o.GetProperty("p").GetInt32()]; foreach (var u in o.GetProperty("u").EnumerateObject()) { var n = Make(u.Value[0].GetInt32(), u.Value[1].GetInt32(), u.Value[2]); if (u.Name == "modelMatrix") g.mesh.matrixWorld.copy((Matrix4)n.Raw); else if (u.Name == "viewMatrix") g.cam.matrixWorldInverse.copy((Matrix4)n.Raw); else if (u.Name == "projectionMatrix") g.cam.projectionMatrix.copy((Matrix4)n.Raw); else if (g.u.TryGetValue(u.Name, out var old)) Copy(n, old); else g.u[u.Name] = n; }
        var st = o.GetProperty("st"); string key = st.GetRawText(); if (!g.mats.TryGetValue(key, out var m))
        {
            var b = st.GetProperty("b"); var q = new MatOpts { vertexShader = g.p.vs, fragmentShader = g.p.fs, blending = THREE.NoBlending }; if (b.ValueKind == JsonValueKind.Array) { int s = b[0].GetInt32(), t = b[1].GetInt32(), sa = b[2].GetInt32(), ta = b[3].GetInt32(); q.blendSrc = Fac(s); q.blendDst = Fac(t); q.transparent = true; q.blending = s == sa && t == ta ? THREE.CustomBlending : s == 0x302 && t == 0x303 && sa == 1 && ta == 0x303 ? THREE.NormalBlending : s == 0x302 && t == 1 && sa == 1 && ta == 1 ? THREE.AdditiveBlending : throw new Exception("blending " + key); }
            int cull = st.GetProperty("cull").GetInt32(); q.side = cull == 0 ? THREE.DoubleSide : cull == 0x405 ? THREE.FrontSide : THREE.BackSide; int z = st.GetProperty("z").GetInt32(); q.depthTest = z != 0; q.depthFunc = z != 0 ? Fun(z) : 3; q.depthWrite = st.GetProperty("zw").GetInt32() != 0; q.colorWrite = st.GetProperty("cm").GetInt32() != 0; if (st.GetProperty("ff").GetInt32() != 0x901) throw new Exception("front face"); m = new RawShaderMaterial(q); m.gpu = g.p; g.mats[key] = m;
        }
        foreach (var u in g.u) if (m.uniforms.get(u.Key) != u.Value) m.uniforms.set(u.Key, u.Value); foreach (var u in o.GetProperty("tx").EnumerateObject()) { int id = u.Value.GetInt32(); var t = id == 0 ? null : tex[id]; if (t != null && t.tex == null) Load(t, t.first); var x = m.uniforms.get(u.Name) as Uniform<Texture>; if (x == null) m.uniforms.set(u.Name, new Uniform<Texture>(t?.tex)); else x.value = t?.tex; }
        var d = dc; d.material = m; d.program = g.p; d.mesh = g.mesh; d.camera = g.cam; d.geometry = g.mesh.geometry; d.inputCount = 0; foreach (var name in g.p.inputs)
        {
            var i = new VertexInput { name = name, w = 1 }; foreach (var a in o.GetProperty("at").EnumerateArray()) if (a[0].GetString() == name) { int id = a[1].GetInt32(); if (id == 0) { var v = a[2]; i.x = v[0].GetSingle(); i.y = v[1].GetSingle(); i.z = v[2].GetSingle(); i.w = v[3].GetSingle(); } else i.at = At(id, a[2].GetInt32(), a[3].GetInt32(), a[4].GetInt32() != 0, a[5].GetInt32(), a[6].GetInt32(), a[7].GetInt32()); } d.inputs[d.inputCount++] = i;
        }
        var ix = o.GetProperty("ix"); d.first = o.GetProperty("first").GetInt32(); if (ix.ValueKind == JsonValueKind.Array) { int ty = ix[1].GetInt32(); d.index = At(ix[0].GetInt32(), 1, ty, false, 0, 0, 0); d.first = ix[2].GetInt32() / SizeOf(ty); } else d.index = null; d.count = o.GetProperty("n").GetInt32(); d.instances = o.GetProperty("inst").GetInt32();
        d.blend = m.blending != THREE.NoBlending; d.src = m.blendSrc; d.dst = m.blendDst; d.depthTest = m.depthTest; d.depthFunc = m.depthFunc; d.depthWrite = m.depthWrite; d.colorWrite = m.colorWrite; d.side = m.side; if (o.GetProperty("m").GetInt32() != 4) throw new Exception("only triangles"); if (gpu.Building(g.p)) return; long b0 = GC.GetAllocatedBytesForCurrentThread(), t0 = System.Diagnostics.Stopwatch.GetTimestamp(); gpu.Draw(d); ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; bytes += GC.GetAllocatedBytesForCurrentThread() - b0; draws++; lastProg = o.GetProperty("p").GetInt32();
    }
    int lastProg; public long ticks, bytes; public int draws; /// <summary>Without looking at the targets in between.</summary>
    public bool blind;

    // ---- the frame
    public void Run()
    {
        foreach (var t in targets.Values) Restore(t, x => x.first); RenderTarget cur = null; int layer = 0, n = 0; Action view = null; again = () => { gpu.SetTarget(cur, layer); view?.Invoke(); }; var used = new HashSet<int>(); gpu.BeginFrame(); foreach (var o in j.GetProperty("ops").EnumerateArray())
        {
            if (n++ >= upto) break; if (blind && o.GetProperty("op").GetString() == "check") continue; switch (o.GetProperty("op").GetString())
            {
                case "target": { int id = o.GetProperty("id").GetInt32(); cur = id == 0 ? null : targets[id]; layer = o.GetProperty("layer").GetInt32(); gpu.SetTarget(cur, layer); used.Clear(); break; }
                case "view": { view = () => { var v = o.GetProperty("vp"); gpu.Viewport(v[0].GetInt32(), v[1].GetInt32(), v[2].GetInt32(), v[3].GetInt32()); var s = o.GetProperty("sc"); if (s.ValueKind == JsonValueKind.Array) gpu.Scissor(true, s[0].GetInt32(), s[1].GetInt32(), s[2].GetInt32(), s[3].GetInt32()); else gpu.Scissor(false, 0, 0, 0, 0); }; view(); break; }
                case "clear": { int m = o.GetProperty("m").GetInt32(); var c = o.GetProperty("c"); gpu.Clear((m & 0x4000) != 0 && o.GetProperty("cm").GetInt32() != 0, c[0].GetSingle(), c[1].GetSingle(), c[2].GetSingle(), c[3].GetSingle(), (m & 0x100) != 0); break; }
                case "draw": Draw(o); used.Add(lastProg); break;
                case "buf": { var b = bufs[o.GetProperty("id").GetInt32()]; int at = o.GetProperty("at").GetInt32(); var v = Bytes(o.GetProperty("data")); v.CopyTo(b.bytes, at); foreach (var s in b.stores.Values.Distinct()) { int size = Buffer.ByteLength(s.array) / s.array.Length; Buffer.BlockCopy(v, 0, s.array, at, v.Length); s.addUpdateRange(at / size, v.Length / size); s.needsUpdate = true; } break; }
                case "tex": { var t = tex[o.GetProperty("id").GetInt32()]; if (t.tex != null) Load(t, o.GetProperty("data")); break; }
                case "blit": gpu.CopyDepth(targets[o.GetProperty("from").GetInt32()], targets[o.GetProperty("to").GetInt32()]); gpu.SetTarget(cur, layer); break;
                case "mips": { var t = tex[o.GetProperty("id").GetInt32()]; gpu.Mipmaps(t.tex); int l = 1; foreach (var r in o.GetProperty("c").EnumerateArray()) { if (l < 5) Compare("mip " + l + " of " + Name(t.rt), Math.Max(1, t.w >> l), Math.Max(1, t.h >> l), t.f, Values(r, t.f), Take(probe.Colour(t.rt, t.slot, 0, l), t.comps), t.comps); l++; } break; }
                case "check":
                    {
                        var t = targets[o.GetProperty("id").GetInt32()]; int la = o.GetProperty("layer").GetInt32(), i = 0; string where = "#" + (n - 1) + " " + Name(t) + (used.Count > 0 ? " by " + string.Join(",", used) : "");
                        foreach (var r in o.GetProperty("c").EnumerateArray()) { var x = tex.Values.First(q => q.rt == t && q.slot == i && !(q.tex is DepthTexture)); Compare(where + (i > 0 ? " [" + i + "]" : ""), x.w, x.h, x.f, Values(r, x.f), Take(probe.Colour(t, i, la, 0), x.comps), x.comps); i++; }
                        var z = o.GetProperty("d"); if (z.ValueKind == JsonValueKind.Array) { var x = tex.Values.First(q => q.rt == t && q.tex is DepthTexture); Compare(where + " depth", x.w, x.h, "depth", Floats(z), probe.Depth(t), 1); } if (isolate) Restore(t, x => { var c = o.GetProperty("c"); return x.tex is DepthTexture ? Wrapped(z) : c.GetArrayLength() == 0 ? default : Layered(c[x.slot], la, x, t); }, o.GetProperty("c").GetArrayLength() == 0); break;
                    }
                default: throw new Exception(o.GetProperty("op").GetString());
            }
        }
        gpu.EndFrame(); if (upto == int.MaxValue) { var a = Values(j.GetProperty("screen"), "rgba8"); var b = probe.Screen(W, H).Select(x => x / 255f).ToArray(); Compare("SCREEN", W, H, "rgba8", a, b, 4); }
    }
    static JsonElement Wrapped(JsonElement r) => JsonDocument.Parse("[" + r.GetRawText() + "]").RootElement; JsonElement Layered(JsonElement r, int layer, T x, RenderTarget t) { if (t.depth <= 1) return Wrapped(r); var l = Enumerable.Range(0, t.depth).Select(i => i == layer ? r.GetRawText() : x.first[i].GetRawText()); return JsonDocument.Parse("[" + string.Join(",", l) + "]").RootElement; }
    string Name(RenderTarget t) => t == null ? "screen" : t.width + "x" + t.height + (t.depth > 1 ? "x" + t.depth : "") + " t" + targets.First(x => x.Value == t).Key; static float[] Take(float[] v, int n) { if (n == 4) return v; var o = new float[v.Length / 4 * n]; for (int i = 0, k = 0; i < v.Length; i += 4) for (int c = 0; c < n; c++) o[k++] = v[i + c]; return o; }
    int shots;
    void Compare(string what, int w, int h, string f, float[] a, float[] b, int n)
    {
        if (a.Length != b.Length) { Out(what + ": SIZE " + a.Length + " " + b.Length); bad++; return; } double sum = 0, max = 0, bias = 0; long off = 0; int at = -1; bool z = f == "depth"; for (int i = 0; i < a.Length; i++) { double x = a[i], y = b[i]; if (double.IsNaN(x) || double.IsNaN(y)) { if (double.IsNaN(x) != double.IsNaN(y)) { off++; max = 9; at = i; } continue; } double e = z ? Math.Abs(x - y) * 20 : f.EndsWith("8") ? Math.Abs(x - y) : Math.Abs(x / (1 + Math.Abs(x)) - y / (1 + Math.Abs(y))); bias += e * Math.Sign(y - x); sum += e; if (e > max) { max = e; at = i; } if (e > 0.02) off++; }
        double mean = sum / a.Length, part = 100.0 * off / a.Length; worst = Math.Max(worst, mean); if (mean > 0.004 || part > 1) bad++; if (!quiet || mean > 0.004) Out($"{what,-44} {f,-8} mean {mean:0.000000}  bias {bias / a.Length:0.00000}  max {max:0.0000}  over 0.02: {part:0.000}%" + (max > 0.02 && at >= 0 ? $"  at {at / n % w},{at / n / w}.{at % n}: {a[at]:0.#####} / {b[at]:0.#####}" : ""));
        if (pngDir != null && (only == null || what.Contains(only)) && w * h > 64) { byte[] P(float[] v) { var o = new byte[w * h * 4]; float lo = 0, hi = 1; if (z) { lo = 1; hi = 0; foreach (var q in v) { lo = Math.Min(lo, q); hi = Math.Max(hi, q); } } for (int i = 0; i < w * h; i++) for (int c = 0; c < 4; c++) { float q = c < 3 ? v[i * n + Math.Min(c, n - 1)] : 1; if (n == 2 && c == 2) q = 0; if (z) q = (q - lo) / Math.Max(1e-6f, hi - lo); else if (!f.EndsWith("8")) q = c < 3 ? (float)Math.Pow(Math.Max(0, q) / (1 + Math.Max(0, q)), 1 / 2.2) : q; o[i * 4 + c] = (byte)Math.Max(0, Math.Min(255, q * 255 + 0.5f)); } return o; }
            var A = P(a); var B = P(b); var D = new byte[w * h * 4 * 3]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int c = 0; c < 4; c++) { byte p = A[(y * w + x) * 4 + c], q = B[(y * w + x) * 4 + c]; D[(y * w * 3 + x) * 4 + c] = p; D[(y * w * 3 + w + x) * 4 + c] = q; D[(y * w * 3 + 2 * w + x) * 4 + c] = c == 3 ? (byte)255 : (byte)Math.Min(255, Math.Abs(p - q) * 8); } var file = Path.Combine(pngDir, (shots++).ToString("00") + "_" + string.Concat(what.Select(c => char.IsLetterOrDigit(c) ? c : '_')) + ".png"); if (w <= 2048) Pngs(file, w * 3, h, D); }
    }
    public Action<string, int, int, byte[]> Pngs = (f, w, h, d) => GpuGles.Png(f, w, h, d, false);
}
