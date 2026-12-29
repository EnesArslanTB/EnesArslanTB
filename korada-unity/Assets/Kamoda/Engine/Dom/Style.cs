// The properties: their names, how the short forms are taken apart, and what an element has in the end.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal enum P : byte
    {
        // handed down to what lies inside. The first ones are applied first, others are measured by them
        FontSize, Family, Weight, Slant, Tnum, LineHeight, Color, Spacing, Align, TextShadow, White, Wrap, Visible, Cursor, Pointer, Collapse, CellGap, Fill, Stroke, StrokeW, Cap, Join, Dash, DashOff, Anchor, Accent, BarColor, FillO, StrokeO, Miter, LastDown = Miter,
        Display, Position, Top, Right, Bottom, Left, Width, Height, MinW, MinH, MaxW, MaxH, MarT, MarR, MarB, MarL, PadT, PadR, PadB, PadL, BorTW, BorRW, BorBW, BorLW, BorTS, BorRS, BorBS, BorLS, BorTC, BorRC, BorBC, BorLC, RadTL, RadTR, RadBR, RadBL,
        BgColor, BgImage, BgSize, BgPos, BgRepeat, BoxShadow, Opacity, Transform, Origin, OverX, OverY, Z, Grow, Shrink, Basis, Dir, FlexWrap, JustC, AlignC, AlignI, AlignS, JustI, JustS, Order, RowGap, ColGap, Cols, Rows, AutoCols, AutoRows, Flow, RowA, RowB, ColA, ColB, Aspect, Filter, Mask, OutW, OutS, OutC, OutOff, Deco, Trans, Anim, Content, BarW, Sizing, VAlign, StopColor, StopO, Count
    }
    internal struct Item { public P p; public object v; public Item(P a, object b) { p = a; v = b; } public static readonly Item[] None = new Item[0]; }

    internal enum Dis : byte { None, Block, Inline, InlineBlock, Flex, InlineFlex, Grid, InlineGrid, Table, Group, Row, Cell, Contents }
    internal enum Pos : byte { Static, Relative, Absolute, Fixed, Sticky }
    internal enum Al : byte { Auto, Normal, Stretch, Start, End, Center, Baseline, Between, Around, Evenly, Left, Right, Justify }
    internal enum Line : byte { None, Solid, Dashed, Dotted, Double, Other }
    internal enum Ov : byte { Visible, Hidden, Auto, Scroll }

    internal sealed class TrackSpec { public object min, max; public TrackSpec[] rep; public int count; } // count: -1 auto-fill, -2 auto-fit
    internal struct Track { public Len min, max; public Track[] rep; public int count; }

    internal sealed class Ease
    {
        readonly double a, b, c, d; readonly int steps; readonly bool line; public Ease(double a, double b, double c, double d) { this.a = a; this.b = b; this.c = c; this.d = d; line = a == b && c == d; } public Ease(int n) { steps = n; }
        public static readonly Ease Std = new Ease(0.25, 0.1, 0.25, 1), Linear = new Ease(0, 0, 1, 1), In = new Ease(0.42, 0, 1, 1), Out = new Ease(0, 0, 0.58, 1), InOut = new Ease(0.42, 0, 0.58, 1);
        static double B(double p, double q, double t) { double u = 1 - t; return 3 * u * u * t * p + 3 * u * t * t * q + t * t * t; }
        public double At(double x) { if (steps > 0) return Math.Floor(x * steps) / steps; if (line || x <= 0 || x >= 1) return x; double lo = 0, hi = 1, t = x; for (int i = 0; i < 40; i++) { double v = B(a, c, t) - x; if (Math.Abs(v) < 1e-7) break; if (v > 0) hi = t; else lo = t; t = (lo + hi) / 2; } return B(b, d, t); }
        public static Ease Read(string s) { switch (s) { case "ease": return Std; case "linear": return Linear; case "ease-in": return In; case "ease-out": return Out; case "ease-in-out": return InOut; case "step-end": return new Ease(1); } if (s.StartsWith("cubic-bezier(", StringComparison.Ordinal)) { var l = s.Substring(13, s.Length - 14).Split(','); return new Ease(JS.Num(l[0]), JS.Num(l[1]), JS.Num(l[2]), JS.Num(l[3])); } if (s.StartsWith("steps(", StringComparison.Ordinal)) return new Ease((int)JS.ParseFloat(s.Substring(6))); return null; }
    }
    internal sealed class TransSpec { public string prop; public double dur, delay; public Ease ease = Ease.Std; }
    internal sealed class AnimSpec { public string name; public double dur, delay, count = 1; public Ease ease = Ease.Std; public bool alternate, reverse, forwards, backwards, paused; public bool Same(AnimSpec o) => name == o.name && dur == o.dur && delay == o.delay && count == o.count && alternate == o.alternate && reverse == o.reverse && forwards == o.forwards && backwards == o.backwards; }

    internal static class Props
    {
        public static readonly object Inherit = new object(), Initial = new object(), Unset = new object(); static readonly Dictionary<string, P> one = new Dictionary<string, P>();
        static Props()
        {
            void N(string n, P p) => one[n] = p; N("font-size", P.FontSize); N("font-family", P.Family); N("font-weight", P.Weight); N("font-style", P.Slant); N("font-variant-numeric", P.Tnum); N("line-height", P.LineHeight); N("color", P.Color); N("letter-spacing", P.Spacing); N("text-align", P.Align); N("text-shadow", P.TextShadow); N("white-space", P.White); N("text-wrap", P.Wrap); N("text-wrap-style", P.Wrap); N("visibility", P.Visible); N("cursor", P.Cursor); N("pointer-events", P.Pointer); N("border-collapse", P.Collapse); N("border-spacing", P.CellGap);
            N("fill", P.Fill); N("stroke", P.Stroke); N("stroke-width", P.StrokeW); N("stroke-linecap", P.Cap); N("stroke-linejoin", P.Join); N("stroke-dasharray", P.Dash); N("stroke-dashoffset", P.DashOff); N("text-anchor", P.Anchor); N("accent-color", P.Accent); N("scrollbar-color", P.BarColor); N("fill-opacity", P.FillO); N("stroke-opacity", P.StrokeO); N("stroke-miterlimit", P.Miter);
            N("display", P.Display); N("position", P.Position); N("top", P.Top); N("right", P.Right); N("bottom", P.Bottom); N("left", P.Left); N("width", P.Width); N("inline-size", P.Width); N("height", P.Height); N("block-size", P.Height); N("min-width", P.MinW); N("min-inline-size", P.MinW); N("min-height", P.MinH); N("max-width", P.MaxW); N("max-height", P.MaxH); N("margin-top", P.MarT); N("margin-right", P.MarR); N("margin-bottom", P.MarB); N("margin-left", P.MarL); N("margin-inline-start", P.MarL); N("margin-inline-end", P.MarR); N("margin-block-start", P.MarT); N("margin-block-end", P.MarB); N("padding-top", P.PadT); N("padding-right", P.PadR); N("padding-bottom", P.PadB); N("padding-left", P.PadL); N("padding-inline-start", P.PadL); N("padding-inline-end", P.PadR);
            N("border-top-width", P.BorTW); N("border-right-width", P.BorRW); N("border-bottom-width", P.BorBW); N("border-left-width", P.BorLW); N("border-top-style", P.BorTS); N("border-right-style", P.BorRS); N("border-bottom-style", P.BorBS); N("border-left-style", P.BorLS); N("border-top-color", P.BorTC); N("border-right-color", P.BorRC); N("border-bottom-color", P.BorBC); N("border-left-color", P.BorLC); N("border-top-left-radius", P.RadTL); N("border-top-right-radius", P.RadTR); N("border-bottom-right-radius", P.RadBR); N("border-bottom-left-radius", P.RadBL);
            N("background-color", P.BgColor); N("background-image", P.BgImage); N("background-size", P.BgSize); N("background-position", P.BgPos); N("background-repeat", P.BgRepeat); N("box-shadow", P.BoxShadow); N("opacity", P.Opacity); N("transform", P.Transform); N("transform-origin", P.Origin); N("overflow-x", P.OverX); N("overflow-y", P.OverY); N("z-index", P.Z); N("flex-grow", P.Grow); N("flex-shrink", P.Shrink); N("flex-basis", P.Basis); N("flex-direction", P.Dir); N("flex-wrap", P.FlexWrap); N("justify-content", P.JustC); N("align-content", P.AlignC); N("align-items", P.AlignI); N("align-self", P.AlignS); N("justify-items", P.JustI); N("justify-self", P.JustS); N("order", P.Order); N("row-gap", P.RowGap); N("column-gap", P.ColGap);
            N("grid-template-columns", P.Cols); N("grid-template-rows", P.Rows); N("grid-auto-columns", P.AutoCols); N("grid-auto-rows", P.AutoRows); N("grid-auto-flow", P.Flow); N("grid-row-start", P.RowA); N("grid-row-end", P.RowB); N("grid-column-start", P.ColA); N("grid-column-end", P.ColB); N("aspect-ratio", P.Aspect); N("filter", P.Filter); N("mask-image", P.Mask); N("-webkit-mask-image", P.Mask); N("outline-width", P.OutW); N("outline-style", P.OutS); N("outline-color", P.OutC); N("outline-offset", P.OutOff); N("text-decoration", P.Deco); N("text-decoration-line", P.Deco); N("transition", P.Trans); N("animation", P.Anim); N("content", P.Content); N("scrollbar-width", P.BarW); N("box-sizing", P.Sizing); N("vertical-align", P.VAlign); N("stop-color", P.StopColor); N("stop-opacity", P.StopO);
        }
        /// <summary>The single property behind a name; false for short forms and unknown names.</summary>
        public static bool Single(string n, out P p) => one.TryGetValue(n, out p);

        static readonly Dictionary<string, Item[]> seen = new Dictionary<string, Item[]>();
        /// <summary>Takes a declaration apart. null: not understood, it counts for nothing.</summary>
        public static Item[] Expand(string n, string v, bool keep = true)
        {
            string key = null; if (keep) { key = n + ":" + v; if (seen.TryGetValue(key, out var r)) return r; } var l = new List<Item>(4); bool ok; try { ok = Read(n, v.Trim(), l); } catch (ArgumentException) { ok = false; } var a = ok ? l.ToArray() : null; if (keep) { if (seen.Count > 6000) seen.Clear(); seen[key] = a; } return a;
        }

        static object Wide(string v) { switch (v) { case "inherit": return Inherit; case "initial": return Initial; case "unset": case "revert": return Unset; } return null; }
        static readonly string[] sides = { "top", "right", "bottom", "left" };

        static bool Four(string v, List<Item> l, P first, Func<string, object> f) { var a = Vals.Split(v, ' '); if (a.Count < 1 || a.Count > 4) return false; var o = new object[4]; for (int i = 0; i < 4; i++) { o[i] = f(a[i < a.Count ? i : i == 3 && a.Count > 1 ? 1 : i == 2 ? 0 : 0]); if (o[i] == null) return false; } for (int i = 0; i < 4; i++) l.Add(new Item((P)((int)first + i), o[i])); return true; }
        static bool Two(string v, List<Item> l, P a, P b, Func<string, object> f) { var q = Vals.Split(v, ' '); if (q.Count < 1 || q.Count > 2) return false; object x = f(q[0]), y = q.Count > 1 ? f(q[1]) : x; if (x == null || y == null) return false; l.Add(new Item(a, x)); l.Add(new Item(b, y)); return true; }

        static object Length(string v) { var c = Vals.Length(v); if (c == null) return null; if (c.u == U.Num) return c.v == 0 ? Calc.Zero : null; return c.u == U.Fr || c.u == U.Deg || c.u == U.Sec ? null : c; }
        static object Size(string v) { switch (v) { case "auto": return Len.Auto; case "none": return Len.None; case "min-content": return new Len { k = K.MinC }; case "max-content": return new Len { k = K.MaxC }; case "fit-content": return new Len { k = K.FitC }; } return Length(v); }
        static object Width(string v) { switch (v) { case "thin": return new Calc(U.Px, 1); case "medium": return new Calc(U.Px, 3); case "thick": return new Calc(U.Px, 5); } return Length(v); }
        static object LineStyle(string v) { switch (v) { case "none": case "hidden": return (int)Line.None; case "solid": return (int)Line.Solid; case "dashed": return (int)Line.Dashed; case "dotted": return (int)Line.Dotted; case "double": return (int)Line.Double; case "groove": case "ridge": case "inset": case "outset": return (int)Line.Other; } return null; }
        static object Col(string v) => Vals.ReadColor(v, out var c) ? (object)c : null;
        static object Num(string v) { if (Vals.Number(v, out double d)) return d; var c = Vals.Length(v); return c != null && c.u == U.Pct ? (object)(c.v / 100) : null; }
        static object Whole(string v) => Vals.Number(v, out double d) ? (object)(int)d : null;
        static object Place(string v)
        {
            if (v.StartsWith("safe ", StringComparison.Ordinal) || v.StartsWith("unsafe ", StringComparison.Ordinal)) v = v.Substring(v.IndexOf(' ') + 1);
            switch (v) { case "auto": return (int)Al.Auto; case "normal": return (int)Al.Normal; case "stretch": return (int)Al.Stretch; case "start": case "flex-start": case "self-start": return (int)Al.Start; case "end": case "flex-end": case "self-end": return (int)Al.End; case "center": case "-webkit-center": return (int)Al.Center; case "baseline": case "first baseline": return (int)Al.Baseline; case "space-between": return (int)Al.Between; case "space-around": return (int)Al.Around; case "space-evenly": return (int)Al.Evenly; case "left": return (int)Al.Left; case "right": return (int)Al.Right; case "justify": return (int)Al.Justify; } return null;
        }
        static object Over(string v) { switch (v) { case "visible": return (int)Ov.Visible; case "hidden": case "clip": return (int)Ov.Hidden; case "auto": case "overlay": return (int)Ov.Auto; case "scroll": return (int)Ov.Scroll; } return null; }
        static object Paint(string v) { if (v == "none") return (Color)0u; if (v.StartsWith("url(", StringComparison.Ordinal)) { int e = v.IndexOf(')'); return v.Substring(4, e - 4).Trim('"', '\'', ' ').TrimStart('#'); } return Col(v); }
        static object GridLine(string v) { if (v == "auto") return 0; if (v.StartsWith("span ", StringComparison.Ordinal)) return 10000 + (int)JS.ParseFloat(v.Substring(5)); return Whole(v); }

        static TrackSpec[] Tracks(string v)
        {
            if (v == "none") return new TrackSpec[0]; var r = new List<TrackSpec>(); foreach (var w in Vals.Split(v, ' '))
            {
                if (w[0] == '[') continue; if (w.StartsWith("repeat(", StringComparison.Ordinal)) { string a = w.Substring(7, w.Length - 8); int c = a.IndexOf(','); string n = a.Substring(0, c).Trim(); var q = Tracks(a.Substring(c + 1).Trim()); if (q == null) return null; r.Add(new TrackSpec { rep = q, count = n == "auto-fill" ? -1 : n == "auto-fit" ? -2 : (int)JS.ParseFloat(n) }); continue; }
                if (w.StartsWith("minmax(", StringComparison.Ordinal)) { var q = Vals.Split(w.Substring(7, w.Length - 8), ','); if (q.Count != 2) return null; object a = Bound(q[0]), b = Bound(q[1]); if (a == null || b == null) return null; r.Add(new TrackSpec { min = a, max = b }); continue; }
                object x = Bound(w); if (x == null) return null; r.Add(new TrackSpec { min = x is Len f && f.k == K.Fr ? Len.Auto : x, max = x });
            }
            return r.ToArray();
        }
        static object Bound(string w) { var c = Vals.Length(w); if (c != null && c.u == U.Fr) return new Len { k = K.Fr, px = (float)c.v }; return Size(w); }

        static bool Border(string v, List<Item> l, P w, P s, P c, int n)
        {
            object a = new Calc(U.Px, 3), b = (int)Line.None, d = new Color { cur = true }; if (v != "none") foreach (var q in Vals.Split(v, ' ')) { object x = LineStyle(q); if (x != null) { b = x; continue; } x = Col(q); if (x != null) { d = x; continue; } x = Width(q); if (x == null) return false; a = x; } for (int i = 0; i < n; i++) { l.Add(new Item((P)((int)w + i), a)); l.Add(new Item((P)((int)s + i), b)); l.Add(new Item((P)((int)c + i), d)); } return true;
        }

        static bool Font(string v, List<Item> l)
        {
            object st = 0, we = 400, lh = Len.Auto; var a = Vals.Split(v, ' '); int i = 0; for (; i < a.Count; i++) { string w = a[i]; if (w == "normal") continue; if (w == "italic" || w == "oblique") { st = 1; continue; } if (w == "bold") { we = 700; continue; } if (Vals.Number(w, out double d) && d >= 1 && d <= 1000) { we = (int)d; continue; } if (w == "small-caps") continue; break; }
            if (i >= a.Count - 1) return false; string z = a[i++]; int cut = -1, dep = 0; for (int k = 0; k < z.Length; k++) { if (z[k] == '(') dep++; else if (z[k] == ')') dep--; else if (z[k] == '/' && dep == 0) { cut = k; break; } } string h = null; if (cut >= 0) { h = z.Substring(cut + 1); z = z.Substring(0, cut); if (h.Length == 0) h = a[i++]; } else if (i < a.Count && a[i][0] == '/') { h = a[i].Length > 1 ? a[i].Substring(1) : a[++i]; i++; }
            object size = FontSize(z); if (size == null) return false; if (h != null) { lh = LineH(h); if (lh == null) return false; } int at = Last(v, a, i); l.Add(new Item(P.FontSize, size)); l.Add(new Item(P.Family, v.Substring(at).Trim())); l.Add(new Item(P.Weight, we)); l.Add(new Item(P.Slant, st)); l.Add(new Item(P.Tnum, 0)); l.Add(new Item(P.LineHeight, lh)); return true;
        }
        static int Last(string v, List<string> a, int i) { int at = 0; for (int k = 0; k <= i && k < a.Count; k++) { at = v.IndexOf(a[k], at, StringComparison.Ordinal); if (k < i) at += a[k].Length; } return at; }
        static object FontSize(string v) { switch (v) { case "medium": return new Calc(U.Px, 16); case "small": return new Calc(U.Px, 13); case "large": return new Calc(U.Px, 18); case "x-small": return new Calc(U.Px, 10); case "smaller": return new Calc(U.Em, 1 / 1.2); case "larger": return new Calc(U.Em, 1.2); } return Length(v); }
        static object LineH(string v) { if (v == "normal") return Len.Auto; if (Vals.Number(v, out double d)) return d; return Length(v); }

        static bool Time(string s, out double d) { var c = s.Length > 1 && s[s.Length - 1] == 's' ? Vals.Length(s) : null; d = c != null ? c.v : 0; return c != null && c.u == U.Sec; }

        static bool Background(string v, List<Item> l)
        {
            object col = (Color)0u; var img = new List<ImageSpec>(); var size = new List<object[]>(); var pos = new List<object[]>(); var rep = new List<int>(); var parts = Vals.Split(v, ','); for (int k = 0; k < parts.Count; k++)
            {
                ImageSpec im = null; object[] sz = null, ps = null; int rp = 3; bool slash = false; var px = new List<object>(); var sx = new List<object>(); string t = parts[k]; foreach (var w0 in Vals.Split(Vals.Slashes(t), ' '))
                {
                    string w = w0; if (w == "/") { slash = true; continue; } if (w == "none") continue; if (w == "no-repeat") { rp = 0; continue; } if (w == "repeat") continue; if (w == "repeat-x") { rp = 1; continue; } if (w == "repeat-y") { rp = 2; continue; } if (w == "fixed" || w == "scroll" || w == "border-box" || w == "padding-box" || w == "content-box") continue; if (w == "cover" || w == "contain") { sz = new object[] { w }; continue; }
                    if (Vals.ReadColor(w, out var c)) { if (k != parts.Count - 1) return false; col = c; continue; } if (w.IndexOf("gradient(", StringComparison.Ordinal) >= 0 || w.StartsWith("url", StringComparison.Ordinal)) { im = Vals.ReadImage(w); if (im == null) return false; continue; } object o = slash ? (w == "auto" ? (object)Len.Auto : Vals.Length(w)) : Vals.Place(w); if (o == null) return false; (slash ? sx : px).Add(o);
                }
                if (sx.Count > 0) sz = new[] { sx[0], sx.Count > 1 ? sx[1] : Len.Auto }; if (px.Count > 0) ps = new[] { px[0], px.Count > 1 ? px[1] : new Calc(U.Pct, 50) }; if (im != null || parts.Count > 1) { img.Add(im); size.Add(sz); pos.Add(ps); rep.Add(rp); }
            }
            l.Add(new Item(P.BgColor, col)); l.Add(new Item(P.BgImage, img.ToArray())); l.Add(new Item(P.BgSize, size.ToArray())); l.Add(new Item(P.BgPos, pos.ToArray())); l.Add(new Item(P.BgRepeat, rep.ToArray())); return true;
        }

        static bool Read(string n, string v, List<Item> l)
        {
            if (n.Length > 8 && n[0] == '-' && n.StartsWith("-webkit-", StringComparison.Ordinal) && n != "-webkit-mask" && n != "-webkit-mask-image") return false; object w = Wide(v); if (w != null) { var all = Longs(n); if (all == null) return false; foreach (var q in all) l.Add(new Item(q, w)); return true; }
            switch (n)
            {
                case "margin": return Four(v, l, P.MarT, Size); case "padding": return Four(v, l, P.PadT, Length); case "inset": return Four(v, l, P.Top, Size); case "margin-inline": return Two(v, l, P.MarL, P.MarR, Size); case "margin-block": return Two(v, l, P.MarT, P.MarB, Size); case "padding-inline": return Two(v, l, P.PadL, P.PadR, Length); case "padding-block": return Two(v, l, P.PadT, P.PadB, Length); case "inset-inline": return Two(v, l, P.Left, P.Right, Size); case "inset-block": return Two(v, l, P.Top, P.Bottom, Size);
                case "border": return Border(v, l, P.BorTW, P.BorTS, P.BorTC, 4); case "border-top": return Border(v, l, P.BorTW, P.BorTS, P.BorTC, 1); case "border-right": return Border(v, l, P.BorRW, P.BorRS, P.BorRC, 1); case "border-bottom": return Border(v, l, P.BorBW, P.BorBS, P.BorBC, 1); case "border-left": return Border(v, l, P.BorLW, P.BorLS, P.BorLC, 1); case "border-width": return Four(v, l, P.BorTW, Width); case "border-style": return Four(v, l, P.BorTS, LineStyle); case "border-color": return Four(v, l, P.BorTC, Col);
                case "border-radius": { int s = v.IndexOf('/'); if (s >= 0 && v.IndexOf('(') < 0) { var a = new List<Item>(); var b = new List<Item>(); if (!Four(v.Substring(0, s), a, P.RadTL, Length) || !Four(v.Substring(s + 1), b, P.RadTL, Length)) return false; for (int i = 0; i < 4; i++) l.Add(new Item(a[i].p, new[] { a[i].v, b[i].v })); return true; } return Four(v, l, P.RadTL, Length); }
                case "outline": { var a = new List<Item>(); if (!Border(v, a, P.OutW, P.OutS, P.OutC, 1)) return false; l.AddRange(a); return true; }
                case "font": return Font(v, l); case "background": return Background(v, l); case "gap": case "grid-gap": return Two(v == "normal" ? "0" : v, l, P.RowGap, P.ColGap, Length); case "overflow": return Two(v, l, P.OverX, P.OverY, Over);
                case "place-items": return Two(v, l, P.AlignI, P.JustI, Place); case "place-content": return Two(v, l, P.AlignC, P.JustC, Place); case "place-self": return Two(v, l, P.AlignS, P.JustS, Place);
                case "flex": { object g = 1.0, s = 1.0, b = Calc.Zero; if (v == "none") { g = 0.0; s = 0.0; b = Len.Auto; } else if (v == "auto") b = Len.Auto; else { int k = 0; bool bs = false; foreach (var q in Vals.Split(v, ' ')) { if (Vals.Number(q, out double d) && k < 2) { if (k++ == 0) g = d; else s = d; } else { b = q == "content" ? Len.Auto : Size(q); if (b == null) return false; bs = true; } } if (k == 0 && bs) g = 1.0; if (!bs) b = new Calc(U.Pct, 0); } l.Add(new Item(P.Grow, g)); l.Add(new Item(P.Shrink, s)); l.Add(new Item(P.Basis, b)); return true; }
                case "flex-flow": foreach (var q in Vals.Split(v, ' ')) if (!Read(q.IndexOf("wrap", StringComparison.Ordinal) >= 0 ? "flex-wrap" : "flex-direction", q, l)) return false; return true;
                case "grid-row": case "grid-column": { var a = v.Split('/'); object x = GridLine(a[0].Trim()), y = a.Length > 1 ? GridLine(a[1].Trim()) : 0; if (x == null || y == null) return false; l.Add(new Item(n == "grid-row" ? P.RowA : P.ColA, x)); l.Add(new Item(n == "grid-row" ? P.RowB : P.ColB, y)); return true; }
                case "mask": case "-webkit-mask": n = "mask-image"; v = Vals.Split(Vals.Split(v, ',')[0], ' ')[0]; break; case "list-style": case "list-style-type": return true; case "text-decoration": { bool u = v.IndexOf("underline", StringComparison.Ordinal) >= 0, t = v.IndexOf("line-through", StringComparison.Ordinal) >= 0; l.Add(new Item(P.Deco, (u ? 1 : 0) | (t ? 2 : 0))); return true; }
            }
            if (!one.TryGetValue(n, out var p)) return false; object o = null; switch (p)
            {
                case P.FontSize: o = FontSize(v); break; case P.Family: o = v; break; case P.Weight: switch (v) { case "normal": o = 400; break; case "bold": o = 700; break; case "bolder": o = -1; break; case "lighter": o = -2; break; default: o = Whole(v); break; } break; case P.Slant: o = v == "normal" ? 0 : 1; break; case P.Tnum: o = v.IndexOf("tabular-nums", StringComparison.Ordinal) >= 0 ? 1 : 0; break; case P.LineHeight: o = LineH(v); break;
                case P.Color: case P.BorTC: case P.BorRC: case P.BorBC: case P.BorLC: case P.BgColor: case P.OutC: case P.StopColor: o = Col(v); break; case P.Spacing: o = v == "normal" ? Calc.Zero : Length(v); break; case P.Align: case P.JustC: case P.AlignC: case P.AlignI: case P.AlignS: case P.JustI: case P.JustS: o = Place(v); break;
                case P.TextShadow: case P.BoxShadow: o = Vals.Shadows(v); break; case P.White: switch (v) { case "normal": o = 0; break; case "nowrap": o = 1; break; case "pre": o = 2; break; case "pre-wrap": case "break-spaces": o = 3; break; case "pre-line": o = 4; break; } break; case P.Wrap: switch (v) { case "wrap": case "auto": case "stable": o = 0; break; case "nowrap": o = 1; break; case "balance": o = 2; break; case "pretty": o = 3; break; } break;
                case P.Visible: o = v == "visible" ? 1 : 0; break; case P.Cursor: o = v; break; case P.Pointer: o = v == "none" ? 0 : 1; break; case P.Collapse: o = v == "collapse" ? 1 : 0; break; case P.CellGap: o = Length(Vals.Split(v, ' ')[0]); break; case P.Fill: case P.Stroke: o = Paint(v); break; case P.StrokeW: case P.DashOff: { var c = Vals.Length(v); o = c == null ? null : c.u == U.Num ? new Calc(U.Px, c.v) : c; } break;
                case P.Cap: o = v == "round" ? 1 : v == "square" ? 2 : 0; break; case P.Join: o = v == "round" ? 1 : v == "bevel" ? 2 : 0; break; case P.Dash: if (v == "none") o = new Calc[0]; else { var a = v.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries); var q = new Calc[a.Length]; for (int i = 0; i < q.Length; i++) { var c = Vals.Length(a[i]); if (c == null) return false; q[i] = c.u == U.Num ? new Calc(U.Px, c.v) : c; } o = q; } break; case P.Anchor: o = v == "middle" ? 1 : v == "end" ? 2 : 0; break; case P.Accent: o = v == "auto" ? (object)(Color)0u : Col(v); break;
                case P.BarColor: if (v == "auto") o = new Color[0]; else { var a = Vals.Split(v, ' '); if (a.Count != 2 || !Vals.ReadColor(a[0], out var c) || !Vals.ReadColor(a[1], out var d)) return false; o = new[] { c, d }; } break; case P.FillO: case P.StrokeO: case P.StopO: case P.Opacity: { o = Num(v); if (o != null) o = Math.Max(0, Math.Min(1, (double)o)); } break; case P.Miter: case P.Grow: case P.Shrink: o = Num(v); break;
                case P.Display: switch (v) { case "none": o = (int)Dis.None; break; case "block": case "list-item": case "flow-root": o = (int)Dis.Block; break; case "inline": o = (int)Dis.Inline; break; case "inline-block": o = (int)Dis.InlineBlock; break; case "flex": case "-webkit-box": o = (int)Dis.Flex; break; case "inline-flex": o = (int)Dis.InlineFlex; break; case "grid": o = (int)Dis.Grid; break; case "inline-grid": o = (int)Dis.InlineGrid; break; case "table": o = (int)Dis.Table; break; case "table-row-group": case "table-header-group": case "table-footer-group": o = (int)Dis.Group; break; case "table-row": o = (int)Dis.Row; break; case "table-cell": o = (int)Dis.Cell; break; case "contents": o = (int)Dis.Contents; break; } break;
                case P.Position: switch (v) { case "static": o = 0; break; case "relative": o = 1; break; case "absolute": o = 2; break; case "fixed": o = 3; break; case "sticky": case "-webkit-sticky": o = 4; break; } break;
                case P.BorTS: case P.BorRS: case P.BorBS: case P.BorLS: case P.OutS: o = LineStyle(v == "auto" ? "solid" : v); break; case P.BorTW: case P.BorRW: case P.BorBW: case P.BorLW: case P.OutW: o = Width(v); break; case P.RadTL: case P.RadTR: case P.RadBR: case P.RadBL: { var a = Vals.Split(v, ' '); o = a.Count == 1 ? Length(a[0]) : new[] { Length(a[0]), Length(a[1]) }; } break;
                case P.BgImage: if (v == "none") o = new ImageSpec[0]; else { var a = Vals.Split(v, ','); var q = new ImageSpec[a.Count]; for (int i = 0; i < q.Length; i++) { q[i] = a[i] == "none" ? null : Vals.ReadImage(a[i]); if (q[i] == null && a[i] != "none") return false; } o = q; } break;
                case P.BgSize: { var a = Vals.Split(v, ','); var q = new object[a.Count][]; for (int i = 0; i < q.Length; i++) { if (a[i] == "cover" || a[i] == "contain") { q[i] = new object[] { a[i] }; continue; } var b = Vals.Split(a[i], ' '); object x = b[0] == "auto" ? Len.Auto : Length(b[0]), y = b.Count < 2 || b[1] == "auto" ? Len.Auto : Length(b[1]); if (x == null || y == null) return false; q[i] = new[] { x, y }; } o = q; } break;
                case P.BgPos: { var a = Vals.Split(v, ','); var q = new object[a.Count][]; for (int i = 0; i < q.Length; i++) { var b = Vals.Split(a[i], ' '); object x = Vals.Place(b[0]), y = b.Count > 1 ? Vals.Place(b[1]) : new Calc(U.Pct, 50); if (x == null || y == null) return false; if (b[0] == "top" || b[0] == "bottom") { var z = b.Count > 1 ? y : new Calc(U.Pct, 50); y = x; x = z; } q[i] = new[] { x, y }; } o = q; } break;
                case P.BgRepeat: { var a = Vals.Split(v, ','); var q = new int[a.Count]; for (int i = 0; i < q.Length; i++) q[i] = a[i] == "no-repeat" ? 0 : a[i] == "repeat-x" ? 1 : a[i] == "repeat-y" ? 2 : 3; o = q; } break;
                case P.Transform: o = Vals.Transforms(v); break; case P.Origin: { var a = Vals.Split(v, ' '); object x = Vals.Place(a[0]), y = a.Count > 1 ? Vals.Place(a[1]) : new Calc(U.Pct, 50); if (x == null || y == null) return false; if (a[0] == "top" || a[0] == "bottom") { var z = y; y = x; x = z; } o = new[] { x, y }; } break; case P.OverX: case P.OverY: o = Over(v); break; case P.Z: o = v == "auto" ? int.MinValue : Whole(v); break; case P.Order: o = Whole(v); break;
                case P.Dir: o = v == "row" ? 0 : v == "row-reverse" ? 1 : v == "column" ? 2 : v == "column-reverse" ? 3 : (object)null; break; case P.FlexWrap: o = v == "wrap" ? 1 : v == "wrap-reverse" ? 2 : 0; break; case P.RowGap: case P.ColGap: o = v == "normal" ? Calc.Zero : Length(v); break; case P.Cols: case P.Rows: case P.AutoCols: case P.AutoRows: o = v == "auto" && p >= P.AutoCols ? new[] { new TrackSpec { min = Len.Auto, max = Len.Auto } } : Tracks(v); break; case P.Flow: o = (v.IndexOf("column", StringComparison.Ordinal) >= 0 ? 1 : 0) | (v.IndexOf("dense", StringComparison.Ordinal) >= 0 ? 2 : 0); break; case P.RowA: case P.RowB: case P.ColA: case P.ColB: o = GridLine(v); break;
                case P.Aspect: if (v == "auto") o = 0.0; else { v = v.Replace("auto", "").Trim(); int k = v.IndexOf('/'); if (k < 0) o = Num(v); else { object a = Num(v.Substring(0, k)), b = Num(v.Substring(k + 1)); if (a == null || b == null) return false; o = (double)a / (double)b; } } break; case P.Filter: o = Vals.Filters(v); break; case P.Mask: if (v == "none") { o = new ImageSpec[0]; } else { var im = Vals.ReadImage(v); if (im == null) return false; o = new[] { im }; } break;
                case P.Trans: if (v == "none") o = new TransSpec[0]; else { var q = new List<TransSpec>(); foreach (var one in Vals.Split(v, ',')) { var t = new TransSpec { prop = "all" }; int k = 0; foreach (var x in Vals.Split(one, ' ')) { if (Time(x, out double d)) { if (k++ == 0) t.dur = d; else t.delay = d; continue; } var e = Ease.Read(x); if (e != null) { t.ease = e; continue; } t.prop = x; } q.Add(t); } o = q.ToArray(); } break;
                case P.Anim: if (v == "none") o = new AnimSpec[0]; else { var q = new List<AnimSpec>(); foreach (var one in Vals.Split(v, ',')) { var t = new AnimSpec(); int k = 0; foreach (var x in Vals.Split(one, ' ')) { if (Time(x, out double d)) { if (k++ == 0) t.dur = d; else t.delay = d; continue; } var e = Ease.Read(x); if (e != null) { t.ease = e; continue; } switch (x) { case "infinite": t.count = double.PositiveInfinity; continue; case "alternate": t.alternate = true; continue; case "reverse": t.reverse = true; continue; case "alternate-reverse": t.alternate = t.reverse = true; continue; case "normal": case "none": case "running": continue; case "forwards": t.forwards = true; continue; case "backwards": t.backwards = true; continue; case "both": t.forwards = t.backwards = true; continue; case "paused": t.paused = true; continue; } if (Vals.Number(x, out d)) { t.count = d; continue; } t.name = x; } if (t.name != null) q.Add(t); } o = q.ToArray(); } break;
                case P.Content: o = v == "none" || v == "normal" ? null : v.Trim('"', '\''); if (o == null) { l.Add(new Item(p, Initial)); return true; } break; case P.BarW: o = v == "thin" ? 1 : v == "none" ? 2 : 0; break; case P.Sizing: o = v == "border-box" ? 1 : 0; break; case P.VAlign: switch (v) { case "baseline": o = 0; break; case "middle": o = 1; break; case "top": case "text-top": o = 2; break; case "bottom": case "text-bottom": o = 3; break; case "sub": o = 4; break; case "super": o = 5; break; default: o = 0; break; } break;
                default: o = Size(v); break;
            }
            if (o == null) return false; l.Add(new Item(p, o)); return true;
        }
        static P[] Run(P a, int n) { var r = new P[n]; for (int i = 0; i < n; i++) r[i] = (P)((int)a + i); return r; }
        static P[] Longs(string n)
        {
            switch (n)
            {
                case "margin": return Run(P.MarT, 4); case "padding": return Run(P.PadT, 4); case "inset": return Run(P.Top, 4); case "border": return Run(P.BorTW, 12); case "border-width": return Run(P.BorTW, 4); case "border-style": return Run(P.BorTS, 4); case "border-color": return Run(P.BorTC, 4); case "border-radius": return Run(P.RadTL, 4); case "font": return Run(P.FontSize, 6); case "background": return Run(P.BgColor, 5); case "gap": return new[] { P.RowGap, P.ColGap }; case "overflow": return new[] { P.OverX, P.OverY }; case "flex": return Run(P.Grow, 3); case "outline": return Run(P.OutW, 3); case "place-items": return new[] { P.AlignI, P.JustI }; case "mask": case "-webkit-mask": return new[] { P.Mask };
            }
            return one.TryGetValue(n, out var p) ? new[] { p } : null;
        }
    }
}
