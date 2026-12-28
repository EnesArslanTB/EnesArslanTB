// Lists, dictionaries, text and number helpers with the exact behaviour the game's rules were written for.
// Lists grow by themselves, reading past the end gives the default value, dictionaries keep the order in which things were added.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Korada
{
    public interface IArr { int Count { get; } object GetAt(int i); void AddObj(object o); Type ElemType { get; } }

    /// <summary>A growing list.</summary>
    public sealed class Arr<T> : IEnumerable<T>, IArr
    {
        static readonly T[] None = new T[0];
        public T[] a; int n;
        public Arr() { a = None; }
        public Arr(params T[] items) { a = items ?? None; n = a.Length; } // takes the array over, no copy
        public Arr(IEnumerable<T> src) { a = None; foreach (var x in src) push(x); }
        public static Arr<T> Of(int len) { var r = new Arr<T>(); if (len > 0) { r.a = new T[len]; r.n = len; } return r; }

        public int length { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => n; set { if (value > a.Length) Grow(value); if (value < n) Array.Clear(a, value, n - value); n = value; } }
        public int Count => n;
        public object GetAt(int i) => a[i];
        public void AddObj(object o) => push((T)o);
        public Type ElemType => typeof(T);
        void Grow(int want) { int c = a.Length < 4 ? 4 : a.Length * 2; if (c < want) c = want; var b = new T[c]; Array.Copy(a, b, n); a = b; }
        public T this[int i]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => (uint)i < (uint)n ? a[i] : default;
            set { if ((uint)i < (uint)n) { a[i] = value; return; } if (i < 0) return; if (i >= a.Length) Grow(i + 1); n = i + 1; a[i] = value; }
        }
        public T this[double i] { get => this[(int)i]; set => this[(int)i] = value; }

        public void Add(T x) => push(x); // for collection initialisers
        public int push(T x) { if (n == a.Length) Grow(n + 1); a[n++] = x; return n; }
        public int push(T x, T y) { push(x); return push(y); }
        public int push(T x, T y, T z) { push(x); push(y); return push(z); }
        public int push(T x, T y, T z, T w) { push(x); push(y); push(z); return push(w); }
        public int push(params T[] l) { if (n + l.Length > a.Length) Grow(n + l.Length); Array.Copy(l, 0, a, n, l.Length); n += l.Length; return n; }
        public int push(Arr<T> l) { int m = l.n; if (n + m > a.Length) Grow(n + m); Array.Copy(l.a, 0, a, n, m); n += m; return n; }
        public T pop() { if (n == 0) return default; var x = a[--n]; a[n] = default; return x; }
        public T shift() { if (n == 0) return default; var x = a[0]; n--; Array.Copy(a, 1, a, 0, n); a[n] = default; return x; }
        public int putFirst(params T[] l) { splice(0, 0, l); return n; }
        public int unshift(T x) { if (n == a.Length) Grow(n + 1); Array.Copy(a, 0, a, 1, n); a[0] = x; return ++n; }
        public T[] splice(double at, double del = 1e9, params T[] ins)
        {
            int s = (int)at; if (s < 0) s = Math.Max(0, n + s); if (s > n) s = n; int d = (int)Math.Max(0, Math.Min(del, n - s)); var cut = new T[d]; Array.Copy(a, s, cut, 0, d); int k = ins?.Length ?? 0, m = n - d + k; if (m > a.Length) Grow(m);
            Array.Copy(a, s + d, a, s + k, n - s - d); if (k > 0) Array.Copy(ins, 0, a, s, k); if (m < n) Array.Clear(a, m, n - m); n = m; return cut;
        }
        public void clear() { Array.Clear(a, 0, n); n = 0; }
        public T[] arr() { var r = new T[n]; Array.Copy(a, r, n); return r; }

        public Arr<T> sort(Func<T, T, double> f) { JS.Sort(a, n, f); return this; }
        public Arr<T> sort() { JS.Sort(a, n, JS.TextOrder<T>); return this; }
        public Arr<T> reverse() { Array.Reverse(a, 0, n); return this; }
        public Arr<T> fill(T x) { for (int i = 0; i < n; i++) a[i] = x; return this; }

        public U[] map<U>(Func<T, U> f) { var r = new U[n]; for (int i = 0; i < r.Length; i++) r[i] = f(this[i]); return r; }
        public U[] map<U>(Func<T, int, U> f) { var r = new U[n]; for (int i = 0; i < r.Length; i++) r[i] = f(this[i], i); return r; }
        public void forEach(Action<T> f) { for (int i = 0; i < n; i++) f(a[i]); }
        public void forEach(Action<T, int> f) { for (int i = 0; i < n; i++) f(a[i], i); }
        public T[] filter(Func<T, bool> f) { var r = new Arr<T>(); for (int i = 0; i < n; i++) { var x = a[i]; if (f(x)) r.push(x); } return r.arr(); }
        public T[] filter(Func<T, int, bool> f) { var r = new Arr<T>(); for (int i = 0; i < n; i++) { var x = a[i]; if (f(x, i)) r.push(x); } return r.arr(); }
        public bool some(Func<T, bool> f) { for (int i = 0; i < n; i++) if (f(a[i])) return true; return false; }
        public bool some(Func<T, int, bool> f) { for (int i = 0; i < n; i++) if (f(a[i], i)) return true; return false; }
        public bool every(Func<T, bool> f) { for (int i = 0; i < n; i++) if (!f(a[i])) return false; return true; }
        public bool every(Func<T, int, bool> f) { for (int i = 0; i < n; i++) if (!f(a[i], i)) return false; return true; }
        public T find(Func<T, bool> f) { for (int i = 0; i < n; i++) if (f(a[i])) return a[i]; return default; }
        public T find(Func<T, int, bool> f) { for (int i = 0; i < n; i++) if (f(a[i], i)) return a[i]; return default; }
        public int findIndex(Func<T, bool> f) { for (int i = 0; i < n; i++) if (f(a[i])) return i; return -1; }
        public int findIndex(Func<T, int, bool> f) { for (int i = 0; i < n; i++) if (f(a[i], i)) return i; return -1; }
        public T findLast(Func<T, bool> f) { for (int i = n - 1; i >= 0; i--) if (f(a[i])) return a[i]; return default; }
        public int indexOf(T x) { var c = EqualityComparer<T>.Default; for (int i = 0; i < n; i++) if (c.Equals(a[i], x)) return i; return -1; }
        public int lastIndexOf(T x) { var c = EqualityComparer<T>.Default; for (int i = n - 1; i >= 0; i--) if (c.Equals(a[i], x)) return i; return -1; }
        public bool includes(T x) => indexOf(x) >= 0;
        public T[] slice(double from = 0, double to = 1e9) => JS.Slice(a, n, from, to);
        public T[] concat(params T[][] l) { var r = new Arr<T>(arr()); foreach (var x in l) r.push(x); return r.arr(); }
        public T[] concat(Arr<T> l) { var r = new Arr<T>(arr()); r.push(l); return r.arr(); }
        public string join(string sep = ",") => JS.Join(a, n, sep);
        public U reduce<U>(Func<U, T, U> f, U s) { for (int i = 0; i < n; i++) s = f(s, a[i]); return s; }
        public U reduce<U>(Func<U, T, int, U> f, U s) { for (int i = 0; i < n; i++) s = f(s, a[i], i); return s; }
        public U[] flatMap<U>(Func<T, U[]> f) { var r = new Arr<U>(); for (int i = 0; i < n; i++) r.push(f(a[i])); return r.arr(); }
        public U[] flatMap<U>(Func<T, Arr<U>> f) { var r = new Arr<U>(); for (int i = 0; i < n; i++) r.push(f(a[i])); return r.arr(); }
        public T at(double i) => this[i < 0 ? n + (int)i : (int)i];

        // Things may be added or removed while one walks through the list.
        public Walk GetEnumerator() => new Walk(this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() { for (int i = 0; i < n; i++) yield return a[i]; }
        IEnumerator IEnumerable.GetEnumerator() { for (int i = 0; i < n; i++) yield return a[i]; }
        public struct Walk { readonly Arr<T> l; int i; internal Walk(Arr<T> x) { l = x; i = -1; } public bool MoveNext() => ++i < l.n; public T Current => l.a[i]; }
    }

    /// <summary>The same functions for arrays of a fixed length.</summary>
    public static class ArrExt
    {
        public static U[] map<T, U>(this T[] a, Func<T, U> f) { var r = new U[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = f(a[i]); return r; }
        public static U[] map<T, U>(this T[] a, Func<T, int, U> f) { var r = new U[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = f(a[i], i); return r; }
        public static void forEach<T>(this T[] a, Action<T> f) { for (int i = 0; i < a.Length; i++) f(a[i]); }
        public static void forEach<T>(this T[] a, Action<T, int> f) { for (int i = 0; i < a.Length; i++) f(a[i], i); }
        public static T[] filter<T>(this T[] a, Func<T, bool> f) { var r = new Arr<T>(); for (int i = 0; i < a.Length; i++) if (f(a[i])) r.push(a[i]); return r.arr(); }
        public static T[] filter<T>(this T[] a, Func<T, int, bool> f) { var r = new Arr<T>(); for (int i = 0; i < a.Length; i++) if (f(a[i], i)) r.push(a[i]); return r.arr(); }
        public static bool some<T>(this T[] a, Func<T, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i])) return true; return false; }
        public static bool some<T>(this T[] a, Func<T, int, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i], i)) return true; return false; }
        public static bool every<T>(this T[] a, Func<T, bool> f) { for (int i = 0; i < a.Length; i++) if (!f(a[i])) return false; return true; }
        public static bool every<T>(this T[] a, Func<T, int, bool> f) { for (int i = 0; i < a.Length; i++) if (!f(a[i], i)) return false; return true; }
        public static T find<T>(this T[] a, Func<T, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i])) return a[i]; return default; }
        public static T find<T>(this T[] a, Func<T, int, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i], i)) return a[i]; return default; }
        public static int findIndex<T>(this T[] a, Func<T, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i])) return i; return -1; }
        public static int findIndex<T>(this T[] a, Func<T, int, bool> f) { for (int i = 0; i < a.Length; i++) if (f(a[i], i)) return i; return -1; }
        public static T findLast<T>(this T[] a, Func<T, bool> f) { for (int i = a.Length - 1; i >= 0; i--) if (f(a[i])) return a[i]; return default; }
        public static int lastIndexOf<T>(this T[] a, T x) { var c = EqualityComparer<T>.Default; for (int i = a.Length - 1; i >= 0; i--) if (c.Equals(a[i], x)) return i; return -1; }
        public static T[] copyWithin<T>(this T[] a, double to, double from, double end = 1e9) { int n = a.Length, t = (int)to, f = (int)from, e = (int)Math.Min(n, end); int k = Math.Min(e - f, n - t); if (k > 0) Array.Copy(a, f, a, t, k); return a; }
        public static int indexOf<T>(this T[] a, T x) { var c = EqualityComparer<T>.Default; for (int i = 0; i < a.Length; i++) if (c.Equals(a[i], x)) return i; return -1; }
        public static bool includes<T>(this T[] a, T x) => indexOf(a, x) >= 0;
        public static T[] slice<T>(this T[] a, double from = 0, double to = 1e9) => JS.Slice(a, a.Length, from, to);
        public static T[] concat<T>(this T[] a, params T[][] l) { var r = new Arr<T>(slice(a)); foreach (var x in l) r.push(x); return r.arr(); }
        public static T[] concat<T>(this T[] a, Arr<T> l) { var r = new Arr<T>(slice(a)); r.push(l); return r.arr(); }
        public static string join<T>(this T[] a, string sep = ",") => JS.Join(a, a.Length, sep);
        public static U reduce<T, U>(this T[] a, Func<U, T, U> f, U s) { for (int i = 0; i < a.Length; i++) s = f(s, a[i]); return s; }
        public static U reduce<T, U>(this T[] a, Func<U, T, int, U> f, U s) { for (int i = 0; i < a.Length; i++) s = f(s, a[i], i); return s; }
        public static U[] flatMap<T, U>(this T[] a, Func<T, U[]> f) { var r = new Arr<U>(); for (int i = 0; i < a.Length; i++) r.push(f(a[i])); return r.arr(); }
        public static U[] flatMap<T, U>(this T[] a, Func<T, Arr<U>> f) { var r = new Arr<U>(); for (int i = 0; i < a.Length; i++) r.push(f(a[i])); return r.arr(); }
        public static T[] flat<T>(this T[][] a) { var r = new Arr<T>(); foreach (var x in a) r.push(x); return r.arr(); }
        public static T[] flat<T>(this Arr<T[]> a) { var r = new Arr<T>(); foreach (var x in a) r.push(x); return r.arr(); }
        public static T[] flat<T>(this Arr<Arr<T>> a) { var r = new Arr<T>(); foreach (var x in a) r.push(x); return r.arr(); }
        public static T[] sort<T>(this T[] a, Func<T, T, double> f) { JS.Sort(a, a.Length, f); return a; }
        public static T[] sort<T>(this T[] a) { JS.Sort(a, a.Length, JS.TextOrder<T>); return a; }
        public static T[] reverse<T>(this T[] a) { Array.Reverse(a); return a; }
        public static T[] fill<T>(this T[] a, T x) { for (int i = 0; i < a.Length; i++) a[i] = x; return a; }
        public static T[] fill<T>(this T[] a, T x, double from, double to = 1e9) { int e = (int)Math.Min(a.Length, to); for (int i = (int)from; i < e; i++) a[i] = x; return a; }
        public static T at<T>(this T[] a, double i) { int k = i < 0 ? a.Length + (int)i : (int)i; return (uint)k < (uint)a.Length ? a[k] : default; }
        /// <summary>Copies a whole array into this one, starting at a place.</summary>
        public static void set<T>(this T[] a, T[] src, double at = 0) => Array.Copy(src, 0, a, (int)at, src.Length);
        public static void set(this float[] a, double[] src, double at = 0) { int k = (int)at; for (int i = 0; i < src.Length; i++) a[k + i] = (float)src[i]; }
        public static void set(this float[] a, Arr<double> src, double at = 0) { int k = (int)at; for (int i = 0; i < src.length; i++) a[k + i] = (float)src[i]; }
    }

    /// <summary>A dictionary that keeps its order. Reading something that is not there gives the default value.</summary>
    public class JMap<K, V> : IEnumerable<Pair<K, V>>
    {
        readonly Dictionary<K, int> ix; K[] ks = new K[4]; V[] vs = new V[4]; bool[] on = new bool[4]; int top, n; V nul; bool hasNul;
        public JMap() { ix = new Dictionary<K, int>(); }
        public JMap(IEnumerable<Pair<K, V>> l) : this() { if (l != null) foreach (var p in l) set(p._0, p._1); }
        public int size => n + (hasNul ? 1 : 0);
        public bool has(K k) => k == null ? hasNul : ix.ContainsKey(k);
        public V get(K k) { if (k == null) return hasNul ? nul : default; return ix.TryGetValue(k, out int i) ? vs[i] : default; }
        public bool TryGet(K k, out V v) { if (k != null && ix.TryGetValue(k, out int i)) { v = vs[i]; return true; } v = default; return false; }
        public JMap<K, V> set(K k, V v)
        {
            if (k == null) { hasNul = true; nul = v; return this; } if (ix.TryGetValue(k, out int i)) { vs[i] = v; return this; }
            if (top == ks.Length) { if (n < top / 2) Pack(); if (top == ks.Length) { int c = top * 2; Array.Resize(ref ks, c); Array.Resize(ref vs, c); Array.Resize(ref on, c); } } ks[top] = k; vs[top] = v; on[top] = true; ix[k] = top++; n++; return this;
        }
        int walkers; void Pack() { if (walkers > 0) return; int j = 0; for (int i = 0; i < top; i++) if (on[i]) { if (i != j) { ks[j] = ks[i]; vs[j] = vs[i]; on[j] = true; ix[ks[j]] = j; } j++; } for (int i = j; i < top; i++) { ks[i] = default; vs[i] = default; on[i] = false; } top = j; }
        public bool delete(K k) { if (k == null) { bool h = hasNul; hasNul = false; nul = default; return h; } if (!ix.TryGetValue(k, out int i)) return false; ix.Remove(k); on[i] = false; ks[i] = default; vs[i] = default; n--; return true; }
        public void clear() { ix.Clear(); for (int i = 0; i < top; i++) { on[i] = false; ks[i] = default; vs[i] = default; } if (walkers == 0) top = 0; n = 0; hasNul = false; nul = default; }
        public void forEach(Action<V> f) { foreach (var p in this) f(p._1); }
        public void forEach(Action<V, K> f) { foreach (var p in this) f(p._1, p._0); }
        public Walk GetEnumerator() => new Walk(this);
        IEnumerator<Pair<K, V>> IEnumerable<Pair<K, V>>.GetEnumerator() { foreach (var p in this) yield return p; }
        IEnumerator IEnumerable.GetEnumerator() { foreach (var p in this) yield return p; }
        public Walk entries() => new Walk(this);
        public KeyWalk keys() => new KeyWalk(this);
        public ValWalk values() => new ValWalk(this);
        public struct Walk : IDisposable { readonly JMap<K, V> m; int i; internal Walk(JMap<K, V> x) { m = x; i = -1; m.walkers++; } public bool MoveNext() { while (++i < m.top) if (m.on[i]) return true; return false; } public Pair<K, V> Current => new Pair<K, V>(m.ks[i], m.vs[i]); public void Dispose() => m.walkers--; public Walk GetEnumerator() => this; public Pair<K, V>[] arr() { var r = new Arr<Pair<K, V>>(); while (MoveNext()) r.push(Current); Dispose(); return r.arr(); } }
        public struct KeyWalk : IDisposable { readonly JMap<K, V> m; int i; internal KeyWalk(JMap<K, V> x) { m = x; i = -1; m.walkers++; } public bool MoveNext() { while (++i < m.top) if (m.on[i]) return true; return false; } public K Current => m.ks[i]; public void Dispose() => m.walkers--; public KeyWalk GetEnumerator() => this; public K first() { var r = MoveNext() ? Current : default; Dispose(); return r; } public K[] arr() { var r = new Arr<K>(); while (MoveNext()) r.push(Current); Dispose(); return r.arr(); } }
        public struct ValWalk : IDisposable { readonly JMap<K, V> m; int i; internal ValWalk(JMap<K, V> x) { m = x; i = -1; m.walkers++; } public bool MoveNext() { while (++i < m.top) if (m.on[i]) return true; return false; } public V Current => m.vs[i]; public void Dispose() => m.walkers--; public ValWalk GetEnumerator() => this; public V first() { var r = MoveNext() ? Current : default; Dispose(); return r; } public V[] arr() { var r = new Arr<V>(); while (MoveNext()) r.push(Current); Dispose(); return r.arr(); } }
    }

    /// <summary>Named values. Names that are whole numbers come first when one walks through it, smallest first.</summary>
    public sealed class Dict<V> : JMap<string, V>, IDictObj
    {
        public Dict() { }
        public V this[string k] { get => get(k); set => set(k, value); }
        public V this[double k] { get => get(JS.Str(k)); set => set(JS.Str(k), value); }
        public void Add(string k, V v) => set(k, v); // for collection initialisers
        public new string[] keys() { var r = base.keys().arr(); int m = 0; foreach (var k in r) if (Whole(k)) m++; if (m == 0) return r; var w = new Arr<string>(); foreach (var k in r) if (Whole(k)) w.push(k); w.sort((a, b) => a.Length != b.Length ? a.Length - b.Length : string.CompareOrdinal(a, b)); foreach (var k in r) if (!Whole(k)) w.push(k); return w.arr(); }
        static bool Whole(string s) { if (s.Length == 0 || s.Length > 9 || (s[0] == '0' && s.Length > 1)) return false; foreach (char c in s) if (c < '0' || c > '9') return false; return true; }
        public new Pair<string, V>[] entries() { var k = keys(); var r = new Pair<string, V>[k.Length]; for (int i = 0; i < r.Length; i++) r[i] = new Pair<string, V>(k[i], get(k[i])); return r; }
        public new V[] values() { var k = keys(); var r = new V[k.Length]; for (int i = 0; i < r.Length; i++) r[i] = get(k[i]); return r; }
        public Dict<V> assign(Dict<V> o) { if (o != null) foreach (var p in o) set(p._0, p._1); return this; }
        public Dict<V> copy() => new Dict<V>().assign(this);
        Type IDictObj.ElemType => typeof(V); void IDictObj.SetObj(string k, object v) => set(k, (V)v); string[] IDictObj.Keys() => keys(); object IDictObj.GetObj(string k) => get(k);
    }
    public interface IDictObj { Type ElemType { get; } void SetObj(string k, object v); string[] Keys(); object GetObj(string k); }

    public struct Pair<K, V> { public K _0; public V _1; public Pair(K k, V v) { _0 = k; _1 = v; } }

    public sealed class JSet<T> : IEnumerable<T>
    {
        readonly JMap<T, bool> m = new JMap<T, bool>();
        public JSet() { }
        public JSet(params T[] l) { if (l != null) foreach (var x in l) add(x); }
        public JSet(IEnumerable<T> l) { if (l != null) foreach (var x in l) add(x); }
        public int size => m.size;
        public bool has(T x) => m.has(x);
        public JSet<T> add(T x) { if (!m.has(x)) m.set(x, true); return this; }
        public void Add(T x) => add(x);
        public bool delete(T x) => m.delete(x);
        public void clear() => m.clear();
        public void forEach(Action<T> f) { foreach (var x in this) f(x); }
        public T[] arr() => m.keys().arr();
        public JMap<T, bool>.KeyWalk GetEnumerator() => m.keys();
        public JMap<T, bool>.KeyWalk values() => m.keys();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() { foreach (var x in m.keys()) yield return x; }
        IEnumerator IEnumerable.GetEnumerator() { foreach (var x in m.keys()) yield return x; }
    }

    /// <summary>A text, or a function that makes one when it is needed.</summary>
    public sealed class Say { readonly string s; readonly Func<string> f; public Say(string s) { this.s = s; } public Say(Func<string> f) { this.f = f; } public string Get() => f != null ? f() : s; public static implicit operator Say(string s) => s == null ? null : new Say(s); public static implicit operator Say(Func<string> f) => f == null ? null : new Say(f); }

    public static partial class JS
    {
        // ---- numbers
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int I32(double x) { int i = (int)x; return i == x ? i : Wide(x); }
        static int Wide(double x) { if (double.IsNaN(x) || double.IsInfinity(x)) return 0; if (x > -2147483649.0 && x < 2147483648.0) return (int)x; x = Math.Truncate(x) % 4294967296.0; if (x < 0) x += 4294967296.0; return unchecked((int)(uint)x); }
        public static int I32(int x) => x;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static int Imul(int a, int b) => unchecked(a * b);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Shr(int a, int b) => (uint)a >> (b & 31); // unsigned shift
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Round(double x) => Math.Floor(x + 0.5);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Hypot(double a, double b, double c) => Math.Sqrt(a * a + b * b + c * c);
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Hypot(double a, double b, double c, double d) => Math.Sqrt(a * a + b * b + c * c + d * d);
        public static double Hypot(params double[] v) { double s = 0; foreach (double x in v) s += x * x; return Math.Sqrt(s); }
        public static double Hypot(float[] v) { double s = 0; foreach (double x in v) s += x * x; return Math.Sqrt(s); }
        public static double Hypot(Arr<double> v) { double s = 0; foreach (double x in v) s += x * x; return Math.Sqrt(s); }
        public static double Sign(double x) => x > 0 ? 1 : x < 0 ? -1 : 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Max(double a, double b) => a > b ? a : b == b ? b : b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static double Min(double a, double b) => a < b ? a : b;
        public static double Max(double a, double b, double c) => Max(Max(a, b), c);
        public static double Min(double a, double b, double c) => Min(Min(a, b), c);
        public static double Max(params double[] v) { double m = double.NegativeInfinity; foreach (double x in v) if (x > m) m = x; return m; }
        public static double Min(params double[] v) { double m = double.PositiveInfinity; foreach (double x in v) if (x < m) m = x; return m; }
        public static double Max(Arr<double> v) { double m = double.NegativeInfinity; foreach (double x in v) if (x > m) m = x; return m; }
        public static double Min(Arr<double> v) { double m = double.PositiveInfinity; foreach (double x in v) if (x < m) m = x; return m; }
        public static double Log2(double x) => Math.Log(x) / 0.6931471805599453;
        public static bool T(double x) => x != 0 && x == x; // counts as true
        public static bool T(double? x) => x.HasValue && x.Value != 0 && x.Value == x.Value;
        public static bool T(string s) => !string.IsNullOrEmpty(s);
        public static double N(bool b) => b ? 1 : 0;
        public static double N(double? x) => x ?? double.NaN;
        public static double Num(string s) { if (s == null) return double.NaN; s = s.Trim(); if (s.Length == 0) return 0; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : double.NaN; }
        public static double ParseFloat(string s) { if (s == null) return double.NaN; s = s.Trim(); int e = 0; bool dot = false; while (e < s.Length && (char.IsDigit(s[e]) || (e == 0 && (s[e] == '-' || s[e] == '+')) || (s[e] == '.' && !dot))) { if (s[e] == '.') dot = true; e++; } return e == 0 ? double.NaN : Num(s.Substring(0, e)); }

        // Chance. Tests put their own source in here so that both versions of the game see the same numbers.
        static uint seed = (uint)Environment.TickCount;
        public static Func<double> source = Own;
        static double Own() { unchecked { seed += 0x6d2b79f5; uint t = (seed ^ (seed >> 15)) * (1 | seed); t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t; return (t ^ (t >> 14)) / 4294967296.0; } }
        public static void Seed(uint s) { seed = s; source = Own; }
        public static double Random() => source();
        /// <summary>A number, or the i-th one of a list.</summary>
        public static double NumAt(object r, double i) { switch (r) { case double d: return d; case double[] a: return a[(int)i]; case Arr<double> l: return l[(int)i]; case float[] f: return f[(int)i]; case int n: return n; default: return double.NaN; } }
        /// <summary>The value as a list of numbers, or nothing when it is something else.</summary>
        public static Rng Rnd(Rng r) => r;
        public static double[] Vec(object o) => o as double[] ?? (o as Arr<double>)?.arr();
        public static T Pick<T>(T[] l) => l.Length == 0 ? default : l[(int)(Random() * l.Length)];
        public static T Pick<T>(Arr<T> l) => l[(int)(Random() * l.length)];
        /// <summary>Corner numbers for n points, as small as they can be.</summary>
        public static Array Indices(double n, Arr<double> l) => n > 65535 ? (Array)U32(l) : U16(l);
        public static Array Indices(double n, double[] l) => n > 65535 ? (Array)U32(l) : U16(l);
        public static Array Indices(double n, uint[] l) => n > 65535 ? (Array)l : U16(l);

        // ---- text
        public static string Str(double x)
        {
            if (x == Math.Floor(x) && Math.Abs(x) < 1e15) return ((long)x).ToString(CultureInfo.InvariantCulture); if (double.IsNaN(x)) return "NaN"; if (double.IsInfinity(x)) return x > 0 ? "Infinity" : "-Infinity";
            return Json.Num(x);
        }
        public static string Str(int x) => x.ToString(CultureInfo.InvariantCulture);
        public static string Str(double? x) => x.HasValue ? Str(x.Value) : "undefined";
        public static string Str(bool b) => b ? "true" : "false";
        public static string Str(string s) => s ?? "undefined";
        public static string Str(object o) { switch (o) { case null: return "undefined"; case string s: return s; case double d: return Str(d); case float f: return Str((double)f); case bool b: return Str(b); case int i: return Str(i); case IArr l: { var sb = new StringBuilder(); for (int i = 0; i < l.Count; i++) { if (i > 0) sb.Append(','); var e = l.GetAt(i); if (e != null) sb.Append(Str(e)); } return sb.ToString(); } case Array a: { var sb = new StringBuilder(); for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); var e = a.GetValue(i); if (e != null) sb.Append(Str(e)); } return sb.ToString(); } default: return Convert.ToString(o, CultureInfo.InvariantCulture); } }
        internal static string Join<T>(T[] a, int n, string sep) { if (n == 0) return ""; var sb = new StringBuilder(); for (int i = 0; i < n; i++) { if (i > 0) sb.Append(sep); object o = a[i]; if (o != null) sb.Append(Str(o)); } return sb.ToString(); }

        // ---- lists
        internal static T[] Slice<T>(T[] a, int n, double from, double to) { int s = (int)Math.Max(-1e9, Math.Min(1e9, from)), e = (int)Math.Max(-1e9, Math.Min(1e9, to)); if (s < 0) s = Math.Max(0, n + s); if (e < 0) e = n + e; if (e > n) e = n; if (e <= s) return new T[0]; var r = new T[e - s]; Array.Copy(a, s, r, 0, r.Length); return r; }
        internal static double TextOrder<T>(T a, T b) => string.CompareOrdinal(Str((object)a), Str((object)b));
        /// <summary>Sorting that leaves equal things in their order.</summary>
        internal static void Sort<T>(T[] a, int n, Func<T, T, double> f)
        {
            if (n < 2) return; if (n <= 12) { for (int i = 1; i < n; i++) { var x = a[i]; int j = i - 1; while (j >= 0 && f(a[j], x) > 0) { a[j + 1] = a[j]; j--; } a[j + 1] = x; } return; }
            var s = a; var d = new T[n]; for (int w = 1; w < n; w *= 2) { for (int i = 0; i < n; i += 2 * w) { int m = Math.Min(i + w, n), e = Math.Min(i + 2 * w, n), l = i, r = m; for (int k = i; k < e; k++) d[k] = l < m && (r >= e || !(f(s[l], s[r]) > 0)) ? s[l++] : s[r++]; } var t = s; s = d; d = t; }
            if (!ReferenceEquals(s, a)) Array.Copy(s, a, n);
        }
        public static T[] From<T>(double n, Func<double, T> f) { var r = new T[(int)n]; for (int i = 0; i < r.Length; i++) r[i] = f(i); return r; }
        /// <summary>One list made of several, for [...a, b, ...c].</summary>
        public static T[] Cat<T>(params T[][] l) { int n = 0; foreach (var x in l) n += x?.Length ?? 0; var r = new T[n]; n = 0; foreach (var x in l) if (x != null) { Array.Copy(x, 0, r, n, x.Length); n += x.Length; } return r; }
        public static T[] A<T>(T[] a) => a ?? new T[0];
        public static T[] A<T>(Arr<T> a) => a == null ? new T[0] : a.arr();
        public static T[] A<T>(JSet<T> a) => a == null ? new T[0] : a.arr();
        /// <summary>A byte that stays between 0 and 255, rounded.</summary>
        public static byte Clamp8(double x) => x <= 0 || x != x ? (byte)0 : x >= 255 ? (byte)255 : (byte)Math.Round(x, MidpointRounding.ToEven);
    }

    public static class TextExt
    {
        static readonly CultureInfo Tr = MakeTr(); static CultureInfo MakeTr() { try { return new CultureInfo("tr-TR"); } catch { return CultureInfo.InvariantCulture; } }
        public static string slice(this string s, double from, double to = 1e9) { int n = s.Length, a = (int)Math.Max(-1e9, Math.Min(1e9, from)), b = (int)Math.Max(-1e9, Math.Min(1e9, to)); if (a < 0) a = Math.Max(0, n + a); if (b < 0) b = n + b; if (b > n) b = n; return b <= a ? "" : s.Substring(a, b - a); }
        public static string at(this string s, double i) => i >= 0 && i < s.Length ? s[(int)i].ToString() : null;
        public static double charCodeAt(this string s, double i) => i >= 0 && i < s.Length ? s[(int)i] : double.NaN;
        public static bool includes(this string s, string x) => s.IndexOf(x, StringComparison.Ordinal) >= 0;
        public static bool startsWith(this string s, string x) => s.StartsWith(x, StringComparison.Ordinal);
        public static bool endsWith(this string s, string x) => s.EndsWith(x, StringComparison.Ordinal);
        public static int indexOf(this string s, string x) => s.IndexOf(x, StringComparison.Ordinal);
        public static int lastIndexOf(this string s, string x) => s.LastIndexOf(x, StringComparison.Ordinal);
        public static string[] split(this string s, string sep) { if (sep.Length == 0) { var r = new string[s.Length]; for (int i = 0; i < r.Length; i++) r[i] = s[i].ToString(); return r; } return s.Split(new[] { sep }, StringSplitOptions.None); }
        public static string replace(this string s, string a, string b) { int i = s.IndexOf(a, StringComparison.Ordinal); return i < 0 ? s : s.Substring(0, i) + b + s.Substring(i + a.Length); }
        public static string replaceAll(this string s, string a, string b) => s.Replace(a, b);
        public static string trim(this string s) => s.Trim();
        public static string repeat(this string s, double n) { var sb = new StringBuilder(); for (int i = 0; i < (int)n; i++) sb.Append(s); return sb.ToString(); }
        public static string padStart(this string s, double n, string c = " ") { while (s.Length < n) s = c + s; return s; }
        public static string padEnd(this string s, double n, string c = " ") { while (s.Length < n) s += c; return s; }
        public static string toUpperCase(this string s) => s.ToUpperInvariant();
        public static string toLowerCase(this string s) => s.ToLowerInvariant();
        public static string toLocaleLowerCase(this string s, string l = null) => s.Replace('I', 'ı').Replace('İ', 'i').ToLower(Tr);
        public static string toLocaleUpperCase(this string s, string l = null) => s.Replace('i', 'İ').Replace('ı', 'I').ToUpper(Tr);
        public static string toFixed(this double x, double d = 0) { string f = ((decimal)Math.Abs(x) < 1e15m ? Math.Round((decimal)Math.Abs(x), (int)d, MidpointRounding.AwayFromZero).ToString("F" + (int)d, CultureInfo.InvariantCulture) : Math.Abs(x).ToString("F" + (int)d, CultureInfo.InvariantCulture)); bool zero = true; foreach (char c in f) if (c != '0' && c != '.') zero = false; return x < 0 && !(zero && x > -0.5 && x == 0) ? "-" + f : f; }
        public static string toFixed(this int x, double d = 0) => ((double)x).toFixed(d);
    }
}
