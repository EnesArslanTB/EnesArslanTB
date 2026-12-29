// The page as a tree: elements and texts with the names the browser gives them, and the reader for the html the interface writes.
using System;
using System.Collections.Generic;
using System.Text;

namespace Korada.Dom
{
    /// <summary>One node of the page. Texts are nodes too (isText); they never show up in children, parentElement or the selectors.</summary>
    public sealed class Element : EventTarget
    {
        internal readonly Document doc; internal readonly string tag; internal readonly bool svg; internal string text; // text: only for text nodes
        internal Element up, first, last, prev, next; internal bool live; // live: hangs in the page
        internal string[] an = None, av = None; internal int ac; internal string idv = ""; internal string[] cls = None; internal static readonly string[] None = new string[0];
        ClassList cl; ClassName cn; Dataset ds; CssStyle st; internal Element shelf; // shelf: what a template holds
        // ---- what the engine knows about it
        internal Style css, look; internal Style cssBefore, cssAfter; internal byte stale; internal bool hover, active, focused, ring; // stale: 1 itself, 2 with everything below, 4 something below
        internal Box box; internal double top, left; internal Motion motion; internal Decl[] inl; internal InputState input; internal CanvasRenderingContext2D ctx; internal double cw = 300, ch = 150; internal SvgCache svgc;

        internal Element(Document d, string t, bool s = false) { doc = d; tag = t; svg = s; if (t == "input") input = new InputState(); }
        internal bool isText => tag == "#text"; internal bool isBag => tag == "#bag";

        // ---- names, classes, attributes
        public string tagName => svg ? tag : tag.ToUpperInvariant(); public string localName => tag; public string nodeName => isText ? "#text" : tagName; public double nodeType => isText ? 3 : isBag ? 11 : 1;
        public string id { get => idv; set => setAttribute("id", value); }
        public ClassName className { get => cn ??= new ClassName(this); set => setAttribute("class", value?.baseVal ?? ""); }
        public ClassList classList => cl ??= new ClassList(this);
        public Dataset dataset => ds ??= new Dataset(this);
        public CssStyle style => st ??= new CssStyle(this);
        internal CssStyle StyleOrNull => st;
        public string title { get => getAttribute("title") ?? ""; set => setAttribute("title", value); }
        public bool hidden { get => hasAttribute("hidden"); set { if (value) setAttribute("hidden", ""); else removeAttribute("hidden"); } }
        public bool disabled { get => hasAttribute("disabled"); set { if (value) setAttribute("disabled", ""); else removeAttribute("disabled"); } }
        public double tabIndex { get { var s = getAttribute("tabindex"); return s != null ? JS.Num(s) : Focusable ? 0 : -1; } set => setAttribute("tabindex", JS.Str(value)); }

        int At(string n) { for (int i = 0; i < ac; i++) if (an[i] == n) return i; return -1; }
        public string getAttribute(string n) { if (n == "style") st?.Write(); int i = At(n); if (i < 0 && !svg) i = At(n.ToLowerInvariant()); return i < 0 ? null : av[i]; }
        internal string Attr(string n) { int i = At(n); return i < 0 ? null : av[i]; }
        public bool hasAttribute(string n) => getAttribute(n) != null;
        public void setAttribute(string n, string v)
        {
            v ??= "null"; if (!svg) n = n.ToLowerInvariant(); int i = At(n); string old = null; if (i >= 0) { old = av[i]; if (old == v) { if (tag == "canvas" && (n == "width" || n == "height")) ctx?.Resize(); return; } av[i] = v; } else { if (ac == an.Length) { int k = Math.Max(4, ac * 2); Array.Resize(ref an, k); Array.Resize(ref av, k); } an[ac] = n; av[ac++] = v; } Changed(n, old, v);
        }
        public void setAttribute(string n, double v) => setAttribute(n, JS.Str(v));
        public void removeAttribute(string n) { if (!svg) n = n.ToLowerInvariant(); int i = At(n); if (i < 0) return; string old = av[i]; ac--; for (; i < ac; i++) { an[i] = an[i + 1]; av[i] = av[i + 1]; } an[ac] = av[ac] = null; Changed(n, old, null); }
        public bool toggleAttribute(string n) { if (hasAttribute(n)) { removeAttribute(n); return false; } setAttribute(n, ""); return true; }

