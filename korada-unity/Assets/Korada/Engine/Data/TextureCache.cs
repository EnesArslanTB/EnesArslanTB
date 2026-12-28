// Finished texture arrays on disk, one file for each. A file that is damaged, old or made from other pictures counts as not there. Nothing that goes wrong while writing matters.
using System;
using System.IO;

namespace Korada
{
    internal static unsafe class TextureCache
    {
        const uint Magic = 0x3154414b; const int Version = 1, Head = 64; // raise the version when arrays are built in another way

        static string Path(string folder, string name, int size) => System.IO.Path.Combine(folder, name + "_" + size + ".tex");
        static ulong Hash(string s) { ulong h = 14695981039346656037; foreach (char c in s) h = (h ^ c) * 1099511628211; return h; }

        /// <summary>Quick check sum over all bytes, 32 at a time.</summary>
        static ulong Sum(byte[] d, ulong h)
        {
            const ulong P = 0x9e3779b185ebca87, Q = 0xc2b2ae3d27d4eb4f; ulong a = h + P, b = h ^ Q, c = h + Q, e = h ^ P; int n = d.Length, i = 0; fixed (byte* p = d)
            {
                for (; i + 32 <= n; i += 32) { ulong* q = (ulong*)(p + i); a = (a ^ q[0]) * P; b = (b ^ q[1]) * P; c = (c ^ q[2]) * P; e = (e ^ q[3]) * P; a ^= a >> 29; b ^= b >> 29; c ^= c >> 29; e ^= e >> 29; }
                for (; i < n; i++) a = (a ^ p[i]) * P;
            }
            h = (a ^ b >> 7) * Q; h = (h ^ h >> 32 ^ c) * Q; h = (h ^ h >> 32 ^ e) * Q; return h ^ h >> 32 ^ (ulong)n;
        }

        static byte[] Header(string key, Blocks o, ulong sum, long bytes)
        {
            var h = new byte[Head]; fixed (byte* p = h) { var u = (uint*)p; u[0] = Magic; u[1] = (uint)Version; u[2] = (uint)o.size; u[3] = (uint)o.layers; u[4] = (uint)o.mips; u[5] = (o.srgb ? 1u : 0) | (o.clamp ? 2u : 0); var l = (ulong*)(p + 24); l[0] = Hash(key); l[1] = sum; l[2] = (ulong)bytes; }
            return h;
        }
        static bool Fill(Stream s, byte[] d) { for (int i = 0; i < d.Length;) { int n = s.Read(d, i, Math.Min(d.Length - i, 1 << 22)); if (n <= 0) return false; i += n; } return true; }

        /// <summary>The array, or null when there is no good file. key: everything it was made from.</summary>
        public static Blocks Read(string folder, string name, string key, int size, int layers, bool srgb, bool clamp)
        {
            try
            {
                string f = Path(folder, name, size); if (!File.Exists(f)) return null; using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan))
                {
                    var h = new byte[Head]; if (!Fill(s, h)) return null; var o = new Blocks { size = size, layers = layers, srgb = srgb, clamp = clamp }; while (size >> o.mips > 0) o.mips++; long bytes = 0; for (int m = 0; m < o.mips; m++) bytes += (long)o.LayerBytes(m) * layers; ulong want = BitConverter.ToUInt64(h, 32); var w = Header(key, o, want, bytes);
                    for (int i = 0; i < Head; i++) if (h[i] != w[i]) return null; if (s.Length != Head + bytes) return null; ulong sum = 0; o.mip = new byte[o.mips][]; for (int m = 0; m < o.mips; m++) { var d = o.mip[m] = new byte[o.LayerBytes(m) * layers]; if (!Fill(s, d)) return null; sum = Sum(d, sum); } return sum == want ? o : null;
                }
            }
            catch (Exception) { return null; }
        }

        /// <summary>mip: the bytes, because o.mip may be empty by now.</summary>
        public static void Write(string folder, string name, string key, Blocks o, byte[][] mip)
        {
            string t = null; try
            {
                Directory.CreateDirectory(folder); string f = Path(folder, name, o.size); t = f + ".tmp"; long bytes = 0; ulong sum = 0; foreach (var d in mip) { bytes += d.Length; sum = Sum(d, sum); } if (!Enough(folder, bytes)) return;
                using (var s = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None, 1)) { s.Write(Header(key, o, sum, bytes), 0, Head); foreach (var d in mip) for (int i = 0; i < d.Length; i += 1 << 22) s.Write(d, i, Math.Min(d.Length - i, 1 << 22)); } if (File.Exists(f)) File.Delete(f); File.Move(t, f);
            }
            catch (Exception) { try { if (t != null) File.Delete(t); } catch (Exception) { } }
        }
        static bool Enough(string folder, long bytes) { try { return new DriveInfo(System.IO.Path.GetPathRoot(System.IO.Path.GetFullPath(folder))).AvailableFreeSpace > bytes + (512L << 20); } catch (Exception) { return true; } } // never fill the last half gigabyte
    }
}
