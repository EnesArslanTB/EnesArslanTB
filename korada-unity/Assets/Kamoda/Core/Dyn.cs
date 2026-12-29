// Helpers for places where the kind of a value is only known while the game runs, and small shorthands the rules use everywhere.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Korada
{
    /// <summary>A small thing with named values. They can also be reached by their name as a text.</summary>
    public abstract class Rec
    {
        static readonly Dictionary<Type, Dictionary<string, FieldInfo>> all = new Dictionary<Type, Dictionary<string, FieldInfo>>();
        internal static Dictionary<string, FieldInfo> Fields(Type t) { lock (all) { if (all.TryGetValue(t, out var d)) return d; d = new Dictionary<string, FieldInfo>(); foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) d[f.Name] = f; return all[t] = d; } }
        public object this[string k] { get => k != null && Fields(GetType()).TryGetValue(k, out var f) ? f.GetValue(this) : null; set { if (Fields(GetType()).TryGetValue(k, out var f)) f.SetValue(this, JS.Change(value, f.FieldType)); } }
        public Rec Clone() => (Rec)MemberwiseClone();
    }

    /// <summary>A search pattern.</summary>
    public sealed class Re
    {
        public readonly Regex r; public readonly bool all; public string source;
        public Re(string pattern, string flags) { source = pattern; var o = RegexOptions.CultureInvariant; if (flags != null) { if (flags.IndexOf('i') >= 0) o |= RegexOptions.IgnoreCase; if (flags.IndexOf('m') >= 0) o |= RegexOptions.Multiline; if (flags.IndexOf('s') >= 0) o |= RegexOptions.Singleline; all = flags.IndexOf('g') >= 0; } r = new Regex(pattern.Replace("\\d", "[0-9]"), o); }
        public bool test(string s) => s != null && r.IsMatch(s);
        public string[] exec(string s) { var m = r.Match(s ?? "undefined"); if (!m.Success) return null; var l = new string[m.Groups.Count]; for (int i = 0; i < l.Length; i++) l[i] = m.Groups[i].Success ? m.Groups[i].Value : null; return l; }
    }

    public static class ReExt
    {
        public static string replace(this string s, Re p, string b) => p.r.Replace(s, b.Replace("$&", "$0"), p.all ? -1 : 1);
        public static string replaceAll(this string s, Re p, string b) => p.r.Replace(s, b.Replace("$&", "$0"));
        public static string replace(this string s, Re p, Func<string, string> f) => p.r.Replace(s, m => f(m.Value), p.all ? -1 : 1);
        static string G(Match m, int i) => m.Groups[i].Success ? m.Groups[i].Value : null;
        public static string replace(this string s, Re p, Func<string, string, string> f) => p.r.Replace(s, m => f(m.Value, G(m, 1)), p.all ? -1 : 1);
        public static string replace(this string s, Re p, Func<string, string, string, string> f) => p.r.Replace(s, m => f(m.Value, G(m, 1), G(m, 2)), p.all ? -1 : 1);
        public static string[] split(this string s, Re p) => p.r.Split(s);
        public static int search(this string s, Re p) { var m = p.r.Match(s); return m.Success ? m.Index : -1; }
        public static string[] match(this string s, Re p) { if (!p.all) return p.exec(s); var l = new List<string>(); foreach (Match m in p.r.Matches(s)) l.Add(m.Value); return l.Count == 0 ? null : l.ToArray(); }
    }

    public static partial class JS
    {
        const MethodImplOptions In = MethodImplOptions.AggressiveInlining;

        // ---- reading a place of a list; outside of the list there is nothing
        [MethodImpl(In)] public static T At<T>(T[] a, int i) => (uint)i < (uint)a.Length ? a[i] : default;
        [MethodImpl(In)] public static T At<T>(T[] a, double i) { int k = (int)i; return (uint)k < (uint)a.Length ? a[k] : default; }
        [MethodImpl(In)] public static T At<T>(Arr<T> a, int i) => a[i];
        [MethodImpl(In)] public static T At<T>(Arr<T> a, double i) => a[(int)i];
        public static string At(string s, int i) => (uint)i < (uint)s.Length ? Letter(s[i]) : null;
        public static string At(string s, double i) => At(s, (int)i);
        public static object At(ITup a, double i) => a.At((int)i);
        public static object At(object a, double i) => Idx(a, i);
        public static T? AtQ<T>(T[] a, double i) where T : struct { int k = (int)i; return (uint)k < (uint)a.Length ? a[k] : (T?)null; }
        public static T? AtQ<T>(Arr<T> a, double i) where T : struct { int k = (int)i; return (uint)k < (uint)a.length ? a[k] : (T?)null; }
        static readonly string[] letters = MakeLetters(); static string[] MakeLetters() { var l = new string[384]; for (int i = 0; i < l.Length; i++) l[i] = ((char)i).ToString(); return l; }
        static string Letter(char c) => c < letters.Length ? letters[c] : c.ToString();
        public static V Get<V>(Dict<V> d, string k) => d == null || k == null ? default : d.get(k);
        public static V? GetQ<V>(Dict<V> d, string k) where V : struct => d != null && k != null && d.TryGet(k, out V v) ? v : (V?)null;
        public static V? GetQ<K, V>(JMap<K, V> d, K k) where V : struct => d != null && d.TryGet(k, out V v) ? v : (V?)null;
        public static V GetIn<K, V>(JMap<K, V> d, K k) => d == null ? default : d.get(k);
        public static object Get(object o, object k) => Idx(o, k);
        public static object Idx(object o, object k)
        {
            if (o == null || k == null) return null; if (o is IDictObj d) return d.GetObj(Text(k)); if (o is Rec r) return r[Text(k)]; if (o is string s) return At(s, To<double>(k));
            if (k is string n && n == "length") return (double)Count(o); if (o is Array || o is IArr || o is ITup) { int i = (int)To<double>(k), c = Count(o); return (uint)i < (uint)c ? ElAt(o, i) : null; }
            var t = o.GetType(); string m = Text(k); var f = t.GetField(m); if (f != null) return f.GetValue(o); var p = t.GetProperty(m, Type.EmptyTypes); return p?.GetValue(o);
        }
        public static void Set(object o, object k, object v)
        {
            if (o is IDictObj d) { d.SetObj(Text(k), Change(v, d.ElemType)); return; } if (o is Rec r) { r[Text(k)] = v; return; } if (o is Array a) { a.SetValue(Change(v, a.GetType().GetElementType()), (int)To<double>(k)); return; } if (o is ITup u) { u.Put((int)To<double>(k), v); return; }
            var t = o.GetType(); string m = Text(k); var f = t.GetField(m); if (f != null) { f.SetValue(o, Change(v, f.FieldType)); return; } var p = t.GetProperty(m); if (p != null && p.CanWrite) { p.SetValue(o, Change(v, p.PropertyType)); return; } throw new InvalidOperationException(t.Name + " has no " + m);
        }
        public static bool Has(object o, string k) => o is IDictObj d ? Array.IndexOf(d.Keys(), k) >= 0 : Idx(o, k) != null;
        static int Count(object o) => o is Array a ? a.Length : o is IArr l ? l.Count : o is ITup t ? t.length : o is string s ? s.Length : 0;
        static object ElAt(object o, int i) => o is Array a ? a.GetValue(i) : o is IArr l ? l.GetAt(i) : ((ITup)o).At(i);

        // ---- shorthands
        [MethodImpl(In)] public static double Sq(double x) => x * x;
        [MethodImpl(In)] public static T Let<T>(T v, out T t) { t = v; return v; }
        public static T Do<T>(T o, Action<T> f) { f(o); return o; }
        public static object Seq(params object[] l) => l.Length == 0 ? null : l[l.Length - 1];
        public static bool No(params object[] l) => false;
        /// <summary>The number itself, or all numbers of a list.</summary>
        public static double[] Flat(object o) => o == null ? new double[0] : IsList(o) ? List<double>(o) : new[] { To<double>(o) };
        public static float[] FlatF(double[][] l) => F32(Cat(l));
        public static string[] Strs(string[] l) => l;
        public static Dict<string> Defs(Dict<string> d) => d == null ? new Dict<string>() : d.copy();
        public static Re Rx(string p, string f = "") => new Re(p, f);
        public static readonly Rng rnd = new Rng((Func<double>)Random);
        public static bool T(object o) { switch (o) { case null: return false; case bool b: return b; case double d: return T(d); case string s: return s.Length > 0; case int i: return i != 0; case float f: return f != 0; default: return true; } }
        public static bool IsFinite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);
        public static bool IsFinite(double? x) => x.HasValue && IsFinite(x.Value);
        public static bool IsFinite(object x) => x is double d ? IsFinite(d) : x is int;
        public static bool IsList(object o) => o is Array || o is IArr || o is ITup;
        public static string TypeOf(object o) { switch (o) { case null: return "undefined"; case string _: return "string"; case bool _: return "boolean"; case double _: case int _: case float _: return "number"; case Delegate _: return "function"; default: return "object"; } }
        /// <summary>The same value, also when one of them is a number of another kind.</summary>
        public static bool Is(object a, object b) { if (ReferenceEquals(a, b)) return true; if (a == null || b == null) return false; if (a is string || a is bool) return a.Equals(b); if (a is ValueType && b is ValueType && !(b is bool)) return Convert.ToDouble(a) == Convert.ToDouble(b); return false; }
        static readonly CompareInfo order = Tr().CompareInfo; static CultureInfo Tr() { try { return new CultureInfo("tr-TR"); } catch { return CultureInfo.InvariantCulture; } }
        public static double Cmp(string a, string b) => order.Compare(a, b);
        public static string Text(object o) => o == null ? null : Str(o);
        public static string Radix(double x, double r) { long n = (long)Math.Floor(Math.Abs(x)); string s = ""; do { int d = (int)(n % (long)r); s = (char)(d < 10 ? '0' + d : 'a' + d - 10) + s; n /= (long)r; } while (n > 0); return x < 0 ? "-" + s : s; }
        public static string Locale(double x) => Math.Round(x, 3).ToString("#,0.###", Tr());
        public static string[] Chars(string s) { var l = new List<string>(s.Length); for (int i = 0; i < s.Length; i++) if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length) { l.Add(s.Substring(i, 2)); i++; } else l.Add(Letter(s[i])); return l.ToArray(); }
        public static double[] Range(double n) { var r = new double[(int)n]; for (int i = 0; i < r.Length; i++) r[i] = i; return r; }
        public static T[] From<T>(int n, Func<int, T> f) { var r = new T[n]; for (int i = 0; i < r.Length; i++) r[i] = f(i); return r; }
        public static IEnumerable<T> Some<T>(IEnumerable<T> l) => l ?? new T[0];

        // ---- copies and changes of kind
        public static T Copy<T>(T o) where T : class { switch (o) { case null: return null; case Rec r: return (T)(object)r.Clone(); case ITup t: return (T)t.Clone(); case Array a: return (T)a.Clone(); case IDictObj d: { var n = (IDictObj)Activator.CreateInstance(o.GetType()); foreach (var k in d.Keys()) n.SetObj(k, d.GetObj(k)); return (T)n; } default: return (T)Change(List<object>(o), o.GetType()); } }
        public static Arr<T> L<T>(T[] a) => a == null ? null : new Arr<T>(a);
        public static T[] Sure<T>(T?[] a) where T : struct { if (a == null) return null; var r = new T[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i].GetValueOrDefault(); return r; }
        public static T?[] Maybe<T>(T[] a) where T : struct { if (a == null) return null; var r = new T?[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(float[] a) => a;
        public static float[] F32(double[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = (float)a[i]; return r; }
        public static float[] F32(byte[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(sbyte[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(short[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(ushort[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(int[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(uint[] a) { if (a == null) return null; var r = new float[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static float[] F32(Arr<double> a) { if (a == null) return null; var r = new float[a.length]; for (int i = 0; i < r.Length; i++) r[i] = (float)a.a[i]; return r; }
        public static double[] F64(float[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(double[] a) => a;
        public static double[] F64(byte[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(sbyte[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(short[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(ushort[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(int[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(uint[] a) { if (a == null) return null; var r = new double[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = a[i]; return r; }
        public static double[] F64(Arr<double> a) { if (a == null) return null; var r = new double[a.length]; for (int i = 0; i < r.Length; i++) r[i] = a.a[i]; return r; }
        public static byte[] U8(float[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)I32(a[i])); return r; }
        public static byte[] U8(double[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)I32(a[i])); return r; }
        public static byte[] U8(byte[] a) => a;
        public static byte[] U8(sbyte[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)a[i]); return r; }
        public static byte[] U8(short[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)a[i]); return r; }
        public static byte[] U8(ushort[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)a[i]); return r; }
        public static byte[] U8(int[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)a[i]); return r; }
        public static byte[] U8(uint[] a) { if (a == null) return null; var r = new byte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)a[i]); return r; }
        public static byte[] U8(Arr<double> a) { if (a == null) return null; var r = new byte[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((byte)I32(a.a[i])); return r; }
        public static ushort[] U16(float[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)I32(a[i])); return r; }
        public static ushort[] U16(double[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)I32(a[i])); return r; }
        public static ushort[] U16(byte[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)a[i]); return r; }
        public static ushort[] U16(sbyte[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)a[i]); return r; }
        public static ushort[] U16(short[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)a[i]); return r; }
        public static ushort[] U16(ushort[] a) => a;
        public static ushort[] U16(int[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)a[i]); return r; }
        public static ushort[] U16(uint[] a) { if (a == null) return null; var r = new ushort[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)a[i]); return r; }
        public static ushort[] U16(Arr<double> a) { if (a == null) return null; var r = new ushort[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((ushort)I32(a.a[i])); return r; }
        public static uint[] U32(float[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)I32(a[i])); return r; }
        public static uint[] U32(double[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)I32(a[i])); return r; }
        public static uint[] U32(byte[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)a[i]); return r; }
        public static uint[] U32(sbyte[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)a[i]); return r; }
        public static uint[] U32(short[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)a[i]); return r; }
        public static uint[] U32(ushort[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)a[i]); return r; }
        public static uint[] U32(int[] a) { if (a == null) return null; var r = new uint[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)a[i]); return r; }
        public static uint[] U32(uint[] a) => a;
        public static uint[] U32(Arr<double> a) { if (a == null) return null; var r = new uint[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((uint)I32(a.a[i])); return r; }
        public static sbyte[] I8(float[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)I32(a[i])); return r; }
        public static sbyte[] I8(double[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)I32(a[i])); return r; }
        public static sbyte[] I8(byte[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)a[i]); return r; }
        public static sbyte[] I8(sbyte[] a) => a;
        public static sbyte[] I8(short[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)a[i]); return r; }
        public static sbyte[] I8(ushort[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)a[i]); return r; }
        public static sbyte[] I8(int[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)a[i]); return r; }
        public static sbyte[] I8(uint[] a) { if (a == null) return null; var r = new sbyte[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)a[i]); return r; }
        public static sbyte[] I8(Arr<double> a) { if (a == null) return null; var r = new sbyte[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((sbyte)I32(a.a[i])); return r; }
        public static short[] I16(float[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)I32(a[i])); return r; }
        public static short[] I16(double[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)I32(a[i])); return r; }
        public static short[] I16(byte[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)a[i]); return r; }
        public static short[] I16(sbyte[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)a[i]); return r; }
        public static short[] I16(short[] a) => a;
        public static short[] I16(ushort[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)a[i]); return r; }
        public static short[] I16(int[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)a[i]); return r; }
        public static short[] I16(uint[] a) { if (a == null) return null; var r = new short[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)a[i]); return r; }
        public static short[] I16(Arr<double> a) { if (a == null) return null; var r = new short[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((short)I32(a.a[i])); return r; }
        public static int[] I4(float[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)I32(a[i])); return r; }
        public static int[] I4(double[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)I32(a[i])); return r; }
        public static int[] I4(byte[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)a[i]); return r; }
        public static int[] I4(sbyte[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)a[i]); return r; }
        public static int[] I4(short[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)a[i]); return r; }
        public static int[] I4(ushort[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)a[i]); return r; }
        public static int[] I4(int[] a) => a;
        public static int[] I4(uint[] a) { if (a == null) return null; var r = new int[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)a[i]); return r; }
        public static int[] I4(Arr<double> a) { if (a == null) return null; var r = new int[a.length]; for (int i = 0; i < r.Length; i++) r[i] = unchecked((int)I32(a.a[i])); return r; }
        public static T[] List<T>(object o) { if (o is T[] t) return t; int n = Count(o); var r = new T[n]; for (int i = 0; i < n; i++) r[i] = To<T>(ElAt(o, i)); return r; }
        public static T To<T>(object o) { if (o is T t) return t; if (o == null) return default; return Change(o, typeof(T)) is T q ? q : default; }
        internal static object Change(object o, Type t)
        {
            if (o == null) return null; t = Nullable.GetUnderlyingType(t) ?? t; if (t.IsInstanceOfType(o)) return o; if (t == typeof(string)) return Str(o); if (t == typeof(bool)) return T(o);
            if (t.IsPrimitive) { double d = o is string s ? Num(s) : o is bool b ? (b ? 1 : 0) : o is IConvertible ? Convert.ToDouble(o, CultureInfo.InvariantCulture) : double.NaN; if (t == typeof(double)) return d; if (t == typeof(float)) return (float)d; int i = I32(d); if (t == typeof(int)) return i; if (t == typeof(uint)) return unchecked((uint)i); if (t == typeof(byte)) return unchecked((byte)i); if (t == typeof(sbyte)) return unchecked((sbyte)i); if (t == typeof(short)) return unchecked((short)i); if (t == typeof(ushort)) return unchecked((ushort)i); return null; }
            if (t == typeof(Say)) return o is Func<string> g ? new Say(g) : new Say(Str(o)); if (t.IsArray) { if (!IsList(o)) return null; int n = Count(o); var e = t.GetElementType(); var r = Array.CreateInstance(e, n); for (int i = 0; i < n; i++) { var x = Change(ElAt(o, i), e); if (x != null) r.SetValue(x, i); } return r; }
            if (typeof(IArr).IsAssignableFrom(t)) { if (!IsList(o)) return null; var r = (IArr)Activator.CreateInstance(t); int n = Count(o); for (int i = 0; i < n; i++) r.AddObj(Change(ElAt(o, i), r.ElemType)); return r; }
            if (typeof(ITup).IsAssignableFrom(t)) { if (!IsList(o)) return null; var r = (ITup)Activator.CreateInstance(t); int n = Math.Min(r.length, Count(o)); for (int i = 0; i < n; i++) r.Put(i, ElAt(o, i)); return r; }
            if (typeof(IDictObj).IsAssignableFrom(t)) { var r = (IDictObj)Activator.CreateInstance(t); foreach (var k in Keys(o)) r.SetObj(k, Change(Idx(o, k), r.ElemType)); return r; }
            if (typeof(Rec).IsAssignableFrom(t)) { if (!(o is Rec || o is IDictObj)) return null; var r = (Rec)Activator.CreateInstance(t); var f = Rec.Fields(t); foreach (var k in Keys(o)) if (f.ContainsKey(k)) r[k] = Idx(o, k); return r; } return null;
        }
        public static string[] Keys(object o) { if (o is IDictObj d) return d.Keys(); if (o == null) return new string[0]; var l = new List<string>(); if (IsList(o)) { for (int i = 0; i < Count(o); i++) l.Add(Str(i)); } else foreach (var f in Rec.Fields(o.GetType())) if (f.Value.GetValue(o) != null) l.Add(f.Key); return l.ToArray(); }
        public static object[] Values(object o) => Keys(o).map(k => Idx(o, k));
        public static void Assign(object o, object from) { foreach (var k in Keys(from)) Set(o, k, Idx(from, k)); }
        public static object Call(object f, params object[] a)
        {
            if (f is Delegate d) { var p = d.Method.GetParameters(); int skip = p.Length - d.GetType().GetMethod("Invoke").GetParameters().Length; var q = d.GetType().GetMethod("Invoke").GetParameters(); var v = new object[q.Length]; for (int i = 0; i < v.Length; i++) v[i] = i < a.Length ? Change(a[i], q[i].ParameterType) : null; return d.DynamicInvoke(v); }
            throw new InvalidOperationException("not a function: " + (f == null ? "nothing" : f.GetType().Name));
        }

        // ---- rows of [name, value]
        public static Tup<K, V>[] Rows<K, V>(JMap<K, V> m) { var r = new Arr<Tup<K, V>>(); if (m is IDictObj d) { foreach (var k in d.Keys()) r.push(new Tup<K, V>((K)(object)k, m.get((K)(object)k))); } else foreach (var p in m) r.push(new Tup<K, V>(p._0, p._1)); return r.arr(); }
        public static Tup<string, object>[] Rows(object o) => Keys(o).map(k => new Tup<string, object>(k, Idx(o, k)));
        public static T[][] Pairs<T>(JMap<T, T> m) { var r = new Arr<T[]>(); foreach (var p in m) r.push(new[] { p._0, p._1 }); return r.arr(); }
        public static Dict<V> DictOf<V>(Tup<string, V>[] l) { var d = new Dict<V>(); foreach (var x in l) d.set(x._0, x._1); return d; }
        public static Dict<V> DictOf<V>(V[][] l) { var d = new Dict<V>(); foreach (var x in l) d.set(Str((object)x[0]), x[1]); return d; }
        public static Dict<V> DictOf<V>(object l) { var d = new Dict<V>(); for (int i = 0, n = Count(l); i < n; i++) { var x = ElAt(l, i); d.set(Str(Idx(x, 0.0)), To<V>(Idx(x, 1.0))); } return d; }
        public static JMap<K, V> MapOf<K, V>(Tup<K, V>[] l) { var d = new JMap<K, V>(); foreach (var x in l) d.set(x._0, x._1); return d; }
        public static JMap<K, K> MapOf<K>(K[][] l) { var d = new JMap<K, K>(); foreach (var x in l) d.set(x[0], x[1]); return d; }
    }
}
