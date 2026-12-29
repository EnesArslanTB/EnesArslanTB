// Flexible rows and columns, grids and tables.
using System;
using System.Collections.Generic;

namespace Korada.Dom
{
    internal sealed partial class Flow
    {
        static Al Of(Al self, Al items) { var a = self == Al.Auto ? items : self; return a == Al.Normal || a == Al.Auto ? Al.Normal : a == Al.Left ? Al.Start : a == Al.Right ? Al.End : a; }
        sealed class Flexi { public Box b; public int bas, hyp, main, lo, hi, mm, cross, cm, line; public float grow, shrink; public bool frozen, stretch; public byte autoM, autoC; public Al al; public int gave; } // autoM, autoC: 1 before, 2 after
        readonly Stack<Flexi> spare = new Stack<Flexi>(); readonly Stack<List<Flexi>> spareL = new Stack<List<Flexi>>();
        static void ByOrder(List<Box> l) { for (int i = 1; i < l.Count; i++) { var q = l[i]; int j = i - 1; while (j >= 0 && l[j].s.order > q.s.order) { l[j + 1] = l[j]; j--; } l[j + 1] = q; } }
        List<Box> Flowing(Box b, int x0, int y0) { var l = Take(); foreach (var q in b.kids) if (q.oof) { q.stX = x0; q.stY = y0; q.stA = q.stB = 0; } else l.Add(q); ByOrder(l); return l; }
        static int Hpad(Box q) => q.bl + q.br + q.pl + q.pr; static int Vpad(Box q) => q.bt + q.bb + q.pt + q.pb;

