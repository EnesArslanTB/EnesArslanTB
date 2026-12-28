using System; using System.Collections.Generic; using System.IO; using System.Text.Json; using System.Linq; using Korada.Dom;
/// Letter positions against the browser's.
static class Pos
{
    public static void Run(string[] a)
    {
        var bk = new FontBook(); bk.Load(File.ReadAllBytes(Snap.D + "fnt/jost.bytes")); var js = JsonDocument.Parse(File.ReadAllText(Snap.D + "out/pos.json")).RootElement; var pairs = new Dictionary<string, (int, double)>(); int all = 0, off = 0;
        foreach (var e in js.EnumerateArray()) { string t = e.GetProperty("t").GetString(); int s = (int)e.GetProperty("s").GetDouble(), w = e.GetProperty("w").GetInt32(); var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(t, 0, t.Length, 0, r); var X = e.GetProperty("x").EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Number ? v.GetDouble() : double.NaN).ToArray(); double was = 0; for (int i = 0; i < t.Length && i < r.n; i++) { if (double.IsNaN(X[i])) continue; double d = X[i] - r.x[i]; all++; if (Math.Abs(d - was) > 0.02) { off++; string k = i > 0 ? t.Substring(i - 1, 2) : t.Substring(i, 1); pairs.TryGetValue(k, out var z); pairs[k] = (z.Item1 + 1, z.Item2 + (d - was) / s * 1000); } was = d; } }
        /*drift*/ foreach (var e in js.EnumerateArray()) { string t = e.GetProperty("t").GetString(); int s = (int)e.GetProperty("s").GetDouble(), w = e.GetProperty("w").GetInt32(); if (s % 5 != 0) continue; var f = FontInst.Get(bk, "Jost", w, s, false, false); var r = new Run(); f.Shape(t, 0, t.Length, 0, r); var X = e.GetProperty("x").EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Number ? v.GetDouble() : double.NaN).ToArray(); Console.Write($"{s} {w}: "); for (int i = 8; i < t.Length; i += 8) Console.Write($"{t[i]} {(X[i] - r.x[i]) / s * 1000:0.00}  "); Console.WriteLine(); } Console.WriteLine($"{all} letters, {off} jumps"); foreach (var q in pairs.OrderByDescending(q => q.Value.Item1).Take(40)) Console.WriteLine($"  '{q.Key}' {q.Value.Item1} times, {q.Value.Item2 / q.Value.Item1:0.0} units");
    }
}
