// The boxes of the page and how they come out of the element tree.
using System;
using System.Collections.Generic;
using System.Text;

namespace Korada.Dom
{
    internal enum BK : byte { Block, Flex, Grid, Table, Group, Row, Cell, Svg, Canvas, Input, Inline, Text, Break }

    /// <summary>One box. All measures are in 1/64 pixel; x, y lead from the corner of the host's border box to the corner of this one (scrolling not counted).</summary>
    internal sealed class Box
    {
        public readonly Flow flow; public readonly Element el; public Style s; public Box up, host, cb; public readonly List<Box> kids = new List<Box>(); public List<Box> held; public BK k;
        public bool anon, lvl, oof, fresh = true, dirty = true, noted; // lvl: stands in a line; fresh: the kids must be collected; dirty: sizes unknown
        public int x, y, w, h, bt, br, bb, bl, pt, pr, pb, pl, mt, mr, mb, ml, sbw, sbh, first = None, last = None; public const int None = int.MinValue;
        public int exR, exB, scR, scB; // how far things reach out of the box, and the size of what scrolls in it
        public int stX, stY, stW, stH, extraT, extraB; public byte stA, stB; // where an absolute box would stand without left and top: 0 start, 1 centre, 2 end of the room given
        public Lines lines; public bool own; // lines: only for boxes that hold text; own: vertical middle of buttons
        // ---- kept results
        public int kaw = -2, kah, kfw, kfh, kfl, auto; public bool mm; public int minI, maxI; public readonly int[] ms = new int[24]; public int mn; // ms: sizes for other rooms
        public int[] edgeTop, edgeEnd; // margins that reach through the box: positive and negative part
        public bool through; // through: nothing keeps its margins apart
        // ---- painting (see Paint.cs)
        public Drawn drawn; public Look view;

        public Box(Flow f, Element e, Style st) { flow = f; el = e; s = st; }
        public bool inline => k == BK.Inline; public bool Textual => k >= BK.Inline; public bool Replaced => k >= BK.Svg && k <= BK.Input;
        static int Px(int a, int w) => Lu.Round(a + w) - Lu.Round(a);
        public int PadW => w - bl - br - sbw; public int PadH => h - bt - bb - sbh;
        public double ClientW => Lu.Round(PadW); public double ClientH => Lu.Round(PadH);
        public double ScrollW => Math.Max(ClientW, Px(bl, scR)); public double ScrollH => Math.Max(ClientH, Px(bt, scB));

        /// <summary>Sizes are out of date here and in everything around it.</summary>
        public void Dirty() { var b = this; while (b.Textual && b.up != null) b = b.up; if (Textual) b.lines = null; var f = b; for (; b != null; b = b.up) { if (b.dirty && !b.mm && b.mn == 0 && b != f) break; b.Spoil(); } flow.dirty = true; }
        /// <summary>Forgets the sizes that were worked out.</summary>
        public void Spoil() { dirty = true; mm = false; mn = 0; }
        /// <summary>The kids have to be collected again.</summary>
        public void Again() { var b = this; while (b.anon && b.up != null) b = b.up; b.fresh = true; b.Dirty(); }
        public override string ToString() => k + (anon ? "(anon)" : "") + " " + el;
    }

    /// <summary>Turns elements into boxes and gives them their places.</summary>
    internal sealed partial class Flow
    {
        public readonly Document doc; public bool dirty = true; readonly List<Box> outs = new List<Box>(); public bool outsStale; public int laid; // laid: counts for the benchmarks
        public Flow(Document d) { doc = d; }

