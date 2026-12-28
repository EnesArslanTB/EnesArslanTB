// A small stand-in for UnityEngine that really draws, through Direct3D 11. It has just the members the game's Unity side uses, behaves like Unity on Direct3D
// (reversed depth, front faces turned round in targets, property blocks copied when a draw is recorded, everything else read when the commands run) and is strict:
// whatever Unity would ignore, skip or only complain about stops the run or is counted in Sim.Complaints.
using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Security.Cryptography; using System.Text; using System.Text.RegularExpressions;
using UnityEngine; using UnityEngine.Experimental.Rendering; using UnityEngine.Rendering;

/// <summary>How the simulated machine behaves and what happened.</summary>
public static class Sim
{
    public static bool ReversedZ = true, FlipWinding = true, TurnView, TurnCut, TurnRead, NoAsyncRead, ConvertClear, GammaArrays, StrictCompare; public static string Resources = "Resources", Persistent = "/tmp"; public static readonly List<string> Complaints = new List<string>(), Logged = new List<string>(); public static int Draws, Executed; public static HashSet<GraphicsFormat> Missing = new HashSet<GraphicsFormat>(); public static int ReadDelay = 2; public static bool Hollow, Quiet; // the first unseen draws set no values
    public static void Complain(string s) { if (!Complaints.Contains(s)) { Complaints.Add(s); Console.WriteLine("!! " + s); } }
    public static readonly Queue<(int at, Action a)> later = new Queue<(int, Action)>(); public static int Frame;
    /// <summary>What happens between two frames: read-backs arrive, thrown away objects go.</summary>
    public static void NextFrame() { Frame++; while (later.Count > 0 && later.Peek().at <= Frame) later.Dequeue().a(); foreach (var o in UnityEngine.Object.doomed.ToArray()) UnityEngine.Object.DestroyImmediate(o); UnityEngine.Object.doomed.Clear(); }
}