        void Changed(string n, string old, string v)
        {
            switch (n)
            {
                case "id": idv = v ?? ""; if (live) doc.Named(this); break;
                case "class": { var o = cls; cls = v == null ? None : Split(v); doc.ClassChanged(this, o, cls); } break;
                case "style": style.Text(v ?? "", false); break;
                case "value": if (input != null && !input.touched) input.Set(this, v ?? ""); break;
                case "checked": if (input != null && !input.touched) { input.on = v != null; Paint(); } break;
                case "min": case "max": case "step": case "type": if (input != null) { input.Read(this); Paint(); } break;
                case "width": case "height": if (tag == "canvas") { double d = JS.ParseFloat(v); if (!(d >= 0)) d = n == "width" ? 300 : 150; if (n == "width") cw = Math.Floor(d); else ch = Math.Floor(d); ctx?.Resize(); if (box != null) box.Dirty(); } break;
            }
            if (svg) doc.SvgChanged(this, n); doc.AttrChanged(this, n, old, v);
        }
        internal static string[] Split(string v)
        {
            if (v.Length == 0) return None; int n = 0; bool w = false; foreach (char c in v) { bool s = c <= ' '; if (!s && !w) n++; w = !s; } if (n == 0) return None; var r = new string[n]; int k = 0, a = -1; for (int i = 0; i <= v.Length; i++) { bool s = i == v.Length || v[i] <= ' '; if (s) { if (a >= 0) { r[k++] = string.Intern(v.Substring(a, i - a)); a = -1; } } else if (a < 0) a = i; } return r;
        }
        internal void Silent(string n, string v) { int i = At(n); if (v == null) return; if (i >= 0) { av[i] = v; return; } if (ac == an.Length) { int k = Math.Max(4, ac * 2); Array.Resize(ref an, k); Array.Resize(ref av, k); } an[ac] = n; av[ac++] = v; }
        internal bool Has(string c) { foreach (var x in cls) if ((object)x == (object)c || x == c) return true; return false; }
        internal void Paint() { if (live) doc.Repaint(this); }

        // ---- family
        public Element parentElement => up != null && !up.isBag ? up : null; public Element parentNode => up;
        public Element firstChild => first; public Element lastChild => last;
        public Element firstElementChild { get { var e = first; while (e != null && e.isText) e = e.next; return e; } }
        public Element lastElementChild { get { var e = last; while (e != null && e.isText) e = e.prev; return e; } }
        public Element nextElementSibling { get { var e = next; while (e != null && e.isText) e = e.next; return e; } }
        public Element previousElementSibling { get { var e = prev; while (e != null && e.isText) e = e.prev; return e; } }
        public Element nextSibling => next; public Element previousSibling => prev;
        public Arr<Element> children { get { var r = new Arr<Element>(); for (var e = first; e != null; e = e.next) if (!e.isText) r.push(e); return r; } }
        public double childElementCount { get { int n = 0; for (var e = first; e != null; e = e.next) if (!e.isText) n++; return n; } }
        public bool contains(Element e) { for (; e != null; e = e.up) if (e == this) return true; return false; }
        public Element content => shelf ??= new Element(doc, "#bag");
        public bool isConnected => live;

