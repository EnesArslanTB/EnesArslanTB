// Programs: which converted shader belongs to a pair of GLSL texts, and how the values of a material get into it.
// Resources/golge/dizin.txt lists them; the tool that writes the shaders writes it too.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine.Rendering;
using UE = UnityEngine;

namespace Korada.Three.Host
{
    public sealed partial class GpuUnity
    {
        // Set by Editor/ShaderHook.cs, null in a finished game: there every shader is compiled already.
        /// <summary>Asks the editor to compile one pass of a material: material, pass, wait for it.</summary>
        public static Action<UE.Material, int, bool> EditorCompile;
        /// <summary>Whether that has been done.</summary>
        public static Func<UE.Material, int, bool> EditorReady;
        /// <summary>Allows or forbids the editor to leave out draws of a command buffer whose shader is not compiled yet.</summary>
        public static Action<CommandBuffer, bool> EditorAsync;
        /// <summary>Whether it is compiling anything at the moment.</summary>
        public static Func<bool> EditorBusy;
        /// <summary>Why a shader could not be compiled, null if all is well.</summary>
        public static Func<UE.Shader, string> EditorError;

        /// <summary>A vertex input, a value and a texture of a shader as the index describes them.</summary>
        sealed class Inp { public string name; public int size, format, buffer, place, rest; }
        sealed class Val { public string name; public char kind; public int count, id, comps, rows; public byte own; } // own: 1 model, 2 view, 3 projection, 4 model view, 5 normal, 6 eye: given by the renderer
        sealed class Sam { public string name; public int id, srgb; public TextureDimension shape; public bool shadow, noMips, array; }
        /// <summary>One converted shader.</summary>
        sealed class Pass
        {
            public string name; public bool flat, compare, spare, arrays, ready, asked; public int targets; public Inp[] inputs; public Val[] values; public Sam[] textures; public UE.Shader shader; public UE.Material first; public readonly Dictionary<int, UE.Material> looks = new Dictionary<int, UE.Material>();
        }
        /// <summary>A program of the game: the shader and where the shader's vertex inputs stand in a DrawCall.</summary>
        sealed class Prog { public Pass pass; public int[] place; public string key; }

        readonly Dictionary<string, Pass> passes = new Dictionary<string, Pass>(); readonly Dictionary<ulong, Pass> byText = new Dictionary<ulong, Pass>(); readonly Dictionary<ulong, string> broken = new Dictionary<ulong, string>(); readonly List<Pass> order = new List<Pass>(); static readonly int idFirst = UE.Shader.PropertyToID("k_Ilk"), idFront = UE.Shader.PropertyToID("k_On"), idCompare = UE.Shader.PropertyToID("k_Cmp");

