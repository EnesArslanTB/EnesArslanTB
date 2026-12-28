// Reads the packed files in data/ and snd/. Each one is a grey PNG whose pixels are plain bytes: [length of the directory][directory, JSON][streams].
// Meshes are stored as a walk from triangle to triangle; every vertex is the difference to what the triangle next to it suggests.
using System;
using System.Collections.Generic;
using System.Text;

namespace Korada
{
    public static class PackIO
    {
        /// <summary>Reads and unpacks one file: "data/world.png". May run on any thread.</summary>
        public static Pack loadPack(string path)
        {
            try { var b = Png.Bytes(Files.read(path), out int len); int n = b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24; if (n < 2 || n > len - 4) throw new FormatException("no directory"); return new Pack(Json.Parse(Encoding.UTF8.GetString(b, 4, n)), b, 4 + n); }
            catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is InvalidCastException || e is ArgumentException || e is OverflowException || e is NullReferenceException) { throw new FormatException(path + ": " + e.Message, e); }
        }
    }

    /// <summary>All streams of one mesh. i: triangles, p: places, n: directions (4 bytes each), u: picture places, l: layer, c: colour, j w: bones and weights.</summary>
    public sealed class MeshData { public uint[] i; public float[] p, u; public sbyte[] n; public byte[] l, c, j, w; }

    /// <summary>One packed file. Safe to use from several threads; lists that belong to a mesh are shared by everyone who asks for them.</summary>
    public sealed class Pack
    {
        public readonly object head; readonly Dict<object> m, g; readonly byte[] b; readonly int at0; readonly Dictionary<Type, object> typed = new Dictionary<Type, object>(); readonly List<KeyValuePair<string, MeshData>> last = new List<KeyValuePair<string, MeshData>>();
        internal Pack(object head, byte[] b, int at) { this.head = head; var h = (Dict<object>)head; m = (Dict<object>)h["m"]; g = h["g"] as Dict<object> ?? new Dict<object>(); this.b = b; at0 = at; }

        /// <summary>The directory as a typed object. The same class always gives the same object.</summary>
        public T headAs<T>() { lock (typed) { if (!typed.TryGetValue(typeof(T), out var o)) typed[typeof(T)] = o = Json.To<T>(head); return (T)o; } }

        static int Int(Dict<object> e, string k) => e[k] is double d ? (int)d : 0;
        static double Dbl(Dict<object> e, string k, int i) => (double)((Arr<object>)e[k])[i];
        static bool Yes(object v) => v != null && !(v is double d && !JS.T(d)) && !(v is bool k && !k) && !(v is string s && s.Length == 0);

        // ---- meshes
        static int Unz(int u) => (int)((uint)u >> 1) ^ -(u & 1);
        static int Round(double x) { int i = (int)x; double d = x - i; return d >= 0.5 ? i + 1 : d < -0.5 ? i - 1 : i; } // half goes up

        /// <summary>Directions for every pair of bytes a mesh can hold, x in the low byte, then y and z.</summary>
        static class Oct
        {
            public static readonly int[] table = Make();
            static int[] Make()
            {
                var o = new int[65536]; for (int k = 0; k < 65536; k++)
                {
                    double x = (sbyte)k / 127.0, z = (sbyte)(k >> 8) / 127.0, y = 1 - Math.Abs(x) - Math.Abs(z); if (y < 0) { double t = (1 - Math.Abs(z)) * (x >= 0 ? 1 : -1); z = (1 - Math.Abs(x)) * (z >= 0 ? 1 : -1); x = t; }
                    double l = 127 / Hypot(x, y, z); o[k] = Round(x * l) & 255 | (Round(y * l) & 255) << 8 | (Round(z * l) & 255) << 16;
                }
                return o;
            }
            static double Hypot(double x, double y, double z) // the way the browser does it, last digit included: scaled by the largest, with the lost digits added again
            {
                x = Math.Abs(x); y = Math.Abs(y); z = Math.Abs(z); double m = Math.Max(x, Math.Max(y, z)), s = 0, c = 0; if (m == 0) return 0; for (int i = 0; i < 3; i++) { double n = (i == 0 ? x : i == 1 ? y : z) / m, a = n * n - c, p = s + a; c = p - s - a; s = p; } return Math.Sqrt(s) * m;
            }
        }

        // working space, one for every thread
        sealed class Scratch { public int[] A = new int[0], B, C, gx = new int[0], gy, gz, st, so, si, G; public byte[] open; public ushort[] P = new ushort[0]; public double[] S; }
        [ThreadStatic] static Scratch scratch;
        static Scratch Room(int N, int M)
        {
            var w = scratch ?? (scratch = new Scratch()); if (w.A.Length < N) { int n = N + N / 4; w.A = new int[n]; w.B = new int[n]; w.C = new int[n]; w.so = new int[n]; w.si = new int[n]; w.G = new int[n]; w.P = new ushort[n * 3]; w.S = new double[n * 3]; }
            if (w.gx.Length < M) { int k = M + M / 4; w.gx = new int[k]; w.gy = new int[k]; w.gz = new int[k]; w.st = new int[k]; w.open = new byte[k]; } return w;
        }

        /// <summary>Triangles and, for every vertex, the three it is predicted from (A below 0: none).</summary>
        static uint[] Walk(byte[] b, int o, int N, int T, int ns, int X, int order, Scratch w)
        {
            var I = new uint[T * 3]; int[] A = w.A, B = w.B, C = w.C, gx = w.gx, gy = w.gy, gz = w.gz, so = w.so, si = w.si, st = w.st; var open = w.open; int ng = 0, nv = 0, i = 0, xo = o + ns, s = o, top = 0, low = 0; for (int k = 0; k < N; k++) so[k] = si[k] = -1;
            int Ref() { int d = b[xo] | b[xo + X] << 8; xo++; return nv - 1 - d; }
            void Side(int p, int q, int k) { int r = so[p]; if (r >= 0 && open[r] != 0 && gy[r] == q) { open[r] = 0; return; } int l = si[q]; if (l >= 0 && open[l] != 0 && gx[l] == p) { open[l] = 0; return; } gx[ng] = q; gy[ng] = p; gz[ng] = k; open[ng] = 1; so[q] = ng; si[p] = ng; st[top++] = ng++; }
            while (i < I.Length)
            {
                int e = -1; while (top > low) { int k = (order & 2) != 0 ? st[low++] : st[--top]; if (open[k] != 0) { e = k; break; } }
                int x, y, d; if (e < 0)
                {
                    x = y = d = 0; for (int k = 0; k < 3; k++) { int v; if (b[s++] != 0) v = Ref(); else { A[nv] = B[nv] = C[nv] = nv - 1; v = nv++; } if (k == 0) x = v; else if (k == 1) y = v; else d = v; }
                    I[i++] = (uint)x; I[i++] = (uint)y; I[i++] = (uint)d; Side(x, y, d); Side(y, d, x); Side(d, x, y); continue;
                }
                open[e] = 0; int c = b[s++]; if (c == 4) continue; x = gx[e]; y = gy[e]; if (c == 0) { A[nv] = x; B[nv] = y; C[nv] = gz[e]; d = nv++; } else d = c == 1 ? gy[so[y]] : c == 2 ? gx[si[x]] : Ref();
                I[i++] = (uint)x; I[i++] = (uint)y; I[i++] = (uint)d; if ((order & 1) != 0) { Side(y, d, x); Side(d, x, y); } else { Side(d, x, y); Side(y, d, x); }
            }
            return I;
        }

        static void Ints(byte[] b, ref int q, int N, int D, int K, Scratch w, ushort[] P)
        {
            int[] A = w.A, B = w.B, C = w.C; for (int c = 0; c < D; c++, q += 2 * N) for (int i = 0; i < N; i++) { int x = A[i], d = Unz(b[q + i] | b[q + N + i] << 8); P[i * D + c] = (ushort)((x < 0 ? 0 : ((P[x * D + c] + P[B[i] * D + c]) * (4 + K) - 2 * K * P[C[i] * D + c] + 4) >> 3) + d); }
        }
        static byte[] Bytes(byte[] b, ref int q, int N, int D, int from, Scratch w)
        {
            var P = new byte[N * D]; var A = w.A; for (int c = from; c < D; c++, q += N) for (int i = 0; i < N; i++) P[i * D + c] = (byte)(b[q + i] + (A[i] < 0 ? 0 : P[A[i] * D + c])); return P;
        }

        /// <summary>All streams of one mesh; the last few stay unpacked because they are asked for one after the other.</summary>
        public MeshData mesh(string k)
        {
            lock (last)
            {
                foreach (var h in last) if (h.Key == k) return h.Value; if (!(g[k] is Dict<object> e)) throw new KeyNotFoundException("missing " + k);
                int N = Int(e, "v"), T = Int(e, "t"), o = at0 + Int(e, "o"), s = Int(e, "s"), x = Int(e, "x"); var w = Room(N, T * 3 + 9); var r = new MeshData { i = Walk(b, o, N, T, s, x, Int(e, "f"), w) }; int q = o + s + x * 2; var I = r.i; var P = w.P;
                Ints(b, ref q, N, 3, (int)Dbl(e, "p", 4), w, P); double sc = Dbl(e, "p", 3); double p0 = Dbl(e, "p", 0), p1 = Dbl(e, "p", 1), p2 = Dbl(e, "p", 2); var p = r.p = new float[N * 3]; for (int i = 0; i < p.Length; i += 3) { p[i] = (float)(p0 + P[i] * sc); p[i + 1] = (float)(p1 + P[i + 1] * sc); p[i + 2] = (float)(p2 + P[i + 2] * sc); }
                { // directions: the shape of the mesh already gives a good guess
                    var S = w.S; Array.Clear(S, 0, N * 3); var n = r.n = new sbyte[N * 4]; int[] G = null; if (Yes(e["n"])) { G = w.G; var m = new Dictionary<ulong, int>(N); for (int i = 0; i < N; i++) { ulong h = P[i * 3] | (ulong)P[i * 3 + 1] << 16 | (ulong)P[i * 3 + 2] << 32; if (m.TryGetValue(h, out int f)) G[i] = f; else { m[h] = i; G[i] = i; } } }
                    for (int t = 0; t < I.Length; t += 3)
                    {
                        int a = (int)I[t], h = (int)I[t + 1], c = (int)I[t + 2], A = a * 3, H = h * 3, C = c * 3, ax = P[A], ay = P[A + 1], az = P[A + 2]; long ux = P[H] - ax, uy = P[H + 1] - ay, uz = P[H + 2] - az, vx = P[C] - ax, vy = P[C + 1] - ay, vz = P[C + 2] - az;
                        double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; if (G != null) { A = G[a] * 3; H = G[h] * 3; C = G[c] * 3; } S[A] += nx; S[A + 1] += ny; S[A + 2] += nz; S[H] += nx; S[H + 1] += ny; S[H + 2] += nz; S[C] += nx; S[C + 1] += ny; S[C + 2] += nz;
                    }
                    var oct = Oct.table; for (int i = 0; i < N; i++)
                    {
                        int f = (G != null ? G[i] : i) * 3; double X = S[f], Y = S[f + 1], Z = S[f + 2], l = Math.Abs(X) + Math.Abs(Y) + Math.Abs(Z); if (l == 0) l = 1; double u = X / l, v = Z / l; if (Y < 0) { double t = (1 - Math.Abs(v)) * (u >= 0 ? 1 : -1); v = (1 - Math.Abs(u)) * (v >= 0 ? 1 : -1); u = t; }
                        int d = oct[Round(u * 127) + Unz(b[q + i]) & 255 | (Round(v * 127) + Unz(b[q + N + i]) & 255) << 8]; n[i * 4] = (sbyte)d; n[i * 4 + 1] = (sbyte)(d >> 8); n[i * 4 + 2] = (sbyte)(d >> 16);
                    }
                    q += 2 * N;
                }
                if (Yes(e["u"])) { Ints(b, ref q, N, 2, (int)Dbl(e, "u", 3), w, P); double u0 = Dbl(e, "u", 0), u1 = Dbl(e, "u", 1), us = Dbl(e, "u", 2); var u = r.u = new float[N * 2]; for (int i = 0; i < u.Length; i += 2) { u[i] = (float)(u0 + P[i] * us); u[i + 1] = (float)(u1 + P[i + 1] * us); } }
                if (e.has("l")) { int l = Int(e, "l"); r.l = l < 0 ? Bytes(b, ref q, N, 1, 0, w) : new byte[N].fill((byte)l); }
                if (Yes(e["c"])) r.c = Bytes(b, ref q, N, 4, 0, w);
                if (Yes(e["j"])) { r.j = Bytes(b, ref q, N, 4, 0, w); var a = r.w = Bytes(b, ref q, N, 4, 1, w); for (int i = 0; i < a.Length; i += 4) a[i] = (byte)(255 - a[i + 1] - a[i + 2] - a[i + 3]); }
                last.Add(new KeyValuePair<string, MeshData>(k, r)); if (last.Count > 3) last.RemoveAt(0); return r;
            }
        }

        // ---- streams
        public bool has(string k)
        {
            if (m.has(k)) return true; int i = k.lastIndexOf("."); var e = g[k.slice(0, i)] as Dict<object>; string s = k.slice(i + 1); return e != null && ("pni".includes(s) || (s == "w" ? Yes(e["j"]) : s == "l" ? e.has("l") : Yes(e[s])));
        }

        object Get(string k)
        {
            if (!(m[k] is Dict<object> e))
            {
                int i = k.lastIndexOf("."); var r = mesh(k.slice(0, i)); switch (k.slice(i + 1)) { case "i": return r.i; case "p": return r.p; case "n": return r.n; case "u": return r.u; case "l": return r.l; case "c": return r.c; case "j": return r.j; case "w": return r.w; default: return null; }
            }
            int o = at0 + Int(e, "o"), n = Int(e, "n"); switch (e["t"] as string)
            {
                case "b": { int v = 0; var r = new byte[n]; for (int i = 0; i < n; i++) r[i] = (byte)(v += b[o + i]); return r; }
                case "s": // clips: every number continues the movement of the two before it
                    {
                        int c = Int(e, "c"), t = n * c, h = 1 << Int(e, "h"); var r = new short[t]; for (int j = 0; j < c; j++)
                        {
                            int v = 0, w = 0; for (int i = 0, p = o + j * n, q = j; i < n; i++, p++, q += c) { double d = (v - w) * 0.7 + 0.5; int f = (int)d; if (f > d) f--; int x = v + f + Unz(b[p] | b[p + t] << 8); w = i != 0 ? v : x; v = x; int z = v * h; r[q] = (short)(z > 32767 ? 32767 : z < -32767 ? -32767 : z); }
                        }
                        return r;
                    }
                case "w": { var r = new ushort[n]; for (int i = 0; i < n; i++) r[i] = (ushort)(b[o + i] | b[o + n + i] << 8); return r; }
                case "h": // square height field with plane prediction
                    {
                        int t = n * n; var r = new ushort[t]; for (int y = 0, i = 0; y < n; y++) for (int x = 0; x < n; x++, i++) { int w = x > 0 ? r[i - 1] : 0, a = y > 0 ? r[i - n] : 0, d = x > 0 && y > 0 ? r[i - n - 1] : 0; r[i] = (ushort)(a + w - d + Unz(b[o + i] | b[o + t + i] << 8)); }
                        return r;
                    }
                case "r": { var r = new byte[n]; Buffer.BlockCopy(b, o, r, 0, n); return r; } // as it is
                default: throw new FormatException("type " + e["t"]);
            }
        }
        T[] Get<T>(string k) { object o = Get(k); if (o == null) throw new KeyNotFoundException("missing " + k); if (o.GetType() != typeof(T[])) throw new InvalidCastException(k + " is " + o.GetType().Name + ", not " + typeof(T).Name + "[]"); return (T[])o; }

        public float[] f32(string k) => Get<float>(k);
        public sbyte[] i8(string k) => Get<sbyte>(k);
        public byte[] u8(string k) => Get<byte>(k);
        public ushort[] u16(string k) => Get<ushort>(k);
        public short[] i16(string k) => Get<short>(k);
        public uint[] u32(string k) => Get<uint>(k);
    }

    /// <summary>The bytes inside an 8 bit grey PNG with unfiltered rows.</summary>
    static class Png
    {
        /// <summary>The list can be longer than what is in it, see length.</summary>
        public static byte[] Bytes(byte[] f, out int length)
        {
            int Num(int p) => f[p] << 24 | f[p + 1] << 16 | f[p + 2] << 8 | f[p + 3];
            if (f.Length < 45 || Num(0) != unchecked((int)0x89504e47) || f[24] != 8 || f[25] != 0 || f[28] != 0) throw new FormatException("not an 8 bit grey PNG"); int W = Num(16), H = Num(20); byte[] z = f; int from = 0, to = 0;
            for (int p = 8; p + 12 <= f.Length;)
            {
                int n = Num(p); if (n < 0 || n > f.Length - p - 12) throw new FormatException("the file ends too early"); if (Num(p + 4) == 0x49444154)
                {
                    if (to == 0) { from = p + 8; to = from + n; } else { var a = new byte[to - from + n]; Buffer.BlockCopy(z, from, a, 0, to - from); Buffer.BlockCopy(f, p + 8, a, to - from, n); z = a; from = 0; to = a.Length; } // several parts belong together
                }
                p += 12 + n;
            }
            var o = new byte[checked(H * (W + 1))]; Inflate.Run(z, from + 2, to, o); for (int y = 0; y < H; y++) { if (o[y * (W + 1)] != 0) throw new FormatException("filtered rows"); Buffer.BlockCopy(o, y * (W + 1) + 1, o, y * W, W); } length = W * H; return o;
        }
    }

    /// <summary>Unpacks deflate (RFC 1951) into a list of known length.</summary>
    static class Inflate
    {
        static readonly int[] LB = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 }, LX = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        static readonly int[] DB = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 }, DX = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        static readonly byte[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
        const int Q = 10; // codes up to this length are found in one step

        /// <summary>A code: direct table for short ones (value * 16 + length), sorted values for the long ones.</summary>
        sealed class Code
        {
            readonly int[] quick = new int[1 << Q], count = new int[16], first = new int[16], start = new int[16], sorted = new int[288];
            public void Build(byte[] len, int at, int n)
            {
                Array.Clear(quick, 0, quick.Length); Array.Clear(count, 0, 16); for (int i = 0; i < n; i++) count[len[at + i]]++; count[0] = 0; int code = 0, sum = 0; var next = new int[16]; for (int l = 1; l < 16; l++) { code = (code + count[l - 1]) << 1; first[l] = code; start[l] = sum; next[l] = sum; sum += count[l]; if (code + count[l] > 1 << l) throw new FormatException("damaged code"); }
                for (int i = 0; i < n; i++) { int l = len[at + i]; if (l == 0) continue; int k = next[l]++; sorted[k] = i; if (l > Q) continue; int c = first[l] + k - start[l], r = 0; for (int j = 0; j < l; j++) r |= (c >> j & 1) << l - 1 - j; for (int e = i << 4 | l; r < 1 << Q; r += 1 << l) quick[r] = e; }
            }
            public int[] Table => quick;
            public int Long(uint bits, out int len) { int c = 0; for (int l = 1; l < 16; l++) { c = c << 1 | (int)(bits >> l - 1 & 1); int k = c - first[l]; if (k >= 0 && k < count[l]) { len = l; return sorted[start[l] + k]; } } throw new FormatException("damaged code"); }
        }

        static void Block(Code lit, Code dst, byte[] s, ref int i0, int end, ref ulong v0, ref int n0, ref int over, byte[] o, ref int w0)
        {
            int[] tl = lit.Table, td = dst.Table; ulong v = v0; int i = i0, n = n0, w = w0; for (; ; )
            {
                if (n < 48) { if (i + 8 <= end) { do { v |= (ulong)s[i++] << n; n += 8; } while (n <= 56); } else while (n <= 56) { if (i < end) v |= (ulong)s[i++] << n; else if (++over > 16) throw new FormatException("the data ends too early"); n += 8; } } // enough for one length and one distance
                int e = tl[(int)v & (1 << Q) - 1], l = e & 15, x; if (l != 0) x = e >> 4; else x = lit.Long((uint)v, out l); v >>= l; n -= l; if (x < 256) { o[w++] = (byte)x; continue; } if (x == 256) break;
                x -= 257; int k = LB[x] + ((int)v & (1 << LX[x]) - 1); v >>= LX[x]; n -= LX[x]; e = td[(int)v & (1 << Q) - 1]; l = e & 15; if (l != 0) x = e >> 4; else x = dst.Long((uint)v, out l); v >>= l; n -= l; int d = DB[x] + ((int)v & (1 << DX[x]) - 1); v >>= DX[x]; n -= DX[x];
                int f = w - d; if (f < 0 || k > o.Length - w) throw new FormatException("damaged data"); if (d >= k && k > 16) { Buffer.BlockCopy(o, f, o, w, k); w += k; } else for (int t = w + k; w < t;) o[w++] = o[f++];
            }
            v0 = v; i0 = i; n0 = n; w0 = w;
        }

        public static void Run(byte[] s, int i, int end, byte[] o)
        {
            Code lit = new Code(), dst = new Code(); var len = new byte[320]; ulong v = 0; int n = 0, w = 0; bool lastBlock; int over = 0; // v: the next n bits
            uint Bits(int k) { while (n < k) { if (i < end) v |= (ulong)s[i++] << n; else if (++over > 8) throw new FormatException("the data ends too early"); n += 8; } uint r = (uint)v & (1u << k) - 1; v >>= k; n -= k; return r; }
            do
            {
                lastBlock = Bits(1) != 0; uint type = Bits(2); if (type == 0) { Bits(n & 7); int k = (int)Bits(16); if ((k ^ 0xffff) != (int)Bits(16)) throw new FormatException("damaged data"); while (k > 0 && n >= 8) { o[w++] = (byte)Bits(8); k--; } if (k > end - i) throw new FormatException("the data ends too early"); Buffer.BlockCopy(s, i, o, w, k); i += k; w += k; continue; }
                if (type == 1) { for (int k = 0; k < 288; k++) len[k] = (byte)(k < 144 ? 8 : k < 256 ? 9 : k < 280 ? 7 : 8); lit.Build(len, 0, 288); for (int k = 0; k < 30; k++) len[k] = 5; dst.Build(len, 0, 30); }
                else if (type == 2)
                {
                    int a = (int)Bits(5) + 257, d = (int)Bits(5) + 1, c = (int)Bits(4) + 4; Array.Clear(len, 0, 19); for (int k = 0; k < c; k++) len[Order[k]] = (byte)Bits(3); var cl = new Code(); cl.Build(len, 0, 19); Array.Clear(len, 0, len.Length);
                    for (int k = 0; k < a + d;) { while (n < 16) { if (i < end) v |= (ulong)s[i++] << n; n += 8; } int e = cl.Table[(int)v & (1 << Q) - 1], l = e & 15; if (l == 0) throw new FormatException("damaged code"); v >>= l; n -= l; int x = e >> 4; if (x < 16) { len[k++] = (byte)x; continue; } int r = x == 16 ? 3 + (int)Bits(2) : x == 17 ? 3 + (int)Bits(3) : 11 + (int)Bits(7); byte z = x == 16 ? len[k - 1] : (byte)0; if (k + r > a + d) throw new FormatException("damaged code"); while (r-- > 0) len[k++] = z; }
                    lit.Build(len, 0, a); dst.Build(len, a, d);
                }
                else throw new FormatException("damaged data");
                Block(lit, dst, s, ref i, end, ref v, ref n, ref over, o, ref w);
            } while (!lastBlock); if (w != o.Length) throw new FormatException("the data ends too early");
        }
    }
}