        public void append(params Element[] l) { foreach (var e in l) Put(e, null); }
        public void append(string t) => Put(new Element(doc, "#text") { text = t }, null);
        public void append(Element a, string t) { Put(a, null); append(t); }
        public Element appendChild(Element e) { Put(e, null); return e; }
        public void prepend(params Element[] l) { var b = first; foreach (var e in l) Put(e, b); }
        public void after(params Element[] l) { if (up == null) return; var b = next; foreach (var e in l) up.Put(e, b); }
        public void before(params Element[] l) { if (up == null) return; foreach (var e in l) up.Put(e, this); }
        public Element insertBefore(Element e, Element b) { Put(e, b); return e; }
        public void replaceWith(params Element[] l) { if (up == null) return; before(l); remove(); }
        public void replaceChildren(params Element[] l) { while (first != null) first.remove(); append(l); }
        public void remove() { if (up == null) return; var p = up; Unlink(); p.doc.ChildrenChanged(p, null); }
        public Element removeChild(Element e) { if (e != null && e.up == this) e.remove(); return e; }

        void Unlink()
        {
            var p = up; if (prev != null) prev.next = next; else p.first = next; if (next != null) next.prev = prev; else p.last = prev; up = prev = next = null; if (live) { doc.Leaving(this, p); Live(false); }
        }
        internal void Put(Element e, Element before)
        {
            if (e == null || e == this) return; if (e.isBag) { while (e.first != null) Put(e.first, before); return; } if (before == e) before = e.next; if (e.contains(this)) return; if (e.up != null) { var old = e.up; e.Unlink(); if (old != this) old.doc.ChildrenChanged(old, null); }
            e.up = this; if (before == null) { e.prev = last; if (last != null) last.next = e; else first = e; last = e; } else { e.prev = before.prev; e.next = before; if (before.prev != null) before.prev.next = e; else first = e; before.prev = e; }
            if (live) { e.Live(true); doc.Arriving(e); } doc.ChildrenChanged(this, e);
        }
        void Live(bool on) { live = on; if (!on) { box = null; css = look = cssBefore = cssAfter = null; hover = active = false; motion = null; stale = 0; svgc = null; } if (on && idv.Length > 0) doc.Named(this); for (var e = first; e != null; e = e.next) e.Live(on); }

        // ---- text and html
        public string textContent
        {
            get { if (isText) return text; if (first == null) return ""; if (first == last && first.isText) return first.text; var b = new StringBuilder(); Words(b); return b.ToString(); }
            set { value ??= ""; if (isText) { if (text != value) { text = value; if (live) doc.TextChanged(this); } return; } if (first != null && first == last && first.isText && value.Length > 0) { first.textContent = value; return; } if (first == null && value.Length == 0) return; while (first != null) { var e = first; e.Unlink(); } if (value.Length > 0) Put(new Element(doc, "#text") { text = value }, null); else doc.ChildrenChanged(this, null); }
        }
        public string innerText { get => textContent; set => textContent = value; }
        public string nodeValue { get => isText ? text : null; set { if (isText) textContent = value; } }
        void Words(StringBuilder b) { for (var e = first; e != null; e = e.next) if (e.isText) b.Append(e.text); else e.Words(b); }
        public string innerHTML
        {
            get { var b = new StringBuilder(); for (var e = (tag == "template" ? content : this).first; e != null; e = e.next) e.Write(b); return b.ToString(); }
            set { var to = tag == "template" ? content : this; while (to.first != null) { var e = to.first; e.Unlink(); } if (!string.IsNullOrEmpty(value)) { var bag = Html.Read(doc, value, this); while (bag.first != null) to.Put(bag.first, null); } doc.ChildrenChanged(to, null); }
        }
        public string outerHTML { get { var b = new StringBuilder(); Write(b); return b.ToString(); } }
        public void insertAdjacentHTML(string where, string html) { var bag = Html.Read(doc, html, this); switch (where) { case "beforebegin": before(bag); break; case "afterbegin": prepend(bag); break; case "afterend": after(bag); break; default: append(bag); break; } }
        void Write(StringBuilder b)
        {
            if (isText) { foreach (char c in text) switch (c) { case '&': b.Append("&amp;"); break; case '<': b.Append("&lt;"); break; case '>': b.Append("&gt;"); break; case '\u00a0': b.Append("&nbsp;"); break; default: b.Append(c); break; } return; }
            st?.Write(); b.Append('<').Append(tag); for (int i = 0; i < ac; i++) { b.Append(' ').Append(an[i]).Append("=\""); foreach (char c in av[i]) switch (c) { case '&': b.Append("&amp;"); break; case '"': b.Append("&quot;"); break; case '\u00a0': b.Append("&nbsp;"); break; default: b.Append(c); break; } b.Append('"'); } b.Append('>'); if (!svg && Html.IsVoid(tag)) return;
            for (var e = (tag == "template" ? content : this).first; e != null; e = e.next) e.Write(b); b.Append("</").Append(tag).Append('>');
        }

