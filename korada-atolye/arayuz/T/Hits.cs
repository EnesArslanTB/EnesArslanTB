using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json; using Korada; using Korada.Dom;
/// Who is under the pointer: the same grid as tools/hits.mjs.
static class Hits
{
    public static void Run(string[] a)
    {
        Pic.Setup(); Snap.Still = true; int pages = 0; long all = 0, bad = 0; foreach (var n in Snap.Names(a.Length > 1 ? a[1] : "."))
        {
            string f = Snap.D + "out/hits/" + n + ".json"; if (!File.Exists(f)) continue; var r = JsonDocument.Parse(File.ReadAllText(f)).RootElement.EnumerateArray().Select(v => v.GetInt32()).ToArray(); var d = Snap.Load(n, out var L); d.Render(); var ix = new Dictionary<Element, int>(); for (int i = 0; i < L.Count; i++) ix[L[i]] = i; int k = 0, wrong = 0; var msg = new Dictionary<string, (int, int, int)>(); pages++;
            for (int y = 3; y < d.window.innerHeight; y += 7) for (int x = 3; x < d.window.innerWidth; x += 7) { int w = r[k++]; var e = d.elementFromPoint(x, y); int g = e != null && ix.TryGetValue(e, out int q) ? q : -1; all++; if (g != w) { wrong++; string m = $"want {(w < 0 ? "-" : Ev.N(L[w]))} got {(g < 0 ? "-" : Ev.N(L[g]))}"; msg[m] = msg.TryGetValue(m, out var o) ? (o.Item1 + 1, o.Item2, o.Item3) : (1, x, y); } }
            bad += wrong; if (wrong > 0) { Console.WriteLine($"{n}: {wrong} of {k}"); foreach (var m in msg.OrderByDescending(m => m.Value.Item1).Take(a.Length > 2 ? int.Parse(a[2]) : 4)) Console.WriteLine($"    {m.Value.Item1} x {m.Key}  first at {m.Value.Item2},{m.Value.Item3}"); }
        }
        Console.WriteLine($"{pages} pages, {all} points, {bad} differ");
    }
}
