using System; using System.IO; using Korada.Dom;
static class One
{
    public static void Run(string[] a)
    {
        var bk = new FontBook(); bk.Load(File.ReadAllBytes(Snap.D + "fnt/jost.bytes")); int s = int.Parse(a[2]), w = a.Length > 3 ? int.Parse(a[3]) : 400; var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(a[1], 0, 1, 0, r); var p = new PathData(); f.set[r.f[0]].AddTo(p, r.g[0], f.size, 0, 0, 0); int k = 0; for (int i = 0; i < p.n; i++) { int c = p.ops[i] == PathData.Op.Close ? 0 : p.ops[i] == PathData.Op.Quad ? 4 : 2; Console.Write(p.ops[i] + " "); for (int j = 0; j < c; j++) Console.Write(p.pt[k++].ToString("0.###") + " "); Console.WriteLine(); }
        p.Around(Mat.Id, out double x0, out double y0, out double x1, out double y1); int X = (int)Math.Floor(x0), Y = (int)Math.Floor(y0), W = (int)Math.Ceiling(x1) - X, H = (int)Math.Ceiling(y1) - Y; var scan = new Scan(); var B = new byte[W * H]; scan.Begin(); scan.Add(p, Mat.Id, X, Y); scan.Sweep(W, H, B, 0, W, false); for (int y = 0; y < H; y++) { for (int x = 0; x < W; x++) Console.Write(B[y * W + x].ToString().PadLeft(4)); Console.WriteLine(); }
    }
}
