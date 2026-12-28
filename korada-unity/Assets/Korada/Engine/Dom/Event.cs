// Events with the browser's names, and the listeners of elements, page and window.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    public sealed class ListenerOptions { public bool once, passive, capture; }
    public struct Touch { public double identifier, clientX, clientY, pageX, pageY; public Element target; }

    /// <summary>One event of any kind; fields that do not belong to its kind stay empty.</summary>
    public sealed class Event
    {
        public string type; public Element target, currentTarget, relatedTarget; public bool bubbles = true, cancelable = true, defaultPrevented, isTrusted = true, isPrimary = true; public double timeStamp, detail;
        public double clientX, clientY, offsetX, offsetY, movementX, movementY, deltaX, deltaY, deltaMode, button, buttons, pointerId = 1; public string pointerType = "mouse";
        public bool shiftKey, ctrlKey, altKey, metaKey, repeat, isComposing; public string code = "", key = ""; public Arr<Touch> changedTouches, touches; internal bool stop, stopNow;
        public double pageX => clientX; public double pageY => clientY; public double screenX => clientX; public double screenY => clientY; public double x => clientX; public double y => clientY;
        public Event() { } public Event(string t) { type = t; }
        public void preventDefault() { if (cancelable) defaultPrevented = true; }
        public void stopPropagation() { stop = true; }
        public void stopImmediatePropagation() { stop = stopNow = true; }
    }

    public abstract class EventTarget
    {
        sealed class Entry { public string type; public Action<Event> f; public Action g; public bool once, capture, gone; }
        List<Entry> l; int busy; internal static readonly HashSet<string> heard = new HashSet<string>(); // heard: kinds that anybody ever listened to; the others need not be sent
        void Put(string t, Action<Event> f, Action g, ListenerOptions o)
        {
            if (f == null && g == null) return; heard.Add(t); l ??= new List<Entry>(); bool c = o != null && o.capture; foreach (var e in l) if (!e.gone && e.type == t && e.f == f && e.g == g && e.capture == c) return; if (busy > 0) l = new List<Entry>(l); l.Add(new Entry { type = t, f = f, g = g, once = o != null && o.once, capture = c });
        }
        public void addEventListener(string type, Action<Event> f, ListenerOptions o = null) => Put(type, f, null, o);
        public void addEventListener(string type, Action f, ListenerOptions o = null) => Put(type, null, f, o);
        public void addEventListener(string type, Action<Event> f, bool capture) => Put(type, f, null, new ListenerOptions { capture = capture });
        public void addEventListener(string type, Action f, bool capture) => Put(type, null, f, new ListenerOptions { capture = capture });
        public void removeEventListener(string type, Action<Event> f, ListenerOptions o = null) => Drop(type, f, null, o != null && o.capture);
        public void removeEventListener(string type, Action f, ListenerOptions o = null) => Drop(type, null, f, o != null && o.capture);
        void Drop(string t, Action<Event> f, Action g, bool c) { if (l == null) return; for (int i = 0; i < l.Count; i++) { var e = l[i]; if (e.type == t && e.f == f && e.g == g && e.capture == c) { e.gone = true; if (busy > 0) l = new List<Entry>(l); l.RemoveAt(i); return; } } }

        internal bool Listens(string t) { if (l != null) foreach (var e in l) if (e.type == t) return true; return false; }
        /// <summary>Calls what listens here. phase: 1 on the way down, 2 at the target, 3 on the way up.</summary>
        internal void Call(Event ev, int phase)
        {
            var q = l; if (q == null) return; busy++; try
            {
                for (int i = 0, n = q.Count; i < n; i++)
                {
                    var e = q[i]; if (e.gone || e.type != ev.type || (phase == 1 && !e.capture) || (phase == 3 && e.capture)) continue; if (e.once) Drop(e.type, e.f, e.g, e.capture); if (e.f != null) e.f(ev); else e.g(); if (ev.stopNow) return;
                }
            }
            finally { busy--; }
        }
        /// <summary>Sends an event to this target. Gives false when a listener called preventDefault.</summary>
        public abstract bool dispatchEvent(Event e);
    }
}