        // ---- searching
        public Element querySelector(string s) { var q = Selector.Get(s); if (q.OnlyId != null) { if (live) { var x = doc.getElementById(q.OnlyId); if (x == null) return null; if (x != this && contains(x)) return x; } } return Find(this, q); }
        internal Element Search(string id) { if (idv == id) return this; for (var e = first; e != null; e = e.next) if (!e.isText) { var x = e.Search(id); if (x != null) return x; } return null; }
        static Element Find(Element r, Selector q) { for (var e = r.first; e != null; e = e.next) { if (e.isText) continue; if (q.Matches(e)) return e; var x = Find(e, q); if (x != null) return x; } return null; }
        public Arr<Element> querySelectorAll(string s) { var r = new Arr<Element>(); All(this, Selector.Get(s), r); return r; }
        static void All(Element r, Selector q, Arr<Element> l) { for (var e = r.first; e != null; e = e.next) { if (e.isText) continue; if (q.Matches(e)) l.push(e); All(e, q, l); } }
        public bool matches(string s) => !isText && Selector.Get(s).Matches(this);
        public Element closest(string s) { var q = Selector.Get(s); for (var e = isText ? up : this; e != null && !e.isBag; e = e.up) if (q.Matches(e)) return e; return null; }

        // ---- place and size (brings the page up to date first)
        public DOMRect getBoundingClientRect() { doc.Settle(); return box == null ? default : doc.RectOf(this); }
        public double offsetWidth { get { doc.Settle(); return box == null ? 0 : Math.Round(box.w / 64.0, MidpointRounding.AwayFromZero); } }
        public double offsetHeight { get { doc.Settle(); return box == null ? 0 : Math.Round(box.h / 64.0, MidpointRounding.AwayFromZero); } }
        public double offsetLeft { get { var r = getBoundingClientRect(); var p = offsetParent; if (p == null) return Math.Round(r.left); var q = p.getBoundingClientRect(); return Math.Round(r.left - q.left - p.clientLeft); } }
        public double offsetTop { get { var r = getBoundingClientRect(); var p = offsetParent; if (p == null) return Math.Round(r.top); var q = p.getBoundingClientRect(); return Math.Round(r.top - q.top - p.clientTop); } }
        public Element offsetParent { get { doc.Settle(); for (var e = up; e != null; e = e.up) if (e.box != null && e.look.Holds) return e; return doc.body; } }
        public double clientLeft { get { doc.Settle(); return box == null ? 0 : box.bl >> 6; } } public double clientTop { get { doc.Settle(); return box == null ? 0 : box.bt >> 6; } }
        public double clientWidth { get { if (this == doc.documentElement) return doc.width; doc.Settle(); return box == null || box.inline ? 0 : box.ClientW; } }
        public double clientHeight { get { if (this == doc.documentElement) return doc.height; doc.Settle(); return box == null || box.inline ? 0 : box.ClientH; } }
        public double scrollWidth { get { doc.Settle(); return box == null ? 0 : box.ScrollW; } } public double scrollHeight { get { doc.Settle(); return box == null ? 0 : box.ScrollH; } }
        public double scrollTop { get => top; set { doc.Settle(); doc.ScrollTo(this, left, value); } } public double scrollLeft { get => left; set { doc.Settle(); doc.ScrollTo(this, value, top); } }
        public void scrollTo(double x, double y) { doc.Settle(); doc.ScrollTo(this, x, y); }
        public void scrollIntoView(ScrollIntoViewOptions o = null) { doc.Settle(); doc.Reveal(this, o); }

