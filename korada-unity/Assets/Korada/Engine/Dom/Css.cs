// Style sheets: the reader, the selectors and the question which rules an element gets.
using System;
using System.Collections.Generic;
using System.Text;

namespace Korada.Dom
{
    internal enum Ps : byte { Hover, Active, Focus, FocusVisible, FocusWithin, Disabled, Enabled, Checked, Root, Empty, First, Last, Only, FirstType, LastType, Nth, NthLast, Not, Is, Has, Never }
    internal sealed class Pseudo { public Ps k; public int a, b; public Selector s; }
    internal sealed class AttrTest { public string name, value; public char op; } // op: '\0' there, '=', '~', '^', '$', '*', '|'
    internal sealed class Compound
    {
        public string tag, id; public string[] cls = Element.None; public AttrTest[] at; public Pseudo[] ps;
        public bool Test(Element e)
        {
            if (id != null && e.idv != id) return false; foreach (var c in cls) if (!e.Has(c)) return false; if (tag != null && e.tag != tag && !(e.svg && string.Equals(e.tag, tag, StringComparison.OrdinalIgnoreCase))) return false;
            if (at != null) foreach (var t in at) { string v = e.Attr(t.name); if (v == null) return false; switch (t.op) { case '\0': break; case '=': if (v != t.value) return false; break; case '~': { bool ok = false; int i = 0, L = t.value.Length; while (L > 0 && (i = v.IndexOf(t.value, i, StringComparison.Ordinal)) >= 0) { if ((i == 0 || v[i - 1] <= ' ') && (i + L == v.Length || v[i + L] <= ' ')) { ok = true; break; } i++; } if (!ok) return false; } break; case '^': if (t.value.Length == 0 || !v.StartsWith(t.value, StringComparison.Ordinal)) return false; break; case '$': if (t.value.Length == 0 || !v.EndsWith(t.value, StringComparison.Ordinal)) return false; break; case '*': if (t.value.Length == 0 || v.IndexOf(t.value, StringComparison.Ordinal) < 0) return false; break; case '|': if (v != t.value && !v.StartsWith(t.value + "-", StringComparison.Ordinal)) return false; break; } }
            if (ps != null) foreach (var p in ps) if (!Is(p, e)) return false; return true;
        }
        /// <summary>Could this be the element when the given classes (old and new ones) are left open, and attributes and states too?</summary>
        public bool Near(Element e, string[] a, string[] b) { if (id != null && e.idv != id || tag != null && e.tag != tag) return false; foreach (var c in cls) if (Array.IndexOf(a, c) < 0 && Array.IndexOf(b, c) < 0) return false; return true; }
        /// <summary>Id, name and classes fit; attributes and states are left open.</summary>
        public bool Fits(Element e) { if (id != null && e.idv != id || tag != null && e.tag != tag) return false; foreach (var c in cls) if (!e.Has(c)) return false; return true; }
        static bool Is(Pseudo p, Element e)
        {
            switch (p.k)
            {
                case Ps.Hover: return e.hover; case Ps.Active: return e.active; case Ps.Focus: return e.focused; case Ps.FocusVisible: return e.focused && e.ring; case Ps.FocusWithin: return e.doc.activeElement != null && e.contains(e.doc.activeElement); case Ps.Disabled: return e.disabled; case Ps.Enabled: return !e.disabled; case Ps.Checked: return e.input != null && e.input.on; case Ps.Root: return e == e.doc.documentElement; case Ps.Empty: return e.first == null;
                case Ps.First: return e.previousElementSibling == null; case Ps.Last: return e.nextElementSibling == null; case Ps.Only: return e.previousElementSibling == null && e.nextElementSibling == null; case Ps.FirstType: for (var q = e.prev; q != null; q = q.prev) if (q.tag == e.tag) return false; return true; case Ps.LastType: for (var q = e.next; q != null; q = q.next) if (q.tag == e.tag) return false; return true;
                case Ps.Nth: { int n = 1; for (var q = e.prev; q != null; q = q.prev) if (!q.isText) n++; return Nth(p, n); } case Ps.NthLast: { int n = 1; for (var q = e.next; q != null; q = q.next) if (!q.isText) n++; return Nth(p, n); }
                case Ps.Not: return !p.s.Matches(e); case Ps.Is: return p.s.Matches(e); case Ps.Has: return p.s.Inside(e);
            }
            return false;
        }
        static bool Nth(Pseudo p, int n) { int d = n - p.b; return p.a == 0 ? d == 0 : d % p.a == 0 && d / p.a >= 0; }
        public int Weight { get { int w = 0; if (id != null) w += 1 << 20; w += (cls.Length + (at?.Length ?? 0)) << 10; if (tag != null) w++; if (ps != null) foreach (var p in ps) w += p.k == Ps.Not || p.k == Ps.Is || p.k == Ps.Has ? (p.a == 1 ? 0 : p.s.Heaviest) : 1 << 10; return w; } }
    }

