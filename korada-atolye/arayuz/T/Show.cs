using System; using System.IO; using System.Text.Json; using Korada.Dom;
static class Show {
  public static void Run(string[] a) {
    string D = "/tmp/claude-0/s/501060920150/scratchpad/dom/"; var bk = new FontBook(); bk.Load(File.ReadAllBytes(D + "fnt/jost.bytes")); var px = Png.Read(D + "out/text.png", out int W, out int H); var js = JsonDocument.Parse(File.ReadAllText(D + "out/text.json")).RootElement; int want = int.Parse(a[1]); string col = a[2]; int idx = int.Parse(a[3]);
    foreach (var e in js.EnumerateArray()) { string t = e.GetProperty("t").GetString(), cs = e.GetProperty("c").GetString(); int s = e.GetProperty("s").GetInt32(), w = e.GetProperty("w").GetInt32(); if (s != want || cs != col) continue; double x0 = e.GetProperty("x").GetDouble(), y0 = e.GetProperty("y").GetDouble(); int C = Convert.ToInt32(cs.Substring(1, 2), 16); var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(t, 0, t.Length, 0, r);
      double X = x0 + r.x[idx] + 0.125; int ix = (int)Math.Floor(X), sub = (int)((X - ix) * 4); var m = bk.Draw(f.set[r.f[idx]], r.g[idx], s, sub, false); int by = (int)Math.Floor(y0 + f.ascent + 0.5); Console.WriteLine($"{t[idx]} sub {sub} box {m.x},{m.y} {m.w}x{m.h}"); for (int y = -1; y <= m.h; y++) { string l = ""; for (int x = -1; x <= m.w; x++) { int v = px[((by + m.y + y) * W + ix + m.x + x) * 4]; int q = (int)Math.Round((v - 128) * 255.0 / (C - 128)); int z = x < 0 || y < 0 || x >= m.w || y >= m.h ? 0 : m.a[y * m.w + x]; l += $"{q,4}/{z,-3}"; } Console.WriteLine(l); } break; }
  }
}
