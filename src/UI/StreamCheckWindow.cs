using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.11: Stream-Check – vor dem Live-Gehen auf einen Blick: Mikro, Stream-Mix, ZG01, stumme Kanaele, Pegel …
    /// Laeuft live (was du aenderst, siehst du sofort); je Punkt ein Knopf zum Beheben.
    /// </summary>
    internal sealed class StreamCheckWindow : Form
    {
        /// <summary>Ein Pruefpunkt. Level: 0 passt, 1 Hinweis, 2 pruefen, 3 wichtig.</summary>
        internal sealed class Item
        {
            public int Level;
            public string Title, Detail, FixText;
            public Action Fix;
            public override string ToString() => Level + "|" + Title + "|" + Detail + "|" + FixText;
        }

        private readonly Func<List<Item>> _get;
        private readonly Action _sample;
        private readonly Timer _timer = new Timer { Interval = 100 };
        private List<Item> _items = new List<Item>();
        private readonly List<KeyValuePair<RectangleF, Item>> _fix = new List<KeyValuePair<RectangleF, Item>>();
        private RectangleF _closeRect;
        private Item _hover; private bool _hoverClose;
        private string _sig;
        private int _ticks;
        private float _scroll, _contentH;

        /// <summary>get = Pruefpunkte (alle ~0,3 s), sample = Pegel mitschreiben (alle 0,1 s).</summary>
        public StreamCheckWindow(Func<List<Item>> get, Action sample)
        {
            _get = get; _sample = sample;
            Text = "Stream-Check – Mischpult";
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false; MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            ClientSize = new Size(Theme.Px(560), Theme.Px(560));
            MinimumSize = new Size(Theme.Px(420), Theme.Px(320));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = SettingsView.WinBg;
            Font = Theme.Ui(12f);
            _timer.Tick += (s, e) => Step();
            Refresh2();
        }

        /// <summary>Aktuelle Pruefpunkte (fuer Tests).</summary>
        internal IReadOnlyList<Item> Items => _items;
        internal int Problems => _items.Count(i => i.Level >= 2);

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try { DarkTitle.Apply(Handle); } catch { }
            Rectangle area = Owner != null && Owner.Visible && Owner.WindowState != FormWindowState.Minimized ? Owner.Bounds : Screen.FromPoint(Cursor.Position).WorkingArea;
            var wa = Screen.FromRectangle(area).WorkingArea;
            int w = Math.Min(Width, wa.Width - Theme.Px(20)), h = Math.Min(Height, wa.Height - Theme.Px(20));
            int x = area.X + (area.Width - w) / 2, y = area.Y + (area.Height - h) / 2;
            Bounds = new Rectangle(Math.Max(wa.X, Math.Min(wa.Right - w, x)), Math.Max(wa.Y, Math.Min(wa.Bottom - h, y)), w, h);
            _timer.Start();
        }

        private void Step()
        {
            try { _sample?.Invoke(); } catch { }
            if (++_ticks % 3 == 0) Refresh2();
        }

        /// <summary>Pruefpunkte neu holen; nur neu zeichnen, wenn sich etwas geaendert hat.</summary>
        internal void Refresh2()
        {
            List<Item> l;
            try { l = _get() ?? new List<Item>(); } catch { l = new List<Item>(); }
            var sb = new StringBuilder();
            foreach (var i in l) sb.Append(i).Append('\n');
            string sig = sb.ToString();
            _items = l;
            if (sig != _sig) { _sig = sig; Invalidate(); }
        }

        private static Color LevelColor(int level) =>
            level >= 3 ? Theme.MuteRed : level == 2 ? Theme.SoloAmber : level == 1 ? Theme.Mix(Theme.TextDim, Theme.Accent, 0.25f) : Theme.LedGreen;

        private float MaxScroll => Math.Max(0, _contentH - (ClientSize.Height - Theme.F(64)));

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Setup(g);
            g.Clear(SettingsView.WinBg);
            _fix.Clear();
            float pad = Theme.F(24), w = ClientSize.Width - 2 * pad;
            float y = Theme.F(18) - _scroll;
            int probs = _items.Count(i => i.Level >= 2), crit = _items.Count(i => i.Level >= 3);

            using (var b = Theme.Solid580(Theme.Text))
                Theme.Str(g, "Stream-Check", Theme.Ui(20f, FontStyle.Bold), b, new RectangleF(pad, y, w, Theme.F(32)), Theme.Left);
            y += Theme.F(36);
            // Zusammenfassung
            var sumR = new RectangleF(pad, y, w, Theme.F(40));
            Color sc = probs == 0 ? Theme.LedGreen : crit > 0 ? Theme.MuteRed : Theme.SoloAmber;
            Theme.FillRound(g, Theme.Mix(sc, SettingsView.WinBg, 0.82f), sumR, Theme.F(8));
            Theme.StrokeRound(g, Theme.Mix(sc, SettingsView.WinBg, 0.45f), Theme.F(1), sumR, Theme.F(8));
            string sum = probs == 0 ? "Bereit für den Stream" : (probs == 1 ? "1 Sache" : probs + " Sachen") + " solltest du prüfen";
            using (var b = Theme.Solid580(Theme.Text))
                Theme.Str(g, (probs == 0 ? "✓  " : "!  ") + sum, Theme.UiSemi(13f), b, new RectangleF(sumR.X + Theme.F(14), sumR.Y, sumR.Width - Theme.F(20), sumR.Height), Theme.Left);
            y += sumR.Height + Theme.F(14);

            // Punkte als Karte
            var hintF = Theme.Ui(10.5f); var titleF = Theme.UiSemi(12f); var btnF = Theme.UiSemi(11f);
            float cardY = y;
            var rows = new List<KeyValuePair<RectangleF, Item>>();
            float rowPad = Theme.F(12), dotW = Theme.F(26);
            foreach (var it in _items)
            {
                float bw = 0;
                if (it.Fix != null && !string.IsNullOrEmpty(it.FixText)) bw = Theme.TextWidth(g, it.FixText, btnF) + Theme.F(26);
                float tw = w - Theme.F(16) - dotW - (bw > 0 ? bw + Theme.F(12) : 0);
                float th = Theme.TextHeight(g, it.Title, titleF, tw);
                float dh = string.IsNullOrEmpty(it.Detail) ? 0 : Theme.TextHeight(g, it.Detail, hintF, tw) + Theme.F(2);
                float rh = Math.Max(Theme.F(44), rowPad * 2 + th + dh);
                var rr = new RectangleF(pad, y, w, rh);
                rows.Add(new KeyValuePair<RectangleF, Item>(rr, it));
                y += rh;
            }
            if (rows.Count > 0)
            {
                var card = new RectangleF(pad, cardY, w, y - cardY);
                Theme.FillRound(g, SettingsView.CardBg, card, Theme.F(8));
                Theme.StrokeRound(g, SettingsView.CardEdge, Theme.F(1), card, Theme.F(8));
            }
            for (int k = 0; k < rows.Count; k++)
            {
                var rr = rows[k].Key; var it = rows[k].Value;
                if (k > 0) using (var pen = Theme.Pen580(SettingsView.CardEdge, 1f)) g.DrawLine(pen, rr.X + Theme.F(12), rr.Y, rr.Right - Theme.F(12), rr.Y);
                Theme.FillEllipse(g, LevelColor(it.Level), rr.X + Theme.F(8) + dotW / 2, rr.Y + rowPad + Theme.F(9), Theme.F(5));
                float bw = 0;
                if (it.Fix != null && !string.IsNullOrEmpty(it.FixText))
                {
                    bw = Theme.TextWidth(g, it.FixText, btnF) + Theme.F(26);
                    var br = new RectangleF(rr.Right - Theme.F(12) - bw, rr.Y + (rr.Height - Theme.F(30)) / 2f, bw, Theme.F(30));
                    bool hov = _hover == it;
                    Theme.FillRound(g, hov ? Theme.Mix(Theme.Accent, SettingsView.CardBg, 0.7f) : SettingsView.InputBg, br, Theme.F(6));
                    Theme.StrokeRound(g, it.Level >= 2 ? Theme.Accent : SettingsView.CardEdge, Theme.F(1), br, Theme.F(6));
                    using (var b = Theme.Solid580(Theme.Text)) Theme.Str(g, it.FixText, btnF, b, br, Theme.Center);
                    _fix.Add(new KeyValuePair<RectangleF, Item>(br, it));
                }
                float tx = rr.X + Theme.F(8) + dotW, tw = rr.Width - Theme.F(16) - dotW - (bw > 0 ? bw + Theme.F(12) : 0);
                float th = Theme.TextHeight(g, it.Title, titleF, tw);
                using (var b = Theme.Solid580(Theme.Text)) Theme.Str(g, it.Title, titleF, b, new RectangleF(tx, rr.Y + rowPad, tw, th + Theme.F(2)), Theme.Wrap);
                if (!string.IsNullOrEmpty(it.Detail))
                    using (var b = Theme.Solid580(Theme.TextDim)) Theme.Str(g, it.Detail, hintF, b, new RectangleF(tx, rr.Y + rowPad + th + Theme.F(2), tw, rr.Height), Theme.Wrap);
            }
            y += Theme.F(12);
            using (var b = Theme.Solid580(Theme.TextFaint))
                Theme.Str(g, "Läuft live – was du änderst, siehst du sofort. Pegel: die letzten 10 Sekunden.", Theme.Ui(10.5f), b, new RectangleF(pad, y, w, Theme.F(18)), Theme.Left);
            y += Theme.F(22);
            _contentH = y + _scroll;

            // unten: Schliessen (fest)
            float fy = ClientSize.Height - Theme.F(52);
            using (var b = Theme.Solid580(SettingsView.WinBg)) g.FillRectangle(b, 0, fy, ClientSize.Width, ClientSize.Height - fy);
            using (var pen = Theme.Pen580(SettingsView.CardEdge, 1f)) g.DrawLine(pen, 0, fy, ClientSize.Width, fy);
            _closeRect = new RectangleF(ClientSize.Width - pad - Theme.F(120), fy + Theme.F(10), Theme.F(120), Theme.F(32));
            Theme.FillRound(g, _hoverClose ? Theme.Mix(Theme.Accent, SettingsView.WinBg, 0.7f) : SettingsView.InputBg, _closeRect, Theme.F(6));
            Theme.StrokeRound(g, Theme.Accent, Theme.F(1), _closeRect, Theme.F(6));
            using (var b = Theme.Solid580(Theme.Text)) Theme.Str(g, probs == 0 ? "Los geht's" : "Schließen", Theme.UiSemi(11.5f), b, _closeRect, Theme.Center);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Item h = null;
            foreach (var f in _fix) if (f.Key.Contains(e.Location)) h = f.Value;
            bool hc = _closeRect.Contains(e.Location);
            if (h != _hover || hc != _hoverClose) { _hover = h; _hoverClose = hc; Cursor = h != null || hc ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_closeRect.Contains(e.Location)) { Close(); return; }
            foreach (var f in _fix)
                if (f.Key.Contains(e.Location))
                {
                    var it = f.Value;
                    try { it.Fix?.Invoke(); } catch { }
                    BeginInvoke(new Action(Refresh2));
                    return;
                }
        }

        /// <summary>Fuer Tests: den Knopf eines Punktes druecken.</summary>
        internal bool Press(string titleStart)
        {
            var it = _items.FirstOrDefault(i => i.Fix != null && i.Title.StartsWith(titleStart, StringComparison.Ordinal));
            if (it == null) return false;
            it.Fix();
            Refresh2();
            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll = Math.Max(0, Math.Min(MaxScroll, _scroll - e.Delta / 120f * Theme.F(40)));
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); _scroll = Math.Min(_scroll, MaxScroll); Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
