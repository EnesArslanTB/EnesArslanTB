// The graphics card side of the game on OpenGL ES 3 without a window (Linux, Mesa). Only for tests outside Unity: it runs the shader texts exactly as they are.
// Needs Gl.cs next to it. Use it from one thread. Typical use:
//   var gpu = new GpuGles(1280, 720); var r = new WebGLRenderer(gpu); r.setSize(1280, 720);  ... gpu.BeginFrame(); game.frame(); gpu.EndFrame(); gpu.SaveScreen("a.png");
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using static Korada.Three.Host.Gl;

namespace Korada.Three.Host
{
    public sealed class GpuGles : IGpu, IDisposable
    {
        /// <summary>Wrong use of OpenGL throws. Off: it is written to Log once and the draw is left out.</summary>
        public bool Strict = true;
        /// <summary>A program that cannot be compiled throws too. Off, as in a browser: it is written to Log once and what is drawn with it is left out.</summary>
        public bool StrictPrograms;
        /// <summary>Asks OpenGL for errors after every call that draws.</summary>
        public bool Check = true;
        public Action<string> Log = s => Console.Error.WriteLine("[gles] " + s);
        /// <summary>Size of the picture that goes to the screen.</summary>
        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>Another pair of texts for a program, or null for its own (used to try converted shaders).</summary>
        public Func<GpuProgram, Alternative> Replace;
        public sealed class Alternative { public string vs, fs; public bool pulled; } // pulled: reads its vertices from storage buffers
        /// <summary>Called after every draw with a running number.</summary>
        public Action<DrawCall, int> Drawn;
        public int Draws { get; private set; }
        public int Triangles { get; private set; }
        public string Renderer { get; }
        public string Name => "OpenGL ES (" + Renderer + ")";
        public int MaxAnisotropy { get; }

        const uint TEX2D = 0x0DE1, TEX3D = 0x806F, TEX2DA = 0x8C1A, FB = 0x8D40, RFB = 0x8CA8, DFB = 0x8CA9, RB = 0x8D41, COLOR0 = 0x8CE0, DEPTH_AT = 0x8D00, ARR = 0x8892, IDX = 0x8893, U8 = 0x1401, FLT = 0x1406, HALF = 0x140B, RGBA = 0x1908, SSBO = 0x90D2;
        readonly IntPtr ctx; readonly HashSet<string> said = new HashSet<string>(); readonly Queue<Action> answers = new Queue<Action>(); readonly uint vao, empty2, empty3, emptyA, emptyS; readonly int units, work; readonly bool s3tc; bool dead;
        Fbo screen; RenderTarget cur; Fbo curF; int curLayer, active = -1; uint program, reader; readonly uint[] bound; readonly uint[] boundTo;

        public GpuGles(int width = 1280, int height = 720)
        {
            ctx = Egl.Create(); Renderer = Text(0x1F01) + ", " + Text(0x1F02); string ext = " " + Text(0x1F03) + " "; units = Math.Min(64, Int(0x8B4D)); work = units - 1; bound = new uint[units]; boundTo = new uint[units]; MaxAnisotropy = ext.Contains("texture_filter_anisotropic") ? Int(0x84FF) : 1; s3tc = ext.Contains("texture_compression_s3tc");
            foreach (var e in new[] { "GL_EXT_color_buffer_float", "GL_OES_texture_float_linear" }) if (!ext.Contains(" " + e + " ")) Log("missing: " + e);
            glPixelStorei(0x0CF5, 1); glPixelStorei(0x0D05, 1); glGenVertexArrays(1, out vao); glBindVertexArray(vao); glDisable(0x0BD0); glFrontFace(0x0901); glBlendEquation(0x8006);
            empty2 = Empty(TEX2D, false); empty3 = Empty(TEX3D, false); emptyA = Empty(TEX2DA, false); emptyS = Empty(TEX2D, true); glGenFramebuffers(1, out reader); Resize(width, height);
        }
        uint Empty(uint target, bool shadow)
        {
            uint id; glGenTextures(1, out id); Bind(work, target, id); if (target == TEX2D) glTexStorage2D(target, 1, shadow ? 0x81A6u : 0x8058u, 1, 1); else glTexStorage3D(target, 1, 0x8058, 1, 1, 1); glTexParameteri(target, 0x2801, 0x2600); glTexParameteri(target, 0x2800, 0x2600);
            var b = new byte[4]; Pin(b, p => { if (shadow) glTexSubImage2D(target, 0, 0, 0, 1, 1, 0x1902, 0x1405, p); else if (target == TEX2D) glTexSubImage2D(target, 0, 0, 0, 1, 1, RGBA, U8, p); else glTexSubImage3D(target, 0, 0, 0, 0, 1, 1, 1, RGBA, U8, p); }); if (shadow) { glTexParameteri(target, 0x884C, 0x884E); glTexParameteri(target, 0x884D, 0x0203); } return id;
        }
        /// <summary>Sets the size of the screen picture; its content is lost.</summary>
        /// <summary>The size the game wants for its picture (setSize of the renderer).</summary>
        public void Size(int width, int height) => Resize(width, height);
        public void Resize(int width, int height)
        {
            if (width == Width && height == Height) return; if (screen != null) Drop(screen); Width = width; Height = height; screen = new Fbo { w = width, h = height, layers = 1 }; screen.tex = new uint[1]; glGenTextures(1, out screen.tex[0]); Bind(work, TEX2D, screen.tex[0]); glTexStorage2D(TEX2D, 1, 0x8058, width, height); glTexParameteri(TEX2D, 0x2801, 0x2600); glTexParameteri(TEX2D, 0x2800, 0x2600);
            glGenFramebuffers(1, out screen.id); glBindFramebuffer(FB, screen.id); glFramebufferTexture2D(FB, COLOR0, TEX2D, screen.tex[0], 0); glDisable(0x0C11); glClearColor(0, 0, 0, 1); glClear(0x4000); if (cur == null) curF = screen; else glBindFramebuffer(FB, curF.id);
        }

