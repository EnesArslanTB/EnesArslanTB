// A page: its elements, its styles, and the work of keeping looks and places up to date.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    public sealed partial class Document : EventTarget
    {
        public readonly Element documentElement; public Element body { get; private set; } public Element head { get; private set; }
        internal readonly Sheet sheet = new Sheet(); internal readonly Cascade cascade; internal readonly FontBook fonts = new FontBook(); internal readonly Flow flow; internal readonly Painter painter; readonly Dictionary<string, Element> names = new Dictionary<string, Element>();
        internal double width = 1280, height = 720, rootSize = 16, now; internal bool styleDirty = true, reducedMotion, touchOnly, touch; bool indexed;
        /// <summary>The window around the page: listeners put on it get everything that bubbles up.</summary>
        public readonly Window window; public Window defaultView => window;

        public Document()
        {
            cascade = new Cascade(this); flow = new Flow(this); window = new Window(this); painter = new Painter(this); sheet.Add(Basic, 0); documentElement = new Element(this, "html"); documentElement.live = true; head = new Element(this, "head"); body = new Element(this, "body"); documentElement.Put(head, null); documentElement.Put(body, null);
        }

        /// <summary>Reads a whole page (index.html). Scripts and links are left out, style elements are read.</summary>
        public void Load(string html)
        {
            var bag = Html.Read(this, html, null); Element Look(Element r, string t) { for (var e = r.first; e != null; e = e.next) { if (e.tag == t) return e; if (e.isText || e.tag == "body") continue; var x = Look(e, t); if (x != null) return x; } return null; }
            var root = Look(bag, "html"); var b = Look(bag, "body"); if (root != null) for (int i = 0; i < root.ac; i++) documentElement.setAttribute(root.an[i], root.av[i]); for (var s = Look(bag, "style"); s != null; s = null) sheet.Add(s.textContent, 1); while (body.first != null) body.first.remove(); if (b != null) { for (int i = 0; i < b.ac; i++) body.setAttribute(b.an[i], b.av[i]); while (b.first != null) body.Put(b.first, null); } else while (bag.first != null) body.Put(bag.first, null); All();
        }
        /// <summary>Adds a style sheet.</summary>
        public void AddCss(string css) { sheet.Add(css, 1); indexed = false; All(); }
        /// <summary>Adds fonts: a pack made for this engine, or one plain TrueType file under a family name.</summary>
        public void LoadFonts(byte[] pack) { fonts.Load(pack); All(); }
        public void AddFont(byte[] ttf, string family, double weight) { fonts.Add(ttf, family, (int)weight); All(); }
        void All() { cascade.version++; Mark(documentElement, 2); }

        /// <summary>Hands over a picture the style sheets speak of (icon sheet, canvas and paper pattern). It is found under this address or under its last part.</summary>
        public void SetImage(string url, UiTexture t) => painter.SetImage(url, t);
        /// <summary>The picture of this moment. Nothing new: the same object with the same version, and no work done.</summary>
        public UiFrame Render() { Settle(); return painter.Render(); }
        /// <summary>True: the backgrounds of html and body are painted too. In the game they would hide the world.</summary>
        public bool PaintPage;

        // ---- making and finding
        public Element createElement(string t) => new Element(this, string.Intern(t.ToLowerInvariant())); public Element createElementNS(string ns, string t) => new Element(this, string.Intern(t), ns != null && ns.EndsWith("svg", StringComparison.Ordinal)); public Element createTextNode(string t) => new Element(this, "#text") { text = t ?? "" }; public Element createDocumentFragment() => new Element(this, "#bag");
        public Element getElementById(string id) { if (id != null && names.TryGetValue(id, out var e)) { if (e.live && e.idv == id) return e; names.Remove(id); } else if (id == null) return null; e = documentElement.Search(id); if (e != null) names[id] = e; return e; }
        public Element querySelector(string s) { var q = Selector.Get(s); if (q.OnlyId != null) return getElementById(q.OnlyId); return q.Matches(documentElement) ? documentElement : documentElement.querySelector(s); }
        public Arr<Element> querySelectorAll(string s) => documentElement.querySelectorAll(s);
        public Element activeElement => focus_ ?? body; internal Element focus_; public string readyState => "complete"; public string title = "";
        public bool hidden { get; private set; } public string visibilityState => hidden ? "hidden" : "visible"; public Element pointerLockElement { get; private set; }

        // ---- the tree changed
        internal void Named(Element e) { if (e.idv.Length > 0) names[e.idv] = e; }
        internal void Arriving(Element e) { }
        /// <summary>An element goes. What it was to pointer and keyboard passes to its parent; a press that began in it gives no click any more.</summary>
        internal void Leaving(Element e, Element p)
        {
            if (focus_ != null && e.contains(focus_)) { focus_.focused = false; focus_ = null; } if (over != null && e.contains(over)) over = p; if (edge != null && e.contains(edge)) { edge = p; edgeLost = true; } if (pressing != null && e.contains(pressing)) pressing = p; if (track != null && e.contains(track)) track = p; if (start != null && e.contains(start)) start = p;
            if (captured != null && e.contains(captured)) captured = null; if (pressed != null && e.contains(pressed)) pressed = null; if (slider != null && e.contains(slider)) slider = null; if (barOf != null && e.contains(barOf)) barOf = null; overStale = true;
        }
        internal void ChildrenChanged(Element p, Element added)
        {
            if (!p.live) return; Mark(p, 4); overStale = true; if (p.svg) { Redraw(p); return; } if (p.box != null) p.box.Again(); else if (p == documentElement) flow.dirty = flow.outsStale = true; foreach (var u in sheet.shape) for (var c = p.first; c != null; c = c.next) { if (c.isText || c.css == null || !u.c.Fits(c)) continue; if ((u.w & 1) != 0) Mark(c, 1); if ((u.w & 2) != 0) Seek(c, u.s); if ((u.w & 4) != 0) for (var n = c.next; n != null; n = n.next) if (!n.isText) { if (u.s.Fits(n)) Mark(n, 1); Seek(n, u.s); } if ((u.w & 8) != 0) Seek(documentElement, u.s); }
        }
        internal void TextChanged(Element t) { var p = t.up; if (p == null) return; if (p.svg) { Redraw(p); return; } if (t.box == null || t.box.up == null || string.IsNullOrWhiteSpace(t.text)) p.box?.Again(); else t.box.Dirty(); }

        // ---- something that styles depend on changed
        internal void ClassChanged(Element e, string[] a, string[] b) { if (!e.live) return; foreach (var x in a) if (Array.IndexOf(b, x) < 0) Touch(e, x, a, b); foreach (var x in b) if (Array.IndexOf(a, x) < 0) Touch(e, x, a, b); }
        void Touch(Element e, string key, string[] a, string[] b)
        {
            if (e.css == null || !sheet.uses.TryGetValue(key, out var l)) return; foreach (var u in l)
            {
                if (!u.c.Near(e, a, b)) continue; if ((u.w & 1) != 0) Mark(e, 1); if ((u.w & 2) != 0) Seek(e, u.s); if ((u.w & 4) != 0) for (var n = e.next; n != null; n = n.next) if (!n.isText) { if (u.s.Fits(n)) Mark(n, 1); Seek(n, u.s); } if ((u.w & 8) != 0) { if (u.s.Fits(documentElement)) Mark(documentElement, 1); Seek(documentElement, u.s); }
            }
        }
        /// <summary>Marks everything below that a rule could be about.</summary>
        void Seek(Element r, Compound s) { if (s.id != null) { var x = getElementById(s.id); if (x != null && x != r && r.contains(x) && s.Fits(x)) Mark(x, 1); return; } for (var e = r.first; e != null; e = e.next) { if (e.isText || e.css == null) continue; if (s.Fits(e)) Mark(e, 1); if (e.first != null) Seek(e, s); } }
        static readonly Dictionary<string, string> attrKeys = new Dictionary<string, string>();
        internal void AttrChanged(Element e, string n, string old, string v) { if (!e.live) return; if (!attrKeys.TryGetValue(n, out var k)) attrKeys[n] = k = "[" + n; Touch(e, k, e.cls, e.cls); if (n == "id") { if (old != null) Touch(e, "#" + old, e.cls, e.cls); if (v != null) Mark(e, 2); } }
        internal void StateChanged(Element e, string key) => Touch(e, key, e.cls, e.cls);
        internal void StyleChanged(Element e) { if (e.live) Mark(e, 1); }
        internal void SvgChanged(Element e, string n) { if (!e.live) return; if (n != "class" && n != "id" && n != "style") Redraw(e); if (n == "fill" || n == "stroke" || n == "opacity" || n.StartsWith("stroke-", StringComparison.Ordinal) || n.StartsWith("font-", StringComparison.Ordinal) || n.StartsWith("stop-", StringComparison.Ordinal)) Mark(e, 1); if (e.tag == "svg" && e.box != null && (n == "width" || n == "height" || n == "viewBox")) e.box.Dirty(); }
        /// <summary>A part of a drawing changed: the drawing it belongs to is made again.</summary>
        internal void Redraw(Element e) { while (e.up != null && e.up.svg) e = e.up; if (e.box != null) { if (e.svgc != null) e.svgc.stale = true; painter.Stale(e.box); } }
        internal void Repaint(Element e) { if (e.box != null) painter.Stale(e.box); }

        internal void Mark(Element e, byte bits) { if (!e.live) return; styleDirty = true; if ((e.stale & bits) == bits) return; e.stale |= bits; for (var p = e.up; p != null && (p.stale & 4) == 0; p = p.up) p.stale |= 4; }

        // ---- styles
        /// <summary>Brings styles and places up to date. Everything that asks for a size calls it.</summary>
        internal void Settle() { if (!indexed) { indexed = true; sheet.Index(this, true); } if (styleDirty) { styleDirty = false; Walk(documentElement, null, false, false); } if (flow.root == null || flow.root != documentElement.box) { flow.root = flow.BoxOf(documentElement, false); flow.dirty = flow.outsStale = true; } if (flow.dirty || flow.outsStale) { flow.Run(); painter.stale = true; overStale = true; foreach (var e in rolled.ToArray()) if (e.box == null || !e.live) { e.top = e.left = 0; rolled.Remove(e); } else ScrollTo(e, e.left, e.top); } }
        void Walk(Element e, Style up, bool force, bool deep)
        {
            bool self = force || deep || (e.stale & 3) != 0 || e.css == null; deep |= (e.stale & 2) != 0; bool below = deep || (e.stale & 4) != 0, ink = false; e.stale = 0; if (self)
            {
                var old = e.css; var was = e.look; var s = cascade.For(e, up, 0); if (old != null && s != old) { if (s.ink != old.ink && s.ink.Same(old.ink)) s.ink = old.ink; if (s.ink == old.ink && s.trans == old.trans && s.anim == old.anim && s.Differs(old) == 0) s = old; } e.css = s; if (e == documentElement) rootSize = s.ink.size; if (old != null && old.transform != s.transform && e.box != null) Reaching(e.box);
                var look = s.trans.Length > 0 || s.anim.Length > 0 || e.motion != null ? Begin(e, old, s, up) : s; bool ghosts = false; if (sheet.ghosts.Count > 0 && !e.svg) { var b = cascade.For(e, look, 1); var a = cascade.For(e, look, 2); ghosts = !Alike(e.cssBefore, b) || !Alike(e.cssAfter, a); e.cssBefore = b; e.cssAfter = a; } Dress(e, look); if (ghosts && e.box != null) e.box.Again(); ink = was == null || was.ink != e.look.ink; if (was != null && was.display == Dis.None) below = true; // comes out of hiding: everything in it is new
            }
            if (e.look.display == Dis.None) { if (e.first != null) for (var c = e.first; c != null; c = c.next) if (c.css != null || c.box != null) Forget(c); return; }
            if (ink || below) for (var c = e.first; c != null; c = c.next) if (!c.isText && (ink || deep || c.stale != 0 || c.css == null)) Walk(c, e.look, ink, deep);
        }
        /// <summary>A transform changed its aim: what scrolls around it may have to scroll further, or no longer.</summary>
        static void Reaching(Box b) { for (var h = b.host; h != null; h = h.host) if (!h.anon && h.s.Scrolls) { b.host.Dirty(); return; } else if (h.s.Clips) return; }
        static bool Alike(Style a, Style b) => a == b || a != null && b != null && a.Differs(b) == 0;
        /// <summary>What lies in something hidden has no style and no box. Shown again it starts afresh.</summary>
        void Forget(Element e) { if (e.svg) e.svgc = null; e.css = e.look = e.cssBefore = e.cssAfter = null; e.box = null; e.motion = null; e.stale = 0; for (var c = e.first; c != null; c = c.next) if (c.css != null || c.box != null || c.isText) Forget(c); }
        /// <summary>Gives an element a new look and tells the boxes and the painter what that means.</summary>
        void Dress(Element e, Style s)
        {
            var was = e.look; e.look = s; if (was == s) return; int d = was == null ? 7 : s.Differs(was); if (d == 0) { if (e.box != null) e.box.s = s; return; } if (e.svg && e.up != null && e.up.svg) { Redraw(e); return; }
            if ((d & 1) != 0) { if (e.up?.box != null) e.up.box.Again(); else if (e == documentElement) flow.outsStale = flow.dirty = true; flow.outsStale = true; } var b = e.box; if (b == null) return; if (s.display == Dis.None) return; flow.Dress(b, s); if (e.svg && e.svgc != null && (d & ~8) != 0) e.svgc.stale = true; if ((d & 2) != 0) { b.Dirty(); foreach (var q in b.kids) if (q.Textual) { b.lines = null; break; } if (was != null && !was.ink.SameSet(s.ink)) Reset(b); } if ((d & 22) != 0 || b.inline) painter.Stale(b); else painter.Moved(b);
        }
        static void Reset(Box b) { b.lines = null; foreach (var q in b.kids) if (q.anon || q.Textual) { q.Spoil(); Reset(q); } }

        // ---- the window
        public void Resize(double w, double h) { if (w == width && h == height) return; width = w; height = h; indexed = true; sheet.Index(this, true); All(); if (flow.root != null) flow.root.Dirty(); window.Fire("resize"); }
        /// <summary>For the media questions of the style sheet and matchMedia.</summary>
        public void SetDevice(bool touchOnly, bool touch, bool reducedMotion) { this.touchOnly = touchOnly; this.touch = touch || touchOnly; this.reducedMotion = reducedMotion; indexed = false; All(); }

        /// <summary>What a browser knows by itself about its elements.</summary>
        const string Basic = @"html,body,div,p,section,article,aside,header,footer,main,nav,h1,h2,h3,h4,h5,h6,ul,ol,dl,dt,dd,li,fieldset,legend,figure,figcaption,form,hr,pre,address,blockquote,details,summary{display:block}
head,script,style,template,title,meta,link,datalist,noscript,defs,linearGradient,radialGradient{display:none}[hidden]{display:none}body{margin:8px}
h1{font-size:2em;margin:.67em 0;font-weight:bold}h2{font-size:1.5em;margin:.83em 0;font-weight:bold}h3{font-size:1.17em;margin:1em 0;font-weight:bold}h4{margin:1.33em 0;font-weight:bold}h5{font-size:.83em;margin:1.67em 0;font-weight:bold}p,dl{margin:1em 0}ul,ol{margin:1em 0;padding-left:40px}dd{margin-left:40px}figure{margin:1em 40px}
b,strong{font-weight:bolder}i,em,cite,var,dfn,address{font-style:italic}small{font-size:smaller}u,ins{text-decoration:underline}s,del{text-decoration:line-through}kbd,code,samp,pre{font-family:monospace;font-size:13px}pre{white-space:pre;margin:1em 0}a{cursor:pointer}
button,input,select,textarea{margin:0;font:13.333px sans-serif;color:#000;letter-spacing:normal;line-height:normal;text-shadow:none;display:inline-block;text-align:start;cursor:default;box-sizing:border-box}button{padding:1px 6px;border:2px outset #000;text-align:center;background:#efefef}input[type=range]{margin:2px;color:#9d968e}input[type=checkbox]{margin:3px 3px 3px 4px}input[type=radio]{margin:3px 3px 0 5px}label{cursor:default}
table{display:table;border-spacing:2px;box-sizing:border-box;text-indent:0}thead,tbody,tfoot{display:table-row-group;vertical-align:middle}tr{display:table-row;vertical-align:inherit}td,th{display:table-cell;vertical-align:inherit;padding:1px}th{font-weight:bold;text-align:center}
fieldset{margin:0 2px;border:2px groove #c0c0c0;padding:.35em .75em .625em;min-width:min-content}legend{padding:0 2px}canvas,svg{display:inline}svg:not(:root){overflow:hidden}output{display:inline}hr{border:1px inset;margin:.5em auto}";
    }
}
