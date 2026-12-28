// Drawings inside of the page: shapes, strokes with dashes, gradients and text of svg elements.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    /// <summary>One shape of a drawing with its place in the units of the view box.</summary>
    internal sealed class Bit { public Element e; public Style s; public PathData p; public Mat m; public bool live, text; public Element group; public string words; public double tx, ty; }
    /// <summary>What is kept of a drawing: its shapes, their quads, and for shapes in motion the tile that is drawn over again and again.</summary>
    internal sealed class SvgCache { public bool stale = true; public readonly List<Bit> bits = new List<Bit>(); public readonly Drawn d = new Drawn(); public Tile tile; public Key key; public int epoch, x, y; public bool one; }

    internal sealed partial class Painter
    {
        static readonly Dictionary<string, PathData> paths = new Dictionary<string, PathData>(); static readonly Dictionary<PathData, ulong> marks = new Dictionary<PathData, ulong>();
        internal static PathData PathOf(string d) { if (paths.TryGetValue(d, out var p)) return p; if (paths.Count > 4000) { paths.Clear(); marks.Clear(); } p = PathData.Parse(d); paths[d] = p; marks[p] = (ulong)p.Hash(); return p; }
        static double Num(Element e, string n, double other = 0) { string v = e.Attr(n); if (v == null) return other; double d = Js_(v); return double.IsNaN(d) ? other : v.EndsWith("%", StringComparison.Ordinal) ? d / 100 : d; } static double Js_(string v) => JS.ParseFloat(v);
        static readonly Dictionary<string, Mat> turns = new Dictionary<string, Mat>();
        /// <summary>The transform attribute.</summary>
        static Mat Turned(string s)
        {
            if (s == null) return Mat.Id; if (turns.TryGetValue(s, out var r)) return r; r = Mat.Id; int i = 0; var n = new double[6]; while (true)
            {
                int a = s.IndexOf('(', i); if (a < 0) break; int b = s.IndexOf(')', a); if (b < 0) break; string f = s.Substring(i, a - i).Trim(' ', ',', '\n', '\t'); int k = 0; foreach (string w in s.Substring(a + 1, b - a - 1).Split(sep, StringSplitOptions.RemoveEmptyEntries)) if (k < 6) n[k++] = JS.ParseFloat(w); i = b + 1;
                switch (f) { case "translate": r = r.Of(Mat.Move(n[0], k > 1 ? n[1] : 0)); break; case "scale": r = r.Of(Mat.Scale(n[0], k > 1 ? n[1] : n[0])); break; case "rotate": { var t = Mat.Turn(n[0] * Math.PI / 180); if (k > 2) t = Mat.Move(n[1], n[2]).Of(t).Of(Mat.Move(-n[1], -n[2])); r = r.Of(t); } break; case "matrix": r = r.Of(new Mat(n[0], n[1], n[2], n[3], n[4], n[5])); break; case "skewX": r = r.Of(new Mat(1, 0, Math.Tan(n[0] * Math.PI / 180), 1, 0, 0)); break; case "skewY": r = r.Of(new Mat(1, Math.Tan(n[0] * Math.PI / 180), 0, 1, 0, 0)); break; }
            }
            if (turns.Count > 2000) turns.Clear(); turns[s] = r; return r;
        }
        static readonly char[] sep = { ' ', ',', '\n', '\t', '\r' };

        /// <summary>The topmost shape of a drawing at a place: what has a fill or a stroke there.</summary>
        Element Shape(Box b, double x, double y)
        {
            var c = b.el.svgc; var v = b.view; if (c == null || v == null || c.stale) return null; Corner(v.sp, v.px, v.py, out double cx, out double cy); x -= cx; y -= cy; for (int i = c.bits.Count - 1; i >= 0; i--)
            {
                var q = c.bits[i]; if (q.text || !q.e.live) continue; var k = q.s.ink; if (!k.pointer || !k.visible) continue; if ((k.fillUrl != null || k.fill.Get(k.color) >> 24 != 0) && Inside(q.p, q.m, x, y)) return q.e; if ((k.strokeUrl != null || k.stroke.Get(k.color) >> 24 != 0) && Stroked(q, rim) && Inside(rim, q.m, x, y)) return q.e;
            }
            return null;
        }
        bool Inside(PathData p, in Mat m, double x, double y)
        {
            flat.Clear(); p.Flatten(flat, m); int n = 0; for (int s = 0; s < flat.sub; s++) { int a = flat.from[s], e = flat.End(s); for (int i = a, j = e - 1; i < e; j = i++) { double y0 = flat.y[j], y1 = flat.y[i]; if (y0 <= y == y1 <= y) continue; double X = flat.x[j] + (flat.x[i] - flat.x[j]) * (y - y0) / (y1 - y0); if (X > x) n += y1 > y0 ? 1 : -1; } } return n != 0;
        }

        static bool Alive(Element e, Style s) => s.trans.Length > 0 || s.anim.Length > 0 || e.motion != null;
        void Collect(Element e, in Mat m, List<Bit> l, bool live, Element group)
        {
            for (var c = e.first; c != null; c = c.next)
            {
                if (c.isText || c.look == null) continue; var s = c.look; if (s.display == Dis.None) continue; var t = m; string a = c.Attr("transform"); if (a != null) t = m.Of(Turned(a)); bool on = live || Alive(c, s); PathData p = null; if (c.tag == "g" || c.tag == "svg" || c.tag == "a") { var g = group; if (g == null && (s.opacity < 1 || c.motion != null)) g = c; if (s.opacity <= 0) continue; Collect(c, t, l, on, g); continue; }
                switch (c.tag)
                {
                    case "path": { string d = c.Attr("d"); if (d == null) continue; p = PathOf(d); } break;
                    case "circle": case "ellipse": case "rect": case "line": case "polygon": case "polyline": { string k = c.tag; foreach (string n in shape) { string v = c.Attr(n); if (v != null) k += " " + n + "=" + v; } if (!paths.TryGetValue(k, out p)) { p = Form(c); if (paths.Count > 4000) { paths.Clear(); marks.Clear(); } paths[k] = p; marks[p] = (ulong)p.Hash(); } } break;
                    case "text": l.Add(new Bit { e = c, s = s, m = t, live = on, text = true, group = group, words = Clean(c.textContent), tx = Num(c, "x"), ty = Num(c, "y") }); continue;
                    default: continue;
                }
                if (s.opacity > 0 && s.ink.visible) l.Add(new Bit { e = c, s = s, p = p, m = t, live = on, group = group });
            }
        }
        static readonly string[] shape = { "x", "y", "width", "height", "rx", "ry", "cx", "cy", "r", "x1", "y1", "x2", "y2", "points" };
        static string Clean(string s) { s = s.Replace('\n', ' ').Replace('\t', ' ').Trim(); while (s.Contains("  ")) s = s.Replace("  ", " "); return s; }
        static PathData Form(Element e)
        {
            var p = new PathData(); switch (e.tag)
            {
                case "circle": { double r = Num(e, "r"); if (r > 0) p.Ellipse(Num(e, "cx"), Num(e, "cy"), r, r); } break; case "ellipse": { double a = Num(e, "rx"), b = Num(e, "ry"); if (a > 0 && b > 0) p.Ellipse(Num(e, "cx"), Num(e, "cy"), a, b); } break;
                case "rect": { double w = Num(e, "width"), h = Num(e, "height"), a = Num(e, "rx", -1), b = Num(e, "ry", -1); if (a < 0) a = b; if (b < 0) b = a; a = Math.Min(Math.Max(0, a), w / 2); b = Math.Min(Math.Max(0, b), h / 2); if (w > 0 && h > 0) { if (a > 0 && b > 0) p.Round(Num(e, "x"), Num(e, "y"), w, h, a, b, a, b, a, b, a, b); else p.Rect(Num(e, "x"), Num(e, "y"), w, h); } } break;
                case "line": p.MoveTo(Num(e, "x1"), Num(e, "y1")); p.LineTo(Num(e, "x2"), Num(e, "y2")); break;
                default: { var q = (e.Attr("points") ?? "").Split(sep, StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i + 1 < q.Length; i += 2) { double x = JS.ParseFloat(q[i]), y = JS.ParseFloat(q[i + 1]); if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y); } if (e.tag == "polygon") p.Close(); } break;
            }
            return p;
        }

        /// <summary>A svg element: the shapes that stand still become one picture, those that move get one each.</summary>
        void Svg(Box b, Look v)
        {
            var e = b.el; var c = e.svgc ??= new SvgCache(); var d = c.d; if (!Good(d, b.s, v.sp, v.px, v.py, b.w, b.h) || c.stale) { c.stale = false; d.Clear(); d.epoch = atlas.epoch; Draw(c, d, b, v); }
            Corner(v.sp, v.px, v.py, out double x, out double y); Show(d, x, y, v.sp.turned ? v.clip : v.clip.And(Area(v.sp, v.px, v.py, v.px + b.w, v.py + b.h)));
        }
        static Mat ViewBox(Element e, double w, double h) { string vb = e.Attr("viewBox"); if (vb == null) return Mat.Id; var q = vb.Split(sep, StringSplitOptions.RemoveEmptyEntries); if (q.Length < 4) return Mat.Id; double x = JS.ParseFloat(q[0]), y = JS.ParseFloat(q[1]), W = JS.ParseFloat(q[2]), H = JS.ParseFloat(q[3]); if (!(W > 0) || !(H > 0)) return Mat.Id; string a = e.Attr("preserveAspectRatio"); if (a == "none") return new Mat(w / W, 0, 0, h / H, -x * w / W, -y * h / H); double k = a != null && a.EndsWith("slice", StringComparison.Ordinal) ? Math.Max(w / W, h / H) : Math.Min(w / W, h / H); return new Mat(k, 0, 0, k, (w - W * k) / 2 - x * k, (h - H * k) / 2 - y * k); }

        void Draw(SvgCache c, Drawn d, Box b, Look v)
        {
            double w = (b.w - b.bl - b.br - b.pl - b.pr) / 64.0, h = (b.h - b.bt - b.bb - b.pt - b.pb) / 64.0; if (w <= 0 || h <= 0) return; var m = v.sp.m; int px = v.px >> 6, py = v.py >> 6; double ox, oy; if (v.sp.flat) { ox = m.e - Math.Floor(m.e); oy = m.f - Math.Floor(m.f); } else { ox = px * m.a + m.e; oy = py * m.d + m.f; ox -= Math.Floor(ox); oy -= Math.Floor(oy); }
            int ax = v.px + b.bl + b.pl, ay = v.py + b.bt + b.pt, x0 = Lu.Round(ax), y0 = Lu.Round(ay), x1 = Lu.Round(ax + b.w - b.bl - b.br - b.pl - b.pr), y1 = Lu.Round(ay + b.h - b.bt - b.bb - b.pt - b.pb); if (x1 <= x0 || y1 <= y0) return;
            Mat t; if (v.sp.turned) { t = m.Of(Mat.Move(x0, y0)); t.e -= Math.Floor(px * m.a + m.e); t.f -= Math.Floor(py * m.d + m.f); } else t = new Mat(m.a, 0, 0, m.d, ox + (x0 - px) * m.a, oy + (y0 - py) * m.d); t = t.Of(ViewBox(b.el, w, h)); // the corner goes to a whole pixel, the size stays as it is
            var l = c.bits; l.Clear(); Collect(b.el, t, l, false, null); var lim = v.sp.turned ? new Rect(-4096, -4096, 4096, 4096) : new Rect((float)Math.Floor(ox + (x0 - px) * m.a), (float)Math.Floor(oy + (y0 - py) * m.d), (float)Math.Ceiling(ox + (x1 - px) * m.a), (float)Math.Ceiling(oy + (y1 - py) * m.d));
            for (int i = 0; i < l.Count;)
            {
                var q = l[i]; int j = i + 1; if (q.group != null) { while (j < l.Count && l[j].group == q.group) j++; Bits(d, l, i, j, q.group.svgc ??= new SvgCache(), lim, Fades(q.group, b.el)); i = j; continue; }
                if (q.text) { Words(d, q); i = j; continue; } if (q.live) { Bits(d, l, i, j, q.e.svgc ??= new SvgCache(), lim, 1); i = j; continue; } while (j < l.Count && !l[j].live && !l[j].text && l[j].group == null) j++; Bits(d, l, i, j, null, lim, 1); i = j;
            }
        }
        static double Fades(Element e, Element root) { double o = 1; for (; e != null && e != root; e = e.up) o *= e.look.opacity; return o; }

        // ---- shapes to pixels
        readonly Stroker stroker = new Stroker(); readonly PathData rim = new PathData(), cuts = new PathData(); double[] pat = new double[8];
        static double Res(in Mat m) { double r = Math.Max(Math.Sqrt(m.a * m.a + m.b * m.b), Math.Sqrt(m.c * m.c + m.d * m.d)); return r > 0 ? r : 1; }
        /// <summary>The line of a shape, cut into its dashes. Null: nothing is left.</summary>
        PathData Dashed(Bit q)
        {
            var k = q.s.ink; int n = k.dash.Length; if (n == 0) return q.p; int c = (n & 1) == 0 ? n : n * 2; if (pat.Length < c) pat = new double[c]; double sum = 0; for (int i = 0; i < c; i++) sum += pat[i] = k.dash[i % n].Get(1); if (sum <= 0) return q.p; stroker.Dash(q.p, cuts, pat, c, k.dashOff.Get(1), Res(q.m)); return cuts.n == 0 ? null : cuts;
        }
        /// <summary>The outline of the stroke of a shape, in units of the shape. False: there is nothing to draw.</summary>
        bool Stroked(Bit q, PathData to) { var k = q.s.ink; double w = k.strokeW.Get(1); if (!(w > 0) || q.m.Size <= 0) return false; var src = Dashed(q); if (src == null) return false; stroker.Run(src, to, w, (Cap)k.cap, (Join)k.join, k.miter, Res(q.m)); return to.n > 0; }
        static bool Thin(Bit q, out double k) => Hair.Is(q.s.ink.strokeW.Get(1), q.m, out k);
        static uint Ink_(in Color c, float o, Style s) { uint v = c.Get(s.ink.color); return o < 1 ? Vals.Alpha(v, o) : v; }
        void Tell(ref Hash h, Bit q)
        {
            var k = q.s.ink; h.Add(marks.TryGetValue(q.p, out ulong z) ? z : (ulong)q.p.Hash()); h.Add(q.m.a); h.Add(q.m.b); h.Add(q.m.c); h.Add(q.m.d); h.Add(q.m.e); h.Add(q.m.f); h.Add((double)q.s.opacity); h.Add(Ink_(k.fill, k.fillO, q.s)); h.Add(k.fillUrl); uint s = Ink_(k.stroke, k.strokeO, q.s); h.Add(s); h.Add(k.strokeUrl); if (s >> 24 == 0 && k.strokeUrl == null) return; h.Add((double)k.strokeW.Get(1)); h.Add(k.cap << 8 | k.join); h.Add((double)k.miter); if (k.dash.Length > 0) { foreach (var x in k.dash) h.Add((double)x.Get(1)); h.Add((double)k.dashOff.Get(1)); }
        }
        /// <summary>Puts shapes i..j into one tile. own: where the tile of moving shapes is kept; it is drawn over in place.</summary>
        void Bits(Drawn d, List<Bit> l, int i, int j, SvgCache own, in Rect lim, double fade)
        {
            var h = new Hash(140); h.Add(j - i); h.Add((double)lim.x0); h.Add((double)lim.y0); h.Add((double)lim.x1); h.Add((double)lim.y1); uint one = 0; bool single = j == i + 1 && !l[i].text; if (single) { var k = l[i].s.ink; uint f = Ink_(k.fill, k.fillO, l[i].s), s = Ink_(k.stroke, k.strokeO, l[i].s); bool F = f >> 24 != 0 || k.fillUrl != null, S = s >> 24 != 0 || k.strokeUrl != null; if (F == S || S && Thin(l[i], out _) || k.fillUrl != null && F || k.strokeUrl != null && S) single = false; else one = F ? f : s; if (!F && !S) return; }
            for (int n = i; n < j; n++) if (l[n].text) { h.Add(l[n].words); h.Add(l[n].s.ink.color); h.Add(l[n].m.e); h.Add(l[n].m.f); h.Add(l[n].m.a); } else Tell(ref h, l[n]); h.Add(single); var key = h.Done; Tile t; int x, y; if (own != null) { t = own.tile; x = own.x; y = own.y; if (t != null && t.tex != null && own.key.Equals(key)) { Lay(d, t, x, y, single, one, l[i].s.opacity * fade); return; } } else if ((t = atlas.Find(key)) != null) { if (!t.void_) Lay(d, t, t.full, t.none, single, one, l[i].s.opacity * fade); return; }
            // the area that is touched
            double X0 = 1e9, Y0 = 1e9, X1 = -1e9, Y1 = -1e9; for (int n = i; n < j; n++) { var q = l[n]; if (q.text) { X0 = lim.x0; Y0 = lim.y0; X1 = lim.x1; Y1 = lim.y1; continue; } var k = q.s.ink; if (k.stroke.Get(k.color) >> 24 != 0 || k.strokeUrl != null) { double a, b, c, e; bool ok; if (Thin(q, out _)) { var z = Dashed(q); if (z == null) { ok = false; a = b = c = e = 0; } else { ok = z.Around(q.m, out a, out b, out c, out e); a--; b--; c++; e++; } } else if (Stroked(q, rim)) ok = rim.Around(q.m, out a, out b, out c, out e); else { ok = false; a = b = c = e = 0; } if (ok) { X0 = Math.Min(X0, a); Y0 = Math.Min(Y0, b); X1 = Math.Max(X1, c); Y1 = Math.Max(Y1, e); } }
                if (k.fill.Get(k.color) >> 24 != 0 || k.fillUrl != null) { if (q.p.Around(q.m, out double a, out double b, out double c, out double e)) { X0 = Math.Min(X0, a); Y0 = Math.Min(Y0, b); X1 = Math.Max(X1, c); Y1 = Math.Max(Y1, e); } } }
            x = (int)Math.Floor(Math.Max(X0, lim.x0) + 1e-6); y = (int)Math.Floor(Math.Max(Y0, lim.y0) + 1e-6); int w = (int)Math.Ceiling(Math.Min(X1, lim.x1) - 1e-6) - x, g = (int)Math.Ceiling(Math.Min(Y1, lim.y1) - 1e-6) - y; if (w <= 0 || g <= 0 || w > 4096 || g > 4096) { if (own != null) own.tile = null; return; }
            if (own != null) { if (t != null && t.tex != null && (t.w != w || t.h != g)) { atlas.Drop(t); t = null; } if (t == null || t.tex == null) t = atlas.Get(w, g); own.tile = t; own.key = key; own.x = x; own.y = y; } else { t = atlas.Get(w, g, key); t.full = x; t.none = y; }
            if (single) { var k = l[i].s.ink; Big(ref mA, w * g); scan.Begin(); if (Ink_(k.fill, k.fillO, l[i].s) >> 24 != 0) scan.Add(l[i].p, l[i].m, x, y); else if (Stroked(l[i], rim)) scan.Add(rim, l[i].m, x, y); scan.Sweep(w, g, mA, 0, w, false); t.one = true; Atlas.Put(t, mA, 0, w); }
            else { var p = new Pix(w, g); for (int n = i; n < j; n++) if (l[n].text) { var dd = new Drawn(); Words(dd, l[n]); for (int z = 0; z < dd.n; z++) p.Quad(dd.q[z], -x, -y); } else Paint(p, l[n], x, y); Atlas.Put(t, p); }
            Lay(d, t, x, y, single, one, l[i].s.opacity * fade);
            void Lay(Drawn D, Tile T, int X, int Y, bool S, uint C, double O) => D.Add(T, X, Y, S ? Col.Fade(Col.Pre(C), O) : Col.Fade(Col.White, S || j > i + 1 ? fade : fade));
        }
        /// <summary>One shape into a picture: its area, then its line.</summary>
        void Paint(Pix p, Bit q, int x, int y)
        {
            var k = q.s.ink; double o = q.s.opacity; uint f = Ink_(k.fill, k.fillO, q.s), s = Ink_(k.stroke, k.strokeO, q.s); Big(ref mA, p.w * p.h); if (f >> 24 != 0 || k.fillUrl != null) { scan.Begin(); scan.Add(q.p, q.m, x, y); scan.Sweep(p.w, p.h, mA, 0, p.w, false); Fill(p, q, k.fillUrl, f, o, x, y); }
            if (s >> 24 == 0 && k.strokeUrl == null) return; if (Thin(q, out double thin)) { var z = Dashed(q); if (z == null) return; flat.Clear(); z.Flatten(flat, q.m); Hair.Draw(p, flat, x, y, Col.Fade(Col.Pre(s), o * Math.Floor(thin * 256) / 256)); } else if (Stroked(q, rim)) { scan.Begin(); scan.Add(rim, q.m, x, y); scan.Sweep(p.w, p.h, mA, 0, p.w, false); Fill(p, q, k.strokeUrl, s, o, x, y); }
        }
        void Fill(Pix p, Bit q, string url, uint color, double o, int x, int y)
        {
            if (url == null) { p.Ink(mA, 0, p.w, p.w, p.h, 0, 0, Col.Fade(Col.Pre(color), o)); return; } var g = q.e.doc.getElementById(url.TrimStart('#')); if (g == null) return; var r = new Ramp { plain = true }; for (var c = g.first; c != null; c = c.next) if (c.tag == "stop") { string at = c.Attr("offset"); uint v = Stopped(c); r.Add(at == null ? 0 : Num(c, "offset"), v); } if (r.n == 0) return;
            var m = q.m; if (g.Attr("gradientUnits") != "userSpaceOnUse") { flat.Clear(); q.p.Flatten(flat, Mat.Id, 0.01); if (!flat.Bounds(out double a, out double b, out double c, out double d)) return; m = m.Of(new Mat(c - a, 0, 0, d - b, a, b)); } string gt = g.Attr("gradientTransform"); if (gt != null) m = m.Of(Turned(gt)); if (!m.Inverse(out var inv)) return;
            bool lin = g.tag == "linearGradient"; double x1 = Num(g, "x1"), y1 = Num(g, "y1"), dx = Num(g, "x2", 1) - x1, dy = Num(g, "y2") - y1, len = dx * dx + dy * dy, cx = Num(g, "cx", .5), cy = Num(g, "cy", .5), R = Num(g, "r", .5); for (int j = 0; j < p.h; j++) for (int i = 0; i < p.w; i++) { int z = mA[j * p.w + i]; if (z == 0) continue; inv.Map(x + i + 0.5, y + j + 0.5, out double u, out double v); double t = lin ? len == 0 ? 1 : ((u - x1) * dx + (v - y1) * dy) / len : Math.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) / R; uint c = r.At(t); if (o < 1) c = Col.Fade(c, o); int A = (int)(c >> 24); if (z == 255) p.Over((j * p.w + i) * 4, (int)(c & 255), (int)(c >> 8 & 255), (int)(c >> 16 & 255), A); else p.Over((j * p.w + i) * 4, Mul((int)(c & 255), z), Mul((int)(c >> 8 & 255), z), Mul((int)(c >> 16 & 255), z), Mul(A, z)); }
        }
        /// <summary>Stops stand in defs, which has no style of its own; attributes are enough there.</summary>
        static uint Stopped(Element e) { uint c = 0xff000000; string v = e.Attr("stop-color"); if (v != null && Vals.ReadColor(v, out var k)) c = k.v; string o = e.Attr("stop-opacity"); return o == null ? c : Vals.Alpha(c, JS.ParseFloat(o)); }
        /// <summary>Text of a drawing: letters at their real size, the base line on a whole pixel.</summary>
        void Words(Drawn d, Bit q)
        {
            var k = q.s.ink; if (q.words.Length == 0 || !k.visible) return; double sc = q.m.Size; var f = FontInst.Exact(k.Font(doc.fonts), (float)(k.size * sc)); var r = f.Piece(q.words, (float)(k.spacing * sc)); q.m.Map(q.tx, q.ty, out double x, out double y); if (k.anchor == 1) x -= r.width / 2; else if (k.anchor == 2) x -= r.width; var sh = k.shadow; if (sh.Length > 0 && sc != 1) { sh = (Shadow[])sh.Clone(); for (int i = 0; i < sh.Length; i++) { sh[i].x *= (float)sc; sh[i].y *= (float)sc; sh[i].blur *= (float)sc; } } Type(d, r, 0, r.n, x, (int)Math.Floor(y + 0.5), Ink_(k.fill, k.fillO, q.s), sh, q.s.opacity);
        }
    }
}