        // ---- fields, focus, pointer
        public string value { get => input != null ? input.value : getAttribute("value") ?? (tag == "output" || tag == "textarea" ? textContent : ""); set { if (input != null) { input.touched = true; input.Set(this, value); } else if (tag == "output" || tag == "textarea") textContent = value; else setAttribute("value", value); } }
        public double valueAsNumber { get => JS.Num(value); set => this.value = JS.Str(value); }
        public bool @checked { get => input != null && input.on; set { if (input == null) return; input.touched = true; if (input.on != value) { input.on = value; doc.StateChanged(this, ":checked"); Paint(); } } }
        public string type { get => getAttribute("type") ?? (tag == "input" ? "text" : tag == "button" ? "submit" : ""); set => setAttribute("type", value); }
        public string min { get => getAttribute("min") ?? ""; set => setAttribute("min", value); } public string max { get => getAttribute("max") ?? ""; set => setAttribute("max", value); } public string step { get => getAttribute("step") ?? ""; set => setAttribute("step", value); }
        internal bool Focusable => !disabled && (tag == "button" || tag == "input" || tag == "a" || tag == "select" || tag == "textarea" || hasAttribute("tabindex"));
        public void focus() => doc.Focus(this, doc.keyLast); public void focus(FocusOptions o) => focus(); public void blur() { if (doc.activeElement == this) doc.Focus(null, false); }
        public void click() => doc.Click(this);
        public override bool dispatchEvent(Event e) => doc.Send(this, e);
        public Action onclick { get => clickf; set { if (clickf == null && value != null) { addEventListener("click", () => clickf?.Invoke()); } clickf = value; } } Action clickf;
        public void setPointerCapture(double id) => doc.Capture(this); public void releasePointerCapture(double id) { if (doc.captured == this) doc.Capture(null); } public bool hasPointerCapture(double id) => doc.captured == this;
        /// <summary>Asks the host for the pointer. The answer comes as pointerlockchange or pointerlockerror on the document.</summary>
        public Promise requestPointerLock(PointerLockOptions o = null) { doc.AskLock(this); return null; }

        // ---- canvas
        public double width { get => tag == "canvas" ? cw : JS.ParseFloat(getAttribute("width") ?? "0"); set => setAttribute("width", JS.Str(Math.Floor(Math.Max(0, value)))); }
        public double height { get => tag == "canvas" ? ch : JS.ParseFloat(getAttribute("height") ?? "0"); set => setAttribute("height", JS.Str(Math.Floor(Math.Max(0, value)))); }
        public CanvasRenderingContext2D getContext(string kind, CanvasOptions o = null) => kind == "2d" && tag == "canvas" ? ctx ??= new CanvasRenderingContext2D(this, o != null && o.willReadFrequently) : null;
        public override string ToString() => isText ? "\"" + text + "\"" : "<" + tag + (idv.Length > 0 ? "#" + idv : "") + (cls.Length > 0 ? "." + string.Join(".", cls) : "") + ">";
    }

    public sealed class ScrollIntoViewOptions { public string block = "start", inline = "nearest", behavior = "auto"; }
    public sealed class FocusOptions { public bool preventScroll, focusVisible; }
    public sealed class PointerLockOptions { public bool unadjustedMovement; }
    public sealed class CanvasOptions { public bool willReadFrequently, alpha = true, desynchronized; public string colorSpace; }
    /// <summary>Stands where the browser returns a promise that nobody waits for.</summary>
    public sealed class Promise { public Promise @catch(Action<object> f) => this; public Promise @catch(Action f) => this; public Promise then(Action f) => this; }

