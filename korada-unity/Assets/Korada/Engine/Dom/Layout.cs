// Sizes and places: blocks, flexible rows and columns, grids, tables, absolute boxes. All in 1/64 pixel and cut off where Chromium cuts off.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal sealed partial class Flow
    {
        const int Inf = Lu.Max, Shrink = 1;

        /// <summary>Brings the whole page into place.</summary>
        public void Run()
        {
            if (root == null || !dirty && !outsStale) return; int W = Lu.F((float)doc.width), H = Lu.F((float)doc.height); if (outsStale) { Gather(); Outs(); } root.dirty = true; int guard = 0; do { Lay(root, W, H, W, H, 0); if (outsStale) { Outs(); foreach (var o in outs) if (o.dirty || o.kaw == -2) o.up?.Dirty(); root.dirty = true; } } while (outsStale && ++guard < 4); dirty = false;
        }
        /// <summary>Collects all kids that are out of date, so that every absolute box is known before sizes are asked for.</summary>
        void Gather() { void G(Box b) { if (b.fresh) Collect(b); foreach (var q in b.kids) G(q); } G(root); }

        void Edges(Box b, int aw) { var s = b.s; b.bt = s.BT; b.br = s.BR; b.bb = s.BB; b.bl = s.BL; b.pt = Math.Max(0, s.padT.At(aw)); b.pr = Math.Max(0, s.padR.At(aw)); b.pb = Math.Max(0, s.padB.At(aw)); b.pl = Math.Max(0, s.padL.At(aw)); b.mt = s.marT.At(aw); b.mr = s.marR.At(aw); b.mb = s.marB.At(aw); b.ml = s.marL.At(aw); if (b.k == BK.Cell) { if (s.ink.collapse) { b.bt = b.extraT; b.bb = b.extraB; } b.mt = b.mr = b.mb = b.ml = 0; } }
        static int Full(Len l, int whole, int pad, Style s) => Math.Max(pad, s.borderBox ? l.At(whole) : l.At(whole) + pad);
        static bool Known(Len l, int whole) => l.Sized && (!l.Rel || whole >= 0);
        static int Fit(int v, int lo, int hi) => Math.Max(lo, Math.Min(hi, v));
        /// <summary>Puts a box at its place in the host, moved by left and top when it is relative.</summary>
        static void Put(Box q, int x, int y) { if (q.s.pos == Pos.Relative) { var s = q.s; if (s.left.Sized) x += s.left.At(q.kaw); else if (s.right.Sized) x -= s.right.At(q.kaw); if (s.top.Sized) y += s.top.At(Math.Max(0, q.kah)); else if (s.bottom.Sized) y -= s.bottom.At(Math.Max(0, q.kah)); } q.x = x; q.y = y; }
        static int Ratio(int v, float a) => (int)Math.Truncate(v / (double)a);

        int BarW(Box b) => b.s.barW == 1 ? 10 * 64 : b.s.barW == 2 ? 0 : 15 * 64;

        /// <summary>Border box width of a box in a room.</summary>
        int WidthOf(Box b, int aw, int ah, int fl)
        {
            var s = b.s; int px = b.bl + b.br + b.pl + b.pr, w; if (s.width.Sized) w = Full(s.width, aw, px, s); else if (s.width.k == K.MinC) { Inner(b); w = b.minI; } else if (s.width.k == K.MaxC) { Inner(b); w = b.maxI; }
            else if (s.aspect > 0 && Known(s.height, ah)) w = (int)(Full(s.height, ah, b.bt + b.bb + b.pt + b.pb, s) * (double)s.aspect);
            else { int av = Math.Max(px, aw - b.ml - b.mr); if ((fl & Shrink) != 0 || s.width.k == K.FitC || b.k == BK.Table || (b.el != null && !b.anon && (b.el.tag == "button" || b.el.tag == "legend"))) { Inner(b); w = Math.Min(b.maxI, Math.Max(b.minI, av)); } else w = av; }
            return Limit(b, w, aw, px);
        }
        int Limit(Box b, int w, int aw, int px) { var s = b.s; if (s.maxW.Sized) w = Math.Min(w, Full(s.maxW, aw, px, s)); if (s.minW.Sized) w = Math.Max(w, Full(s.minW, aw, px, s)); return Math.Max(w, px); }

        /// <summary>Gives a box its size in a room of aw x ah (ah &lt; 0: open) and its kids their places. fw, fh: size already decided by the parent, or -1.</summary>
        public void Lay(Box b, int aw, int ah, int fw, int fh, int fl)
        {
            if (!b.dirty && b.kaw == aw && b.kah == ah && b.kfw == fw && b.kfh == fh && b.kfl == fl) return; laid++;
            Collect(b); Edges(b, aw); b.kaw = aw; b.kah = ah; b.kfw = fw; b.kfh = fh; b.kfl = fl; b.dirty = false; b.first = b.last = Box.None; b.sbw = b.sbh = 0; b.through = false; if (b.edgeTop != null) b.edgeTop[0] = b.edgeTop[1] = b.edgeEnd[0] = b.edgeEnd[1] = 0; var s = b.s; if (b.Replaced) { Picture(b, aw, ah, fw, fh, fl); b.auto = b.h; b.exR = b.w; b.exB = b.h; return; }
            int px = b.bl + b.br + b.pl + b.pr, py = b.bt + b.bb + b.pt + b.pb; b.w = fw >= 0 ? Math.Max(fw, px) : WidthOf(b, aw, ah, fl); int lo = Known(s.minH, ah) ? Full(s.minH, ah, py, s) : 0, hi = Known(s.maxH, ah) ? Math.Max(lo, Full(s.maxH, ah, py, s)) : Inf, h = -1, ra = -1; if (fh >= 0) h = Math.Max(fh, py); else if (Known(s.height, ah)) h = Fit(Full(s.height, ah, py, s), lo, hi); else if (s.aspect > 0) h = Fit(ra = Math.Max(py, Ratio(b.w, s.aspect)), lo, hi);
            for (int pass = 0; ; pass++)
            {
                int cw = Math.Max(0, b.w - px - b.sbw), ch = h >= 0 ? Math.Max(0, h - py - b.sbh) : -1, c = Inside(b, cw, ch, Math.Max(0, lo - py), hi == Inf ? Inf : Math.Max(0, hi - py)); b.auto = ra >= 0 ? s.minH.IsAuto && !s.Clips ? Math.Max(ra, c + py) : ra : c + py + b.sbh; if (ra >= 0 && s.minH.IsAuto && !s.Clips && c + py > h) h = c + py; b.h = h >= 0 ? h : Math.Max(py, Fit(c + py + b.sbh, lo, hi)); if (b.edgeEnd != null && (h >= 0 || b.h != c + py)) b.edgeEnd[0] = b.edgeEnd[1] = 0; if (b.own && b.h - py > c) Shift(b, (b.h - py - c) / 2);
                if (b.held != null) foreach (var o in b.held) Out(o); Reach(b, c); if (pass > 2 || !s.Scrolls) break; int bar = BarW(b); bool v = b.sbw == 0 && (s.overY == Ov.Scroll || (s.overY == Ov.Auto && b.scB > b.PadH)), z = b.sbh == 0 && (s.overX == Ov.Scroll || (s.overX == Ov.Auto && b.scR > b.PadW)); if (bar == 0 || (!v && !z)) break; if (v) b.sbw = bar; else b.sbh = bar;
            }
        }
        static void Shift(Box b, int d) { foreach (var q in b.kids) if (!q.oof) q.y += d; else q.stY += d; if (b.lines != null) { for (int i = 0; i < b.lines.fn; i++) { ref var g = ref b.lines.f[i]; g.y += d; if (g.k == 3) g.b.y = g.y; } for (int i = 0; i < b.lines.rn; i++) b.lines.row[i].y += d; } if (b.first != Box.None) b.first += d; if (b.last != Box.None) b.last += d; }

        /// <summary>How far the content reaches: for scrolling, and for boxes around it that scroll.</summary>
        void Reach(Box b, int c)
        {
            int r = 0, d = 0; void See(Box q) { int x1 = q.exR, y1 = q.exB; if (q.el != null && !q.anon && q.s.transform.Length > 0) Turned(q, ref x1, ref y1); if (q.x + x1 > r) r = q.x + x1; if (q.y + y1 > d) d = q.y + y1; } if (b.lines != null && Lined(b)) { for (int i = 0; i < b.lines.fn; i++) { ref var g = ref b.lines.f[i]; if (g.k == 3) See(g.b); else { if (g.x + g.w > r) r = g.x + g.w; if (g.y + g.h > d) d = g.y + g.h; } } } else foreach (var q in b.kids) if (!q.oof) See(q); if (b.held != null) foreach (var q in b.held) if (q.s.pos != Pos.Fixed) See(q);
            b.scR = Math.Max(r, b.bl + b.pl) - b.bl; b.scB = Math.Max(d - b.bt, c > 0 || d > 0 ? c + b.pt + b.pb : 0); if (b.s.Clips) { if (b.s.Scrolls && b.kids.Count > 0) { int e = 0, f = 0; if (!Lined(b)) foreach (var q in b.kids) if (!q.oof) { e = Math.Max(e, q.x + q.w + q.mr); f = Math.Max(f, q.y + q.h + q.mb); } if (e > 0) b.scR = Math.Max(b.scR, e + b.pr - b.bl); if (f > 0) b.scB = Math.Max(b.scB, f + b.pb - b.bt); } b.exR = b.w; b.exB = b.h; } else { b.exR = Math.Max(b.w, r); b.exB = Math.Max(b.h, d); }
        }

        /// <summary>Right and lower end of what reaches out of a box with a transform. A transform that is still moving counts with its aim.</summary>
        static void Turned(Box q, ref int x1, ref int y1) { var s = q.s; if (q.el.css != null && q.el.css.transform != s.transform) { s = s.Copy(); s.transform = q.el.css.transform; } var m = Painter.Matrix(q, s); double a = x1 / 64.0, b = y1 / 64.0, X = double.MinValue, Y = double.MinValue; for (int i = 0; i < 4; i++) { m.Map((i & 1) != 0 ? a : 0, i > 1 ? b : 0, out double u, out double v); X = Math.Max(X, u); Y = Math.Max(Y, v); } x1 = (int)Math.Floor(X * 64); y1 = (int)Math.Floor(Y * 64); }

        int Inside(Box b, int cw, int ch, int lo, int hi)
        {
            switch (b.k) { case BK.Flex: return Flex(b, cw, ch, lo, hi); case BK.Grid: return Grid(b, cw, ch, lo, hi); case BK.Table: return Table(b, cw); }
            return Lined(b) ? LayLines(b, cw, ch) : Blocks(b, cw, ch, lo);
        }

        // ---- one below the other
        static bool Apart(Box b) => b.k != BK.Block || b.lvl || b.oof || b.s.Clips || b.up == null || !(b.up.k == BK.Block || b.up.k == BK.Cell) || b.own || b.el != null && b.el.tag == "fieldset"; // margins of kids stay inside

        int Blocks(Box b, int cw, int ch, int lo)
        {
            b.edgeTop ??= new int[2]; b.edgeEnd ??= new int[2]; b.edgeTop[0] = b.edgeTop[1] = b.edgeEnd[0] = b.edgeEnd[1] = 0; int x0 = b.bl + b.pl, y0 = b.bt + b.pt, y = y0, pos = 0, neg = 0; bool apart = Apart(b), atTop = !apart && y0 == 0, any = false;
            foreach (var q in b.kids)
            {
                if (q.oof) { q.stX = x0; q.stY = y + pos + neg; q.stA = q.stB = 0; continue; } q.host = b; Lay(q, cw, ch, -1, -1, 0); if (q.mt > pos) pos = q.mt; else if (q.mt < neg) neg = q.mt; var et = q.edgeTop; if (et != null && !Apart(q)) { if (et[0] > pos) pos = et[0]; if (et[1] < neg) neg = et[1]; }
                int x = x0 + q.ml; if (q.s.marL.IsAuto || q.s.marR.IsAuto) { int f = cw - q.w - q.ml - q.mr; if (f > 0) x += q.s.marL.IsAuto ? q.s.marR.IsAuto ? f / 2 : f : 0; }
                if (q.through) { Put(q, x, atTop && !any ? y : y + pos + neg); if (q.mb > pos) pos = q.mb; else if (q.mb < neg) neg = q.mb; continue; }
                if (atTop && !any) { b.edgeTop[0] = pos; b.edgeTop[1] = neg; } else y += pos + neg; any = true; Put(q, x, y); if (b.first == Box.None && q.first != Box.None) b.first = y + q.first; if (q.last != Box.None) b.last = y + q.last; y += q.h; pos = neg = 0; if (q.mb > pos) pos = q.mb; else if (q.mb < neg) neg = q.mb; var ee = q.edgeEnd; if (ee != null && !Apart(q)) { if (ee[0] > pos) pos = ee[0]; if (ee[1] < neg) neg = ee[1]; }
            }
            bool open = !apart && b.bb + b.pb == 0; if (!any && atTop) { b.edgeTop[0] = pos; b.edgeTop[1] = neg; if (open && ch < 0 && lo == 0) b.through = true; return 0; } if (open) { b.edgeEnd[0] = pos; b.edgeEnd[1] = neg; } else y += pos + neg; return Math.Max(0, y - y0);
        }

        // ---- absolute boxes
        void Out(Box o)
        {
            var c = o.cb; var s = o.s; int cw = c.PadW, ch = c.PadH; if (c == root && !(c.s.Holds)) { cw = Lu.F((float)doc.width); ch = Lu.F((float)doc.height); } Edges(o, cw); int px = o.bl + o.br + o.pl + o.pr, py = o.bt + o.bb + o.pt + o.pb; bool L = s.left.Sized, R = s.right.Sized, T = s.top.Sized, B = s.bottom.Sized; int l = L ? s.left.At(cw) : 0, r = R ? s.right.At(cw) : 0, t = T ? s.top.At(ch) : 0, bo = B ? s.bottom.At(ch) : 0, sx = 0, sy = 0; if (!L && !R || !T && !B) { for (var u = o.up; u != null && u != c; u = u.host) { sx += u.x; sy += u.y; } sx += o.stX - c.bl; sy += o.stY - c.bt; }
            int fw = -1, fh = -1, av = cw - (L ? l : !R ? sx : 0) - r - o.ml - o.mr; if (!s.width.Sized && s.width.k < K.MinC && !o.Replaced) { if (s.aspect > 0 && (Known(s.height, ch) || T && B)) { int hh = Known(s.height, ch) ? Full(s.height, ch, py, s) : ch - t - bo - o.mt - o.mb; fw = Limit(o, (int)(hh * (double)s.aspect), cw, px); } else if (L && R && o.el.tag != "button") fw = Limit(o, Math.Max(px, av), cw, px); else { Inner(o); fw = Limit(o, Math.Min(o.maxI, Math.Max(o.minI, av)), cw, px); } }
            if (T && B && !s.height.Sized && s.height.k < K.MinC && !(s.aspect > 0) && !o.Replaced && o.el.tag != "button") { fh = Math.Max(py, ch - t - bo - o.mt - o.mb); if (Known(s.maxH, ch)) fh = Math.Min(fh, Full(s.maxH, ch, py, s)); if (Known(s.minH, ch)) fh = Math.Max(fh, Full(s.minH, ch, py, s)); }
            Lay(o, cw, ch, fw, fh, 0); int x, y, ml = o.ml, mt = o.mt; if (L && R && (s.marL.IsAuto || s.marR.IsAuto)) { int f = cw - l - r - o.w - o.ml - o.mr; if (s.marL.IsAuto) ml = s.marR.IsAuto ? Math.Max(0, f) / 2 : f; } if (T && B && (s.marT.IsAuto || s.marB.IsAuto)) { int f = ch - t - bo - o.h - o.mt - o.mb; if (s.marT.IsAuto) mt = s.marB.IsAuto ? f / 2 : f; }
            x = L ? l + ml : R ? cw - r - o.mr - o.w : sx + ml + Slack(o.stA, o.stW - o.w - o.ml - o.mr); y = T ? t + mt : B ? ch - bo - o.mb - o.h : sy + mt + Slack(o.stB, o.stH - o.h - o.mt - o.mb); o.x = c.bl + x; o.y = c.bt + y; o.host = c;
        }
        static int Slack(byte k, int free) => k == 1 ? free / 2 : k == 2 ? free : 0;

        // ---- pictures and fields
        static void Natural(Box b, out int w, out int h, out double ratio)
        {
            w = h = -1; ratio = 0; var e = b.el; switch (b.k)
            {
                case BK.Canvas: w = (int)e.cw * 64; h = (int)e.ch * 64; if (e.cw > 0 && e.ch > 0) ratio = e.cw / e.ch; break; case BK.Input: if (e.input.kind == "range") { w = 129 * 64; h = 16 * 64; } else if (e.input.kind == "checkbox" || e.input.kind == "radio") w = h = 13 * 64; else { w = 170 * 64; h = 21 * 64; } break;
                default: { string a = e.Attr("width"), c = e.Attr("height"), v = e.Attr("viewBox"); if (a != null && a.IndexOf('%') < 0) w = Lu.F((float)JS.ParseFloat(a)); if (c != null && c.IndexOf('%') < 0) h = Lu.F((float)JS.ParseFloat(c)); if (w >= 0 && h > 0) ratio = w / (double)h; else if (v != null) { var q = v.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries); if (q.Length == 4) { double x = JS.ParseFloat(q[2]), y = JS.ParseFloat(q[3]); if (x > 0 && y > 0) ratio = x / y; } } if (ratio > 0) { if (w >= 0 && h < 0) h = (int)(w / ratio); else if (h >= 0 && w < 0) w = (int)(h * ratio); } } break;
            }
        }
        void Picture(Box b, int aw, int ah, int fw, int fh, int fl)
        {
            var s = b.s; Natural(b, out int nw, out int nh, out double ra); if (s.aspect > 0) ra = s.aspect; int px = b.bl + b.br + b.pl + b.pr, py = b.bt + b.bb + b.pt + b.pb, h = fh >= 0 ? fh : Known(s.height, ah) ? Full(s.height, ah, py, s) : -1, w = fw; int lo = Known(s.minH, ah) ? Full(s.minH, ah, py, s) : 0, hi = Known(s.maxH, ah) ? Full(s.maxH, ah, py, s) : Inf; bool open = false; if (h >= 0 && fh < 0) h = Fit(h, lo, hi);
            if (w < 0) { if (s.width.Sized) w = Full(s.width, aw, px, s); else if (h >= 0 && ra > 0) w = (int)((h - py) * ra) + px; else if (nw >= 0) { w = nw + px; open = true; } else if (ra > 0) w = (fl & Shrink) != 0 && false ? px : Math.Max(px, aw - b.ml - b.mr); else w = 300 * 64 + px; w = Limit(b, w, aw, px); }
            if (h < 0) { if (ra > 0 && !(open && nh >= 0 && w == nw + px)) h = (int)(Math.Max(0, w - px) / ra) + py; else if (nh >= 0) h = nh + py; else h = 150 * 64 + py; h = Fit(h, lo, hi); } b.w = Math.Max(w, px); b.h = Math.Max(h, py);
        }

        // ---- widths that the content asks for
        /// <summary>Smallest and largest width of the border box, without the box's own width taken into account.</summary>
        void Inner(Box b)
        {
            if (b.mm) return; Collect(b); var s = b.s; int px = s.BL + s.BR + Math.Max(0, s.padL.At(0)) + Math.Max(0, s.padR.At(0)), min = 0, max = 0; if (b.Replaced) { Natural(b, out int nw, out int nh, out double ra); if (nw < 0) nw = ra > 0 ? 0 : 300 * 64; b.minI = b.maxI = nw + px; b.mm = true; return; }
            switch (b.k)
            {
                case BK.Flex: FlexSizes(b, out min, out max); break; case BK.Grid: GridSizes(b, out min, out max); break; case BK.Table: TableSizes(b, out min, out max); break;
                default: if (Lined(b)) LineSizes(b, out min, out max); else foreach (var q in b.kids) if (!q.oof) { Contrib(q, out int a, out int c); if (a > min) min = a; if (c > max) max = c; } break;
            }
            if (s.overY == Ov.Scroll) px += BarW(b); b.minI = min + px; b.maxI = Math.Max(min, max) + px; b.mm = true;
        }
        /// <summary>The same with the box's own width, its limits and its margins.</summary>
        void Contrib(Box q, out int min, out int max)
        {
            var s = q.s; int px = s.BL + s.BR + Math.Max(0, s.padL.At(0)) + Math.Max(0, s.padR.At(0)); if (s.width.k == K.Px) min = max = Full(s.width, 0, px, s); else if (q.Replaced && !s.width.Rel && (s.height.k == K.Px || s.aspect > 0)) { Natural(q, out int nw, out int nh, out double ra); if (s.aspect > 0) ra = s.aspect; if (s.height.k == K.Px && ra > 0) min = max = (int)((Full(s.height, 0, s.BT + s.BB + s.padT.At(0) + s.padB.At(0), s) - (s.BT + s.BB + s.padT.At(0) + s.padB.At(0))) * ra) + px; else { Inner(q); min = q.minI; max = q.maxI; } }
            else if (s.aspect > 0 && s.height.k == K.Px && !s.width.Rel) min = max = (int)(Full(s.height, 0, 0, s) * (double)s.aspect); else { Inner(q); min = q.minI; max = q.maxI; if (s.width.k == K.MinC) max = min; else if (s.width.k == K.MaxC) min = max; if (q.Replaced && s.width.Rel) min = px; }
            if (s.maxW.k == K.Px) { int m = Full(s.maxW, 0, px, s); min = Math.Min(min, m); max = Math.Min(max, m); } if (s.minW.k == K.Px) { int m = Full(s.minW, 0, px, s); min = Math.Max(min, m); max = Math.Max(max, m); } int mm = s.marL.At(0) + s.marR.At(0); min = Math.Max(0, min + mm); max = Math.Max(0, max + mm);
        }
    }
}
