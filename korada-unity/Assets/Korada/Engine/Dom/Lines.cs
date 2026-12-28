// Text in lines: letters, inline boxes and whatever stands between the words.
using System;
using System.Collections.Generic;
using System.Text;

namespace Korada.Dom
{
    /// <summary>One piece of a line's content in document order. k: 0 text, 1 start of an inline box, 2 its end, 3 a box, 4 line end, 5 an absolute box that only leaves its place.</summary>
    internal struct It { public byte k; public Box b; public int a, e; public Run r; public FontInst f; public bool nw; }
    /// <summary>What came to stand in a line. k: 0 text, 1 piece of an inline box, 3 a box.</summary>
    internal struct Frag { public byte k; public Box b; public int x, y, w, h, a, e, it; public bool start, end; }
    internal struct Row { public int y, h, up, w, f0, f1; }
    internal sealed class Lines { public string t; public It[] it; public bool[] cut; public Frag[] f = new Frag[8]; public int fn, rn; public Row[] row = new Row[2]; public object drawn; }

    internal sealed partial class Flow
    {
        readonly StringBuilder sb = new StringBuilder(); readonly List<It> its = new List<It>();

        /// <summary>Between two characters: may the line end here? The rules are the ones Chromium shows for these letters and signs.</summary>
        static bool Break(char p2, char a, char b)
        {
            if (b <= ' ') return false; if (a <= ' ' || a == '\ufffc' || b == '\ufffc') return true; if (b == '\u00a0') return a == '-' || a == '–' || a == '…'; if (b == '—') return "([{“‘'\"$</\u00a0".IndexOf(a) < 0; if (char.IsLetterOrDigit(a)) return false;
            switch (a)
            {
                case '-': if (b >= '0' && b <= '9') return char.IsLetterOrDigit(p2); return "!),./:;?]}“”’‘…–".IndexOf(b) < 0; case '–': case '—': case '…': return "!\"'),-./:;?]|}“”’‘–…".IndexOf(b) < 0; case '?': return "!\"'),./:;?]}“”’‘–…".IndexOf(b) < 0; case '/': return b > 127 && "“”’‘–…".IndexOf(b) < 0;
                case '!': case '|': case '}': return "(<[{".IndexOf(b) >= 0 || (b > 127 && "“”’‘–…".IndexOf(b) < 0); case '"': case '#': case '&': case '*': case '=': case '>': case '~': return "(<[{".IndexOf(b) >= 0; case '%': case ')': case '+': case ',': case '.': case ':': case ';': case '\\': case ']': return "(<[{°".IndexOf(b) >= 0; case '°': return "$%(+[\\{°".IndexOf(b) >= 0;
            }
            return false;
        }