        int Flex(Box b, int cw, int ch, int lo, int hi)
        {
            var s = b.s; bool col = s.dir >= 2, rev = (s.dir & 1) != 0, wrap = s.flexWrap != 0; int x0 = b.bl + b.pl, y0 = b.bt + b.pt, room = col ? ch : cw, gapM = col ? s.rowGap.At(Math.Max(0, ch)) : s.colGap.At(cw), gapC = col ? s.colGap.At(cw) : s.rowGap.At(Math.Max(0, ch)); var l = Flowing(b, x0, y0); int n = l.Count; if (n == 0) { Give(l); return Fit(0, lo, hi); }
            var f = spareL.Count > 0 ? spareL.Pop() : new List<Flexi>(); for (int i = 0; i < n; i++)
            {
                var q = l[i]; var qs = q.s; q.host = b; Edges(q, cw); var t = spare.Count > 0 ? spare.Pop() : new Flexi(); t.b = q; t.grow = qs.grow; t.shrink = qs.shrink; t.frozen = false; t.al = Of(qs.alignS, s.alignI); if (t.al == Al.Normal) t.al = Al.Stretch; t.autoM = (byte)(col ? (qs.marT.IsAuto ? 1 : 0) | (qs.marB.IsAuto ? 2 : 0) : (qs.marL.IsAuto ? 1 : 0) | (qs.marR.IsAuto ? 2 : 0)); t.autoC = (byte)(col ? (qs.marL.IsAuto ? 1 : 0) | (qs.marR.IsAuto ? 2 : 0) : (qs.marT.IsAuto ? 1 : 0) | (qs.marB.IsAuto ? 2 : 0)); t.mm = col ? q.mt + q.mb : q.ml + q.mr; t.cm = col ? q.ml + q.mr : q.mt + q.mb; t.stretch = t.al == Al.Stretch && t.autoC == 0 && (col ? qs.width.IsAuto : qs.height.IsAuto); var bs = qs.basis; bool cont = false; f.Add(t);
                if (!col)
                {
                    int px = Hpad(q); if (!Known(bs, cw)) bs = qs.width; if (Known(bs, cw)) t.bas = Full(bs, cw, px, qs); else if (qs.aspect > 0 && !q.Replaced && Known(qs.height, ch)) t.bas = (int)(Full(qs.height, ch, Vpad(q), qs) * (double)qs.aspect); else if (q.Replaced) { Lay(q, cw, ch, -1, -1, Shrink); t.bas = q.w; } else { Inner(q); t.bas = bs.k == K.MinC ? q.minI : q.maxI; cont = true; }
                    t.hi = Known(qs.maxW, cw) ? Full(qs.maxW, cw, px, qs) : Inf; if (Known(qs.minW, cw)) t.lo = Full(qs.minW, cw, px, qs); else if (qs.minW.IsAuto && !qs.Clips) { if (!cont) Inner(q); t.lo = q.Replaced ? Math.Min(t.bas, q.w) : q.minI; if (Known(qs.width, cw)) t.lo = Math.Min(t.lo, Full(qs.width, cw, px, qs)); t.lo = Math.Min(t.lo, t.hi); } else t.lo = px;
                }
                else
                {
                    int py = Vpad(q); if (!Known(bs, ch)) bs = qs.height; int fw = t.stretch && !q.Replaced ? Limit(q, Math.Max(Hpad(q), cw - t.cm), cw, Hpad(q)) : -1; if (Known(bs, ch)) t.bas = Full(bs, ch, py, qs); else { Lay(q, cw, -1, fw, -1, Shrink); t.bas = q.Replaced ? q.h : q.auto; cont = true; }
                    t.hi = Known(qs.maxH, ch) ? Full(qs.maxH, ch, py, qs) : Inf; if (Known(qs.minH, ch)) t.lo = Full(qs.minH, ch, py, qs); else if (qs.minH.IsAuto && !qs.Clips) { if (!cont) { Lay(q, cw, -1, fw, -1, Shrink); t.lo = q.auto; } else t.lo = t.bas; if (Known(qs.height, ch)) t.lo = Math.Min(t.lo, Full(qs.height, ch, py, qs)); t.lo = Math.Min(t.lo, t.hi); } else t.lo = py;
                }
                t.hyp = Fit(t.bas, t.lo, Math.Max(t.lo, t.hi));
            }
            // rows of items
            int lines = 1; if (wrap && room >= 0) { int x = 0; lines = 0; for (int i = 0; i < n; i++) { int o = f[i].hyp + f[i].mm; if (i > 0 && x + gapM + o > room) { lines++; x = o; } else x += (i > 0 && x > 0 || i > 0 ? gapM : 0) + o; f[i].line = lines; } lines++; } else for (int i = 0; i < n; i++) f[i].line = 0;
            int main = room; if (main < 0) { main = 0; for (int i = 0; i < n; i++) main += f[i].hyp + f[i].mm + (i > 0 ? gapM : 0); main = Fit(main, lo, hi); }
            var lc = bufs.Count > 0 ? bufs.Pop() : new int[24]; if (lc.Length < lines * 3) lc = new int[lines * 3 + 12]; // cross size, base line, start
            for (int k = 0, i = 0; k < lines; k++)
            {
                int j = i; while (j < n && f[j].line == k) j++; Bend(f, i, j, main, gapM); int up = 0, down = 0, big = 0; bool bl = false; for (int m = i; m < j; m++)
                {
                    var t = f[m]; var q = t.b; if (!col) { Lay(q, cw, ch, t.main, -1, 0); t.cross = q.h; if (t.al == Al.Baseline && t.autoC == 0) { int a = (q.first == Box.None ? q.h : q.first) + q.mt; up = Math.Max(up, a); down = Math.Max(down, q.h + t.cm - a); bl = true; } else big = Math.Max(big, t.cross + t.cm); }
                    else { int fw = t.stretch && !q.Replaced ? Limit(q, Math.Max(Hpad(q), cw - t.cm), cw, Hpad(q)) : -1; Lay(q, cw, ch, fw, t.main, Shrink); t.cross = q.w; big = Math.Max(big, t.cross + t.cm); }
                }
                lc[k * 3] = Math.Max(big, up + down); lc[k * 3 + 1] = up; _ = bl; i = j;
            }
            int cRoom = col ? cw : ch; if (!wrap) { lc[0] = cRoom >= 0 ? cRoom : Fit(lc[0], lo, hi); } int sum = (lines - 1) * gapC; for (int k = 0; k < lines; k++) sum += lc[k * 3]; int cross = cRoom >= 0 ? cRoom : Fit(sum, lo, hi), at = 0, more = 0;
            if (wrap) { int free = cross - sum; var ac = s.alignC; if ((ac == Al.Normal || ac == Al.Stretch) && free > 0) { int left = free; for (int k = 0; k < lines; k++) { int d = left / (lines - k); lc[k * 3] += d; left -= d; } } else Spread(ac, free, lines, out at, out more); }
            for (int k = 0; k < lines; k++) { int z = s.flexWrap == 2 ? cross - at - lc[k * 3] : at; lc[k * 3 + 2] = z; at += lc[k * 3] + gapC + more; }
            // places
            for (int k = 0, i = 0; k < lines; k++)
            {
                int j = i, used = 0, autos = 0; while (j < n && f[j].line == k) { used += f[j].main + f[j].mm + (j > i ? gapM : 0); autos += (f[j].autoM & 1) + (f[j].autoM >> 1); j++; } int free = main - used, p = 0, gap = 0, each = 0; if (autos > 0 && free > 0) each = free / autos; else if (autos == 0) Spread(s.justC, free, j - i, out p, out gap);
                for (int m = i; m < j; m++)
                {
                    var t = f[m]; var q = t.b; int room2 = lc[k * 3]; if (t.stretch) { if (!col) { int fh = room2 - t.cm; if (Known(q.s.maxH, ch)) fh = Math.Min(fh, Full(q.s.maxH, ch, Vpad(q), q.s)); if (Known(q.s.minH, ch)) fh = Math.Max(fh, Full(q.s.minH, ch, Vpad(q), q.s)); fh = Math.Max(fh, Vpad(q)); if (fh != q.h || q.kfh != fh) Lay(q, cw, ch, t.main, fh, 0); t.cross = q.h; } else { int fw = Limit(q, Math.Max(Hpad(q), room2 - t.cm), cw, Hpad(q)); if (q.w != fw) Lay(q, cw, ch, fw, t.main, Shrink); t.cross = q.w; } }
                    int slack = room2 - t.cross - t.cm, c = 0; if (t.autoC != 0) { if (slack > 0) c = t.autoC == 3 ? slack / 2 : t.autoC == 1 ? slack : 0; } else if (t.al == Al.End) c = slack; else if (t.al == Al.Center) c = slack / 2; else if (t.al == Al.Baseline && !col) c = lc[k * 3 + 1] - ((q.first == Box.None ? q.h : q.first) + q.mt);
                    if ((t.autoM & 1) != 0) p += each; int a = rev ? main - p - t.main - t.mm : p; c += lc[k * 3 + 2]; if (!col) Put(q, x0 + a + q.ml, y0 + c + q.mt); else Put(q, x0 + c + q.ml, y0 + a + q.mt); p += t.main + t.mm + gapM + gap; if ((t.autoM & 2) != 0) p += each;
                }
                if (k == 0) { Box q = null; for (int m = i; m < j && q == null; m++) if (f[m].al == Al.Baseline && !col) q = f[m].b; q ??= f[rev && col ? i : i].b; b.first = q.y + (q.first == Box.None ? q.h : q.first); } if (k == lines - 1) { var q = f[i].b; b.last = q.y + (q.last == Box.None ? q.h : q.last); } i = j;
            }
            for (int i = 0; i < n; i++) { f[i].b = null; spare.Push(f[i]); } f.Clear(); spareL.Push(f); bufs.Push(lc); Give(l); return col ? main : cross;
        }
        readonly Stack<int[]> bufs = new Stack<int[]>();
        /// <summary>Where the first one starts and what comes between them when room is left.</summary>
        static void Spread(Al a, int free, int n, out int start, out int gap)
        {
            start = gap = 0; switch (a) { case Al.End: case Al.Right: start = free; break; case Al.Center: start = free / 2; break; case Al.Between: if (free > 0 && n > 1) gap = free / (n - 1); break; case Al.Around: if (free > 0) { gap = free / n; start = gap / 2; } else start = free / 2; break; case Al.Evenly: if (free > 0) start = gap = free / (n + 1); else start = free / 2; break; }
        }
        /// <summary>Lets the items i..j grow or shrink into the room.</summary>
        static void Bend(List<Flexi> f, int i, int j, int room, int gap)
        {
            int sum = (j - i - 1) * gap; for (int m = i; m < j; m++) sum += f[m].hyp + f[m].mm; bool grow = sum < room; int free = room - (j - i - 1) * gap; for (int m = i; m < j; m++) { var t = f[m]; free -= t.mm; if ((grow ? t.grow : t.shrink) == 0 || (grow ? t.bas > t.hyp : t.bas < t.hyp)) { t.frozen = true; t.main = t.hyp; free -= t.hyp; } else { t.main = t.bas; free -= t.bas; } } int first = free;
            for (int round = 0; round < 50; round++)
            {
                double factors = 0, scaled = 0; bool any = false; for (int m = i; m < j; m++) { var t = f[m]; if (t.frozen) continue; any = true; factors += grow ? t.grow : t.shrink; scaled += t.shrink * (double)t.bas; } if (!any) return; int rest = free; for (int m = i; m < j; m++) if (!f[m].frozen) f[m].gave = 0;
                if (factors > 0 && factors < 1) { int part = (int)(first * factors); if (Math.Abs(part) < Math.Abs(rest)) rest = part; } int off = 0; for (int m = i; m < j; m++) { var t = f[m]; if (t.frozen) continue; double x = grow ? (rest > 0 && factors > 0 ? rest * (double)t.grow / factors : 0) : rest < 0 && scaled > 0 ? rest * (double)t.shrink * t.bas / scaled : 0; int v = t.bas + (int)Math.Floor(x + 0.5), z = Fit(v, t.lo, Math.Max(t.lo, t.hi)); t.main = z; t.gave = z - v; off += t.gave; }
                free = room - (j - i - 1) * gap; bool done = off == 0; for (int m = i; m < j; m++) { var t = f[m]; if (!t.frozen && (done || (off > 0 ? t.gave > 0 : t.gave < 0))) t.frozen = true; free -= t.mm + (t.frozen ? t.main : t.bas); } if (done) return;
            }
        }
        void FlexSizes(Box b, out int min, out int max)
        {
            var s = b.s; bool col = s.dir >= 2, wrap = s.flexWrap != 0; min = max = 0; int n = 0, gap = col ? 0 : Math.Max(0, s.colGap.At(0)); foreach (var q in b.kids) { if (q.oof) continue; Contrib(q, out int a, out int c); if (col) { min = Math.Max(min, a); max = Math.Max(max, c); } else { if (wrap) min = Math.Max(min, a); else min += a + (n > 0 ? gap : 0); max += c + (n > 0 ? gap : 0); } n++; }
        }

