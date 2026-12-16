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
            using (var b = new SolidBrush(DesignColors ? Theme.LcdBg : Color.FromArgb(0x0b, 0x12, 0x22))) Theme.FillRound(g, b, r, Theme.F(5));
            Theme.StrokeRound(g, DesignColors ? Theme.DispEdge : Color.FromArgb(0x16, 0x20, 0x33), 1f, r, Theme.F(5));
            float pad = Theme.F(3), total = pad * 2;
            foreach (var e in entries) total += e.Kind == 2 ? HeadH : RowH;
            _listMax = Math.Max(0f, total - r.Height);
            _listScroll = Math.Max(0f, Math.Min(_listMax, _listScroll));
            float sbw = _listMax > 0 ? Theme.F(5) : 0f;
            var clip = RectangleF.Inflate(r, -1, -1);
            var st = g.Save();
            g.SetClip(clip, CombineMode.Intersect);
            float y = r.Y + pad - _listScroll;
            Color txt = DesignColors ? Theme.Text : Color.FromArgb(0xe6, 0xec, 0xf5);
            Color faint = DesignColors ? Theme.TextFaint : Color.FromArgb(0x5e, 0x6b, 0x80);
            foreach (var e in entries)
            {
                float h = e.Kind == 2 ? HeadH : RowH;
                var rr = new RectangleF(r.X + Theme.F(2), y, r.Width - Theme.F(4) - sbw, h);
                y += h;
                if (rr.Bottom < r.Y || rr.Y > r.Bottom) continue;
                if (e.Kind == 2)
                {
                    Theme.DrawSpaced(g, e.Text ?? "", Theme.UiSemi(6.5f), Lbl, rr.X + Theme.F(3), rr.Y + Theme.F(3), Theme.F(1.1f));
                    continue;
                }
                bool hov = !_listDrag && (_hover == "li:" + e.Id || _hover == "lh:" + e.Id);
                bool dragged = _listDrag && _dragItem == e;
                if (hov || dragged)
                    using (var b = new SolidBrush(Theme.Alpha(DesignColors ? Theme.Accent : Theme.DigitalCyan, dragged ? 70 : 38))) Theme.FillRound(g, b, rr, Theme.F(3));
                var bar = new RectangleF(rr.X + Theme.F(3), rr.Y + Theme.F(4), Theme.F(3), rr.Height - Theme.F(8));
                using (var b = new SolidBrush(e.Off ? Theme.Alpha(e.Color, 90) : e.Color)) g.FillRectangle(b, bar);
                var eye = new RectangleF(rr.Right - Theme.F(17), rr.Y, Theme.F(16), rr.Height);
                bool eyeHov = _hover == "lh:" + e.Id;
                if (e.Grp != "fix") Eye(g, eye, !e.Off, eyeHov ? txt : Theme.Alpha(txt, e.Off ? 120 : 150));
                var tr = new RectangleF(bar.Right + Theme.F(4), rr.Y, eye.X - bar.Right - Theme.F(5), rr.Height);
                using (var b = new SolidBrush(e.Off ? faint : txt))
                using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    Theme.Str(g, e.Text ?? "", Theme.Ui(8f * Big, e.On ? FontStyle.Bold : FontStyle.Regular), b, tr, sf);
                var vis = RectangleF.Intersect(rr, clip);
                if (vis.Height > 2)
                {
                    if (e.Grp != "fix") { var ev = RectangleF.Intersect(eye, clip); if (ev.Height > 2) _hits.Add(new KeyValuePair<RectangleF, string>(ev, "lh:" + e.Id)); }
                    _hits.Add(new KeyValuePair<RectangleF, string>(vis, "li:" + e.Id));
                }
                _listRows.Add(new KeyValuePair<RectangleF, Item>(rr, e));
            }
            // Einfuegelinie beim Ziehen
            if (_listDrag && _dropY >= 0)
                using (var p = new Pen(DesignColors ? Theme.Accent : Theme.DigitalOrange, Math.Max(2f, Theme.F(2))))
                    g.DrawLine(p, r.X + Theme.F(4), _dropY, r.Right - Theme.F(4) - sbw, _dropY);
            g.Restore(st);
            if (_listMax > 0)
            {
                // Rollbalken
                float th = Math.Max(Theme.F(18), r.Height * r.Height / (r.Height + _listMax));
                float ty = r.Y + Theme.F(2) + (r.Height - Theme.F(4) - th) * (_listScroll / _listMax);
                using (var b = new SolidBrush(Theme.Alpha(txt, 70))) Theme.FillRound(g, b, new RectangleF(r.Right - Theme.F(5), ty, Theme.F(3), th), Theme.F(1.5f));
            }
        }

        /// <summary>Auge: offen = im Pult zu sehen, durchgestrichen = ausgeblendet.</summary>
        private static void Eye(Graphics g, RectangleF r, bool open, Color c)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, w = Theme.F(11), h = Theme.F(6.5f);
            using (var p = new Pen(c, Math.Max(1f, Theme.F(1.2f))))
            using (var path = new GraphicsPath())
            {
                path.AddBezier(cx - w / 2, cy, cx - w / 4, cy - h * 0.75f, cx + w / 4, cy - h * 0.75f, cx + w / 2, cy);
                path.AddBezier(cx + w / 2, cy, cx + w / 4, cy + h * 0.75f, cx - w / 4, cy + h * 0.75f, cx - w / 2, cy);
                g.DrawPath(p, path);
                if (open) using (var b = new SolidBrush(c)) g.FillEllipse(b, cx - Theme.F(1.9f), cy - Theme.F(1.9f), Theme.F(3.8f), Theme.F(3.8f));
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
            Invalidate();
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_listMax <= 0 || !_listRect.Contains(e.Location)) return;
            _listScroll = Math.Max(0f, Math.Min(_listMax, _listScroll - e.Delta / 120f * RowH * 2f));
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_listDrag && !Capture) { _listDrag = false; _dragItem = null; _dropTarget = null; _dropY = -1f; Cursor = Cursors.Default; Invalidate(); }
        }

        /// <summary>Fuer Tests und die Vorschau: so weit blaettern (Pixel).</summary>
        internal float ListScroll { get => _listScroll; set { _listScroll = Math.Max(0f, value); Invalidate(); } }
        internal RectangleF ListRect => _listRect;
    }
}