        void Gather(Box b)
        {
            var ink = b.s.ink; bool nw = ink.white == 1 || ink.white == 2; foreach (var q in b.kids)
            {
                if (q.k == BK.Text)
                {
                    q.s = b.s; q.dirty = false; string s = q.el.text; int a = sb.Length; if (ink.white == 2 || ink.white == 3) { for (int i = 0; i < s.Length; i++) { if (s[i] == '\n') { if (sb.Length > a) its.Add(new It { b = q, a = a, e = sb.Length, nw = nw }); its.Add(new It { k = 4, b = q, a = sb.Length, e = sb.Length + 1 }); sb.Append('\n'); a = sb.Length; } else sb.Append(s[i] == '\t' ? ' ' : s[i]); } }
                    else for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == '\n' && ink.white == 4) { while (sb.Length > a && sb[sb.Length - 1] == ' ') sb.Length--; if (sb.Length > a) its.Add(new It { b = q, a = a, e = sb.Length, nw = nw }); its.Add(new It { k = 4, b = q, a = sb.Length, e = sb.Length + 1 }); sb.Append('\n'); a = sb.Length; continue; } if (c == ' ' || c == '\n' || c == '\t' || c == '\r' || c == '\f') { if (sb.Length == 0 || sb[sb.Length - 1] == ' ' || sb[sb.Length - 1] == '\n') continue; c = ' '; } sb.Append(c); }
                    if (sb.Length > a) its.Add(new It { b = q, a = a, e = sb.Length, nw = nw });
                }
                else if (q.k == BK.Inline) { Collect(q); q.dirty = false; its.Add(new It { k = 1, b = q, a = sb.Length, e = sb.Length }); Gather(q); its.Add(new It { k = 2, b = q, a = sb.Length, e = sb.Length }); }
                else if (q.k == BK.Break) { q.dirty = false; its.Add(new It { k = 4, b = q, a = sb.Length, e = sb.Length + 1 }); sb.Append('\n'); }
                else if (q.oof) its.Add(new It { k = 5, b = q, a = sb.Length, e = sb.Length }); else { its.Add(new It { k = 3, b = q, a = sb.Length, e = sb.Length + 1, nw = nw }); sb.Append('\ufffc'); }
            }
        }
        Lines Build(Box b)
        {
            sb.Clear(); its.Clear(); Gather(b); var l = new Lines { t = sb.ToString(), it = its.ToArray() }; string t = l.t; int n = t.Length; var cut = l.cut = new bool[n + 1]; bool was = false; for (int i = 0; i < l.it.Length; i++)
            {
                ref var q = ref l.it[i]; if (q.k == 0) { var k = q.b.s.ink; q.f = k.Font(doc.fonts); q.r = q.f.Piece(t.Substring(q.a, q.e - q.a), k.spacing); } if (q.e == q.a) continue; if (q.a > 0) { char p = t[q.a - 1]; cut[q.a] = p == '\n' || !was && (!q.nw || p <= ' ') && Break(q.a > 1 ? t[q.a - 2] : ' ', p, t[q.a]); } if (!q.nw) for (int c = q.a + 1; c < q.e; c++) cut[c] = Break(c > 1 ? t[c - 2] : ' ', t[c - 1], t[c]); was = q.nw;
            }
            cut[n] = true; return l;
        }
        static int Ceil(float px) => (int)Math.Ceiling(px * 64f);
        static int Wide(in It q, int a, int e) => e <= a ? 0 : Ceil(q.r.x[e - q.a] - q.r.x[a - q.a]);

        /// <summary>Height above and below the base line that a box asks for: its letters and half of the line space on either side.</summary>
        void Strut(Ink k, out int up, out int down) { var f = k.Font(doc.fonts); int lh = k.LineHeight(doc.fonts), a = f.ascent * 64, d = f.descent * 64, lead = lh - a - d, t = (lead / 2) >> 6 << 6; if (lead < 0) t = (int)Math.Floor(lead / 128.0) * 64; up = a + t; down = d + lead - t; }

        readonly List<int> open = new List<int>(); readonly List<int> piece = new List<int>();
        static ref Frag More(Lines l) { if (l.fn == l.f.Length) Array.Resize(ref l.f, l.fn * 2); l.f[l.fn] = default; return ref l.f[l.fn++]; }

        int LayLines(Box b, int cw, int ch)
        {
            var l = b.lines ??= Build(b); var it = l.it; int n = it.Length, total = l.t.Length; l.fn = l.rn = 0; l.drawn = null; for (int j = 0; j < n; j++) { var q = it[j].b; if (it[j].k == 3) { Edges(q, cw); q.host = b; Lay(q, cw, ch, -1, -1, Shrink); } else if (it[j].k == 1) { Edges(q, cw); q.host = b; } }
            var ink = b.s.ink; Strut(ink, out int ru, out int rd); int y0 = b.bt + b.pt, x0 = b.bl + b.pl, y = y0, i = 0, c = 0; open.Clear(); int limit = cw; int[] ends = null; if (ink.wrap >= 2 && ink.white != 1) { if (ink.wrap == 3) ends = Pretty(l, cw); else limit = Even(l, cw); }
            while (i < n)
            {
                int end = ends != null ? ends[l.rn] : Fill(l, i, c, limit), trim = end; bool last = end >= total; while (trim > c && l.t[trim - 1] == ' ') trim--; if (trim > c && l.t[trim - 1] == '\n') { trim--; while (trim > c && l.t[trim - 1] == ' ') trim--; }
                int x = 0, up = ru, down = rd, f0 = l.fn, pos = c; bool some = false; piece.Clear(); foreach (int o in open) { ref var g = ref More(l); g.k = 1; g.b = it[o].b; g.it = o; g.x = 0; piece.Add(l.fn - 1); Strut(it[o].b.s.ink, out int u, out int d); if (u > up) up = u; if (d > down) down = d; }
                for (; i < n; i++)
                {
                    ref var t = ref it[i]; if (t.k != 2 && pos >= end && !last) break; if (t.k == 0)
                    {
                        int a = Math.Max(t.a, c), e = Math.Min(t.e, trim); if (e > a) { int w = Wide(t, a, e); ref var g = ref More(l); g.b = t.b; g.it = i; g.a = a; g.e = e; g.x = x; g.w = w; x += w; some = true; } pos = Math.Min(t.e, end); if (t.e > end) { c = end; break; }
                    }
                    else if (t.k == 1) { var q = t.b; x += q.ml; ref var g = ref More(l); g.k = 1; g.b = q; g.it = i; g.x = x; g.start = true; x += q.bl + q.pl; some |= q.bl + q.pl + q.br + q.pr + q.ml + q.mr != 0; open.Add(i); piece.Add(l.fn - 1); Strut(q.s.ink, out int u, out int d); if (u > up) up = u; if (d > down) down = d; }
                    else if (t.k == 2) { var q = t.b; x += q.pr + q.br; int p = piece.Count - 1; ref var g = ref l.f[piece[p]]; g.w = x - g.x; g.end = true; x += q.mr; piece.RemoveAt(p); open.RemoveAt(open.Count - 1); }
                    else if (t.k == 3) { var q = t.b; x += q.ml; ref var g = ref More(l); g.k = 3; g.b = q; g.it = i; g.x = x; g.w = q.w; g.h = q.h; x += q.w + q.mr; some = true; pos = t.e; int bl = Base(q), u = bl + q.mt, d = q.h - bl + q.mb; if (u > up) up = u; if (d > down) down = d; }
                    else if (t.k == 4) { pos = t.e; some = true; if (pos >= end) { i++; break; } }
                    else { t.b.stX = x0 + x; t.b.stY = y; t.b.stA = t.b.stB = 0; }
                }
                c = Math.Max(c, Math.Min(pos, end)); foreach (int p in piece) { ref var g = ref l.f[p]; g.w = x - g.x; }
                if (!some) { if (last && i >= n) { l.fn = f0; break; } } int free = cw - x, off = free <= 0 ? 0 : ink.align == Al.Center ? free / 2 : ink.align == Al.End || ink.align == Al.Right ? free : 0, bas = y + up; if (l.rn == l.row.Length) Array.Resize(ref l.row, l.rn * 2); l.row[l.rn++] = new Row { y = y, h = up + down, up = up, w = x, f0 = f0, f1 = l.fn };
                for (int j = f0; j < l.fn; j++) { ref var g = ref l.f[j]; g.x += x0 + off; if (g.k == 0) { var f = it[g.it].f; g.y = bas - f.ascent * 64; g.h = (f.ascent + f.descent) * 64; } else if (g.k == 1) { var q = g.b; var f = q.s.ink.Font(doc.fonts); g.y = bas - f.ascent * 64 - q.pt - q.bt; g.h = (f.ascent + f.descent) * 64 + q.pt + q.pb + q.bt + q.bb; } else { g.y = bas - Base(g.b); Put(g.b, g.x, g.y); } }
                if (b.first == Box.None) b.first = bas; b.last = bas; y += up + down;
            }
            return y - y0;
        }
        /// <summary>Base line of a box that stands in a line, from its upper edge.</summary>
        static int Base(Box q) { int v = q.k == BK.Block || q.k == BK.Cell ? (q.s.Clips ? Box.None : q.last) : q.first; return v == Box.None ? q.h + q.mb : v; }

        /// <summary>How many characters go into the line that starts at item i, character c. Gives the position after the last one.</summary>
        int Fill(Lines l, int i, int c, int room)
        {
            var it = l.it; int n = it.Length, x = 0, best = -1; for (; i < n; i++)
            {
                ref var t = ref it[i]; switch (t.k)
                {
                    case 0:
                        {
                            int s = Math.Max(t.a, c), g = s; while (g < t.e) { int e = g + 1; while (e < t.e && !l.cut[e]) e++; int e2 = e; while (e2 > g && l.t[e2 - 1] == ' ') e2--; int wx = x + Wide(t, s, e2); if (wx > room && best >= 0 && e2 > g) return best; if (l.cut[e]) { if (wx > room) return e; best = e; } g = e; }
                            x += Wide(t, s, t.e);
                        }
                        break;
                    case 1: x += t.b.ml + t.b.bl + t.b.pl; break;
                    case 2: { int d = t.b.pr + t.b.br + t.b.mr; x += d; if (d > 0 && x > room && best >= 0 && best < t.a) return best; } break;
                    case 3: { if (t.a > c && l.cut[t.a]) best = t.a; int d = t.b.ml + t.b.w + t.b.mr; if (x + d > room && best >= 0) return best; x += d; if (l.cut[t.e]) { if (x > room) return t.e; best = t.e; } } break;
                    case 4: return t.e;
                }
            }
            return l.t.Length;
        }

        /// <summary>text-wrap: balance: the smallest width that needs no further line.</summary>
        int Even(Lines l, int cw)
        {
            int Count(int w) { int i = 0, c = 0, k = 0; while (i < l.it.Length && c < l.t.Length) { c = Fill(l, i, c, w); k++; while (i < l.it.Length && (l.it[i].e < c || (l.it[i].e == c && l.it[i].e > l.it[i].a) || (l.it[i].k == 2 && l.it[i].e <= c))) i++; if (k > 12) break; } return k; }
            int rows = Count(cw); if (rows < 2 || rows > 10) return cw; int lo = cw / 2, hi = cw; while (hi - lo > 64) { int m = (lo + hi) / 2; if (Count(m) <= rows) hi = m; else lo = m; } return hi;
        }
        /// <summary>text-wrap: pretty: no single short word in the last line. Gives the ends of the lines, or null when the usual ones will do.</summary>
        static int[] Pretty(Lines l, int cw)
        {
            int total = l.t.Length; var at = new List<int> { 0 }; var from = new List<int> { 0 }; var to = new List<int> { 0 }; int x = 0; foreach (var t in l.it) // from: where a line would begin, to: where one would end, without the blanks
                switch (t.k)
                {
                    case 0: for (int c = t.a + 1; c <= t.e; c++) if (l.cut[c]) { int e = c; while (e > t.a && l.t[e - 1] == ' ') e--; at.Add(c); from.Add(x + Wide(t, t.a, c)); to.Add(x + Wide(t, t.a, e)); } x += Wide(t, t.a, t.e); break;
                    case 1: x += t.b.ml + t.b.bl + t.b.pl; break; case 2: x += t.b.pr + t.b.br + t.b.mr; break; case 3: x += t.b.ml + t.b.w + t.b.mr; if (l.cut[t.e]) { at.Add(t.e); from.Add(x); to.Add(x); } break; case 4: return null;
                }
            int n = at.Count - 1; if (n < 3 || n > 400 || at[n] != total) return null; int s = 0, rows = 1; for (int k = 1; k <= n; k++) if (to[k] - from[s] > cw && k - 1 > s) { s = k - 1; rows++; } if (rows < 2 || s != n - 1 || (to[n] - from[s]) * 3 >= cw) return null;
            var best = new double[n + 1]; var prev = new int[n + 1]; for (int k = 1; k <= n; k++) { best[k] = double.MaxValue; for (int j = k - 1; j >= 0; j--) { double w = to[k] - from[j], d = cw - w; if (d < 0 && j < k - 1) break; if (best[j] == double.MaxValue || (k == n && j == n - 1 && n > 1)) continue; double c = best[j] + (k == n ? 0 : d * d); if (c < best[k]) { best[k] = c; prev[k] = j; } } } if (best[n] == double.MaxValue) return null;
            var r = new List<int>(); for (int k = n; k > 0; k = prev[k]) r.Add(at[k]); r.Reverse(); return r.ToArray();
        }

        /// <summary>Smallest and largest useful width of the lines.</summary>
        void LineSizes(Box b, out int min, out int max)
        {
            var l = b.lines ??= Build(b); int x = 0, seg = 0, spc = 0; bool pend = false; min = max = 0; for (int i = 0; i < l.it.Length; i++)
            {
                ref var t = ref l.it[i]; if (pend && t.k != 2 && t.k != 5) { pend = false; if (seg > min) min = seg; seg = 0; } switch (t.k)
                {
                    case 0:
                        {
                            int g = t.a; while (g < t.e) { int e = g + 1; while (e < t.e && !l.cut[e]) e++; int e2 = e; while (e2 > g && l.t[e2 - 1] == ' ') e2--; seg += Wide(t, g, e2); if (e < t.e) { if (seg > min) min = seg; seg = 0; } else pend = l.cut[e]; g = e; } int z = t.e; while (z > t.a && l.t[z - 1] == ' ') z--; int w = Wide(t, t.a, t.e); x += w; spc = w - Wide(t, t.a, z);
                        }
                        break;
                    case 1: { Edges(t.b, 0); int d = t.b.ml + t.b.bl + t.b.pl; x += d; seg += d; if (d != 0) spc = 0; } break;
                    case 2: { int d = t.b.pr + t.b.br + t.b.mr; x += d; seg += d; if (d != 0) spc = 0; } break;
                    case 3: { Contrib(t.b, out int a, out int m); seg += a; x += m; spc = 0; pend = l.cut[t.e]; } break;
                    case 4: if (x - spc > max) max = x - spc; x = spc = 0; if (seg > min) min = seg; seg = 0; break;
                }
            }
            if (seg > min) min = seg; if (x - spc > max) max = x - spc;
        }
    }
}