    public struct DOMRect { public double x, y, width, height; public DOMRect(double x, double y, double w, double h) { this.x = x; this.y = y; width = w; height = h; } public double left => width < 0 ? x + width : x; public double top => height < 0 ? y + height : y; public double right => width < 0 ? x : x + width; public double bottom => height < 0 ? y : y + height; }

    /// <summary>What el.className gives: used like a string, and with baseVal for drawings.</summary>
    public sealed class ClassName
    {
        readonly Element e; readonly string s; internal ClassName(Element x) { e = x; } ClassName(string x) { s = x; }
        public string baseVal { get => e != null ? e.Attr("class") ?? "" : s ?? ""; set { if (e != null) e.setAttribute("class", value ?? ""); } }
        public static implicit operator string(ClassName c) => c?.baseVal; public static implicit operator ClassName(string s) => new ClassName(s); public override string ToString() => baseVal; public double length => baseVal.Length;
        public static bool operator ==(ClassName a, string b) => a?.baseVal == b; public static bool operator !=(ClassName a, string b) => a?.baseVal != b; public override bool Equals(object o) => o != null && o.ToString() == baseVal; public override int GetHashCode() => baseVal.GetHashCode();
    }

    public sealed class ClassList
    {
        readonly Element e; internal ClassList(Element x) { e = x; }
        public double length => e.cls.Length; public string this[int i] => (uint)i < (uint)e.cls.Length ? e.cls[i] : null; public string this[double i] => this[(int)i]; public string value { get => e.Attr("class") ?? ""; set => e.setAttribute("class", value); }
        public bool contains(string c) => e.Has(c);
        public void add(string c) { if (!e.Has(c)) { string v = e.Attr("class"); e.setAttribute("class", string.IsNullOrWhiteSpace(v) ? c : string.Join(" ", e.cls) + " " + c); } }
        public void add(params string[] l) { foreach (var c in l) add(c); }
        public void remove(string c) { if (!e.Has(c)) return; var b = new StringBuilder(); foreach (var x in e.cls) if (x != c) { if (b.Length > 0) b.Append(' '); b.Append(x); } e.setAttribute("class", b.ToString()); }
        public void remove(params string[] l) { foreach (var c in l) remove(c); }
        public bool toggle(string c) { if (e.Has(c)) { remove(c); return false; } add(c); return true; }
        public bool toggle(string c, bool on) { if (on) add(c); else remove(c); return on; }
        public bool replace(string a, string b) { if (!e.Has(a)) return false; remove(a); add(b); return true; }
        public override string ToString() => value;
    }

    /// <summary>data-… attributes. A name that is not there gives null.</summary>
    public sealed class Dataset
    {
        readonly Element e; internal Dataset(Element x) { e = x; } static readonly Dictionary<string, string> names = new Dictionary<string, string>();
        static string Name(string k) { if (names.TryGetValue(k, out var r)) return r; var b = new StringBuilder("data-"); foreach (char c in k) if (c >= 'A' && c <= 'Z') b.Append('-').Append((char)(c + 32)); else b.Append(c); return names[k] = b.ToString(); }
        public string this[string k] { get => e.Attr(Name(k)); set => e.setAttribute(Name(k), value ?? "undefined"); }
        public void set(string k, double v) => this[k] = JS.Str(v); public bool has(string k) => e.Attr(Name(k)) != null; public bool delete(string k) { bool h = has(k); if (h) e.removeAttribute(Name(k)); return h; }
    }

