using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.5: Liste aller Zuege in der Studio-Leiste – Klick zeigt den Zug im Pult, das Auge blendet ihn aus und ein,
    /// Ziehen verschiebt ihn (Kanaele unter Kanaelen, Ausgaenge unter Ausgaengen), Mausrad blaettert.
    /// </summary>
    internal sealed partial class StudioSide500
    {
        /// <summary>Gezogener Zug, neben welchem er landet, dahinter (true) oder davor.</summary>
        public event Action<string, string, bool> ListMoved;

        private RectangleF _listRect;
        private float _listScroll, _listMax;
        private readonly List<KeyValuePair<RectangleF, Item>> _listRows = new List<KeyValuePair<RectangleF, Item>>();
        private Item _dragItem;
        private Point _dragFrom;
        private bool _listDrag;
        private Item _dropTarget;
        private bool _dropAfter;
        private float _dropY = -1f;

        private float RowH => (float)Math.Round(Theme.F(19) * Big);
        private float HeadH => Theme.F(15);

        private void ListBox(Graphics g, RectangleF r, Item it)
        {
            _listRect = r;
            _listRows.Clear();
            var entries = it.Entries ?? new List<Item>();
            ListFrame(g, r);
            float pad = Theme.F(3), total = pad * 2;
            foreach (var e in entries) total += e.Kind == 2 ? HeadH : RowH;
            _listMax = Math.Max(0f, total - r.Height);
            _listScroll = Math.Max(0f, Math.Min(_listMax, _listScroll));
            float sbw = _listMax > 0 ? Theme.F(5) : 0f;
            var clip = RectangleF.Inflate(r, -1, -1);
            var st = g.Save();
            g.SetClip(clip, CombineMode.Intersect);
            float y = r.Y + pad - _listScroll;
            bool first = true;
            Color txt = DesignColors ? (Theme.IsLight ? Color.FromArgb(0xe8, 0xeb, 0xef) : Theme.Text) : Color.FromArgb(0xe6, 0xec, 0xf5);
            Color faint = DesignColors ? (Theme.IsLight ? Color.FromArgb(0x8b, 0x94, 0xa0) : Theme.TextFaint) : Color.FromArgb(0x5e, 0x6b, 0x80);
            Color head = DesignColors && Theme.IsLight ? Color.FromArgb(0xa6, 0xac, 0xb4) : Lbl;   // 5.14: Liste ist auch am hellen Pult dunkel
            foreach (var e in entries)
            {
                float h = e.Kind == 2 ? HeadH : RowH;
                var rr = new RectangleF(r.X + Theme.F(2), y, r.Width - Theme.F(4) - sbw, h);
                y += h;
                if (rr.Bottom < r.Y || rr.Y > r.Bottom) continue;
                if (e.Kind == 2)
                {
                    // 5.6: Abschnitt auf- und zuklappen (▾ offen, ▸ zu)
                    bool fh = e.Id != null && _hover == e.Id;
                    if (e.Id != null)
                    {
                        Fold(g, new RectangleF(rr.X + Theme.F(2), rr.Y, Theme.F(8), rr.Height), e.On, fh ? txt : head);
                        var hr = RectangleF.Intersect(new RectangleF(rr.X, rr.Y, rr.Width - (first ? Theme.F(20) : 0f), rr.Height), clip);
                        if (hr.Height > 2) _hits.Add(new KeyValuePair<RectangleF, string>(hr, e.Id));
                    }
                    Theme.DrawSpaced(g, e.Text ?? "", Theme.UiSemi(6.5f), fh ? txt : head, rr.X + Theme.F(e.Id != null ? 12 : 3), rr.Y + Theme.F(3), Theme.F(1.1f));
                    first = false;
                    continue;
                }
                first = false;
                bool hov = !_listDrag && (_hover == "li:" + e.Id || _hover == "lh:" + e.Id);
                bool dragged = _listDrag && _dragItem == e;
                if (hov || dragged)
                    using (var b = Theme.Solid580(Theme.Alpha(DesignColors ? Theme.Accent : Theme.DigitalCyan, dragged ? 70 : 38))) Theme.FillRound(g, b, rr, Theme.F(3));
                var bar = new RectangleF(rr.X + Theme.F(3), rr.Y + Theme.F(4), Theme.F(3), rr.Height - Theme.F(8));
                using (var b = Theme.Solid580(e.Off ? Theme.Alpha(e.Color, 90) : e.Color)) g.FillRectangle(b, bar);
                var eye = new RectangleF(rr.Right - Theme.F(17), rr.Y, Theme.F(16), rr.Height);
                bool eyeHov = _hover == "lh:" + e.Id;
                if (e.Grp != "fix") Eye(g, eye, !e.Off, eyeHov ? txt : Theme.Alpha(txt, e.Off ? 120 : 150));
                // 5.6: Stift zum Bearbeiten (mit der Maus auf der Zeile)
                var pen = new RectangleF(eye.X - Theme.F(15), rr.Y, Theme.F(14), rr.Height);
                bool rowHov = _hover == "li:" + e.Id || eyeHov || _hover == "le:" + e.Id;
                if (rowHov && !_listDrag) Pencil(g, pen, _hover == "le:" + e.Id ? txt : Theme.Alpha(txt, 140));
                float tx = bar.Right + Theme.F(4);
                if (e.Sym > 0)
                {
                    float isz = Math.Min(Theme.F(11) * Big, rr.Height - Theme.F(6));
                    Theme.DrawSymbol(g, new RectangleF(tx, rr.Y + (rr.Height - isz) / 2f, isz, isz), e.Sym, e.Off ? faint : Theme.Alpha(txt, 210));
                    tx += isz + Theme.F(4);
                }
                var tr = new RectangleF(tx, rr.Y, (rowHov ? pen.X : eye.X) - tx - Theme.F(1), rr.Height);
                using (var b = Theme.Solid580(e.Off ? faint : txt))
                using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    Theme.Str(g, e.Text ?? "", Theme.Ui(8f * Big, e.On ? FontStyle.Bold : FontStyle.Regular), b, tr, sf);
                var vis = RectangleF.Intersect(rr, clip);
                if (vis.Height > 2)
                {
                    if (e.Grp != "fix") { var ev = RectangleF.Intersect(eye, clip); if (ev.Height > 2) _hits.Add(new KeyValuePair<RectangleF, string>(ev, "lh:" + e.Id)); }
                    var pv = RectangleF.Intersect(pen, clip);
                    if (pv.Height > 2) _hits.Add(new KeyValuePair<RectangleF, string>(pv, "le:" + e.Id));
                    _hits.Add(new KeyValuePair<RectangleF, string>(vis, "li:" + e.Id));
                }
                _listRows.Add(new KeyValuePair<RectangleF, Item>(rr, e));
            }
            // Einfuegelinie beim Ziehen
            if (_listDrag && _dropY >= 0)
                using (var p = Theme.Pen580(DesignColors ? Theme.Accent : Theme.DigitalOrange, Math.Max(2f, Theme.F(2))))
                    g.DrawLine(p, r.X + Theme.F(4), _dropY, r.Right - Theme.F(4) - sbw, _dropY);
            g.Restore(st);
            // 5.6: Liste im grossen Fenster oeffnen (oben rechts)
            var wb = new RectangleF(r.Right - Theme.F(20) - sbw, r.Y + Theme.F(2), Theme.F(17), Theme.F(14));
            bool wh = _hover == "listwin";
            if (wh) using (var hb = Theme.Solid580(Theme.Alpha(txt, 40))) Theme.FillRound(g, hb, wb, Theme.F(3));
            Expand(g, wb, wh ? txt : Lbl);
            _hits.Insert(0, new KeyValuePair<RectangleF, string>(wb, "listwin"));
            if (_listMax > 0)
            {
                // Rollbalken
                float th = Math.Max(Theme.F(18), r.Height * r.Height / (r.Height + _listMax));
                float ty = r.Y + Theme.F(2) + (r.Height - Theme.F(4) - th) * (_listScroll / _listMax);
                using (var b = Theme.Solid580(Theme.Alpha(txt, 70))) Theme.FillRound(g, b, new RectangleF(r.Right - Theme.F(5), ty, Theme.F(3), th), Theme.F(1.5f));
            }
        }

        /// <summary>Kasten der Liste (ohne Zeilen).</summary>
        private void ListFrame(Graphics g, RectangleF r)
        {
            _listRect = r;
            using (var b = Theme.Solid580(DesignColors ? Theme.LcdBg : Color.FromArgb(0x0b, 0x12, 0x22))) Theme.FillRound(g, b, r, Theme.F(5));
            Theme.StrokeRound(g, DesignColors ? Theme.DispEdge : Color.FromArgb(0x16, 0x20, 0x33), 1f, r, Theme.F(5));
        }

        /// <summary>5.6: Dreieck ▾ (offen) bzw. ▸ (zugeklappt).</summary>
        private static void Fold(Graphics g, RectangleF r, bool closed, Color c)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.F(3.2f);
            var pts = closed ? new[] { new PointF(cx - s * 0.6f, cy - s), new PointF(cx + s * 0.8f, cy), new PointF(cx - s * 0.6f, cy + s) }
                             : new[] { new PointF(cx - s, cy - s * 0.6f), new PointF(cx + s, cy - s * 0.6f), new PointF(cx, cy + s * 0.8f) };
            using (var b = Theme.Solid580(c)) g.FillPolygon(b, pts);
            g.SmoothingMode = sm;
        }

        /// <summary>5.6: Stift (Zug bearbeiten).</summary>
        private static void Pencil(Graphics g, RectangleF r, Color c)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.F(4.5f);
            using (var p = new Pen(c, Math.Max(1.2f, Theme.F(2f))) { StartCap = LineCap.Round })
                g.DrawLine(p, cx + s, cy - s, cx - s * 0.55f, cy + s * 0.55f);
            using (var b = Theme.Solid580(c))
                g.FillPolygon(b, new[] { new PointF(cx - s * 0.7f, cy + s * 0.25f), new PointF(cx - s * 0.25f, cy + s * 0.7f), new PointF(cx - s * 1.05f, cy + s * 1.05f) });
            g.SmoothingMode = sm;
        }

        /// <summary>5.6: zwei Pfeile nach aussen (im grossen Fenster oeffnen).</summary>
        private static void Expand(Graphics g, RectangleF r, Color c)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.F(4.5f);
            using (var p = new Pen(c, Math.Max(1f, Theme.F(1.3f))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLine(p, cx - s, cy + s, cx + s, cy - s);
                g.DrawLines(p, new[] { new PointF(cx + s * 0.1f, cy - s), new PointF(cx + s, cy - s), new PointF(cx + s, cy - s * 0.1f) });
                g.DrawLines(p, new[] { new PointF(cx - s * 0.1f, cy + s), new PointF(cx - s, cy + s), new PointF(cx - s, cy + s * 0.1f) });
            }
            g.SmoothingMode = sm;
        }

        /// <summary>Auge: offen = im Pult zu sehen, durchgestrichen = ausgeblendet.</summary>
        private static void Eye(Graphics g, RectangleF r, bool open, Color c)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, w = Theme.F(11), h = Theme.F(6.5f);
            using (var p = Theme.Pen580(c, Math.Max(1f, Theme.F(1.2f))))
            using (var path = new GraphicsPath())
            {
                path.AddBezier(cx - w / 2, cy, cx - w / 4, cy - h * 0.75f, cx + w / 4, cy - h * 0.75f, cx + w / 2, cy);
                path.AddBezier(cx + w / 2, cy, cx + w / 4, cy + h * 0.75f, cx - w / 4, cy + h * 0.75f, cx - w / 2, cy);
                g.DrawPath(p, path);
                if (open) using (var b = Theme.Solid580(c)) g.FillEllipse(b, cx - Theme.F(1.9f), cy - Theme.F(1.9f), Theme.F(3.8f), Theme.F(3.8f));
                else g.DrawLine(p, cx - w / 2 + Theme.F(1), cy + h / 2 + Theme.F(0.5f), cx + w / 2 - Theme.F(1), cy - h / 2 - Theme.F(0.5f));
            }
            g.SmoothingMode = sm;
        }

        private Item ListEntry(string id)
        {
            if (id == null || id.Length < 4) return null;
            string key = id.Substring(3);
            foreach (var kv in _listRows) if (kv.Value.Id == key) return kv.Value;
            return null;
        }

        private void ListDragStart550(MouseEventArgs e)
        {
            _listDrag = false;
            _dragItem = null;
            if (e.Button != MouseButtons.Left || _down == null || !_down.StartsWith("li:")) return;
            var it = ListEntry(_down);
            if (it == null || it.Grp == null || it.Grp == "fix") return;
            _dragItem = it;
            _dragFrom = e.Location;
        }

        private bool ListDragMove550(MouseEventArgs e)
        {
            if (_dragItem == null || (e.Button & MouseButtons.Left) == 0) return false;
            if (!_listDrag)
            {
                if (Math.Abs(e.Y - _dragFrom.Y) < Theme.Px(5)) return false;
                _listDrag = true;
                Capture = true;
                Cursor = Cursors.SizeNS;
                _tip.SetToolTip(this, "");
                _tipFor = null;
            }
            // am Rand weiterblaettern
            if (e.Y < _listRect.Y + Theme.F(10)) _listScroll = Math.Max(0f, _listScroll - Theme.F(6));
            else if (e.Y > _listRect.Bottom - Theme.F(10)) _listScroll = Math.Min(_listMax, _listScroll + Theme.F(6));
            // Ziel: erster Zug derselben Art, dessen Mitte unter der Maus liegt – sonst hinter den letzten
            _dropTarget = null; _dropY = -1f;
            KeyValuePair<RectangleF, Item>? last = null;
            foreach (var kv in _listRows)
            {
                if (kv.Value.Grp != _dragItem.Grp) continue;
                if (e.Y < kv.Key.Y + kv.Key.Height / 2f) { _dropTarget = kv.Value; _dropAfter = false; _dropY = kv.Key.Y; break; }
                last = kv;
            }
            if (_dropTarget == null && last != null) { _dropTarget = last.Value.Value; _dropAfter = true; _dropY = last.Value.Key.Bottom; }
            if (_dropTarget == _dragItem) _dropY = -1f;   // bleibt, wo er ist
            InvalidateList580();   // 5.8: nur die Liste
            return true;
        }

        private bool ListDragEnd550(MouseEventArgs e)
        {
            var it = _dragItem;
            bool was = _listDrag;
            _dragItem = null;
            _listDrag = false;
            if (!was) return false;
            Capture = false;
            Cursor = Cursors.Default;
            var t = _dropTarget;
            _dropTarget = null;
            _dropY = -1f;
            if (e.Button == MouseButtons.Left && it != null && t != null && t != it) ListMoved?.Invoke(it.Id, t.Id, _dropAfter);
            return true;
        }

        /// <summary>5.6: Doppelklick auf einen Zug = bearbeiten.</summary>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            string h = HitAt(e.Location);
            if (e.Button == MouseButtons.Left && h != null && h.StartsWith("li:")) Clicked?.Invoke("le:" + h.Substring(3), false);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_listMax <= 0 || !_listRect.Contains(e.Location)) return;
            _listScroll = Math.Max(0f, Math.Min(_listMax, _listScroll - e.Delta / 120f * RowH * 2f));
            InvalidateList580();   // 5.8: nur die Liste
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_listDrag && !Capture) { _listDrag = false; _dragItem = null; _dropTarget = null; _dropY = -1f; Cursor = Cursors.Default; InvalidateList580(); }
        }

        /// <summary>Fuer Tests und die Vorschau: so weit blaettern (Pixel).</summary>
        internal float ListScroll { get => _listScroll; set { _listScroll = Math.Max(0f, value); InvalidateList580(); } }
        internal RectangleF ListRect => _listRect;
    }
}
