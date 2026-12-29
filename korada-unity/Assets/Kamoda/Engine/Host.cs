// The world around the game: the page, the time, files that load in the background, the saved game, small pictures and sounds.
// Knows nothing about Unity; the start-up code (or a test) fills in the hooks.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Korada.Dom;
using Korada.Three;

namespace Korada
{
    /// <summary>What the menu's "leave the game" speaks to.</summary>
    public sealed class HostApi { public void quit() => Host.Close(); }

    /// <summary>Switches given at the start, for tests: test, log, hour …</summary>
    public sealed class Args
    {
        readonly Dictionary<string, string> d = new Dictionary<string, string>();
        public bool has(string k) => d.ContainsKey(k); public string get(string k) => d.TryGetValue(k, out var v) ? v : null; public Args Set(string k, string v = "1") { d[k] = v; return this; }
    }

    /// <summary>Calls the function only when the value under a name is a different one than last time.</summary>
    public class Kept
    {
        sealed class Cell<T> { public T v; } readonly Dictionary<string, object> cells = new Dictionary<string, object>();
        public void set<T>(string id, T v, Action<T> f) { if (cells.TryGetValue(id, out var o) && o is Cell<T> c) { if (EqualityComparer<T>.Default.Equals(c.v, v)) return; c.v = v; } else cells[id] = new Cell<T> { v = v }; f(v); }
    }

    public static partial class Store
    {
        /// <summary>The thing kept under a name, or nothing when there is none or it cannot be read.</summary>
        public static T Get<T>(string key) { try { string s = Text(key); return string.IsNullOrEmpty(s) ? default : Json.To<T>(Json.Parse(s)); } catch (Exception e) { Host.Log("Kayıt okunamadı (" + key + "): " + e.Message); return default; } }
        public static bool set(string key, object v) { try { return Put(key, Json.Text(v)); } catch (Exception e) { Host.Log("Kayıt yazılamadı (" + key + "): " + e.Message); return false; } }
    }

    public static class Host
    {
        // ---- filled in by the start-up code
        public static Document document; public static IGpu gpu; public static bool mac; public static readonly HostApi host = new HostApi(); public static Args args = new Args(); public static double devicePixelRatio = 1;
        public static Action onQuit, onReload; public static Action<string> onLog; public static Func<string, byte[]> soundFile; public static Func<double> clock; public static bool textureCache = true;

        public static double innerWidth => document.window.innerWidth; public static double innerHeight => document.window.innerHeight;
        static readonly Stopwatch watch = Stopwatch.StartNew();
        /// <summary>Milliseconds since the start.</summary>
        public static double Now() => clock != null ? clock() : watch.Elapsed.TotalMilliseconds;
        public static double Later(Action f, double ms) => document.window.setTimeout(f, ms); public static void Cancel(double id) => document.window.clearTimeout(id);
        public static void Frame(Action<double> f) => document.window.requestAnimationFrame(f);
        public static MediaQuery Media(string q) => document.window.matchMedia(q);
        public static void addEventListener(string type, Action<Event> f) => document.window.addEventListener(type, f);
        public static void Reload() => onReload?.Invoke(); public static void Close() => onQuit?.Invoke();
        public static void Log(string s) => onLog?.Invoke(s); public static void log(string s) { if (args.has("log")) Log(s); }

        // ---- work that is spread over several pictures
        static List<TaskCompletionSource<bool>> waiting = new List<TaskCompletionSource<bool>>(), waking = new List<TaskCompletionSource<bool>>();
        /// <summary>Goes on in the next frame, so that the loading picture can move.</summary>
        public static Task breathe() { var t = new TaskCompletionSource<bool>(); waiting.Add(t); return t.Task; }

        static LoadJob job; static Action<double> told; static TaskCompletionSource<Loaded> arrival; static Loaded have; static double haveScale;
        /// <summary>Starts to read the packs and textures. What a run before this one has loaded is used again.</summary>
        public static void load(double tex, Action<double> onProgress) { arrival = new TaskCompletionSource<Loaded>(); told = onProgress; if (have != null && haveScale == tex) { onProgress?.Invoke(1); arrival.SetResult(have); return; } haveScale = tex; job = Assets.Start(tex, textureCache); }
        public static Task<Loaded> loaded() => arrival.Task;

        /// <summary>Once a frame, before the page's own Tick: hands on what has arrived.</summary>
        public static void Tick()
        {
            if (job != null) { bool done = job.done; told?.Invoke(job.progress); if (done) { var j = job; job = null; if (j.error != null) arrival.TrySetException(j.error); else { have = j.result; arrival.TrySetResult(have); } } }
            if (waiting.Count > 0) { var l = waiting; waiting = waking; waking = l; foreach (var t in l) t.TrySetResult(true); l.Clear(); }
        }
        /// <summary>The game ends or starts anew: nothing that was waited for may still arrive. all: the textures go too.</summary>
        public static void Stop(bool all) { job?.cancel(); job = null; told = null; waiting.Clear(); waking.Clear(); if (all) have = null; }

        static int pictures;
        /// <summary>Makes a picture for the style sheets out of RGBA bytes with the bottom row first; gives its address.</summary>
        public static string picture(byte[] px, double w, double h)
        {
            int W = (int)w, H = (int)h; var o = new byte[W * H * 4]; for (int y = 0; y < H; y++) for (int x = 0, a = (H - 1 - y) * W * 4, b = y * W * 4; x < W; x++, a += 4, b += 4) { int k = px[a + 3]; o[b + 3] = (byte)k; if (k == 0) continue; o[b] = (byte)((px[a] * k + 127) / 255); o[b + 1] = (byte)((px[a + 1] * k + 127) / 255); o[b + 2] = (byte)((px[a + 2] * k + 127) / 255); }
            string url = "resim:" + ++pictures; document.SetImage(url, new UiTexture(url, W, H, o)); return url;
        }
        public static Korada.Sound.SoundPack sounds(string f) => Korada.Sound.SoundPack.Load(soundFile(f));
    }
}
