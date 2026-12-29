// Small math helpers shared by every part. Vectors are plain arrays, quaternions are [x,y,z,w].
using System;
using System.Runtime.CompilerServices;

namespace Korada
{
    /// <summary>A source of random numbers with a start value: the same start gives the same row.</summary>
    public sealed class Rng
    {
        int s; readonly Func<double> f; public Rng(double seed) { s = JS.I32(seed); } public Rng(Func<double> f) { this.f = f; }
        public double Next() { if (f != null) return f(); unchecked { s = s + 0x6d2b79f5; int t = (s ^ (int)((uint)s >> 15)) * (1 | s); t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t; return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0; } }
        public double range(double a, double b) => a + (b - a) * Next();
        public double @int(double a, double b) => a + Math.Floor(Next() * (b - a + 1));
        public T pick<T>(T[] l) => l[(int)(Next() * l.Length)];
        public T pick<T>(Arr<T> l) => l[(int)(Next() * l.length)];
        public double gauss() => Math.Sqrt(-2 * Math.Log(Next() + 1e-9)) * Math.Cos(Util.TAU * Next());
        public T weighted<T>(T[] l, Func<T, double> w) { double t = 0; foreach (var e in l) t += w(e); t *= Next(); foreach (var e in l) { t -= w(e); if (t <= 0) return e; } return l[l.Length - 1]; }
        public T weighted<T>(Arr<T> l, Func<T, double> w) => weighted(l.arr(), w);
        public static implicit operator Func<double>(Rng r) => r.Next;
    }

    public static class Util
    {
        const MethodImplOptions In = MethodImplOptions.AggressiveInlining;
        public const double TAU = Math.PI * 2, DEG = Math.PI / 180;
        [MethodImpl(In)] public static double clamp(double x, double a = 0, double b = 1) => x < a ? a : x > b ? b : x;
        [MethodImpl(In)] public static double lerp(double a, double b, double t) => a + (b - a) * t;
        public static double smooth(double a, double b, double x) { double t = clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static double damp(double a, double b, double rate, double dt) => a + (b - a) * (1 - Math.Exp(-rate * dt));
        public static double wrapAngle(double a) { a = (a + Math.PI) % TAU; return (a < 0 ? a + TAU : a) - Math.PI; }
        public static double dampAngle(double a, double b, double rate, double dt) => a + wrapAngle(b - a) * (1 - Math.Exp(-rate * dt));
        [MethodImpl(In)] public static double dist2(double ax, double az, double bx, double bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);
        public static Rng rng(double seed) => new Rng(seed);
        static double Hash(int x, int y) { unchecked { int h = x * 374761393; // the sum is a plain number in the original, cut to 32 bits by the next step
            long w = (long)h + (y * 668265263); int u = (int)w; int k = (u ^ (int)((uint)u >> 13)) * 1274126177; return (uint)(k ^ (int)((uint)k >> 16)) / 4294967296.0; } }
        public static double hash2(double x, double y) => Hash(JS.I32(x), JS.I32(y));
        public static double noise2(double x, double y) // value noise, 0..1
        {
            double ix = Math.Floor(x), iy = Math.Floor(y), fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); int a = JS.I32(ix), b = JS.I32(iy);
            double p = Hash(a, b), q = Hash(a, b + 1); p += (Hash(a + 1, b) - p) * fx; q += (Hash(a + 1, b + 1) - q) * fx; return p + (q - p) * fy;
        }
        public static double fbm2(double x, double y, double o = 4) { double s = 0, a = 0.5, n = 0; for (int i = 0; i < o; i++) { s += a * noise2(x, y); n += a; a *= 0.5; x = x * 2.03 + 17.1; y = y * 2.03 - 9.7; } return s / n; }