        // ---- grids
        struct Tr { public Len min, max; public int bas, lim, pos; public float fr; }
        sealed class Cell { public Box b; public int c, cs, r, rs, w, h, up; public Al ax, ay; public bool wide; public int fw; } // c, r: track; cs, rs: how many; up: base line; wide: stretched

        const float Eps = 1.1920929e-7f; // single precision as in Chromium: the same rounding faults give the same widths
        static int Count(Track[] t) { int n = 0; foreach (var q in t) n += q.rep != null ? q.rep.Length * Math.Max(1, q.count) : 1; return n; }
        /// <summary>Writes the tracks out one by one; auto-fill takes as many as fit.</summary>
        static List<Tr> Tracks(Track[] l, int room, int gap)
        {
            var r = new List<Tr>(); void One(in Track q) { var t = new Tr { min = q.min, max = q.max }; if (q.max.k == K.Fr) t.fr = q.max.px; if (room < 0) { if (t.min.Rel) t.min = Len.Auto; if (t.max.Rel) t.max = Len.Auto; } r.Add(t); }
            foreach (var q in l) { if (q.rep == null) { One(q); continue; } int n = q.count; if (n < 0) { long w = 0; foreach (var x in q.rep) w += Math.Max(0, x.max.Sized ? Math.Max(x.max.At(room), x.min.Sized ? x.min.At(room) : 0) : x.min.At(room)); w += q.rep.Length * gap; n = room < 0 || w <= 0 ? 1 : (int)Math.Max(1, (room + gap) / w); } for (int i = 0; i < n; i++) foreach (var x in q.rep) One(x); } return r;
        }
        static void Span(int a, int b, int n, out int at, out int span)
        {
            at = -1; span = 1; int A = a, B = b; if (A < 0) A = n + 2 + A; if (B < 0) B = n + 2 + B; bool sa = a >= 10000, sb = b >= 10000; if (a != 0 && !sa) { at = A - 1; if (b != 0 && !sb) { span = B - A; if (span < 0) { at = B - 1; span = -span; } if (span == 0) span = 1; } else if (sb) span = b - 10000; } else if (b != 0 && !sb) { span = sa ? a - 10000 : 1; at = B - 1 - span; } else if (sa) span = a - 10000; else if (sb) span = b - 10000;
        }
        /// <summary>Gives every item its tracks.</summary>
        List<Cell> Places(Box b, List<Box> l, int nc, int nr, out int cols, out int rows)
        {
            var s = b.s; var r = new List<Cell>(l.Count); cols = Math.Max(1, nc); rows = nr; bool byCol = (s.flow & 1) != 0, dense = (s.flow & 2) != 0; var used = new HashSet<long>(); foreach (var q in l) { Span(q.s.colA, q.s.colB, nc, out int c, out int cs); Span(q.s.rowA, q.s.rowB, nr, out int w, out int rs); var t = new Cell { b = q, c = c, cs = cs, r = w, rs = rs }; r.Add(t); if (c >= 0) cols = Math.Max(cols, c + cs); else cols = Math.Max(cols, byCol ? 1 : cs); if (byCol) rows = Math.Max(rows, w >= 0 ? w + rs : rs); }
            bool Free(int c, int w, int cs, int rs) { for (int i = 0; i < rs; i++) for (int j = 0; j < cs; j++) if (used.Contains((long)(w + i) << 20 | (uint)(c + j))) return false; return true; } void Take_(Cell t) { for (int i = 0; i < t.rs; i++) for (int j = 0; j < t.cs; j++) used.Add((long)(t.r + i) << 20 | (uint)(t.c + j)); }
            foreach (var t in r) if (t.c >= 0 && t.r >= 0) Take_(t); if (byCol) { foreach (var t in r) if (t.c >= 0 && t.r < 0) { int w = 0; while (!Free(t.c, w, t.cs, t.rs)) w++; t.r = w; Take_(t); } int cc = 0, cr = 0; int nrw = Math.Max(1, rows); foreach (var t in r) { if (t.c >= 0) continue; if (dense) cc = cr = 0; if (t.r >= 0) { int c = dense ? 0 : cc; while (!Free(c, t.r, t.cs, t.rs)) c++; t.c = c; cc = c; } else { while (true) { if (cr + t.rs > nrw) { cr = 0; cc++; continue; } if (Free(cc, cr, t.cs, t.rs)) break; cr++; } t.c = cc; t.r = cr; } Take_(t); } }
            else
            {
                foreach (var t in r) if (t.r >= 0 && t.c < 0) { int c = 0; while (!Free(c, t.r, t.cs, t.rs)) c++; t.c = c; cols = Math.Max(cols, c + t.cs); Take_(t); }
                int cc = 0, cr = 0; foreach (var t in r) { if (t.r >= 0) continue; if (dense) cc = cr = 0; if (t.c >= 0) { if (t.c < cc) cr++; cc = t.c; while (!Free(t.c, cr, t.cs, t.rs)) cr++; t.r = cr; } else { while (true) { if (cc + t.cs > cols) { cc = 0; cr++; continue; } if (Free(cc, cr, t.cs, t.rs)) break; cc++; } t.c = cc; t.r = cr; } Take_(t); }
            }
            foreach (var t in r) { cols = Math.Max(cols, t.c + t.cs); rows = Math.Max(rows, t.r + t.rs); } return r;
        }
        static Tr[] All(List<Tr> l, int n, Track[] auto, int room) { var r = new Tr[n]; for (int i = 0; i < n; i++) if (i < l.Count) r[i] = l[i]; else { var q = auto[(i - l.Count) % auto.Length]; r[i] = new Tr { min = q.min, max = q.max, fr = q.max.k == K.Fr ? q.max.px : 0 }; } return r; }