        /// <summary>FNV-1a over the UTF-16 units of the text, as golge.py computes it. Carriage returns do not count: a copy of the project with Windows line ends has them inside its texts.</summary>
        static ulong Number(string s) { ulong h = 14695981039346656037; foreach (char c in s) if (c != '\r') h = unchecked((h ^ c) * 1099511628211); return h; }
        void LoadIndex()
        {
            var a = UE.Resources.Load<UE.TextAsset>("golge/dizin"); if (a == null) { Fail("Gölgelendirici dizini bulunamadı: Assets/Korada/Resources/golge/dizin.txt. Resim çizilemez; proje dosyaları eksik kopyalanmış olabilir."); return; }
            foreach (var line in a.text.Split('\n'))
            {
                var w = line.TrimEnd('\r').Split('|'); if (w.Length < 3) continue;
                if (w[0] == "S")
                {
                    var p = new Pass { name = w[1], flat = w[2] == "1", targets = int.Parse(w[3], CultureInfo.InvariantCulture), compare = w[4] == "1", spare = w[5] == "1" };
                    p.inputs = Each(w[6], f => new Inp { name = f[0], size = Int(f[1]), format = Int(f[2]), buffer = UE.Shader.PropertyToID("k_B_" + f[0]), place = UE.Shader.PropertyToID("k_I_" + f[0]), rest = UE.Shader.PropertyToID("k_V_" + f[0]) });
                    p.values = Each(w[7], f => { char k = f[1][0]; return new Val { name = f[0], kind = k, count = Int(f[2]), id = UE.Shader.PropertyToID("k_" + f[0]), comps = k == 'm' ? 16 : k == 'M' ? 9 : k - '0', rows = Math.Max(1, Int(f[2])) * (k == 'm' ? 4 : k == 'M' ? 3 : 1), own = (byte)(Array.IndexOf(Own_, f[0]) + 1) }; });
                    p.textures = Each(w[8], f => { char k = f[1][0]; return new Sam { name = f[0], id = UE.Shader.PropertyToID("k_" + f[0]), srgb = UE.Shader.PropertyToID("k_G_" + f[0]), shape = k == 'a' || k == 'U' || k == 'I' ? TextureDimension.Tex2DArray : k == '3' ? TextureDimension.Tex3D : k == 'c' ? TextureDimension.Cube : TextureDimension.Tex2D, shadow = k == 's', array = k == 'a', noMips = f[1].EndsWith("!", StringComparison.Ordinal) }; });
                    foreach (var t in p.textures) p.arrays |= t.array; passes[p.name] = p; order.Add(p);
                }
                else if (w[0] == "P") { if (passes.TryGetValue(w[2], out var p)) byText[Hex(w[1])] = p; }
                else if (w[0] == "X") broken[Hex(w[1])] = w[2];
            }
            if (byText.Count == 0) Fail("Gölgelendirici dizini boş: Assets/Korada/Resources/golge/dizin.txt.");
        }
        static readonly string[] Own_ = { "modelMatrix", "viewMatrix", "projectionMatrix", "modelViewMatrix", "normalMatrix", "cameraPosition" };
        static int Int(string s) => int.Parse(s, CultureInfo.InvariantCulture); static ulong Hex(string s) => ulong.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        static T[] Each<T>(string s, Func<string[], T> f) { if (s.Length == 0) return new T[0]; var w = s.Split(','); var r = new T[w.Length]; for (int i = 0; i < w.Length; i++) r[i] = f(w[i].Split(':')); return r; }

        /// <summary>Loads the shader of a pass once; false if it cannot be used.</summary>
        bool Open(Pass p)
        {
            if (p.asked) return p.shader != null; p.asked = true; var s = UE.Resources.Load<UE.Shader>("golge/" + p.name) ?? UE.Shader.Find("Hidden/Korada/" + p.name);
            if (s == null) { Fail("Gölgelendirici dosyası yok: Assets/Korada/Resources/golge/" + p.name + ".shader. Onunla çizilen şeyler görünmeyecek."); return false; }
            if (!s.isSupported) { Fail("Gölgelendirici derlenemedi ya da ekran kartı desteklemiyor: " + p.name + ". Proje penceresinde dosyaya tıklayınca nedeni yazar. Onunla çizilen şeyler görünmeyecek."); return false; }
            p.shader = s; p.first = NewMaterial(p, p.spare && Spare(p)); return true;
        }
        bool Spare(Pass p) => byHand && p.compare || srgbByHand && p.arrays; // this machine needs the spare variant for every draw
        UE.Material NewMaterial(Pass p, bool spare) { var m = Keep(new UE.Material(p.shader) { hideFlags = UE.HideFlags.HideAndDontSave }); if (spare) m.EnableKeyword("K_YEDEK"); m.SetFloat(idFront, front); m.SetFloat(idFirst, 0); m.SetVector(idCompare, compare); return m; }