        static BK Kind(Element e, Style s, bool alone, out bool lvl)
        {
            lvl = !alone && !s.Out && (s.display == Dis.Inline || s.display == Dis.InlineBlock || s.display == Dis.InlineFlex || s.display == Dis.InlineGrid); if (e.svg) return BK.Svg; switch (e.tag) { case "canvas": return BK.Canvas; case "input": return BK.Input; case "br": lvl = true; return BK.Break; }
            if (e.tag == "fieldset") return BK.Block; return Kind(s, lvl);
        }
        static BK Kind(Style s, bool lvl)
        {
            switch (s.display) { case Dis.Inline: return lvl ? BK.Inline : BK.Block; case Dis.Flex: case Dis.InlineFlex: return BK.Flex; case Dis.Grid: case Dis.InlineGrid: return BK.Grid; case Dis.Table: return BK.Table; case Dis.Group: return BK.Group; case Dis.Row: return BK.Row; case Dis.Cell: return BK.Cell; default: return BK.Block; }
        }
        /// <summary>The box of an element; the old one when its kind did not change.</summary>
        public Box BoxOf(Element e, bool alone)
        {
            var s = e.look; if (s == null || s.display == Dis.None) { e.box = null; return null; } var k = Kind(e, s, alone, out bool lvl); var b = e.box; if (b == null || b.k != k || b.lvl != lvl || b.oof != s.Out) { b = new Box(this, e, s) { k = k, lvl = lvl, oof = s.Out }; b.own = e.tag == "button" && k == BK.Block; e.box = b; if (b.oof) { outs.Add(b); outsStale = true; } } b.s = s; return b;
        }
        Box Text(Element e, Box up) { var b = e.box; if (b == null || b.k != BK.Text) e.box = b = new Box(this, e, up.s) { k = BK.Text, lvl = true }; b.s = up.s; b.Spoil(); return b; }
        static bool Blank(string s) { foreach (char c in s) if (c != ' ' && c != '\n' && c != '\t' && c != '\r' && c != '\f') return false; return true; }
        static Style Bare(Style s) { var r = new Style { ink = s.ink, display = Dis.Block }; return r; }
        Box Wrap(Box up, BK k) => new Box(this, up.el, Bare(up.s)) { k = k, anon = true, up = up };

        readonly Stack<List<Box>> lists = new Stack<List<Box>>(); List<Box> Take() => lists.Count > 0 ? lists.Pop() : new List<Box>(); void Give(List<Box> l) { l.Clear(); lists.Push(l); }