    /// <summary>Reads html: void tags, entities, attributes with and without quotes, drawings, the few omitted end tags the interface makes use of.</summary>
    internal static class Html
    {
        static readonly HashSet<string> voids = new HashSet<string> { "br", "img", "input", "hr", "link", "meta", "wbr", "col", "area", "base", "embed", "source", "track", "param" };
        public static bool IsVoid(string t) => voids.Contains(t);
        static readonly Dictionary<string, string> ent = new Dictionary<string, string> { ["amp"] = "&", ["lt"] = "<", ["gt"] = ">", ["quot"] = "\"", ["apos"] = "'", ["nbsp"] = "\u00a0", ["times"] = "×", ["deg"] = "°", ["hellip"] = "…", ["ndash"] = "–", ["mdash"] = "—", ["rarr"] = "→", ["larr"] = "←", ["uarr"] = "↑", ["darr"] = "↓", ["middot"] = "·", ["bull"] = "•", ["laquo"] = "«", ["raquo"] = "»", ["ldquo"] = "“", ["rdquo"] = "”", ["lsquo"] = "‘", ["rsquo"] = "’", ["copy"] = "©", ["minus"] = "−", ["shy"] = "\u00ad", ["thinsp"] = "\u2009", ["ensp"] = "\u2002", ["emsp"] = "\u2003", ["zwnj"] = "\u200c", ["half"] = "½", ["frac12"] = "½", ["frac14"] = "¼", ["check"] = "✓", ["euro"] = "€" };

        internal static string Decode(string s, int a, int b)
        {
            int k = s.IndexOf('&', a, b - a); if (k < 0) return s.Substring(a, b - a); var r = new StringBuilder(); r.Append(s, a, k - a);
            while (k < b)
            {
                char c = s[k]; if (c != '&') { r.Append(c); k++; continue; } int e = k + 1; if (e < b && s[e] == '#') { bool hex = e + 1 < b && (s[e + 1] | 32) == 'x'; int q = e + (hex ? 2 : 1), v = 0, q0 = q; while (q < b && (hex ? Uri.IsHexDigit(s[q]) : s[q] >= '0' && s[q] <= '9')) { v = v * (hex ? 16 : 10) + (s[q] <= '9' ? s[q] - '0' : (s[q] | 32) - 'a' + 10); q++; } if (q > q0 && v > 0 && v < 0x110000) { r.Append(char.ConvertFromUtf32(v)); k = q < b && s[q] == ';' ? q + 1 : q; continue; } r.Append(c); k++; continue; }
                while (e < b && (char.IsLetterOrDigit(s[e]))) e++; if (e > k + 1 && ent.TryGetValue(s.Substring(k + 1, e - k - 1), out var x)) { r.Append(x); k = e < b && s[e] == ';' ? e + 1 : e; } else { r.Append(c); k++; }
            }
            return r.ToString();
        }
        static readonly Dictionary<string, string> svgNames = new Dictionary<string, string> { ["lineargradient"] = "linearGradient", ["radialgradient"] = "radialGradient", ["clippath"] = "clipPath", ["textpath"] = "textPath", ["foreignobject"] = "foreignObject" }, svgAttrs = new Dictionary<string, string> { ["viewbox"] = "viewBox", ["gradientunits"] = "gradientUnits", ["gradienttransform"] = "gradientTransform", ["preserveaspectratio"] = "preserveAspectRatio", ["spreadmethod"] = "spreadMethod", ["pathlength"] = "pathLength" };

        static bool Closes(string open, string t)
        {
            switch (open)
            {
                case "li": return t == "li"; case "dt": case "dd": return t == "dt" || t == "dd"; case "option": return t == "option"; case "td": case "th": return t == "td" || t == "th" || t == "tr" || t == "tbody" || t == "tfoot"; case "tr": return t == "tr" || t == "tbody" || t == "tfoot" || t == "thead"; case "thead": case "tbody": return t == "tbody" || t == "tfoot" || t == "thead";
                case "p": switch (t) { case "p": case "div": case "ul": case "ol": case "dl": case "h1": case "h2": case "h3": case "h4": case "section": case "article": case "header": case "footer": case "nav": case "aside": case "table": case "form": case "fieldset": case "main": case "figure": case "hr": case "pre": return true; } return false;
            }
            return false;
        }

