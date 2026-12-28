using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.Json; using System.Text.RegularExpressions; using Korada; using Korada.Dom;
/// Loads the pages captured from the browser and compares places and sizes.
static class Snap
{
    public const string D = "/tmp/claude-0/s/501060920150/scratchpad/dom/"; static byte[] pack; static string css;
    public static List<Element> Flat(Document d) { var l = new List<Element>(); void G(Element e) { l.Add(e); foreach (var c in e.children) G(c); } foreach (var c in d.body.children) G(c); return l; }
    public static Document Load(string name, out List<Element> L, string dir = "snap")
    {
        pack ??= File.ReadAllBytes(D + "fnt/jost.bytes"); css ??= File.ReadAllText(D + "web/css/ui.css"); var j = JsonDocument.Parse(File.ReadAllText(D + dir + "/" + name + ".json")).RootElement; var d = new Document(); d.Resize(j.GetProperty("w").GetDouble(), j.GetProperty("h").GetDouble()); d.LoadFonts(pack); d.AddCss(css); d.AddCss("html,body{background:#808080!important}" + (j.TryGetProperty("css", out var cx) ? cx.GetString() : "")); Images(d);
        d.documentElement.setAttribute("style", Regex.Replace(j.GetProperty("root").GetString(), @"--sheet:\s*url\([^)]*\)", "--sheet:url(/sheet.png)")); d.body.innerHTML = j.GetProperty("html").GetString(); L = Flat(d); foreach (var q in j.GetProperty("inputs").EnumerateArray()) { var e = L[q[0].GetInt32()]; e.value = q[1].GetString(); e.@checked = q[2].GetBoolean(); }
        foreach (var q in j.GetProperty("canvas").EnumerateArray()) { var e = L[q[0].GetInt32()]; e.width = q[1].GetDouble(); e.height = q[2].GetDouble(); Pixels?.Invoke(e, q[3].ValueKind == JsonValueKind.String ? q[3].GetString() : null); } double mx = 0, my = 0; if (j.TryGetProperty("mouse", out var m) && m.ValueKind == JsonValueKind.Array) { mx = m[0].GetDouble(); my = m[1].GetDouble(); } d.PointerMove(mx, my); d.Tick(0); d.Tick(1.5); foreach (var q in j.GetProperty("scroll").EnumerateArray()) { L[q[0].GetInt32()].scrollTop = q[1].GetDouble(); L[q[0].GetInt32()].scrollLeft = q[2].GetDouble(); } int f = j.GetProperty("focus").GetInt32(); if (f >= 0) L[f].focus(); d.Tick(0); if (!Still) d.Tick(5); return d;
    }
    public static bool Still; public static Action<Element, string> Pixels; public static Action<Document> Images_; static void Images(Document d) => Images_?.Invoke(d);
    public static IEnumerable<string> Names(string re, string dir = "snap") => Directory.GetFiles(D + dir, "*.json").Select(Path.GetFileNameWithoutExtension).Where(n => Regex.IsMatch(n, re)).OrderBy(n => n, StringComparer.Ordinal);
    static string Path_(Element e) { var b = new StringBuilder(); for (; e != null && e != e.doc.body; e = e.parentElement) b.Insert(0, "/" + e.ToString().Trim('<', '>')); return b.ToString(); }