        /// <summary>The track sizes. mode: 0 real layout, 1 smallest, 2 largest width asked for. ask(item, kind): 0 what it needs at least, 1 min-content, 2 max-content.</summary>
        static void Sizes(Tr[] t, List<Cell> cells, bool rows, int room, int gap, int mode, Al content, int least, Func<Cell, int, int> ask)
        {
            int n = t.Length; for (int i = 0; i < n; i++) { ref var q = ref t[i]; q.bas = q.min.Sized ? Math.Max(0, q.min.At(Math.Max(0, room))) : 0; q.lim = q.max.Sized ? Math.Max(q.bas, q.max.At(Math.Max(0, room))) : Inf; }
            int maxSpan = 1; foreach (var c in cells) maxSpan = Math.Max(maxSpan, rows ? c.rs : c.cs); for (int sp = 1; sp <= maxSpan; sp++) for (int flex = 0; flex < 2; flex++) foreach (var c in cells)
                    {
                        int a = rows ? c.r : c.c, k = rows ? c.rs : c.cs; if (k != sp) continue; bool fr = false, intr = false; for (int i = a; i < a + k; i++) { if (t[i].fr > 0) fr = true; if (!t[i].min.Sized || (!t[i].max.Sized && t[i].max.k != K.Fr)) intr = true; } if (!intr || fr != (flex == 1)) continue;
                        if (k == 1)
                        {
                            ref var q = ref t[a]; if (!q.min.Sized) { int v = q.min.k == K.MinC ? ask(c, 1) : q.min.k == K.MaxC ? ask(c, 2) : mode == 2 ? ask(c, 2) : mode == 1 ? ask(c, 1) : ask(c, 0); if (q.max.Sized && q.min.IsAuto) v = Math.Min(v, q.lim); if (v > q.bas) q.bas = v; } if (q.max.k == K.MinC) { int v = ask(c, 1); q.lim = q.lim == Inf ? v : Math.Max(q.lim, v); } else if (q.max.IsAuto || q.max.k == K.MaxC) { int v = ask(c, 2); q.lim = q.lim == Inf ? v : Math.Max(q.lim, v); } if (q.lim < q.bas) q.lim = q.bas; continue;
                        }
                        // over several tracks: the ones that take their size from the content share what is missing
                        int need = ask(c, mode == 2 ? 2 : mode == 1 ? 1 : 0) - (k - 1) * gap, cnt = 0; float frs = 0; for (int i = a; i < a + k; i++) { need -= t[i].bas; if (!t[i].min.Sized && (!fr || t[i].fr > 0)) { cnt++; frs += t[i].fr; } } if (need > 0 && cnt > 0) { for (int i = a; i < a + k; i++) if (!t[i].min.Sized && (!fr || t[i].fr > 0)) { int d = fr && frs > 0 ? (int)(need * (t[i].fr / frs)) : need / cnt; if (fr && frs > 0) { frs -= t[i].fr; } else cnt--; t[i].bas += d; need -= d; if (t[i].lim < t[i].bas) t[i].lim = t[i].bas; } }
                        int want = ask(c, 2) - (k - 1) * gap; cnt = 0; for (int i = a; i < a + k; i++) { want -= t[i].lim == Inf ? t[i].bas : t[i].lim; if (!t[i].max.Sized && t[i].fr == 0) cnt++; } if (cnt > 0) for (int i = a; i < a + k; i++) if (!t[i].max.Sized && t[i].fr == 0) { int d = want > 0 ? want / cnt : 0; cnt--; if (t[i].lim == Inf) t[i].lim = t[i].bas; t[i].lim += d; want -= d; }
                    }
            for (int i = 0; i < n; i++) if (t[i].lim == Inf && t[i].fr == 0) t[i].lim = t[i].bas; long used = (n - 1) * (long)gap; foreach (var q in t) used += q.bas;
            // up to the limits
            if (mode == 2 || (room < 0 && mode == 0)) { for (int i = 0; i < n; i++) if (t[i].fr == 0) t[i].bas = Math.Max(t[i].bas, t[i].lim); }
            else if (mode == 0) { int free = (int)(room - used); while (free > 0) { int c = 0; for (int i = 0; i < n; i++) if (t[i].fr == 0 && t[i].bas < t[i].lim) c++; if (c == 0) break; bool hit = false; int share = free / c; for (int i = 0; i < n && !hit; i++) if (t[i].fr == 0 && t[i].bas < t[i].lim && t[i].lim - t[i].bas <= share) hit = true; int k = c; for (int i = 0; i < n; i++) { ref var q = ref t[i]; if (q.fr != 0 || q.bas >= q.lim) continue; int d = hit ? Math.Min(share, q.lim - q.bas) : free / k--; q.bas += d; free -= d; } if (!hit) break; } }
            // fr
            float all = 0; foreach (var q in t) all += q.fr; if (all > 0)
            {
                double fr = 0; if (mode == 0 && room >= 0)
                {
                    var stiff = new bool[n]; while (true) { double left = room - (n - 1) * (double)gap; double fs = 0; for (int i = 0; i < n; i++) if (t[i].fr > 0 && !stiff[i]) fs += t[i].fr; else left -= t[i].bas; if (fs < 1) fs = 1; fr = Math.Max(0, left / fs); bool again = false; for (int i = 0; i < n; i++) if (t[i].fr > 0 && !stiff[i] && t[i].bas > fr * t[i].fr) { stiff[i] = true; again = true; } if (!again) break; }
                    float carry = 0, one = (float)fr; for (int i = 0; i < n; i++) if (t[i].fr > 0 && !stiff[i]) { float v = (float)((float)(one * t[i].fr) + carry); int w = (int)(float)(v + Eps); carry = Math.Max(0, (float)(v - w)); if (w > t[i].bas) t[i].bas = w; }
                }
                else { for (int i = 0; i < n; i++) if (t[i].fr > 0) fr = Math.Max(fr, t[i].bas / Math.Max(1.0, t[i].fr)); if (mode != 1) foreach (var c in cells) { int a = rows ? c.r : c.c, k = rows ? c.rs : c.cs; float fs = 0; int rest = ask(c, 2) - (k - 1) * gap; for (int i = a; i < a + k; i++) if (t[i].fr > 0) fs += t[i].fr; else rest -= t[i].bas; if (fs > 0) fr = Math.Max(fr, rest / (double)Math.Max(1, fs)); } float carry = 0, one = (float)fr; for (int i = 0; i < n; i++) if (t[i].fr > 0) { float v = (float)((float)(one * t[i].fr) + carry); int w = (int)(float)(v + Eps); carry = Math.Max(0, (float)(v - w)); t[i].bas = Math.Max(t[i].bas, w); } }
            }
            // auto tracks take the rest
            if (mode == 0 && (content == Al.Normal || content == Al.Stretch)) { int end = room >= 0 ? room : least; long sum = (n - 1) * (long)gap; int c = 0; foreach (var q in t) { sum += q.bas; if (q.max.IsAuto) c++; } int free = (int)Math.Max(int.MinValue, end - sum); if (free > 0 && c > 0) for (int i = 0; i < n; i++) if (t[i].max.IsAuto) { int d = free / c--; t[i].bas += d; free -= d; } }
        }
        static int Lineup(Tr[] t, int gap, int room, Al a) { int sum = (t.Length - 1) * gap; foreach (var q in t) sum += q.bas; int p = 0, more = 0; if (room >= 0 && t.Length > 0) Spread(a, room - sum, t.Length, out p, out more); for (int i = 0; i < t.Length; i++) { t[i].pos = p; p += t[i].bas + gap + more; } return sum; }

