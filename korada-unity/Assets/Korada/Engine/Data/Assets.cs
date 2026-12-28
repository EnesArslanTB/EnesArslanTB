// Reads everything the game needs with several threads and builds the texture arrays. The first start takes a while; after that the finished arrays come from the cache folder.
using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Korada.Three;

namespace Korada
{
    public sealed class Packs
    {
        public Pack world, props, trees, hero, raiders, beasts, wear, cars, folk; internal static readonly string[] Names = { "props", "world", "trees", "hero", "raiders", "beasts", "wear", "cars", "folk" };
        public Pack this[string k]
        {
            get { switch (k) { case "world": return world; case "props": return props; case "trees": return trees; case "hero": return hero; case "raiders": return raiders; case "beasts": return beasts; case "wear": return wear; case "cars": return cars; case "folk": return folk; default: return null; } }
            internal set { switch (k) { case "world": world = value; break; case "props": props = value; break; case "trees": trees = value; break; case "hero": hero = value; break; case "raiders": raiders = value; break; case "beasts": beasts = value; break; case "wear": wear = value; break; case "cars": cars = value; break; case "folk": folk = value; break; } }
        }
    }
    /// <summary>a: colour + roughness or coverage, n: normal + metal or height. The bytes are in userData (Blocks).</summary>
    public sealed class TexPair { public DataArrayTexture a, n; }
    /// <summary>t ground, v vehicles, h things in the hand, c raiders, w clothes, f leaves, hero the player, g travellers, b animals, p everything standing around.</summary>
    public sealed class TexSet { public TexPair t, v, h, c, w, f, hero, g, b, p; }
    public sealed class Loaded { public Packs packs; public TexSet tex; public Pixels m1, m2; public double texBytes; public bool bc = true; }

    /// <summary>Work that goes on in the background. Look at it once a frame; result and error are complete as soon as done is true.</summary>
    public sealed class LoadJob
    {
        public double progress; public volatile bool done, cacheWritten; public Exception error; public Loaded result; public int fromCache; internal Action stop;
        /// <summary>Gives up; done follows a moment later, with an error.</summary>
        public void cancel() => stop?.Invoke();
    }

    public static class Assets
    {
        public static readonly string[] FOL = { "tree", "shrub", "herb" };
        public static int threads; // 0: one less than the machine has, at most 10
        public static double aniso = 8; // how sharp surfaces seen from the side stay

        /// <summary>Starts to load everything. texScale: 1, or 0.5 for textures of half the size. Call it on the main thread, it makes the texture objects.</summary>
        public static LoadJob Start(double texScale, bool useCache = true) => new Loader(texScale, useCache).Go();

        /// <summary>The same, but waits until everything is there.</summary>
        public static Loaded loadAll(double texScale, Action<double> onProgress = null)
        {
            var j = Start(texScale); while (!j.done) { onProgress?.Invoke(j.progress); Thread.Sleep(10); } if (j.error != null) ExceptionDispatchInfo.Capture(j.error).Throw(); onProgress?.Invoke(1); return j.result;
        }

        /// <summary>One sheet pair and the layers that are cut out of it. tile 0: the whole sheet is one layer.</summary>
        sealed class Sheet { public Set set; public string a, n; public int first, count, tile, wait; public Raw A, N; public double share; }

        /// <summary>One pair of arrays.</summary>
        sealed class Set
        {
            public string name; public TexPair to; public int sizeA, sizeN, layers, wait; public bool clamp, built; public Func<int, (int a, double cover, int n)> mode; public readonly List<Sheet> sheets = new List<Sheet>(); public Blocks a, n; public string keyA, keyN;
            public double Weight => ((double)sizeA * sizeA + (double)sizeN * sizeN) * layers;
        }

        sealed class Loader
        {
            readonly LoadJob job = new LoadJob(); readonly Loaded o = new Loaded { packs = new Packs(), tex = new TexSet() }; readonly double scale; readonly string cache; readonly List<Set> sets = new List<Set>(); readonly Room room = new Room();
            readonly object gate = new object(); readonly Queue<Action> ready = new Queue<Action>(); readonly List<Sheet> closed = new List<Sheet>(); int left, open, most, alive; bool stop; double sum; // left: jobs that are not finished. closed: sheets nobody has started with
            public Loader(double scale, bool useCache) { this.scale = scale; cache = useCache ? Files.cache : null; }

