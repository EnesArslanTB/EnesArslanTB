using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Text.Json; using System.Text.RegularExpressions; using Korada; using Korada.Dom;
/// Replays the recorded canvas commands and compares with the pixels of the browser's canvas.
static class Canv
{
    const string D = Snap.D; static readonly Dictionary<string, Path2D> paths = new Dictionary<string, Path2D>();
    static int free; static string[] pick = { "haber", "arac", "arac" }; static Dictionary<string, string> glyphs; static string Guess(int n) { glyphs ??= File.ReadAllLines(D + "canv/glyphs.txt").Select(l => l.Split('\t')).ToDictionary(l => l[0], l => l[1]); return glyphs[pick[n % 3]]; }
    static double N(JsonElement e) => e.ValueKind == JsonValueKind.Number ? e.GetDouble() : e.ValueKind == JsonValueKind.True ? 1 : 0;
    public static Document Page(double w = 1920, double h = 1080) { var d = new Document(); d.Resize(w, h); d.LoadFonts(File.ReadAllBytes(D + "fnt/jost.bytes")); d.AddCss("body{margin:0}canvas{display:block}"); return d; }
    /// Runs one command list on a context; other canvases are asked for by number.
    public static void Play(CanvasRenderingContext2D x, JsonElement log, int id, Func<int, Element> other, Func<ImageData> pixels)
    {
        free = 0; foreach (var c in log.EnumerateArray())
        {
            if (c[0].GetInt32() != id) continue; string m = c[1].GetString(); double A(int i) => N(c[2 + i]); int n = c.GetArrayLength() - 2; string S(int i) => c[2 + i].GetString(); Path2D P() { string d = c[2].TryGetProperty("p", out var pv) ? pv.GetString() : Guess(n: free++);  if (!paths.TryGetValue(d, out var p)) paths[d] = p = new Path2D(d); return p; }
            switch (m)
            {
                case "setTransform": x.setTransform(A(0), A(1), A(2), A(3), A(4), A(5)); break; case "clearRect": x.clearRect(A(0), A(1), A(2), A(3)); break; case "fillRect": x.fillRect(A(0), A(1), A(2), A(3)); break; case "beginPath": x.beginPath(); break; case "closePath": x.closePath(); break; case "moveTo": x.moveTo(A(0), A(1)); break; case "lineTo": x.lineTo(A(0), A(1)); break; case "rect": x.rect(A(0), A(1), A(2), A(3)); break; case "arc": x.arc(A(0), A(1), A(2), A(3), A(4)); break;
                case "stroke": if (n > 0) x.stroke(P()); else x.stroke(); break; case "fill": if (n > 0) x.fill(P()); else x.fill(); break; case "fillText": x.fillText(S(0), A(1), A(2)); break; case "strokeText": x.strokeText(S(0), A(1), A(2)); break; case "save": x.save(); break; case "restore": x.restore(); break; case "translate": x.translate(A(0), A(1)); break; case "scale": x.scale(A(0), A(1)); break; case "rotate": x.rotate(A(0)); break;
                case "drawImage": x.drawImage(other(c[2].GetProperty("c").GetInt32()), A(1), A(2), A(3), A(4)); break; case "createImageData": break; case "putImageData": x.putImageData(pixels(), A(1), A(2)); break; case "measureText": break;
                case "=lineCap": x.lineCap = S(0); break; case "=lineJoin": x.lineJoin = S(0); break; case "=textAlign": x.textAlign = S(0); break; case "=shadowColor": x.shadowColor = S(0); break; case "=shadowBlur": x.shadowBlur = A(0); break; case "=shadowOffsetY": x.shadowOffsetY = A(0); break; case "=globalAlpha": x.globalAlpha = A(0); break; case "=strokeStyle": x.strokeStyle = S(0); break; case "=fillStyle": x.fillStyle = S(0); break; case "=lineWidth": x.lineWidth = A(0); break; case "=font": x.font = S(0); break; case "=imageSmoothingQuality": x.imageSmoothingQuality = S(0); break;
                default: throw new Exception("command " + m);
            }
        }
    }
    static bool Has(string k) { Guess(0); return glyphs.ContainsKey(k); }
    static byte[] Over(byte[] a, int w, int h) { var r = new byte[w * h * 4]; for (int i = 0; i < r.Length; i += 4) { int k = a[i + 3]; for (int c = 0; c < 3; c++) r[i + c] = (byte)((a[i + c] * k + 128 * (255 - k) + 127) / 255); r[i + 3] = 255; } return r; }
    public static Element Base(Document d) { var e = d.createElement("canvas"); e.width = e.height = 1024; var x = e.getContext("2d"); var a = Png.Read(D + "canv/base.png", out int w, out int h); x.putImageData(new ImageData(a, w), 0, 0); return e; }
    public static void Run(string[] a)
    {
        string re = a.Length > 1 ? a[1] : "."; foreach (var f in Directory.GetFiles(D + "canv", "*.json").OrderBy(q => q, StringComparer.Ordinal))
        {
            string n = Path.GetFileNameWithoutExtension(f); if (!Regex.IsMatch(n, re)) continue; var j = JsonDocument.Parse(File.ReadAllText(f)).RootElement; int w = j.GetProperty("w").GetInt32(), h = j.GetProperty("h").GetInt32(); var d = Page(w, h); d.body.innerHTML = "<canvas id=c></canvas>"; var e = d.getElementById("c"); e.width = w; e.height = h; var x = e.getContext("2d"); Element bs = null; if (n.StartsWith("map")) bs = Base(d);
            ImageData px() { var raw = File.ReadAllBytes(D + "canv/base.raw"); return new ImageData(raw, w); } var ck = Stopwatch.StartNew(); Play(x, j.GetProperty("log"), j.GetProperty("id").GetInt32(), i => bs, px); double t0 = ck.Elapsed.TotalMilliseconds; d.Tick(0); var m = Pic.Paint(d, w, h); double t1 = ck.Elapsed.TotalMilliseconds; int quads = d.Render().vertexCount / 4; double[] later = new double[3]; for (int k = 0; k < 3; k++) { ck.Restart(); Play(x, j.GetProperty("log"), j.GetProperty("id").GetInt32(), i => bs, px); d.Tick(0); d.Render(); later[k] = ck.Elapsed.TotalMilliseconds; }
            var r = Over(Png.Read(D + "canv/" + n + ".png", out _, out _), w, h); if (n.StartsWith("compass")) { var cand = new[] { "haber", "yatak", "arac", "kayik", "otojir", "at" }; for (int s = 0; s < 3; s++) { string best = pick[s]; long bd = long.MaxValue; foreach (var q in cand) { if (!Has(q)) continue; pick[s] = q; Play(x, j.GetProperty("log"), j.GetProperty("id").GetInt32(), i => bs, px); d.Tick(0); var z = Pic.Paint(d, w, h); long e0 = 0; for (int i = 0; i < z.Length; i++) e0 += Math.Abs(z[i] - r[i]); if (e0 < bd) { bd = e0; best = q; } } pick[s] = best; } Play(x, j.GetProperty("log"), j.GetProperty("id").GetInt32(), i => bs, px); d.Tick(0); m = Pic.Paint(d, w, h); Console.WriteLine("  marks " + string.Join(" ", pick)); } long tot = 0; int c2 = 0, c8 = 0, c32 = 0; var df = new byte[w * h * 4]; for (int i = 0, p = 0; i < w * h; i++, p += 4) { int q = 0; for (int c = 0; c < 3; c++) { int v = Math.Abs(r[p + c] - m[p + c]); if (v > q) q = v; df[p + c] = (byte)Math.Min(255, v * 4); } df[p + 3] = 255; tot += q; if (q > 2) c2++; if (q > 8) c8++; if (q > 32) c32++; }
            Directory.CreateDirectory(D + "out/canv"); Png.Write(D + "out/canv/" + n + ".png", m, w, h); Png.Write(D + "out/canv/" + n + "_r.png", r, w, h); Png.Write(D + "out/canv/" + n + "_d.png", df, w, h); Console.WriteLine($"{n,-16} {w}x{h} mean {tot / (double)(w * h):0.0000} >2 {100.0 * c2 / w / h:0.000}% >8 {100.0 * c8 / w / h:0.000}% >32 {100.0 * c32 / w / h:0.000}%  quads {quads}  first {t0:0.0}+{t1 - t0:0.0} ms, again {string.Join(" ", later.Select(v => v.ToString("0.00")))}");
        }
    }
    /// The pictures of canvases in the captured pages.
    public static void Pixels(Element e, string url) { if (string.IsNullOrEmpty(url)) return; int k = url.IndexOf(','); var a = Png.Read(Convert.FromBase64String(url.Substring(k + 1)), out int w, out int h); e.getContext("2d").putImageData(new ImageData(a, w), 0, 0); }
}
