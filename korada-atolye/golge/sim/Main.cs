// Runs the game's Unity side (GpuUnity) on the stand-in for UnityEngine and plays recorded browser frames through it.
//   dotnet bin/sim.dll prepare frame..        converts and compiles every shader the frames need
//   dotnet bin/sim.dll run frame [pngdir] [iso] [quiet] [only=text] [gamma|turnview|turncut|turnread|noflip|forward|sync|strictcmp|convclear]
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Text.Json; using Korada.Three; using Korada.Three.Host; using UnityEngine.Experimental.Rendering; using UE = UnityEngine; using RT = UnityEngine.RenderTexture;

sealed class UnityProbe : IProbe
{
    public GpuUnity g; float[] N(Texture t, int mip, int layer) { g.Flush(); return UE.Rendering.AsyncGPUReadback.Numbers((UE.RenderTexture)g.Native(t), mip, layer); } public float[] Colour(RenderTarget t, int x, int layer, int mip) => N(t.textures[x], mip, layer); public float[] Depth(RenderTarget t) => N(t.depthTexture, 0, 0);
    public byte[] Screen(int w, int h) { g.Flush(); return UE.Rendering.AsyncGPUReadback.Numbers(g.Picture, 0, 0).Select(x => (byte)(x * 255 + 0.5f)).ToArray(); }
}
sealed class GlesProbe : IProbe { public GpuGles g; public float[] Colour(RenderTarget t, int x, int layer, int mip) => g.ReadFloats(t, x, layer, mip); public float[] Depth(RenderTarget t) => g.ReadDepth(t); public byte[] Screen(int w, int h) => g.ReadBytes(null, 0, 0, w, h); }
static class P
{
    const string Dir = "/tmp/claude-0/s/501060920150/scratchpad/gpu/"; static string Golge => Dir + "sim/Resources/golge";
    static int Main(string[] a)
    {
        Sim.Resources = Dir + "sim/Resources"; if (a[0] == "prepare")
        {
            // the replay's own programs (they fill targets) next to the game's
            var fill = new List<object>(); for (int n = 0; n < 4; n++) foreach (var z in new[] { false, true }) if (n > 0 || z) fill.Add(new { vs = Replay.FillVs, fs = Replay.FillFs(n, z) }); Directory.CreateDirectory(Golge); File.WriteAllText(Dir + "sim/progs.json", JsonSerializer.Serialize(new { progs = fill }));
            var p = Process.Start(new ProcessStartInfo("python3", Dir + "conv/golge.py " + string.Join(" ", a[1..].Select(f => Path.GetFullPath(f.EndsWith(".json") ? f : f + ".json"))) + " " + Dir + "sim/progs.json " + Golge)); p.WaitForExit(); Console.WriteLine("golge.py " + p.ExitCode); UE.Shader.Prepare(Directory.GetFiles(Golge, "*.shader")); return 0;
        }
        string png = null; var opts = a.Length > 2 ? a[2..] : new string[0]; foreach (var s in opts) switch (s) { case "gamma": Sim.GammaArrays = true; UE.QualitySettings.activeColorSpace = UE.ColorSpace.Gamma; break; case "turnview": Sim.TurnView = true; break; case "turncut": Sim.TurnCut = true; break; case "turnread": Sim.TurnRead = true; break; case "noflip": Sim.FlipWinding = false; break; case "forward": Sim.ReversedZ = false; break; case "sync": Sim.NoAsyncRead = true; break; case "strictcmp": Sim.StrictCompare = true; break; case "convclear": Sim.ConvertClear = true; break; default: if (!s.Contains('=') && s != "iso" && s != "quiet") png = s; break; }
        if (a[0] == "screen") return ScreenTest(a[1]);
        if (a[0] == "editor") { UnityEditor.ShaderUtil.Background = !a.Contains("nobackground"); return EditorTest(a[1]); }
        if (a[0] == "bench") return Bench(a[1]);
        if (a[0] == "small") return SmallTests();
        if (a[0] == "synth") { if (a[1] == "write") { Synth.Write(a[2]); return 0; } if (a[1] == "grad") return Synth.Grad(g => new UnityProbe { g = g }, g => new GlesProbe { g = g }); return Synth.Run(a.Length > 2 ? int.Parse(a[2]) : 5, a.Length > 3 ? int.Parse(a[3]) : 1, a.Length > 4 && a[4] != "-" ? a[4] : null, g => new UnityProbe { g = g }, g => new GlesProbe { g = g }); }
        var sw = Stopwatch.StartNew(); var gpu = new GpuUnity(16, 16) { Chatty = true }; Console.WriteLine($"made in {sw.Elapsed.TotalSeconds:0.0}s"); Sim.Quiet = true; while (!gpu.WarmUp(out int done, out int total)) Sim.NextFrame(); Sim.Quiet = false; Console.WriteLine($"warm after {sw.Elapsed.TotalSeconds:0.0}s"); sw.Restart();
        var r = new Replay(a[1], gpu, new UnityProbe { g = gpu }); gpu.Resize(r.W, r.H); r.pngDir = png; if (png != null) Directory.CreateDirectory(png); foreach (var s in opts) if (s == "iso") r.isolate = true; else if (s == "quiet") r.quiet = true; else if (s.StartsWith("only=")) r.only = s[5..]; else if (s.StartsWith("upto=")) r.upto = int.Parse(s[5..]); var natives = Arrays(r, gpu);
        r.Run(); Console.WriteLine($"worst mean {r.worst:0.00000}, {r.bad} over the limit, {gpu.Draws} draws, {gpu.Batches} batches, {sw.Elapsed.TotalSeconds:0.0}s"); r = null; GC.Collect(); GC.WaitForPendingFinalizers(); gpu.Flush(); Sim.NextFrame(); int before = UE.Object.Alive, bufs = UE.GraphicsBuffer.Alive; gpu.Dispose(); Sim.NextFrame(); foreach (var n in natives) UE.Object.DestroyImmediate(n); var left = UE.Object.All.Where(o => !(o is UE.Shader) && !(o is UE.TextAsset)).ToArray();
        Console.WriteLine($"objects {before} -> {left.Length}, buffers {bufs} -> {UE.GraphicsBuffer.Alive}, complaints {Sim.Complaints.Count}, batches {Sim.Executed}"); foreach (var o in left.Take(5)) Console.WriteLine("left over: " + o.GetType().Name + " " + o.name); return 0;
    }
    /// <summary>KoradaScreen as Unity would call it: size, picture on the screen the right way up in both colour spaces, into a texture, menu picture on top, clean-up.</summary>
    static int ScreenTest(string frame)
    {
        void Call(object o, string m, params object[] p) => o.GetType().GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(o, p);
        foreach (var linear in new[] { true, false }) foreach (var srp in new[] { false, true })
        {
            Sim.GammaArrays = !linear; UE.QualitySettings.activeColorSpace = linear ? UE.ColorSpace.Linear : UE.ColorSpace.Gamma; UE.QualitySettings.anisotropicFiltering = UE.AnisotropicFiltering.ForceEnable; UE.QualitySettings.globalTextureMipmapLimit = 1;
            var cam = new UE.Camera { pixelWidth = 100, pixelHeight = 60 }; var ks = new KoradaScreen { camera_ = cam }; Call(ks, "Awake"); Call(ks, "OnEnable"); Sim.Quiet = true; while (!ks.Gpu.WarmUp(out _, out _)) Sim.NextFrame(); Sim.Quiet = false; int told = 0; ks.Resized += (w, h) => told += w * 10000 + h; var r = new Replay(frame, ks.Gpu, new UnityProbe { g = ks.Gpu }) { quiet = true, Out = s => { } };
            cam.pixelWidth = r.W; cam.pixelHeight = r.H; Call(ks, "Update"); if (told != r.W * 10000 + r.H || ks.Gpu.Width != r.W) throw new Exception("size " + told); var natives = Arrays(r, ks.Gpu); r.Run(); var want = new byte[r.W * r.H * 4]; Buffer.BlockCopy(new UnityProbe { g = ks.Gpu }.Screen(r.W, r.H), 0, want, 0, want.Length);
            RT Make(GraphicsFormat f) { var t = new RT(new UE.RenderTextureDescriptor(r.W, r.H, f, GraphicsFormat.None) { autoGenerateMips = false }) { name = "back buffer" }; t.Create(); return t; } var back = Make(linear ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm); UE.Graphics.Screen = back;
            void Frame(RT to) { if (srp) { cam.targetTexture = to; UE.Rendering.RenderPipelineManager.End(new List<UE.Camera> { cam }); } else Call(ks, "OnRenderImage", null, to); }
            (int max, double mean) Off(RT t, bool top, Func<int, int, int, int> w) { var b = UE.Rendering.AsyncGPUReadback.Numbers(t, 0, 0); int max = 0; double sum = 0; for (int y = 0; y < r.H; y++) for (int x = 0; x < r.W; x++) for (int c = 0; c < 3; c++) { int want_ = w(x, y, c); if (want_ < 0) continue; int e = Math.Abs((int)(b[((top ? r.H - 1 - y : y) * r.W + x) * 4 + c] * 255 + 0.5f) - want_); max = Math.Max(max, e); sum += e; } return (max, sum / (r.W * r.H * 3)); }
            Frame(null); var a = Off(back, true, (x, y, c) => want[(y * r.W + x) * 4 + c]); var tex = Make(linear ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm); Frame(tex); var b2 = Off(tex, false, (x, y, c) => want[(y * r.W + x) * 4 + c]);
            var over = new UE.Texture2D(r.W, r.H, UE.TextureFormat.RGBA32, false, true); var q = new byte[want.Length]; for (int y = 0; y < r.H; y++) for (int x = 0; x < r.W; x++) { int o = (y * r.W + x) * 4, al = x * 255 / r.W; q[o] = (byte)(al * y / r.H); q[o + 1] = (byte)(al / 2); q[o + 3] = (byte)al; } over.SetPixelData(q, 0); over.Apply(false); ks.overlay = over; ks.overlayFromTop = true; // row 0 of the menu picture = top
            Frame(null); var c2 = Off(back, true, (x, y, c) => { int o = ((r.H - 1 - y) * r.W + x) * 4; return (int)(want[(y * r.W + x) * 4 + c] * (1 - q[o + 3] / 255.0) + q[o + c] + 0.5); }); 
            // a pipeline that calls neither place: after a while the spare way shows the same picture, and stops when the usual one works again
            ks.overlay = null; cam.targetTexture = null; UE.GUI.Drawn = null; for (int i = 0; i < 30; i++) { Sim.NextFrame(); Call(ks, "Update"); } var parts = ((UE.MonoBehaviour)ks).gameObject.parts; string spare = "none"; if (parts.Count == 2) { var g = parts[1]; UE.Event.current.type = UE.EventType.Layout; Call(g, "OnGUI"); bool early = UE.GUI.Drawn != null; UE.Event.current.type = UE.EventType.Repaint; Call(g, "OnGUI"); var d = Off((RT)UE.GUI.Drawn, false, (x, y, c) => want[(y * r.W + x) * 4 + c]); UE.GUI.Drawn = null; Frame(null); Call(g, "OnGUI"); spare = d + (early || UE.GUI.Drawn != null || UE.GUI.Where.width != r.W ? " BAD" : ""); }
            // a game picture smaller than the view (maxPix of the quality settings) is stretched over all of it
            { IGpu g = ks.Gpu; int w = r.W / 2, h = r.H / 2; ks.Gpu.Size(w, h); g.BeginFrame(); g.SetTarget(null, 0); g.Viewport(0, 0, w, h); g.Scissor(false, 0, 0, 0, 0); g.Clear(true, 0, 0, 1, 1, false); g.Scissor(true, 0, 0, w / 2, h / 2); g.Clear(true, 1, 0, 0, 1, false); g.Scissor(true, w / 2, h / 2, w - w / 2, h - h / 2); g.Clear(true, 0, 0.5f, 0, 1, false); g.Scissor(false, 0, 0, 0, 0); g.EndFrame(); Frame(null); int off = Off(back, true, (x, y, c) => Math.Abs(x - r.W / 2) < 3 || Math.Abs(y - r.H / 2) < 3 ? -1 : (x < r.W / 2) && (y < r.H / 2) ? (c == 0 ? 255 : 0) : x >= r.W / 2 && y >= r.H / 2 ? (c == 1 ? 128 : 0) : (c == 2 ? 255 : 0)).max; Console.WriteLine($"smaller picture {ks.Gpu.Width}x{ks.Gpu.Height} on {r.W}x{r.H}: largest difference {off}"); if (ks.Fit()) throw new Exception("Fit saw a new size although the view is the same"); cam.pixelWidth += 40; told = 0; if (!ks.Fit() || ks.Gpu.Width != w || told != (r.W + 40) * 10000 + r.H || ks.Width != r.W + 40) throw new Exception("a new view changed the size the game has chosen, or the game was not told: " + ks.Gpu.Width + " " + told); cam.pixelWidth -= 40; ks.Fit(); }
            Call(ks, "OnDisable"); bool back2 = UE.QualitySettings.globalTextureMipmapLimit == 1; Call(ks, "OnDestroy"); Sim.NextFrame(); int parts2 = parts.Count(x => UE.Object.All.Contains(x)); if (parts2 > 1) Console.WriteLine("the spare component is still there");
            foreach (var o in natives.Concat(new UE.Object[] { back, tex, over })) UE.Object.DestroyImmediate(o); Console.WriteLine($"{(linear ? "linear" : "gamma"),-7}{(srp ? "scriptable" : "built-in"),-11} screen {a}, texture {b2}, with menu {c2}, spare way {spare}, settings restored {back2}, objects left {UE.Object.All.Count(o => !(o is UE.Shader) && !(o is UE.TextAsset) && !(o is UE.Behaviour))}, buffers {UE.GraphicsBuffer.Alive}");
        }
        Console.WriteLine("complaints " + Sim.Complaints.Count); return 0;
    }
    /// <summary>The editor compiles shaders while the game waits: progress, a shader that has an error, one that the editor forgets, a game that does not wait.</summary>
    static int EditorTest(string frame)
    {
        UnityEditor.ShaderUtil.On = true; System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(GpuUnity).Assembly.GetType("Korada.Three.Host.ShaderHook").TypeHandle); UnityEditor.ShaderUtil.Bad = "k_c0859dc6f5a41abf"; UnityEditor.ShaderUtil.Stuck = "k_3336602a41729103";
        var gpu = new GpuUnity(64, 64); int calls = 0, last = -1; Sim.Quiet = true; var steps = new List<int>(); while (true) { bool ok = gpu.WarmUp(out int done, out int total); calls++; if (done < last) Console.WriteLine("progress goes back from " + last + " to " + done); if (done != last) steps.Add(done); last = done; if (ok) { Console.WriteLine($"ready after {calls} calls, {done} of {total}; progress {string.Join(" ", steps)}"); break; } if (calls > 2000) { Console.WriteLine("never ready"); break; } Sim.NextFrame(); }
        Sim.Quiet = false; Console.WriteLine($"asked {UnityEditor.ShaderUtil.Asked}, insisted {UnityEditor.ShaderUtil.Synced}, stalls {UnityEditor.ShaderUtil.Stalls}"); UnityEditor.ShaderUtil.Stalls = 0; var r = new Replay(frame, gpu, new UnityProbe { g = gpu }) { quiet = true }; gpu.Resize(r.W, r.H); var natives = Arrays(r, gpu); r.Run(); Console.WriteLine($"frame: worst mean {r.worst:0.00000}, stalls {UnityEditor.ShaderUtil.Stalls}"); UnityEditor.AssemblyReloadEvents.Fire(); Sim.NextFrame(); foreach (var n in natives) UE.Object.DestroyImmediate(n);
        Console.WriteLine($"after a script reload: objects {UE.Object.All.Count(o => !(o is UE.Shader) && !(o is UE.TextAsset))}, buffers {UE.GraphicsBuffer.Alive}, complaints {Sim.Complaints.Count}"); return 0;
    }
    /// <summary>How long the calls of the game take on this side, without the graphics card and without Unity, and how often the commands are sent.</summary>
    static int Bench(string frame)
    {
        var gpu = new GpuUnity(64, 64); Sim.Quiet = true; while (!gpu.WarmUp(out _, out _)) Sim.NextFrame(); Sim.Quiet = false; var r = new Replay(frame, gpu, new UnityProbe { g = gpu }) { quiet = true, blind = true }; gpu.Resize(r.W, r.H); Arrays(r, gpu); r.Run(); Console.WriteLine($"frame: worst mean {r.worst:0.00000}, {gpu.Draws} draws, {gpu.Batches} batches"); r.Run(); Console.WriteLine($"again: worst mean {r.worst:0.00000}, {gpu.Batches} batches");
        Sim.Hollow = true; r.upto = 1000000; for (int i = 0; i < 8; i++) { r.ticks = r.bytes = 0; r.draws = 0; r.Run(); Console.WriteLine($"{r.ticks * 1000.0 / Stopwatch.Frequency:0.000} ms in Draw for {r.draws} draws, {r.bytes / 1024.0:0.0} kB"); GC.Collect(2, GCCollectionMode.Aggressive); } return 0;
    }
    /// <summary>Things that no recorded frame shows.</summary>
    static int SmallTests()
    {
        void Is(string what, bool ok) => Console.WriteLine((ok ? "  ok   " : "  BAD  ") + what); var gpu = new GpuUnity(32, 16); var probe = new UnityProbe { g = gpu }; Sim.Quiet = true; while (!gpu.WarmUp(out _, out _)) Sim.NextFrame(); Sim.Quiet = false; IGpu g = gpu;
        var t = new WebGLRenderTarget(16, 8, new TargetOpts { count = 2, depthTexture = new DepthTexture(16, 8) }); bool All(float[] v, params float[] w) { for (int i = 0; i < v.Length; i++) if (Math.Abs(v[i] - w[i % 4]) > 0.003) return false; return true; }
        { var w = Synth.Windows(); Is("a text with Windows line ends is found", w.vs.Contains("\r\n") && !g.Building(w)); }
        g.BeginFrame(); g.SetTarget(t, 0); g.Viewport(0, 0, 16, 8); g.Scissor(false, 0, 0, 0, 0); g.Clear(true, 1, 0.5f, 0.25f, 1, true); Is("both colours cleared", All(probe.Colour(t, 0, 0, 0), 1, 0.5f, 0.25f, 1) && All(probe.Colour(t, 1, 0, 0), 1, 0.5f, 0.25f, 1)); Is("depth cleared to 1", probe.Depth(t).Where((x, i) => i % 4 == 0).All(x => x == 1));
        // depth 0.5 through a copy from another target, then a part cleared without touching the colours
        var o = new WebGLRenderTarget(16, 8, new TargetOpts { depthTexture = new DepthTexture(16, 8) }); g.CopyDepth(t, o); g.SetTarget(t, 0); g.Scissor(true, 4, 2, 6, 3); g.Clear(false, 0, 0, 0, 0, true); Is("colours stay when only depth is cleared", All(probe.Colour(t, 0, 0, 0), 1, 0.5f, 0.25f, 1) && All(probe.Colour(t, 1, 0, 0), 1, 0.5f, 0.25f, 1));
        g.Clear(true, 0, 1, 0, 1, false); var c0 = probe.Colour(t, 0, 0, 0); var c1 = probe.Colour(t, 1, 0, 0); bool cut = true; for (int y = 0; y < 8; y++) for (int x = 0; x < 16; x++) { bool inside = x >= 4 && x < 10 && y >= 2 && y < 5; foreach (var c in new[] { c0, c1 }) cut &= Math.Abs(c[(y * 16 + x) * 4 + 1] - (inside ? 1 : 0.5f)) < 0.003 && Math.Abs(c[(y * 16 + x) * 4] - (inside ? 0 : 1)) < 0.003; } Is("a part of both colours cleared", cut);
        g.Scissor(false, 0, 0, 0, 0); g.SetTarget(null, 0); g.Viewport(0, 0, 32, 16); g.Clear(true, 0.2f, 0.4f, 0.6f, 1, true); byte[] got = null; g.Read(null, 3, 2, 5, 4, b => got = b); g.EndFrame(); for (int i = 0; i < 5 && got == null; i++) { Sim.NextFrame(); g.BeginFrame(); g.EndFrame(); } Is("read back from the screen picture", got != null && got.Length == 80 && Math.Abs(got[0] - 51) <= 1 && Math.Abs(got[1] - 102) <= 1 && Math.Abs(got[2] - 153) <= 1);
        g.BeginFrame(); g.Viewport(0, 0, 48, 20); Is("a larger view makes the picture larger", gpu.Width == 48 && gpu.Height == 20); g.EndFrame(); g.Free(t); g.Free(o); g.EndFrame(); gpu.Dispose(); Sim.NextFrame(); gpu.BeginFrame(); gpu.Draw(null); gpu.EndFrame(); gpu.Dispose(); Is("nothing left, and calls after the end do no harm", UE.Object.All.Count(x => !(x is UE.Shader) && !(x is UE.TextAsset)) == 0 && UE.GraphicsBuffer.Alive == 0); Console.WriteLine("complaints " + Sim.Complaints.Count); return 0;
    }
    /// <summary>The compressed layers, every second set through GpuUnity.Fill, the others made here and bound.</summary>
    static List<UE.Object> Arrays(Replay r, GpuUnity gpu)
    {
        var natives = new List<UE.Object>(); int k = 0; r.FillArray = (t, l) =>
        {
            int mips = l.Max(x => x.level) + 1; if (k++ % 2 == 0 && t.width == t.height) { var mip = new byte[mips][]; foreach (var g in l.GroupBy(x => x.level)) { int one = g.First().data.Length; mip[g.Key] = new byte[one * t.depth]; foreach (var x in g) x.data.CopyTo(mip[g.Key], x.layer * one); } gpu.Fill(t, t.width, t.depth, t.srgb, mip); return; }
            var n = new UE.Texture2DArray(t.width, t.height, t.depth, t.srgb ? GraphicsFormat.RGBA_DXT5_SRGB : GraphicsFormat.RGBA_DXT5_UNorm, mips > 1 ? TextureCreationFlags.MipChain : 0) { name = "layers" }; foreach (var (lv, la, d) in l) n.SetPixelData(d, lv, la); n.Apply(false, true); gpu.Bind(t, n); natives.Add(n);
        }; return natives;
    }
}