    /// <summary>Compounds from right to left with what stands between them.</summary>
    internal sealed class Complex
    {
        public Compound[] c; public char[] link; public int weight; // link[i]: between c[i + 1] and c[i]
        public bool Matches(Element e) => c[0].Test(e) && Up(e, 0);
        bool Up(Element e, int i)
        {
            if (i == link.Length) return true; var q = c[i + 1]; switch (link[i])
            {
                case '>': { var p = e.up; return p != null && !p.isBag && q.Test(p) && Up(p, i + 1); }
                case '+': { var p = e.previousElementSibling; return p != null && q.Test(p) && Up(p, i + 1); }
                case '~': for (var p = e.previousElementSibling; p != null; p = p.previousElementSibling) if (q.Test(p) && Up(p, i + 1)) return true; return false;
                default: for (var p = e.up; p != null && !p.isBag; p = p.up) if (q.Test(p) && Up(p, i + 1)) return true; return false;
            }
        }
    }

    /// <summary>A list of selectors.</summary>
    internal sealed class Selector
    {
        public readonly Complex[] list; public readonly string OnlyId; static readonly Dictionary<string, Selector> seen = new Dictionary<string, Selector>();
        public Selector(Complex[] l) { list = l; if (l.Length == 1 && l[0].c.Length == 1) { var c = l[0].c[0]; if (c.id != null && c.tag == null && c.cls.Length == 0 && c.at == null && c.ps == null) OnlyId = c.id; } }
        public static Selector Get(string s) { if (seen.TryGetValue(s, out var r)) return r; int i = 0; var l = Read(s, ref i, false); if (l == null || i < s.Length) throw new ArgumentException("selector: " + s); return seen[s] = new Selector(l); }
        public bool Matches(Element e) { foreach (var c in list) if (c.Matches(e)) return true; return false; }
        public bool Inside(Element r) { foreach (var c in list) { string id = c.c[0].id; if (id != null && r.live) { var e = r.doc.getElementById(id); if (e != null && e != r && r.contains(e) && c.Matches(e)) return true; } else if (Look(r, c)) return true; } return false; }
        static bool Look(Element r, Complex c) { for (var e = r.first; e != null; e = e.next) if (!e.isText && (c.Matches(e) || Look(e, c))) return true; return false; }
        public int Heaviest { get { int w = 0; foreach (var c in list) w = Math.Max(w, c.weight); return w; } }