        /// <summary>Collects the kids of a box from its element.</summary>
        public void Collect(Box b)
        {
            if (!b.fresh) return; b.fresh = false; if (b.anon) return; b.kids.Clear(); b.lines = null; if (b.k >= BK.Svg && b.k <= BK.Input || b.k == BK.Text || b.k == BK.Break) return; var e = b.el; bool alone = b.k == BK.Flex || b.k == BK.Grid; var l = Take();
            if (e.tag == "fieldset" && !b.anon) { Fieldset(b); Give(l); return; }
            void Add(Box q) { if (q != null) l.Add(q); } Add(Ghost(e, e.cssBefore, alone)); for (var c = e.first; c != null; c = c.next) if (c.isText) { if (c.text.Length > 0) l.Add(Text(c, b)); } else Add(BoxOf(c, alone)); Add(Ghost(e, e.cssAfter, alone)); Sort(b, l); Give(l); outsStale = true;
        }
        Box Ghost(Element e, Style s, bool alone)
        {
            if (s == null || s.display == Dis.None || s.content == null) return null; var b = new Box(this, e, s) { k = BK.Block, lvl = !alone && !s.Out && s.display != Dis.Block, oof = s.Out, fresh = false }; if (b.lvl && s.display == Dis.Inline) b.k = BK.Inline; if (s.content.Length > 0) { var t = new Element(e.doc, "#text") { text = s.content }; var q = new Box(this, t, s) { k = BK.Text, lvl = true, up = b }; b.kids.Add(q); } if (b.oof) { outs.Add(b); outsStale = true; b.noted = true; } return b;
        }
        static Style Rest(Style s) { var st = s.Copy(); st.pos = Pos.Static; st.marT = st.marR = st.marB = st.marL = st.padT = st.padR = st.padB = st.padL = Len.Zero; st.borTS = st.borRS = st.borBS = st.borLS = Line.None; st.width = st.height = st.minW = st.minH = Len.Auto; st.maxW = st.maxH = Len.None; st.opacity = 1; st.transform = Style.NoTf; st.filter = Style.NoFil; st.layers = Style.NoLayer; st.bg = 0; st.shadow = Ink.NoShadow; st.overX = st.overY = Ov.Visible; return st; }
        /// <summary>A fieldset holds its legend and a box around the rest, which is what its display speaks of.</summary>
        void Fieldset(Box b)
        {
            var e = b.el; Box leg = null; for (var c = e.first; c != null; c = c.next) if (c.tag == "legend") { leg = BoxOf(c, true); break; } var st = Rest(b.s);
            var q = new Box(this, e, st) { k = Kind(b.s, false), anon = true, up = b, fresh = false }; bool alone = q.k == BK.Flex || q.k == BK.Grid; var l = Take(); for (var c = e.first; c != null; c = c.next) if (c.isText) { if (c.text.Length > 0) l.Add(Text(c, q)); } else if (leg == null || c != leg.el) { var x = BoxOf(c, alone); if (x != null) l.Add(x); } Sort(q, l); Give(l); if (leg != null) { leg.up = b; b.kids.Add(leg); } b.kids.Add(q);
        }
        /// <summary>Puts loose text and mixed kids into boxes without element where the kind of the parent asks for it.</summary>
        void Sort(Box b, List<Box> l)
        {
            switch (b.k)
            {
                case BK.Flex: case BK.Grid: { Box run = null; foreach (var q in l) if (q.k == BK.Text) { if (run == null) { if (Blank(q.el.text)) continue; run = Wrap(b, BK.Block); run.fresh = false; b.kids.Add(run); } q.up = run; run.kids.Add(q); } else { run = null; q.up = b; b.kids.Add(q); } } break;
                case BK.Table: { Box g = null; foreach (var q in l) if (q.k == BK.Group || q.oof) { g = null; q.up = b; b.kids.Add(q); } else if (q.k == BK.Text && Blank(q.el.text)) continue; else { if (g == null) { g = Wrap(b, BK.Group); g.fresh = false; b.kids.Add(g); } q.up = g; g.kids.Add(q); } } break;
                case BK.Group: foreach (var q in l) { if (q.k == BK.Text && Blank(q.el.text)) continue; q.up = b; b.kids.Add(q); } break;
                case BK.Row: { Box c = null; foreach (var q in l) if (q.k == BK.Cell) { c = null; q.up = b; b.kids.Add(q); } else if (q.k == BK.Text && Blank(q.el.text)) continue; else { if (c == null) { c = Wrap(b, BK.Cell); c.fresh = false; b.kids.Add(c); } q.up = c; q.lvl = false; c.kids.Add(q); } } break;
                case BK.Inline: foreach (var q in l) { q.up = b; b.kids.Add(q); } break;
                default:
                    {
                        bool any = false, text = false; foreach (var q in l) if (!q.oof) { if (!q.lvl) any = true; else if (q.k != BK.Text || !Blank(q.el.text)) text = true; } if (!any || !text) { foreach (var q in l) { if (any && q.k == BK.Text) continue; q.up = b; b.kids.Add(q); } break; }
                        Box run = null; for (int i = 0; i < l.Count; i++) { var q = l[i]; if (q.lvl || (q.oof && run != null)) { if (run == null) { if (q.k == BK.Text && Blank(q.el.text)) continue; run = Wrap(b, BK.Block); run.fresh = false; b.kids.Add(run); } q.up = run; run.kids.Add(q); } else { if (!q.oof) run = null; q.up = b; b.kids.Add(q); } }
                    }
                    break;
            }
        }
        /// <summary>Hands a changed style on to the boxes without element.</summary>
        public void Dress(Box b, Style s) { b.s = s; foreach (var q in b.kids) if (q.k == BK.Text) q.s = s; else if (q.anon) { var o = q.s; Dress(q, b.el.tag == "fieldset" ? Rest(s) : o.ink == s.ink ? o : Bare(s)); } }
        /// <summary>True when the kids stand in lines.</summary>
        static bool Lined(Box b) { foreach (var q in b.kids) if (q.lvl) return true; return false; }

        /// <summary>Finds for every absolute and fixed box the box that measures it.</summary>
        void Outs()
        {
            outsStale = false; foreach (var b in outs) if (b.cb != null) { b.cb.held?.Clear(); } int n = 0; for (int i = 0; i < outs.Count; i++)
            {
                var b = outs[i];
                if (!b.el.live || (b.el.box != b && !b.noted) || b.s.display == Dis.None || !Reach(b)) { b.cb = null; continue; } outs[n++] = b; Box c = b.up; bool fix = b.s.pos == Pos.Fixed; while (c != null && (c.anon || c.Textual || !(fix ? c.s.transform.Length > 0 || c.s.filter.Length > 0 : c.s.Holds))) c = c.up; if (c == null) c = root; b.cb = c; b.host = c; (c.held ??= new List<Box>()).Add(b);
            }
            outs.RemoveRange(n, outs.Count - n);
        }
        bool Reach(Box b) { for (; b != null; b = b.up) if (b == root) return true; return false; }
        public Box root;
    }
}