namespace Unity.Collections { public struct NativeArray<T> where T : struct { internal T[] a; public T[] ToArray() => (T[])a.Clone(); public int Length => a.Length; } }

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public sealed class HideInInspector : Attribute { } [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { } [AttributeUsage(AttributeTargets.Class)] public sealed class RequireComponent : Attribute { public RequireComponent(Type t) { } } [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } } [AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int s) { } }
    public class Object
    {
        internal static readonly HashSet<Object> living = new HashSet<Object>(); internal static readonly HashSet<Object> doomed = new HashSet<Object>(); internal bool gone; public string name { get; set; } = ""; public HideFlags hideFlags { get; set; } public static int Alive => living.Count; public static IEnumerable<Object> All => living;
        protected Object() { living.Add(this); } internal virtual void Release_() { }
        public static void DestroyImmediate(Object o) { if (o is null) return; if (o.gone) return; if (o is RenderTexture r && RenderTexture.active == r) Sim.Complain("a render texture is destroyed while it is active: " + r.name); o.gone = true; living.Remove(o); doomed.Remove(o); o.Release_(); }
        public static void Destroy(Object o) { if (o is null || o.gone) return; if (!Application.isPlaying) Sim.Complain("Destroy outside of play mode"); doomed.Add(o); }
        public static bool operator ==(Object a, Object b) { bool x = a is null || a.gone, y = b is null || b.gone; return x || y ? x && y : ReferenceEquals(a, b); } public static bool operator !=(Object a, Object b) => !(a == b); public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        internal void Here() { if (gone) throw new Exception("MissingReferenceException: " + GetType().Name + " " + name + " has been destroyed"); }
    }
    public static class Debug { static void P(string k, object s) { Sim.Logged.Add(k + s); Console.WriteLine(k + s); } public static void Log(object s) => P("  log: ", s); public static void LogWarning(object s) => P("  WARNING: ", s); public static void LogError(object s) => P("  ERROR: ", s); public static void LogException(Exception e) => P("  EXCEPTION: ", e); }
    public static class Application { public static string unityVersion => "6000.7.1f1"; public static string persistentDataPath => Sim.Persistent; public static bool isPlaying = true; }
    public static class SystemInfo { public static bool usesReversedZBuffer => Sim.ReversedZ; public static GraphicsDeviceType graphicsDeviceType => GraphicsDeviceType.Direct3D11; public static string graphicsDeviceName => "simulated"; public static bool supportsAsyncGPUReadback => !Sim.NoAsyncRead; public static bool IsFormatSupported(GraphicsFormat f, GraphicsFormatUsage u) => !Sim.Missing.Contains(f); }
    public static class Mathf { public static float HalfToFloat(ushort v) => (float)BitConverter.UInt16BitsToHalf(v); public static ushort FloatToHalf(float v) => BitConverter.HalfToUInt16Bits((Half)v); public static int Max(int a, int b) => Math.Max(a, b); }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color clear => default; public static Color black => new Color(0, 0, 0, 1); }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }
    public struct Matrix4x4 { public static Matrix4x4 identity => default; }
    public class TextAsset : Object { public string text; }
    public static class Resources
    {
        static readonly Dictionary<string, Object> all = new Dictionary<string, Object>(); public static void Forget() => all.Clear();
        public static T Load<T>(string path) where T : Object
        {
            if (all.TryGetValue(path, out var o)) return o as T; string f = Path.Combine(Sim.Resources, path); if (typeof(T) == typeof(TextAsset)) { if (!File.Exists(f + ".txt")) return null; o = new TextAsset { text = File.ReadAllText(f + ".txt"), name = path }; } else if (typeof(T) == typeof(Shader)) { if (!File.Exists(f + ".shader")) return null; o = new Shader(f + ".shader"); } else throw new Exception("Resources.Load of " + typeof(T)); all[path] = o; return (T)o;
        }
    }

    public sealed class Shader : Object
    {
        internal sealed class Stage { public byte[] code; public Reflected info; public IntPtr obj; } internal sealed class Variant { public Stage vs, ps; public IntPtr layout; }
        internal sealed class Pass { public string cull = "Back", zwrite = "On", ztest = "LEqual", src = "One", dst = "Zero", srcA, dstA, mask = "RGBA", code, vert, frag; public string[] keywords = new string[0]; public readonly Dictionary<string, Variant> variants = new Dictionary<string, Variant>(); }
        internal readonly List<Pass> passes = new List<Pass>(); internal readonly Dictionary<string, float> floats = new Dictionary<string, float>(); internal readonly HashSet<string> textures = new HashSet<string>(); public readonly string file; public bool isSupported => true;
        static readonly Dictionary<string, int> ids = new Dictionary<string, int>(); internal static readonly List<string> names = new List<string>(); public static int PropertyToID(string s) { if (!ids.TryGetValue(s, out var i)) { ids[s] = i = names.Count; names.Add(s); } return i; } public static Shader Find(string s) => null;
        const string Lib = "/tmp/claude-0/s/501060920150/scratchpad/gpu/"; static readonly string Cache = Lib + "sim/cache/";
        public Shader(string file)
        {
            this.file = file; string s = File.ReadAllText(file); name = Regex.Match(s, "Shader \"([^\"]+)\"").Groups[1].Value; string inc = ""; s = Regex.Replace(s, @"HLSLINCLUDE(.*?)ENDHLSL", m => { inc += m.Groups[1].Value; return ""; }, RegexOptions.Singleline);
            foreach (Match m in Regex.Matches(s, @"\[HideInInspector\]\s+(\w+)\s*\(""[^""]*"",\s*(\w+)\)\s*=\s*([-\d.]+|""\w*"")")) if (m.Groups[2].Value == "Float") floats[m.Groups[1].Value] = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture); else if (m.Groups[2].Value == "2D") textures.Add(m.Groups[1].Value); else throw new Exception("property " + m.Value);
            foreach (Match m in Regex.Matches(s, @"\bPass\b(.*?)HLSLPROGRAM(.*?)ENDHLSL", RegexOptions.Singleline))
            {
                string st = Regex.Replace(m.Groups[1].Value, "//[^\n]*", ""), code = m.Groups[2].Value; var p = new Pass(); string G(string k, string old) { var x = Regex.Match(st, @"\b" + k + @"\s+(\[\w+\]|\w+)"); return x.Success ? x.Groups[1].Value : old; } p.cull = G("Cull", p.cull); p.zwrite = G("ZWrite", p.zwrite); p.ztest = G("ZTest", p.ztest); p.mask = G("ColorMask", p.mask);
                var b = Regex.Match(st, @"\bBlend\s+(\[?\w+\]?)\s+(\[?\w+\]?)(?:\s*,\s*(\[?\w+\]?)\s+(\[?\w+\]?))?"); if (b.Success) { p.src = b.Groups[1].Value; p.dst = b.Groups[2].Value; p.srcA = b.Groups[3].Success && b.Groups[3].Length > 0 ? b.Groups[3].Value : p.src; p.dstA = b.Groups[4].Success && b.Groups[4].Length > 0 ? b.Groups[4].Value : p.dst; } else { p.srcA = p.src; p.dstA = p.dst; }
                if (!Regex.IsMatch(code, @"#pragma target 5\.0")) throw new Exception(file + ": no target 5.0"); p.vert = Regex.Match(code, @"#pragma vertex (\w+)").Groups[1].Value; p.frag = Regex.Match(code, @"#pragma fragment (\w+)").Groups[1].Value; var kw = Regex.Match(code, @"#pragma multi_compile_local _ (\w+)"); if (kw.Success) p.keywords = new[] { kw.Groups[1].Value }; p.code = inc + "\n" + Regex.Replace(code, @"#pragma (target|vertex|fragment|multi_compile_local|editor_sync_compilation)[^\n]*", ""); passes.Add(p);
            }
            if (passes.Count == 0) throw new Exception(file + ": no pass");
        }
        static string Source(Pass p, string kw) => "#define SHADER_API_D3D11 1\n" + (kw.Length > 0 ? "#define " + kw + " 1\n" : "") + "#line 1\n" + p.code; static string Hash(string s) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
        /// <summary>Compiles everything these files hold that has not been compiled before, with the real FXC, several at once.</summary>
        public static void Prepare(IEnumerable<string> files)
        {
            Directory.CreateDirectory(Cache); var list = new List<string>(); foreach (var f in files) { var s = new Shader(f); foreach (var p in s.passes) foreach (var kw in new[] { "" }.Concat(p.keywords)) { string src = Source(p, kw), h = Hash(src); foreach (var (e, t) in new[] { (p.vert, "vs_5_0"), (p.frag, "ps_5_0") }) { string o = Cache + h + "_" + e + ".cso"; if (File.Exists(o)) continue; File.WriteAllText(Cache + h + ".hlsl", src); list.Add(Cache + h + ".hlsl|" + e + "|" + t + "|" + o + "|9000"); } } DestroyImmediate(s); }
            if (list.Count == 0) return; Console.WriteLine("compiling " + list.Count + " stages"); File.WriteAllLines(Cache + "list.txt", list.Distinct()); var q = Process.Start(new ProcessStartInfo("bash", Lib + "tools/fxcb.sh " + Cache + "list.txt 3") { RedirectStandardOutput = true }); string r = q.StandardOutput.ReadToEnd(); q.WaitForExit(); foreach (var l in r.Split('\n')) if (l.StartsWith("FAIL") || l.Contains("error")) Console.WriteLine(l);
        }
        internal Variant Get(int pass, HashSet<string> on)
        {
            if (pass >= passes.Count) throw new Exception("no pass " + pass + " in " + name); var p = passes[pass]; string kw = string.Join(" ", p.keywords.Where(on.Contains)); if (p.variants.TryGetValue(kw, out var v)) return v; string h = Hash(Source(p, kw)); Stage S(string e, bool ps) { string f = Cache + h + "_" + e + ".cso"; if (!File.Exists(f)) { Prepare(new[] { file }); if (!File.Exists(f)) throw new Exception("shader error in " + name + " " + e + " " + kw); } var b = File.ReadAllBytes(f); return new Stage { code = b, info = new Reflected(b), obj = ps ? Dx.Ps(b) : Dx.Vs(b) }; }
            v = new Variant { vs = S(p.vert, false), ps = S(p.frag, true) }; return p.variants[kw] = v;
        }
    }

    /// <summary>Values by name, as a material or a property block holds them.</summary>
    public class Sheet_
    {
        internal readonly Dictionary<int, object> v = new Dictionary<int, object>(); readonly Dictionary<int, int> sizes = new Dictionary<int, int>();
        internal void Set(int id, object o) { if (id < 0 || id >= Shader.names.Count) throw new Exception("unknown property id " + id); v[id] = o; }
        internal void Floats(int id, float x) => Set(id, new[] { x }); internal void Vec(int id, Vector4 a) => Set(id, new[] { a.x, a.y, a.z, a.w }); internal void Vecs(int id, Vector4[] a) { if (a.Length == 0) throw new Exception("empty array"); if (sizes.TryGetValue(id, out var n) && n < a.Length) Sim.Complain("array " + Shader.names[id] + " grows from " + n + " to " + a.Length + "; Unity would cut it off"); else sizes[id] = n == 0 ? a.Length : n; Set(id, a.SelectMany(q => new[] { q.x, q.y, q.z, q.w }).ToArray()); }
        internal Dictionary<int, object> Copy() => v.ToDictionary(x => x.Key, x => x.Value);
    }
    public sealed class MaterialPropertyBlock
    {
        internal readonly Sheet_ s = new Sheet_(); public void SetFloat(int id, float x) => s.Floats(id, x); public void SetVector(int id, Vector4 a) => s.Vec(id, a); public void SetVectorArray(int id, Vector4[] a) => s.Vecs(id, a); public void SetTexture(int id, Texture t) { if (t == null) throw new ArgumentNullException("value", "MaterialPropertyBlock.SetTexture"); s.Set(id, t); } public void SetBuffer(int id, GraphicsBuffer b) { if (b == null) throw new ArgumentNullException("value"); s.Set(id, b); } public void Clear() => s.v.Clear();
    }
    public sealed class Material : Object
    {
        internal readonly Sheet_ s = new Sheet_(); internal readonly HashSet<string> on = new HashSet<string>(); public Shader shader; public Material(Shader s) { if (s == null) throw new ArgumentNullException("shader"); shader = s; foreach (var f in s.floats) this.s.Floats(Shader.PropertyToID(f.Key), f.Value); }
        public Material(Material m) : this(m.shader) { m.Here(); foreach (var x in m.s.v) s.v[x.Key] = x.Value; foreach (var k in m.on) on.Add(k); }
        public void SetFloat(string n, float x) => SetFloat(Shader.PropertyToID(n), x); public void SetFloat(int id, float x) { Here(); s.Floats(id, x); } public void SetVector(int id, Vector4 a) { Here(); s.Vec(id, a); } public void SetTexture(int id, Texture t) { Here(); if (t == null) s.v.Remove(id); else s.Set(id, t); } public void EnableKeyword(string k) { Here(); if (!shader.passes.Any(p => p.keywords.Contains(k))) Sim.Complain("shader " + shader.name + " has no keyword " + k); on.Add(k); }
    }

    public abstract class Texture : Object
    {
        internal IntPtr res, srv; internal int mips = 1; internal GraphicsFormat gf; public int width { get; protected set; } public int height { get; protected set; } public TextureDimension dimension { get; protected set; } public FilterMode filterMode { get; set; } = FilterMode.Bilinear; public TextureWrapMode wrapModeU { get; set; } = TextureWrapMode.Clamp; public TextureWrapMode wrapModeV { get; set; } = TextureWrapMode.Clamp; public TextureWrapMode wrapModeW { get; set; } = TextureWrapMode.Clamp; public TextureWrapMode wrapMode { set { wrapModeU = wrapModeV = wrapModeW = value; } get => wrapModeU; } public int anisoLevel { get; set; } = 1; public float mipMapBias { get; set; } public int mipmapCount => mips; public GraphicsFormat graphicsFormat => gf;
        internal static (int fmt, int bpp) Dxgi(GraphicsFormat f) => f switch { GraphicsFormat.R8_UNorm => (61, 1), GraphicsFormat.R8G8_UNorm => (49, 2), GraphicsFormat.R8G8B8A8_UNorm => (28, 4), GraphicsFormat.R8G8B8A8_SRGB => (Sim.GammaArrays ? 28 : 29, 4), GraphicsFormat.R16_SFloat => (54, 2), GraphicsFormat.R16G16_SFloat => (34, 4), GraphicsFormat.R16G16B16A16_SFloat => (10, 8), GraphicsFormat.R32_SFloat => (41, 4), GraphicsFormat.R32G32_SFloat => (16, 8), GraphicsFormat.R32G32B32A32_SFloat => (2, 16), GraphicsFormat.RGBA_DXT5_UNorm => (77, 16), GraphicsFormat.RGBA_DXT5_SRGB => (Sim.GammaArrays ? 77 : 78, 16), GraphicsFormat.D32_SFloat => (39, 4), _ => throw new Exception("format " + f) };
        internal static bool Block(GraphicsFormat f) => f == GraphicsFormat.RGBA_DXT5_UNorm || f == GraphicsFormat.RGBA_DXT5_SRGB; internal override void Release_() { Dx.Free(ref srv); Dx.Free(ref res); }
        internal IntPtr Sampler(int cmp = 0) { int A(TextureWrapMode m) => m == TextureWrapMode.Repeat ? 1 : m == TextureWrapMode.Clamp ? 3 : m == TextureWrapMode.Mirror ? 2 : 5; bool an = filterMode != FilterMode.Point && anisoLevel > 1; return Dx.Sampler(an ? 85 : filterMode == FilterMode.Point ? 0 : filterMode == FilterMode.Bilinear ? 20 : 21, A(wrapModeU), A(wrapModeV), A(wrapModeW), an ? anisoLevel : 1, 1, mipMapBias, true); }
    }
    /// <summary>A texture whose numbers come from the program.</summary>
    public abstract class Filled_ : Texture
    {
        internal byte[][] data; protected int layers = 1; protected bool changed; protected int SizeOf(int m) { int w = Math.Max(1, width >> m), h = Math.Max(1, height >> m), d = dimension == TextureDimension.Tex3D ? Math.Max(1, layers >> m) : 1; return Block(gf) ? (w + 3) / 4 * ((h + 3) / 4) * 16 : w * h * d * Dxgi(gf).bpp; }
        protected void Make(int w, int h, int n, GraphicsFormat f, bool chain, TextureDimension dim) { if (w < 1 || h < 1 || n < 1 || w > 16384 || h > 16384) throw new Exception("texture size " + w + "x" + h + "x" + n); width = w; height = h; layers = n; gf = f; dimension = dim; wrapMode = TextureWrapMode.Repeat; if (chain) { int m = Math.Max(w, Math.Max(h, dim == TextureDimension.Tex3D ? n : 1)); while (m > 1) { m >>= 1; mips++; } } data = new byte[mips * (dim == TextureDimension.Tex2DArray ? n : 1)][]; }
        protected void Put<T>(T[] a, int m, int layer, int start) where T : struct { Here(); if (m < 0 || m >= mips) throw new Exception("mip " + m + " of " + mips); int n = SizeOf(m), size = Marshal.SizeOf<T>(); if ((a.Length - start) * size < n) throw new Exception("SetPixelData: " + (a.Length - start) * size + " bytes for " + n); if ((a.Length - start) * size > n && dimension != TextureDimension.Tex2DArray) Sim.Complain("SetPixelData got more than the step holds (" + name + " " + width + "x" + height + ", step " + m + ")"); var b = new byte[n]; Buffer.BlockCopy(a, start * size, b, 0, n); data[layer * mips + m] = b; }
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false)
        {
            Here(); if (updateMipmaps && mips > 1) throw new Exception("the simulation makes no smaller steps"); var (fmt, bpp) = Dxgi(gf); int n = dimension == TextureDimension.Tex2DArray ? layers : 1; if (res == IntPtr.Zero) { res = dimension == TextureDimension.Tex3D ? Dx.Tex3D(width, height, layers, mips, fmt, 8, false) : Dx.Tex2D(width, height, mips, n, fmt, 8, false); srv = Dx.Srv(res, fmt, dimension == TextureDimension.Tex3D ? 8 : dimension == TextureDimension.Tex2DArray ? 5 : 4, mips, n); }
            for (int l = 0; l < n; l++) for (int m = 0; m < mips; m++) { var d = data[l * mips + m]; if (d == null) { Sim.Complain("step " + m + " of layer " + l + " of " + name + " was never filled"); continue; } int w = Math.Max(1, width >> m), h = Math.Max(1, height >> m), row = Block(gf) ? (w + 3) / 4 * 16 : w * bpp; Dx.Update(res, l * mips + m, d, row, row * (Block(gf) ? (h + 3) / 4 : h)); }
        }
    }
    public sealed class Texture2D : Filled_
    {
        public Texture2D(int w, int h, GraphicsFormat f, TextureCreationFlags flags) { if (!SystemInfo.IsFormatSupported(f, GraphicsFormatUsage.Sample)) throw new Exception("UnityException: format " + f + " is not supported"); Make(w, h, 1, f, (flags & TextureCreationFlags.MipChain) != 0, TextureDimension.Tex2D); } public Texture2D(int w, int h, TextureFormat f, bool mipChain, bool linear) { if (f != TextureFormat.RGBA32) throw new Exception("format " + f); Make(w, h, 1, linear ? GraphicsFormat.R8G8B8A8_UNorm : GraphicsFormat.R8G8B8A8_SRGB, mipChain, TextureDimension.Tex2D); }
        public void SetPixelData<T>(T[] a, int mipLevel, int sourceDataStartIndex = 0) where T : struct => Put(a, mipLevel, 0, sourceDataStartIndex); public byte[] GetRawTextureData() => (byte[])data[0].Clone();
        public void ReadPixels(Rect r, int x, int y, bool recalculateMipMaps) { Here(); var a = RenderTexture.active; if (a == null) throw new Exception("ReadPixels without a target"); if (x != 0 || y != 0 || r.width != width || r.height != height) throw new Exception("ReadPixels of a part"); int at = Sim.TurnRead ? a.height - (int)r.y - height : (int)r.y; if (r.x < 0 || r.y < 0 || r.x + r.width > a.width || r.y + r.height > a.height) throw new Exception("ReadPixels out of bounds"); var b = AsyncGPUReadback.Bytes(a, 0, (int)r.x, at, 0, width, height); if (Sim.TurnRead) { var c = new byte[b.Length]; for (int i = 0; i < height; i++) Buffer.BlockCopy(b, i * width * 4, c, (height - 1 - i) * width * 4, width * 4); b = c; } data[0] = b; }
    }
    public sealed class Texture2DArray : Filled_ { public int depth => layers; public Texture2DArray(int w, int h, int n, GraphicsFormat f, TextureCreationFlags flags, int mipCount) : this(w, h, n, f, flags) { if (mipCount != mips) throw new Exception("mipCount " + mipCount + " of " + mips + " is not simulated"); } public Texture2DArray(int w, int h, int n, GraphicsFormat f, TextureCreationFlags flags) => Make(w, h, n, f, (flags & TextureCreationFlags.MipChain) != 0, TextureDimension.Tex2DArray); public void SetPixelData<T>(T[] a, int mipLevel, int element, int sourceDataStartIndex = 0) where T : struct => Put(a, mipLevel, element, sourceDataStartIndex); }
    public sealed class Texture3D : Filled_ { public int depth => layers; public Texture3D(int w, int h, int d, GraphicsFormat f, TextureCreationFlags flags) => Make(w, h, d, f, (flags & TextureCreationFlags.MipChain) != 0, TextureDimension.Tex3D); public void SetPixelData<T>(T[] a, int mipLevel, int sourceDataStartIndex = 0) where T : struct => Put(a, mipLevel, 0, sourceDataStartIndex); }

    public struct RenderTextureDescriptor
    {
        public int width, height, msaaSamples, volumeDepth, mipCount; public GraphicsFormat graphicsFormat, depthStencilFormat; public TextureDimension dimension; public ShadowSamplingMode shadowSamplingMode; public bool useMipMap, autoGenerateMips, sRGB;
        public RenderTextureDescriptor(int w, int h) : this(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { } public RenderTextureDescriptor(int w, int h, GraphicsFormat c, GraphicsFormat d) { this = default; width = w; height = h; msaaSamples = 1; volumeDepth = 1; mipCount = 1; graphicsFormat = c; depthStencilFormat = d; dimension = TextureDimension.Tex2D; shadowSamplingMode = ShadowSamplingMode.None; autoGenerateMips = true; }
    }
    public sealed class RenderTexture : Texture
    {
        internal RenderTextureDescriptor d; internal readonly Dictionary<(int, int), IntPtr> rtv = new Dictionary<(int, int), IntPtr>(); internal IntPtr dsv; static RenderTexture act; public static RenderTexture active { get => act; set { value?.Here(); act = value; } } public int volumeDepth => d.volumeDepth; public GraphicsFormat depthStencilFormat => d.depthStencilFormat; public bool IsDepth => d.graphicsFormat == GraphicsFormat.None;
        public RenderTexture(RenderTextureDescriptor d) { this.d = d; width = d.width; height = d.height; dimension = d.dimension; gf = IsDepth ? d.depthStencilFormat : d.graphicsFormat; mips = d.useMipMap ? d.mipCount : 1; if (d.useMipMap && d.autoGenerateMips) Sim.Complain("a target makes its smaller steps by itself"); if (d.dimension == TextureDimension.Tex3D && d.depthStencilFormat != GraphicsFormat.None) throw new Exception("3D target with depth"); if (!d.useMipMap && d.mipCount > 1) Sim.Complain("mipCount without useMipMap"); }
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f, RenderTextureReadWrite rw) : this(new RenderTextureDescriptor(w, h, f != RenderTextureFormat.ARGB32 ? throw new Exception("format " + f) : rw == RenderTextureReadWrite.sRGB && QualitySettings.activeColorSpace == ColorSpace.Linear ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { autoGenerateMips = false }) { if (depth != 0) throw new Exception("depth " + depth); }
        public bool Create()
        {
            Here(); if (res != IntPtr.Zero) return true; var (fmt, _) = Dxgi(gf); if (IsDepth) { res = Dx.Tex2D(width, height, 1, 1, fmt, 8 | 64, false); srv = Dx.Srv(res, 41, 4, 1, 1); dsv = Dx.Dsv(res, 40); return true; }
            if (d.depthStencilFormat != GraphicsFormat.None) throw new Exception("colour and depth in one target are not simulated"); if (dimension == TextureDimension.Tex3D) { res = Dx.Tex3D(width, height, volumeDepth, mips, fmt, 8 | 32, mips > 1); srv = Dx.Srv(res, fmt, 8, mips, 1); } else { res = Dx.Tex2D(width, height, mips, 1, fmt, 8 | 32, mips > 1); srv = Dx.Srv(res, fmt, 4, mips, 1); } return true;
        }
        internal IntPtr View(int mip, int slice) { Here(); if (res == IntPtr.Zero) throw new Exception("target " + name + " was not created"); if (mip >= mips || slice >= Math.Max(1, volumeDepth)) throw new Exception("no step " + mip + " / slice " + slice + " in " + name); if (!rtv.TryGetValue((mip, slice), out var v)) rtv[(mip, slice)] = v = Dx.Rtv(res, Dxgi(gf).fmt, dimension == TextureDimension.Tex3D, mip, slice); return v; }
        public void Release() { foreach (var k in rtv.Keys.ToArray()) { var p = rtv[k]; Dx.Free(ref p); } rtv.Clear(); Dx.Free(ref dsv); base.Release_(); } internal override void Release_() => Release();
    }

    public sealed partial class GraphicsBuffer
    {
        internal IntPtr b, srv; internal readonly bool raw, index; public int count { get; } public int stride { get; } internal bool gone; public static int Alive; internal byte[] shadow;
        public GraphicsBuffer(Target t, int count, int stride) { if (count <= 0 || stride <= 0 || (t == Target.Raw && stride % 4 != 0) || (t == Target.Index && stride != 2 && stride != 4)) throw new ArgumentException("GraphicsBuffer " + t + " " + count + " x " + stride); this.count = count; this.stride = stride; raw = t == Target.Raw; index = t == Target.Index; if (!raw && !index) throw new Exception("target " + t); int n = (count * stride + 3) / 4 * 4; b = Dx.NewBuffer(n, raw ? 8 : 2, raw); if (raw) srv = Dx.Srv(b, 39, 11, 1, n / 4); Alive++; }
        public unsafe void SetData(Array a, int from, int to, int n)
        {
            if (gone) throw new Exception("GraphicsBuffer was released"); int size = Buffer.ByteLength(a) / a.Length; if (n < 0 || from < 0 || to < 0 || from + n > a.Length || (to + (long)n) * size > (long)count * stride) throw new ArgumentOutOfRangeException("SetData " + from + " " + to + " " + n + " of " + a.Length + " into " + count + "x" + stride); if (raw && size != 4) Sim.Complain("SetData with elements of " + size + " bytes into a raw buffer"); if (n == 0) return; int at = to * size, len = n * size;
            var h = GCHandle.Alloc(a, GCHandleType.Pinned); try { if (index && ((at | len) & 3) != 0) { shadow ??= new byte[(count * stride + 3) / 4 * 4]; } if (shadow != null) { Marshal.Copy(h.AddrOfPinnedObject() + from * size, shadow, at, len); fixed (byte* p = shadow) Dx.UpdateBuffer(b, p, 0, shadow.Length); } else Dx.UpdateBuffer(b, (byte*)h.AddrOfPinnedObject() + from * size, at, len); } finally { h.Free(); }
        }
        public void Release() { if (gone) return; gone = true; Alive--; Dx.Free(ref srv); Dx.Free(ref b); } public void Dispose() => Release();
        ~GraphicsBuffer() { if (!gone) { gone = true; Sim.Complain("a GraphicsBuffer was left to the garbage collector"); } }
    }

    public static class Graphics
    {
        public static void ExecuteCommandBuffer(CommandBuffer c) { Sim.Executed++; c.Run(); RenderTexture.active = c.last; }
        static readonly int MainTex = Shader.PropertyToID("_MainTex"); static IntPtr quad; internal static RenderTexture Screen; // Screen: stands for the back buffer, first row = top
        public static void Blit(Texture from, RenderTexture to) => throw new Exception("plain Blit");
        public static unsafe void Blit(Texture from, RenderTexture to, Material m, int pass)
        {
            from.Here(); m.Here(); m.SetTexture(MainTex, from); bool turn = !(to is null); var t = to ?? Screen; if (t == null) throw new Exception("no screen"); if (quad == IntPtr.Zero) { var v = new float[] { 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, 0, 1, 1, 0, 1, 1, 1, 0, 0, 0, 1, 0, 0, 1, 1, 0, 1, 1, 1, 0, 1, 0, 1, 0, 1 }; fixed (float* p = v) quad = Dx.Buffer(v.Length * 4, 1, false, p); }
            Dx.Unbind(); Dx.Targets(new[] { t.View(0, 0) }, IntPtr.Zero); Dx.View(0, 0, t.width, t.height); Dx.Cut(0, 0, t.width, t.height); var s = new Sheet_(); float f = turn ? -1 : 1; // 0..1 to clip space; upside down when it goes to a texture, as Unity does it
            s.Set(Shader.PropertyToID("unity_ObjectToWorld"), new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 }); s.Set(Shader.PropertyToID("unity_MatrixVP"), new float[] { 2, 0, 0, 0, 0, 2 * f, 0, 0, 0, 0, 1, 0, -1, -f, 0, 1 }); var x = CommandBuffer.Apply(m, pass, s.v, turn, new RenderTexture[] { t }, null); if (x.layout == IntPtr.Zero) x.layout = Dx.QuadLayout(x.vs.code); Dx.DrawQuad(x.layout, quad); RenderTexture.active = to;
        }
    }

    // ---- what a component needs
    public class Behaviour : Object { public bool enabled = true; public bool isActiveAndEnabled => enabled; public Camera camera_; public T GetComponent<T>() where T : class => camera_ as T; } public class MonoBehaviour : Behaviour { public bool useGUILayout = true; GameObject go; public GameObject gameObject => go ??= new GameObject(this); }
    public sealed class GameObject { public readonly List<Behaviour> parts = new List<Behaviour>(); internal GameObject(Behaviour b) { parts.Add(b); } public T AddComponent<T>() where T : Behaviour, new() { var c = new T { camera_ = parts[0].camera_ }; parts.Add(c); typeof(T).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(c, null); return c; } }
    public static class Time { public static int frameCount => Sim.Frame; } public static class Screen { public static int width => Graphics.Screen.width; public static int height => Graphics.Screen.height; } public enum EventType { Layout, Repaint } public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit } public enum RenderTextureReadWrite { Default, Linear, sRGB }
    public sealed class Event { public static Event current = new Event(); public EventType type; }
    public static class GUI { public static int depth; public static Texture Drawn; public static Rect Where; public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alpha) { if (Event.current.type != EventType.Repaint) Sim.Complain("GUI draws outside of a repaint"); t.Here(); Drawn = t; Where = r; } }
    public class Camera : Behaviour { public int cullingMask = -1, pixelWidth = 320, pixelHeight = 180; public CameraClearFlags clearFlags; public Color backgroundColor; public bool allowHDR, allowMSAA; public DepthTextureMode depthTextureMode; public RenderingPath renderingPath; public RenderTexture targetTexture; }
    public static class QualitySettings { public static AnisotropicFiltering anisotropicFiltering = AnisotropicFiltering.ForceEnable; public static int globalTextureMipmapLimit = 1; public static ColorSpace activeColorSpace = ColorSpace.Linear; }
}

