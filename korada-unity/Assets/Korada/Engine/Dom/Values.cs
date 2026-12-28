// What a css value means: lengths with calc(), min(), max() and clamp(), colours, gradients, shadows, transforms.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Korada.Dom
{
    /// <summary>Everything a relative length can refer to.</summary>
    internal struct Units { public double em, rem, ch, ex, vw, vh, lh; }

    internal enum U : byte { Num, Px, Pct, Em, Rem, Ch, Ex, Vw, Vh, Vmin, Vmax, Lh, Fr, Deg, Sec, Add, Sub, Mul, Div, Min, Max, Clamp }

    /// <summary>A length as written; the tree stays until everything relative is known.</summary>
    internal sealed class Calc
    {
        public readonly U u; public readonly double v; public readonly Calc[] k; public readonly bool pct, rel, letters; // pct: needs the size of the parent; rel: needs font or window; letters: needs the widths of the font
        public Calc(U u, double v) { this.u = u; this.v = v; pct = u == U.Pct; rel = u >= U.Em && u <= U.Lh; letters = u == U.Ch || u == U.Ex || u == U.Lh; }
        public Calc(U u, params Calc[] k) { this.u = u; this.k = k; foreach (var x in k) { pct |= x.pct; rel |= x.rel; letters |= x.letters; } }
        public static readonly Calc Zero = new Calc(U.Px, 0);

        /// <summary>Value in pixels; whole is what 100% means.</summary>
        public double Get(in Units c, double whole)
        {
            switch (u)
            {
                case U.Num: case U.Px: case U.Fr: case U.Deg: case U.Sec: return v; case U.Pct: return v / 100 * whole; case U.Em: return v * c.em; case U.Rem: return v * c.rem; case U.Ch: return v * c.ch; case U.Ex: return v * c.ex; case U.Vw: return v * c.vw / 100; case U.Vh: return v * c.vh / 100; case U.Vmin: return v * Math.Min(c.vw, c.vh) / 100; case U.Vmax: return v * Math.Max(c.vw, c.vh) / 100; case U.Lh: return v * c.lh;
                case U.Add: return k[0].Get(c, whole) + k[1].Get(c, whole); case U.Sub: return k[0].Get(c, whole) - k[1].Get(c, whole); case U.Mul: return k[0].Get(c, whole) * k[1].Get(c, whole); case U.Div: return k[0].Get(c, whole) / k[1].Get(c, whole);
                case U.Min: { double r = k[0].Get(c, whole); for (int i = 1; i < k.Length; i++) r = Math.Min(r, k[i].Get(c, whole)); return r; }
                case U.Max: { double r = k[0].Get(c, whole); for (int i = 1; i < k.Length; i++) r = Math.Max(r, k[i].Get(c, whole)); return r; }
                case U.Clamp: return Math.Max(k[0].Get(c, whole), Math.Min(k[1].Get(c, whole), k[2].Get(c, whole)));
            }
            return 0;
        }
        /// <summary>Splits into pixels and percent when the percentages only occur in sums.</summary>
        bool Line(in Units c, out double px, out double pc)
        {
            pc = 0; if (!pct) { px = Get(c, 0); return true; } px = 0; if (u == U.Pct) { pc = v; return true; }
            switch (u)
            {
                case U.Add: case U.Sub: { if (!k[0].Line(c, out double a, out double b) || !k[1].Line(c, out double d, out double e)) return false; px = u == U.Add ? a + d : a - d; pc = u == U.Add ? b + e : b - e; return true; }
                case U.Mul: { if (!k[0].Line(c, out double a, out double b) || !k[1].Line(c, out double d, out double e)) return false; if (b == 0 && k[0].Pure) { px = a * d; pc = a * e; } else { px = a * d; pc = b * d; } return true; }
                case U.Div: { if (!k[0].Line(c, out double a, out double b)) return false; double q = k[1].Get(c, 0); px = a / q; pc = b / q; return true; }
            }
            return false;
        }
        bool Pure => u == U.Num || (k != null && k[0].Pure && k[k.Length - 1].Pure);
        Calc Fixed(in Units c) { if (!pct) return new Calc(U.Px, Get(c, 0)); if (u == U.Pct) return this; var r = new Calc[k.Length]; for (int i = 0; i < r.Length; i++) r[i] = k[i].Pure ? k[i] : k[i].Fixed(c); return new Calc(u, r); }
        public Len Compute(in Units c) { if (Line(c, out double px, out double pc)) return pct ? new Len { k = K.Pct, px = (float)px, pc = (float)pc } : Len.Px(px); return new Len { k = K.Tree, t = Fixed(c) }; }

        // ---- reading
        public static Calc Read(string s) { int i = 0; var r = Term(s, ref i, true); Skip(s, ref i); return r != null && i >= s.Length ? r : null; }
        internal static void Skip(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static Calc Term(string s, ref int i, bool top)
        {
            Skip(s, ref i); if (i >= s.Length) return null; char c = s[i]; if (c == '(') { i++; var r = Sum(s, ref i); Skip(s, ref i); if (r == null || i >= s.Length || s[i] != ')') return null; i++; return r; }
            if (char.IsLetter(c) || (c == '-' && i + 1 < s.Length && char.IsLetter(s[i + 1]))) { int a = i; while (i < s.Length && (char.IsLetter(s[i]) || s[i] == '-')) i++; string f = s.Substring(a, i - a).ToLowerInvariant(); if (i >= s.Length || s[i] != '(') return null; i++; var l = new List<Calc>(); while (true) { var x = Sum(s, ref i); if (x == null) return null; l.Add(x); Skip(s, ref i); if (i >= s.Length) return null; if (s[i] == ',') { i++; continue; } if (s[i] == ')') { i++; break; } return null; } switch (f) { case "calc": case "-webkit-calc": return l[0]; case "min": return new Calc(U.Min, l.ToArray()); case "max": return new Calc(U.Max, l.ToArray()); case "clamp": return l.Count == 3 ? new Calc(U.Clamp, l.ToArray()) : null; } return null; }
            int st = i; if (!Txt.Num(s, ref i, out double v)) return null; int us = i; while (i < s.Length && (char.IsLetter(s[i]) || s[i] == '%')) i++; if (i == us) return new Calc(U.Num, v); if (i - us == 1 && s[us] == '%') return new Calc(U.Pct, v); _ = st;
            switch (s.Substring(us, i - us).ToLowerInvariant())
            {
                case "px": return new Calc(U.Px, v); case "em": return new Calc(U.Em, v); case "rem": return new Calc(U.Rem, v); case "ch": return new Calc(U.Ch, v); case "ex": return new Calc(U.Ex, v); case "vw": case "dvw": case "svw": case "lvw": return new Calc(U.Vw, v); case "vh": case "dvh": case "svh": case "lvh": return new Calc(U.Vh, v); case "vmin": return new Calc(U.Vmin, v); case "vmax": return new Calc(U.Vmax, v); case "lh": return new Calc(U.Lh, v);
                case "fr": return new Calc(U.Fr, v); case "deg": return new Calc(U.Deg, v); case "rad": return new Calc(U.Deg, v * 180 / Math.PI); case "turn": return new Calc(U.Deg, v * 360); case "grad": return new Calc(U.Deg, v * 0.9); case "s": return new Calc(U.Sec, v); case "ms": return new Calc(U.Sec, v / 1000); case "pt": return new Calc(U.Px, v * 4 / 3); case "cm": return new Calc(U.Px, v * 96 / 2.54); case "mm": return new Calc(U.Px, v * 96 / 25.4); case "in": return new Calc(U.Px, v * 96);
            }
            return null;
        }
        static Calc Sum(string s, ref int i)
        {
            var a = Prod(s, ref i); while (a != null) { int j = i; Skip(s, ref j); if (j >= s.Length || (s[j] != '+' && s[j] != '-')) break; char o = s[j]; j++; var b = Prod(s, ref j); if (b == null) return null; a = new Calc(o == '+' ? U.Add : U.Sub, a, b); i = j; } return a;
        }
        static Calc Prod(string s, ref int i)
        {
            var a = Term(s, ref i, false); while (a != null) { int j = i; Skip(s, ref j); if (j >= s.Length || (s[j] != '*' && s[j] != '/')) break; char o = s[j]; j++; var b = Term(s, ref j, false); if (b == null) return null; a = new Calc(o == '*' ? U.Mul : U.Div, a, b); i = j; } return a;
        }
    }

    internal enum K : byte { Auto, Px, Pct, Tree, None, MinC, MaxC, FitC, Fr }
    /// <summary>A length after the cascade: pixels, pixels and percent, or a tree with percentages inside min() and the like.</summary>
    internal struct Len
    {
        public K k; public float px, pc; public Calc t;
        public static readonly Len Auto = default, None = new Len { k = K.None }, Zero = new Len { k = K.Px }, Full = new Len { k = K.Pct, pc = 100 };
        public static Len Px(double v) => new Len { k = K.Px, px = (float)v }; public static Len Pct(double v) => new Len { k = K.Pct, pc = (float)v };
        public bool IsAuto => k == K.Auto; public bool Sized => k == K.Px || k == K.Pct || k == K.Tree; public bool Rel => k == K.Pct || k == K.Tree; public bool IsZero => k == K.Px && px == 0;
        /// <summary>Pixels as the browser's floats give them.</summary>
        public float Get(float whole) => k == K.Px || k == K.Fr ? px : k == K.Pct ? px + (float)(whole * pc / 100.0f) : k == K.Tree ? (float)t.Get(default, whole) : 0;
        /// <summary>In layout units (1/64 pixel, cut off, not rounded).</summary>
        public int At(int whole) => k == K.Px ? Lu.F(px) : Lu.F(Get(whole / 64f));
        public bool Same(in Len o) => k == o.k && px == o.px && pc == o.pc && (t == o.t);
        public static bool operator ==(in Len a, in Len b) => a.Same(b); public static bool operator !=(in Len a, in Len b) => !a.Same(b); public override bool Equals(object o) => o is Len l && Same(l); public override int GetHashCode() => px.GetHashCode() ^ pc.GetHashCode() * 31 ^ (int)k;
        public override string ToString() => k + " " + px.ToString(CultureInfo.InvariantCulture) + "px " + pc.ToString(CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>Layout units: whole numbers of 1/64 pixel.</summary>
    internal static class Lu
    {
        public const int Max = int.MaxValue / 4; public static int F(float px) { float v = px * 64f; return v >= Max ? Max : v <= -Max ? -Max : (int)v; }
        public static int Near(float px) { float v = px * 64f; return v >= Max ? Max : v <= -Max ? -Max : (int)Math.Round(v, MidpointRounding.AwayFromZero); }
        public static int Round(int v) => v + 32 >> 6; public static int Floor(int v) => v >> 6; public static int Ceil(int v) => v + 63 >> 6; public static int CeilF(float px) { float v = px * 64f; return v >= Max ? Max : (int)Math.Ceiling(v); }
    }

    internal struct Shadow { public float x, y, blur, spread; public uint color; public bool inset, cur; public bool Same(in Shadow o) => x == o.x && y == o.y && blur == o.blur && spread == o.spread && color == o.color && inset == o.inset; }
    internal sealed class ShadowSpec { public Calc x, y, blur, spread; public Color color; public bool inset; }
    /// <summary>A colour as written: a value, or the text colour (cur).</summary>
    internal struct Color { public uint v; public bool cur; public static implicit operator Color(uint x) => new Color { v = x }; public uint Get(uint c) => cur ? c : v; }

    internal sealed class Stop { public Color c; public Calc at; }
    internal enum Pic : byte { Url, Linear, Radial }
    /// <summary>A picture as background: a file or a gradient. at[] holds the places of the stops, resolved for the element.</summary>
    internal sealed class ImageSpec { public Pic kind; public string url; public double angle; public bool corner; public int toX, toY; public Stop[] stops; public Calc cx, cy; public string size; public string src; }
    internal sealed class Image
    {
        public Pic kind; public string url; public double angle; public int toX, toY; public uint[] col; public Len[] at; public bool[] has; public Len cx, cy; public string size;
        public bool Same(Image o) { if (o == this) return true; if (o == null || kind != o.kind || url != o.url || angle != o.angle || toX != o.toX || toY != o.toY || size != o.size || cx != o.cx || cy != o.cy || (col == null) != (o.col == null)) return false; if (col != null) { if (col.Length != o.col.Length) return false; for (int i = 0; i < col.Length; i++) if (col[i] != o.col[i] || has[i] != o.has[i] || at[i] != o.at[i]) return false; } return true; }
    }
    internal struct Layer { public Image img; public Len px, py, sx, sy; public byte fit, rep; public bool Same(in Layer o) => (img == o.img || (img != null && img.Same(o.img))) && px == o.px && py == o.py && sx == o.sx && sy == o.sy && fit == o.fit && rep == o.rep; } // fit: 0 sizes, 1 cover, 2 contain; rep: 1 x, 2 y

    internal enum TOp : byte { Move, Scale, Turn, Matrix, SkewX, SkewY }
    internal sealed class TSpec { public TOp op; public Calc a, b; public double[] m; }
    internal struct Tf { public TOp op; public Len x, y; public double a, b; public double[] m; public bool Same(in Tf o) => op == o.op && x == o.x && y == o.y && a == o.a && b == o.b && m == o.m; }
    internal enum FOp : byte { Drop, Sepia, Saturate, Hue, Bright, Contrast, Gray, Invert, Opacity, Blur }
    internal struct Fil { public FOp op; public float v; public Shadow s; public bool Same(in Fil o) => op == o.op && v == o.v && s.Same(o.s); }

    /// <summary>Text helpers of the css reader.</summary>
    internal static class Vals
    {
        /// <summary>Blanks around every slash that does not stand in brackets.</summary>
        public static string Slashes(string s) { if (s.IndexOf('/') < 0) return s; var b = new System.Text.StringBuilder(); int d = 0; foreach (char c in s) { if (c == '(') d++; else if (c == ')') d--; if (c == '/' && d == 0) b.Append(" / "); else b.Append(c); } return b.ToString(); }
        static readonly Dictionary<string, uint> names = new Dictionary<string, uint> { ["transparent"] = 0, ["black"] = 0xff000000, ["white"] = 0xffffffff, ["red"] = 0xff0000ff, ["green"] = 0xff008000, ["blue"] = 0xffff0000, ["gray"] = 0xff808080, ["grey"] = 0xff808080, ["silver"] = 0xffc0c0c0, ["yellow"] = 0xff00ffff, ["orange"] = 0xff00a5ff, ["lime"] = 0xff00ff00, ["cyan"] = 0xffffff00, ["magenta"] = 0xffff00ff, ["maroon"] = 0xff000080, ["navy"] = 0xff800000, ["purple"] = 0xff800080, ["teal"] = 0xff808000, ["olive"] = 0xff008080, ["brown"] = 0xff2a2aa5, ["gold"] = 0xff00d7ff, ["pink"] = 0xffcbc0ff };
        static readonly Dictionary<string, Color> seen = new Dictionary<string, Color>();

        /// <summary>#rgb, #rgba, #rrggbb, #rrggbbaa, rgb(), rgba(), hsl(), names. The value has red in the lowest byte.</summary>
        public static bool ReadColor(string s, out Color c)
        {
            if (s == null) { c = default; return false; } if (seen.TryGetValue(s, out c)) return true; string t = s.Trim(); c = default; bool ok = false;
            if (t.Length > 3 && t[0] == '#') { int n = t.Length - 1; if (n == 3 || n == 4 || n == 6 || n == 8) { uint v = 0; ok = true; for (int i = 1; i <= n; i++) { int h = Uri.IsHexDigit(t[i]) ? (t[i] <= '9' ? t[i] - '0' : (t[i] | 32) - 'a' + 10) : -1; if (h < 0) { ok = false; break; } v = v << 4 | (uint)h; if (n < 6) v = v << 4 | (uint)h; } if (n == 3 || n == 6) v = v << 8 | 255; c = (v >> 24) | (v >> 8 & 0xff00) | (v << 8 & 0xff0000) | v << 24; } }
            else if (t.EndsWith(")", StringComparison.Ordinal))
            {
                int p = t.IndexOf('('); string f = t.Substring(0, p).ToLowerInvariant(); var l = t.Substring(p + 1, t.Length - p - 2).Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries); if (l.Length >= 3 && (f == "rgb" || f == "rgba" || f == "hsl" || f == "hsla"))
                {
                    double N(int i, double pc) { string q = l[i]; int e = 0; if (!Txt.Num(q, ref e, out double v)) v = 0; return q.EndsWith("%", StringComparison.Ordinal) ? v / 100 * pc : v; } double a = l.Length > 3 ? N(3, 1) : 1, r, g, b; if (f[0] == 'r') { r = N(0, 255); g = N(1, 255); b = N(2, 255); } else { double h = N(0, 360) % 360, sa = N(1, 1), li = N(2, 1); if (h < 0) h += 360; double Q(double x) { double k = (x + h / 30) % 12; return li - sa * Math.Min(li, 1 - li) * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)); } r = Q(0) * 255; g = Q(8) * 255; b = Q(4) * 255; }
                    c = Pack(r, g, b, a * 255); ok = true;
                }
            }
            else { string w = t.ToLowerInvariant(); if (w == "currentcolor") { c = new Color { cur = true }; ok = true; } else if (names.TryGetValue(w, out uint v)) { c = v; ok = true; } }
            if (ok) seen[s] = c; return ok;
        }
        public static uint Pack(double r, double g, double b, double a) { uint B(double v) => v <= 0 || v != v ? 0u : v >= 255 ? 255u : (uint)Math.Floor(v + 0.5); return B(r) | B(g) << 8 | B(b) << 16 | B(a) << 24; }
        /// <summary>Mixes two colours the way transitions and gradients do: weighted by their opacity.</summary>
        public static uint Mix(uint a, uint b, double t)
        {
            if (a == b || t <= 0) return a; if (t >= 1) return b; double aa = (a >> 24) / 255.0, ba = (b >> 24) / 255.0, o = aa + (ba - aa) * t; if (o <= 0) return 0; double C(int s) { double x = (a >> s & 255) * aa, y = (b >> s & 255) * ba; return (x + (y - x) * t) / o; } return Pack(C(0), C(8), C(16), o * 255);
        }
        public static uint Alpha(uint c, double o) { if (o >= 1) return c; double a = (c >> 24) * o; return (c & 0xffffff) | (uint)Math.Floor(a + 0.5) << 24; }

        /// <summary>Splits at the top level (outside of brackets and quotes) at the given character; ' ' stands for any white space.</summary>
        public static List<string> Split(string s, char at)
        {
            var r = new List<string>(); int d = 0, a = 0; char q = '\0'; for (int i = 0; i <= s.Length; i++)
            {
                if (i < s.Length) { char c = s[i]; if (q != '\0') { if (c == q) q = '\0'; continue; } if (c == '"' || c == '\'') { q = c; continue; } if (c == '(' || c == '[') { d++; continue; } if (c == ')' || c == ']') { d--; continue; } if (d > 0 || (at == ' ' ? c > ' ' : c != at)) continue; }
                string t = s.Substring(a, i - a).Trim(); if (t.Length > 0) r.Add(t); a = i + 1;
            }
            return r;
        }
        static readonly Dictionary<string, Calc> calcs = new Dictionary<string, Calc>();
        public static Calc Length(string s) { if (calcs.TryGetValue(s, out var r)) return r; r = Calc.Read(s); if (r != null && calcs.Count < 4000) calcs[s] = r; return r; }
        public static bool Number(string s, out double v) { int i = 0; s = s.Trim(); if (Txt.Num(s, ref i, out v) && i == s.Length) return true; if (s.IndexOf('(') > 0) { var c = Length(s); if (c != null && !c.pct && !c.rel) { v = c.Get(default, 0); return true; } } return false; }

        static string Inside(string s, out string f) { int p = s.IndexOf('('); if (p < 0 || s[s.Length - 1] != ')') { f = null; return null; } f = s.Substring(0, p).Trim().ToLowerInvariant(); return s.Substring(p + 1, s.Length - p - 2); }

        public static ImageSpec ReadImage(string s)
        {
            string a = Inside(s, out string f); if (a == null) return null; if (f == "url") return new ImageSpec { kind = Pic.Url, url = a.Trim().Trim('"', '\''), src = s }; var l = Split(a, ','); if (l.Count == 0) return null;
            if (f == "linear-gradient" || f == "-webkit-linear-gradient")
            {
                var r = new ImageSpec { kind = Pic.Linear, angle = 180, src = s }; int k = 0; var h = l[0]; if (h.StartsWith("to ", StringComparison.OrdinalIgnoreCase)) { foreach (var w in h.Substring(3).Split(' ')) switch (w.ToLowerInvariant()) { case "left": r.toX = -1; break; case "right": r.toX = 1; break; case "top": r.toY = -1; break; case "bottom": r.toY = 1; break; } r.angle = r.toX != 0 && r.toY != 0 ? 0 : r.toX > 0 ? 90 : r.toX < 0 ? 270 : r.toY < 0 ? 0 : 180; r.corner = r.toX != 0 && r.toY != 0; if (!r.corner) r.toX = r.toY = 0; k = 1; }
                else { var c = Length(h); if (c != null && (c.u == U.Deg || (c.u == U.Num && c.v == 0))) { r.angle = c.v; k = 1; } } r.stops = Stops(l, k); return r.stops == null ? null : r;
            }
            if (f == "radial-gradient" || f == "-webkit-radial-gradient")
            {
                var r = new ImageSpec { kind = Pic.Radial, src = s, size = "farthest-corner", cx = new Calc(U.Pct, 50), cy = new Calc(U.Pct, 50) }; int k = 0; if (!ReadColor(Split(l[0], ' ')[0], out _)) { k = 1; string h = l[0]; int at = h.IndexOf(" at ", StringComparison.Ordinal); if (h.StartsWith("at ", StringComparison.Ordinal)) at = 0; if (at >= 0) { var q = Split(h.Substring(at + (at == 0 ? 3 : 4)), ' '); r.cx = Place(q[0]); r.cy = q.Count > 1 ? Place(q[1]) : new Calc(U.Pct, 50); h = h.Substring(0, at); } h = h.Trim(); if (h.Length > 0) r.size = h; } r.stops = Stops(l, k); return r.stops == null ? null : r;
            }
            return null;
        }
        static Stop[] Stops(List<string> l, int k) { var r = new List<Stop>(); for (; k < l.Count; k++) { var p = Split(l[k], ' '); if (!ReadColor(p[0], out var c)) return null; if (p.Count == 1) r.Add(new Stop { c = c }); for (int i = 1; i < p.Count; i++) { var q = Length(p[i]); if (q == null) return null; r.Add(new Stop { c = c, at = q.u == U.Num ? new Calc(U.Px, q.v) : q }); } } return r.Count < 2 ? null : r.ToArray(); }
        public static Calc Place(string s) { switch (s) { case "left": case "top": return new Calc(U.Pct, 0); case "center": return new Calc(U.Pct, 50); case "right": case "bottom": return new Calc(U.Pct, 100); } var c = Length(s); return c != null && c.u == U.Num ? new Calc(U.Px, c.v) : c; }

        public static ShadowSpec[] Shadows(string s)
        {
            if (s == "none") return new ShadowSpec[0]; var l = Split(s, ','); var r = new ShadowSpec[l.Count]; for (int i = 0; i < r.Length; i++)
            {
                var o = new ShadowSpec { color = new Color { cur = true }, blur = Calc.Zero, spread = Calc.Zero }; int n = 0; foreach (var w in Split(l[i], ' ')) { if (w == "inset") { o.inset = true; continue; } if (ReadColor(w, out var c)) { o.color = c; continue; } var q = Length(w); if (q == null) return null; if (q.u == U.Num) q = new Calc(U.Px, q.v); switch (n++) { case 0: o.x = q; break; case 1: o.y = q; break; case 2: o.blur = q; break; case 3: o.spread = q; break; default: return null; } } if (n < 2) return null; r[i] = o;
            }
            return r;
        }
        public static TSpec[] Transforms(string s)
        {
            if (s == "none") return new TSpec[0]; var r = new List<TSpec>(); foreach (var w in Pieces(s))
            {
                string a = Inside(w, out string f); if (a == null) return null; var q = Split(a, ','); if (q.Count == 1 && a.IndexOf(' ') > 0 && a.IndexOf('(') < 0) q = Split(a, ' '); Calc C(int i) { if (i >= q.Count) return null; var c = Length(q[i]); return c != null && c.u == U.Num ? new Calc(U.Px, c.v) : c; } double N(int i, double d) { if (i >= q.Count) return d; var c = Length(q[i]); return c == null ? d : c.u == U.Pct ? c.v / 100 : c.Get(default, 0); }
                switch (f)
                {
                    case "translate": case "translate3d": r.Add(new TSpec { op = TOp.Move, a = C(0), b = C(1) ?? Calc.Zero }); break; case "translatex": r.Add(new TSpec { op = TOp.Move, a = C(0), b = Calc.Zero }); break; case "translatey": r.Add(new TSpec { op = TOp.Move, a = Calc.Zero, b = C(0) }); break;
                    case "scale": case "scale3d": r.Add(new TSpec { op = TOp.Scale, m = new[] { N(0, 1), N(1, N(0, 1)) } }); break; case "scalex": r.Add(new TSpec { op = TOp.Scale, m = new[] { N(0, 1), 1.0 } }); break; case "scaley": r.Add(new TSpec { op = TOp.Scale, m = new[] { 1.0, N(0, 1) } }); break;
                    case "rotate": case "rotatez": r.Add(new TSpec { op = TOp.Turn, m = new[] { N(0, 0) } }); break; case "skewx": r.Add(new TSpec { op = TOp.SkewX, m = new[] { N(0, 0) } }); break; case "skewy": r.Add(new TSpec { op = TOp.SkewY, m = new[] { N(0, 0) } }); break;
                    case "matrix": r.Add(new TSpec { op = TOp.Matrix, m = new[] { N(0, 1), N(1, 0), N(2, 0), N(3, 1), N(4, 0), N(5, 0) } }); break; case "translatez": break; default: return null;
                }
                var z = r.Count > 0 ? r[r.Count - 1] : null; if (z != null && z.op == TOp.Move && (z.a == null || z.b == null)) return null;
            }
            return r.ToArray();
        }
        /// <summary>f(...) g(...) apart, also when nothing stands between them.</summary>
        static List<string> Pieces(string s) { var r = new List<string>(); int a = 0, d = 0; for (int i = 0; i < s.Length; i++) { if (s[i] == '(') d++; else if (s[i] == ')' && --d == 0) { r.Add(s.Substring(a, i + 1 - a).Trim(' ', ',', '\n', '\t')); a = i + 1; } } if (a < s.Length && s.Substring(a).Trim().Length > 0) r.Add(s.Substring(a).Trim()); return r; }
        public static object[] Filters(string s)
        {
            if (s == "none") return new object[0]; var r = new List<object>(); foreach (var w in Pieces(s))
            {
                string a = Inside(w, out string f); if (a == null) return null; if (f == "drop-shadow") { var h = Shadows(a); if (h == null) return null; r.Add(h[0]); continue; } double v = 1; var c = a.Trim().Length > 0 ? Length(a.Trim()) : null; if (c != null) v = c.u == U.Pct ? c.v / 100 : c.Get(default, 0); FOp op;
                switch (f) { case "sepia": op = FOp.Sepia; break; case "saturate": op = FOp.Saturate; break; case "hue-rotate": op = FOp.Hue; if (c == null) v = 0; break; case "brightness": op = FOp.Bright; break; case "contrast": op = FOp.Contrast; break; case "grayscale": op = FOp.Gray; break; case "invert": op = FOp.Invert; break; case "opacity": op = FOp.Opacity; break; case "blur": op = FOp.Blur; if (c == null) v = 0; break; default: return null; } r.Add(new Fil { op = op, v = (float)v });
            }
            return r.ToArray();
        }
    }
}
