// The window around the page and the names that scripts find everywhere: document, innerWidth, requestAnimationFrame, setTimeout …
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    public sealed class MediaQuery { public bool matches; public string media; public void addEventListener(string t, Action<Event> f) { } public void addEventListener(string t, Action f) { } }
    public sealed class Performance { readonly Document d; internal Performance(Document x) { d = x; } public double now() => d.Clock * 1000; }

    public sealed class Window : EventTarget
    {
        sealed class Timer { public int id; public double at, every; public Action f; }
        struct Frame { public int id; public Action f; public Action<double> g; }
        readonly Document doc; readonly List<Timer> timers = new List<Timer>(); List<Frame> frames = new List<Frame>(), running = new List<Frame>(); int ids; public readonly Performance performance;
        internal Window(Document d) { doc = d; performance = new Performance(d); }
        public Document document => doc; public double innerWidth => doc.width; public double innerHeight => doc.height; public double devicePixelRatio => 1;

        /// <summary>Calls f before the next picture is made. The number given is the time in milliseconds.</summary>
        public double requestAnimationFrame(Action<double> f) { frames.Add(new Frame { id = ++ids, g = f }); return ids; }
        public double requestAnimationFrame(Action f) { frames.Add(new Frame { id = ++ids, f = f }); return ids; }
        public void cancelAnimationFrame(double id) { for (int i = frames.Count - 1; i >= 0; i--) if (frames[i].id == id) frames.RemoveAt(i); for (int i = 0; i < running.Count; i++) if (running[i].id == id) running[i] = default; }
        public double setTimeout(Action f, double ms = 0) { timers.Add(new Timer { id = ++ids, at = doc.now + Math.Max(0, ms) / 1000, every = -1, f = f }); return ids; }
        public double setInterval(Action f, double ms) { ms = Math.Max(4, ms); timers.Add(new Timer { id = ++ids, at = doc.now + ms / 1000, every = ms / 1000, f = f }); return ids; }
        public void clearTimeout(double id) { for (int i = 0; i < timers.Count; i++) if (timers[i].id == id) { timers.RemoveAt(i); return; } }
        public void clearInterval(double id) => clearTimeout(id);
        public MediaQuery matchMedia(string q) => new MediaQuery { media = q, matches = new Media(q).Test(doc) };
        internal void Timers()
        {
            int last = ids; while (true) { Timer t = null; foreach (var x in timers) if (x.at <= doc.now + 1e-9 && x.id <= last && (t == null || x.at < t.at)) t = x; if (t == null) return; if (t.every < 0) timers.Remove(t); else t.at = Math.Max(t.at + t.every, doc.now); if (t.every >= 0 && t.at <= doc.now) t.at = doc.now + t.every; t.f?.Invoke(); }
        }
        internal void Frames() { if (frames.Count == 0) return; var l = frames; frames = running; running = l; for (int i = 0; i < l.Count; i++) { var f = l[i]; if (f.f != null) f.f(); else f.g?.Invoke(doc.Clock * 1000); } l.Clear(); }
        internal bool Fire(string type) { var e = new Event(type) { target = null, bubbles = false }; return dispatchEvent(e); }
        public override bool dispatchEvent(Event e) { e.timeStamp = doc.Clock * 1000; Call(e, 2); return !e.defaultPrevented; }
    }

    /// <summary>The one page that translated code speaks to, with the names it has in a browser's global scope.</summary>
    public static class Web
    {
        public static Document document { get; private set; } = null;
        /// <summary>Makes this the page of all translated code.</summary>
        public static void Use(Document d) { document = d; }
        public static Window window => document.window; public static double innerWidth => document.width; public static double innerHeight => document.height; public static double devicePixelRatio => 1; public static Performance performance => document.window.performance;
        public static double requestAnimationFrame(Action<double> f) => document.window.requestAnimationFrame(f); public static double requestAnimationFrame(Action f) => document.window.requestAnimationFrame(f); public static void cancelAnimationFrame(double id) => document.window.cancelAnimationFrame(id);
        public static double setTimeout(Action f, double ms = 0) => document.window.setTimeout(f, ms); public static void clearTimeout(double id) => document.window.clearTimeout(id); public static double setInterval(Action f, double ms) => document.window.setInterval(f, ms); public static void clearInterval(double id) => document.window.clearTimeout(id);
        public static MediaQuery matchMedia(string q) => document.window.matchMedia(q);
        public static void addEventListener(string type, Action<Event> f, ListenerOptions o = null) => document.window.addEventListener(type, f, o); public static void addEventListener(string type, Action f, ListenerOptions o = null) => document.window.addEventListener(type, f, o);
        public static void removeEventListener(string type, Action<Event> f, ListenerOptions o = null) => document.window.removeEventListener(type, f, o); public static void removeEventListener(string type, Action f, ListenerOptions o = null) => document.window.removeEventListener(type, f, o);
    }
}
