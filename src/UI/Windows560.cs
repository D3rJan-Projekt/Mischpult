using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.6: was man an einem Zug einstellen kann (Name, Farbe, Icon, Beschreibung, im Pult).</summary>
    internal sealed class StripEdit560
    {
        public string Key, Kind;
        public string Name;
        public bool CanRename;
        public Color Color;
        /// <summary>Farbe selbst gewaehlt (bei Zuegen ohne eigene Farbe: false = Standard).</summary>
        public bool HasColor;
        /// <summary>Kanal oder Gruppe: hat immer eine Farbe (kein „Standard“).</summary>
        public bool OwnColor;
        public Color DefColor;
        public int Icon;
        public string Desc;
        public bool DescOn;
        public bool Hidden, CanHide;
        public StripEdit560 Copy() => (StripEdit560)MemberwiseClone();
    }

    /// <summary>5.6: Zug bearbeiten – Name, Farbe, Icon, Beschreibung und ob er im Pult steht. Vorschau oben.</summary>
    internal sealed class StripEditWindow560 : DarkDialog
    {
        public readonly StripEdit560 Value;
        private readonly TextBox _name, _desc;
        private readonly CheckBox _shown;
        private readonly Pick _colors, _icons;
        private readonly Control _preview;
        private readonly Func<string> _suggest;

        public StripEditWindow560(StripEdit560 m, Func<string> suggest) : base("Zug bearbeiten – " + m.Name, 470, 404)
        {
            Value = m.Copy();
            _suggest = suggest;
            int lx = 16, fx = 120, fw = 334;

            _preview = new PreviewBox(this) { Bounds = R(lx, 14, 438, 50) };
            Controls.Add(_preview);

            AddLabel("Name", lx, 82, 100, 24, true);
            _name = Box(fx, 78, fw, Value.Name ?? "", MixerSettings.StripNameMax);
            _name.Enabled = Value.CanRename;
            _name.TextChanged += (s, e) => { Value.Name = _name.Text; _preview.Invalidate(); };
            if (!Value.CanRename) AddLabel("(Name kommt vom Gerät)", fx, 106, fw, 18, false, Theme.TextFaint).Font = Theme.Ui(9.5f);

            AddLabel("Farbe", lx, 132, 100, 24, true);
            _colors = new Pick(MixerSettings.Palette.Length + (Value.OwnColor ? 0 : 1), 10, 30, 30) { Bounds = R(fx, 128, fw, 32) };
            _colors.Draw = DrawColor;
            _colors.Selected = ColorIndex();
            _colors.Tip = i => i < MixerSettings.Palette.Length ? MixerSettings.PaletteNames[i] : "Standard";
            _colors.Picked = i =>
            {
                if (i < MixerSettings.Palette.Length) { Value.Color = Color.FromArgb(MixerSettings.Palette[i]); Value.HasColor = true; }
                else { Value.Color = Value.DefColor; Value.HasColor = false; }
                _preview.Invalidate();
            };
            Controls.Add(_colors);

            AddLabel("Icon", lx, 178, 100, 24, true);
            _icons = new Pick(Theme.SymbolNames.Length, 10, 33, 33) { Bounds = R(fx, 174, fw, 68) };
            _icons.Draw = DrawIcon;
            _icons.Selected = Math.Max(0, Math.Min(Theme.SymbolNames.Length - 1, Value.Icon));
            _icons.Tip = i => i == 0 ? "Kein Icon" : Theme.SymbolNames[i];
            _icons.Picked = i => { Value.Icon = i; _preview.Invalidate(); };
            Controls.Add(_icons);

            AddLabel("Beschreibung", lx, 262, 104, 24, true);
            _desc = Box(fx, 258, fw - 92, Value.Desc ?? "", MixerSettings.DescMax);
            _desc.Enabled = Value.DescOn;
            _desc.TextChanged += (s, e) => { Value.Desc = _desc.Text; _preview.Invalidate(); };
            var sug = AddButton("Vorschlag", 0, 0, 86, DialogResult.None, false);
            sug.Bounds = R(fx + fw - 86, 257, 86, 30);
            sug.Font = Theme.Ui(11f, FontStyle.Bold);
            sug.Enabled = Value.DescOn && _suggest != null;
            sug.Click += (s, e) => { string t = _suggest?.Invoke(); if (!string.IsNullOrEmpty(t)) _desc.Text = t; };
            AddLabel(Value.DescOn ? "Steht ganz unten im Zug, z. B. „Fader = Chat im Kopfhörer“." : "Beschreibungen sind ausgeschaltet (OPTIONEN → Kanäle & Ausgänge).", fx, 288, fw, 18, false, Theme.TextFaint).Font = Theme.Ui(9.5f);

            _shown = new CheckBox
            {
                Text = "Im Pult zeigen", Checked = !Value.Hidden, Enabled = Value.CanHide, Bounds = R(fx, 314, fw, 26),
                ForeColor = Theme.Text, BackColor = Color.Transparent, Font = Theme.Ui(12f), FlatStyle = FlatStyle.Flat,
            };
            _shown.CheckedChanged += (s, e) => Value.Hidden = !_shown.Checked;
            Controls.Add(_shown);

            AddButton("Abbrechen", 246, 356, 100, DialogResult.Cancel, false);
            AcceptButton = AddButton("Fertig", 354, 356, 100, DialogResult.OK, true);
            CancelButton = Controls.OfType<Button>().First(b => b.DialogResult == DialogResult.Cancel);
        }

        private static Rectangle R(int x, int y, int w, int h) => new Rectangle(Theme.Px(x), Theme.Px(y), Theme.Px(w), Theme.Px(h));

        private TextBox Box(int x, int y, int w, string text, int max)
        {
            var b = new TextBox
            {
                Text = text, MaxLength = max, BorderStyle = BorderStyle.FixedSingle,
                BackColor = Theme.Input, ForeColor = Theme.Text, Font = Theme.Ui(12.5f), Bounds = R(x, y, w, 28),
            };
            Controls.Add(b);
            return b;
        }

        private int ColorIndex()
        {
            if (!Value.HasColor && !Value.OwnColor) return MixerSettings.Palette.Length;
            for (int i = 0; i < MixerSettings.Palette.Length; i++) if ((MixerSettings.Palette[i] | unchecked((int)0xff000000)) == Value.Color.ToArgb()) return i;
            return -1;
        }

        private void DrawColor(Graphics g, RectangleF r, int i, bool sel, bool hov)
        {
            var c = i < MixerSettings.Palette.Length ? Color.FromArgb(MixerSettings.Palette[i]) : Value.DefColor;
            var inner = RectangleF.Inflate(r, -Theme.F(3), -Theme.F(3));
            Theme.FillRound(g, c, inner, Theme.F(5));
            if (i >= MixerSettings.Palette.Length)
                using (var p = Theme.Pen580(Theme.PlateText(c), Math.Max(1f, Theme.F(1.4f)))) { g.DrawLine(p, inner.X + Theme.F(5), inner.Bottom - Theme.F(5), inner.Right - Theme.F(5), inner.Y + Theme.F(5)); }
            if (sel || hov) Theme.StrokeRound(g, sel ? Theme.Text : Theme.TextDim, Theme.F(sel ? 2f : 1f), RectangleF.Inflate(r, -Theme.F(1), -Theme.F(1)), Theme.F(6));
        }

        private void DrawIcon(Graphics g, RectangleF r, int i, bool sel, bool hov)
        {
            var inner = RectangleF.Inflate(r, -Theme.F(2), -Theme.F(2));
            if (sel) Theme.FillRound(g, Theme.Alpha(Theme.Accent, 70), inner, Theme.F(5));
            else if (hov) Theme.FillRound(g, Theme.Alpha(Theme.Text, 24), inner, Theme.F(5));
            if (sel) Theme.StrokeRound(g, Theme.Accent, Theme.F(1.5f), inner, Theme.F(5));
            if (i == 0)
            {
                using (var p = Theme.Pen580(Theme.TextDim, Math.Max(1f, Theme.F(1.4f))))
                {
                    float s = Theme.F(8), cx = inner.X + inner.Width / 2f, cy = inner.Y + inner.Height / 2f;
                    g.DrawEllipse(p, cx - s, cy - s, s * 2, s * 2);
                    g.DrawLine(p, cx - s * 0.7f, cy + s * 0.7f, cx + s * 0.7f, cy - s * 0.7f);
                }
                return;
            }
            Theme.DrawSymbol(g, RectangleF.Inflate(inner, -Theme.F(6), -Theme.F(6)), i, sel ? Theme.Text : Theme.Mix(Theme.TextDim, Theme.Text, 0.6f));
        }

        /// <summary>Vorschau: Namensschild mit Farbe, Icon und Name, darunter die Beschreibung.</summary>
        private sealed class PreviewBox : Control
        {
            private readonly StripEditWindow560 _w;
            public PreviewBox(StripEditWindow560 w)
            {
                _w = w;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Theme.Setup(g);
                using (var b = Theme.Solid580(Theme.MenuBg)) g.FillRectangle(b, ClientRectangle);
                var v = _w.Value;
                var plate = new RectangleF(Theme.F(2), Theme.F(4), Theme.F(170), Theme.F(26));
                Color c = v.HasColor || v.OwnColor ? v.Color : v.DefColor;
                Theme.DrawPlateRim(g, plate);
                Theme.DrawNamePlate(g, plate, c);
                var tr = new RectangleF(plate.X + Theme.F(4), plate.Y, plate.Width - Theme.F(8), plate.Height);
                if (v.Icon > 0)
                {
                    float s = Theme.F(15);
                    Theme.DrawSymbol(g, new RectangleF(plate.Right - Theme.F(6) - s, plate.Y + (plate.Height - s) / 2f, s, s), v.Icon, Theme.Alpha(Theme.PlateText(c), 215));
                    tr.Width -= s + Theme.F(4);
                }
                string name = string.IsNullOrWhiteSpace(v.Name) ? "–" : v.Name.Trim();
                using (var b = Theme.Solid580(Theme.PlateText(c))) Theme.Str(g, name, Theme.FitPlate(g, name, tr.Width - Theme.F(4), 12.5f, 8f), b, tr, Theme.Center);
                string d = v.DescOn && !string.IsNullOrWhiteSpace(v.Desc) ? v.Desc.Trim() : v.DescOn ? "(keine Beschreibung)" : "";
                using (var b = Theme.Solid580(string.IsNullOrWhiteSpace(v.Desc) ? Theme.TextFaint : Theme.TextDim))
                using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord })
                    Theme.Str(g, d, Theme.Ui(10.5f), b, new RectangleF(plate.Right + Theme.F(12), Theme.F(2), Width - plate.Right - Theme.F(14), Height - Theme.F(4)), sf);
                using (var b = Theme.Solid580(Theme.TextFaint))
                    Theme.Str(g, v.Kind ?? "", Theme.Ui(9f), b, new RectangleF(plate.X, plate.Bottom + Theme.F(2), plate.Width, Theme.F(16)), Theme.Center);
            }
        }

        /// <summary>Raster zum Anklicken (Farben, Icons).</summary>
        internal sealed class Pick : Control
        {
            private readonly int _n, _cols, _cw, _ch;
            private int _hover = -1;
            public int Selected = -1;
            public Action<Graphics, RectangleF, int, bool, bool> Draw;
            public Action<int> Picked;
            public Func<int, string> Tip;
            private readonly ToolTip _tip = new ToolTip { InitialDelay = 300 };

            public Pick(int n, int cols, int cw, int ch)
            {
                _n = n; _cols = cols; _cw = cw; _ch = ch;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Cursor = Cursors.Hand;
            }

            protected override void Dispose(bool disposing) { if (disposing) _tip.Dispose(); base.Dispose(disposing); }

            private RectangleF Cell(int i) => new RectangleF((i % _cols) * Theme.F(_cw), (i / _cols) * Theme.F(_ch), Theme.F(_cw), Theme.F(_ch));
            private int At(Point p) { for (int i = 0; i < _n; i++) if (Cell(i).Contains(p)) return i; return -1; }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Theme.Setup(g);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = Theme.Solid580(Theme.MenuBg)) g.FillRectangle(b, ClientRectangle);
                for (int i = 0; i < _n; i++) Draw?.Invoke(g, Cell(i), i, i == Selected, i == _hover);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int h = At(e.Location);
                if (h == _hover) return;
                _hover = h;
                _tip.SetToolTip(this, h >= 0 ? Tip?.Invoke(h) ?? "" : "");
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                int h = At(e.Location);
                if (h < 0 || e.Button != MouseButtons.Left) return;
                Selected = h;
                Picked?.Invoke(h);
                Invalidate();
            }

            /// <summary>Fuer Tests.</summary>
            internal void PickForTest(int i) { Selected = i; Picked?.Invoke(i); }
        }

        internal void PickColorForTest(int i) => _colors.PickForTest(i);
        internal void PickIconForTest(int i) => _icons.PickForTest(i);
        internal void SetTextsForTest(string name, string desc) { if (_name.Enabled) _name.Text = name; if (_desc.Enabled) _desc.Text = desc; }
    }

    /// <summary>5.6: eine Zeile der grossen Zug-Liste.</summary>
    internal sealed class StripRow560
    {
        public int Kind;   // 0 Zug, 2 Abschnitt
        public string Key, Name, Desc, Grp;
        public Color Color;
        public int Sym, Count;
        public bool Hidden, Folded;
    }

    /// <summary>
    /// 5.6: alle Zuege im eigenen, grossen Fenster – mit Farbe, Icon, Name und Beschreibung. Klick zeigt den Zug im Pult,
    /// Doppelklick oder ✎ bearbeitet ihn, das Auge blendet ihn aus und ein, ≡ ziehen verschiebt ihn, Abschnitte klappen auf und zu.
    /// </summary>
    internal sealed class AllStripsWindow560 : Form
    {
        public readonly StripTable560 Table;

        public AllStripsWindow560(Form owner, Func<List<StripRow560>> rows)
        {
            Text = "Alle Züge – Mischpult";
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(Theme.Px(420), Theme.Px(260));
            Size = new Size(Theme.Px(640), Theme.Px(640));
            BackColor = Theme.MenuBg;
            ForeColor = Theme.Text;
            KeyPreview = true;
            ShowInTaskbar = false;
            try { Icon = owner.Icon; } catch { }
            var hint = new Label
            {
                Dock = DockStyle.Top, Height = Theme.Px(34), ForeColor = Theme.TextDim, BackColor = Theme.MenuBg, Font = Theme.Ui(10.5f),
                Padding = new Padding(Theme.Px(14), Theme.Px(8), Theme.Px(8), 0), UseMnemonic = false,
                Text = "Klick: im Pult zeigen  ·  Doppelklick oder ✎: bearbeiten  ·  Auge: ein/aus  ·  ≡ ziehen: verschieben  ·  Rechtsklick: Menü",
            };
            Table = new StripTable560(rows) { Dock = DockStyle.Fill };
            Controls.Add(Table);
            Controls.Add(hint);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }
    }

    /// <summary>5.6: die Tabelle im Fenster „Alle Züge“ (selbst gezeichnet, zeichnet nur bei Aenderungen neu).</summary>
    internal sealed class StripTable560 : Control
    {
        private readonly Func<List<StripRow560>> _rows;
        private List<StripRow560> _cur = new List<StripRow560>();
        private string _sig;
        private readonly Timer _poll = new Timer { Interval = 300 };
        private readonly List<KeyValuePair<RectangleF, StripRow560>> _rects = new List<KeyValuePair<RectangleF, StripRow560>>();
        private float _scroll, _max;
        private string _hover;   // "r:key", "e:key" (Auge), "p:key" (Stift), "h:key" (Abschnitt)
        private readonly ToolTip _tip = new ToolTip { InitialDelay = 400 };
        private string _tipFor;

        public Action<string> Reveal, ToggleHidden, Edit, Fold, Menu;
        public Action<string, string, bool> Moved;

        private StripRow560 _drag, _dropTarget;
        private bool _dragOn, _dropAfter;
        private Point _dragFrom;
        private float _dropY = -1f;

        public StripTable560(Func<List<StripRow560>> rows)
        {
            _rows = rows;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            _poll.Tick += (s, e) => RefreshRows(false);
            _poll.Start();
            RefreshRows(true);
        }

        protected override void Dispose(bool disposing) { if (disposing) { _poll.Dispose(); _tip.Dispose(); } base.Dispose(disposing); }

        /// <summary>Neu holen – zeichnet nur, wenn sich etwas geaendert hat.</summary>
        public void RefreshRows(bool force)
        {
            if (_dragOn) return;
            List<StripRow560> rows;
            try { rows = _rows() ?? new List<StripRow560>(); } catch { return; }
            string sig = string.Join("|", rows.Select(r => r.Kind + r.Key + "," + r.Name + "," + r.Desc + "," + r.Color.ToArgb() + "," + r.Sym + "," + r.Hidden + "," + r.Folded + "," + r.Count));
            if (!force && sig == _sig) return;
            _sig = sig;
            _cur = rows;
            Invalidate();
        }

        internal List<StripRow560> RowsForTest => _cur;

        private float RowH => Theme.F(36);
        private float HeadH => Theme.F(32);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Setup(g);
            using (var b = Theme.Solid580(Theme.MenuBg)) g.FillRectangle(b, ClientRectangle);
            _rects.Clear();
            float pad = Theme.F(10), total = pad * 2;
            foreach (var r in _cur) total += r.Kind == 2 ? HeadH : RowH;
            _max = Math.Max(0f, total - Height);
            _scroll = Math.Max(0f, Math.Min(_max, _scroll));
            float sbw = _max > 0 ? Theme.F(8) : 0f;
            float x = Theme.F(10), w = Width - Theme.F(20) - sbw, y = pad - _scroll;
            var nameF = Theme.UiSemi(12f);
            var descF = Theme.Ui(10.5f);
            foreach (var r in _cur)
            {
                float h = r.Kind == 2 ? HeadH : RowH;
                var rr = new RectangleF(x, y, w, h);
                y += h;
                if (rr.Bottom < 0 || rr.Y > Height) { _rects.Add(new KeyValuePair<RectangleF, StripRow560>(rr, r)); continue; }
                _rects.Add(new KeyValuePair<RectangleF, StripRow560>(rr, r));
                if (r.Kind == 2)
                {
                    bool hh = _hover == "h:" + r.Key;
                    Color hc = hh ? Theme.Text : Theme.AccentText;
                    float cx = rr.X + Theme.F(8), cy = rr.Y + rr.Height / 2f + Theme.F(2), s = Theme.F(4);
                    var pts = r.Folded ? new[] { new PointF(cx - s * 0.6f, cy - s), new PointF(cx + s * 0.8f, cy), new PointF(cx - s * 0.6f, cy + s) }
                                       : new[] { new PointF(cx - s, cy - s * 0.6f), new PointF(cx + s, cy - s * 0.6f), new PointF(cx, cy + s * 0.8f) };
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var b = Theme.Solid580(hc)) g.FillPolygon(b, pts);
                    Theme.DrawSpaced(g, (r.Name ?? "") + "  ·  " + r.Count, Theme.UiSemi(10f), hc, rr.X + Theme.F(20), rr.Y + Theme.F(10), Theme.F(1.4f));
                    continue;
                }
                bool hov = !_dragOn && _hover != null && _hover.Length > 2 && _hover.Substring(2) == r.Key;
                if (_dragOn && _drag == r) using (var b = Theme.Solid580(Theme.Alpha(Theme.Accent, 60))) Theme.FillRound(g, b, rr, Theme.F(5));
                else if (hov) using (var b = Theme.Solid580(Theme.Alpha(Theme.Text, 18))) Theme.FillRound(g, b, rr, Theme.F(5));
                // ≡ Griff
                var grip = new RectangleF(rr.X + Theme.F(4), rr.Y, Theme.F(16), rr.Height);
                using (var p = Theme.Pen580(Theme.Alpha(Theme.TextDim, hov ? 220 : 110), Math.Max(1f, Theme.F(1.4f))))
                    for (int i = -1; i <= 1; i++) g.DrawLine(p, grip.X + Theme.F(2), grip.Y + grip.Height / 2f + i * Theme.F(4), grip.Right - Theme.F(3), grip.Y + grip.Height / 2f + i * Theme.F(4));
                // Farbe
                Theme.FillRound(g, r.Hidden ? Theme.Alpha(r.Color, 90) : r.Color, new RectangleF(grip.Right + Theme.F(4), rr.Y + Theme.F(7), Theme.F(5), rr.Height - Theme.F(14)), Theme.F(2));
                float tx = grip.Right + Theme.F(16);
                if (r.Sym > 0) Theme.DrawSymbol(g, new RectangleF(tx, rr.Y + (rr.Height - Theme.F(16)) / 2f, Theme.F(16), Theme.F(16)), r.Sym, r.Hidden ? Theme.TextFaint : Theme.Text);
                tx += Theme.F(24);
                // rechts: Stift und Auge
                var eye = new RectangleF(rr.Right - Theme.F(30), rr.Y, Theme.F(26), rr.Height);
                var pen = new RectangleF(eye.X - Theme.F(28), rr.Y, Theme.F(26), rr.Height);
                Glyphs560.Eye(g, eye, !r.Hidden, _hover == "e:" + r.Key ? Theme.Text : Theme.Alpha(Theme.Text, r.Hidden ? 110 : 160), 1.3f);
                Glyphs560.Pencil(g, pen, _hover == "p:" + r.Key ? Theme.Text : Theme.Alpha(Theme.Text, hov ? 170 : 90), 1.3f);
                float nameW = Math.Min(Theme.F(190), (pen.X - tx) * 0.42f);
                using (var b = Theme.Solid580(r.Hidden ? Theme.TextFaint : Theme.Text))
                using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    Theme.Str(g, r.Name ?? "", nameF, b, new RectangleF(tx, rr.Y, nameW, rr.Height), sf);
                using (var b = Theme.Solid580(string.IsNullOrEmpty(r.Desc) ? Theme.TextFaint : Theme.TextDim))
                using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    Theme.Str(g, string.IsNullOrEmpty(r.Desc) ? (r.Hidden ? "ausgeblendet" : "") : r.Desc + (r.Hidden ? "  · ausgeblendet" : ""), descF, b,
                        new RectangleF(tx + nameW + Theme.F(10), rr.Y, pen.X - tx - nameW - Theme.F(14), rr.Height), sf);
                using (var p = Theme.Pen580(Theme.Alpha(Theme.TextFaint, 40), 1f)) g.DrawLine(p, rr.X + Theme.F(26), rr.Bottom - 0.5f, rr.Right - Theme.F(4), rr.Bottom - 0.5f);
            }
            if (_dragOn && _dropY >= 0)
                using (var p = Theme.Pen580(Theme.Accent, Math.Max(2f, Theme.F(2.5f)))) g.DrawLine(p, x + Theme.F(4), _dropY, x + w - Theme.F(4), _dropY);
            if (_max > 0)
            {
                float th = Math.Max(Theme.F(30), Height * Height / (Height + _max));
                float ty = Theme.F(2) + (Height - Theme.F(4) - th) * (_scroll / _max);
                using (var b = Theme.Solid580(Theme.Alpha(Theme.Text, 60))) Theme.FillRound(g, b, new RectangleF(Width - Theme.F(7), ty, Theme.F(4), th), Theme.F(2));
            }
        }

        private string HitAt(Point p, out StripRow560 row)
        {
            row = null;
            foreach (var kv in _rects)
            {
                if (!kv.Key.Contains(p)) continue;
                row = kv.Value;
                if (row.Kind == 2) return "h:" + row.Key;
                var rr = kv.Key;
                if (p.X >= rr.Right - Theme.F(30)) return "e:" + row.Key;
                if (p.X >= rr.Right - Theme.F(58)) return "p:" + row.Key;
                return "r:" + row.Key;
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag != null && (e.Button & MouseButtons.Left) != 0)
            {
                if (!_dragOn && Math.Abs(e.Y - _dragFrom.Y) >= Theme.Px(6)) { _dragOn = true; Capture = true; Cursor = Cursors.SizeNS; _tip.SetToolTip(this, ""); }
                if (_dragOn)
                {
                    if (e.Y < Theme.F(20)) _scroll = Math.Max(0f, _scroll - Theme.F(10));
                    else if (e.Y > Height - Theme.F(20)) _scroll = Math.Min(_max, _scroll + Theme.F(10));
                    _dropTarget = null; _dropY = -1f;
                    KeyValuePair<RectangleF, StripRow560>? last = null;
                    foreach (var kv in _rects)
                    {
                        if (kv.Value.Kind == 2 || kv.Value.Grp != _drag.Grp) continue;
                        if (e.Y < kv.Key.Y + kv.Key.Height / 2f) { _dropTarget = kv.Value; _dropAfter = false; _dropY = kv.Key.Y; break; }
                        last = kv;
                    }
                    if (_dropTarget == null && last != null) { _dropTarget = last.Value.Value; _dropAfter = true; _dropY = last.Value.Key.Bottom; }
                    if (_dropTarget == _drag) _dropY = -1f;
                    Invalidate();
                    return;
                }
            }
            string h = HitAt(e.Location, out var row);
            if (h != _hover) { _hover = h; Cursor = h != null ? Cursors.Hand : Cursors.Default; Invalidate(); }
            string tip = h == null ? null : h.StartsWith("e:") ? (row.Hidden ? "Wieder ins Pult" : "Ausblenden (läuft weiter)") : h.StartsWith("p:") ? "Bearbeiten: Name, Farbe, Icon, Beschreibung"
                       : h.StartsWith("h:") ? (row.Folded ? "Aufklappen" : "Zuklappen") : row.Desc;
            if (tip != _tipFor) { _tipFor = tip; _tip.SetToolTip(this, tip ?? ""); }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_dragOn) return; _hover = null; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            string h = HitAt(e.Location, out var row);
            if (h == null) return;
            string key = h.Substring(2);
            if (e.Button == MouseButtons.Right) { if (row.Kind != 2) Menu?.Invoke(key); return; }
            if (e.Button != MouseButtons.Left) return;
            if (h.StartsWith("h:")) { Fold?.Invoke(key); return; }
            if (h.StartsWith("e:")) { ToggleHidden?.Invoke(key); return; }
            if (h.StartsWith("p:")) { Edit?.Invoke(key); return; }
            if (row.Grp != null) { _drag = row; _dragFrom = e.Location; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var d = _drag;
            bool was = _dragOn;
            _drag = null;
            _dragOn = false;
            if (was)
            {
                Capture = false;
                Cursor = Cursors.Default;
                var t = _dropTarget;
                _dropTarget = null; _dropY = -1f;
                if (t != null && t != d) Moved?.Invoke(d.Key, t.Key, _dropAfter);
                RefreshRows(true);
                return;
            }
            if (d != null && e.Button == MouseButtons.Left && HitAt(e.Location, out var row) == "r:" + d.Key) Reveal?.Invoke(d.Key);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            string h = HitAt(e.Location, out var row);
            if (h != null && h.StartsWith("r:") && e.Button == MouseButtons.Left) Edit?.Invoke(h.Substring(2));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_max <= 0) return;
            _scroll = Math.Max(0f, Math.Min(_max, _scroll - e.Delta / 120f * RowH * 2f));
            Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_dragOn && !Capture) { _dragOn = false; _drag = null; _dropTarget = null; _dropY = -1f; Cursor = Cursors.Default; Invalidate(); }
        }
    }

    /// <summary>5.6: kleine Zeichen fuer Listen (Auge, Stift).</summary>
    internal static class Glyphs560
    {
        public static void Eye(Graphics g, RectangleF r, bool open, Color c, float scale = 1f)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, w = Theme.F(11) * scale, h = Theme.F(6.5f) * scale;
            using (var p = Theme.Pen580(c, Math.Max(1f, Theme.F(1.2f) * scale)))
            using (var path = new GraphicsPath())
            {
                path.AddBezier(cx - w / 2, cy, cx - w / 4, cy - h * 0.75f, cx + w / 4, cy - h * 0.75f, cx + w / 2, cy);
                path.AddBezier(cx + w / 2, cy, cx + w / 4, cy + h * 0.75f, cx - w / 4, cy + h * 0.75f, cx - w / 2, cy);
                g.DrawPath(p, path);
                if (open) using (var b = Theme.Solid580(c)) g.FillEllipse(b, cx - Theme.F(1.9f) * scale, cy - Theme.F(1.9f) * scale, Theme.F(3.8f) * scale, Theme.F(3.8f) * scale);
                else g.DrawLine(p, cx - w / 2 + Theme.F(1), cy + h / 2 + Theme.F(0.5f), cx + w / 2 - Theme.F(1), cy - h / 2 - Theme.F(0.5f));
            }
            g.SmoothingMode = sm;
        }

        public static void Pencil(Graphics g, RectangleF r, Color c, float scale = 1f)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.F(4.5f) * scale;
            using (var p = new Pen(c, Math.Max(1.2f, Theme.F(2f) * scale)) { StartCap = LineCap.Round })
                g.DrawLine(p, cx + s, cy - s, cx - s * 0.55f, cy + s * 0.55f);
            using (var b = Theme.Solid580(c))
                g.FillPolygon(b, new[] { new PointF(cx - s * 0.7f, cy + s * 0.25f), new PointF(cx - s * 0.25f, cy + s * 0.7f), new PointF(cx - s * 1.05f, cy + s * 1.05f) });
            g.SmoothingMode = sm;
        }
    }
}
