using System; using System.IO; using System.Text.Json; using Korada.Dom;
static class Exact {
  // exact area of a glyph for comparison, and its outline
  public static void Run(string[] a) {
    string D = "/tmp/claude-0/s/501060920150/scratchpad/dom/"; var bk = new FontBook(); bk.Load(File.ReadAllBytes(D + "fnt/jost.bytes")); int size = int.Parse(a[1]), wt = int.Parse(a[2]); char c = a[3][0]; int sub = int.Parse(a[4]); var f = FontInst.Get(bk, "Jost", wt, size, false, false); var r = new Run(); f.Shape(a[3], 0, 1, 0, r); var o = f.set[r.f[0]].Shape(r.g[0]); double k = size / (double)f.set[r.f[0]].upem; int s = 0; foreach (int e in o.end) { Console.WriteLine("contour"); for (int i = s; i < e; i++) Console.WriteLine($"  {o.x[i] * k + sub * .25:F4} {-o.y[i] * k:F4} {(o.on[i] ? "" : "c")}"); s = e; }
    var m = bk.Draw(f.set[r.f[0]], r.g[0], size, sub, false); Console.WriteLine($"{m.x},{m.y} {m.w}x{m.h}"); for (int y = 0; y < m.h; y++) { string l = ""; for (int x = 0; x < m.w; x++) l += $"{m.a[y * m.w + x],4}"; Console.WriteLine(l); }
  }
}
