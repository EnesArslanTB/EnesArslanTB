using System; using System.Collections.Generic; using System.IO; using System.Text.Json; using System.Linq; using Korada.Dom;
static class Fit {
  // exact position search for single letters of one line
  public static void Run(string[] a) {
    string D = "/tmp/claude-0/s/501060920150/scratchpad/dom/"; var bk = new FontBook(); bk.Load(File.ReadAllBytes(D + "fnt/jost.bytes")); var px = Png.Read(D + "out/text.png", out int W, out int H); var js = JsonDocument.Parse(File.ReadAllText(D + "out/text.json")).RootElement; int want = int.Parse(a[1]); string col = a[2];
    foreach (var e in js.EnumerateArray()) {
      string t = e.GetProperty("t").GetString(), cs = e.GetProperty("c").GetString(); int s = e.GetProperty("s").GetInt32(), w = e.GetProperty("w").GetInt32(); if (s != want || cs != col) continue; double x0 = e.GetProperty("x").GetDouble(), y0 = e.GetProperty("y").GetDouble(); int C = Convert.ToInt32(cs.Substring(1, 2), 16); var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(t, 0, t.Length, 0, r); var ras = new Raster();
      for (int i = 0; i < r.n; i++) { if (r.g[i] == 0 || t[i] == ' ') continue; double X = x0 + r.x[i], Y = y0 + f.ascent; var p = new PathData(); f.set[r.f[i]].AddTo(p, r.g[i], s, 0, 0, 0); var po = new Poly(); p.Flatten(po, Mat.Id, 0.005); po.Bounds(out double bx0, out double by0, out double bx1, out double by1);
        double best = 1e9; int bdx = 0, bdy = 0; for (int dy = -32; dy <= 32; dy += 4) for (int dx = -48; dx <= 48; dx += 2) { double ox = X + dx / 64.0, oy = Y + dy / 64.0; int l = (int)Math.Floor(ox + bx0) - 1, tp = (int)Math.Floor(oy + by0) - 1, ww = (int)Math.Ceiling(ox + bx1) + 1 - l, hh = (int)Math.Ceiling(oy + by1) + 1 - tp; ras.Begin(ww, hh); po.Fill(ras, l - ox, tp - oy); var m = new byte[ww * hh]; ras.Sweep(m, 0, ww); double sum = 0; int n = 0; for (int y = 0; y < hh; y++) for (int x = 1; x < ww - 1; x++) { double v = px[((tp + y) * W + l + x) * 4]; double q = (v - 128) / (C - 128.0), z = m[y * ww + x] / 255.0; z = z + (1 - z) * z * 0.0; sum += Math.Abs(q - z); n++; } sum /= n; if (sum < best) { best = sum; bdx = dx; bdy = dy; } }
        Console.WriteLine($"{t[i]} x {X:F3} frac {X - Math.Floor(X):F3} best dx {bdx}/64 -> {(X + bdx / 64.0) - Math.Floor(X + bdx / 64.0):F3} dy {bdy}/64 -> {(Y + bdy / 64.0):F3} err {best:F4}"); }
      break;
    }
  }
}
