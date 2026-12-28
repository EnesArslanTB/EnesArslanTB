using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using Korada; using Korada.Dom;
/// Paints the captured pages with the engine and compares them with the browser's pictures.
static class Pic
{
    const string D = Snap.D; static UiTexture Tex(string f, string n) { var a = Png.Read(D + f, out int w, out int h); for (int i = 0; i < a.Length; i += 4) { int k = a[i + 3]; for (int c = 0; c < 3; c++) a[i + c] = (byte)((a[i + c] * k + 127) / 255); } return new UiTexture(n, w, h, a); }
    static UiTexture sheet, canvas, paper; public static void Images(Document d) { sheet ??= Tex("snap/sheet.png", "sheet.png"); canvas ??= Tex("out/canvas.png", "canvas.webp"); paper ??= Tex("out/paper.png", "paper.webp"); d.SetImage("/sheet.png", sheet); d.SetImage("ui/canvas.webp", canvas); d.SetImage("ui/paper.webp", paper); }
    public static void Setup() { Snap.Images_ = Images; Snap.Pixels = Canv.Pixels; } public static byte[] Paint(Document d, int w, int h) { var f = d.Render(); var b = new byte[w * h * 4]; for (int i = 0; i < b.Length; i += 4) { b[i] = b[i + 1] = b[i + 2] = 128; b[i + 3] = 255; } UiSoft.Draw(f, b, w, h); return b; }
    public static void Run(string[] a)
    {
        string re = a.Length > 1 ? a[1] : "."; int show = a.Length > 2 ? int.Parse(a[2]) : 6; Snap.Still = true; Snap.Images_ = Images; Snap.Pixels = Canv.Pixels; Directory.CreateDirectory(D + "out/pic"); double worst = 0, sum = 0; int pages = 0; var lines = new List<(double, string)>(); foreach (var n in Snap.Names(re))
        {
            Document d; List<Element> L; byte[] m; int w, h; var ck = Stopwatch.StartNew(); try { d = Snap.Load(n, out L); var r0 = Png.Read(D + "ref/" + n + ".png", out w, out h); double t0 = ck.Elapsed.TotalMilliseconds; m = Paint(d, w, h); double t1 = ck.Elapsed.TotalMilliseconds - t0; _ = t1; } catch (Exception x) { Console.WriteLine(n + " CRASH " + x.GetType().Name + " " + x.Message + "\n" + string.Join("\n", (x.StackTrace ?? "").Split('\n').Take(10))); continue; }
            var r = Png.Read(D + "ref/" + n + ".png", out w, out h); long tot = 0; int c2 = 0, c8 = 0, c32 = 0; var df = new byte[w * h * 4]; int G = 48, gw = (w + G - 1) / G, gh = (h + G - 1) / G; var cell = new long[gw * gh]; for (int i = 0, p = 0; i < w * h; i++, p += 4) { int e = Math.Max(Math.Abs(r[p] - m[p]), Math.Max(Math.Abs(r[p + 1] - m[p + 1]), Math.Abs(r[p + 2] - m[p + 2]))); tot += e; if (e > 2) c2++; if (e > 8) c8++; if (e > 32) c32++; for (int c = 0; c < 3; c++) df[p + c] = (byte)Math.Min(255, 4 * Math.Abs(r[p + c] - m[p + c])); df[p + 3] = 255; if (e > 2) cell[i / w / G * gw + i % w / G] += e; }
            Png.Write(D + "out/pic/" + n + ".png", m, w, h); Png.Write(D + "out/pic/" + n + "_d.png", df, w, h); double mean = tot / (double)(w * h); pages++; sum += mean; var f = d.Render(); lines.Add((mean, $"{n,-24} mean {mean:0.0000}  >2: {100.0 * c2 / w / h:0.000}%  >8: {100.0 * c8 / w / h:0.000}%  >32: {100.0 * c32 / w / h:0.000}%  quads {f.vertexCount / 4} batches {f.batchCount} tiles {d.painter.Pages.Count} pages {d.painter.Pages.Pages}"));
            Console.WriteLine(lines[lines.Count - 1].Item2); foreach (var q in Enumerable.Range(0, gw * gh).Where(i => cell[i] > 0).OrderByDescending(i => cell[i]).Take(show)) { int x = q % gw * G + G / 2, y = q / gw * G + G / 2; Console.WriteLine($"     {cell[q],7} at {q % gw * G},{q / gw * G}  {d.painter.Hit(x, y)}"); }
        }
        if (pages > 1) { Console.WriteLine($"{pages} pages, mean {sum / pages:0.0000}"); foreach (var q in lines.OrderByDescending(x => x.Item1).Take(12)) Console.WriteLine("  worst " + q.Item2); }
    }
}
