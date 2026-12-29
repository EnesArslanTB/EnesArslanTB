// The 2D drawing context. What is drawn on a canvas of the page is kept as a list of quads (shapes once made are used again when they only move);
// only where single pixels are written or read does a canvas become a real picture.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    /// <summary>Pixels of a canvas, straight RGBA.</summary>
    public sealed class ImageData
    {
        public readonly double width, height; public readonly byte[] data; public ImageData(double w, double h) { width = Math.Floor(w); height = Math.Floor(h); data = new byte[(int)width * (int)height * 4]; } public ImageData(byte[] d, double w) { data = d; width = Math.Floor(w); height = d.Length / 4 / (int)width; }
        /// <summary>A number as the browser stores it in such an array: rounded and held between 0 and 255.</summary>
        public static byte Clamp(double v) => v > 0 ? v >= 255 ? (byte)255 : (byte)Math.Round(v, MidpointRounding.ToEven) : (byte)0;
    }
    public sealed class TextMetrics { public double width, actualBoundingBoxLeft, actualBoundingBoxRight, actualBoundingBoxAscent, actualBoundingBoxDescent, fontBoundingBoxAscent, fontBoundingBoxDescent; }
    /// <summary>A path that can be drawn more than once; reads the d of svg paths.</summary>
    public sealed class Path2D
    {
        internal readonly PathData p; internal ulong mark; internal bool open; public Path2D() { p = new PathData(); open = true; } public Path2D(string d) { p = Painter.PathOf(d ?? ""); mark = Painter.MarkOf(p); } public Path2D(Path2D o) { p = new PathData(); p.Append(o.p); open = true; }
        internal ulong Mark => open ? (ulong)p.Hash() : mark; PathData P => open ? p : throw new InvalidOperationException("a path made from text cannot grow"); public void moveTo(double x, double y) => P.MoveTo(x, y); public void lineTo(double x, double y) => P.LineTo(x, y); public void quadraticCurveTo(double a, double b, double x, double y) => P.QuadTo(a, b, x, y); public void bezierCurveTo(double a, double b, double c, double d, double x, double y) => P.CubicTo(a, b, c, d, x, y); public void arc(double x, double y, double r, double a, double b, bool ccw = false) => P.Arc(x, y, r, a, b, ccw); public void rect(double x, double y, double w, double h) => P.Rect(x, y, w, h); public void closePath() => P.Close();
    }

    public sealed class CanvasRenderingContext2D
    {
        public Element canvas => el; internal readonly Element el; readonly Document doc; internal readonly Drawn list = new Drawn(); internal Pix pix; internal UiTexture tex; Tile whole; int W, H;
        struct State { public Mat m; public string fillS, strokeS, font, align, line, shadowS, smooth; public uint fill, stroke, shadow; public double width, alpha, miter, blur, sx, sy, dashOff; public double[] dash; public Cap cap; public Join join; public FontInst inst; public bool smoothing; public Rect clip; }
        State s; readonly Stack<State> saved = new Stack<State>(); readonly PathData path = new PathData();
        internal CanvasRenderingContext2D(Element e, bool pixels) { el = e; doc = e.doc; Resize(); if (pixels) Pixels(); }
        static readonly Rect all = new Rect(-1e6f, -1e6f, 1e6f, 1e6f);
        /// <summary>The size was set: everything is empty and as at the start.</summary>
        internal void Resize() { W = (int)el.cw; H = (int)el.ch; Wipe(); s = new State { m = Mat.Id, fillS = "#000000", strokeS = "#000000", fill = 0xff000000, stroke = 0xff000000, shadowS = "rgba(0, 0, 0, 0)", width = 1, alpha = 1, miter = 10, font = "10px sans-serif", align = "start", line = "alphabetic", smooth = "low", smoothing = true, clip = all }; saved.Clear(); path.Clear(); if (pix != null) { pix.a = new byte[W * H * 4]; pix.Set(W, H); tex = null; whole = null; Changed(0, 0, W, H); } Touched(); }
        void Wipe() { for (int i = 0; i < list.n; i++) { var t = list.q[i].t; if (t != null) { t.held--; list.q[i].t = null; } } list.Clear(); }
        void Touched() { if (el.live && el.box != null) doc.painter.stale = true; }
        void Changed(int x, int y, int w, int h) { if (tex != null) tex.Changed(Math.Max(0, x), Math.Max(0, y), Math.Min(W, x + w) - Math.Max(0, x), Math.Min(H, y + h) - Math.Max(0, y)); Touched(); }
        /// <summary>From now on real pixels.</summary>
        void Pixels() { if (pix != null) return; pix = new Pix(W, H); for (int i = 0; i < list.n; i++) pix.Quad(list.q[i], 0, 0); Wipe(); }
        /// <summary>The canvas as a picture for others to draw.</summary>
        internal Tile Whole() { Pixels(); if (tex == null) { tex = new UiTexture("canvas" + (el.id.Length > 0 ? "#" + el.id : ""), W, H, pix.a); whole = new Tile { tex = tex, w = W, h = H }; } return whole; }

        // ---- the state
        public void save() => saved.Push(s); public void restore() { if (saved.Count > 0) s = saved.Pop(); } public void reset() => Resize();
        public void setTransform(double a, double b, double c, double d, double e, double f) => s.m = new Mat(a, b, c, d, e, f); public void resetTransform() => s.m = Mat.Id; public void transform(double a, double b, double c, double d, double e, double f) => s.m = s.m.Of(new Mat(a, b, c, d, e, f));
        public void translate(double x, double y) => s.m = s.m.Of(Mat.Move(x, y)); public void scale(double x, double y) => s.m = s.m.Of(Mat.Scale(x, y)); public void rotate(double r) => s.m = s.m.Of(Mat.Turn(r));
        static bool Read(string v, out uint c) { c = 0; if (v == null || !Vals.ReadColor(v, out var k)) return false; c = k.cur ? 0xff000000 : k.v; return true; }
        public string fillStyle { get => s.fillS; set { if (Read(value, out uint c)) { s.fill = c; s.fillS = value; } } } public string strokeStyle { get => s.strokeS; set { if (Read(value, out uint c)) { s.stroke = c; s.strokeS = value; } } } public string shadowColor { get => s.shadowS; set { if (Read(value, out uint c)) { s.shadow = c; s.shadowS = value; } } }
        public double shadowBlur { get => s.blur; set { if (value >= 0) s.blur = value; } } public double shadowOffsetX { get => s.sx; set => s.sx = value; } public double shadowOffsetY { get => s.sy; set => s.sy = value; } public double globalAlpha { get => s.alpha; set { if (value >= 0 && value <= 1) s.alpha = value; } } public double lineWidth { get => s.width; set { if (value > 0) s.width = value; } } public double miterLimit { get => s.miter; set { if (value > 0) s.miter = value; } } public double lineDashOffset { get => s.dashOff; set => s.dashOff = value; }
        public string lineCap { get => s.cap == Cap.Round ? "round" : s.cap == Cap.Square ? "square" : "butt"; set { if (value == "round") s.cap = Cap.Round; else if (value == "square") s.cap = Cap.Square; else if (value == "butt") s.cap = Cap.Butt; } } public string lineJoin { get => s.join == Join.Round ? "round" : s.join == Join.Bevel ? "bevel" : "miter"; set { if (value == "round") s.join = Join.Round; else if (value == "bevel") s.join = Join.Bevel; else if (value == "miter") s.join = Join.Miter; } }
        public string textAlign { get => s.align; set { if (value == "left" || value == "right" || value == "center" || value == "start" || value == "end") s.align = value; } } public string textBaseline { get => s.line; set { if (value == "alphabetic" || value == "middle" || value == "top" || value == "bottom" || value == "hanging" || value == "ideographic") s.line = value; } } public bool imageSmoothingEnabled { get => s.smoothing; set => s.smoothing = value; } public string imageSmoothingQuality { get => s.smooth; set { if (value == "low" || value == "medium" || value == "high") s.smooth = value; } }
        /// <summary>Only drawing over what is there is supported.</summary>
        public string globalCompositeOperation { get => "source-over"; set { } }
        public void setLineDash(params double[] d) { double t = 0; foreach (double v in d) { if (!(v >= 0)) return; t += v; } if (t <= 0) { s.dash = null; return; } if ((d.Length & 1) == 0) s.dash = (double[])d.Clone(); else { s.dash = new double[d.Length * 2]; d.CopyTo(s.dash, 0); d.CopyTo(s.dash, d.Length); } }
        static readonly Dictionary<(string, int), FontInst> fonts = new Dictionary<(string, int), FontInst>();
        public string font { get => s.font; set { if (value == null || value == s.font) return; if (Face(value) == null) return; s.font = value; s.inst = null; } }
        FontInst Font => s.inst ??= Face(s.font) ?? Face("10px sans-serif");
        FontInst Face(string v)
        {
            var k = (v, doc.fonts.version); if (fonts.TryGetValue(k, out var f) && (f == null || f.book == doc.fonts)) return f; int w = 400; double size = 0; bool it = false; string fam = null; int i = 0; while (i < v.Length) { while (i < v.Length && v[i] == ' ') i++; int e = i; while (e < v.Length && v[e] != ' ') e++; if (e == i) break; string t = v.Substring(i, e - i); if (t == "italic" || t == "oblique") it = true; else if (t == "bold") w = 700; else if (t == "normal") { } else if (char.IsDigit(t[0]) || t[0] == '.') { if (t.IndexOf("px", StringComparison.Ordinal) > 0 || t.IndexOf("pt", StringComparison.Ordinal) > 0) { size = JS.ParseFloat(t) * (t.IndexOf("pt", StringComparison.Ordinal) > 0 ? 4 / 3.0 : 1); fam = v.Substring(e).Trim(); break; } double n = JS.ParseFloat(t); if (n >= 1 && n <= 1000) w = (int)n; } i = e; }
            f = size > 0 && !string.IsNullOrEmpty(fam) ? FontInst.Get(doc.fonts, fam, w, (float)size, it, false) : null; if (fonts.Count > 3000) fonts.Clear(); fonts[k] = f; return f;
        }

        // ---- the path, kept in pixels
        public void beginPath() => path.Clear(); public void closePath() => path.Close();
        public void moveTo(double x, double y) { s.m.Map(x, y, out x, out y); path.MoveTo(x, y); } public void lineTo(double x, double y) { s.m.Map(x, y, out x, out y); path.LineTo(x, y); }
        public void quadraticCurveTo(double a, double b, double x, double y) { s.m.Map(a, b, out a, out b); s.m.Map(x, y, out x, out y); path.QuadTo(a, b, x, y); } public void bezierCurveTo(double a, double b, double c, double d, double x, double y) { s.m.Map(a, b, out a, out b); s.m.Map(c, d, out c, out d); s.m.Map(x, y, out x, out y); path.CubicTo(a, b, c, d, x, y); }
        public void rect(double x, double y, double w, double h) { moveTo(x, y); lineTo(x + w, y); lineTo(x + w, y + h); lineTo(x, y + h); closePath(); }
        readonly PathData part = new PathData(); public void arc(double x, double y, double r, double a0, double a1, bool ccw = false) { part.Clear(); part.Arc(x, y, r, a0, a1, ccw); path.Append(part, s.m, true); } public void ellipse(double x, double y, double rx, double ry, double turn, double a0, double a1, bool ccw = false) { part.Clear(); part.Arc(0, 0, 1, a0, a1, ccw); path.Append(part, s.m.Of(Mat.Move(x, y)).Of(Mat.Turn(turn)).Of(Mat.Scale(rx, ry)), true); }
        /// <summary>Only clips that are straight rectangles; others are taken as the rectangle around them.</summary>
        public void clip() { var o = new Poly(); path.Flatten(o, Mat.Id); s.clip = o.Bounds(out double a, out double b, out double c, out double d) ? s.clip.And(new Rect((float)Math.Round(a), (float)Math.Round(b), (float)Math.Round(c), (float)Math.Round(d))) : new Rect(0, 0, 0, 0); }

        // ---- drawing
        Drawn Out(out int from) { if (pix != null) { from = 0; return new Drawn(); } from = list.n; return list; }
        /// <summary>New quads are there: clipped, held fast, or turned into pixels.</summary>
        void Done(Drawn d, int from)
        {
            if (s.clip.x0 > -1e5f) { int n = from; for (int i = from; i < d.n; i++) if (Painter.Slice(d.q[i], s.clip.x0, s.clip.y0, s.clip.x1, s.clip.y1, out var q)) d.q[n++] = q; d.n = n; }
            if (d == list) { for (int i = from; i < d.n; i++) if (d.q[i].t != null) d.q[i].t.held++; if (d.n > 60000) { Pixels(); Whole(); } Touched(); return; } float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; for (int i = 0; i < d.n; i++) { ref var q = ref d.q[i]; pix.Quad(q, 0, 0); x0 = Math.Min(x0, q.x0); y0 = Math.Min(y0, q.y0); x1 = Math.Max(x1, q.x1); y1 = Math.Max(y1, q.y1); } if (d.n > 0) Changed((int)Math.Floor(Math.Max(0, x0)), (int)Math.Floor(Math.Max(0, y0)), (int)Math.Ceiling(Math.Min(W, x1)) - (int)Math.Floor(Math.Max(0, x0)), (int)Math.Ceiling(Math.Min(H, y1)) - (int)Math.Floor(Math.Max(0, y0)));
        }
        bool Shaded => s.shadow >> 24 != 0 && (s.blur > 0 || s.sx != 0 || s.sy != 0);
        uint Paint(uint c) => Col.Fade(Col.Pre(c), s.alpha); uint Shade(uint c) => Col.Fade(Col.Pre(s.shadow), s.alpha * (c >> 24) / 255);
        bool Covers(double x, double y, double w, double h) => s.m.Straight && s.clip.x0 < -1e5f && Math.Min(x * s.m.a, (x + w) * s.m.a) + s.m.e <= 0.001 && Math.Min(y * s.m.d, (y + h) * s.m.d) + s.m.f <= 0.001 && Math.Max(x * s.m.a, (x + w) * s.m.a) + s.m.e >= W - 0.001 && Math.Max(y * s.m.d, (y + h) * s.m.d) + s.m.f >= H - 0.001;
        public void clearRect(double x, double y, double w, double h) { if (Covers(x, y, w, h)) { if (pix == null) Wipe(); else { Array.Clear(pix.a, 0, W * H * 4); Changed(0, 0, W, H); } Touched(); return; } Pixels(); Whole(); int x0 = Math.Max(0, (int)Math.Round(x * s.m.a + s.m.e)), y0 = Math.Max(0, (int)Math.Round(y * s.m.d + s.m.f)), x1 = Math.Min(W, (int)Math.Round((x + w) * s.m.a + s.m.e)), y1 = Math.Min(H, (int)Math.Round((y + h) * s.m.d + s.m.f)); if (x1 <= x0) return; for (int j = y0; j < y1; j++) Array.Clear(pix.a, (j * W + x0) * 4, (x1 - x0) * 4); Changed(x0, y0, x1 - x0, y1 - y0); }
        public void fillRect(double x, double y, double w, double h)
        {
            if (pix == null && !Shaded && Paint(s.fill) >> 24 == 255 && Covers(x, y, w, h)) Wipe(); if (s.m.Straight && !Shaded) { double a = x * s.m.a + s.m.e, b = y * s.m.d + s.m.f, c = (x + w) * s.m.a + s.m.e, e = (y + h) * s.m.d + s.m.f; var d = Out(out int from); d.Fill(Math.Max(0, Math.Min(a, c)), Math.Max(0, Math.Min(b, e)), Math.Min(W, Math.Max(a, c)), Math.Min(H, Math.Max(b, e)), Paint(s.fill)); Done(d, from); return; }
            part.Clear(); part.Rect(x, y, w, h); Area(part, (ulong)part.Hash(), s.m);
        }
        public void strokeRect(double x, double y, double w, double h) { part.Clear(); part.Rect(x, y, w, h); Line(part, (ulong)part.Hash(), s.m); }
        public void fill() { if (path.n > 0) Area(path, 0, Mat.Id); } public void fill(Path2D p) => Area(p.p, p.Mark, s.m);
        public void stroke() { if (path.n == 0) return; if (Simple()) return; var m = s.m; if (m.b == 0 && m.c == 0 && m.a == m.d) { Line(path, 0, Mat.Id, m.a); return; } m.e = m.f = 0; if (!m.Inverse(out var inv)) return; part.Clear(); part.Append(path, inv, false); Line(part, 0, m); } public void stroke(Path2D p) => Line(p.p, p.Mark, s.m);
        void Area(PathData p, ulong mark, in Mat m) { var d = Out(out int from); doc.painter.Shape(d, p, mark, m, 0, default, default, 0, null, 0, Paint(s.fill), Shaded ? Shade(s.fill) : 0, s.blur / 2, s.sx, s.sy, W, H); Done(d, from); }
        void Line(PathData p, ulong mark, in Mat m, double k = 1) { var d = Out(out int from); var da = s.dash; if (da != null && k != 1) { da = (double[])da.Clone(); for (int i = 0; i < da.Length; i++) da[i] *= k; } doc.painter.Shape(d, p, mark, m, s.width * k, s.cap, s.join, s.miter, da, s.dashOff * k, Paint(s.stroke), Shaded ? Shade(s.stroke) : 0, s.blur / 2, s.sx, s.sy, W, H); Done(d, from); }
        /// <summary>Lines straight across or down with flat ends are rectangles.</summary>
        bool Simple()
        {
            if (s.cap != Cap.Butt || Shaded || s.dash != null || path.n > 8 || (path.n & 1) != 0) return false; for (int i = 0; i < path.n; i += 2) { if (path.ops[i] != PathData.Op.Move || path.ops[i + 1] != PathData.Op.Line) return false; int k = i * 2; if (path.pt[k] != path.pt[k + 2] && path.pt[k + 1] != path.pt[k + 3]) return false; } if (s.m.b != 0 || s.m.c != 0 || s.m.a != s.m.d) return false;
            double w = s.width * s.m.a / 2; uint c = Paint(s.stroke); var d = Out(out int from); double vx0 = 1e9, vx1 = -1e9; for (int i = 0; i < path.n; i += 2) { int k = i * 2; double x0 = path.pt[k], y0 = path.pt[k + 1], x1 = path.pt[k + 2], y1 = path.pt[k + 3]; if (x0 == x1) { if (y0 == y1 || x0 + w <= 0 || x0 - w >= W) continue; d.Fill(x0 - w, Math.Max(0, Math.Min(y0, y1)), x0 + w, Math.Min(H, Math.Max(y0, y1)), c); if (path.n > 2) { vx0 = Math.Floor(x0 - w); vx1 = Math.Ceiling(x0 + w); } } else { if (y0 + w <= 0 || y0 - w >= H) continue; double a = Math.Max(0, Math.Min(x0, x1)), b = Math.Min(W, Math.Max(x0, x1)); if (vx0 > a && vx1 < b) { d.Fill(a, y0 - w, vx0, y0 + w, c); d.Fill(vx1, y0 - w, b, y0 + w, c); } else d.Fill(a, y0 - w, b, y0 + w, c); } } Done(d, from); return true;
        }

        // ---- text
        public TextMetrics measureText(string t) { var f = Font; double w = f.Piece(Clean(t), 0).width; return new TextMetrics { width = w, actualBoundingBoxRight = w, fontBoundingBoxAscent = f.ascent, fontBoundingBoxDescent = f.descent, actualBoundingBoxAscent = f.size * 0.7, actualBoundingBoxDescent = f.size * 0.2 }; }
        static string Clean(string t) => t == null ? "" : t.Replace('\n', ' ').Replace('\t', ' ').Replace('\r', ' ');
        public void fillText(string t, double x, double y, double maxWidth = double.PositiveInfinity) => Text(t, x, y, maxWidth, 0); public void strokeText(string t, double x, double y, double maxWidth = double.PositiveInfinity) => Text(t, x, y, maxWidth, s.width);
        void Text(string t, double x, double y, double max, double pen)
        {
            t = Clean(t); if (t.Length == 0) return; var f = Font; var r = f.Piece(t, 0); double w = r.width; if (s.align == "center") x -= w / 2; else if (s.align == "right" || s.align == "end") x -= w; switch (s.line) { case "middle": y += (f.ascent - f.descent) / 2.0; break; case "top": case "hanging": y += f.ascent; break; case "bottom": case "ideographic": y -= f.descent; break; }
            var m = s.m; uint col = pen > 0 ? s.stroke : s.fill, sh = Shaded ? Shade(col) : 0; if (m.b == 0 && m.c == 0) { if (m.a != 1 || m.d != 1) { f = FontInst.Exact(f, (float)(f.size * m.d)); r = f.Piece(t, 0); } var d = Out(out int from); double X = x * m.a + m.e; int Y = (int)Math.Floor(y * m.d + m.f + 0.5); if (X < W + 400 && X + r.width > -400 && Y > -100 && Y < H + 200) doc.painter.Print(d, r, X, Y, col, Paint(col), pen * m.d, sh, s.blur / 2, s.sx, s.sy); Done(d, from); return; }
            part.Clear(); for (int i = 0; i < r.n; i++) if (r.f[i] != 255) f.set[r.f[i]].AddTo(part, r.g[i], f.size, x + r.x[i], y, f.oblique ? 0.25 : 0); if (part.n == 0) return; if (pen > 0) Line(part, 0, m); else Area(part, 0, m); // slanted text: as shapes
        }

        // ---- pictures and pixels
        public void drawImage(Element im, double x, double y) => drawImage(im, 0, 0, im.width, im.height, x, y, im.width, im.height); public void drawImage(Element im, double x, double y, double w, double h) => drawImage(im, 0, 0, im.width, im.height, x, y, w, h);
        public void drawImage(Element im, double sx, double sy, double sw, double sh, double x, double y, double w, double h) { if (im == null || im.tag != "canvas") return; var c = im.getContext("2d"); if (c == null || c == this) return; Blit(c.Whole(), sx, sy, sw, sh, x, y, w, h); }
        /// <summary>The same with a picture of the host.</summary>
        public void drawImage(UiTexture t, double x, double y, double w, double h) => Blit(new Tile { tex = t, w = t.width, h = t.height }, 0, 0, t.width, t.height, x, y, w, h); public void drawImage(UiTexture t, double sx, double sy, double sw, double sh, double x, double y, double w, double h) => Blit(new Tile { tex = t, w = t.width, h = t.height }, sx, sy, sw, sh, x, y, w, h);
        void Blit(Tile t, double sx, double sy, double sw, double sh, double x, double y, double w, double h) { if (!s.m.Straight || w <= 0 || h <= 0) return; double a = x * s.m.a + s.m.e, b = y * s.m.d + s.m.f; var d = Out(out int from); uint c = Col.Fade(Col.White, s.alpha); if (c == 0) return; d.Add(t, a, b, a + w * s.m.a, b + h * s.m.d, sx, sy, sx + sw, sy + sh, c); Done(d, from); }
        public ImageData createImageData(double w, double h) => new ImageData(w, h);
        public ImageData getImageData(double x, double y, double w, double h) { Pixels(); Whole(); var r = new ImageData(w, h); int X = (int)x, Y = (int)y, iw = (int)r.width, ih = (int)r.height; for (int j = 0; j < ih; j++) for (int i = 0; i < iw; i++) { int u = X + i, v = Y + j; if (u < 0 || v < 0 || u >= W || v >= H) continue; int o = (v * W + u) * 4, p = (j * iw + i) * 4, a = pix.a[o + 3]; if (a == 0) continue; r.data[p + 3] = (byte)a; for (int c = 0; c < 3; c++) r.data[p + c] = a == 255 ? pix.a[o + c] : (byte)Math.Min(255, (pix.a[o + c] * 255 + a / 2) / a); } return r; }
        public void putImageData(ImageData im, double x, double y) { Pixels(); Whole(); int X = (int)x, Y = (int)y, iw = (int)im.width, ih = (int)im.height; var a = im.data; var p = pix.a; for (int j = Math.Max(0, -Y); j < ih && Y + j < H; j++) for (int i = Math.Max(0, -X); i < iw && X + i < W; i++) { int s_ = (j * iw + i) * 4, o = ((Y + j) * W + X + i) * 4, k = a[s_ + 3]; if (k == 255) { p[o] = a[s_]; p[o + 1] = a[s_ + 1]; p[o + 2] = a[s_ + 2]; p[o + 3] = 255; } else { p[o] = (byte)((a[s_] * k + 127) / 255); p[o + 1] = (byte)((a[s_ + 1] * k + 127) / 255); p[o + 2] = (byte)((a[s_ + 2] * k + 127) / 255); p[o + 3] = (byte)k; } } Changed(X, Y, iw, ih); }
    }

    internal sealed partial class Painter
    {
        internal static ulong MarkOf(PathData p) { if (!marks.TryGetValue(p, out ulong h)) marks[p] = h = (ulong)p.Hash(); return h; }
        /// <summary>A canvas of the page.</summary>
        void Canvas(Box b, Look v)
        {
            var c = b.el.ctx; if (c == null || b.el.cw < 1 || b.el.ch < 1) return; var m = v.sp.m; int x0 = Lu.Round(v.px + b.bl + b.pl), y0 = Lu.Round(v.py + b.bt + b.pt), x1 = Lu.Round(v.px + b.w - b.br - b.pr), y1 = Lu.Round(v.py + b.h - b.bb - b.pb); if (x1 <= x0 || y1 <= y0) return; double kx = (x1 - x0) / b.el.cw * m.a, ky = (y1 - y0) / b.el.ch * m.d; float X = (float)(x0 * m.a + m.e + v.sp.mx), Y = (float)(y0 * m.d + m.f + v.sp.my); var clip = v.clip.And(new Rect(X, Y, (float)(X + (x1 - x0) * m.a), (float)(Y + (y1 - y0) * m.d))); if (clip.Empty) return;
            if (c.pix != null) { var t = c.Whole(); Put(new Q { t = t, x0 = X, y0 = Y, x1 = (float)(X + b.el.cw * kx), y1 = (float)(Y + b.el.ch * ky), u1 = t.w, v1 = t.h, c = Col.White }, 0, 0, clip, op); return; }
            var l = c.list; bool same = Math.Abs(kx - 1) < 1e-6 && Math.Abs(ky - 1) < 1e-6; for (int i = 0; i < l.n; i++) { ref var q = ref l.q[i]; if (q.t != null && q.t.tex == null) continue; if (same) Put(q, X, Y, clip, op); else { var z = q; z.x0 = (float)(X + q.x0 * kx); z.x1 = (float)(X + q.x1 * kx); z.y0 = (float)(Y + q.y0 * ky); z.y1 = (float)(Y + q.y1 * ky); Put(z, 0, 0, clip, op); } }
        }

        // ---- shapes of a canvas
        /// <summary>Letters of a canvas. pen: width of the outline, 0 for full letters.</summary>
        internal void Print(Drawn d, Run r, double X, int y, uint color, uint c, double pen, uint shadow, double sigma, double sx, double sy)
        {
            var f = r.font; int lum = FontBook.Bright(color); if (shadow != 0) { if (Blur.None(sigma)) sigma = 0; int dy = (int)Math.Floor(sy + .5); if (pen <= 0) for (int i = 0; i < r.n; i++) Lay(d, f, r, i, (float)(X + r.x[i] + sx), y + dy, 0, sigma, shadow); } if (c == 0) return;
            for (int i = 0; i < r.n; i++) if (pen <= 0) Lay(d, f, r, i, (float)(X + r.x[i]), y, lum, 0, c); else if (r.f[i] != 255) { float p = (float)(X + r.x[i]) + .125f; int ix = (int)Math.Floor(p), sub = Math.Min(3, (int)((p - ix) * 4)); var l = Get(f, r.f[i], r.g[i], sub, lum, 0, pen); if (l.t != null) d.Add(l.t, ix + l.x, y + l.y, c, true); }
        }
        const double Fine = 16; // places of small shapes are told apart by 1/16 pixel
        readonly PathData outl = new PathData(), rel = new PathData();
        /// <summary>Lays a shape down: its area (width 0) or the line of a pen, with a shadow if wanted. mark: number of the path when it is known, else 0; then its points are in pixels or the matrix has no shift.</summary>
        internal void Shape(Drawn d, PathData p, ulong mark, in Mat m, double width, Cap cap, Join join, double miter, double[] dash_, double dashOff, uint c, uint shadow, double sigma, double sx, double sy, int W, int H)
        {
            if (p.n == 0 || c == 0 && shadow == 0) return; double e, f; var L = m; L.e = L.f = 0; PathData q = p; if (mark != 0) { e = m.e; f = m.f; } else { m.Map(p.pt[0], p.pt[1], out e, out f); rel.Clear(); rel.Append(p, Mat.Move(-p.pt[0], -p.pt[1]), false); q = rel; e = e + 0; }
            var h = new Hash(180); if (mark != 0) h.Add(mark); else { for (int i = 0; i < q.n; i++) h.Add((int)q.ops[i]); for (int i = 0; i < q.m; i++) h.Add((int)Math.Floor(q.pt[i] * 1024 + .5)); } h.Add((int)Math.Round(L.a * 65536)); h.Add((int)Math.Round(L.b * 65536)); h.Add((int)Math.Round(L.c * 65536)); h.Add((int)Math.Round(L.d * 65536)); h.Add((int)Math.Round(width * 4096)); if (width > 0) { h.Add((int)cap << 4 | (int)join); h.Add(miter); if (dash_ != null) { foreach (double v in dash_) h.Add(v); h.Add(dashOff); } }
            var small = h; double qe = Math.Floor(e * Fine + .5) / Fine, qf = Math.Floor(f * Fine + .5) / Fine; int ie = (int)Math.Floor(qe), jf = (int)Math.Floor(qf); small.Add((int)((qe - ie) * Fine)); small.Add((int)((qf - jf) * Fine)); var key = small.Done; Tile t = atlas.Find(key), s = null; Key sk = default; bool soft = !Blur.None(sigma); if (shadow != 0) { small.Add(sigma + 1); sk = small.Done; s = atlas.Find(sk); }
            if (t == null || shadow != 0 && s == null)
            {
                var o = Outlines(q, L, width, cap, join, miter, dash_, dashOff); if (!o.Around(L, out double x0, out double y0, out double x1, out double y1)) return; double X0 = x0 + qe - ie, Y0 = y0 + qf - jf, X1 = x1 + qe - ie, Y1 = y1 + qf - jf; int x = (int)Math.Floor(X0 + 1e-6), y = (int)Math.Floor(Y0 + 1e-6), w = (int)Math.Ceiling(X1 - 1e-6) - x, g = (int)Math.Ceiling(Y1 - 1e-6) - y; if (w <= 0 || g <= 0) return;
                if (w > 280 || g > 280) { flat.Clear(); o.Flatten(flat, L); Large(d, h, e, f, x0, y0, x1, y1, c, W, H); return; }
                Big(ref mA, w * g); scan.Begin(); scan.Add(o, L, x - (qe - ie), y - (qf - jf)); scan.Sweep(w, g, mA, 0, w, false); if (t == null) { t = atlas.Get(w, g, key); t.one = true; Atlas.Put(t, mA, 0, w); t.full = x; t.none = y; }
                if (shadow != 0 && s == null) { int R = soft ? Blur.Reach(sigma) : 0, ww = w + 2 * R, hh = g + 2 * R; Big(ref mB, ww * hh); Array.Clear(mB, 0, ww * hh); for (int i = 0; i < g; i++) Buffer.BlockCopy(mA, i * w, mB, (i + R) * ww + R, w); if (soft) Blur.Run(mB, ww, hh, sigma); s = atlas.Get(ww, hh, sk); s.one = true; Atlas.Put(s, mB, 0, ww); s.full = x - R; s.none = y - R; }
            }
            if (shadow != 0) d.Add(s, ie + s.full + Math.Round(sx), jf + s.none + Math.Round(sy), shadow); if (c != 0) d.Add(t, ie + t.full, jf + t.none, c);
        }
        /// <summary>The outline to fill, in units of the path.</summary>
        PathData Outlines(PathData q, in Mat L, double width, Cap cap, Join join, double miter, double[] dash_, double dashOff)
        {
            if (width <= 0) return q; double k = Res(L); var src = q; if (dash_ != null) { stroker.Dash(q, cuts, dash_, dash_.Length, dashOff, k); src = cuts; } stroker.Run(src, outl, width, cap, join, miter, k); return outl;
        }
        /// <summary>A shape too large for one tile, like the roads of a map: cut into squares that move along with it, and only those are made that can be seen.</summary>
        void Large(Drawn d, Hash h, double e, double f, double x0, double y0, double x1, double y1, uint c, int W, int H)
        {
            const int S = 192; int ie = (int)Math.Floor(e + 1e-7), jf = (int)Math.Floor(f + 1e-7); double fe = e - ie, ff = f - jf; h.Add((int)Math.Round(fe * 1024)); h.Add((int)Math.Round(ff * 1024)); int a0 = (int)Math.Floor((x0 + fe) / S), b0 = (int)Math.Floor((y0 + ff) / S), a1 = (int)Math.Ceiling((x1 + fe) / S), b1 = (int)Math.Ceiling((y1 + ff) / S); a0 = Math.Max(a0, (int)Math.Floor(-(double)ie / S)); b0 = Math.Max(b0, (int)Math.Floor(-(double)jf / S)); a1 = Math.Min(a1, (int)Math.Ceiling((double)(W - ie) / S)); b1 = Math.Min(b1, (int)Math.Ceiling((double)(H - jf) / S));
            for (int j = b0; j < b1; j++) for (int i = a0; i < a1; i++)
                {
                    var q = h; q.Add(i); q.Add(j); q.Add(-77); var key = q.Done; var t = atlas.Find(key); if (t == null)
                    {
                        Big(ref mA, S * S); scan.Begin(); bool any = scan.Window(flat, i * S - fe, j * S - ff, S, S); int u0 = S, v0 = S, u1 = 0, v1 = 0; if (any) { scan.Sweep(S, S, mA, 0, S, false); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (mA[y * S + x] != 0) { if (x < u0) u0 = x; if (x >= u1) u1 = x + 1; if (y < v0) v0 = y; v1 = y + 1; } }
                        if (u1 <= u0) { t = atlas.Void(key); } else { t = atlas.Get(u1 - u0, v1 - v0, key); t.one = true; t.full = u0; t.none = v0; Atlas.Put(t, mA, v0 * S + u0, S); }
                    }
                    if (!t.void_) d.Add(t, ie + i * S + t.full, jf + j * S + t.none, c);
                }
        }
    }
}
