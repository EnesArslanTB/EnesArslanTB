// Text in JSON form to a tree of plain values (Dict<object>, Arr<object>, double, string, bool, null), from there to typed objects, and back to text.
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text;

namespace Korada
{
    public static class Json
    {
        // ---- text to tree
        /// <summary>Reads a text. Throws a FormatException that names the place when it is damaged.</summary>
        public static object Parse(string text) { var r = new Reader { s = text ?? throw new FormatException("JSON: no text") }; object o = r.Value(0); r.Space(); if (r.i < text.Length) throw r.Bad(); return o; }

        struct Reader
        {
            public string s; public int i;
            public FormatException Bad() => new FormatException(i < s.Length ? "JSON: '" + s[i] + "' at " + i : "JSON: the text ends too early");
            public void Space() { while (i < s.Length) { char c = s[i]; if (c != ' ' && c != '\n' && c != '\r' && c != '\t') return; i++; } }
            bool Next(char c) { Space(); if (i < s.Length && s[i] == c) { i++; return true; } return false; }
            void Need(char c) { if (!Next(c)) throw Bad(); }
            object Word(string w, object v) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) throw Bad(); i += w.Length; return v; }

            public object Value(int depth)
            {
                Space(); if (i >= s.Length || depth > 512) throw Bad();
                switch (s[i])
                {
                    case '{': { i++; var d = new Dict<object>(); if (Next('}')) return d; do { Space(); if (i >= s.Length || s[i] != '"') throw Bad(); string k = Text(); Need(':'); d[k] = Value(depth + 1); } while (Next(',')); Need('}'); return d; }
                    case '[': { i++; var l = new Arr<object>(); if (Next(']')) return l; do l.push(Value(depth + 1)); while (Next(',')); Need(']'); return l; }
                    case '"': return Text();
                    case 't': return Word("true", True);
                    case 'f': return Word("false", False);
                    case 'n': return Word("null", null);
                    default: return Number();
                }
            }

            object Number()
            {
                int a = i, digits = 0, frac = 0; long m = 0; bool neg = false; if (s[i] == '-') { neg = true; i++; } int first = i;
                while (i < s.Length && (uint)(s[i] - '0') < 10) { if (digits < 18) { m = m * 10 + (s[i] - '0'); if (m != 0) digits++; } else digits++; i++; }
                if (i == first || (i > first + 1 && s[first] == '0')) { i = first; throw Bad(); }
                if (i < s.Length && s[i] == '.') { int f = ++i; while (i < s.Length && (uint)(s[i] - '0') < 10) { if (digits < 18) { m = m * 10 + (s[i] - '0'); if (m != 0) digits++; } else digits++; i++; } frac = i - f; if (frac == 0) throw Bad(); }
                bool e = i < s.Length && (s[i] == 'e' || s[i] == 'E'); if (e) { i++; if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++; int f = i; while (i < s.Length && (uint)(s[i] - '0') < 10) i++; if (i == f) throw Bad(); }
                if (!e && m <= 1L << 53 && digits < 18 && frac <= 22) { double v = frac == 0 ? m : m / Ten[frac]; return neg ? -v : v; } // both sides of the division are exact, so the result is the nearest number there is
                return Exact(s.Substring(a, i - a));
            }