        static bool Name(char c) => c > 127 || char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '\\';
        static string Ident(string s, ref int i) { int a = i; bool esc = false; while (i < s.Length && Name(s[i])) { if (s[i] == '\\') { esc = true; i++; } i++; } string r = s.Substring(a, Math.Min(i, s.Length) - a); return string.Intern(esc ? r.Replace("\\", "") : r); }
        /// <summary>Reads up to a closing bracket or the end. Gives null for something the reader does not know: the whole rule is dropped then, as the browser does.</summary>
        public static Complex[] Read(string s, ref int i, bool inner)
        {
            var all = new List<Complex>(); while (true)
            {
                var cs = new List<Compound>(); var ln = new List<char>(); Calc.Skip(s, ref i); if (i < s.Length && (s[i] == '>' || s[i] == '+' || s[i] == '~')) i++; // relative selectors of :has() are treated as descendants
                while (true)
                {
                    Calc.Skip(s, ref i); var c = One(s, ref i); if (c == null) return null; cs.Add(c); int j = i; Calc.Skip(s, ref j); if (j >= s.Length || s[j] == ',' || (inner && s[j] == ')')) { i = j; break; }
                    if (s[j] == '>' || s[j] == '+' || s[j] == '~') { ln.Add(s[j]); i = j + 1; } else if (j > i) { ln.Add(' '); i = j; } else return null;
                }
                cs.Reverse(); ln.Reverse(); var x = new Complex { c = cs.ToArray(), link = ln.ToArray() }; foreach (var q in x.c) x.weight += q.Weight; all.Add(x); if (i < s.Length && s[i] == ',') { i++; continue; } return all.ToArray();
            }
        }
        static Compound One(string s, ref int i)
        {
            var c = new Compound(); var cl = new List<string>(); var at = new List<AttrTest>(); var ps = new List<Pseudo>(); int st = i; if (i < s.Length && s[i] == '*') i++; else if (i < s.Length && Name(s[i])) c.tag = Ident(s, ref i);
            while (i < s.Length)
            {
                char h = s[i]; if (h == '#') { i++; c.id = Ident(s, ref i); }
                else if (h == '.') { i++; cl.Add(Ident(s, ref i)); }
                else if (h == '[')
                {
                    i++; Calc.Skip(s, ref i); var t = new AttrTest { name = Ident(s, ref i) }; Calc.Skip(s, ref i); if (i < s.Length && s[i] != ']') { if (s[i] != '=') t.op = s[i++]; else t.op = '='; if (i >= s.Length || s[i] != '=') return null; i++; Calc.Skip(s, ref i); if (i < s.Length && (s[i] == '"' || s[i] == '\'')) { int e = s.IndexOf(s[i], i + 1); if (e < 0) return null; t.value = s.Substring(i + 1, e - i - 1); i = e + 1; } else t.value = Ident(s, ref i); Calc.Skip(s, ref i); }
                    if (i >= s.Length || s[i] != ']') return null; i++; at.Add(t);
                }
                else if (h == ':')
                {
                    i++; if (i < s.Length && s[i] == ':') { i++; string pe = Ident(s, ref i); if (pe != "before" && pe != "after") return null; ps.Add(new Pseudo { k = Ps.Never }); pseudo = pe; continue; } string n = Ident(s, ref i).ToLowerInvariant(); if (n == "before" || n == "after") { ps.Add(new Pseudo { k = Ps.Never }); pseudo = n; continue; } var p = new Pseudo();
                    switch (n)
                    {
                        case "hover": p.k = Ps.Hover; break; case "active": p.k = Ps.Active; break; case "focus": p.k = Ps.Focus; break; case "focus-visible": p.k = Ps.FocusVisible; break; case "focus-within": p.k = Ps.FocusWithin; break; case "disabled": p.k = Ps.Disabled; break; case "enabled": p.k = Ps.Enabled; break; case "checked": p.k = Ps.Checked; break; case "root": p.k = Ps.Root; break; case "empty": p.k = Ps.Empty; break;
                        case "first-child": p.k = Ps.First; break; case "last-child": p.k = Ps.Last; break; case "only-child": p.k = Ps.Only; break; case "first-of-type": p.k = Ps.FirstType; break; case "last-of-type": p.k = Ps.LastType; break;
                        case "nth-child": case "nth-last-child": { p.k = n == "nth-child" ? Ps.Nth : Ps.NthLast; if (i >= s.Length || s[i] != '(') return null; int e = s.IndexOf(')', i); if (e < 0) return null; string v = s.Substring(i + 1, e - i - 1).Replace(" ", "").ToLowerInvariant(); i = e + 1; if (v == "odd") { p.a = 2; p.b = 1; } else if (v == "even") p.a = 2; else { int q = v.IndexOf('n'); if (q < 0) { if (!Vals.Number(v, out double d)) return null; p.b = (int)d; } else { string x = v.Substring(0, q), y = v.Substring(q + 1); if (x == "" || x == "+") p.a = 1; else if (x == "-") p.a = -1; else { if (!Vals.Number(x, out double d)) return null; p.a = (int)d; } if (y != "") { if (!Vals.Number(y, out double d)) return null; p.b = (int)d; } } } } break;
                        case "not": case "is": case "where": case "has": case "-webkit-any": { if (i >= s.Length || s[i] != '(') return null; i++; var l = Read(s, ref i, true); if (l == null || i >= s.Length || s[i] != ')') return null; i++; p.k = n == "not" ? Ps.Not : n == "has" ? Ps.Has : Ps.Is; p.a = n == "where" ? 1 : 0; p.s = new Selector(l); } break;
                        default: return null;
                    }
                    ps.Add(p);
                }
                else break;
            }
            if (i == st) return null; if (cl.Count > 0) c.cls = cl.ToArray(); if (at.Count > 0) c.at = at.ToArray(); if (ps.Count > 0) c.ps = ps.ToArray(); return c;
        }
        internal static string pseudo; // set by the reader when a selector ends in ::before or ::after
    }

