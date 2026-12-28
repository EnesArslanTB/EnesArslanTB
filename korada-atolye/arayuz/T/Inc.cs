using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using Korada; using Korada.Dom;
/// Changes pages step by step in random ways and compares places and pixels with the same page loaded afresh.
static class Inc
{
    const string Off = "*,*::before,*::after{animation:none!important}"; static string[] classes; static Random R; static int Gap = 5;
    static Document Fresh(Document a)
    {
        var d = new Document(); d.Resize(a.window.innerWidth, a.window.innerHeight); d.LoadFonts(File.ReadAllBytes(Snap.D + "fnt/jost.bytes")); d.AddCss(File.ReadAllText(Snap.D + "web/css/ui.css")); d.AddCss("html,body{background:#808080!important}" + Off); Pic.Images(d); d.documentElement.setAttribute("style", a.documentElement.getAttribute("style") ?? ""); d.body.innerHTML = a.body.innerHTML; var A = Snap.Flat(a); var B = Snap.Flat(d); if (A.Count != B.Count) return null;
        for (int i = 0; i < A.Count; i++) { if (A[i].input != null) { B[i].value = A[i].value; B[i].@checked = A[i].@checked; } if (A[i].tag == "canvas") { B[i].width = A[i].width; B[i].height = A[i].height; } } d.Tick(0); d.Tick(20); for (int i = 0; i < A.Count; i++) if (A[i].scrollTop != 0 || A[i].scrollLeft != 0) { B[i].scrollTop = A[i].scrollTop; B[i].scrollLeft = A[i].scrollLeft; } d.Tick(20); return d;
    }
    static string One(Document d, List<Element> L)
    {
        for (int t = 0; t < 400; t++)
        {
            var e = L[R.Next(L.Count)]; if (!e.live || e.box == null && R.Next(8) > 0) continue; switch (R.Next(17))
            {
                case 0: { string c = classes[R.Next(classes.Length)]; bool on = e.classList.toggle(c); return $"{(on ? "+" : "-")}{c} on {Ev.N(e)}"; }
                case 1: if (e.svg || e.id == "ui") continue; e.hidden = !e.hidden; return $"hidden={e.hidden} {Ev.N(e)}";
                case 2: { var x = e.first; if (x == null || !x.isText || e.first != e.last) continue; string s = new string[] { "", "×12", "Uzun bir yazı, satıra sığmayacak kadar uzun olsun diye", "3", "Kor" }[R.Next(5)]; e.textContent = s; return $"text \"{s}\" in {Ev.N(e)}"; }
                case 3: { if (e.svg) continue; string p = new[] { "width", "height", "marginTop", "fontSize", "flexGrow", "padding" }[R.Next(6)]; string v = R.Next(3) == 0 ? "" : p == "flexGrow" ? "1" : R.Next(8, 60) + "px"; e.style[p] = v; return $"style {p}={v} {Ev.N(e)}"; }
                case 4: { string v = R.Next(3) == 0 ? "" : $"translate({R.Next(-20, 20)}px,{R.Next(-20, 20)}px)"; if (e.svg) continue; e.style["transform"] = v; return $"transform {v} {Ev.N(e)}"; }
                case 5: { string v = R.Next(3) == 0 ? "" : (R.Next(0, 10) / 10.0).ToString(CultureInfo.InvariantCulture); e.style["opacity"] = v; return $"opacity {v} {Ev.N(e)}"; }
                case 6: { if (e.first == null || e.svg || e.id == "ui") continue; string h = e.innerHTML; e.innerHTML = h; return $"innerHTML again {Ev.N(e)}"; }
                case 7: { if (e.svg || e.id == "ui" || e.id == "hud" || e.id == "veil" || e.parentElement == null) continue; var c = e.nextElementSibling; if (c == null) continue; e.remove(); c.after(e); return $"moved {Ev.N(e)}"; }
                case 8: { if (e.svg || e.tag == "canvas" || e.id == "ui" || e.id == "hud") continue; var n = d.createElement("span"); n.innerHTML = "<b>yeni</b> 5"; e.append(n); return $"added span to {Ev.N(e)}"; }
                case 9: { if (e.svg || e.id == "ui" || e.id == "hud" || e.id == "veil" || L.Count < 40) continue; string s = Ev.N(e); if (e.children.length > 12) continue; e.remove(); return $"removed {s}"; }
                case 10: { if (e.scrollHeight <= e.clientHeight + 1 || e.svg) continue; e.scrollTop = R.Next(0, 300); return $"scroll {e.scrollTop} {Ev.N(e)}"; }
                case 12: { var z = new (double, double)[] { (1280, 720), (1366, 768), (1000, 640), (700, 900), (1600, 900) }[R.Next(5)]; if (R.Next(3) > 0) continue; d.Resize(z.Item1, z.Item2); return $"resize {z}"; }
                case 13: { string v = R.Next(2) == 0 ? "" : R.Next(40, 90) + "px"; d.documentElement.style.setProperty("--slot", v); return $"--slot {v}"; }
                case 14: { var l = d.querySelectorAll("input"); if (l.length == 0) continue; var q = l[R.Next((int)l.length)]; if (q.input.kind == "range") q.value = JS.Str(R.Next(0, 100)); else q.@checked = !q.@checked; return $"input {Ev.N(q)} {q.value} {q.@checked}"; }
                case 15: { d.PointerMove(R.Next(0, 1280), R.Next(0, 720)); d.Tick(0.1); d.Render(); d.PointerLeave(); return "pointer came and went"; }
                case 16: { string c = string.Join(" ", Enumerable.Range(0, R.Next(3)).Select(_ => classes[R.Next(classes.Length)])); if (e.svg) continue; e.className = c; return $"className={c} on {Ev.N(e)}"; }
                case 11: { if (!e.svg || e.tag == "svg") continue; if (R.Next(2) == 0) { e.style["strokeDashoffset"] = R.Next(0, 100).ToString(); return $"dash {Ev.N(e)}"; } e.setAttribute("transform", $"translate({R.Next(-3, 3)} {R.Next(-3, 3)})"); return $"svg transform {Ev.N(e)}"; }
            }
        }
        return "";
    }
    public static void Step(string[] a)
    {
        Pic.Setup(); Snap.Still = true; var d = Snap.Load(a[1], out var L); d.AddCss(Off); d.Tick(20); d.Render(); foreach (var op in a.Skip(2))
        {
            var q = op.Split('|'); var e = Snap.Flat(d).FirstOrDefault(x => Ev.N(x) == q[1]); if (e == null && q[0] != "tick") { Console.WriteLine("no " + q[1]); continue; } switch (q[0]) { case "hide": e.hidden = true; break; case "show": e.hidden = false; break; case "remove": e.remove(); break; case "class": e.className = q[2]; break; case "toggle": e.classList.toggle(q[2]); break; case "text": e.textContent = q[2]; break; case "span": { var n = d.createElement("span"); n.innerHTML = "<b>yeni</b> 5"; e.append(n); } break; case "again": e.innerHTML = e.innerHTML; break; case "style": e.style[q[2]] = q[3]; break; case "move": { var c = e.nextElementSibling; e.remove(); c.after(e); } break; case "tick": d.Tick(0.05); d.Render(); continue; case "size": d.Resize(double.Parse(q[2]), double.Parse(q[3])); break; case "dump": if (e.box != null) Dump.Show(e.box, 0, 4); continue; }
            d.Tick(0); d.Tick(20); d.Tick(20); d.Render(); var f = Fresh(d); if (f == null) { Console.WriteLine("tree"); return; } var A = Snap.Flat(d); var B = Snap.Flat(f); int off = 0; for (int i = 0; i < A.Count; i++) { if (A[i].svg && A[i].tag != "svg") continue; var p = A[i].getBoundingClientRect(); var r = B[i].getBoundingClientRect(); if (Math.Abs(p.left - r.left) + Math.Abs(p.top - r.top) + Math.Abs(p.width - r.width) + Math.Abs(p.height - r.height) > 0.01 && off++ < 6) Console.WriteLine($"   {Ev.N(A[i])} is {p.left:0.##} {p.top:0.##} {p.width:0.##} {p.height:0.##} fresh {r.left:0.##} {r.top:0.##} {r.width:0.##} {r.height:0.##}"); }
            Console.WriteLine($"{op}: {off} boxes differ");
        }
    }
    public static void Run(string[] a)
    {
        string re = a.Length > 1 ? a[1] : "^1280_"; int steps = a.Length > 2 ? int.Parse(a[2]) : 25, seed = a.Length > 3 ? int.Parse(a[3]) : 1; Gap = a.Length > 4 ? int.Parse(a[4]) : 5; Pic.Setup(); Snap.Still = true; string css = File.ReadAllText(Snap.D + "web/css/ui.css"); classes = Regex.Matches(css, @"\.([a-z][a-z0-9-]*)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().Where(c => c != "webp" && c != "woff2").ToArray(); int pages = 0, bad = 0, px = 0; foreach (var n in Snap.Names(re))
        {
            R = new Random(seed * 1000 + pages); pages++; var d = Snap.Load(n, out var L); d.AddCss(Off); foreach (var c in d.querySelectorAll("canvas")) c.width = c.width; d.Tick(20); d.Render(); d.PointerLeave(); var log = new List<string>(); bool wrong = false; for (int s = 0; s < steps && !wrong; s++)
            {
                L = Snap.Flat(d); log.Add(One(d, L)); if (R.Next(3) > 0) d.Tick(0.05); if (R.Next(2) > 0) d.Render(); if (s % Gap != Gap - 1 && s != steps - 1) continue; d.Tick(0); d.Tick(20); d.Tick(20); var f = Fresh(d); if (f == null) break; var A = Snap.Flat(d); var B = Snap.Flat(f); int off = 0; string first = null;
                for (int i = 0; i < A.Count; i++) { if (A[i].svg && A[i].tag != "svg") continue; var p = A[i].getBoundingClientRect(); var q = B[i].getBoundingClientRect(); if (Math.Abs(p.left - q.left) + Math.Abs(p.top - q.top) + Math.Abs(p.width - q.width) + Math.Abs(p.height - q.height) > 0.01) { off++; first ??= $"{Ev.N(A[i])} is {p.left:0.##} {p.top:0.##} {p.width:0.##} {p.height:0.##} fresh {q.left:0.##} {q.top:0.##} {q.width:0.##} {q.height:0.##}"; } }
                int w = (int)d.window.innerWidth, h = (int)d.window.innerHeight; var x = Pic.Paint(d, w, h); var y = Pic.Paint(f, w, h); int diff = 0, at = -1, most = 0; for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) { int e = Math.Abs(x[i] - y[i]); if (e > most) most = e; if (e > 2) { diff++; if (at < 0) at = i / 4; } }
                if (off > 0 || diff > 0) { wrong = true; bad++; Console.WriteLine($"{n} after {s + 1}: {off} boxes ({first}), {diff} px values differ (most {most}), first at {at % w},{at / w}"); foreach (var m in log.Skip(Math.Max(0, log.Count - (a.Length > 5 ? int.Parse(a[5]) : 5)))) Console.WriteLine("     " + m); if (diff > 0) { Png.Write(Snap.D + "out/inc_a.png", x, w, h); Png.Write(Snap.D + "out/inc_b.png", y, w, h); } px += diff > 0 ? 1 : 0; }
            }
        }
        Console.WriteLine($"{pages} pages x {steps} changes: {bad} went wrong ({px} in pixels)");
    }
}