        Prog Find(GpuProgram p)
        {
            if (p.gpu is Prog old) return old; var g = new Prog { key = p.key }; p.gpu = g; ulong n = Number(p.key);
            if (!byText.TryGetValue(n, out g.pass))
            {
                if (broken.TryGetValue(n, out var why)) { if (Chatty) Warn("Bir gölgelendirici metni web sürümünde de hatalı, onunla çizilen şey orada da görünmez: " + why); } else { Fail("Bu gölgelendirici metni dönüştürülmemiş (" + n.ToString("x16", CultureInfo.InvariantCulture) + "); onunla çizilen şeyler görünmeyecek. Metin şu dosyaya yazıldı: " + Missing(p)); } return g;
            }
            if (!Open(g.pass)) { g.pass = null; return g; } g.place = new int[g.pass.inputs.Length]; for (int i = 0; i < g.place.Length; i++) { g.place[i] = Array.IndexOf(p.inputs, g.pass.inputs[i].name); if (g.place[i] < 0) Once("Gölgelendiricinin " + g.pass.inputs[i].name + " girdisi çizimde yok."); } return g;
        }
        /// <summary>Keeps the text of an unknown program so that golge.py can be run on it.</summary>
        string Missing(GpuProgram p)
        {
            string file = Path.Combine(UE.Application.persistentDataPath, "korada-eksik-golgeler.json"); try { string old = File.Exists(file) ? File.ReadAllText(file) : ""; int end = old.LastIndexOf(']'); File.WriteAllText(file, (end > 0 ? old.Substring(0, end).TrimEnd() + ",\n" : "{\"progs\":[\n") + "{\"vs\":" + Quote(p.vs) + ",\"fs\":" + Quote(p.fs) + "}\n]}"); } catch (Exception e) { return file + " (yazılamadı: " + e.Message + ")"; } return file;
        }
        static string Quote(string s) { var b = new StringBuilder("\""); foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32 || c > 126) b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture)); else b.Append(c); return b.Append('"').ToString(); }

        public void Prepare(GpuProgram p) { if (dead) return; var g = Find(p); if (g.pass != null) Ask(g.pass); }
        /// <summary>True while the editor is still compiling the shader, and for ever if there is none.</summary>
        public bool Building(GpuProgram p) { if (dead) return true; var g = p.gpu as Prog ?? Find(p); return g.pass == null || !Ready(g.pass); }
        void Ask(Pass p) { if (!p.ready && EditorCompile != null && EditorReady != null) { if (!EditorReady(p.first, 0)) EditorCompile(p.first, 0, false); } }
        bool Ready(Pass p)
        {
            if (p.ready) return true; if (EditorReady != null && EditorCompile != null && !EditorReady(p.first, 0)) return false; p.ready = true;
            var why = EditorError?.Invoke(p.shader); if (why != null) { Fail("Gölgelendirici derlenemedi: Assets/Korada/Resources/golge/" + p.name + ".shader. Onunla çizilen şeyler görünmeyecek. Neden: " + why); p.shader = null; } return true; // Unity would draw it in pink
        }

        // ---- before the game starts
        int asked, warmed, idle; readonly List<Pass> open = new List<Pass>();
        /// <summary>
        /// Gets every known shader ready. Call it once per frame until it says true and show done / total meanwhile. In the editor the shaders are compiled the first time
        /// (Unity keeps the result), several at once; in a finished game each one is drawn once, unseen, so that the driver does its work now and not in the middle of the game.
        /// </summary>
        public bool WarmUp(out int done, out int total)
        {
            total = order.Count; var clock = System.Diagnostics.Stopwatch.StartNew(); while (asked < order.Count && clock.ElapsedMilliseconds < 25) { var p = order[asked++]; if (Open(p)) { open.Add(p); Ask(p); } } // not all in one frame: an editor that is told not to compile in the background stops at every one
            int left = order.Count - asked; Pass next = null; foreach (var p in open) if (!Ready(p)) { left++; next ??= p; } if (left > 0)
            {
                done = (total - left) / 2; if (next == null || EditorBusy == null || EditorBusy()) idle = 0; else if (++idle > 60) { EditorCompile(next.first, 0, true); if (!Ready(next)) next.ready = true; } return false; // the editor has stopped although some are missing: insist, one at a time
            }
            for (int n = 0; n < 3 && warmed < open.Count; n++, warmed++) if (open[warmed].shader != null) Dummy(open[warmed]); Flush(); done = open.Count == 0 ? total : total / 2 + (total - total / 2) * warmed / open.Count; return warmed >= open.Count;
        }
        UE.RenderTexture tiny; readonly UE.MaterialPropertyBlock dummy = new UE.MaterialPropertyBlock();
        void Dummy(Pass p)
        {
            tiny ??= NewTarget(4, 4, 1, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, 1, "KORADA deneme"); dummy.Clear(); foreach (var i in p.inputs) { dummy.SetBuffer(i.buffer, noBuffer); dummy.SetVector(i.place, new UE.Vector4(0, 0, Math.Max(1, i.format), 0)); } foreach (var t in p.textures) dummy.SetTexture(t.id, Get(null, t).t);
            Touch(); cmd.SetRenderTarget(new RenderTargetIdentifier(tiny)); bound = false; cmd.DrawProcedural(UE.Matrix4x4.identity, p.first, 0, UE.MeshTopology.Triangles, 3, 1, dummy);
        }

        // ---- the values of a material
        /// <summary>What was given to Unity for one material of the game; only what differs from it is sent again.</summary>
        sealed class State { public Prog prog; public UE.MaterialPropertyBlock block; public UE.Vector4[] one; public UE.Vector4[][] many; public bool[] set; public Tex[] found; public UE.Texture[] textures; public float[] srgb; public UE.GraphicsBuffer[] buffers; public UE.Vector4[] places, rests; public float first; }
        ConditionalWeakTable<Material, State> states = new ConditionalWeakTable<Material, State>();
        State StateOf(Material m, Prog g)
        {
            if (states.TryGetValue(m, out var s)) { if (s.prog == g) return s; states.Remove(m); } var p = g.pass; int v = p.values.Length, t = p.textures.Length, n = p.inputs.Length;
            s = new State { prog = g, block = new UE.MaterialPropertyBlock(), one = new UE.Vector4[v], many = new UE.Vector4[v][], set = new bool[v], found = new Tex[t], textures = new UE.Texture[t], srgb = new float[t], buffers = new UE.GraphicsBuffer[n], places = new UE.Vector4[n], rests = new UE.Vector4[n] }; for (int i = 0; i < n; i++) { s.places[i].x = -1; s.rests[i].x = float.NaN; } for (int i = 0; i < t; i++) s.srgb[i] = -1; states.Add(m, s); return s;
        }
        void Inputs(State s, Pass p, Prog g, DrawCall d, ref bool spare)
        {
            for (int i = 0; i < p.inputs.Length; i++)
            {
                var q = p.inputs[i]; int k = g.place[i]; UE.GraphicsBuffer b = noBuffer; UE.Vector4 at, rest; int f = q.format;
                if (k >= 0 && d.inputs[k].at != null)
                {
                    var a = d.inputs[k].at; var x = (Buf)a.Store.gpu; x.used = serial; b = x.b; f = Format(a); int stride = a.data != null ? a.data.stride : a.itemSize; at = new UE.Vector4(a.offset * x.size, stride * x.size, f, a.divisor); rest = new UE.Vector4(0, 0, 0, a.itemSize < 4 ? 1 : 0); if (q.format != 0 && q.format != f) spare = true;
                }
                else { at = new UE.Vector4(0, 0, q.format != 0 ? q.format : 4, 0); rest = k >= 0 ? new UE.Vector4(d.inputs[k].x, d.inputs[k].y, d.inputs[k].z, d.inputs[k].w) : new UE.Vector4(0, 0, 0, 1); }
                if (!ReferenceEquals(s.buffers[i], b)) { s.buffers[i] = b; s.block.SetBuffer(q.buffer, b); } if (!Same(s.places[i], at)) { s.places[i] = at; s.block.SetVector(q.place, at); } if (!Same(s.rests[i], rest)) { s.rests[i] = rest; s.block.SetVector(q.rest, rest); }
            }
        }
        static bool Same(in UE.Vector4 a, in UE.Vector4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; // the operator of Unity takes nearly equal for equal

        void Textures(State s, Pass p, DrawCall d)
        {
            for (int i = 0; i < p.textures.Length; i++)
            {
                var x = s.found[i]; s.found[i] = null; x.used = serial; if (!ReferenceEquals(s.textures[i], x.t)) { s.textures[i] = x.t; s.block.SetTexture(p.textures[i].id, x.t); }
                if (srgbByHand && p.textures[i].array) { float on = d.material.uniforms.get(p.textures[i].name)?.Raw is DataArrayTexture a && a.srgb ? 1 : 0; if (s.srgb[i] != on) { s.srgb[i] = on; s.block.SetFloat(p.textures[i].srgb, on); } }
                if (cur != null && (ReferenceEquals(x, cur.depth) || Array.IndexOf(cur.tex, x) >= 0)) Once("Bir hedef hem okunuyor hem çiziliyor: " + p.textures[i].name + " (" + p.name + ").");
            }
        }

        float[] flat = new float[2048]; readonly Matrix4 mv = new Matrix4();
        void Values(State s, Pass p, DrawCall d)
        {
            for (int i = 0; i < p.values.Length; i++)
            {
                var v = p.values[i]; Matrix4 m = null; object raw = null;
                if (v.own != 0)
                {
                    switch (v.own) { case 1: m = d.mesh.matrixWorld; break; case 2: m = d.camera.matrixWorldInverse; break; case 3: m = d.camera.projectionMatrix; break; case 4: m = mv.multiplyMatrices(d.camera.matrixWorldInverse, d.mesh.matrixWorld); break; case 5: Normal(s, v, i, d); continue; case 6: { var e = d.camera.matrixWorld.elements; One(s, v, i, new UE.Vector4((float)e[12], (float)e[13], (float)e[14], 0)); continue; } }
                }
                else
                {
                    var u = d.material.uniforms.get(v.name); if (u == null) { if (Chatty) Once("Gölgelendiricinin " + v.name + " değeri verilmemiş, sıfır sayılıyor (" + p.name + ")."); continue; }
                    if (v.count == 0 && v.kind == '1') { float f = u is Uniform<double> a ? (float)a.value : u is Uniform<int> b ? b.value : u is Uniform<bool> c ? (c.value ? 1 : 0) : u is Uniform<float> e ? e.value : Number(u.Raw); if (!s.set[i] || s.one[i].x != f) { s.set[i] = true; s.one[i].x = f; s.block.SetFloat(v.id, f); } continue; }
                    raw = u.Raw; if (raw == null) { Once(v.name + " değeri boş (" + p.name + ")."); continue; }
                    if (v.count == 0) switch (raw) { case Vector2 a: One(s, v, i, new UE.Vector4((float)a.x, (float)a.y, 0, 0)); continue; case Vector3 a: One(s, v, i, new UE.Vector4((float)a.x, (float)a.y, (float)a.z, 0)); continue; case Vector4 a: One(s, v, i, new UE.Vector4((float)a.x, (float)a.y, (float)a.z, (float)a.w)); continue; case Matrix4 a: m = a; break; }
                }
                // everything else goes as a list of rows of four; a matrix is four of them, one for each of its columns
                var o = s.many[i] ??= new UE.Vector4[v.rows]; bool send = !s.set[i]; if (m != null && v.kind == 'm') { var e = m.elements; for (int r = 0; r < 4; r++) Put(o, r, (float)e[r * 4], (float)e[r * 4 + 1], (float)e[r * 4 + 2], (float)e[r * 4 + 3], ref send); }
                else
                {
                    int n = Flat(raw, 0, v.comps), c = v.comps == 16 ? 4 : v.comps == 9 ? 3 : v.comps; if (v.count == 0 && v.kind != 'm' && v.kind != 'M') { One(s, v, i, new UE.Vector4(n > 0 ? flat[0] : 0, n > 1 && c > 1 ? flat[1] : 0, n > 2 && c > 2 ? flat[2] : 0, n > 3 && c > 3 ? flat[3] : 0)); continue; }
                    for (int r = 0, k = 0; r < o.Length && k + c <= n; r++, k += c) Put(o, r, flat[k], c > 1 ? flat[k + 1] : 0, c > 2 ? flat[k + 2] : 0, c > 3 ? flat[k + 3] : 0, ref send); if (n == 0) Once(v.name + " değerinde hiç sayı yok (" + p.name + ").");
                }
                if (send) { s.set[i] = true; s.block.SetVectorArray(v.id, o); }
            }
        }
        static void One(State s, Val v, int i, UE.Vector4 a) { if (s.set[i] && Same(s.one[i], a)) return; s.set[i] = true; s.one[i] = a; if (v.kind == '1') s.block.SetFloat(v.id, a.x); else s.block.SetVector(v.id, a); }
        static void Put(UE.Vector4[] o, int r, float x, float y, float z, float w, ref bool send) { var p = o[r]; if (p.x == x && p.y == y && p.z == z && p.w == w) return; o[r] = new UE.Vector4(x, y, z, w); send = true; }
        void Normal(State s, Val v, int i, DrawCall d)
        {
            var e = mv.multiplyMatrices(d.camera.matrixWorldInverse, d.mesh.matrixWorld).elements; double a = e[0], b = e[1], c = e[2], f = e[4], g = e[5], h = e[6], j = e[8], k = e[9], l = e[10], A = l * g - h * k, B = h * j - l * f, C = k * f - g * j, q = a * A + b * B + c * C; q = q == 0 ? 0 : 1 / q; // transposed inverse, column by column
            var o = s.many[i] ??= new UE.Vector4[3]; bool send = !s.set[i]; Put(o, 0, (float)(A * q), (float)(B * q), (float)(C * q), 0, ref send); Put(o, 1, (float)((c * k - l * b) * q), (float)((l * a - c * j) * q), (float)((b * j - k * a) * q), 0, ref send); Put(o, 2, (float)((h * b - c * g) * q), (float)((c * f - h * a) * q), (float)((g * a - b * f) * q), 0, ref send); if (send) { s.set[i] = true; s.block.SetVectorArray(v.id, o); }
        }
        static float Number(object o) { switch (o) { case double d: return (float)d; case float d: return d; case int d: return d; case bool d: return d ? 1 : 0; case null: return 0; default: throw new Exception("a uniform that should be a number holds " + o.GetType()); } }
        /// <summary>Writes a value into "flat" as plain numbers, every element of a list in a block of its own; gives back how many there are.</summary>
        int Flat(object v, int at, int block)
        {
            if (at + 16 > flat.Length) Array.Resize(ref flat, flat.Length * 2); int n = 0;
            switch (v)
            {
                case double d: flat[at] = (float)d; return 1; case float d: flat[at] = d; return 1; case int d: flat[at] = d; return 1; case bool d: flat[at] = d ? 1 : 0; return 1;
                case Vector2 d: flat[at] = (float)d.x; flat[at + 1] = (float)d.y; return 2; case Vector3 d: flat[at] = (float)d.x; flat[at + 1] = (float)d.y; flat[at + 2] = (float)d.z; return 3; case Vector4 d: flat[at] = (float)d.x; flat[at + 1] = (float)d.y; flat[at + 2] = (float)d.z; flat[at + 3] = (float)d.w; return 4;
                case Matrix4 d: for (int i = 0; i < 16; i++) flat[at + i] = (float)d.elements[i]; return 16;
                case float[] d: Room(at + d.Length); Array.Copy(d, 0, flat, at, d.Length); return d.Length; case double[] d: Room(at + d.Length); for (int i = 0; i < d.Length; i++) flat[at + i] = (float)d[i]; return d.Length; case int[] d: Room(at + d.Length); for (int i = 0; i < d.Length; i++) flat[at + i] = d[i]; return d.Length;
                case Vector2[] d: foreach (var x in d) { Flat(x, at + n, block); n += block; } return n; case Vector3[] d: foreach (var x in d) { Flat(x, at + n, block); n += block; } return n; case Vector4[] d: foreach (var x in d) { Flat(x, at + n, block); n += block; } return n; case Matrix4[] d: foreach (var x in d) { Flat(x, at + n, block); n += block; } return n;
                case Arr<double> d: Room(at + d.length); for (int i = 0; i < d.length; i++) flat[at + i] = (float)d.a[i]; return d.length; case Arr<Vector3> d: for (int i = 0; i < d.length; i++, n += block) Flat(d.a[i], at + n, block); return n; case Arr<Vector4> d: for (int i = 0; i < d.length; i++, n += block) Flat(d.a[i], at + n, block); return n; case Arr<Matrix4> d: for (int i = 0; i < d.length; i++, n += block) Flat(d.a[i], at + n, block); return n;
                case Array d: foreach (var x in d) { Flat(x, at + n, block); n += x is double || x is float || x is int || x is bool ? 1 : block; } return n;
                case IArr d: for (int i = 0; i < d.Count; i++) { var x = d.GetAt(i); Flat(x, at + n, block); n += x is double || x is float || x is int || x is bool ? 1 : block; } return n;
                default: throw new Exception("a uniform holds " + (v == null ? "nothing" : v.GetType().ToString()));
            }
        }
        void Room(int n) { if (n > flat.Length) Array.Resize(ref flat, Math.Max(n, flat.Length * 2)); }
    }
}