    /// <summary>One line of a rule: name and text, already taken apart into single properties when it contains no var().</summary>
    internal sealed class Decl
    {
        public string name, raw; public bool imp, vars, custom; public Item[] items;
        Vars lastV, lastV2; Item[] lastI, lastI2; // the text with var() depends only on the custom properties around it
        public Decl(string n, string v, bool important, bool keep = true)
        {
            name = n; raw = v; imp = important; custom = n.Length > 2 && n[0] == '-' && n[1] == '-'; vars = v.IndexOf("var(", StringComparison.Ordinal) >= 0; if (!custom && !vars) items = Props.Expand(n, v, keep);
        }
        public Item[] Get(Vars v) { if (items != null || !vars) return items; if (lastV == v && lastI != null) return lastI; if (lastV2 == v && lastI2 != null) return lastI2; string t = v.Fill(raw); var r = t == null ? null : Props.Expand(name, t); lastV2 = lastV; lastI2 = lastI; lastV = v; lastI = r ?? Item.None; return lastI; }
        public bool Same(Decl o) => name == o.name && raw == o.raw && imp == o.imp;
    }

    /// <summary>The custom properties in force at an element. Elements that set none share those of their parent.</summary>
    internal sealed class Vars
    {
        public readonly Dictionary<string, string> m; public Vars(Dictionary<string, string> d) { m = d; } public static readonly Vars Empty = new Vars(new Dictionary<string, string>());
        public string Get(string n) => m.TryGetValue(n, out var v) ? v : null;
        /// <summary>Puts the values in place of var(). null: a name without value and without substitute, the declaration counts for nothing.</summary>
        public string Fill(string s) => Fill(s, 0);
        string Fill(string s, int depth)
        {
            int p = s.IndexOf("var(", StringComparison.Ordinal); if (p < 0) return s; if (depth > 20) return null; var b = new StringBuilder(); int a = 0;
            while (p >= 0)
            {
                b.Append(s, a, p - a); int i = p + 4, d = 1, comma = -1; for (; i < s.Length && d > 0; i++) { char c = s[i]; if (c == '(') d++; else if (c == ')') d--; else if (c == ',' && d == 1 && comma < 0) comma = i; } int e = d == 0 ? i - 1 : i; string n = s.Substring(p + 4, (comma < 0 ? e : comma) - p - 4).Trim(), v = Get(n); if (v == null) { if (comma < 0) return null; v = Fill(s.Substring(comma + 1, e - comma - 1).Trim(), depth + 1); if (v == null) return null; }
                b.Append(v); a = i; p = s.IndexOf("var(", a, StringComparison.Ordinal);
            }
            b.Append(s, a, s.Length - a); return b.ToString();
        }
        /// <summary>New set: the parent's with some names replaced.</summary>
        public Vars With(List<Decl> l) { bool any = false; foreach (var d in l) if (Get(d.name) != d.raw || d.vars) any = true; if (!any) return this; var n = new Dictionary<string, string>(m); foreach (var d in l) n[d.name] = d.raw; var r = new Vars(n); foreach (var d in l) if (d.vars) { n.Remove(d.name); string v = null; if (d.raw != null) v = r.Fill(d.raw); if (v != null) n[d.name] = v; else if (m.TryGetValue(d.name, out var o)) n[d.name] = o; } return r; }
    }

    internal sealed class Rule { public Complex sel; public Decl[] d; public int order; public byte origin, pseudo; public Media media; public bool strong; } // origin: 0 browser, 1 page; pseudo: 1 ::before, 2 ::after
    internal sealed class Frame { public float at; public Decl[] d; }

