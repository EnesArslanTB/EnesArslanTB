using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Text.Json; using System.Text.RegularExpressions; using Korada; using Korada.Dom;
/// Runs ev/<name>.json (the same steps as tools/evt.mjs) and writes the log to out/ev/<name>.txt
static class Ev
{
    const string D = Snap.D; static readonly CultureInfo I = CultureInfo.InvariantCulture; static string R(double v) { v = Math.Floor(v * 100 + 0.5) / 100; return (v == 0 ? 0 : v).ToString("0.##", I); }
    public static string N(Element e) { if (e == null) return "-"; if (e.id != "") return "#" + e.id; var p = e.parentElement; int i = p == null ? -1 : p.children.indexOf(e); return (p != null ? N(p) : "") + ">" + e.tag + (i > 0 ? i.ToString() : ""); }
    static readonly string[] Btn = { "left", "middle", "right" };
    public static void Run(string[] a)
    {
        foreach (var name in a.Skip(1))
        {
            var j = JsonDocument.Parse(File.ReadAllText(D + "ev/" + name + ".json")).RootElement; Document d; List<string> log = new List<string>(), o = new List<string>(); if (j.TryGetProperty("snap", out var sn)) { Pic.Setup(); Snap.Still = true; d = Snap.Load(sn.GetString(), out _); d.PointerLeave(); }
            else { d = new Document(); d.Resize(j.GetProperty("w").GetDouble(), j.GetProperty("h").GetDouble()); d.LoadFonts(File.ReadAllBytes(D + "fnt/jost.bytes")); d.AddCss(File.ReadAllText(D + "web/css/ui.css")); d.body.innerHTML = j.GetProperty("html").GetString(); }
            d.MenuOnPress = true;  d.Tick(0.3); d.Render(); Watch(d, log); Acts.Set(name, d); void Wait(double ms) { for (double t = 0; t < ms; t += 16) { d.Tick(0.016); d.Render(); } d.Tick(0.016); d.Render(); }
            var down = new HashSet<string>(); bool shift = false, ctrl = false; void Key(string k, bool on, bool rep = false) { foreach (var z in k.Split('+').SkipLast(1)) { if (on) { if (z == "Shift") { shift = true; d.Key("ShiftLeft", true, false, ctrl, shift); } } } string c = k.Split('+').Last(); if (c.StartsWith("Shift")) shift = on; if (c.StartsWith("Control")) ctrl = on; d.Key(c, on, rep, ctrl, shift); if (on && !rep) { } if (!on) foreach (var z in k.Split('+').SkipLast(1)) { if (z == "Shift") { shift = false; d.Key("ShiftLeft", false, false, ctrl, shift); } } }
            foreach (var s in j.GetProperty("steps").EnumerateArray())
            {
                string k = s[0].GetString(); double X(int i) => s[i].GetDouble(); switch (k)
                {
                    case "m": d.PointerMove(X(1), X(2)); break;
                    case "d": d.PointerDown(s.GetArrayLength() > 1 ? (int)X(1) : 0); break;
                    case "u": d.PointerUp(s.GetArrayLength() > 1 ? (int)X(1) : 0); break;
                    case "dd": d.PointerMove(X(1), X(2)); d.PointerDown(0); d.PointerUp(0); d.PointerDown(0); d.PointerUp(0); break;
                    case "w": d.SmoothScroll = false; d.Wheel(X(1)); Wait(500); d.SmoothScroll = true; break;
                    case "k": Key(s[1].GetString(), true); Key(s[1].GetString(), false); break;
                    case "kd": Key(s[1].GetString(), true); break;
                    case "ku": Key(s[1].GetString(), false); break;
                    case "t": Wait(X(1)); break;
                    case "e": Acts.Do(s[1].GetString(), d); break;
                    case "T": { string w = s[1].GetString(); double id = X(2); if (w == "start") d.TouchStart(id, X(3), X(4)); else if (w == "move") d.TouchMove(id, X(3), X(4)); else d.TouchEnd(id); break; }
                }
                if (k != "w" && k != "t") Wait(20); o.Add(s.GetRawText()); o.AddRange(log); log.Clear(); o.Add(State(d)); d.Quiet();
            }
            Directory.CreateDirectory(D + "out/ev"); File.WriteAllText(D + "out/ev/" + name + ".txt", string.Join("\n", o) + "\n"); Console.WriteLine($"{name}: {o.Count} lines");
        }
    }
    static void Quiet(this Document d) => typeof(Document).GetField("clickAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(d, -9.0); // the script says itself what counts as twice
    static string State(Document d)
    {
        var h = d.querySelectorAll(":hover"); var ac = d.querySelectorAll(":active"); var hv = h.length > 0 ? h[(int)h.length - 1] : null; var s = new StringBuilder(); foreach (var e in d.body.querySelectorAll("*")) if (e.scrollTop != 0) s.Append(N(e) + ":" + Math.Round(e.scrollTop) + " ");
        return $"  = hover {N(hv)} active {N(ac.length > 0 ? ac[(int)ac.length - 1] : null)} focus {(d.activeElement == d.body ? "-" : N(d.activeElement))}{(d.querySelector(":focus-visible") != null ? " ring" : "")} {s.ToString().TrimEnd()} cursor {(hv?.look == null ? "-" : hv.look.ink.cursor)}";
    }
    static void Watch(Document d, List<string> log)
    {
        string M(Event e) => $" {R(e.clientX)},{R(e.clientY)} o{R(e.offsetX)},{R(e.offsetY)} b{R(e.button)}/{R(e.buttons)} n{R(e.detail)}" + (e.relatedTarget != null ? " rel " + N(e.relatedTarget) : "") + (e.shiftKey ? " shift" : "") + (e.ctrlKey ? " ctrl" : "") + (e.type == "pointermove" || e.type == "mousemove" ? $" d{R(e.movementX)},{R(e.movementY)}" : "");
        foreach (var t in "pointerdown pointerup pointermove pointercancel pointerover pointerout pointerenter pointerleave mousedown mouseup mousemove mouseover mouseout mouseenter mouseleave click dblclick auxclick contextmenu wheel keydown keyup input change focus blur focusin focusout touchstart touchmove touchend touchcancel".Split(' '))
            d.addEventListener(t, (Event e) => { string s = t + " " + N(e.target); if (t.StartsWith("touch")) s += " " + string.Join(" ", e.changedTouches.Select(q => $"{R(q.identifier)}:{R(q.clientX)},{R(q.clientY)}")) + " of " + e.touches.length; else if (t == "wheel") s += $" {R(e.clientX)},{R(e.clientY)} dy{R(e.deltaY)}"; else if (t.StartsWith("key")) s += $" {e.code} {e.key}{(e.repeat ? " again" : "")}{(e.shiftKey ? " shift" : "")}{(e.ctrlKey ? " ctrl" : "")}"; else if (t == "input" || t == "change") s += $" {e.target.value} {(e.target.@checked ? "true" : "false")}"; else if (t.StartsWith("focus") || t == "blur") { } else s += M(e) + (e.pointerType != "mouse" && t.StartsWith("pointer") ? " " + e.pointerType + (e.isPrimary ? "" : " second") : ""); log.Add("  " + s); }, true);
    }
}
static class Acts
{
    public static void Set(string name, Document d)
    {
        Element Q(string q) => d.querySelector(q); if (name.StartsWith("basic")) { Q("#cap").addEventListener("pointerdown", (Event e) => { Q("#cap").setPointerCapture(e.pointerId); }); Q("#pv").addEventListener("pointerdown", (Event e) => { e.preventDefault(); }); Q("#rm").addEventListener("click", (Event e) => { Q("#r9")?.remove(); }); Q("#up").addEventListener("pointerdown", (Event e) => { Q("#up").innerHTML = "<p id=\"u8\" style=\"position:absolute;left:10px;top:10px;width:60px;height:60px;margin:0;background:#fff\">n</p>"; }); Q("#nw").addEventListener("wheel", (Event e) => { e.preventDefault(); }); Q("#cov").addEventListener("click", () => { Q("#c1").hidden = !Q("#c1").hidden; Q("#c1").style.display = Q("#c1").hidden ? "none" : ""; }); Q("#b3").addEventListener("mousedown", (Event e) => e.preventDefault()); }
    }
    public static void Do(string s, Document d) { }
}