namespace UnityEngine.Rendering
{
    public struct ScriptableRenderContext { }
    public static class RenderPipelineManager { public static event Action<ScriptableRenderContext, List<Camera>> endContextRendering; public static void End(List<Camera> l) => endContextRendering?.Invoke(default, l); }
    public struct RenderTargetIdentifier { internal Texture t; public RenderTargetIdentifier(Texture t) { this.t = t; if (t is null) throw new Exception("RenderTargetIdentifier of null"); } }
    public struct AsyncGPUReadbackRequest { internal byte[] b; public bool hasError; public bool done => true; public void WaitForCompletion() { } public Unity.Collections.NativeArray<T> GetData<T>(int layer = 0) where T : struct { if (typeof(T) != typeof(byte)) throw new Exception("GetData " + typeof(T)); return new Unity.Collections.NativeArray<T> { a = (T[])(object)b }; } }
    public static class AsyncGPUReadback
    {
        public static AsyncGPUReadbackRequest Request(Texture t, int mip, GraphicsFormat f, Action<AsyncGPUReadbackRequest> cb) => Request(t, mip, 0, t.width, 0, t.height, 0, 1, f, cb);
        public static AsyncGPUReadbackRequest Request(Texture t, int mip, int x, int w, int y, int h, int z, int d, GraphicsFormat f, Action<AsyncGPUReadbackRequest> cb)
        {
            t.Here(); if (Sim.NoAsyncRead) throw new Exception("no asynchronous reading here"); if (f != GraphicsFormat.R8G8B8A8_UNorm || d != 1) throw new Exception("read-back as " + f); if (x < 0 || y < 0 || x + w > t.width || y + h > t.height) throw new Exception("read-back out of bounds"); var r = new AsyncGPUReadbackRequest { b = Bytes((RenderTexture)t, mip, x, y, z, w, h) }; if (cb != null) Sim.later.Enqueue((Sim.Frame + Sim.ReadDelay, () => cb(r))); return r;
        }
        public static void WaitAllRequests() { while (Sim.later.Count > 0) Sim.later.Dequeue().a(); }
        internal static byte[] Bytes(RenderTexture t, int mip, int x, int y, int z, int w, int h) { var (fmt, bpp) = Texture.Dxgi(t.gf); var b = Dx.Read(t.res, t.dimension == TextureDimension.Tex3D, mip, fmt, bpp, x, y, z, w, h); if (fmt == 28) return b; var o = new byte[w * h * 4]; var f = Floats(b, t.gf); for (int i = 0; i < o.Length; i++) o[i] = (byte)Math.Max(0, Math.Min(255, f[i] * 255 + 0.5f)); return o; }
        /// <summary>For the tests: the numbers of a target as RGBA floats.</summary>
        public static float[] Numbers(RenderTexture t, int mip, int slice) { t.Here(); if (t.IsDepth) { var d = Dx.ReadWhole(t.res, 39, t.width, t.height); var o = new float[t.width * t.height]; Buffer.BlockCopy(d, 0, o, 0, d.Length); return o; } var (fmt, bpp) = Texture.Dxgi(t.gf); int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip); return Floats(Dx.Read(t.res, t.dimension == TextureDimension.Tex3D, mip, fmt, bpp, 0, 0, slice, w, h), t.gf); }
        static float[] Floats(byte[] b, GraphicsFormat f) { int n = f switch { GraphicsFormat.R8_UNorm => 1, GraphicsFormat.R16_SFloat => 1, GraphicsFormat.R32_SFloat => 1, GraphicsFormat.R8G8_UNorm => 2, GraphicsFormat.R16G16_SFloat => 2, GraphicsFormat.R32G32_SFloat => 2, _ => 4 }, s = Texture.Dxgi(f).bpp / n, c = b.Length / (n * s); var o = new float[c * 4]; for (int i = 0; i < c; i++) { o[i * 4 + 3] = 1; for (int k = 0; k < n; k++) { int q = (i * n + k) * s; o[i * 4 + k] = s == 1 ? b[q] / 255f : s == 2 ? (float)BitConverter.ToHalf(b, q) : BitConverter.ToSingle(b, q); } } return o; }
    }
    public sealed class CommandBuffer
    {
        public string name { get; set; } readonly List<Action> l = new List<Action>(); bool gone; internal RenderTexture last; void Add(Action a) { if (gone) throw new Exception("CommandBuffer was released"); if (!Sim.Hollow) l.Add(a); } public void Clear() => l.Clear(); public void Release() { gone = true; l.Clear(); } public int sizeInBytes => l.Count;
        // state while it runs
        static RenderTexture[] rts = new RenderTexture[0]; static RenderTexture z; static int rw, rh, curMip, curSlice; static bool scissor;
        static bool? async_; internal void Async(bool? on) => Add(() => async_ = on);
        internal void Run() { async_ = null; if (gone) throw new Exception("CommandBuffer was released"); rts = new RenderTexture[0]; z = null; scissor = false; last = null; Dx.Unbind(); foreach (var a in l) a(); if (scissor) Sim.Complain("a command buffer ends with the scissor switched on"); Dx.Unbind(); Dx.Targets(new IntPtr[0], IntPtr.Zero); }
        void Bind(RenderTargetIdentifier[] c, RenderTargetIdentifier? d, int mip, int slice)
        {
            Add(() => { var a = c.Select(x => (RenderTexture)x.t).ToArray(); RenderTexture dz = d?.t as RenderTexture; if (dz != null && !dz.IsDepth) dz = null; if (a.Length == 1 && a[0].IsDepth) { dz = a[0]; a = new RenderTexture[0]; } foreach (var x in a) if (x.IsDepth) throw new Exception("a depth target as colour"); rts = a; z = dz; curMip = mip; curSlice = slice; var f = a.Length > 0 ? a[0] : dz; f.Here(); z?.Here(); last = f; rw = Math.Max(1, f.width >> mip); rh = Math.Max(1, f.height >> mip); foreach (var x in a) if (Math.Max(1, x.width >> mip) != rw || Math.Max(1, x.height >> mip) != rh) throw new Exception("targets of different size"); if (dz != null && (dz.width != rw || dz.height != rh)) throw new Exception("depth of a different size"); Dx.Unbind(); Dx.Targets(a.Select(x => x.View(mip, slice)).ToArray(), dz?.dsv ?? IntPtr.Zero); Dx.View(0, 0, rw, rh); if (!scissor) Dx.Cut(0, 0, rw, rh); });
        }
        public void SetRenderTarget(RenderTargetIdentifier r) => Bind(new[] { r }, null, 0, 0); public void SetRenderTarget(RenderTargetIdentifier r, int mip) => Bind(new[] { r }, null, mip, 0); public void SetRenderTarget(RenderTargetIdentifier r, int mip, CubemapFace f, int slice) => Bind(new[] { r }, null, mip, slice); public void SetRenderTarget(RenderTargetIdentifier r, RenderTargetIdentifier d) => Bind(new[] { r }, d, 0, 0); public void SetRenderTarget(RenderTargetIdentifier[] r, RenderTargetIdentifier d) => Bind((RenderTargetIdentifier[])r.Clone(), d, 0, 0);
        public void SetRenderTarget(RenderTargetIdentifier r, RenderBufferLoadAction a, RenderBufferStoreAction b) => Bind(new[] { r }, null, 0, 0); public void SetRenderTarget(RenderTargetIdentifier r, RenderBufferLoadAction a, RenderBufferStoreAction b, RenderTargetIdentifier d, RenderBufferLoadAction e, RenderBufferStoreAction f) => Bind(new[] { r }, d, 0, 0);
        public void SetViewport(Rect r) => Add(() => { if (r.x < 0 || r.y < 0 || r.x + r.width > rw || r.y + r.height > rh) Sim.Complain($"viewport {r.x},{r.y} {r.width}x{r.height} outside of a target of {rw}x{rh}"); Dx.View(r.x, Sim.TurnView ? rh - r.y - r.height : r.y, r.width, r.height); });
        public void EnableScissorRect(Rect r) => Add(() => { scissor = true; Dx.Cut((int)r.x, (int)(Sim.TurnCut ? rh - r.y - r.height : r.y), (int)r.width, (int)r.height); }); public void DisableScissorRect() => Add(() => { scissor = false; Dx.Cut(0, 0, rw, rh); });
        public void ClearRenderTarget(bool depth, bool color, Color c) => ClearRenderTarget(depth, color, c, 1);
        public void ClearRenderTarget(bool depth, bool color, Color c, float d) => Add(() => { if (scissor) Sim.Complain("clearing with a scissor: Unity does not say what happens"); float L(float x) => Sim.ConvertClear ? (x <= 0.04045f ? x / 12.92f : MathF.Pow((x + 0.055f) / 1.055f, 2.4f)) : x; if (color) foreach (var x in rts) Dx.ClearColor(x.View(curMip, curSlice), L(c.r), L(c.g), L(c.b), c.a); if (depth && z != null) Dx.ClearDepth(z.dsv, Sim.ReversedZ ? 1 - d : d); if (depth && z == null && !color) Sim.Complain("clearing depth where there is none"); });
        public void GenerateMips(RenderTexture t) => Add(() => { t.Here(); if (t.mipmapCount < 2) Sim.Complain("GenerateMips without steps"); Dx.Targets(new IntPtr[0], IntPtr.Zero); Dx.Mips(t.srv); });
        public void DrawProcedural(Matrix4x4 m, Material mat, int pass, MeshTopology t, int count, int inst, MaterialPropertyBlock b) => Draw(null, mat, pass, t, count, inst, b); public void DrawProcedural(GraphicsBuffer ib, Matrix4x4 m, Material mat, int pass, MeshTopology t, int count, int inst, MaterialPropertyBlock b) { if (ib == null) throw new ArgumentNullException("indexBuffer"); Draw(ib, mat, pass, t, count, inst, b); }
        void Draw(GraphicsBuffer ib, Material mat, int pass, MeshTopology t, int count, int inst, MaterialPropertyBlock b)
        {
            if (mat == null) throw new ArgumentNullException("material"); if (count < 1 || inst < 1) throw new Exception("DrawProcedural with " + count + " corners and " + inst + " copies"); if (count % 3 != 0) Sim.Complain("a draw with " + count + " corners"); if (Sim.Hollow) return; var v = b == null ? new Dictionary<int, object>() : b.s.Copy(); Add(() => { if (ib != null) { if (ib.gone) throw new Exception("the index buffer was released"); if (count > ib.count) throw new Exception("draws " + count + " indices of " + ib.count); } UnityEditor.ShaderUtil.Drawn(mat, pass, async_); Apply(mat, pass, v, Sim.FlipWinding, rts, z); Dx.Draw(ib?.b ?? IntPtr.Zero, ib?.stride == 4, count, inst); Sim.Draws++; });
        }
        static readonly Dictionary<int, IntPtr> pool = new Dictionary<int, IntPtr>(); static readonly HashSet<string> flat = new HashSet<string>();
        internal static Shader.Variant Apply(Material m, int pass, Dictionary<int, object> own, bool turned, RenderTexture[] rts, RenderTexture z)
        {
            m.Here(); var p = m.shader.passes[pass]; var x = m.shader.Get(pass, m.on); Dx.Shaders(x.vs.obj, x.ps.obj); object Find(string n) { int id = Shader.PropertyToID(n); return own.TryGetValue(id, out var o) || m.s.v.TryGetValue(id, out o) ? o : null; }
            int Num(string s, Func<string, int> word) => s[0] == '[' ? (int)((float[])(Find(s.Trim('[', ']')) ?? throw new Exception("no property " + s)))[0] : word(s); foreach (var s in new[] { p.cull, p.zwrite, p.ztest, p.src, p.dst, p.srcA, p.dstA, p.mask }) if (s[0] == '[' && own.ContainsKey(Shader.PropertyToID(s.Trim('[', ']')))) Sim.Complain("a drawing state comes from a property block, Unity would ignore it: " + s);
            Dx.Raster(Num(p.cull, s => (int)Enum.Parse<CullMode>(s)), turned); int zt = Num(p.ztest, s => (int)Enum.Parse<CompareFunction>(s == "LEqual" ? "LessEqual" : s == "GEqual" ? "GreaterEqual" : s)); bool zw = Num(p.zwrite, s => s == "On" ? 1 : 0) != 0; if (Sim.ReversedZ) zt = zt switch { 2 => 5, 4 => 7, 5 => 2, 7 => 4, _ => zt }; Dx.Depth(z != null && (zt != 8 || zw), zw, zt == 0 ? 8 : zt);
            int B(string s) => Num(s, w => (int)Enum.Parse<BlendMode>(w)); int mask = Num(p.mask, s => s == "RGBA" ? 15 : s == "0" ? 0 : throw new Exception("mask " + s)); Dx.Blending(B(p.src), B(p.dst), B(p.srcA), B(p.dstA), mask, 15); // the manual: without a number a mask counts for the first target
            for (int k = 0; k < 2; k++)
            {
                var st = k == 0 ? x.vs : x.ps; bool ps = k == 1; foreach (var cb in st.info.cbs)
                {
                    var d = new float[(cb.size + 15) / 16 * 4]; foreach (var v in cb.vars) { var o = Find(v.name); if (o == null) { if (v.used && !Sim.Quiet) Sim.Complain(m.shader.name + ": value " + v.name + " was never set"); continue; } var f = (float[])o; int n = v.size / 4; if (f.Length < n && !(f.Length == 1 && n == 1)) { if (v.used && f.Length < n) Sim.Complain(m.shader.name + ": " + v.name + " needs " + n + " numbers, got " + f.Length); } Array.Copy(f, 0, d, v.at / 4, Math.Min(n, f.Length)); }
                    int key = cb.size << 1 | k; key = key * 31 + cb.slot; if (!pool.TryGetValue(key, out var h)) pool[key] = h = Dx.NewBuffer(d.Length * 4, 4, false); Dx.CbData(h, d); Dx.Cb(ps, cb.slot, h);
                }
                foreach (var s in st.info.slots) switch (s.kind)
                {
                    case 0: break;
                    case 2: { var o = Find(s.name); if (o == null) { if (m.shader.textures.Contains(s.name)) { Dx.Srv(ps, s.at, IntPtr.Zero); break; } throw new Exception(m.shader.name + ": texture " + s.name + " was never set"); } var t = (Texture)o; t.Here(); if (t.srv == IntPtr.Zero) throw new Exception("texture " + t.name + " has nothing on the graphics card yet"); int want = s.dim == 4 ? 2 : s.dim == 5 ? 5 : s.dim == 8 ? 3 : -9; if ((int)t.dimension != want) throw new Exception(m.shader.name + ": " + s.name + " has the wrong kind " + t.dimension); if (rts.Contains(t as RenderTexture) || ReferenceEquals(t, z)) Sim.Complain(m.shader.name + ": " + s.name + " is read and drawn to at the same time (" + t.name + ")"); Dx.Srv(ps, s.at, t.srv); break; }
                    case 3:
                        {
                            if (s.name.StartsWith("sampler")) { var o = Find(s.name.Substring(7)) as Texture; if (o == null && m.shader.textures.Contains(s.name.Substring(7))) { Dx.Smp(ps, s.at, Dx.Sampler(20, 1, 1, 1, 1, 1, 0, true)); break; } if (o == null) throw new Exception(m.shader.name + ": sampler " + s.name + " belongs to no texture"); if (!Regex_(st, s.name.Substring(7))) Sim.Complain("sampler without its texture " + s.name); Dx.Smp(ps, s.at, o.Sampler()); }
                            else { string n = s.name.ToLowerInvariant(); if (!n.Contains("linear") || !n.Contains("clamp") || !n.Contains("compare")) throw new Exception("sampler " + s.name); Dx.Smp(ps, s.at, Dx.Sampler(148, 3, 3, 3, 1, Sim.ReversedZ ? (Sim.StrictCompare ? 5 : 7) : (Sim.StrictCompare ? 2 : 4), 0, true)); } break;
                        }
                    case 7: { var o = Find(s.name) as GraphicsBuffer; if (o == null) throw new Exception(m.shader.name + ": buffer " + s.name + " was never set"); if (o.gone) throw new Exception(m.shader.name + ": buffer " + s.name + " was released"); if (!o.raw) throw new Exception("buffer " + s.name + " is not raw"); Dx.Srv(ps, s.at, o.srv); break; }
                    default: throw new Exception("binding kind " + s.kind);
                }
            }
            return x;
        }
        static bool Regex_(Shader.Stage s, string tex) => s.info.slots.Any(q => q.kind == 2 && q.name == tex);
    }
}