        // ---- helpers
        static void Pin(Array a, Action<IntPtr> f) { if (a == null) { f(IntPtr.Zero); return; } var h = GCHandle.Alloc(a, GCHandleType.Pinned); try { f(h.AddrOfPinnedObject()); } finally { h.Free(); } }
        void Fail(string s) { if (Strict) throw new Exception(s); if (said.Add(s)) Log(s); }
        void Once(string s) { if (said.Add(s)) Log(s); }
        void Errors(string where) { if (!Check) return; uint e = glGetError(); if (e == 0) return; while (glGetError() != 0) { } Fail("OpenGL error 0x" + e.ToString("x") + " (" + (e == 0x500 ? "invalid enum" : e == 0x501 ? "invalid value" : e == 0x502 ? "invalid operation" : e == 0x506 ? "incomplete framebuffer" : e == 0x505 ? "out of memory" : "?") + ") after " + where); }
        void Unit(int u) { if (active != u) { glActiveTexture(0x84C0u + (uint)u); active = u; } }
        void Bind(int u, uint target, uint id) { if (bound[u] == id && boundTo[u] == target) return; Unit(u); if (boundTo[u] != target && boundTo[u] != 0) glBindTexture(boundTo[u], 0); glBindTexture(target, id); bound[u] = id; boundTo[u] = target; }
        // careful: for the runtime an sbyte[] "is" a byte[] too (and so on), so the element type is asked for
        static TypeCode Code(Array a) => Type.GetTypeCode(a.GetType().GetElementType());
        static int Size(Array a) => Code(a) switch { TypeCode.Byte => 1, TypeCode.SByte => 1, TypeCode.UInt16 => 2, TypeCode.Int16 => 2, TypeCode.Single => 4, TypeCode.UInt32 => 4, TypeCode.Int32 => 4, _ => throw new Exception("unknown kind of numbers: " + a.GetType()) };
        static uint Kind(Array a) => Code(a) switch { TypeCode.Byte => U8, TypeCode.SByte => 0x1400, TypeCode.UInt16 => 0x1403, TypeCode.Int16 => 0x1402, TypeCode.Single => FLT, TypeCode.UInt32 => 0x1405, TypeCode.Int32 => 0x1404, _ => throw new Exception("unknown kind of numbers: " + a.GetType()) };
        static uint Factor(int f) => f switch { THREE.ZeroFactor => 0, THREE.OneFactor => 1, THREE.SrcColorFactor => 0x300, THREE.OneMinusSrcColorFactor => 0x301, THREE.SrcAlphaFactor => 0x302, THREE.OneMinusSrcAlphaFactor => 0x303, THREE.DstAlphaFactor => 0x304, THREE.OneMinusDstAlphaFactor => 0x305, THREE.DstColorFactor => 0x306, 209 => 0x307, 210 => 0x308, _ => throw new Exception("blend factor " + f) };
        static uint Func(int f) => f switch { THREE.AlwaysDepth => 0x207, THREE.LessDepth => 0x201, THREE.LessEqualDepth => 0x203, THREE.EqualDepth => 0x202, THREE.GreaterEqualDepth => 0x206, THREE.GreaterDepth => 0x204, 7 => 0x205, 0 => 0x200, _ => throw new Exception("depth function " + f) };