    /// <summary>@media conditions: a list of alternatives, each a list of tests.</summary>
    internal sealed class Media
    {
        readonly List<List<string[]>> any = new List<List<string[]>>(); public readonly string text; public bool on;
        public Media(string s)
        {
            text = s; foreach (var alt in Vals.Split(s, ',')) { var l = new List<string[]>(); foreach (var w in Vals.Split(alt, ' ')) { string t = w.Trim(); if (t == "and" || t == "only") continue; if (t.Length > 0 && t[0] == '(') { t = t.Substring(1, t.Length - 2); int c = t.IndexOf(':'); l.Add(c < 0 ? new[] { t.Trim().ToLowerInvariant(), null } : new[] { t.Substring(0, c).Trim().ToLowerInvariant(), t.Substring(c + 1).Trim().ToLowerInvariant() }); } else l.Add(new[] { "@" + t.ToLowerInvariant(), null }); } any.Add(l); }
        }
        public bool Test(Document d) { foreach (var l in any) { bool ok = true, not = false; foreach (var q in l) { if (q[0] == "@not") { not = true; continue; } if (!One(d, q[0], q[1])) ok = false; } if (ok != not) return true; } return false; }
        static double Len(string v) { var c = Vals.Length(v); return c == null ? 0 : c.Get(new Units { em = 16, rem = 16 }, 0); }
        static double Ratio(string v) { int k = v.IndexOf('/'); if (k < 0) { Vals.Number(v, out double r); return r; } Vals.Number(v.Substring(0, k), out double a); Vals.Number(v.Substring(k + 1), out double b); return b == 0 ? double.PositiveInfinity : a / b; }
        static bool One(Document d, string n, string v)
        {
            double w = d.width, h = d.height; switch (n)
            {
                case "@screen": case "@all": return true; case "max-width": return w <= Len(v); case "min-width": return w >= Len(v); case "max-height": return h <= Len(v); case "min-height": return h >= Len(v); case "width": return w == Len(v); case "height": return h == Len(v); case "min-aspect-ratio": return w / h >= Ratio(v); case "max-aspect-ratio": return w / h <= Ratio(v); case "orientation": return v == (h >= w ? "portrait" : "landscape");
                case "prefers-reduced-motion": return v == (d.reducedMotion ? "reduce" : "no-preference"); case "prefers-color-scheme": return v == "dark"; case "pointer": case "any-pointer": return v == null ? true : v == (d.touchOnly ? "coarse" : "fine") || (n == "any-pointer" && v == "coarse" && d.touch); case "hover": case "any-hover": return v == null || v == (d.touchOnly ? "none" : "hover");
            }
            return false;
        }
    }

    /// <summary>All rules in force, sorted by the rightmost part of their selector.</summary>
    internal sealed class Sheet
    {
        public readonly List<Rule> rules = new List<Rule>(); public readonly Dictionary<string, Frame[]> frames = new Dictionary<string, Frame[]>(); public readonly List<Media> medias = new List<Media>();
        readonly Dictionary<string, List<Rule>> byId = new Dictionary<string, List<Rule>>(), byClass = new Dictionary<string, List<Rule>>(), byTag = new Dictionary<string, List<Rule>>(), byAttr = new Dictionary<string, List<Rule>>(); readonly List<Rule> rest = new List<Rule>();
        /// <summary>Where a class, id, attribute or state occurs. w tells what a change can touch: 1 the element itself, 2 what lies in it, 4 what follows it, 8 the whole page.</summary>
        internal struct Use { public Compound c, s; public byte w; } // s: the part of the rule that gets the style
        public readonly Dictionary<string, List<Use>> uses = new Dictionary<string, List<Use>>(); public readonly List<Use> shape = new List<Use>(); public readonly List<Rule> ghosts = new List<Rule>(); // shape: rules that count or look at neighbours

