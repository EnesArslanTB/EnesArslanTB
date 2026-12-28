using System; using System.Collections.Generic; using System.IO; using System.Linq; using Korada.Dom;
/// Every glyph at many sizes and quarter positions: the scan converter against exact areas. Finds letters with missing or extra parts.
static class Glyphs
{
    public static void Run(string[] a)
    {
        var bk = new FontBook(); bk.Load(File.ReadAllBytes(Snap.D + "fnt/jost.bytes")); var scan = new Scan(); var ras = new Raster(); double lim = a.Length > 1 ? double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 0.35; int bad = 0, all = 0; var seen = new Dictionary<string, int>();
        string text = "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZXWQabcçdefgğhıijklmnoöprsştuüvyzxwq0123456789.,:;!?%+-–—×°'’\"()/&_→λ·…";
        foreach (int w in new[] { 400, 500, 600, 700 }) for (int s = 9; s <= 40; s++)
            {
                var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(text, 0, text.Length, 0, r); for (int i = 0; i < r.n; i++) for (int sub = 0; sub < 4; sub++)
                    {
                        if (r.g[i] == 0 || r.f[i] == 255) continue; var p = new PathData(); f.set[r.f[i]].AddTo(p, r.g[i], f.size, sub * 0.25, 0, 0); if (p.n == 0) continue; var po = new Poly(); p.Flatten(po, Mat.Id, 0.005); if (!po.Bounds(out double x0, out double y0, out double x1, out double y1)) continue; int X = (int)Math.Floor(x0) - 1, Y = (int)Math.Floor(y0) - 1, W = (int)Math.Ceiling(x1) + 1 - X, H = (int)Math.Ceiling(y1) + 1 - Y; var A = new byte[W * H]; var B = new byte[W * H]; ras.Begin(W, H); po.Fill(ras, X, Y); ras.Sweep(A, 0, W); scan.Begin(); scan.Add(p, Mat.Id, X, Y); scan.Sweep(W, H, B, 0, W, false);
                        double worst = 0; long sa = 0, sb = 0; for (int k = 0; k < W * H; k++) { worst = Math.Max(worst, Math.Abs(A[k] - B[k]) / 255.0); sa += A[k]; sb += B[k]; } all++; if (worst > lim) { bad++; string c = text.Substring(Math.Min(i, text.Length - 1), 1); seen.TryGetValue(c, out int z); seen[c] = z + 1; if (z == 0) Console.WriteLine($"{c} weight {w} size {s} sub {sub}: worst {worst:0.00}, ink {sb / (double)sa:0.00}"); }
                    }
            }
        Console.WriteLine($"{all} drawn, {bad} with a pixel off by more than {lim}: " + string.Join(" ", seen.OrderByDescending(q => q.Value).Select(q => q.Key + ":" + q.Value)));
    }
}
