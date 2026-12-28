using System; using System.Collections.Generic; using System.IO; using System.Text.Json; using System.Linq; using Korada.Dom;
static class TextTest {
  static uint Hex(string c) { uint v = Convert.ToUInt32(c.Substring(1), 16); return (v >> 16 & 255) | (v & 0xff00) | (v & 255) << 16 | 0xff000000; }
  public static void Run(string[] a) {
    string D = "/tmp/claude-0/s/501060920150/scratchpad/dom/"; var bk = new FontBook(); bk.Load(File.ReadAllBytes(D + "fnt/jost.bytes")); var px = Png.Read(D + "out/text.png", out int W, out int H); var js = JsonDocument.Parse(File.ReadAllText(D + "out/text.json")).RootElement;
    int bg = 0x80; var maps = new Dictionary<int, Dictionary<int, Dictionary<int, int>>>(); int badW = 0; double worst = 0; string col = null;
    foreach (var e in js.EnumerateArray()) {
      string t = e.GetProperty("t").GetString(); int s = e.GetProperty("s").GetInt32(), w = e.GetProperty("w").GetInt32(); double x0 = e.GetProperty("x").GetDouble(), y0 = e.GetProperty("y").GetDouble(), wd = e.GetProperty("wd").GetDouble(); var c = Hex(e.GetProperty("c").GetString()); var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(t, 0, t.Length, 0, r); double my = Math.Ceiling(r.width * 64) / 64; if (my != wd) { badW++; Console.WriteLine($"width {s}/{w}: {wd} mine {my} raw {r.width}"); }
      if (f.ascent + f.descent != e.GetProperty("h").GetDouble()) Console.WriteLine("height " + s + " " + (f.ascent + f.descent) + " " + e.GetProperty("h").GetDouble());
      // draw: raw coverage of the line, letters are put over each other
      int ww = (int)wd + 12, hh = f.ascent + f.descent + 8; int ox = (int)Math.Floor(x0) - 4, oy = (int)y0 - 4; var line = new double[ww * hh]; var cnt = new byte[ww * hh]; var rawc = new int[ww * hh]; int b = FontBook.Bright(c); var lut = FontBook.Curve(b);
      for (int i = 0; i < r.n; i++) { if (r.g[i] == 0) continue; double X = x0 + r.x[i] + 0.125; int ix = (int)Math.Floor(X), sub = (int)((X - ix) * 4); var m = bk.Draw(f.set[r.f[i]], r.g[i], s, sub, false); int by = (int)Math.Floor(y0 + f.ascent + 0.5); for (int y = 0; y < m.h; y++) for (int x = 0; x < m.w; x++) { int q = m.a[y * m.w + x]; if (q == 0) continue; int px_ = ix + m.x + x - ox, py = by + m.y + y - oy; if ((uint)px_ >= ww || (uint)py >= hh) continue; int k = py * ww + px_; cnt[k]++; rawc[k] = q; line[k] = line[k] + (1 - line[k]) * lut[q] / 255.0; } }
      string cs = e.GetProperty("c").GetString(); if (!maps.TryGetValue(b * 1000 + (int)(c & 255), out var mp)) maps[b * 1000 + (int)(c & 255)] = mp = new Dictionary<int, Dictionary<int, int>>(); double sum = 0, n = 0, mx = 0; int ch = 0; int C = (int)(c & 255); if (Math.Abs(C - bg) < 60) { ch = 2; C = (int)(c >> 16 & 255); }
      for (int y = 0; y < hh; y++) for (int x = 0; x < ww; x++) { int X = ox + x, Y = oy + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; int v = px[(Y * W + X) * 4 + ch], k = y * ww + x; double exp = bg + (C - bg) * line[k]; double df = Math.Abs(v - exp); if (line[k] > 0 || v != bg) { sum += df; n++; mx = Math.Max(mx, df); } if (cnt[k] == 1) { if (!mp.TryGetValue(rawc[k], out var h)) mp[rawc[k]] = h = new Dictionary<int, int>(); h.TryGetValue(v, out int z); h[v] = z + 1; } }
      if (a.Length > 1 || mx > 12) Console.WriteLine($"{cs} b{b} {s}/{w} x{x0:F3} mean {sum / n:F2} max {mx:F0}"); worst = Math.Max(worst, sum / n);
    }
    Console.WriteLine($"bad widths {badW}, worst mean {worst:F2}");
    if (a.Length > 1 && a[1] == "map") foreach (var m in maps) { Console.WriteLine("bright " + m.Key / 1000 + " red " + m.Key % 1000); foreach (var q in m.Value.OrderBy(z => z.Key)) if (q.Key % 8 == 0 || q.Key == 255) Console.Write($" {q.Key}:{string.Join("/", q.Value.OrderByDescending(z => z.Value).Take(4).Select(z => z.Key + "x" + z.Value))}"); Console.WriteLine(); }
  }
}