            string Text()
            {
                int a = ++i; while (i < s.Length && s[i] != '"' && s[i] != '\\' && s[i] >= ' ') i++; if (i < s.Length && s[i] == '"') return s.Substring(a, i++ - a);
                var o = new StringBuilder(s, a, i - a, Math.Max(16, i - a + 32));
                for (; ; )
                {
                    if (i >= s.Length || s[i] < ' ') throw Bad(); char c = s[i++]; if (c == '"') return o.ToString(); if (c != '\\') { o.Append(c); continue; } if (i >= s.Length) throw Bad();
                    switch (c = s[i++])
                    {
                        case '"': case '\\': case '/': o.Append(c); break;
                        case 'b': o.Append('\b'); break;
                        case 'f': o.Append('\f'); break;
                        case 'n': o.Append('\n'); break;
                        case 'r': o.Append('\r'); break;
                        case 't': o.Append('\t'); break;
                        case 'u': { int v = 0; for (int k = 0; k < 4; k++, i++) { int h = i < s.Length ? Uri.IsHexDigit(s[i]) ? Uri.FromHex(s[i]) : -1 : -1; if (h < 0) throw Bad(); v = v * 16 + h; } o.Append((char)v); break; }
                        default: i--; throw Bad();
                    }
                }
            }
        }
        static readonly object True = true, False = false;
        static readonly double[] Ten = { 1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19, 1e20, 1e21, 1e22 };

        // ---- tree to typed objects
        /// <summary>The public fields of a class. Fields called _0, _1 ... make it a list with fixed places. A field marked [NonSerialized] is left alone.</summary>
        sealed class Shape { public FieldInfo[] all; public Dictionary<string, FieldInfo> byName; public bool list; public ConstructorInfo make; }
        static readonly ConcurrentDictionary<Type, Shape> shapes = new ConcurrentDictionary<Type, Shape>();
        static Shape Of(Type t) => shapes.TryGetValue(t, out var s) ? s : shapes.GetOrAdd(t, MakeShape(t));
        static Shape MakeShape(Type t)
        {
            var l = new List<FieldInfo>(); foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) if (!f.IsNotSerialized && !typeof(Delegate).IsAssignableFrom(f.FieldType)) l.Add(f);
            var s = new Shape { all = l.ToArray(), byName = new Dictionary<string, FieldInfo>(l.Count), list = l.Count > 0, make = t.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null) };
            foreach (var f in l) { s.byName[f.Name] = f; if (f.Name.Length < 2 || f.Name[0] != '_' || !char.IsDigit(f.Name[1])) s.list = false; } if (s.list) Array.Sort(s.all, (a, b) => int.Parse(a.Name.Substring(1)) - int.Parse(b.Name.Substring(1))); return s;
        }

        /// <summary>Makes a typed object of a tree. Names the class does not have are skipped, fields the tree does not have keep what the class gave them.</summary>
        public static T To<T>(object tree) => (T)To(typeof(T), tree);
        public static object To(Type t, object v)
        {
            if (t == typeof(object)) return v; if (v == null) return t.IsValueType ? Activator.CreateInstance(t) : null; if (t.IsInstanceOfType(v)) return v; // plain values, or a part of the tree as it is
            var u = Nullable.GetUnderlyingType(t); if (u != null) return To(u, v);
            if (t.IsPrimitive) { double d = v is double x ? x : v is bool b ? (b ? 1 : 0) : throw Wrong(t, v); if (t == typeof(bool)) return JS.T(d); if (t == typeof(double)) return d; if (t == typeof(float)) return (float)d; return Convert.ChangeType(Math.Truncate(d), t, CultureInfo.InvariantCulture); }
            if (t == typeof(string)) return v is double n0 ? Num(n0) : v is bool ? JS.Str(v) : throw Wrong(t, v);
            if (v is Arr<object> l)
            {
                if (t.IsArray)
                {
                    var e = t.GetElementType(); int n = l.length; if (e == typeof(double)) { var q = new double[n]; for (int i = 0; i < n; i++) q[i] = l.a[i] is double d ? d : (double)To(e, l.a[i]); return q; } if (e == typeof(float)) { var q = new float[n]; for (int i = 0; i < n; i++) q[i] = l.a[i] is double d ? (float)d : (float)To(e, l.a[i]); return q; }
                    var r = Array.CreateInstance(e, n); for (int i = 0; i < n; i++) r.SetValue(In(e, l.a[i], i), i); return r;
                }
                if (typeof(IArr).IsAssignableFrom(t)) { var r = (IArr)Activator.CreateInstance(t); if (r is Arr<double> q) { q.length = l.length; for (int i = 0; i < l.length; i++) q.a[i] = l.a[i] is double d ? d : (double)To(typeof(double), l.a[i]); return r; } var e = r.ElemType; for (int i = 0; i < l.length; i++) r.AddObj(In(e, l.a[i], i)); return r; }
                var s = Of(t); if (!s.list) throw Wrong(t, v); object o = Make(t, s); for (int i = 0; i < s.all.Length && i < l.length; i++) s.all[i].SetValue(o, In(s.all[i].FieldType, l.a[i], i)); return o;
            }
            if (v is Dict<object> m)
            {
                if (typeof(IDictObj).IsAssignableFrom(t)) { var r = (IDictObj)Activator.CreateInstance(t); var e = r.ElemType; foreach (var p in m) r.SetObj(p._0, In(e, p._1, p._0)); return r; }
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(JMap<,>)) { var a = t.GetGenericArguments(); var r = Activator.CreateInstance(t); var set = t.GetMethod("set"); foreach (var p in m) set.Invoke(r, new[] { a[0] == typeof(string) ? p._0 : To(a[0], JS.Num(p._0)), In(a[1], p._1, p._0) }); return r; }
                if (t.IsArray || typeof(IArr).IsAssignableFrom(t) || typeof(Delegate).IsAssignableFrom(t)) throw Wrong(t, v);
                var s = Of(t); object o = Make(t, s); foreach (var p in m) if (s.byName.TryGetValue(p._0, out var f)) f.SetValue(o, In(f.FieldType, p._1, p._0)); return o;
            }
            throw Wrong(t, v);
        }
        static object Make(Type t, Shape s) => t.IsValueType ? Activator.CreateInstance(t) : s.make != null ? s.make.Invoke(null) : throw new FormatException("JSON: " + t.Name + " has no constructor without parameters");
        static object In(Type t, object v, object at) { if (v is double && t == typeof(double)) return v; try { return To(t, v); } catch (FormatException e) { throw new FormatException(at + (e.Message.StartsWith("JSON", StringComparison.Ordinal) ? ": " : ".") + e.Message); } } // the way to the wrong value: "rigs.wolf.par.3: JSON: ..."
        static FormatException Wrong(Type t, object v) => new FormatException("JSON: " + (v is Dict<object> ? "an object" : v is Arr<object> ? "a list" : v is string s ? "the text \"" + s + "\"" : JS.Str(v)) + " where " + t.Name + " is needed");

        // ---- to text
        /// <summary>The same text as JSON.stringify. Works for trees and for typed objects; fields that are null are left out.</summary>
        public static string Text(object o) { var b = new StringBuilder(); Write(b, o, 0); return b.ToString(); }

        static void Write(StringBuilder b, object o, int depth)
        {
            if (depth > 512) throw new InvalidOperationException("JSON: a thing that contains itself");
            switch (o)
            {
                case null: b.Append("null"); return;
                case string s: Quote(b, s); return;
                case double d: Num(b, d); return;
                case bool k: b.Append(k ? "true" : "false"); return;
                case float f: Num(b, f); return;
                case char c: Quote(b, c.ToString()); return;
                case IConvertible n: Num(b, n.ToDouble(CultureInfo.InvariantCulture)); return; // the whole numbers
                case Delegate _: b.Append("null"); return;
                case IArr l: { b.Append('['); for (int i = 0; i < l.Count; i++) { if (i > 0) b.Append(','); Write(b, l.GetAt(i), depth + 1); } b.Append(']'); return; }
                case IDictObj m: { b.Append('{'); bool any = false; foreach (var k in m.Keys()) { var v = m.GetObj(k); if (v is Delegate) continue; if (any) b.Append(','); any = true; Quote(b, k); b.Append(':'); Write(b, v, depth + 1); } b.Append('}'); return; }
            }
            var t = o.GetType(); if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(JMap<,>))
            {
                bool any = false; b.Append('{'); foreach (object p in (IEnumerable)o) { var q = Of(p.GetType()).all; if (any) b.Append(','); any = true; Quote(b, JS.Str(q[0].GetValue(p))); b.Append(':'); Write(b, q[1].GetValue(p), depth + 1); } b.Append('}'); return;
            }
            if (o is IEnumerable e) { bool any = false; b.Append('['); foreach (object x in e) { if (any) b.Append(','); any = true; Write(b, x, depth + 1); } b.Append(']'); return; }
            var h = Of(t); bool some = false; b.Append(h.list ? '[' : '{');
            foreach (var f in h.all) { var v = f.GetValue(o); if (v == null && !h.list) continue; if (some) b.Append(','); some = true; if (!h.list) { Quote(b, f.Name); b.Append(':'); } Write(b, v, depth + 1); }
            b.Append(h.list ? ']' : '}');
        }

        static void Num(StringBuilder b, double d) { if (double.IsNaN(d) || double.IsInfinity(d)) b.Append("null"); else b.Append(Num(d)); }

        /// <summary>A number the way JavaScript writes it: the fewest digits that give the same number again. The runtime's own functions are not exact everywhere.</summary>
        public static string Num(double x)
        {
            if (x == Math.Floor(x) && Math.Abs(x) < 1e15) return ((long)x).ToString(CultureInfo.InvariantCulture); if (double.IsNaN(x)) return "NaN"; if (double.IsInfinity(x)) return x > 0 ? "Infinity" : "-Infinity";
            string sign = x < 0 ? "-" : "", d = null; int n = 0; x = Math.Abs(x); for (int i = 1; i < 13 && d == null; i++) { double y = Math.Round(x * Ten[i]); if (y > 1e15) break; if (y / Ten[i] == x) { d = ((long)y).ToString(CultureInfo.InvariantCulture); n = d.Length - i; } } // a short decimal
            if (d == null) d = Digits(x, out n); int k = d.Length; if (n > 21 || n <= -6) return sign + d[0] + (k > 1 ? "." + d.Substring(1) : "") + "e" + (n > 0 ? "+" : "-") + Math.Abs(n - 1).ToString(CultureInfo.InvariantCulture);
            return sign + (n <= 0 ? "0." + new string('0', -n) + d : k <= n ? d + new string('0', n - k) : d.Substring(0, n) + "." + d.Substring(n));
        }
        static string Digits(double x, out int n) // fewest digits by whole number arithmetic; the value is 0.d1d2d3... * 10^n
        {
            long bits = BitConverter.DoubleToInt64Bits(x), f = bits & (1L << 52) - 1; int e = (int)(bits >> 52); if (e == 0) e = 1; else f |= 1L << 52; bool edge = f == 1L << 52 && e > 1, even = (f & 1) == 0; e -= 1075;
            BigInteger r = f, s = edge ? 4 : 2, up = edge ? 2 : 1, dn = 1; r *= s; if (e > 0) { r <<= e; up <<= e; dn <<= e; } else s <<= -e; n = (int)Math.Ceiling(Math.Log10(x) - 1e-10); var t = BigInteger.Pow(10, Math.Abs(n)); if (n >= 0) s *= t; else { r *= t; up *= t; dn *= t; }
            if (even ? r + up >= s : r + up > s) n++; else { r *= 10; up *= 10; dn *= 10; } var o = new StringBuilder(); for (; ; r *= 10, up *= 10, dn *= 10) { int d = (int)BigInteger.DivRem(r, s, out r); bool lo = even ? r <= dn : r < dn, hi = even ? r + up >= s : r + up > s; if (lo || hi) { if (lo && hi ? r * 2 > s || (r * 2 == s && (d & 1) != 0) : hi) d++; return o.Append((char)('0' + d)).ToString(); } o.Append((char)('0' + d)); }
        }
        static double Exact(string s) // the nearest number to a text of any length
        {
            int i = s[0] == '-' ? 1 : 0, e = 0; bool neg = i == 1; var d = new StringBuilder(); bool dot = false; for (; i < s.Length && s[i] != 'e' && s[i] != 'E'; i++) if (s[i] == '.') dot = true; else { if (d.Length > 0 || s[i] != '0') d.Append(s[i]); if (dot) e--; }
            if (d.Length == 0) return neg ? -0.0 : 0; if (i < s.Length) e = (int)Math.Max(-99999, Math.Min(99999, e + (long)double.Parse(s.Substring(i + 1), NumberStyles.Float, CultureInfo.InvariantCulture))); if (d.Length + e > 310) return neg ? double.NegativeInfinity : double.PositiveInfinity; if (d.Length + e < -330) return neg ? -0.0 : 0;
            BigInteger a = BigInteger.Parse(d.ToString(), CultureInfo.InvariantCulture), b = BigInteger.Pow(10, Math.Abs(e)); if (e >= 0) { a *= b; b = 1; } int sh = 57 - (int)(BigInteger.Log(a, 2) - BigInteger.Log(b, 2)); if (sh > 0) a <<= sh; else b <<= -sh;
            ulong q = (ulong)BigInteger.DivRem(a, b, out var rest) << 1; if (!rest.IsZero) q |= 1; int len = 0; while (len < 64 && q >> len != 0) len++; int drop = len - Math.Max(0, Math.Min(53, len - sh + 1073)); ulong keep = q >> drop, cut = q & (1UL << drop) - 1, half = 1UL << drop - 1; if (cut > half || (cut == half && (keep & 1) != 0)) keep++; // 53 digits, fewer for the smallest numbers
            int p = drop - sh - 1; double v = keep; for (; p < -1000; p += 500) v *= Two(-500); for (; p > 1000; p -= 500) v *= Two(500); v *= Two(p); return neg ? -v : v;
        }
        static double Two(int p) => BitConverter.Int64BitsToDouble((long)(p + 1023) << 52);

        static void Quote(StringBuilder b, string s)
        {
            b.Append('"'); for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\b': b.Append("\\b"); break;
                    case '\f': b.Append("\\f"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default: if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { b.Append(c).Append(s[++i]); } else if (c < ' ' || char.IsSurrogate(c)) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); break;
                }
            }
            b.Append('"');
        }
    }
}
