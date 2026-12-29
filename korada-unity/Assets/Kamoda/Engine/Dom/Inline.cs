// element.style, and the state of input fields.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Korada.Dom
{
    /// <summary>What can be written into a style property: a text or a number. A number stays a number, so that writing the same one again costs nothing.</summary>
    public readonly struct CssText
    {
        internal readonly string s; internal readonly double d; internal readonly bool num; CssText(string t) { s = t; d = 0; num = false; } CssText(double v) { s = null; d = v; num = true; }
        public static implicit operator CssText(string t) => new CssText(t); public static implicit operator CssText(double v) => new CssText(v); public static implicit operator string(CssText c) => c.num ? JS.Str(c.d) : c.s ?? ""; public override string ToString() => (string)this;
    }

    /// <summary>The inline style of one element. Names in both spellings: strokeDashoffset and stroke-dashoffset.</summary>
    public sealed class CssStyle
    {
        sealed class Line { public string name, text; public double d; public bool num, imp; public Decl v; }
        readonly Element e; readonly List<Line> l = new List<Line>(); bool stale; static readonly Dictionary<string, string> names = new Dictionary<string, string>();
        internal CssStyle(Element x) { e = x; }
        static string Name(string n) { if (names.TryGetValue(n, out var r)) return r; if (n.StartsWith("--", StringComparison.Ordinal)) r = n; else { var b = new StringBuilder(); foreach (char c in n) if (c >= 'A' && c <= 'Z') b.Append('-').Append((char)(c + 32)); else b.Append(c); r = b.ToString(); if (r.StartsWith("webkit-", StringComparison.Ordinal)) r = "-" + r; if (r == "css-float") r = "float"; } return names[n] = string.Intern(r); }
        Line Find(string n) { foreach (var x in l) if ((object)x.name == (object)n || x.name == n) return x; return null; }

        void Put(string n, string t, double d, bool num, bool imp)
        {
            var x = Find(n); if (!num) { t = t?.Trim(); if (string.IsNullOrEmpty(t)) { if (x != null) { l.Remove(x); Changed(); } return; } } if (x != null && x.num == num && x.imp == imp && (num ? x.d == d : x.text == t)) return;
            string raw = num ? JS.Str(d) : t; var v = new Decl(n, raw, imp, false); if (!v.custom && !v.vars && v.items == null) return; if (x == null) l.Add(x = new Line { name = n }); x.text = raw; x.d = d; x.num = num; x.imp = imp; x.v = v; Changed();
        }
        void Changed() { stale = true; if (l.Count == 0) e.inl = null; else { if (e.inl == null || e.inl.Length != l.Count) e.inl = new Decl[l.Count]; else e.inl = (Decl[])e.inl.Clone(); for (int i = 0; i < l.Count; i++) e.inl[i] = l[i].v; } e.doc.StyleChanged(e); }

        public CssText this[string name] { get { var x = Find(Name(name)); return x == null ? "" : x.num ? x.d : (CssText)x.text; } set => Put(Name(name), value.s, value.d, value.num, false); }
        public void setProperty(string name, CssText v, string priority = "") => Put(Name(name), v.s, v.d, v.num, priority == "important");
        public string removeProperty(string name) { string n = Name(name), o = getPropertyValue(n); Put(n, null, 0, false, false); return o; }
        public string getPropertyValue(string name) => this[name];
        public string cssText { get { var b = new StringBuilder(); foreach (var x in l) { if (b.Length > 0) b.Append(' '); b.Append(x.name).Append(": ").Append(x.text).Append(x.imp ? " !important;" : ";"); } return b.ToString(); } set => Text(value ?? "", true); }
        /// <summary>Reads a style attribute.</summary>
        internal void Text(string s, bool keep) { l.Clear(); foreach (var d in Sheet.Decls(s)) { if (!d.custom && !d.vars && d.items == null) continue; var x = Find(d.name); if (x == null) l.Add(x = new Line { name = d.name }); x.text = d.raw; x.imp = d.imp; x.v = d; x.num = false; } Changed(); stale = keep; }
        /// <summary>Brings the style attribute up to date when somebody asks for it.</summary>
        internal void Write() { if (!stale) return; stale = false; e.Silent("style", l.Count == 0 && e.Attr("style") == null ? null : cssText); }

        // the ones that are written by name
        public CssText transform { get => this["transform"]; set => this["transform"] = value; } public CssText opacity { get => this["opacity"]; set => this["opacity"] = value; } public CssText left { get => this["left"]; set => this["left"] = value; } public CssText top { get => this["top"]; set => this["top"] = value; } public CssText right { get => this["right"]; set => this["right"] = value; } public CssText bottom { get => this["bottom"]; set => this["bottom"] = value; }
        public CssText width { get => this["width"]; set => this["width"] = value; } public CssText height { get => this["height"]; set => this["height"] = value; } public CssText maxWidth { get => this["max-width"]; set => this["max-width"] = value; } public CssText maxHeight { get => this["max-height"]; set => this["max-height"] = value; } public CssText minWidth { get => this["min-width"]; set => this["min-width"] = value; } public CssText minHeight { get => this["min-height"]; set => this["min-height"] = value; }
        public CssText display { get => this["display"]; set => this["display"] = value; } public CssText visibility { get => this["visibility"]; set => this["visibility"] = value; } public CssText position { get => this["position"]; set => this["position"] = value; } public CssText margin { get => this["margin"]; set => this["margin"] = value; } public CssText padding { get => this["padding"]; set => this["padding"] = value; } public CssText zIndex { get => this["z-index"]; set => this["z-index"] = value; } public CssText overflow { get => this["overflow"]; set => this["overflow"] = value; }
        public CssText color { get => this["color"]; set => this["color"] = value; } public CssText background { get => this["background"]; set => this["background"] = value; } public CssText backgroundColor { get => this["background-color"]; set => this["background-color"] = value; } public CssText backgroundImage { get => this["background-image"]; set => this["background-image"] = value; } public CssText backgroundPosition { get => this["background-position"]; set => this["background-position"] = value; } public CssText backgroundSize { get => this["background-size"]; set => this["background-size"] = value; }
        public CssText border { get => this["border"]; set => this["border"] = value; } public CssText borderColor { get => this["border-color"]; set => this["border-color"] = value; } public CssText borderRadius { get => this["border-radius"]; set => this["border-radius"] = value; } public CssText boxShadow { get => this["box-shadow"]; set => this["box-shadow"] = value; } public CssText filter { get => this["filter"]; set => this["filter"] = value; } public CssText cursor { get => this["cursor"]; set => this["cursor"] = value; } public CssText pointerEvents { get => this["pointer-events"]; set => this["pointer-events"] = value; }
        public CssText font { get => this["font"]; set => this["font"] = value; } public CssText fontSize { get => this["font-size"]; set => this["font-size"] = value; } public CssText fontWeight { get => this["font-weight"]; set => this["font-weight"] = value; } public CssText textAlign { get => this["text-align"]; set => this["text-align"] = value; } public CssText textShadow { get => this["text-shadow"]; set => this["text-shadow"] = value; } public CssText transition { get => this["transition"]; set => this["transition"] = value; } public CssText animation { get => this["animation"]; set => this["animation"] = value; } public CssText transformOrigin { get => this["transform-origin"]; set => this["transform-origin"] = value; }
        public CssText fill { get => this["fill"]; set => this["fill"] = value; } public CssText stroke { get => this["stroke"]; set => this["stroke"] = value; } public CssText strokeWidth { get => this["stroke-width"]; set => this["stroke-width"] = value; } public CssText strokeDasharray { get => this["stroke-dasharray"]; set => this["stroke-dasharray"] = value; } public CssText strokeDashoffset { get => this["stroke-dashoffset"]; set => this["stroke-dashoffset"] = value; } public CssText strokeOpacity { get => this["stroke-opacity"]; set => this["stroke-opacity"] = value; } public CssText fillOpacity { get => this["fill-opacity"]; set => this["fill-opacity"] = value; }
        public CssText gridColumn { get => this["grid-column"]; set => this["grid-column"] = value; } public CssText gridRow { get => this["grid-row"]; set => this["grid-row"] = value; } public CssText gridTemplateColumns { get => this["grid-template-columns"]; set => this["grid-template-columns"] = value; } public CssText order { get => this["order"]; set => this["order"] = value; } public CssText gap { get => this["gap"]; set => this["gap"] = value; }
    }

    /// <summary>Value and tick of an input, and how a slider counts.</summary>
    internal sealed class InputState
    {
        public string value = "", kind = "text"; public bool on, touched; public double lo, hi = 100, step = 1, num; public bool free; int digits;
        static int Digits(string s) { int p = s == null ? -1 : s.IndexOf('.'); return p < 0 ? 0 : s.Trim().Length - p - 1; }
        public void Read(Element e)
        {
            kind = (e.Attr("type") ?? "text").ToLowerInvariant(); if (!touched) on = e.Attr("checked") != null; string v = e.Attr("value"); if (kind == "range") { string a = e.Attr("min"), b = e.Attr("max"), c = e.Attr("step"); lo = a != null ? JS.ParseFloat(a) : 0; if (double.IsNaN(lo)) lo = 0; hi = b != null ? JS.ParseFloat(b) : 100; if (double.IsNaN(hi)) hi = 100; free = c == "any"; step = c != null && !free ? JS.ParseFloat(c) : 1; if (!(step > 0)) step = 1; digits = Math.Min(10, Math.Max(Digits(a), Digits(c))); if (hi < lo) hi = lo; Set(e, touched ? value : v ?? ""); } else if (!touched) value = v ?? (kind == "checkbox" ? "on" : "");
        }
        public void Set(Element e, string s)
        {
            if (kind == "range") { double d = JS.Num(string.IsNullOrEmpty(s) ? "x" : s); if (double.IsNaN(d)) d = lo + (hi - lo) / 2; num = Snap(d); s = JS.Str(num); } if (s == value) return; value = s; if (e.live) e.Paint();
        }
        public double Snap(double d) { d = Math.Max(lo, Math.Min(hi, d)); if (free) return d; double n = Math.Floor((d - lo) / step + 0.5); while (lo + n * step > hi + 1e-9) n--; return Math.Round(lo + n * step, digits); }
        public double Part => hi > lo ? (num - lo) / (hi - lo) : 0;
    }
}