            public LoadJob Go()
            {
                job.stop = () => Fail(new OperationCanceledException("loading was stopped")); var X = o.tex; (int, double, int) Plain(int l) => (0, 0, 1);
                X.t = Add("t", 13, 1024, 1024, false, l => (0, 0, 3), 1024, 12, ("t_a3", "t_n3")); // ground
                X.v = Add("v", 8, 2048, 1024, false, Plain, 0, 0, List(8, i => ("v_a" + i, "v_n" + i))); // vehicles
                X.h = Add("h", 11, 1024, 1024, false, Plain, 1024, 11); X.c = Add("c", 3, 1024, 1024, false, Plain, 1024, 3); X.w = Add("w", 4, 1024, 1024, false, Plain, 1024, 4); // things in the hand, raiders, clothes
                X.f = Add("f", FOL.Length, 1024, 1024, true, l => (5, FOL[l] == "herb" ? 1.5 : FOL[l] == "shrub" ? 1.3 : 1.22, 4), 0, 0, List(FOL.Length, i => ("f_a_" + FOL[i], "f_n_" + FOL[i]))); // leaves
                X.hero = Add("hero", 3, 2048, 1024, false, l => l < 2 ? (0, 0, 1) : (2, 1.25, 1), 0, 0, List(3, i => ("hero_a" + i, "hero_n" + i))); X.g = Add("g", 3, 1024, 1024, false, l => l < 2 ? (0, 0, 1) : (2, 1.15, 1), 0, 0, List(3, i => ("g_a" + i, "g_n" + i))); // the player and the travellers: skin, cloth, then hair or cut edges
                X.b = Add("b", 6, 1024, 1024, false, l => (2, l == 1 ? 1.25 : l == 5 ? 1.12 : 0, 4), 1024, 6); // animals
                X.p = Add("p", 112, 512, 512, false, Plain, 512, 112); // walls, wood, metal and everything standing around; how many there are is in the pack
                sum = 0; foreach (var s in sets) sum += s.Weight; int n = threads > 0 ? threads : Math.Max(1, Math.Min(10, Environment.ProcessorCount - 1)); most = Math.Max(2, Math.Min(5, n / 2 + 1));
                foreach (var k in Packs.Names) Do(() => { var p = PackIO.loadPack("data/" + k + ".png"); lock (gate) o.packs[k] = p; if (k == "props") Count(p); Step(0.01); });
                Do(() => { o.m1 = Read("m1", WebP.Decode); Step(0.01); }); Do(() => { o.m2 = Read("m2", WebP.Decode); Step(0.01); }); foreach (var s in sets) if (s.name != "p") Do(() => Begin(s));
                alive = n; for (int i = 0; i < n; i++) { var t = new Thread(Work, 1 << 20) { IsBackground = true, Name = "Korada loading " + i }; Quiet(t, ThreadPriority.BelowNormal); t.Start(); } return job;
            }

            static T Read<T>(string name, Func<byte[], T> f) { string p = "tex/" + name + ".webp"; var b = Files.read(p); try { return f(b); } catch (FormatException e) { throw new FormatException(p + ": " + e.Message, e); } }
            static (string, string)[] List(int n, Func<int, (string, string)> f) { var o = new (string, string)[n]; for (int i = 0; i < n; i++) o[i] = f(i); return o; }

            /// <summary>tile and count: layers cut out of sheets of 2048 pixels, name_a0 and so on. whole: sheets that are one layer each, after those.</summary>
            TexPair Add(string name, int layers, double sizeA, double sizeN, bool clamp, Func<int, (int, double, int)> mode, int tile, int count, params (string a, string n)[] whole)
            {
                var s = new Set { name = name, layers = layers, sizeA = TextureBuilder.Size(sizeA, scale), sizeN = TextureBuilder.Size(sizeN, scale), clamp = clamp, mode = mode }; sets.Add(s); if (tile > 0) Cut(s, tile, count); for (int i = 0; i < whole.Length; i++) s.sheets.Add(new Sheet { set = s, a = whole[i].a, n = whole[i].n, first = count + i, count = 1 });
                DataArrayTexture Make(int size, bool srgb) => new DataArrayTexture(size, size, layers) { name = name + (srgb ? ".a" : ".n"), srgb = srgb, minFilter = THREE.LinearMipmapLinearFilter, magFilter = THREE.LinearFilter, wrapS = clamp ? THREE.ClampToEdgeWrapping : THREE.RepeatWrapping, wrapT = clamp ? THREE.ClampToEdgeWrapping : THREE.RepeatWrapping, generateMipmaps = false, anisotropy = clamp ? Math.Min(2, aniso) : aniso };
                return s.to = new TexPair { a = Make(s.sizeA, true), n = Make(s.sizeN, false) };
            }
            static void Cut(Set s, int tile, int count) { int all = (2048 / tile) * (2048 / tile); for (int i = 0; i * all < count; i++) s.sheets.Add(new Sheet { set = s, a = s.name + "_a" + i, n = s.name + "_n" + i, first = i * all, count = Math.Min(all, count - i * all), tile = tile }); }

            // the number of layers of the last pair stands in one of the packs
            void Count(Pack p) { var s = sets.Find(x => x.name == "p"); int n = ((Arr<object>)((Dict<object>)p.head)["layers"]).length; if (n != s.layers) { s.sheets.Clear(); Cut(s, 512, n); s.layers = s.to.a.depth = s.to.n.depth = n; } Do(() => Begin(s)); }

            // ---- who does what
            void Do(Action a) { lock (gate) { ready.Enqueue(a); left++; Monitor.Pulse(gate); } }
            void Step(double part) { lock (gate) job.progress = Math.Min(0.995, job.progress + part); }
            void Fail(Exception e) { lock (gate) { if (!stop && !job.done) job.error = e; stop = true; Monitor.PulseAll(gate); } }