        /// <summary>What an item asks of its columns.</summary>
        int AskWide(Cell c, int kind)
        {
            Contrib(c.b, out int min, out int max); if (kind == 2) return max; if (kind == 1) return min; var s = c.b.s; if (!s.width.IsAuto && !s.width.Rel) return min; int m = s.marL.At(0) + s.marR.At(0), px = s.BL + s.BR + Math.Max(0, s.padL.At(0)) + Math.Max(0, s.padR.At(0)); return s.minW.IsAuto && !s.Clips ? min : Math.Max(0, Math.Min(min, m + (s.minW.k == K.Px ? Full(s.minW, 0, px, s) : px)));
        }
        readonly Dictionary<Box, List<Cell>> placed = new Dictionary<Box, List<Cell>>();

        int Grid(Box b, int cw, int ch, int lo, int hi)
        {
            var s = b.s; int x0 = b.bl + b.pl, y0 = b.bt + b.pt, gx = s.colGap.At(cw), gy = s.rowGap.At(Math.Max(0, ch)); var l = Flowing(b, x0, y0); var tc = Tracks(s.cols, cw, gx); var tr = Tracks(s.rows, ch, gy); var cells = Places(b, l, tc.Count, tr.Count, out int nc, out int nr); Give(l);
            var C = All(tc, nc, s.autoCols, cw); var R = All(tr, nr, s.autoRows, ch); Sizes(C, cells, false, cw, gx, 0, s.justC, 0, AskWide); Lineup(C, gx, cw, s.justC);
            foreach (var t in cells)
            {
                var q = t.b; q.host = b; int w = (t.cs - 1) * gx; if (t.cs == 1) w = C[t.c].bas; else w = C[t.c + t.cs - 1].pos + C[t.c + t.cs - 1].bas - C[t.c].pos; t.w = w; Edges(q, w); var qs = q.s; t.ax = Of(qs.justS, s.justI); t.ay = Of(qs.alignS, s.alignI); bool free = !qs.marL.IsAuto && !qs.marR.IsAuto; if (t.ax == Al.Normal) t.ax = q.Replaced ? Al.Start : Al.Stretch; t.wide = t.ax == Al.Stretch && free && qs.width.IsAuto; t.fw = t.wide ? Limit(q, Math.Max(Hpad(q), w - q.ml - q.mr), w, Hpad(q)) : -1; if (t.wide && qs.aspect > 0 && Known(qs.height, -1)) t.fw = -1;
                Lay(q, w, -1, t.fw, -1, Shrink); t.h = q.h + q.mt + q.mb; t.up = t.ay == Al.Baseline ? (q.first == Box.None ? q.h : q.first) + q.mt : -1;
            }
            for (int r = 0; r < nr; r++) { int up = -1; foreach (var t in cells) if (t.r == r && t.up > up) up = t.up; if (up >= 0) foreach (var t in cells) if (t.r == r && t.up >= 0) { t.up = up - t.up; t.h += t.up; } } foreach (var t in cells) if (t.up < 0) t.up = 0;
            Sizes(R, cells, true, ch, gy, 0, s.alignC, lo, (c, kind) => kind == 0 && c.b.s.Clips && c.b.s.minH.IsAuto && !Known(c.b.s.height, -1) ? c.b.mt + c.b.mb + Vpad(c.b) : c.h); int sum = Lineup(R, gy, -1, s.alignC), H = ch >= 0 ? ch : Fit(sum, lo, hi); Lineup(R, gy, H, s.alignC); int bas = -1;
            foreach (var t in cells)
            {
                var q = t.b; var qs = q.s; int h = R[t.r + t.rs - 1].pos + R[t.r + t.rs - 1].bas - R[t.r].pos, fh = -1; if (nr == 0) h = 0; bool free = !qs.marT.IsAuto && !qs.marB.IsAuto; var ay = t.ay; if (ay == Al.Normal) ay = q.Replaced || (qs.aspect > 0 && !(qs.width.IsAuto && !t.wide)) ? Al.Start : Al.Stretch; if (ay == Al.Stretch && free && qs.height.IsAuto && !(q.Replaced && t.ay == Al.Normal)) { int py = Vpad(q); fh = Math.Max(py, h - q.mt - q.mb); if (Known(qs.maxH, h)) fh = Math.Min(fh, Full(qs.maxH, h, py, qs)); if (Known(qs.minH, h)) fh = Math.Max(fh, Full(qs.minH, h, py, qs)); }
                Lay(q, t.w, h, t.fw, fh, Shrink); int sx = t.w - q.w - q.ml - q.mr, sy = h - q.h - q.mt - q.mb, x = C[t.c].pos + q.ml, y = R[t.r].pos + q.mt; if (qs.marL.IsAuto || qs.marR.IsAuto) { if (sx > 0) x += qs.marL.IsAuto ? qs.marR.IsAuto ? sx / 2 : sx : 0; } else if (t.ax == Al.End) x += sx; else if (t.ax == Al.Center) x += sx / 2;
                if (!free) { if (sy > 0) y += qs.marT.IsAuto ? qs.marB.IsAuto ? sy / 2 : sy : 0; } else if (ay == Al.End) y += sy; else if (ay == Al.Center) y += sy / 2; else if (ay == Al.Baseline) y += t.up; Put(q, x0 + x, y0 + y); if (t.r == 0 && (bas < 0 || (t.ay == Al.Baseline && bas < 1000000))) bas = (t.ay == Al.Baseline ? 1000000 : 0) + q.y + (q.first == Box.None ? q.h : q.first);
            }
            if (bas >= 0) b.first = b.last = bas >= 1000000 ? bas - 1000000 : bas; return H;
        }
        void GridSizes(Box b, out int min, out int max)
        {
            var s = b.s; int gx = Math.Max(0, s.colGap.At(0)); var l = Flowing(b, 0, 0); var tc = Tracks(s.cols, -1, gx); var cells = Places(b, l, tc.Count, Count(s.rows), out int nc, out _); Give(l); min = max = 0; for (int mode = 1; mode < 3; mode++) { var C = All(tc, nc, s.autoCols, -1); Sizes(C, cells, false, -1, gx, mode, Al.Start, 0, AskWide); int sum = (nc - 1) * gx; foreach (var q in C) sum += q.bas; if (mode == 1) min = sum; else max = sum; }
        }