    public static void Layout(string[] a)
    {
        string re = a.Length > 1 ? a[1] : "."; int show = a.Length > 2 ? int.Parse(a[2]) : 6; int bad = 0, all = 0, pages = 0, perfect = 0, exact = 0; double tol = a.Length > 3 ? double.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture) : 0.02; var hist = new int[6]; foreach (var n in Names(re))
        {
            Document d; List<Element> L; try { d = Load(n, out L); } catch (Exception x) { Console.WriteLine(n + " CRASH " + x.GetType().Name + " " + x.Message + "\n" + string.Join("\n", (x.StackTrace ?? "").Split('\n').Take(8))); bad++; continue; } var r = JsonDocument.Parse(File.ReadAllText(D + "ref/" + n + ".json")).RootElement; pages++; int wrong = 0, seen = 0; var msg = new List<(double, string)>(); foreach (var q in r.EnumerateArray())
            {
                int i = q.GetProperty("i").GetInt32(); if (i >= L.Count) { msg.Add((1e9, "missing element " + i + " " + q.GetProperty("n").GetString())); wrong++; break; } var e = L[i]; string nm = q.GetProperty("n").GetString(); if (e.svg && e.tag != "svg") continue; if (!nm.StartsWith(e.tag)) { msg.Add((1e9, "tree differs at " + i + ": " + nm + " / " + e)); wrong++; break; } seen++; all++;
                var b = e.getBoundingClientRect(); var w = q.GetProperty("r"); var W = new[] { w[0].GetDouble(), w[1].GetDouble(), w[2].GetDouble(), w[3].GetDouble() }; var G = new[] { b.left, b.top, b.width, b.height }; double off = 0; for (int k = 0; k < 4; k++) off = Math.Max(off, Math.Abs(W[k] - G[k])); hist[off < 0.001 ? 0 : off <= 0.02 ? 1 : off <= 0.25 ? 2 : off <= 1 ? 3 : off <= 4 ? 4 : 5]++; if (off < 0.001) exact++; bool said = false; if (off > tol) { said = true; msg.Add((i, $"{Path_(e)}\n      want {string.Join(" ", W.Select(v => v.ToString("0.####")))}\n      got  {string.Join(" ", G.Select(v => v.ToString("0.####")))}")); }
                if (!said && q.TryGetProperty("c", out var c) && !e.svg) { var C = c.EnumerateArray().Select(v => v.GetDouble()).ToArray(); var H = new[] { e.clientWidth, e.clientHeight, e.scrollWidth, e.scrollHeight, e.offsetWidth, e.offsetHeight }; for (int k = 0; k < 6; k++) if (Math.Abs(C[k] - H[k]) > 0.01 && (k < 2 || k > 3 || e.look.Clips)) { said = true; msg.Add((i, $"{Path_(e)}  client/scroll/offset\n      want {string.Join(" ", C)}\n      got  {string.Join(" ", H)}")); break; } }
                if (!said && q.TryGetProperty("t", out var t)) { var T = new List<double[]>(); var X = new StringBuilder(); foreach (var z in t.EnumerateArray()) { foreach (var y in z.EnumerateArray()) if (y.ValueKind == JsonValueKind.Array) { var v = y.EnumerateArray().Select(u => u.GetDouble()).ToArray(); if (v[2] > 0) T.Add(v); } else X.Append(y.GetString()); } var Y = Texts(e); bool ok = T.Count == Y.Count; if (ok) for (int k = 0; k < T.Count; k++) for (int m = 0; m < 4; m++) if (Math.Abs(T[k][m] - Y[k][m]) > Math.Max(tol, 0.02)) ok = false; if (!ok) { said = true; msg.Add((i, $"{Path_(e)}  text \"{X}\"\n      want {string.Join(" | ", T.Select(v => string.Join(" ", v.Select(u => u.ToString("0.###")))))}\n      got  {string.Join(" | ", Y.Select(v => string.Join(" ", v.Select(u => u.ToString("0.###")))))}")); } }
                if (said) wrong++;
            }
            bad += wrong; if (wrong == 0) perfect++; if (wrong > 0 || show > 50) Console.WriteLine($"{n}: {wrong} of {seen} differ"); foreach (var m in msg.Take(show)) Console.WriteLine("   " + m.Item2);
        }
        Console.WriteLine($"{pages} pages, {perfect} without a difference; {all} boxes, {bad} differ. Rect error: 0: {hist[0]}, <=.02: {hist[1]}, <=.25: {hist[2]}, <=1: {hist[3]}, <=4: {hist[4]}, more: {hist[5]}");
    }
    static List<double[]> Texts(Element e)
    {
        var r = new List<double[]>(); for (var t = e.first; t != null; t = t.next) { if (!t.isText || t.box == null || string.IsNullOrWhiteSpace(t.text)) continue; var h = t.box.up; while (h != null && h.k == BK.Inline) h = h.up; if (h?.lines == null) continue; var q = h; double x = 0, y = 0; bool scaled = false; for (var o = h; o != null; o = o.host) { x += o.x / 64.0; y += o.y / 64.0; if (o.s.transform.Length > 0) { var m = Painter.Matrix(o); if (!m.OnlyMoves) scaled = true; x += m.e; y += m.f; } if (o.host != null && !o.host.anon) { x -= o.host.el.left; y -= o.host.el.top; } } _ = scaled;
            for (int i = 0; i < h.lines.fn; i++) { var f = h.lines.f[i]; if (f.k == 0 && f.b == t.box) r.Add(new[] { x + f.x / 64.0, y + f.y / 64.0, f.w / 64.0, f.h / 64.0 }); } }
        return r;
    }
}
static class Dump
{
    public static void Run(string[] a) { Snap.Load(a[1], out var L); var d = L[0].doc; foreach (var e in d.querySelectorAll(a[2])) { if (e.box != null) Show(e.box, 0, a.Length > 3 ? int.Parse(a[3]) : 5); } }
    static string F(int v) => (v / 64.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    public static void Show(Box b, int n, int max) { Console.WriteLine(new string(' ', n * 2) + b + $" {F(b.x)} {F(b.y)} {F(b.w)}x{F(b.h)} pad {F(b.pt)} {F(b.pr)} {F(b.pb)} {F(b.pl)} mar {F(b.mt)} {F(b.mr)} {F(b.mb)} {F(b.ml)} min/max {(b.mm ? F(b.minI) + "/" + F(b.maxI) : "?")} k {b.kaw / 64.0} {b.kah / 64.0} {b.kfw / 64.0} {b.kfh / 64.0} base {(b.first == Box.None ? "-" : F(b.first))} ex {F(b.exR)} {F(b.exB)} sc {F(b.scR)} {F(b.scB)} bars {F(b.sbw)} {F(b.sbh)}" + (b.k == BK.Text ? " \"" + b.el.text.Trim() + "\"" : "") + $" {b.s.display}"); if (b.lines != null) for (int i = 0; i < b.lines.fn; i++) { var f = b.lines.f[i]; Console.WriteLine(new string(' ', n * 2 + 2) + $"- frag {f.k} {F(f.x)} {F(f.y)} {F(f.w)}x{F(f.h)} {(f.k == 0 ? b.lines.t.Substring(f.a, f.e - f.a) : f.b.ToString())}"); } if (n < max) foreach (var q in b.kids) Show(q, n + 1, max); }
}