            void Work()
            {
                try
                {
                    for (; ; )
                    {
                        Action a = null; Sheet s = null; lock (gate)
                        {
                            while (true) { if (stop || left == 0) return; if (ready.Count > 0) { a = ready.Dequeue(); break; } if (closed.Count > 0 && open < most) { s = closed[0]; closed.RemoveAt(0); open++; break; } Monitor.Wait(gate); }
                        }
                        if (a != null) a(); else Open(s); lock (gate) if (--left == 0) Monitor.PulseAll(gate);
                    }
                }
                catch (Exception e) { Fail(e); }
                finally { if (Interlocked.Decrement(ref alive) == 0) Finish(); }
            }

            static void Quiet(Thread t, ThreadPriority p) { try { t.Priority = p; } catch (Exception) { } } // not every system has priorities

            void Finish() // the last one out
            {
                room.Dispose(); if (job.error == null) { foreach (var s in sets) { s.to.a.userData = s.a; s.to.n.userData = s.n; o.texBytes += s.Weight * 1.33; } job.result = o; job.progress = 1; } bool write = job.error == null && cache != null; List<Action> late = null;
                if (write) { late = new List<Action>(); foreach (var s in sets) if (s.built) { Blocks a = s.a, n = s.n; byte[][] ma = (byte[][])a.mip.Clone(), mn = (byte[][])n.mip.Clone(); string ka = s.keyA, kn = s.keyN, name = s.name; late.Add(() => { TextureCache.Write(cache, name + "_a", ka, a, ma); TextureCache.Write(cache, name + "_n", kn, n, mn); }); } } // whoever gets the result may drop the bytes at once
                sets.Clear(); closed.Clear(); ready.Clear(); lock (gate) job.done = true; if (write) { Quiet(Thread.CurrentThread, ThreadPriority.Lowest); for (int i = 0; i < late.Count; i++) { late[i](); late[i] = null; } } job.cacheWritten = true;
            }

            // ---- the way of one pair of arrays
            void Begin(Set s)
            {
                if (cache != null)
                {
                    string A = "", N = ""; foreach (var h in s.sheets) for (int i = 0; i < h.count; i++) { var m = s.mode(h.first + i); if (i == 0) { long a = Files.Size("tex/" + h.a + ".webp"), n = Files.Size("tex/" + h.n + ".webp"); A += $"{h.a} {a} {h.n} {n} {h.tile} "; N += $"{h.n} {n} {h.tile} "; } A += $"{m.a} {(int)(m.cover * 1000)} "; N += m.n + " "; } // from what and how it was made
                    s.keyA = A; s.keyN = N; s.a = TextureCache.Read(cache, s.name + "_a", A, s.sizeA, s.layers, true, s.clamp); if (s.a != null) s.n = TextureCache.Read(cache, s.name + "_n", N, s.sizeN, s.layers, false, s.clamp); if (s.n != null) { lock (gate) job.fromCache += 2; Step(0.88 * s.Weight / sum); return; }
                }
                s.built = true; s.wait = s.sheets.Count; s.a = TextureBuilder.Empty(s.sizeA, s.layers, true, s.clamp); s.n = TextureBuilder.Empty(s.sizeN, s.layers, false, s.clamp);
                lock (gate) { foreach (var h in s.sheets) { h.share = 0.88 * s.Weight / sum * h.count / s.layers; closed.Add(h); left++; } closed.Sort((x, y) => y.share.CompareTo(x.share)); Monitor.PulseAll(gate); } // the longest first
            }
            void Open(Sheet h)
            {
                h.wait = 2; Do(() => { h.N = Read(h.n, f => WebP.Green(f, room)); Decoded(h, 0.15); }); h.A = Read(h.a, f => WebP.Rgba(f, room)); Decoded(h, 0.25);
            }
            void Decoded(Sheet h, double part)
            {
                Step(h.share * part); if (Interlocked.Decrement(ref h.wait) != 0) return; h.wait = h.count * 2; var s = h.set; int per = h.tile > 0 ? 2048 / h.tile : 1, rows = h.tile > 0 ? h.A.height / h.tile : 1;
                for (int i = 0; i < h.count; i++)
                {
                    int l = h.first + i; double x = i % per / (double)per, y = i / per / (double)rows; var m = s.mode(l);
                    Do(() => { TextureBuilder.Tile(s.a, l, h.A, h.N, x, y, 1.0 / per, 1.0 / rows, m.a, m.cover, room); Made(h, 0.4 / h.count); }); Do(() => { TextureBuilder.Tile(s.n, l, h.A, h.N, x, y, 1.0 / per, 1.0 / rows, m.n, 0, room); Made(h, 0.2 / h.count); });
                }
            }
            void Made(Sheet h, double part)
            {
                Step(h.share * part); if (Interlocked.Decrement(ref h.wait) != 0) return; Drop(h); Interlocked.Decrement(ref h.set.wait); lock (gate) { open--; Monitor.Pulse(gate); }
            }
            unsafe void Drop(Sheet h) { room.Give(h.A.memory); room.Give(h.N.memory); h.A = h.N = default; }
        }
    }
}