        public static Element Read(Document doc, string s, Element ctx)
        {
            var bag = new Element(doc, "#bag"); var cur = bag; int i = 0, n = s.Length; bool outerSvg = ctx != null && ctx.svg;
            while (i < n)
            {
                if (s[i] != '<' || i + 1 >= n || !(char.IsLetter(s[i + 1]) || s[i + 1] == '/' || s[i + 1] == '!'))
                {
                    int e = s.IndexOf('<', i + 1); if (e < 0) e = n; string t = Decode(s, i, e); i = e; bool inTable = !cur.svg && (cur.tag == "table" || cur.tag == "tbody" || cur.tag == "thead" || cur.tag == "tr"); if (inTable && string.IsNullOrWhiteSpace(t)) continue; if (cur.last != null && cur.last.isText) cur.last.text += t; else cur.Put(new Element(doc, "#text") { text = t }, null); continue;
                }
                if (s[i + 1] == '!') { int e = s.IndexOf(s.Length > i + 3 && s[i + 2] == '-' ? "-->" : ">", i, StringComparison.Ordinal); if (e < 0) break; i = e + (s[i + 2] == '-' ? 3 : 1); continue; }
                if (s[i + 1] == '/')
                {
                    int e = s.IndexOf('>', i); if (e < 0) break; string t = s.Substring(i + 2, e - i - 2).Trim(); i = e + 1; var q = cur; while (q != bag && !string.Equals(q.tag, t, StringComparison.OrdinalIgnoreCase)) q = q.up; if (q != bag) cur = q.up; continue;
                }
                int j = i + 1; while (j < n && s[j] > ' ' && s[j] != '>' && s[j] != '/') j++; string name = s.Substring(i + 1, j - i - 1), low = name.ToLowerInvariant(); bool svg = low == "svg" || (cur == bag ? outerSvg : cur.svg && cur.tag != "foreignObject"); if (svg) { if (svgNames.TryGetValue(low, out var fix)) name = fix; } else name = low;
                if (!svg) { while (cur != bag && !cur.svg && Closes(cur.tag, name)) cur = cur.up; if (name == "tr" && cur.tag == "table") { var tb = new Element(doc, "tbody"); cur.Put(tb, null); cur = tb; } }
                var el = new Element(doc, string.Intern(name), svg); bool shut = false;
                while (j < n)
                {
                    while (j < n && s[j] <= ' ') j++; if (j >= n) break; if (s[j] == '>') { j++; break; } if (s[j] == '/') { j++; if (j < n && s[j] == '>') { shut = true; j++; break; } continue; }
                    int a = j; while (j < n && s[j] > ' ' && s[j] != '=' && s[j] != '>' && !(s[j] == '/' && j + 1 < n && s[j + 1] == '>')) j++; string key = s.Substring(a, j - a), val = ""; while (j < n && s[j] <= ' ') j++;
                    if (j < n && s[j] == '=') { j++; while (j < n && s[j] <= ' ') j++; if (j < n && (s[j] == '"' || s[j] == '\'')) { char c = s[j]; int e = s.IndexOf(c, j + 1); if (e < 0) e = n; val = Decode(s, j + 1, e); j = Math.Min(n, e + 1); } else { a = j; while (j < n && s[j] > ' ' && s[j] != '>') j++; val = Decode(s, a, j); } }
                    if (svg) { if (svgAttrs.TryGetValue(key.ToLowerInvariant(), out var ka)) key = ka; } else key = key.ToLowerInvariant(); if (key.Length > 0 && el.Attr(key) == null) el.setAttribute(string.Intern(key), val);
                }
                i = j; if (name == "script" || name == "style") { int e = s.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase); if (e < 0) e = n; if (name == "style" && e > i) el.Put(new Element(doc, "#text") { text = s.Substring(i, e - i) }, null); i = s.IndexOf('>', Math.Min(e, n - 1)) + 1; if (i <= 0) i = n; if (name == "style") cur.Put(el, null); continue; } cur.Put(el, null); if (el.input != null) el.input.Read(el); if (!shut && !(IsVoid(name) && !svg)) cur = el; else if (shut && !svg && !IsVoid(name)) cur = el;
            }
            return bag;
        }
    }
}
