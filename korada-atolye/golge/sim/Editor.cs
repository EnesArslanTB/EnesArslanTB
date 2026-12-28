// The few things of UnityEditor that Editor/ShaderHook.cs uses, with an editor that compiles four shaders at a time and needs some frames for each.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.Rendering;
namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class InitializeOnLoadAttribute : Attribute { }
    public static class AssemblyReloadEvents { public delegate void AssemblyReloadCallback(); public static event AssemblyReloadCallback beforeAssemblyReload; public static void Fire() => beforeAssemblyReload?.Invoke(); }
    public struct ShaderMessage { public string message, file, messageDetails; public int line; public string platform; public Rendering.ShaderCompilerMessageSeverity severity; }
    public static class ShaderUtil
    {
        public static bool On, Background = true; public static string Bad, Stuck; public static int Stalls, Asked, Synced; static readonly Dictionary<string, int> due = new Dictionary<string, int>(); static readonly HashSet<string> stuck = new HashSet<string>();
        static string Key(Material m, int pass) => m.shader.name + "#" + pass + "#" + string.Join(",", m.on.OrderBy(x => x, StringComparer.Ordinal));
        public static bool allowAsyncCompilation { get; set; } = true; public static bool anythingCompiling => due.Values.Any(x => x > Sim.Frame);
        public static void CompilePass(Material m, int pass, bool forceSync = false)
        {
            string k = Key(m, pass); if (forceSync) { Synced++; stuck.Remove(k); due[k] = Sim.Frame; return; } if (due.ContainsKey(k) || stuck.Contains(k)) return; Asked++; if (!Background) System.Threading.Thread.Sleep(20); if (!allowAsyncCompilation || !Background) { Stalls++; due[k] = Sim.Frame; return; }
            if (Stuck != null && k.Contains(Stuck)) { stuck.Add(k); return; } int running = due.Values.Count(x => x > Sim.Frame); due[k] = Sim.Frame + 2 + running / 4 * 3 + (k.Length + due.Count) % 3;
        }
        public static bool IsPassCompiled(Material m, int pass) => due.TryGetValue(Key(m, pass), out int t) && t <= Sim.Frame;
        public static bool ShaderHasError(Shader s) => Bad != null && s.name.Contains(Bad); public static ShaderMessage[] GetShaderMessages(Shader s) => ShaderHasError(s) ? new[] { new ShaderMessage { message = "a warning", severity = Rendering.ShaderCompilerMessageSeverity.Warning }, new ShaderMessage { message = "syntax error: unexpected token", line = 12, platform = "D3D11", severity = Rendering.ShaderCompilerMessageSeverity.Error } } : new ShaderMessage[0];
        public static void SetAsyncCompilation(CommandBuffer cmd, bool allow) => cmd.Async(allow); public static void RestoreAsyncCompilation(CommandBuffer cmd) => cmd.Async(null);
        /// <summary>A draw arrives at the graphics card: is its shader there?</summary>
        internal static void Drawn(Material m, int pass, bool? allowed)
        {
            if (!On || IsPassCompiled(m, pass)) return; string k = Key(m, pass); if (allowed ?? allowAsyncCompilation) { Sim.Complain("a draw is left out because its shader is still being compiled: " + k); return; } Stalls++; Console.WriteLine("  the editor waits for " + k); due[k] = Sim.Frame;
        }
    }
}
namespace UnityEditor.Rendering { public enum ShaderCompilerMessageSeverity { Error, Warning } }