        // ---- turns. An empty list may be given for the answer; then a new one is made
        [MethodImpl(In)] public static double[] qset(double[] o, double x, double y, double z, double w) { if (o.Length < 4) o = new double[4]; o[0] = x; o[1] = y; o[2] = z; o[3] = w; return o; }
        public static double[] qmul(double[] o, double[] a, double[] b) { double ax = a[0], ay = a[1], az = a[2], aw = a[3], bx = b[0], by = b[1], bz = b[2], bw = b[3]; return qset(o, aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz); }
        public static double[] qinv(double[] o, double[] a) => qset(o, -a[0], -a[1], -a[2], a[3]);
        public static double[] qaxis(double[] o, double x, double y, double z, double ang) { double s = Math.Sin(ang / 2); return qset(o, x * s, y * s, z * s, Math.Cos(ang / 2)); }
        public static double[] qrot(double[] o, double[] q, double[] v) => Turn(o, q, v[0], v[1], v[2]);
        public static double[] qrot(double[] o, double[] q, float[] v) => Turn(o, q, v[0], v[1], v[2]);
        static double[] Turn(double[] o, double[] q, double x, double y, double z) { double qx = q[0], qy = q[1], qz = q[2], qw = q[3], tx = 2 * (qy * z - qz * y), ty = 2 * (qz * x - qx * z), tz = 2 * (qx * y - qy * x); if (o.Length < 3) o = new double[3]; o[0] = x + qw * tx + qy * tz - qz * ty; o[1] = y + qw * ty + qz * tx - qx * tz; o[2] = z + qw * tz + qx * ty - qy * tx; return o; }
        public static double[] qnlerp(double[] o, double[] a, double[] b, double t) { double s = a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3] < 0 ? -t : t, r = 1 - t, x = a[0] * r + b[0] * s, y = a[1] * r + b[1] * s, z = a[2] * r + b[2] * s, w = a[3] * r + b[3] * s, l = 1 / Math.Sqrt(x * x + y * y + z * z + w * w); return qset(o, x * l, y * l, z * l, w * l); }
        public static double[] qeuler(double[] o, double pitch, double yaw, double roll) { double[] a = { 0, 0, 0, 1 }, b = { 0, 0, 0, 1 }; o = qaxis(o, 0, 1, 0, yaw); qaxis(a, 1, 0, 0, pitch); qmul(o, o, a); qaxis(b, 0, 0, 1, roll); return qmul(o, o, b); }
        public static double[] qbetween(double[] o, double[] a, double[] b) // shortest turn from unit a to unit b
        {
            double d = a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; double[] c; if (d < -0.9999) { c = norm(cross(a, Math.Abs(a[0]) < 0.8 ? new double[] { 1, 0, 0 } : new double[] { 0, 1, 0 })); return qset(o, c[0], c[1], c[2], 0); }
            c = cross(a, b); double w = 1 + d, l = 1 / Math.Sqrt(c[0] * c[0] + c[1] * c[1] + c[2] * c[2] + w * w); return qset(o, c[0] * l, c[1] * l, c[2] * l, w * l);
        }
        public static double[] cross(double[] a, double[] b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        public static double[] norm(double[] a) { double l = Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]); l = 1 / (l == 0 || l != l ? 1 : l); return new[] { a[0] * l, a[1] * l, a[2] * l }; }
        public static double[] sub(double[] a, double[] b) => new[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] };
        public static double[] add(double[] a, double[] b, double k = 1) => new[] { a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k };
        public static double dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        public static double len(double[] a) => Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]);
        public static double[] qmat(double[] q) { double x = q[0], y = q[1], z = q[2], w = q[3]; return new[] { 1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y) }; }
        public static double[] qlook(double[] o, double[] f, double[] up = null) // turn that takes +Z to f
        {
            double[] z = norm(f), x = norm(cross(up ?? new double[] { 0, 1, 0 }, z)), y = cross(z, x); double m00 = x[0], m11 = y[1], m22 = z[2], t = m00 + m11 + m22, s;
            if (t > 0) { s = 0.5 / Math.Sqrt(t + 1); return qset(o, (y[2] - z[1]) * s, (z[0] - x[2]) * s, (x[1] - y[0]) * s, 0.25 / s); }
            if (m00 > m11 && m00 > m22) { s = 2 * Math.Sqrt(1 + m00 - m11 - m22); return qset(o, 0.25 * s, (y[0] + x[1]) / s, (z[0] + x[2]) / s, (y[2] - z[1]) / s); }
            if (m11 > m22) { s = 2 * Math.Sqrt(1 + m11 - m00 - m22); return qset(o, (y[0] + x[1]) / s, 0.25 * s, (z[1] + y[2]) / s, (z[0] - x[2]) / s); }
            s = 2 * Math.Sqrt(1 + m22 - m00 - m11); return qset(o, (z[0] + x[2]) / s, (z[1] + y[2]) / s, 0.25 * s, (x[1] - y[0]) / s);
        }
    }

    /// <summary>Lets parts tell each other that something happened. Every kind of message has one type of listener.</summary>
    public class Emitter
    {
        readonly Dict<Arr<Delegate>> map = new Dict<Arr<Delegate>>();
        Arr<Delegate> List(string k) { var l = map[k]; if (l == null) map[k] = l = new Arr<Delegate>(); return l; }
        public Emitter on(string k, Action f) { List(k).push(f); return this; }
        public Emitter on<A>(string k, Action<A> f) { List(k).push(f); return this; }
        public Emitter on<A, B>(string k, Action<A, B> f) { List(k).push(f); return this; }
        public Emitter on<A, B, C>(string k, Action<A, B, C> f) { List(k).push(f); return this; }
        public void emit(string k) { var l = map[k]; if (l != null) foreach (var f in l) if (f is Action a) a(); else Bad(k, f); }
        public void emit<A>(string k, A x) { var l = map[k]; if (l != null) foreach (var f in l) if (f is Action<A> a) a(x); else if (f is Action b) b(); else Bad(k, f); }
        public void emit<A, B>(string k, A x, B y) { var l = map[k]; if (l != null) foreach (var f in l) if (f is Action<A, B> a) a(x, y); else if (f is Action<A> c) c(x); else if (f is Action b) b(); else Bad(k, f); }
        public void emit<A, B, C>(string k, A x, B y, C z) { var l = map[k]; if (l != null) foreach (var f in l) if (f is Action<A, B, C> a) a(x, y, z); else if (f is Action<A, B> d) d(x, y); else if (f is Action<A> c) c(x); else if (f is Action b) b(); else Bad(k, f); }
        static void Bad(string k, Delegate f) => throw new InvalidOperationException("message '" + k + "' has a listener of another type: " + f.GetType());
    }
}