        // ---- tables: columns after their content, rows one below the other. Only what the crafting page needs.
        List<Box> RowsOf(Box b) { var r = Take(); void G(Box g) { Collect(g); foreach (var q in g.kids) if (q.k == BK.Row) r.Add(q); else if (q.k == BK.Group) G(q); } foreach (var h in b.kids) if (h.k == BK.Group && h.el.tag == "thead") G(h); foreach (var h in b.kids) if (h.k == BK.Group && h.el.tag != "thead" && h.el.tag != "tfoot") G(h); foreach (var h in b.kids) if (h.k == BK.Group && h.el.tag == "tfoot") G(h); return r; }
        void Columns(List<Box> rows, out int[] min, out int[] max) { int n = 0; foreach (var r in rows) { Collect(r); n = Math.Max(n, r.kids.Count); } min = new int[n]; max = new int[n]; foreach (var r in rows) for (int i = 0; i < r.kids.Count; i++) { Contrib(r.kids[i], out int a, out int c); if (a > min[i]) min[i] = a; if (c > max[i]) max[i] = c; } }
        void TableSizes(Box b, out int min, out int max) { var rows = RowsOf(b); Columns(rows, out var a, out var c); Give(rows); int gap = b.s.ink.collapse ? 0 : Lu.F(b.s.ink.cellGap); min = max = gap; foreach (int v in a) min += v + gap; foreach (int v in c) max += v + gap; }
        int Table(Box b, int cw)
        {
            var rows = RowsOf(b); Columns(rows, out var min, out var max); int n = min.Length, gap = b.s.ink.collapse ? 0 : Lu.F(b.s.ink.cellGap), room = cw - gap * (n + 1); long a = 0, c = 0; foreach (int v in min) a += v; foreach (int v in max) c += v; var w = new int[n]; int left = room; for (int i = 0; i < n; i++) { w[i] = i == n - 1 ? left : c <= room ? (c > 0 ? (int)(room * (long)max[i] / c) : room / n) : a >= room || c == a ? min[i] : (int)(min[i] + (max[i] - min[i]) * (long)(room - a) / (c - a)); left -= w[i]; }
            int x0 = b.bl + b.pl, y = b.bt + b.pt + gap; Box group = null; int gy = 0; foreach (var g in b.kids) { g.host = b; Edges(g, cw); g.x = x0; g.y = y; g.w = g.exR = cw; g.h = g.exB = 0; g.kaw = cw; g.dirty = false; }
            for (int k = 0; k < rows.Count; k++)
            {
                var r = rows[k]; if (r.up != group) { group = r.up; gy = y; group.y = gy; group.h = 0; group.x = x0; group.w = cw; } r.host = group; Edges(r, cw); int top = 0, bot = 0; if (b.s.ink.collapse) { top = Math.Max(r.s.BT, k > 0 ? rows[k - 1].s.BB : 0); bot = k + 1 < rows.Count ? Math.Max(r.s.BB, rows[k + 1].s.BT) : r.s.BB; r.bt = r.bb = r.bl = r.br = 0; } int x = gap, h = 0, up = 0, down = 0; if (r.s.height.k == K.Px) h = Lu.F(r.s.height.px);
                for (int i = 0; i < r.kids.Count; i++) { var q = r.kids[i]; q.host = r; q.extraT = top / 2; q.extraB = bot / 2; if (q.h != q.auto) q.dirty = true; /* it was stretched to the row the last time */ Lay(q, w[i], -1, w[i], -1, 0); q.x = x; q.y = 0; x += w[i] + gap; int t = q.h; if (q.s.vAlign == 0) { int bl = q.first == Box.None ? q.h : q.first; up = Math.Max(up, bl); down = Math.Max(down, q.h - bl); } h = Math.Max(h, t); } h = Math.Max(h, up + down);
                for (int i = 0; i < r.kids.Count; i++) { var q = r.kids[i]; int d = q.s.vAlign == 1 ? (h - q.h) / 2 : q.s.vAlign == 3 ? h - q.h : q.s.vAlign == 0 ? up - (q.first == Box.None ? q.h : q.first) : 0; q.h = h; if (d > 0) Shift(q, d); } r.x = 0; r.y = y - gy; r.w = cw; r.h = h; r.kaw = cw; r.dirty = false; r.first = up; if (b.first == Box.None && up > 0) b.first = y + up; y += h + gap; r.exR = r.w; r.exB = r.h; group.h = y - gap - gy; group.exR = group.w; group.exB = group.h;
            }
            Give(rows); return y - b.bt - b.pt;
        }
    }
}