        // ---- programs
        sealed class Uni { public string name; public int loc, size, unit = -1; public uint type; public float[] last; public int n = -1; }
        sealed class Att { public string name; public uint loc; public bool whole; }
        sealed class Pulled { public string name; public int info, value, block; } // a vertex input that the shader fetches itself
        sealed class Prog { public uint id; public Uni[] unis; public Att[] atts; public string error; public Pulled[] pulled; public int first = -1; }
        static string Numbered(string s) { var b = new StringBuilder(); int n = 1; foreach (var l in s.Split('\n')) b.Append((n++).ToString().PadLeft(4)).Append("  ").Append(l.Length > 400 ? l.Substring(0, 400) + " …" : l).Append('\n'); return b.ToString(); }
        static string Around(string log, string text)
        {   // the lines the messages point to, long lines cut around the column if there is one
            var lines = text.Split('\n'); var b = new StringBuilder(); var seen = new HashSet<int>(); foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(log, @"\b0:(\d+)(?:\((\d+)\))?")) { int l = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), c = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0; if (l < 1 || l > lines.Length || !seen.Add(l * 10000 + c)) continue; var s = lines[l - 1]; int a = Math.Max(0, Math.Min(s.Length, c - 80)); b.Append("  line ").Append(l).Append(": ").Append(s.Substring(a, Math.Min(240, s.Length - a))).Append('\n'); if (seen.Count > 6) break; } return b.ToString();
        }
        uint Compile(uint type, string text) { uint s = glCreateShader(type); Source(s, text); glCompileShader(s); glGetShaderiv(s, 0x8B81, out int ok); if (ok == 0) { var log = ShaderLog(s); glDeleteShader(s); throw new Exception((type == 0x8B31 ? "vertex" : "fragment") + " shader does not compile:\n" + log + Around(log, text) + "---- text\n" + Numbered(text)); } return s; }
        Prog Build(GpuProgram p)
        {
            if (p.gpu is Prog g) return g; g = new Prog(); p.gpu = g; var alt = Replace?.Invoke(p); string vs = alt?.vs ?? p.FullVs, fs = alt?.fs ?? p.FullFs;
            try
            {
                uint a = Compile(0x8B31, vs), b = Compile(0x8B30, fs); g.id = glCreateProgram(); glAttachShader(g.id, a); glAttachShader(g.id, b); glLinkProgram(g.id); glDeleteShader(a); glDeleteShader(b); glGetProgramiv(g.id, 0x8B82, out int ok); if (ok == 0) throw new Exception("shaders do not link:\n" + ProgramLog(g.id) + "---- vertex shader\n" + Numbered(vs) + "---- fragment shader\n" + Numbered(fs));
                Use(g.id); glGetProgramiv(g.id, 0x8B86, out int n); var list = new List<Uni>(); int unit = 0; for (uint i = 0; i < n; i++)
                {
                    var name = ActiveUniform(g.id, i, out int size, out uint type); int loc = glGetUniformLocation(g.id, name); if (loc < 0) continue; int k = name.IndexOf('['); if (k > 0) name = name.Substring(0, k); var u = new Uni { name = name, loc = loc, size = size, type = type }; if (Sampler(type)) { if (unit >= work) throw new Exception("too many textures"); u.unit = unit++; glUniform1i(loc, u.unit); } list.Add(u);
                }
                g.unis = list.ToArray(); glGetProgramiv(g.id, 0x8B89, out n); var at = new List<Att>(); for (uint i = 0; i < n; i++) { var name = ActiveAttrib(g.id, i, out _, out uint type); int loc = glGetAttribLocation(g.id, name); if (loc >= 0) at.Add(new Att { name = name, loc = (uint)loc, whole = type == 0x1404 || type == 0x1405 || (type >= 0x8B53 && type <= 0x8B55) || (type >= 0x8DC6 && type <= 0x8DC8) }); } g.atts = at.ToArray(); if (alt != null && alt.pulled) Pull(g, p);
            }
            catch (Exception e) { g.error = e.Message; if (StrictPrograms) throw; if (said.Add(e.Message)) Log(e.Message + "\n(what is drawn with it is left out, as in a browser)"); }
            Errors("building a program"); return g;
        }
        static bool Sampler(uint t) => t == 0x8B5E || t == 0x8B5F || t == 0x8B62 || t == 0x8DC1 || t == 0x8DC4 || t == 0x8DCA || t == 0x8DCB || t == 0x8DCF || t == 0x8DD2 || t == 0x8DD3 || t == 0x8DD7;
        void Use(uint id) { if (program != id) { glUseProgram(id); program = id; } }
        public bool Building(GpuProgram p) => Build(p).error != null;
        public void Prepare(GpuProgram p) => Build(p);
        void Pull(Prog g, GpuProgram p)
        {   // storage buffers with the names the converted text uses
            var l = new List<Pulled>(); foreach (var name in p.inputs) { var q = new Pulled { name = name, info = glGetUniformLocation(g.id, "_I_" + name), value = glGetUniformLocation(g.id, "_V_" + name), block = -1 }; uint b = glGetProgramResourceIndex(g.id, 0x92E6, "_B_" + name); if (b != uint.MaxValue) q.block = (int)b; l.Add(q); } g.pulled = l.ToArray(); g.first = glGetUniformLocation(g.id, "_First");
        }

        // ---- uniform values
        readonly float[] f = new float[4096]; readonly int[] ints = new int[64];
        static int Comps(uint t) => t switch { FLT => 1, 0x8B50 => 2, 0x8B51 => 3, 0x8B52 => 4, 0x1404 => 1, 0x1405 => 1, 0x8B53 => 2, 0x8B54 => 3, 0x8B55 => 4, 0x8B56 => 1, 0x8B5A => 4, 0x8B5B => 9, 0x8B5C => 16, _ => throw new Exception("uniform type 0x" + t.ToString("x")) };
        /// <summary>Writes a uniform value as floats, every element of a list in its own block; gives back how many floats there are.</summary>
        static int Flat(object v, float[] o, int at, int block)
        {
            switch (v)
            {
                case double d: o[at] = (float)d; return 1; case float d: o[at] = d; return 1; case int d: o[at] = d; return 1; case bool d: o[at] = d ? 1 : 0; return 1;
                case Vector2 d: o[at] = (float)d.x; o[at + 1] = (float)d.y; return 2; case Vector3 d: o[at] = (float)d.x; o[at + 1] = (float)d.y; o[at + 2] = (float)d.z; return 3; case Vector4 d: o[at] = (float)d.x; o[at + 1] = (float)d.y; o[at + 2] = (float)d.z; o[at + 3] = (float)d.w; return 4;
                case Matrix4 d: for (int i = 0; i < 16; i++) o[at + i] = (float)d.elements[i]; return 16;
                case float[] d: Array.Copy(d, 0, o, at, d.Length); return d.Length; case double[] d: for (int i = 0; i < d.Length; i++) o[at + i] = (float)d[i]; return d.Length; case int[] d: for (int i = 0; i < d.Length; i++) o[at + i] = d[i]; return d.Length;
                case Array d: { int n = 0; foreach (var x in d) { Flat(x, o, at + n, block); n += x is double || x is float || x is int || x is bool ? 1 : block; } return n; }
                case IArr d: { int n = 0; for (int i = 0; i < d.Count; i++) { var x = d.GetAt(i); Flat(x, o, at + n, block); n += x is double || x is float || x is int || x is bool ? 1 : block; } return n; }
                default: throw new Exception("a uniform holds " + (v == null ? "nothing" : v.GetType().ToString()));
            }
        }
        void Set(Uni u, int n)
        {
            int c = Comps(u.type); if (n > u.size * c) n = u.size * c; if (n == u.n) { bool same = true; for (int i = 0; i < n; i++) if (BitConverter.SingleToInt32Bits(u.last[i]) != BitConverter.SingleToInt32Bits(f[i])) { same = false; break; } if (same) return; }
            u.last ??= new float[u.size * c]; Array.Copy(f, u.last, n); u.n = n; int k = n / c; if (k == 0) { Once("uniform " + u.name + " has too few numbers"); return; }
            switch (u.type)
            {
                case FLT: glUniform1fv(u.loc, k, f); break; case 0x8B50: glUniform2fv(u.loc, k, f); break; case 0x8B51: glUniform3fv(u.loc, k, f); break; case 0x8B52: glUniform4fv(u.loc, k, f); break; case 0x8B5A: glUniformMatrix2fv(u.loc, k, 0, f); break; case 0x8B5B: glUniformMatrix3fv(u.loc, k, 0, f); break; case 0x8B5C: glUniformMatrix4fv(u.loc, k, 0, f); break;
                default: for (int i = 0; i < n; i++) ints[i] = (int)f[i]; if (c == 1) { if (u.type == 0x1405) glUniform1uiv(u.loc, k, ints); else glUniform1iv(u.loc, k, ints); } else if (c == 2) glUniform2iv(u.loc, k, ints); else if (c == 3) glUniform3iv(u.loc, k, ints); else glUniform4iv(u.loc, k, ints); break;
            }
        }
        readonly Matrix4 mv = new Matrix4();
        void SetValues(Prog g, DrawCall d)
        {
            foreach (var u in g.unis)
            {
                if (u.unit >= 0) { Uniform s = d.material.uniforms.get(u.name); uint target = u.type == 0x8B5F || u.type == 0x8DCB || u.type == 0x8DD3 ? TEX3D : u.type == 0x8DC1 || u.type == 0x8DC4 || u.type == 0x8DCF || u.type == 0x8DD7 ? TEX2DA : TEX2D; bool shadow = u.type == 0x8B62 || u.type == 0x8DC4; var t = s?.Raw as Texture; uint id = t == null ? 0 : Id(t, target); if (id == 0) id = target == TEX3D ? empty3 : target == TEX2DA ? emptyA : shadow ? emptyS : empty2; else if (cur != null && t.target == cur && !(t == cur.depthTexture && !d.depthTest)) Once("a target is read while it is drawn to: " + u.name + " in program " + Short(d.program)); Bind(u.unit, target, id); continue; }
                int n; if (u.name == "modelMatrix") n = Flat(d.mesh.matrixWorld, f, 0, 16); else if (u.name == "viewMatrix") n = Flat(d.camera.matrixWorldInverse, f, 0, 16); else if (u.name == "projectionMatrix") n = Flat(d.camera.projectionMatrix, f, 0, 16);
                else if (u.name == "cameraPosition") { var e = d.camera.matrixWorld.elements; for (int i = 0; i < 3; i++) f[i] = (float)e[12 + i]; n = 3; }
                else if (u.name == "modelViewMatrix") n = Flat(mv.multiplyMatrices(d.camera.matrixWorldInverse, d.mesh.matrixWorld), f, 0, 16);
                else if (u.name == "normalMatrix")
                {   // the transposed inverse of the upper left part: each column is the cross product of the other two over the determinant
                    var e = mv.multiplyMatrices(d.camera.matrixWorldInverse, d.mesh.matrixWorld).elements; double q = 0; for (int i = 0; i < 3; i++) { int a = (i + 1) % 3 * 4, b = (i + 2) % 3 * 4; for (int k = 0; k < 3; k++) f[i * 3 + k] = (float)(e[a + (k + 1) % 3] * e[b + (k + 2) % 3] - e[a + (k + 2) % 3] * e[b + (k + 1) % 3]); }
                    for (int k = 0; k < 3; k++) q += e[k] * f[k]; for (int i = 0; i < 9; i++) f[i] = q == 0 ? 0 : (float)(f[i] / q); n = 9;
                }
                else
                {
                    var s = d.material.uniforms.get(u.name); if (s == null) { if (u.name[0] != '_') Once("no value for uniform " + u.name + " in program " + Short(d.program)); continue; }
                    if (s is Uniform<double> a) { f[0] = (float)a.value; n = 1; } else if (s is Uniform<int> b) { f[0] = b.value; n = 1; } else if (s is Uniform<bool> c) { f[0] = c.value ? 1 : 0; n = 1; } else if (s is Uniform<float> e) { f[0] = e.value; n = 1; } else { var raw = s.Raw; if (raw == null) { Once("uniform " + u.name + " is null in program " + Short(d.program)); continue; } n = Flat(raw, f, 0, Comps(u.type)); }
                }
                Set(u, n);
            }
        }
        static string Short(GpuProgram p) { uint h = 2166136261; foreach (char c in p.key) h = (h ^ c) * 16777619; return h.ToString("x8"); }

        // ---- buffers
        sealed class Buf { public uint id; public int version, bytes; }
        Buf Send(GpuArray s, uint target)
        {
            var b = s.gpu as Buf; if (b != null && b.version == s.version) return b; int size = Size(s.array), all = s.array.Length * size, padded = (all + 3) & ~3; if (b == null) { b = new Buf(); glGenBuffers(1, out b.id); s.gpu = b; }
            glBindBuffer(target, b.id); if (b.bytes != padded || b.version == 0) { glBufferData(target, (IntPtr)Math.Max(4, padded), IntPtr.Zero, s.usage == THREE.DynamicDrawUsage ? 0x88E8u : 0x88E4u); b.bytes = padded; Pin(s.array, p => { if (all > 0) glBufferSubData(target, IntPtr.Zero, (IntPtr)all, p); }); }
            else { int from = 0, to = s.array.Length; if (s.upto >= 0) { from = Math.Max(0, s.from); to = Math.Min(s.array.Length, s.upto); } if (to > from) Pin(s.array, p => glBufferSubData(target, (IntPtr)(from * size), (IntPtr)((to - from) * size), p + from * size)); }
            s.clearUpdateRanges(); b.version = s.version; return b;
        }
        void Inputs(Prog g, DrawCall d)
        {
            foreach (var a in g.atts)
            {
                int k = 0; while (k < d.inputCount && d.inputs[k].name != a.name) k++; if (k == d.inputCount) { if (!a.name.StartsWith("gl_", StringComparison.Ordinal)) Fail("the draw has no input " + a.name); continue; } var i = d.inputs[k]; if (i.at == null) { glDisableVertexAttribArray(a.loc); glVertexAttrib4f(a.loc, i.x, i.y, i.z, i.w); continue; }
                var s = i.at.Store; var b = Send(s, ARR); glBindBuffer(ARR, b.id); int size = Size(s.array), stride = (i.at.data != null ? i.at.data.stride : i.at.itemSize) * size; uint kind = Kind(s.array); glEnableVertexAttribArray(a.loc); if (a.whole) glVertexAttribIPointer(a.loc, i.at.itemSize, kind, stride, (IntPtr)(i.at.offset * size)); else glVertexAttribPointer(a.loc, i.at.itemSize, kind, (byte)(i.at.normalized ? 1 : 0), stride, (IntPtr)(i.at.offset * size)); glVertexAttribDivisor(a.loc, (uint)i.at.divisor);
            }
        }
        /// <summary>Kind of the numbers of an input as the converted shaders know it.</summary>
        public static int PullKind(BufferAttribute a) => Code(a.Store.array) switch { TypeCode.Single => 0, TypeCode.Byte => a.normalized ? 1 : 2, TypeCode.SByte => a.normalized ? 3 : 4, TypeCode.UInt16 => a.normalized ? 5 : 6, TypeCode.Int16 => a.normalized ? 7 : 8, _ => throw new Exception("a vertex input holds " + a.Store.array.GetType()) };
        void PullInputs(Prog g, DrawCall d)
        {
            for (int j = 0; j < g.pulled.Length; j++)
            {
                var q = g.pulled[j]; int k = 0; while (d.inputs[k].name != q.name) k++; var i = d.inputs[k]; if (i.at == null) { if (q.info >= 0) glUniform4iv(q.info, 1, new[] { 0, 0, -1, 0 }); if (q.value >= 0) glUniform4fv(q.value, 1, new[] { i.x, i.y, i.z, i.w }); if (q.block >= 0) glBindBufferBase(SSBO, (uint)q.block, zero.id); continue; }
                var s = i.at.Store; var b = Send(s, ARR); int size = Size(s.array); if (q.info >= 0) glUniform4iv(q.info, 1, new[] { i.at.offset * size, (i.at.data != null ? i.at.data.stride : i.at.itemSize) * size, PullKind(i.at) * 8 + i.at.itemSize, i.at.divisor }); if (q.block >= 0) glBindBufferBase(SSBO, (uint)q.block, b.id);
            }
            if (g.first >= 0) glUniform1i(g.first, d.index == null ? d.first : 0);
        }
        Buf zero_; Buf zero { get { if (zero_ == null) { zero_ = new Buf { bytes = 256 }; glGenBuffers(1, out zero_.id); glBindBuffer(ARR, zero_.id); Pin(new byte[256], p => glBufferData(ARR, (IntPtr)256, p, 0x88E4)); } return zero_; } }

        // ---- textures
        sealed class Tex { public uint id, target; public int version = -1, w, h, d, levels, internalFormat; public bool own = true, filled; public float aniso = 1; }
        static void Format(Texture t, out uint inside, out uint format, out uint type)
        {
            int f = t.format, y = t.type; if (t is DepthTexture || f == THREE.DepthFormat) { bool fl = y == THREE.FloatType; inside = fl ? 0x8CACu : 0x81A6u; format = 0x1902; type = fl ? FLT : 0x1405; return; }
            int k = y == THREE.UnsignedByteType ? 0 : y == THREE.HalfFloatType ? 1 : y == THREE.FloatType ? 2 : throw new Exception("texture type " + y); type = k == 0 ? U8 : k == 1 ? HALF : FLT;
            if (f == THREE.RGBAFormat) { inside = k == 0 ? 0x8058u : k == 1 ? 0x881Au : 0x8814u; format = RGBA; } else if (f == THREE.RedFormat) { inside = k == 0 ? 0x8229u : k == 1 ? 0x822Du : 0x822Eu; format = 0x1903; } else if (f == THREE.RGFormat) { inside = k == 0 ? 0x822Bu : k == 1 ? 0x822Fu : 0x8230u; format = 0x8227; } else throw new Exception("texture format " + f);
        }
        static int Levels(int w, int h, int d = 1) { int m = Math.Max(w, Math.Max(h, d)), n = 1; while (m > 1) { m >>= 1; n++; } return n; }
        static bool WantsMips(Texture t) => t.minFilter != THREE.NearestFilter && t.minFilter != THREE.LinearFilter;
        void Sampling(Texture t, uint target, float aniso = -1)
        {
            int W(int w) => w == THREE.RepeatWrapping ? 0x2901 : w == THREE.MirroredRepeatWrapping ? 0x8370 : 0x812F; int F(int m) => m switch { THREE.NearestFilter => 0x2600, THREE.LinearFilter => 0x2601, 1004 => 0x2700, 1005 => 0x2702, THREE.LinearMipmapNearestFilter => 0x2701, THREE.LinearMipmapLinearFilter => 0x2703, _ => throw new Exception("texture filter " + m) };
            glTexParameteri(target, 0x2802, W(t.wrapS)); glTexParameteri(target, 0x2803, W(t.wrapT)); if (target != TEX2D) glTexParameteri(target, 0x8072, W(t.wrapR)); glTexParameteri(target, 0x2800, F(t.magFilter)); glTexParameteri(target, 0x2801, F(t.minFilter)); if (t.compareFunction != 0) { glTexParameteri(target, 0x884C, 0x884E); glTexParameteri(target, 0x884D, t.compareFunction); }
            float an = aniso >= 0 ? aniso : (float)t.anisotropy; if (an > 1 && MaxAnisotropy > 1 && t.magFilter != THREE.NearestFilter && WantsMips(t)) glTexParameterf(target, 0x84FE, Math.Min(an, MaxAnisotropy));
        }
        uint Id(Texture t, uint target)
        {
            if (t.target != null) { var g = t.target.gpu as Fbo; if (g == null) return 0; if (t == t.target.depthTexture) return g.depthTex; int i = Array.IndexOf(t.target.textures, t); return i < 0 ? 0 : g.tex[i]; }
            var x = t.gpu as Tex; if (x != null && (!x.own || x.version == t.version)) return x.target == target ? x.id : 0; if (t.version == 0 || t.data == null) { if (t is DataArrayTexture) Once("an array texture is still empty (" + t.width + "x" + t.height + "x" + t.depth + "), use Layers/Layer or Bind"); return 0; }
            Upload(t, target); return ((Tex)t.gpu).id;
        }
        void Upload(Texture t, uint target)
        {
            Format(t, out uint inside, out uint format, out uint type); if (target == TEX2DA) throw new Exception("array textures are filled with Layer"); int need = t.width * t.height * t.depth * (format == RGBA ? 4 : format == 0x8227 ? 2 : 1); if (t.data.Length < need) throw new Exception("a texture of " + t.width + "x" + t.height + " needs " + need + " numbers but has " + t.data.Length); if (Size(t.data) != (type == U8 ? 1 : type == HALF ? 2 : 4)) throw new Exception("a texture of type " + t.type + " holds " + t.data.GetType());
            int levels = t.generateMipmaps && WantsMips(t) ? Levels(t.width, t.height, target == TEX3D ? t.depth : 1) : 1; var x = t.gpu as Tex; if (x != null && (x.w != t.width || x.h != t.height || x.d != t.depth || x.levels != levels || x.internalFormat != (int)inside)) { Kill(x); x = null; }
            if (x == null) { x = new Tex { target = target, w = t.width, h = t.height, d = t.depth, levels = levels, internalFormat = (int)inside }; glGenTextures(1, out x.id); t.gpu = x; Bind(work, target, x.id); if (target == TEX3D) glTexStorage3D(target, levels, inside, t.width, t.height, t.depth); else glTexStorage2D(target, levels, inside, t.width, t.height); }
            Bind(work, target, x.id); Unit(work); Sampling(t, target); var data = t.data; if (t.flipY) { data = (Array)data.Clone(); int row = data.Length / t.height; for (int y = 0; y < t.height; y++) Array.Copy(t.data, (t.height - 1 - y) * row, data, y * row, row); }
            Pin(data, p => { if (target == TEX3D) glTexSubImage3D(target, 0, 0, 0, 0, t.width, t.height, t.depth, format, type, p); else glTexSubImage2D(target, 0, 0, 0, t.width, t.height, format, type, p); }); if (levels > 1) glGenerateMipmap(target); x.version = t.version; Errors("sending a texture " + t.width + "x" + t.height);
        }
        /// <summary>Makes room for the layers of an array texture: BC3 blocks, or plain RGBA bytes if compressed is false.</summary>
        public void Layers(DataArrayTexture t, bool compressed = true)
        {
            if (compressed && !s3tc) throw new Exception("this OpenGL cannot read BC3"); if (t.gpu is Tex old) Kill(old); var x = new Tex { target = TEX2DA, w = t.width, h = t.height, d = t.depth, levels = Levels(t.width, t.height), internalFormat = compressed ? (t.srgb ? 0x8C4F : 0x83F3) : t.srgb ? 0x8C43 : 0x8058 }; glGenTextures(1, out x.id); t.gpu = x; Bind(work, TEX2DA, x.id); Unit(work); glTexStorage3D(TEX2DA, x.levels, (uint)x.internalFormat, t.width, t.height, t.depth); Sampling(t, TEX2DA); x.version = t.version; Errors("making an array texture");
        }
        /// <summary>Fills one step (mip) of one layer, in the kind of numbers chosen with Layers; first row = bottom row, as in the game.</summary>
        public void Layer(DataArrayTexture t, int layer, int mip, byte[] data)
        {
            if (!(t.gpu is Tex x)) { Layers(t); x = (Tex)t.gpu; } Bind(work, TEX2DA, x.id); Unit(work); int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip); bool c = x.internalFormat == 0x8C4F || x.internalFormat == 0x83F3; int need = c ? ((w + 3) / 4) * ((h + 3) / 4) * 16 : w * h * 4; if (data.Length < need) throw new Exception("layer " + layer + " step " + mip + " needs " + need + " bytes but has " + data.Length);
            Pin(data, p => { if (c) glCompressedTexSubImage3D(TEX2DA, mip, 0, 0, layer, w, h, 1, (uint)x.internalFormat, need, p); else glTexSubImage3D(TEX2DA, mip, 0, 0, layer, w, h, 1, RGBA, U8, p); }); x.filled = true; Errors("filling layer " + layer);
        }
        /// <summary>Works out the smaller steps of plain layers.</summary>
        public void LayerMips(DataArrayTexture t) { Bind(work, TEX2DA, ((Tex)t.gpu).id); Unit(work); glGenerateMipmap(TEX2DA); Errors("steps of an array texture"); }
        /// <summary>Uses a texture made elsewhere in the same OpenGL context.</summary>
        public void Bind(Texture t, uint id) => t.gpu = new Tex { id = id, target = t is DataArrayTexture ? TEX2DA : t.depth > 1 ? TEX3D : TEX2D, own = false };
        void Kill(Tex x) { if (x.own && x.id != 0) { Forget(x.id); glDeleteTextures(1, ref x.id); x.id = 0; } }
        void Forget(uint id) { for (int i = 0; i < units; i++) if (bound[i] == id) { Unit(i); glBindTexture(boundTo[i], 0); bound[i] = 0; boundTo[i] = 0; } }

        // ---- targets
        sealed class Fbo { public uint id, depthTex, depthRb; public uint[] tex; public int w, h, layers, layer = -1, levels = 1; public bool volume; }
        Fbo Make(RenderTarget t)
        {
            var g = new Fbo { w = t.width, h = t.height, layers = Math.Max(1, t.depth), volume = t.depth > 1, tex = new uint[t.textures.Length] }; t.gpu = g; glGenFramebuffers(1, out g.id); glBindFramebuffer(FB, g.id); uint target = g.volume ? TEX3D : TEX2D;
            for (int i = 0; i < g.tex.Length; i++)
            {
                var c = t.textures[i]; Format(c, out uint inside, out _, out _); g.levels = c.generateMipmaps && WantsMips(c) ? Levels(g.w, g.h, g.volume ? g.layers : 1) : 1; glGenTextures(1, out g.tex[i]); Bind(work, target, g.tex[i]); Unit(work); if (g.volume) glTexStorage3D(target, g.levels, inside, g.w, g.h, g.layers); else glTexStorage2D(target, g.levels, inside, g.w, g.h); Sampling(c, target); if (g.volume) glFramebufferTextureLayer(FB, COLOR0 + (uint)i, g.tex[i], 0, 0); else glFramebufferTexture2D(FB, COLOR0 + (uint)i, target, g.tex[i], 0);
            }
            if (t.depthTexture != null) { Format(t.depthTexture, out uint inside, out _, out _); glGenTextures(1, out g.depthTex); Bind(work, TEX2D, g.depthTex); Unit(work); glTexStorage2D(TEX2D, 1, inside, g.w, g.h); Sampling(t.depthTexture, TEX2D); glFramebufferTexture2D(FB, DEPTH_AT, TEX2D, g.depthTex, 0); }
            else if (t.depthBuffer) { glGenRenderbuffers(1, out g.depthRb); glBindRenderbuffer(RB, g.depthRb); glRenderbufferStorage(RB, 0x81A6, g.w, g.h); glFramebufferRenderbuffer(FB, DEPTH_AT, RB, g.depthRb); }
            var bufs = new uint[g.tex.Length]; for (int i = 0; i < bufs.Length; i++) bufs[i] = COLOR0 + (uint)i; glDrawBuffers(bufs.Length, bufs); uint st = glCheckFramebufferStatus(FB); if (st != 0x8CD5) Fail("target " + t.width + "x" + t.height + " cannot be drawn to (0x" + st.ToString("x") + ")");
            glDisable(0x0C11); glColorMask(1, 1, 1, 1); glDepthMask(1); glClearColor(0, 0, 0, 0); glClearDepthf(1); if (g.volume) for (int z = 0; z < g.layers; z++) { for (int i = 0; i < g.tex.Length; i++) glFramebufferTextureLayer(FB, COLOR0 + (uint)i, g.tex[i], 0, z); glClear(0x4000); } else glClear(0x4100); g.layer = g.volume ? g.layers - 1 : 0; masks = -1; if (scissorOn) glEnable(0x0C11); Errors("making a target " + t.width + "x" + t.height); return g;
        }
        bool scissorOn; int masks = -1;
        public void SetTarget(RenderTarget t, int layer)
        {
            cur = t; curLayer = layer; if (t == null) { curF = screen; glBindFramebuffer(FB, screen.id); return; } curF = t.gpu as Fbo ?? Make(t); glBindFramebuffer(FB, curF.id); if (curF.volume && curF.layer != layer) { for (int i = 0; i < curF.tex.Length; i++) glFramebufferTextureLayer(FB, COLOR0 + (uint)i, curF.tex[i], 0, layer); curF.layer = layer; }
        }
        public void Viewport(int x, int y, int w, int h) { if (cur == null && (x + w > Width || y + h > Height)) { Resize(Math.Max(Width, x + w), Math.Max(Height, y + h)); glBindFramebuffer(FB, screen.id); } glViewport(x, y, w, h); }
        public void Scissor(bool on, int x, int y, int w, int h) { scissorOn = on; if (on) { glEnable(0x0C11); glScissor(x, y, w, h); } else glDisable(0x0C11); }
        public void Clear(bool color, float r, float g, float b, float a, bool depth) { uint m = 0; if (color) { glColorMask(1, 1, 1, 1); glClearColor(r, g, b, a); m |= 0x4000; } if (depth) { glDepthMask(1); glClearDepthf(1); m |= 0x100; } masks = -1; if (m != 0) glClear(m); }
        public void CopyDepth(RenderTarget from, RenderTarget to)
        {
            var a = from.gpu as Fbo ?? Make(from); var b = to.gpu as Fbo ?? Make(to); glDisable(0x0C11); glBindFramebuffer(RFB, a.id); glBindFramebuffer(DFB, b.id); glBlitFramebuffer(0, 0, a.w, a.h, 0, 0, b.w, b.h, 0x100, 0x2600); glBindFramebuffer(FB, curF.id); if (scissorOn) glEnable(0x0C11); Errors("copying depth");
        }
        public void Mipmaps(Texture t) { var g = t.target?.gpu as Fbo; if (g == null || g.levels < 2) return; int i = Array.IndexOf(t.target.textures, t); uint k = g.volume ? TEX3D : TEX2D; Bind(work, k, g.tex[i]); Unit(work); glGenerateMipmap(k); Errors("smaller steps of a target"); }

        public void Draw(DrawCall d)
        {
            var g = Build(d.program); if (g.error != null) return; Use(g.id); SetValues(g, d); if (g.pulled != null) PullInputs(g, d); else Inputs(g, d); Buf ix = d.index != null ? Send(d.index.Store, IDX) : null; if (ix != null) glBindBuffer(IDX, ix.id);
            if (d.blend) { glEnable(0x0BE2); uint s = Factor(d.src), t = Factor(d.dst), sa = s, ta = t; if (d.material.blending == THREE.NormalBlending || d.material.blending == THREE.AdditiveBlending) sa = 1; /* as the library does it */ glBlendFuncSeparate(s, t, sa, ta); } else glDisable(0x0BE2);
            if (d.depthTest) { glEnable(0x0B71); glDepthFunc(Func(d.depthFunc)); } else glDisable(0x0B71); int m = (d.colorWrite ? 1 : 0) | (d.depthWrite ? 2 : 0); if (m != masks) { byte c = (byte)(d.colorWrite ? 1 : 0); glColorMask(c, c, c, c); glDepthMask((byte)(d.depthWrite ? 1 : 0)); masks = m; }
            if (d.side == THREE.DoubleSide) glDisable(0x0B44); else { glEnable(0x0B44); glCullFace(d.side == THREE.BackSide ? 0x404u : 0x405u); }
            if (ix != null) { int size = Size(d.index.array); uint kind = Kind(d.index.array); if (d.instances > 0) glDrawElementsInstanced(4, d.count, kind, (IntPtr)(d.first * size), d.instances); else glDrawElements(4, d.count, kind, (IntPtr)(d.first * size)); } else { int first = g.pulled != null ? 0 : d.first; if (d.instances > 0) glDrawArraysInstanced(4, first, d.count, d.instances); else glDrawArrays(4, first, d.count); }
            if (Check) { uint e = glGetError(); if (e != 0) { while (glGetError() != 0) { } Fail("OpenGL error 0x" + e.ToString("x") + " while drawing " + d.count + " x " + d.instances + " with program " + Short(d.program) + "\n" + Numbered(d.program.vs)); } }
            Draws++; Triangles += d.count / 3 * Math.Max(1, d.instances); Drawn?.Invoke(d, Draws);
        }

        public void Read(RenderTarget t, int x, int y, int w, int h, Action<byte[]> done) { var b = ReadBytes(t, x, y, w, h); if (done != null) answers.Enqueue(() => done(b)); }
        /// <summary>Hands over what was read. BeginFrame and EndFrame do it too.</summary>
        public void Pump() { int n = answers.Count; while (n-- > 0) answers.Dequeue()(); }
        public void BeginFrame() { Draws = 0; Triangles = 0; Pump(); }
        public void EndFrame() { glFlush(); Errors("the frame"); Pump(); }

        // ---- looking at results
        void Attach(RenderTarget t, int texture, int layer, int mip, bool depth)
        {
            glBindFramebuffer(RFB, reader); if (depth) return; uint id = t == null ? screen.tex[0] : (t.gpu as Fbo ?? throw new Exception("this target was never drawn")).tex[texture]; if (t != null && t.depth > 1) glFramebufferTextureLayer(RFB, COLOR0, id, mip, layer); else glFramebufferTexture2D(RFB, COLOR0, TEX2D, id, mip); glReadBuffer(COLOR0);
        }
        /// <summary>RGBA bytes, bottom row first; t null: the screen picture.</summary>
        public byte[] ReadBytes(RenderTarget t, int x, int y, int w, int h, int texture = 0, int layer = 0, int mip = 0)
        {
            if (t != null && t.textures[texture].type != THREE.UnsignedByteType) { var v = ReadFloats(t, texture, layer, mip, x, y, w, h); var o = new byte[v.Length]; for (int i = 0; i < o.Length; i++) o[i] = (byte)Math.Max(0, Math.Min(255, v[i] * 255 + 0.5f)); return o; }
            var b = new byte[w * h * 4]; Attach(t, texture, layer, mip, false); Pin(b, p => glReadPixels(x, y, w, h, RGBA, U8, p)); glBindFramebuffer(FB, curF.id); Errors("reading a target"); return b;
        }
        /// <summary>RGBA floats of any colour target, bottom row first. w = 0: everything.</summary>
        public float[] ReadFloats(RenderTarget t, int texture = 0, int layer = 0, int mip = 0, int x = 0, int y = 0, int w = 0, int h = 0)
        {
            if (w == 0) { w = Math.Max(1, (t?.width ?? Width) >> mip); h = Math.Max(1, (t?.height ?? Height) >> mip); } if (t == null || t.textures[texture].type == THREE.UnsignedByteType) { var b = ReadBytes(t, x, y, w, h, texture, layer, mip); var o = new float[b.Length]; for (int i = 0; i < o.Length; i++) o[i] = b[i] / 255f; return o; }
            var v = new float[w * h * 4]; Attach(t, texture, layer, mip, false); Pin(v, p => glReadPixels(x, y, w, h, RGBA, FLT, p)); glBindFramebuffer(FB, curF.id); Errors("reading a target"); return v;
        }
        uint depthProg, depthOut, depthFbo; int depthW, depthH;
        /// <summary>The depth texture of a target as numbers 0..1, bottom row first.</summary>
        public float[] ReadDepth(RenderTarget t)
        {
            var g = t.gpu as Fbo; if (g == null || g.depthTex == 0) throw new Exception("no depth texture to read"); if (depthProg == 0) { uint a = Compile(0x8B31, "#version 300 es\nvoid main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(p*2.-1.,0.,1.);}"), b = Compile(0x8B30, "#version 300 es\nprecision highp float; uniform highp sampler2D t; layout(location=0) out vec4 o; void main(){o=texelFetch(t,ivec2(gl_FragCoord.xy),0);}"); depthProg = glCreateProgram(); glAttachShader(depthProg, a); glAttachShader(depthProg, b); glLinkProgram(depthProg); }
            if (depthW != g.w || depthH != g.h) { if (depthOut != 0) { Forget(depthOut); glDeleteTextures(1, ref depthOut); glDeleteFramebuffers(1, ref depthFbo); } glGenTextures(1, out depthOut); Bind(work, TEX2D, depthOut); Unit(work); glTexStorage2D(TEX2D, 1, 0x8814, g.w, g.h); glGenFramebuffers(1, out depthFbo); glBindFramebuffer(FB, depthFbo); glFramebufferTexture2D(FB, COLOR0, TEX2D, depthOut, 0); depthW = g.w; depthH = g.h; }
            var view = new int[4]; glGetIntegerv(0x0BA2, view); glBindFramebuffer(FB, depthFbo); glViewport(0, 0, g.w, g.h); glDisable(0x0C11); glDisable(0x0BE2); glDisable(0x0B71); glDisable(0x0B44); glColorMask(1, 1, 1, 1); masks = -1; Use(depthProg); glUniform1i(glGetUniformLocation(depthProg, "t"), work); Bind(work, TEX2D, g.depthTex); Unit(work); if (t.depthTexture.compareFunction != 0) glTexParameteri(TEX2D, 0x884C, 0); glTexParameteri(TEX2D, 0x2800, 0x2600); glTexParameteri(TEX2D, 0x2801, 0x2600);
            glDrawArrays(4, 0, 3); Sampling(t.depthTexture, TEX2D); var v = new float[g.w * g.h * 4]; Pin(v, p => glReadPixels(0, 0, g.w, g.h, RGBA, FLT, p)); glBindFramebuffer(FB, curF.id); glViewport(view[0], view[1], view[2], view[3]); if (scissorOn) glEnable(0x0C11); Errors("reading depth"); var o = new float[g.w * g.h]; for (int i = 0; i < o.Length; i++) o[i] = v[i * 4]; return o;
        }
        public void SaveScreen(string file) => Png(file, Width, Height, ReadBytes(null, 0, 0, Width, Height), false);
        /// <summary>Saves a target as a picture. Bytes go out as they are; floating point targets are multiplied with exposure and brought to a display curve. depth: the depth texture, dark = near.</summary>
        public void SavePng(RenderTarget t, string file, int texture = 0, int layer = 0, int mip = 0, double exposure = 1, bool depth = false, bool alpha = false)
        {
            if (t == null) { SaveScreen(file); return; } int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip); byte[] b; if (depth) { var z = ReadDepth(t); float a = 1, c = 0; foreach (var q in z) { if (q < a) a = q; if (q > c) c = q; } b = new byte[z.Length * 4]; for (int i = 0; i < z.Length; i++) { byte q = (byte)(c > a ? (z[i] - a) / (c - a) * 255 : 0); b[i * 4] = b[i * 4 + 1] = b[i * 4 + 2] = q; b[i * 4 + 3] = 255; } }
            else if (t.textures[texture].type == THREE.UnsignedByteType) b = ReadBytes(t, 0, 0, w, h, texture, layer, mip); else { var v = ReadFloats(t, texture, layer, mip); b = new byte[v.Length]; for (int i = 0; i < v.Length; i++) b[i] = (byte)Math.Max(0, Math.Min(255, (i & 3) == 3 ? v[i] * 255 : Math.Pow(Math.Max(0, v[i] * exposure), 1 / 2.2) * 255)); }
            Png(file, w, h, b, alpha);
        }
        /// <summary>Writes RGBA bytes (bottom row first) as a PNG file.</summary>
        public static void Png(string file, int w, int h, byte[] rgba, bool alpha)
        {
            int n = alpha ? 4 : 3; var raw = new byte[(w * n + 1) * h]; for (int y = 0; y < h; y++) { int o = y * (w * n + 1) + 1, s = (h - 1 - y) * w * 4; for (int x = 0; x < w; x++) for (int c = 0; c < n; c++) raw[o + x * n + c] = rgba[s + x * 4 + c]; }
            using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); void Chunk(string type, byte[] d) { var t = new byte[4 + d.Length]; Encoding.ASCII.GetBytes(type).CopyTo(t, 0); d.CopyTo(t, 4); uint c = 0xffffffff; foreach (byte q in t) { c ^= q; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; } f.Write(Big(d.Length)); f.Write(t); f.Write(Big((int)~c)); }
            var head = new byte[13]; Big(w).CopyTo(head, 0); Big(h).CopyTo(head, 4); head[8] = 8; head[9] = (byte)(alpha ? 6 : 2); Chunk("IHDR", head); using (var m = new MemoryStream()) { using (var z = new ZLibStream(m, CompressionLevel.Fastest, true)) z.Write(raw); Chunk("IDAT", m.ToArray()); } Chunk("IEND", new byte[0]);
        }
        static byte[] Big(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

        // ---- letting go
        void Free(GpuArray a) { if (a?.gpu is Buf b) { glDeleteBuffers(1, ref b.id); a.gpu = null; } }
        public void Free(BufferGeometry g) { if (dead) return; foreach (var k in g.attributes) Free(k._1.Store); Free(g.index?.Store); }
        public void Free(Texture t) { if (dead) return; if (t.target != null) return; if (t.gpu is Tex x) { Kill(x); t.gpu = null; } }
        void Drop(Fbo g) { glDeleteFramebuffers(1, ref g.id); for (int i = 0; i < g.tex.Length; i++) { Forget(g.tex[i]); glDeleteTextures(1, ref g.tex[i]); } if (g.depthTex != 0) { Forget(g.depthTex); glDeleteTextures(1, ref g.depthTex); } if (g.depthRb != 0) glDeleteRenderbuffers(1, ref g.depthRb); }
        public void Free(RenderTarget t) { if (dead || !(t.gpu is Fbo g)) return; if (cur == t) SetTarget(null, 0); Drop(g); t.gpu = null; }
        public void MakeCurrent() => Egl.Current(ctx);
        public void Dispose() { if (dead) return; dead = true; Egl.Destroy(ctx); }
    }
}