        // ---- reading
        static string NoComments(string s) { int p = s.IndexOf("/*", StringComparison.Ordinal); if (p < 0) return s; var b = new StringBuilder(); int a = 0; while (p >= 0) { b.Append(s, a, p - a); int e = s.IndexOf("*/", p + 2, StringComparison.Ordinal); if (e < 0) { a = s.Length; break; } a = e + 2; b.Append(' '); p = s.IndexOf("/*", a, StringComparison.Ordinal); } b.Append(s, a, s.Length - a); return b.ToString(); }
        public void Add(string css, byte origin) { css = NoComments(css); int i = 0; Block(css, ref i, origin, null); }
        static int Close(string s, int i) { int d = 1; char q = '\0'; for (; i < s.Length; i++) { char c = s[i]; if (q != '\0') { if (c == q) q = '\0'; continue; } if (c == '"' || c == '\'') q = c; else if (c == '{') d++; else if (c == '}' && --d == 0) return i; } return s.Length; }
        void Block(string s, ref int i, byte origin, Media m)
        {
            while (i < s.Length)
            {
                Calc.Skip(s, ref i); if (i >= s.Length) return; if (s[i] == '}') { i++; return; } if (s[i] == ';') { i++; continue; } int o = s.IndexOf('{', i), sc = s.IndexOf(';', i); if (o < 0) { i = s.Length; return; } if (s[i] == '@' && sc >= 0 && sc < o) { i = sc + 1; continue; } string head = s.Substring(i, o - i).Trim(); int e = Close(s, o + 1);
                if (head.StartsWith("@media", StringComparison.OrdinalIgnoreCase)) { var x = new Media(head.Substring(6).Trim()); medias.Add(x); int j = o + 1; Block(s.Substring(0, e), ref j, origin, x); }
                else if (head.StartsWith("@keyframes", StringComparison.OrdinalIgnoreCase) || head.StartsWith("@-webkit-keyframes", StringComparison.OrdinalIgnoreCase)) frames[head.Substring(head.IndexOf(' ')).Trim()] = Frames(s, o + 1, e);
                else if (head[0] != '@') { var d = Decls(s.Substring(o + 1, e - o - 1)); foreach (var one in Vals.Split(head, ',')) { Selector.pseudo = null; int k = 0; var l = Selector.Read(one, ref k, false); if (l == null || k < one.Length) continue; var c = l[0]; byte ps = Selector.pseudo == "before" ? (byte)1 : Selector.pseudo == "after" ? (byte)2 : (byte)0; if (ps != 0) { var q = c.c[0]; var np = new List<Pseudo>(); foreach (var z in q.ps) if (z.k != Ps.Never) np.Add(z); q.ps = np.Count > 0 ? np.ToArray() : null; c.weight -= (1 << 10) - 1; } bool strong = false; foreach (var z in d) strong |= z.imp; rules.Add(new Rule { sel = c, d = d, order = rules.Count, origin = origin, media = m, pseudo = ps, strong = strong }); } }
                i = Math.Min(s.Length, e + 1);
            }
        }
        static Frame[] Frames(string s, int i, int end)
        {
            var l = new List<Frame>(); while (i < end) { int o = s.IndexOf('{', i); if (o < 0 || o >= end) break; int e = Close(s, o + 1); var d = Decls(s.Substring(o + 1, e - o - 1)); foreach (var w in s.Substring(i, o - i).Split(',')) { string t = w.Trim(); double v = t == "from" ? 0 : t == "to" ? 100 : JS.ParseFloat(t); if (v >= 0) l.Add(new Frame { at = (float)(v / 100), d = d }); } i = e + 1; } l.Sort((a, b) => a.at.CompareTo(b.at)); return l.ToArray();
        }
        /// <summary>name: value; name: value !important</summary>
        public static Decl[] Decls(string s)
        {
            var l = new List<Decl>(); foreach (var w in Vals.Split(s, ';')) { int c = w.IndexOf(':'); if (c <= 0) continue; string n = w.Substring(0, c).Trim(), v = w.Substring(c + 1).Trim(); bool imp = false; if (v.EndsWith("!important", StringComparison.OrdinalIgnoreCase)) { imp = true; v = v.Substring(0, v.Length - 10).TrimEnd(); } if (!(n.Length > 2 && n[0] == '-' && n[1] == '-')) n = n.ToLowerInvariant(); if (v.Length > 0) l.Add(new Decl(string.Intern(n), v, imp)); } return l.ToArray();
        }

