// Where the game's files come from, and the small text files that hold the player's settings and saved game.
using System;
using System.IO;
using System.Text;

namespace Korada
{
    /// <summary>How files are read. Paths are relative to the game folder: "data/world.png". Everything in here is called from worker threads.</summary>
    public static class Files
    {
        public static Func<string, byte[]> read;
        public static Func<string, bool> exists;
        public static Func<string, long> size; // optional: tells the size without reading the file, which makes a start from the cache quicker
        public static string cache; // folder for finished texture arrays, null: none

        /// <summary>Everything from a plain folder.</summary>
        public static void From(string folder, string cacheFolder = null)
        {
            string At(string p) => Path.Combine(folder, p.Replace('/', Path.DirectorySeparatorChar));
            read = p => File.ReadAllBytes(At(p)); exists = p => File.Exists(At(p)); size = p => new FileInfo(At(p)).Length; cache = cacheFolder;
        }

        /// <summary>Size of a file; without a size function it has to be read.</summary>
        public static long Size(string path) => size != null ? size(path) : read(path).Length;
    }

    /// <summary>One small text file for every key. Nothing in here ever throws: a disk that is full or locked only means that nothing is kept.</summary>
    public static partial class Store
    {
        public static string folder; static readonly object gate = new object();

        /// <summary>The text kept under a name, or null.</summary>
        public static string Text(string key)
        {
            lock (gate) try { string f = At(key); return File.Exists(f) ? File.ReadAllText(f) : File.Exists(f + ".new") ? File.ReadAllText(f + ".new") : null; } catch { return null; }
        }

        /// <summary>Keeps a text. False when it did not work; what was there before is then still there.</summary>
        public static bool Put(string key, string text)
        {
            string t = null; lock (gate) try
            {
                Directory.CreateDirectory(folder); string f = At(key), n = f + ".new"; t = f + ".tmp"; var b = new UTF8Encoding(false).GetBytes(text ?? "");
                using (var s = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None)) { s.Write(b, 0, b.Length); s.Flush(true); } // complete and on the disk before the old one goes
                if (!File.Exists(f)) { File.Move(t, f); File.Delete(n); return true; } File.Delete(n); File.Move(t, n); // only a complete text ever gets the name .new
                try { File.Replace(n, f, null); } catch { if (!File.Exists(n)) throw; File.Delete(f); File.Move(n, f); } // not every disk can swap in one step: should this stop half way, Text() finds the .new file
                return true;
            }
            catch { try { if (t != null) File.Delete(t); } catch { } return false; }
        }

        public static void del(string key) { lock (gate) try { string f = At(key); File.Delete(f + ".tmp"); File.Delete(f + ".new"); File.Delete(f); } catch { } }

        static string At(string key) => Path.Combine(folder, Name(key) + ".txt");

        /// <summary>A name every file system takes: a-z 0-9 . - _ stay, everything else becomes %XX. Capitals too, because some systems do not tell them apart.</summary>
        internal static string Name(string key)
        {
            var o = new StringBuilder(); foreach (byte c in Encoding.UTF8.GetBytes(key ?? "")) if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || (c == '.' && o.Length > 0)) o.Append((char)c); else o.Append('%').Append(c.ToString("X2"));
            string s = o.ToString(), w = s.Split('.')[0]; if (w == "con" || w == "prn" || w == "aux" || w == "nul" || (w.Length == 4 && (w.StartsWith("com", StringComparison.Ordinal) || w.StartsWith("lpt", StringComparison.Ordinal)))) s = "%" + ((int)s[0]).ToString("X2") + s.Substring(1); return s; // names Windows keeps for itself
        }
    }
}
