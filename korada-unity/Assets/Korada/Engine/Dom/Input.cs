// Mouse, fingers and keys: who gets them, what they do by themselves, and where the page is scrolled to.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    public sealed partial class Document
    {
        internal Element over, pressed, pressing, captured, slider, barOf, track, start; internal bool overStale, keyLast, edgeLost; double px = -1, py = -1, clickAt = -9, clickX, clickY; int buttons, clicks; bool noMouse, inside, shift, ctrl, alt, locked, lastByMouse; string sliderFrom; readonly List<Element> rolled = new List<Element>();

        // ---- what the host calls
        /// <summary>Asks for the mouse (true) or gives it back (false). The host answers with PointerLock.</summary>
        public Action<bool> OnPointerLock;
        /// <summary>The element under the pointer, or null outside of the page.</summary>
        public Element Over { get { Settle(); if (overStale && inside && !locked) Hover(false); return over; } }
        /// <summary>True when a click would go to the interface and not to the game behind it (html, body and the canvas #view do not count).</summary>
        public bool PointerOverUi { get { if (locked) return false; var e = Over; return e != null && e != body && e != documentElement && e.idv != "view"; } }
        /// <summary>The pointer that is wanted: default, pointer, grab …</summary>
        public string Cursor { get { var e = captured ?? Over; if (e?.look == null) return "default"; string c = e.look.ink.cursor; return c == "auto" ? "default" : c; } }

        public void PointerMove(double x, double y) => PointerMove(x, y, inside || locked ? x - px : 0, inside || locked ? y - py : 0);
        /// <summary>The pointer is at x, y and has moved by dx, dy (which goes on counting while the pointer is locked).</summary>
        public void PointerMove(double x, double y, double dx, double dy)
        {
            if (!locked) { px = x; py = y; } inside = true; painter.Point(px, py, !locked); if (dx == 0 && dy == 0 && !overStale && over != null && locked) return; Settle(); var t = Target(Under()); if (barOf != null) { DragBar(); return; } if (!locked) { SetHover(t); Edge(t); } if (t == null) return; track = t; Pointer(t, "pointermove", -1, dx, dy); if (!noMouse) Mouse(track, "mousemove", 0, dx, dy); track = null; if (slider != null) Slide();
        }
        /// <summary>The pointer left the window.</summary>
        public void PointerLeave() { if (locked || !inside) return; inside = false; if (buttons != 0) return; painter.Point(px, py, false); SetHover(null); Edge(null); }

        static int Bit(int button) => button == 0 ? 1 : button == 1 ? 4 : button == 2 ? 2 : 1 << button;
        public void PointerDown(int button)
        {
            Settle(); keyLast = false; bool first = buttons == 0; buttons |= Bit(button); var held = captured; var t = Target(Under()); if (t == null) return; int part = 0; var bar = locked || held != null ? null : painter.HitBar(px, py, out part); SetActive(t); pressed = track = t;
            if (first) noMouse = !Pointer(t, "pointerdown", button, 0, 0); else Pointer(t, "pointermove", button, 0, 0); t = track; track = null; if (t == null) return; // a capture that was just asked for counts from the next event on
            clicks = now - clickAt < 0.5 && button == lastButton && Math.Abs(px - clickX) <= 2 && Math.Abs(py - clickY) <= 2 ? Math.Min(3, clicks + 1) : 1; pressCount = clicks; clickAt = now; clickX = px; clickY = py; lastButton = button;
            if (noMouse && bar == null) { if (button == 2 && MenuOnPress) Menu(); return; } bool ok = noMouse || Mouse(t, "mousedown", button, 0, 0, clicks); if (bar != null) { pressed = null; pressCount = 0; if (button == 0 && bar.live) Bar(bar, part); return; }
            if (ok) { if (button == 0 && t.live && t.input != null && t.input.kind == "range" && !t.disabled) { slider = captured = t; sliderFrom = t.input.value; Slide(); } var f = t; while (f != null && !f.Focusable) f = f.up; lastByMouse = true; Focus(f, false); start = t; }
            if (button == 2 && MenuOnPress) Menu();
        }
        int pressCount, lastButton; void Menu() { var c = Target(Under()); if (c != null) Mouse(c, "contextmenu", 2, 0, 0); }
        /// <summary>When the right button sends contextmenu: when it goes up as on Windows (false) or already when it goes down as on Linux and on the Mac (true).</summary>
        public bool MenuOnPress;
        public void PointerUp(int button)
        {
            Settle(); if ((buttons & Bit(button)) == 0) return; buttons &= ~Bit(button); bool bar = barOf != null; var t = barOf ?? Target(Under()); if (bar && button == 0) { barOf = null; painter.stale = true; } if (t == null) { Release(); return; }
            SetActive(null); track = t; if (buttons == 0) Pointer(t, "pointerup", button, 0, 0); else Pointer(t, "pointermove", button, 0, 0); if (track != null && !noMouse) Mouse(track, "mouseup", button, 0, 0, pressCount); t = track; track = null; if (t == null) { Release(); return; } if (button == 0 && slider != null) { var s = slider; slider = null; if (s.live && s.input.value != sliderFrom) Send(s, new Event("change") { cancelable = false }); }
            var a = pressed; int n = pressCount; pressed = null; pressCount = 0; if (a != null && a.live && n > 0) { var c = Common(a, t); if (c != null) { if (button == 0) { Click(c, n); if (n == 2 && c.live) Mouse(c, "dblclick", button, 0, 0, 2); } else if (!Off(c)) Send(c, Fill(new Event("auxclick") { detail = n }, c, button, 0, 0)); } }
            if (button == 2 && !MenuOnPress) Menu(); if (buttons == 0) { noMouse = false; if (captured != null || bar) { captured = null; Settle(); overStale = false; t = Under(); SetHover(t); Edge(t, bar ? -1 : 0); } }
        }
        void Release() { if (buttons != 0) return; noMouse = false; captured = null; pressed = null; slider = null; barOf = null; SetActive(null); }

        /// <summary>The wheel turned: dy pixels downwards.</summary>
        public void Wheel(double dy) => Wheel(0, dy);
        public void Wheel(double dx, double dy)
        {
            Settle(); var t = locked ? pointerLockElement : Under(); if (t == null) return; var e = Fill(new Event("wheel"), t, 0, 0, 0); e.deltaX = dx; e.deltaY = dy; if (!Send(t, e)) return; for (var q = t; q != null; q = q.up) { var b = q.box; if (b == null || !b.s.Scrolls || b.Textual) continue; double max = b.ScrollH - b.ClientH, a = Aim(q); if (b.s.overY >= Ov.Auto && dy != 0 && (dy < 0 ? a > 0 : a < max)) { Roll(q, a + dy); return; } double mx = b.ScrollW - b.ClientW; if (b.s.overX >= Ov.Auto && dx != 0 && (dx < 0 ? q.left > 0 : q.left < mx)) { ScrollTo(q, q.left + dx, q.top); return; } }
        }

        /// <summary>A key, named as in KeyboardEvent.code (KeyW, Space, Digit1 …). key: the sign it makes, if the host knows. Gives false when the page used it up (preventDefault).</summary>
        public bool Key(string code, bool down, bool repeat = false, bool ctrl = false, bool shift = false, bool alt = false, string key = null, bool meta = false)
        {
            Settle(); this.ctrl = ctrl; this.shift = shift; this.alt = alt; var t = focus_ != null && focus_.live ? focus_ : body; if (down && !(ctrl || alt || meta)) keyLast = true; var e = new Event(down ? "keydown" : "keyup") { code = code, key = key ?? KeyName(code, shift), repeat = repeat, ctrlKey = ctrl, shiftKey = shift, altKey = alt, metaKey = meta }; bool go = Send(t, e); if (!go) { if (down && focus_ != null && code == "Space") spaceOn = null; return false; } t = focus_;
            if (down) switch (code)
                {
                    case "Tab": if (!ctrl && !alt && !meta) Walk(shift); break;
                    case "Enter": case "NumpadEnter": if (t != null && !t.disabled && (t.tag == "button" || t.tag == "a")) Click(t, 0, true); break;
                    case "Space": if (t != null && !t.disabled && (t.tag == "button" || t.input != null && t.input.kind == "checkbox")) { if (!repeat) { spaceOn = t; SetActive(t); } } else Page(t, shift ? -1 : 1, false); break;
                    case "ArrowLeft": case "ArrowRight": case "ArrowUp": case "ArrowDown": case "Home": case "End": case "PageUp": case "PageDown": if (t?.input != null && t.input.kind == "range" && !t.disabled) Nudge(t, code); else switch (code) { case "PageUp": Page(t, -1, false); break; case "PageDown": Page(t, 1, false); break; case "Home": Page(t, -1e6, false); break; case "End": Page(t, 1e6, false); break; case "ArrowUp": Page(t, -40, true); break; case "ArrowDown": Page(t, 40, true); break; } break;
                }
            else if (code == "Space" && spaceOn != null) { var b = spaceOn; spaceOn = null; SetActive(null); if (b == t && b.live) Click(b, 0, true); }
            return true;
        }
        Element spaceOn;
        static string KeyName(string c, bool shift) { if (c.Length == 4 && c.StartsWith("Key", StringComparison.Ordinal)) return shift ? c.Substring(3) : ((char)(c[3] + 32)).ToString(); if (c.Length == 6 && c.StartsWith("Digit", StringComparison.Ordinal)) return c.Substring(5); if (c == "Space") return " "; if (c == "NumpadEnter") return "Enter"; foreach (var s in new[] { "Left", "Right" }) if (c == "Shift" + s || c == "Control" + s || c == "Alt" + s || c == "Meta" + s) return c.Substring(0, c.Length - s.Length); return c; }

        // ---- fingers
        sealed class Finger { public double id, x, y, x0, y0; public Element at, cap; public Element roll; public bool pan, still = true, noMouse; public double t0; }
        readonly List<Finger> fingers = new List<Finger>();
        public void TouchStart(double id, double x, double y)
        {
            Settle(); keyLast = false; var t = Hit(x, y); if (t == null) return; var f = new Finger { id = id, x = x, y = y, x0 = x, y0 = y, at = t, t0 = now }; fingers.Add(f); foreach (var g in fingers) if (g != f) g.still = false; Tip(f, t, "pointerover"); f.noMouse = !Tip(f, t, "pointerdown"); bool go = Touched(f, "touchstart"); if (!go) { f.noMouse = true; f.still = false; f.pan = false; } else for (var q = t; q != null; q = q.up) if (q.box != null && q.box.s.overY >= Ov.Auto && !q.box.Textual && q.box.ScrollH > q.box.ClientH) { f.roll = q; break; } if (fingers.Count == 1) { SetActive(t); }
        }
        public void TouchMove(double id, double x, double y)
        {
            var f = Which(id); if (f == null || (f.x == x && f.y == y)) return; Settle(); double dy = y - f.y; f.x = x; f.y = y; if (f.still && Math.Abs(x - f.x0) + Math.Abs(y - f.y0) > 14) { f.still = false; SetActive(null); if (f.roll != null) { f.pan = true; Tip(f, f.cap ?? f.at, "pointercancel"); } } if (!f.pan) Tip(f, f.cap ?? f.at, "pointermove"); if (!Touched(f, "touchmove") && !f.pan) f.roll = null; if (f.pan && f.roll != null && f.roll.live) ScrollTo(f.roll, f.roll.left, f.roll.top - dy);
        }
        public void TouchEnd(double id, bool cancel = false)
        {
            var f = Which(id); if (f == null) return; Settle(); fingers.Remove(f); if (!f.pan) Tip(f, f.cap ?? f.at, cancel ? "pointercancel" : "pointerup"); bool go = Touched(f, cancel ? "touchcancel" : "touchend"); if (fingers.Count == 0) SetActive(null); if (cancel || !go || !f.still || !f.at.live || now - f.t0 > 0.5) return; double ox = px, oy = py; px = f.x; py = f.y; var t = Hit(px, py); if (t != null) { if (!f.noMouse) { Mouse(t, "mousemove", 0, 0, 0); if (Mouse(t, "mousedown", 0, 0, 0, 1)) { var q = t; while (q != null && !q.Focusable) q = q.up; Focus(q, false); if (t.input != null && t.input.kind == "range" && !t.disabled) { slider = t; sliderFrom = t.input.value; Slide(); slider = null; if (t.input.value != sliderFrom) Send(t, new Event("change") { cancelable = false }); } } Mouse(t, "mouseup", 0, 0, 0, 1); } clicks = now - clickAt < 0.3 && Math.Abs(px - clickX) < 40 && Math.Abs(py - clickY) < 40 ? Math.Min(3, clicks + 1) : 1; clickAt = now; clickX = px; clickY = py; lastButton = -1; if (t.live) Click(t, clicks); if (clicks == 2 && t.live) Mouse(t, "dblclick", 0, 0, 0, 2); } px = ox; py = oy;
        }
        Finger Which(double id) { foreach (var f in fingers) if (f.id == id) return f; return null; }
        bool Tip(Finger f, Element t, string type) { if (!Heard(type)) return true; var e = new Event(type) { pointerType = "touch", pointerId = f.id + 2, clientX = f.x, clientY = f.y, button = type == "pointermove" ? -1 : 0, buttons = type == "pointerup" ? 0 : 1, isPrimary = fingers.Count < 2 || fingers[0] == f, shiftKey = shift, ctrlKey = ctrl, altKey = alt }; Offset(e, t); capFinger = f; bool r = Send(t, e); capFinger = null; return r; }
        Finger capFinger;
        bool Touched(Finger f, string type) { if (!Heard(type)) return true; var e = new Event(type) { changedTouches = new Arr<Touch>(), touches = new Arr<Touch>() }; e.changedTouches.push(new Touch { identifier = f.id, clientX = f.x, clientY = f.y, pageX = f.x, pageY = f.y, target = f.at }); foreach (var g in fingers) e.touches.push(new Touch { identifier = g.id, clientX = g.x, clientY = g.y, pageX = g.x, pageY = g.y, target = g.at }); return Send(f.at, e); }

        /// <summary>The window lost the keyboard.</summary>
        public void Blur() { buttons = 0; Release(); shift = ctrl = alt = false; window.Fire("blur"); }
        public void Regain() => window.Fire("focus");
        /// <summary>The window was hidden or shown again.</summary>
        public void SetVisible(bool on) { if (hidden == !on) return; hidden = !on; Send(null, new Event("visibilitychange")); }
        /// <summary>The host's answer: the mouse is caught (true), or it is free again or could not be had (false).</summary>
        public void PointerLock(bool on)
        {
            if (on) { if (locked) return; locked = true; pointerLockElement = wantLock ?? body; Send(null, new Event("pointerlockchange") { cancelable = false }); } else if (locked) { locked = false; pointerLockElement = null; overStale = true; Send(null, new Event("pointerlockchange") { cancelable = false }); } else Send(null, new Event("pointerlockerror") { cancelable = false });
        }
        Element wantLock; internal void AskLock(Element e) { wantLock = e; if (OnPointerLock != null) OnPointerLock(true); else PointerLock(true); }
        public void exitPointerLock() { if (!locked) return; if (OnPointerLock != null) OnPointerLock(false); else PointerLock(false); }

        // ---- sending
        readonly Stack<List<Element>> ways = new Stack<List<Element>>();
        static bool Heard(string t) => EventTarget.heard.Contains(t);
        /// <summary>Sends an event down to its target and up again; without a target it goes to the document. False: somebody called preventDefault.</summary>
        internal bool Send(Element t, Event e)
        {
            e.target = t; if (!Heard(e.type)) return true; e.timeStamp = Clock * 1000; var way = ways.Count > 0 ? ways.Pop() : new List<Element>(); for (var x = t; x != null; x = x.up) way.Add(x); window.Call(e, 1); if (!e.stop) { e.currentTarget = null; Call(e, t == null ? 2 : 1); }
            for (int i = way.Count - 1; i > 0 && !e.stop; i--) { e.currentTarget = way[i]; way[i].Call(e, 1); } if (t != null && !e.stop) { e.currentTarget = t; t.Call(e, 2); } if (e.bubbles) { for (int i = 1; i < way.Count && !e.stop; i++) { e.currentTarget = way[i]; way[i].Call(e, 3); } e.currentTarget = null; if (t != null && !e.stop) Call(e, 3); if (!e.stop) window.Call(e, 3); } e.currentTarget = null; way.Clear(); ways.Push(way); return !e.defaultPrevented;
        }
        public override bool dispatchEvent(Event e) => Send(null, e);

        Event Fill(Event e, Element t, int button, double dx, double dy) { e.clientX = px; e.clientY = py; e.movementX = dx; e.movementY = dy; e.button = button; e.buttons = buttons; e.shiftKey = shift; e.ctrlKey = ctrl; e.altKey = alt; Offset(e, t); return e; }
        /// <summary>Where in the target: from the inner edge of its border. Text parts count from the block they stand in, parts of a drawing from the drawing.</summary>
        void Offset(Event e, Element t) { while (t != null && t.svg && t.up != null && t.up.svg) t = t.up; var b = t?.box; double l = 0, u = 0; if (b != null) { l = b.bl; u = b.bt; } while (b != null && b.inline) b = b.host; while (b != null && b.anon) b = b.host; if (b == null) { e.offsetX = e.clientX; e.offsetY = e.clientY; return; } var r = RectOf(b.el); e.offsetX = Math.Floor(e.clientX - r.x - l / 64.0); e.offsetY = Math.Floor(e.clientY - r.y - u / 64.0); }
        bool Pointer(Element t, string type, int button, double dx, double dy) => !Heard(type) || Send(t, Fill(new Event(type), t, button, dx, dy));
        bool Mouse(Element t, string type, int button, double dx, double dy, int n = 0) { if (t == null || !Heard(type)) return true; if (type != "mousemove" && Off(t)) return true; return Send(t, Fill(new Event(type) { detail = n }, t, button, dx, dy)); }
        /// <summary>Fields and buttons that are switched off swallow the mouse.</summary>
        static bool Off(Element t) { for (; t != null; t = t.up) if ((t.tag == "button" || t.tag == "input" || t.tag == "select" || t.tag == "textarea") && t.disabled) return true; return false; }
        /// <summary>A click and what comes of it. n: how many in a row with the mouse, 0 for keys and scripts.</summary>
        internal void Click(Element t, int n = 0, bool key = false)
        {
            if (Off(t)) return; var box = t.input != null && (t.input.kind == "checkbox" || t.input.kind == "radio") ? t : null; bool was = false; if (box != null) { was = box.input.on; box.@checked = !was; } var e = new Event("click") { detail = n }; if (n > 0) Fill(e, t, 0, 0, 0); else if (key) { e.shiftKey = shift; e.ctrlKey = ctrl; e.altKey = alt; } bool go = Send(t, e); if (box != null) { if (!go) box.@checked = was; else if (box.live) { Send(box, new Event("input") { cancelable = false }); Send(box, new Event("change") { cancelable = false }); } return; }
            if (go) for (var l = t; l != null; l = l.up) { if (l.input != null || l.tag == "button") break; if (l.tag != "label") continue; string f = l.getAttribute("for"); var x = f != null ? getElementById(f) : l.querySelector("input,button,select,textarea"); if (x != null && !x.contains(t)) { if (n > 0 && x.Focusable) { lastByMouse = true; Focus(x, false); } Click(x, n); } break; }
        }

        // ---- who is under the pointer
        Element Under() => inside ? Hit(px, py) : null; Element Target(Element t) => locked ? pointerLockElement : captured ?? t;
        public Element elementFromPoint(double x, double y) { Settle(); return x < 0 || y < 0 || x >= width || y >= height ? null : Hit(x, y); }
        internal Element Hit(double x, double y) => painter.Hit(x, y) ?? documentElement;
        static Element Common(Element a, Element b) { for (var x = a; x != null; x = x.up) if (x.contains(b)) return x; return null; }
        /// <summary>Looks again who is under a resting pointer after the page has changed.</summary>
        void Hover(bool tell) { if (barOf != null) return; overStale = false; if (!inside || locked) return; painter.Point(px, py, true); var t = Target(Under()); SetHover(t); if (tell) Edge(t); }
        void SetHover(Element t) { if (t == over && !overStale) return; overStale = false; var c = t == null || over == null ? null : Common(over, t); for (var x = over; x != null && x != c; x = x.up) if (x.hover) { x.hover = false; StateChanged(x, ":hover"); } for (var x = t; x != null && !(x == c && x.hover); x = x.up) if (!x.hover) { x.hover = true; StateChanged(x, ":hover"); } over = t; }
        Element edge;
        void Edge(Element t, int button = -1)
        {
            if (t == edge && !edgeLost) return; var a = edge; bool lost = edgeLost; edgeLost = false; edge = t; if (a != null && !a.live) a = null; var c = a == null || t == null ? null : Common(a, t);
            void One(string kind)
            {
                if (a != null) { if (!lost) Ev(a, kind + "out", t, button); if (Heard(kind + "leave")) for (var x = a; x != null && x != c; x = x.up) Quiet(x, kind + "leave", t, button); }
                if (t != null) { Ev(t, kind + "over", a, button); if (Heard(kind + "enter")) { var l = new List<Element>(); for (var x = t; x != null && x != c; x = x.up) l.Add(x); for (int i = l.Count - 1; i >= 0; i--) Quiet(l[i], kind + "enter", a, button); } }
            }
            One("pointer"); One("mouse");
        }
        void Ev(Element t, string type, Element other, int button) { if (!Heard(type)) return; var e = Fill(new Event(type), t, type[0] == 'p' ? button : 0, 0, 0); e.relatedTarget = other; Send(t, e); }
        void Quiet(Element t, string type, Element other, int button) { var e = Fill(new Event(type), t, type[0] == 'p' ? button : 0, 0, 0); e.relatedTarget = other; e.bubbles = false; e.cancelable = false; Send(t, e); }
        void SetActive(Element t) { var a = pressing; pressing = t; for (var x = a; x != null; x = x.up) if (x.active && (t == null || !x.contains(t))) { x.active = false; StateChanged(x, ":active"); } for (var x = t; x != null; x = x.up) if (!x.active) { x.active = true; StateChanged(x, ":active"); } }
        internal void Capture(Element e) { if (capFinger != null) { capFinger.cap = e; return; } if (e != null && buttons == 0) return; captured = e; }

        // ---- focus
        internal void Focus(Element e, bool ring)
        {
            if (e != null && !e.Focusable && !(ring && e.look != null && e.look.Scrolls)) return; var a = focus_; if (a == e) return; if (e != null && !ring && !lastByMouse) ring = true; lastByMouse = false; focus_ = null; if (a != null) { a.focused = a.ring = false; StateChanged(a, ":focus"); for (var x = a.up; x != null; x = x.up) StateChanged(x, ":focus"); if (a.live) { Send(a, new Event("blur") { bubbles = false, cancelable = false }); Send(a, new Event("focusout") { cancelable = false }); } if (focus_ != null) return; }
            if (e == null) return; focus_ = e; e.focused = true; e.ring = ring || e.input != null && e.input.kind != "range" && e.input.kind != "checkbox" && e.input.kind != "radio"; StateChanged(e, ":focus"); for (var x = e.up; x != null; x = x.up) StateChanged(x, ":focus"); Send(e, new Event("focus") { bubbles = false, cancelable = false }); Send(e, new Event("focusin") { cancelable = false });
        }
        /// <summary>Tab: on to the next element that takes the keyboard.</summary>
        void Walk(bool back)
        {
            var l = new List<Element>(); int at = 0; void See(Element e) { for (var x = e.first; x != null; x = x.next) { if (x == start) at = l.Count; if (x.isText || x.look == null || x.look.display == Dis.None) continue; int n = l.Count; bool me = x.Focusable && x.look.ink.visible && x.tabIndex >= 0; if (me) l.Add(x); See(x); if (!me && l.Count == n && x.box != null && !x.box.Textual && x.look.Scrolls && x.look.ink.visible && x.box.ScrollH > x.box.ClientH) l.Add(x); } } See(body); if (l.Count == 0) return; int i = focus_ == null ? back ? at : at - 1 : l.IndexOf(focus_); i = back ? i <= 0 ? l.Count - 1 : i - 1 : (i + 1) % l.Count; keyLast = true; Focus(l[i], true); Settle(); Reveal(l[i], new ScrollIntoViewOptions { block = "seen" });
        }

        // ---- sliders
        void Slide()
        {
            var e = slider; if (e?.box == null) return; var r = RectOf(e); double w = e.box.w / 64.0 - (e.box.bl + e.box.br + e.box.pl + e.box.pr) / 64.0 - 16, x = px - r.x - (e.box.bl + e.box.pl) / 64.0 - 8; Try(e, e.input.Snap(e.input.lo + Math.Max(0, Math.Min(1, w > 0 ? Math.Max(0, Math.Min(w, x)) / w : 0)) * (e.input.hi - e.input.lo)));
        }
        void Try(Element e, double v) { string s = JS.Str(v); if (s == e.input.value) return; e.input.touched = true; e.input.Set(e, s); Send(e, new Event("input") { cancelable = false }); }
        void Nudge(Element e, string code)
        {
            var q = e.input; double d = q.free ? (q.hi - q.lo) / 100 : q.step, big = Math.Max(d, (q.hi - q.lo) / 10), v = q.num; switch (code) { case "ArrowLeft": case "ArrowDown": v -= d; break; case "ArrowRight": case "ArrowUp": v += d; break; case "PageUp": v += big; break; case "PageDown": v -= big; break; case "Home": v = q.lo; break; case "End": v = q.hi; break; } string was = q.value; Try(e, q.Snap(v)); if (q.value != was) Send(e, new Event("change") { cancelable = false });
        }

        // ---- scrolling
        /// <summary>False: the wheel moves things at once instead of gliding there.</summary>
        public bool SmoothScroll = true; readonly List<Glide> glides = new List<Glide>();
        sealed class Glide
        {
            public Element e; public double a, b, t0, len; Ease way = new Ease(0.42, 0, 0.58, 1);
            public double At(double t) => len <= 0 || t >= t0 + len ? b : a + (b - a) * way.At(Math.Max(0, (t - t0) / len));
            public void Aim(double from, double to, double t, bool key)
            { // short ways take 200 ms, long ones 100, keys always 150
                double d = to - from, v = len > 0 && t > t0 && t < t0 + len ? (At(t + 1e-3) - At(t - 1e-3)) / 2e-3 : 0, n = key ? 0.15 : Math.Max(6, Math.Min(12, 12 - (Math.Abs(d) - 120) / 60)) / 60; if (v != 0 && d / v > 0) n = Math.Min(n, d / v * 2.5); way = new Ease(0.42, d == 0 ? 0 : 0.42 * Math.Max(-1000, Math.Min(1000, v * n / d)), 0.58, 1); a = from; b = to; t0 = t; len = n;
            }
        }
        double Aim(Element e) { foreach (var g in glides) if (g.e == e) return g.b; return e.top; }
        void Roll(Element e, double to, bool key = false)
        {
            if (e.box == null) return; to = Math.Max(0, Math.Min(e.box.ScrollH - e.box.ClientH, to)); if (!SmoothScroll) { ScrollTo(e, e.left, to); return; } foreach (var g in glides) if (g.e == e) { if (Math.Abs(g.b - to) > 0.01) g.Aim(g.At(now), to, now, key); return; } if (to == e.top) return; var n = new Glide { e = e }; n.Aim(e.top, to, now, key); glides.Add(n);
        }
        void Rolling() { for (int i = glides.Count - 1; i >= 0; i--) { var g = glides[i]; if (!g.e.live || g.e.box == null) { glides.RemoveAt(i); continue; } if (now >= g.t0 + g.len) glides.RemoveAt(i); Shove(g.e, g.e.left, Math.Round(g.At(now))); } }
        internal void ScrollTo(Element e, double x, double y) { for (int i = glides.Count - 1; i >= 0; i--) if (glides[i].e == e) glides.RemoveAt(i); Shove(e, x, y); }
        void Shove(Element e, double x, double y) { var b = e.box; if (b == null || b.Textual || !b.s.Clips) return; double mx = Math.Max(0, b.ScrollW - b.ClientW), my = Math.Max(0, b.ScrollH - b.ClientH); x = Math.Max(0, Math.Min(mx, x)); y = Math.Max(0, Math.Min(my, y)); if (double.IsNaN(x)) x = 0; if (double.IsNaN(y)) y = 0; if (x == e.left && y == e.top) return; e.left = x; e.top = y; if ((x != 0 || y != 0) && !rolled.Contains(e)) rolled.Add(e); painter.stale = true; overStale = true; if (Heard("scroll")) Send(e, new Event("scroll") { bubbles = false, cancelable = false }); }
        internal void Reveal(Element e, ScrollIntoViewOptions o)
        {
            for (var q = e.box?.host; q != null; q = q.host) { if (q.anon || !q.s.Clips || q.Textual) continue; var h = q.el; var r = RectOf(e); var c = RectOf(h); double top = c.y + q.bt / 64.0, room = q.ClientH, a = r.y - top, to; string how = o?.block ?? "start"; switch (how) { case "center": to = a + (r.height - room) / 2; break; case "end": to = a + r.height - room; break; case "seen": to = a >= 0 && a + r.height <= room ? 0 : a + r.height <= 0 || a >= room ? a + (r.height - room) / 2 : a < 0 ? a : Math.Min(a, a + r.height - room); break; case "nearest": to = a >= 0 && a + r.height <= room ? 0 : a < 0 ? a : Math.Min(a, a + r.height - room); break; default: to = a; break; } double left = c.x + q.bl / 64.0, w = q.ClientW, u = r.x - left, tx = u >= 0 && u + r.width <= w ? 0 : u < 0 ? u : Math.Min(u, u + r.width - w); ScrollTo(h, h.left + Math.Round(tx), h.top + Math.Round(to)); }
        }
        void Page(Element from, double n, bool px) { for (var q = from ?? Over; q != null; q = q.up) { var b = q.box; if (b == null || b.Textual || b.s.overY < Ov.Auto || b.ScrollH <= b.ClientH) continue; double d = px ? n : n * b.ClientH * 0.875; Roll(q, Aim(q) + d, true); return; } }

        // ---- scroll bars
        double barGrab, barFrom, barNext; int barDir; internal bool BarHeld(Element e) => barOf == e && barDir == 0; internal int BarPressed(Element e) => barOf == e ? barDir : 0;
        /// <summary>A press on a scroll bar: grabs the thumb or moves by a page or a line. part: see HitBar.</summary>
        void Bar(Element e, int part) { barOf = e; barDir = part; barGrab = py; barFrom = e.top; painter.stale = true; if (part == 0) { ScrollTo(e, e.left, e.top); return; } Roll(e, Aim(e) + BarStep(), false); barNext = now + 0.25; }
        double BarStep() => Math.Abs(barDir) == 1 ? 40 * barDir : Math.Sign(barDir) * barOf.box.ClientH * 0.875;
        /// <summary>A bar that is held down: after a while it runs on by itself, twenty steps a second, until the thumb is under the pointer.</summary>
        void RunBar(double dt) { if (barOf.box == null || now < barNext) return; if (painter.HitBar(px, py, out int p) == barOf && p == barDir) { double to = barOf.top + BarStep() * 20 * Math.Min(dt, now - barNext); ScrollTo(barOf, barOf.left, to); } }
        void DragBar() { if (barOf?.box == null || barDir != 0) return; double k = painter.BarScale(barOf.box); if (k > 0) ScrollTo(barOf, barOf.left, barFrom + (py - barGrab) * k); }

        // ---- time
        internal double Clock => now; public double Time => now;
        /// <summary>One frame: timers, movement, the callbacks of requestAnimationFrame. Then Render() gives the picture.</summary>
        public void Tick(double dt) { if (dt > 0) now += dt; Settle(); window.Timers(); if (glides.Count > 0) Rolling(); if (barOf != null && barDir != 0) RunBar(dt); if (moving.Count > 0) Move(); window.Frames(); if (overStale && inside) { Settle(); Hover(true); } }

        // ---- places on the screen
        /// <summary>Where an element is, with scrolling and transforms, in pixels.</summary>
        internal DOMRect RectOf(Element e)
        {
            var b = e.box; double x0 = 0, y0 = 0, x1 = b.w / 64.0, y1 = b.h / 64.0; if (b.inline) { var l = b.host?.lines; if (l == null) return default; int a = int.MaxValue, c = int.MaxValue, d = int.MinValue, f = int.MinValue; for (int i = 0; i < l.fn; i++) if (l.f[i].b == b && l.f[i].k == 1) { ref var g = ref l.f[i]; a = Math.Min(a, g.x); c = Math.Min(c, g.y); d = Math.Max(d, g.x + g.w); f = Math.Max(f, g.y + g.h); } if (d < a) return default; x0 = a / 64.0; y0 = c / 64.0; x1 = d / 64.0; y1 = f / 64.0; if (b.s.pos == Pos.Relative) { double sx = b.s.left.Sized ? b.s.left.At(0) / 64.0 : 0, sy = b.s.top.Sized ? b.s.top.At(0) / 64.0 : 0; x0 += sx; x1 += sx; y0 += sy; y1 += sy; } b = b.host; goto up; }
        next: if (b.s.transform.Length > 0) { var m = Painter.Matrix(b); double a0 = double.MaxValue, a1 = double.MaxValue, b0 = double.MinValue, b1 = double.MinValue; for (int i = 0; i < 4; i++) { double px = (i & 1) == 0 ? x0 : x1, py = i < 2 ? y0 : y1, qx = m.a * px + m.c * py + m.e, qy = m.b * px + m.d * py + m.f; a0 = Math.Min(a0, qx); a1 = Math.Min(a1, qy); b0 = Math.Max(b0, qx); b1 = Math.Max(b1, qy); } x0 = a0; y0 = a1; x1 = b0; y1 = b1; }
            x0 += b.x / 64.0; x1 += b.x / 64.0; y0 += b.y / 64.0; y1 += b.y / 64.0; b = b.host; if (b == null) return new DOMRect(x0, y0, x1 - x0, y1 - y0); up: if (!b.anon && (b.el.top != 0 || b.el.left != 0)) { x0 -= b.el.left; x1 -= b.el.left; y0 -= b.el.top; y1 -= b.el.top; } goto next;
        }
    }
}