        // ---- finding
        static void Put(Dictionary<string, List<Rule>> d, string k, Rule r) { if (!d.TryGetValue(k, out var l)) d[k] = l = new List<Rule>(); l.Add(r); }
        /// <summary>Sorts the rules whose media conditions hold into the drawers. Gives false when nothing changed since the last time.</summary>
        public bool Index(Document doc, bool force)
        {
            bool ch = force; foreach (var m in medias) { bool on = m.Test(doc); if (on != m.on) { m.on = on; ch = true; } } if (!ch) return false; byId.Clear(); byClass.Clear(); byTag.Clear(); byAttr.Clear(); rest.Clear(); uses.Clear(); shape.Clear(); ghosts.Clear();
            foreach (var r in rules)
            {
                if (r.media != null && !r.media.on) continue; if (r.pseudo != 0) ghosts.Add(r); else File(r, r.sel.c[0]); for (int i = 0; i < r.sel.c.Length; i++) { byte w = 1; for (int k = 0; k < i; k++) w |= r.sel.link[k] == ' ' || r.sel.link[k] == '>' ? (byte)2 : (byte)4; if (i > 0) w &= 254; subject = r.sel.c[0]; Note(r.sel.c[i], r.sel.c[i], w); if (i > 0 && (r.sel.link[i - 1] == '+' || r.sel.link[i - 1] == '~')) { byte v = 1; for (int k = 0; k < i - 1; k++) v |= r.sel.link[k] == ' ' || r.sel.link[k] == '>' ? (byte)2 : (byte)4; if (i > 1) v &= 254; shape.Add(new Use { c = r.sel.c[i - 1], s = subject, w = v }); } }
            }
            return true;
        }
        void File(Rule r, Compound c)
        {
            if (c.id != null) Put(byId, c.id, r); else if (c.cls.Length > 0) Put(byClass, c.cls[c.cls.Length - 1], r); else if (c.at != null) Put(byAttr, c.at[0].name, r); else if (c.tag != null) Put(byTag, c.tag, r);
            else { if (c.ps != null) foreach (var p in c.ps) if (p.k == Ps.Is) { bool all = true; foreach (var x in p.s.list) { var q = x.c[0]; if (q.id == null && q.cls.Length == 0 && q.at == null && q.tag == null) all = false; } if (all) { foreach (var x in p.s.list) File(r, x.c[0]); return; } } rest.Add(r); }
        }
        Compound subject;
        void Note(Compound c, Compound at, byte w)
        {
            void Add(string k) { if (!uses.TryGetValue(k, out var l)) uses[k] = l = new List<Use>(); l.Add(new Use { c = at, s = subject, w = w }); } if (c.id != null) Add("#" + c.id); foreach (var x in c.cls) Add(x); if (c.at != null) foreach (var x in c.at) Add("[" + x.name);
            if (c.ps != null) foreach (var p in c.ps) switch (p.k)
                    {
                        case Ps.Hover: Add(":hover"); break; case Ps.Active: Add(":active"); break; case Ps.Focus: case Ps.FocusVisible: case Ps.FocusWithin: Add(":focus"); break; case Ps.Checked: Add(":checked"); break; case Ps.Disabled: case Ps.Enabled: Add("[disabled"); break;
                        case Ps.Is: case Ps.Not: foreach (var x in p.s.list) for (int i = 0; i < x.c.Length; i++) if (i == 0) Note(x.c[i], at, w); else Note(x.c[i], x.c[i], (byte)(w | 2)); break; case Ps.Has: foreach (var x in p.s.list) foreach (var q in x.c) Note(q, q, 8); break;
                        case Ps.First: case Ps.Last: case Ps.Only: case Ps.FirstType: case Ps.LastType: case Ps.Nth: case Ps.NthLast: case Ps.Empty: shape.Add(new Use { c = at, s = subject, w = w }); break;
                    }
        }

        readonly List<Rule> hit = new List<Rule>();
        /// <summary>The rules for an element in the order in which they apply. The list is reused by the next call.</summary>
        public List<Rule> Match(Element e, byte pseudo)
        {
            hit.Clear(); if (pseudo != 0) { foreach (var r in ghosts) if (r.pseudo == pseudo && r.sel.Matches(e)) hit.Add(r); Order(); return hit; } if (e.idv.Length > 0 && byId.TryGetValue(e.idv, out var l)) Try(l, e, pseudo); foreach (var c in e.cls) if (byClass.TryGetValue(c, out l)) Try(l, e, pseudo); for (int i = 0; i < e.ac; i++) if (byAttr.TryGetValue(e.an[i], out l)) Try(l, e, pseudo); if (byTag.TryGetValue(e.tag, out l)) Try(l, e, pseudo); Try(rest, e, pseudo); Order(); return hit;
        }
        void Order()
        {
            for (int i = 1; i < hit.Count; i++) { var r = hit[i]; int j = i - 1; while (j >= 0 && After(hit[j], r)) { hit[j + 1] = hit[j]; j--; } hit[j + 1] = r; } for (int i = hit.Count - 1; i > 0; i--) if (hit[i] == hit[i - 1]) hit.RemoveAt(i);
        }
        static bool After(Rule a, Rule b) => a.origin != b.origin ? a.origin > b.origin : a.sel.weight != b.sel.weight ? a.sel.weight > b.sel.weight : a.order > b.order;
        void Try(List<Rule> l, Element e, byte pseudo) { foreach (var r in l) if (r.pseudo == pseudo && r.sel.Matches(e)) hit.Add(r); }
    }
}
