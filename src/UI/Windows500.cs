using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.0 – Fenster „Verlauf“: alle Aenderungen der Sitzung (neueste oben) mit Uhrzeit und Quelle; Klick = zurueck auf diesen Stand.</summary>
    internal sealed class HistoryWindow500 : PultWin
    {
        private readonly MixerForm _m;
        private float _scroll, _contentH;
        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        private RectangleF _listR;

        public HistoryWindow500(MixerForm m) : base("Verlauf", 580, 600) { _m = m; }

        internal static Color SrcColor(string src)
        {
            if (string.IsNullOrEmpty(src)) return Color.FromArgb(138, 147, 160);
            if (src.StartsWith("Handy")) return Color.FromArgb(74, 163, 255);
            if (src.StartsWith("Studio")) return Color.FromArgb(176, 124, 255);
            if (src.StartsWith("Stream Deck")) return Color.FromArgb(255, 155, 61);
            if (src.StartsWith("Schnittstelle")) return Color.FromArgb(46, 196, 182);
            if (src.StartsWith("Regel")) return Color.FromArgb(95, 208, 104);
            if (src.StartsWith("Home Assistant")) return Color.FromArgb(65, 189, 245);   // 5.1
            return Color.FromArgb(138, 147, 160);
        }

        protected override string ContentZone(Point p)
        {
            foreach (var z in _zones) if (z.Key.Contains(p) && (!z.Value.StartsWith("go:") || _listR.Contains(p))) return z.Value;
            return null;
        }

        protected override bool ContentDown(MouseEventArgs e)
        {
            string z = ContentZone(e.Location);
            if (z == null || e.Button != MouseButtons.Left) return false;
            if (z == "undo") _m.Undo500();
            else if (z == "redo") _m.Redo500();
            else if (z == "clear") _m.ClearHistory500();
            else if (z.StartsWith("go:") && int.TryParse(z.Substring(3), out int i)) _m.GoTo500(i);
            Invalidate();
            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float max = Math.Max(0f, _contentH - _listR.Height);
            _scroll = Math.Max(0f, Math.Min(max, _scroll - e.Delta / 120f * Theme.F(48)));
            Invalidate();
        }

        private void Btn(Graphics g, RectangleF r, string id, string text, bool enabled, bool accent = false)
        {
            bool hov = Hover == id && enabled;
            Theme.FillRound(g, accent && enabled ? Theme.Alpha(Theme.Accent, hov ? 255 : 210) : Theme.Alpha(Theme.Text, !enabled ? 12 : hov ? 50 : 26), r, Theme.F(6));
            Label(g, text, r, !enabled ? Theme.TextFaint : accent ? Color.White : Theme.Text, 9.5f, true, Theme.Center);
            if (enabled) _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            var hist = _m.History500;
            int pos = _m.HistoryPos500;
            // Knoepfe oben
            float bh = Theme.F(28), y = r.Y + Theme.F(4);
            Btn(g, new RectangleF(r.X, y, Theme.F(132), bh), "undo", "↶  Rückgängig", pos > 0, true);
            Btn(g, new RectangleF(r.X + Theme.F(140), y, Theme.F(132), bh), "redo", "↷  Wiederholen", pos < hist.Count);
            Btn(g, new RectangleF(r.Right - Theme.F(84), y, Theme.F(84), bh), "clear", "Leeren", hist.Count > 0);
            y += bh + Theme.F(8);
            Label(g, "Neueste oben · Strg+Z / Strg+Y · Klick auf einen Eintrag = zurück zu diesem Stand", new RectangleF(r.X, y, r.Width, Theme.F(18)), Theme.TextDim, 8.5f);
            y += Theme.F(24);
            _listR = new RectangleF(r.X, y, r.Width, r.Bottom - y);
            using (var b = Theme.Solid580(Theme.Alpha(Theme.Well, 160))) Theme.FillRound(g, b, _listR, Theme.F(6));
            if (hist.Count == 0)
            {
                Label(g, "Noch keine Änderungen.", new RectangleF(_listR.X, _listR.Y + Theme.F(30), _listR.Width, Theme.F(22)), Theme.Text, 11f, true, Theme.Center);
                Label(g, "Sobald du am Pult, am Handy oder am Stream Deck etwas verstellst, steht es hier.", new RectangleF(_listR.X, _listR.Y + Theme.F(54), _listR.Width, Theme.F(20)), Theme.TextDim, 9f, false, Theme.Center);
                _contentH = 0;
                return;
            }
            var clip = g.Clip;
            g.SetClip(_listR);
            float rowH = Theme.F(50), ry = _listR.Y + Theme.F(4) - _scroll;
            for (int i = hist.Count - 1; i >= -1; i--)
            {
                var rr = new RectangleF(_listR.X + Theme.F(4), ry, _listR.Width - Theme.F(8), rowH - Theme.F(4));
                ry += rowH;
                if (rr.Bottom < _listR.Y || rr.Y > _listR.Bottom) { _zones.Add(new KeyValuePair<RectangleF, string>(rr, "go:" + i)); continue; }
                bool now = i == pos - 1, undone = i >= pos, hov = Hover == "go:" + i;
                if (now) Theme.FillRound(g, Theme.Alpha(Theme.Accent, 46), rr, Theme.F(6));
                else if (hov) Theme.FillRound(g, Theme.Alpha(Theme.Text, 22), rr, Theme.F(6));
                if (now) using (var b = Theme.Solid580(Theme.Accent)) g.FillRectangle(b, rr.X, rr.Y + Theme.F(6), Theme.F(3), rr.Height - Theme.F(12));
                int a = undone ? 110 : 255;
                if (i < 0)
                {
                    Label(g, hist[0].When.ToString("HH:mm:ss"), new RectangleF(rr.X + Theme.F(12), rr.Y + Theme.F(4), Theme.F(80), Theme.F(18)), Theme.Alpha(Theme.TextDim, a), 9f);
                    Label(g, "ANFANG", new RectangleF(rr.X + Theme.F(12), rr.Y + Theme.F(23), Theme.F(80), Theme.F(16)), Theme.Alpha(Theme.TextFaint, a), 7.5f, true);
                    Label(g, "Stand vor der ersten Änderung", new RectangleF(rr.X + Theme.F(104), rr.Y, rr.Width - Theme.F(230), rr.Height), Theme.Alpha(Theme.Text, a), 10f);
                }
                else
                {
                    var e = hist[i];
                    Label(g, e.When.ToString("HH:mm:ss"), new RectangleF(rr.X + Theme.F(12), rr.Y + Theme.F(4), Theme.F(80), Theme.F(18)), Theme.Alpha(Theme.TextDim, a), 9f);
                    var col = SrcColor(e.Src);
                    string chip = e.Src.Length > 14 ? e.Src.Substring(0, 13) + "…" : e.Src;
                    float cw = Math.Min(Theme.F(86), Theme.F(12) + chip.Length * Theme.F(6.2f));
                    var cr = new RectangleF(rr.X + Theme.F(10), rr.Y + Theme.F(24), cw, Theme.F(17));
                    Theme.FillRound(g, Theme.Alpha(col, undone ? 40 : 70), cr, Theme.F(8.5f));
                    Label(g, chip.ToUpperInvariant(), cr, Theme.Alpha(Theme.Lighten(col, 0.35f), a), 7f, true, Theme.Center);
                    using (var b = Theme.Solid580(Theme.Alpha(Theme.Text, a)))
                        Theme.Str(g, e.Text, Theme.Ui(10f), b, new RectangleF(rr.X + Theme.F(104), rr.Y + Theme.F(6), rr.Width - Theme.F(230), rr.Height - Theme.F(8)), Theme.Wrap);
                }
                var gr = new RectangleF(rr.Right - Theme.F(118), rr.Y + (rr.Height - Theme.F(26)) / 2f, Theme.F(110), Theme.F(26));
                if (now) Label(g, "JETZT", gr, Theme.AccentText, 8.5f, true, Theme.Center);
                else if (hov) { Theme.FillRound(g, Theme.Accent, gr, Theme.F(6)); Label(g, "Zurück hierhin", gr, Color.White, 9f, true, Theme.Center); }
                else if (undone) Label(g, "rückgängig", gr, Theme.TextFaint, 8f, false, Theme.Center);
                else if (pos == 0 && i < 0) Label(g, "JETZT", gr, Theme.AccentText, 8.5f, true, Theme.Center);
                _zones.Add(new KeyValuePair<RectangleF, string>(rr, "go:" + i));
            }
            g.Clip = clip;
            _contentH = (hist.Count + 1) * rowH + Theme.F(8);
            if (_contentH > _listR.Height)
            {
                float th = Math.Max(Theme.F(30), _listR.Height * _listR.Height / _contentH);
                float ty = _listR.Y + (_listR.Height - th) * (_scroll / Math.Max(1f, _contentH - _listR.Height));
                Theme.FillRound(g, Theme.Alpha(Theme.TextDim, 90), new RectangleF(_listR.Right - Theme.F(6), ty + Theme.F(2), Theme.F(4), th - Theme.F(4)), Theme.F(2));
            }
        }
    }
}

namespace Mischpult.UI
{
    /// <summary>5.0 – Fenster „Regeln“: jede Regel als Satz „Wenn … dann …“, zum Anklicken und Aendern.</summary>
    internal sealed class RulesWindow500 : PultWin
    {
        private readonly MixerForm _m;
        private float _scroll, _contentH;
        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        private RectangleF _listR;

        public RulesWindow500(MixerForm m) : base("Regeln", 860, 560) { _m = m; }

        protected override string ContentZone(Point p)
        {
            foreach (var z in _zones) if (z.Key.Contains(p) && (z.Value == "add" || _listR.Contains(p))) return z.Value;
            return null;
        }

        private RectangleF ZoneRect(string id) { foreach (var z in _zones) if (z.Value == id) return z.Key; return RectangleF.Empty; }

        protected override bool ContentDown(MouseEventArgs e)
        {
            string z = ContentZone(e.Location);
            if (z == null || e.Button != MouseButtons.Left) return false;
            var rules = _m.Rules500;
            if (z == "add")
            {
                var nr = _m.AddRule500();
                _scroll = Math.Max(0f, _contentH);   // nach unten
                Invalidate(); Update();
                var zr = ZoneRect("w:" + (rules.Count - 1));
                _m.ShowWhenMenu500(nr, PointToScreen(new Point((int)zr.X, (int)zr.Bottom + 2)));
                return true;
            }
            var zp = z.Split(':');
            if (zp.Length < 2 || !int.TryParse(zp[1], out int i) || i < 0 || i >= rules.Count) return true;
            var r = rules[i];
            var rr = ZoneRect(z);
            var below = PointToScreen(new Point((int)rr.X, (int)rr.Bottom + 2));
            switch (zp[0])
            {
                case "w": _m.ShowWhenMenu500(r, below); break;
                case "d": _m.ShowDoMenu500(r, below); break;
                case "m": if (zp.Length > 2 && int.TryParse(zp[2], out int k)) _m.ShowDoMenu510(r, k, below); break;   // 5.1: weitere Aktion
                case "o": _m.ShowOnlyMenu510(r, below); break;
                case "f": _m.ShowFadeMenu510(r, below); break;
                case "u":
                {
                    int nk = _m.AddAct510(r);
                    if (nk < 0) break;
                    Invalidate(); Update();
                    var nr = ZoneRect("m:" + i + ":" + nk);
                    _m.ShowDoMenu510(r, nk, PointToScreen(new Point((int)nr.X, (int)nr.Bottom + 2)));
                    break;
                }
                case "on": r.Off = !r.Off; _m.RuleToggled500(r); break;
                case "b": r.Back = !r.Back; _m.RuleToggled500(r); break;
                case "t": _m.TestRule500(r); break;
                case "x":
                    if (MessageBox.Show(this, "Diese Regel löschen?\n\n" + _m.WhenText500(r) + " → " + _m.DoText500(r), "Regeln", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
                        _m.RemoveRule500(r);
                    break;
            }
            Invalidate();
            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float max = Math.Max(0f, _contentH - _listR.Height);
            _scroll = Math.Max(0f, Math.Min(max, _scroll - e.Delta / 120f * Theme.F(48)));
            Invalidate();
        }

        private void Chip(Graphics g, RectangleF r, string id, string label, string text, bool missing, bool dim)
        {
            bool hov = Hover == id;
            Theme.FillRound(g, missing ? Theme.Alpha(Theme.Accent, hov ? 70 : 40) : Theme.Alpha(Theme.Text, hov ? 44 : 22), r, Theme.F(7));
            if (hov) Theme.StrokeRound(g, Theme.Accent, 1f, r, Theme.F(7));
            Label(g, label, new RectangleF(r.X + Theme.F(10), r.Y, Theme.F(44), r.Height), Theme.Alpha(Theme.AccentText, dim ? 120 : 255), 8f, true);
            Label(g, text, new RectangleF(r.X + Theme.F(54), r.Y, r.Width - Theme.F(76), r.Height), Theme.Alpha(missing ? Theme.AccentText : Theme.Text, dim ? 120 : 255), 10f, !missing);
            Label(g, "▾", new RectangleF(r.Right - Theme.F(20), r.Y, Theme.F(14), r.Height), Theme.Alpha(Theme.TextDim, dim ? 110 : 220), 9f, false, Theme.Center);
            _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            var rules = _m.Rules500;
            float y = r.Y + Theme.F(4);
            var add = new RectangleF(r.X, y, Theme.F(150), Theme.F(30));
            Theme.FillRound(g, Theme.Alpha(Theme.Accent, Hover == "add" ? 255 : 215), add, Theme.F(7));
            Label(g, "＋  NEUE REGEL", add, Color.White, 9.5f, true, Theme.Center);
            _zones.Add(new KeyValuePair<RectangleF, string>(add, "add"));
            Label(g, "Klick auf WENN oder DANN zum Ändern · ▶ einmal ausprobieren · Schalter links: Regel an/aus", new RectangleF(add.Right + Theme.F(14), y, r.Right - add.Right - Theme.F(14), Theme.F(30)), Theme.TextDim, 8.5f);
            y += Theme.F(40);
            _listR = new RectangleF(r.X, y, r.Width, r.Bottom - y);
            using (var b = Theme.Solid580(Theme.Alpha(Theme.Well, 160))) Theme.FillRound(g, b, _listR, Theme.F(6));
            if (rules.Count == 0)
            {
                Label(g, "Noch keine Regeln.", new RectangleF(_listR.X, _listR.Y + Theme.F(34), _listR.Width, Theme.F(22)), Theme.Text, 11f, true, Theme.Center);
                Label(g, "„＋ NEUE REGEL“ klicken – z. B. „Wenn Discord startet, dann SPIEL auf −20 dB, danach wieder wie vorher“.", new RectangleF(_listR.X, _listR.Y + Theme.F(58), _listR.Width, Theme.F(20)), Theme.TextDim, 9f, false, Theme.Center);
                _contentH = 0;
                return;
            }
            var clip = g.Clip;
            g.SetClip(_listR);
            float ry = _listR.Y + Theme.F(6) - _scroll, total = 0;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                int extra = rule.More?.Count ?? 0;
                float rowH = Theme.F(74) + extra * Theme.F(34);
                var row = new RectangleF(_listR.X + Theme.F(6), ry, _listR.Width - Theme.F(12), rowH - Theme.F(6));
                ry += rowH;
                total += rowH;
                bool dim = rule.Off;
                Theme.FillRound(g, Theme.Alpha(Theme.PanelTop, 200), row, Theme.F(8));
                var tr = new RectangleF(row.X + Theme.F(12), row.Y + Theme.F(12), Theme.F(38), Theme.F(20));
                SettingsView.DrawToggle(g, tr, !rule.Off, rule.Ready, Hover == "on:" + i);
                _zones.Add(new KeyValuePair<RectangleF, string>(RectangleF.Inflate(tr, Theme.F(4), Theme.F(4)), "on:" + i));
                float x0 = tr.Right + Theme.F(12), right = row.Right - Theme.F(78), half = (right - x0 - Theme.F(10)) / 2f;
                var wr = new RectangleF(x0, row.Y + Theme.F(8), half, Theme.F(28));
                var dr = new RectangleF(wr.Right + Theme.F(10), wr.Y, half, wr.Height);
                Chip(g, wr, "w:" + i, "WENN", rule.When < 0 ? "… wählen" : _m.WhenText500(rule).Substring(5), rule.When < 0, dim);
                var acts = MixerForm.Acts510(rule);
                Chip(g, dr, "d:" + i, "DANN", rule.Do < 0 ? "… wählen" : _m.ActText510(acts[0]), rule.Do < 0, dim);
                for (int k = 0; k < extra; k++)   // 5.1: weitere Aktionen
                {
                    var mr = new RectangleF(dr.X, dr.Bottom + Theme.F(6) + k * Theme.F(34), dr.Width, dr.Height);
                    var ak = rule.More[k];
                    Chip(g, mr, "m:" + i + ":" + k, "UND", ak.Do < 0 ? "… wählen" : _m.ActText510(ak), ak.Do < 0, dim);
                }
                float ly = wr.Bottom + Theme.F(7) + extra * Theme.F(34);
                // 5.1: nur wenn …, Uebergang, + UND
                float cx = x0 + Theme.F(240);
                if (rule.Ready)
                {
                    var orr = new RectangleF(cx, ly, Theme.F(200), Theme.F(20));
                    bool ho = Hover == "o:" + i;
                    Theme.FillRound(g, rule.Only != Rule500.OAlways ? Theme.Alpha(Theme.Accent, ho ? 90 : 55) : Theme.Alpha(Theme.Text, ho ? 36 : 16), orr, Theme.F(10));
                    Label(g, (rule.Only == Rule500.OAlways ? "nur wenn … (immer)" : MixerForm.OnlyText510(rule)) + "  ▾", orr, Theme.Alpha(Theme.Text, dim ? 120 : 230), 8.5f, rule.Only != Rule500.OAlways, Theme.Center);
                    _zones.Add(new KeyValuePair<RectangleF, string>(orr, "o:" + i));
                    cx = orr.Right + Theme.F(8);
                    if (MixerForm.HasVolAct510(rule))
                    {
                        var fr = new RectangleF(cx, ly, Theme.F(150), Theme.F(20));
                        bool hf = Hover == "f:" + i;
                        Theme.FillRound(g, rule.Fade > 0 ? Theme.Alpha(Theme.Accent, hf ? 90 : 55) : Theme.Alpha(Theme.Text, hf ? 36 : 16), fr, Theme.F(10));
                        Label(g, (rule.Fade > 0 ? "langsam: " + (rule.Fade >= 60 ? rule.Fade / 60 + " min" : rule.Fade + " s") : "Übergang: sofort") + "  ▾", fr, Theme.Alpha(Theme.Text, dim ? 120 : 230), 8.5f, rule.Fade > 0, Theme.Center);
                        _zones.Add(new KeyValuePair<RectangleF, string>(fr, "f:" + i));
                    }
                    if (extra < 4)
                    {
                        var ur = new RectangleF(dr.Right - Theme.F(90), ly, Theme.F(90), Theme.F(20));
                        Theme.FillRound(g, Theme.Alpha(Theme.Text, Hover == "u:" + i ? 40 : 18), ur, Theme.F(10));
                        Label(g, "＋ UND …", ur, Theme.Alpha(Theme.AccentText, dim ? 120 : 255), 8.5f, true, Theme.Center);
                        _zones.Add(new KeyValuePair<RectangleF, string>(ur, "u:" + i));
                    }
                }
                // unten: danach zurueck
                if (rule.HasEnd && rule.Do != Rule500.DHint)
                {
                    var br = new RectangleF(x0, ly, Theme.F(230), Theme.F(20));
                    bool hb = Hover == "b:" + i;
                    Theme.FillRound(g, rule.Back ? Theme.Alpha(Theme.LedGreen, hb ? 90 : 60) : Theme.Alpha(Theme.Text, hb ? 36 : 16), br, Theme.F(10));
                    Label(g, (rule.Back ? "✓  " : "") + (rule.When == Rule500.WManual ? "nochmal drücken: wie vorher" : "danach wieder wie vorher"), br, Theme.Alpha(rule.Back ? Theme.Lighten(Theme.LedGreen, 0.4f) : Theme.TextDim, dim ? 120 : 255), 8.5f, rule.Back, Theme.Center);
                    _zones.Add(new KeyValuePair<RectangleF, string>(br, "b:" + i));
                }
                else if (rule.Ready)
                    Label(g, rule.When == Rule500.WTime ? "einmal pro Tag" : rule.When == Rule500.WScene ? "jedes Mal, wenn die Szene geladen wird" : rule.When == Rule500.WAppEnd ? "beim Beenden" : "",
                        new RectangleF(x0 + Theme.F(4), ly, Theme.F(230), Theme.F(20)), Theme.TextFaint, 8.5f);
                var tb = new RectangleF(row.Right - Theme.F(70), row.Y + Theme.F(8), Theme.F(30), Theme.F(28));
                var xb = new RectangleF(row.Right - Theme.F(36), tb.Y, Theme.F(28), Theme.F(28));
                if (rule.Ready)
                {
                    Theme.FillRound(g, Theme.Alpha(Theme.LedGreen, Hover == "t:" + i ? 110 : 50), tb, Theme.F(6));
                    Label(g, "▶", tb, Color.White, 10f, true, Theme.Center);
                    _zones.Add(new KeyValuePair<RectangleF, string>(tb, "t:" + i));
                }
                Theme.FillRound(g, Theme.Alpha(Theme.MuteRed, Hover == "x:" + i ? 140 : 40), xb, Theme.F(6));
                Label(g, "✕", xb, Color.White, 10f, true, Theme.Center);
                _zones.Add(new KeyValuePair<RectangleF, string>(xb, "x:" + i));
            }
            g.Clip = clip;
            _contentH = total + Theme.F(10);
            if (_scroll > Math.Max(0f, _contentH - _listR.Height)) { _scroll = Math.Max(0f, _contentH - _listR.Height); Invalidate(); }
            if (_contentH > _listR.Height)
            {
                float th = Math.Max(Theme.F(30), _listR.Height * _listR.Height / _contentH);
                float ty = _listR.Y + (_listR.Height - th) * (_scroll / Math.Max(1f, _contentH - _listR.Height));
                Theme.FillRound(g, Theme.Alpha(Theme.TextDim, 90), new RectangleF(_listR.Right - Theme.F(6), ty + Theme.F(2), Theme.F(4), th - Theme.F(4)), Theme.F(2));
            }
        }
    }
}

namespace Mischpult.UI
{
    /// <summary>5.0 – kurze Tour nach dem Update: Seite fuer Seite die Neuheiten, jede mit Schalter zum gleich Einschalten.</summary>
    internal sealed class TourWindow500 : PultWin
    {
        internal sealed class Page
        {
            public string Glyph, Title, Text, Toggle, Extra;
            public Func<bool> Get;
            public Action<bool> Set;
            public Action ExtraClick;
        }

        private readonly List<Page> _pages;
        private int _i;
        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        public event Action Finished;

        public TourWindow500(List<Page> pages, int start = 0) : base("Mischpult 5.0 – Tour", 680, 430) { _pages = pages; _i = Math.Max(0, Math.Min(pages.Count - 1, start)); }

        protected override string ContentZone(Point p) { foreach (var z in _zones) if (z.Key.Contains(p)) return z.Value; return null; }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Enter) { Go(1); e.Handled = true; return; }
            if (e.KeyCode == Keys.Left) { Go(-1); e.Handled = true; return; }
            base.OnKeyDown(e);
        }

        private void Go(int d)
        {
            if (_i + d >= _pages.Count) { Finished?.Invoke(); Close(); return; }
            _i = Math.Max(0, _i + d);
            Invalidate();
        }

        protected override bool ContentDown(MouseEventArgs e)
        {
            string z = ContentZone(e.Location);
            if (z == null || e.Button != MouseButtons.Left) return false;
            var pg = _pages[_i];
            switch (z)
            {
                case "next": Go(1); break;
                case "back": Go(-1); break;
                case "skip": Close(); break;
                case "tg": try { pg.Set?.Invoke(!(pg.Get?.Invoke() ?? false)); } catch { } break;
                case "extra": try { pg.ExtraClick?.Invoke(); } catch { } break;
                default: if (z.StartsWith("dot") && int.TryParse(z.Substring(3), out int d)) { _i = d; } break;
            }
            Invalidate();
            return true;
        }

        private void Btn(Graphics g, RectangleF r, string id, string text, bool accent)
        {
            bool hov = Hover == id;
            Theme.FillRound(g, accent ? Theme.Alpha(Theme.Accent, hov ? 255 : 215) : Theme.Alpha(Theme.Text, hov ? 48 : 24), r, Theme.F(7));
            Label(g, text, r, accent ? Color.White : Theme.Text, 9.5f, true, Theme.Center);
            _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            var pg = _pages[_i];
            var art = new RectangleF(r.X + Theme.F(8), r.Y + Theme.F(14), Theme.F(190), Theme.F(250));
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(art.X, art.Y - 1, art.Width, art.Height + 2), Color.FromArgb(0x20, 0x30, 0x4d), Color.FromArgb(0x10, 0x16, 0x26), System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                Theme.FillRound(g, b, art, Theme.F(14));
            Art(g, art, pg.Glyph);
            float x = art.Right + Theme.F(26), w = r.Right - x - Theme.F(8), y = r.Y + Theme.F(16);
            Label(g, (_i + 1) + " / " + _pages.Count, new RectangleF(x, y, w, Theme.F(16)), Theme.TextFaint, 8.5f, true);
            y += Theme.F(20);
            using (var b = Theme.Solid580(Theme.Text)) Theme.Str(g, pg.Title, Theme.Ui(17f, FontStyle.Bold), b, new RectangleF(x, y, w, Theme.F(56)), Theme.Wrap);
            y += g.MeasureString(pg.Title, Theme.Ui(17f, FontStyle.Bold), (int)w).Height + Theme.F(6);
            float th = g.MeasureString(pg.Text, Theme.Ui(10.5f), (int)w).Height;
            using (var b = Theme.Solid580(Theme.TextDim)) Theme.Str(g, pg.Text, Theme.Ui(10.5f), b, new RectangleF(x, y, w, th + 4), Theme.Wrap);
            y += th + Theme.F(16);
            if (pg.Toggle != null && pg.Get != null)
            {
                var row = new RectangleF(x, y, w, Theme.F(40));
                Theme.FillRound(g, Theme.Alpha(Theme.Text, Hover == "tg" ? 30 : 16), row, Theme.F(8));
                Label(g, pg.Toggle, new RectangleF(row.X + Theme.F(14), row.Y, row.Width - Theme.F(80), row.Height), Theme.Text, 10.5f, true);
                bool on = false; try { on = pg.Get(); } catch { }
                SettingsView.DrawToggle(g, new RectangleF(row.Right - Theme.F(54), row.Y + Theme.F(10), Theme.F(40), Theme.F(20)), on, true, Hover == "tg");
                _zones.Add(new KeyValuePair<RectangleF, string>(row, "tg"));
                y += Theme.F(50);
            }
            if (pg.Extra != null) Btn(g, new RectangleF(x, y, Math.Min(w, Theme.F(14) + pg.Extra.Length * Theme.F(7.4f)), Theme.F(30)), "extra", pg.Extra, false);
            // unten: Punkte und Knoepfe
            float by = r.Bottom - Theme.F(38);
            for (int k = 0; k < _pages.Count; k++)
            {
                var dr = new RectangleF(r.X + Theme.F(12) + k * Theme.F(18), by + Theme.F(11), Theme.F(10), Theme.F(10));
                using (var b = Theme.Solid580(k == _i ? Theme.Accent : Theme.Alpha(Theme.Text, 60))) g.FillEllipse(b, dr);
                _zones.Add(new KeyValuePair<RectangleF, string>(RectangleF.Inflate(dr, Theme.F(4), Theme.F(6)), "dot" + k));
            }
            bool last = _i == _pages.Count - 1;
            Btn(g, new RectangleF(r.Right - Theme.F(130), by, Theme.F(122), Theme.F(32)), "next", last ? "Fertig" : "Weiter  →", true);
            if (_i > 0) Btn(g, new RectangleF(r.Right - Theme.F(240), by, Theme.F(100), Theme.F(32)), "back", "←  Zurück", false);
            if (!last) Btn(g, new RectangleF(r.Right - Theme.F(370), by, Theme.F(120), Theme.F(32)), "skip", "Überspringen", false);
        }

        /// <summary>Kleine Zeichnung pro Seite.</summary>
        private static void Art(Graphics g, RectangleF a, string kind)
        {
            float cx = a.X + a.Width / 2f, cy = a.Y + a.Height / 2f, s = Theme.F(1);
            var white = Color.FromArgb(235, 240, 246);
            var org = Theme.DigitalOrange;
            using (var pen = new Pen(white, 6 * s) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round, LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
            using (var wb = Theme.Solid580(white))
            using (var ob = Theme.Solid580(org))
            using (var cb = Theme.Solid580(Theme.DigitalCyan))
            {
                switch (kind)
                {
                    case "studio":
                        for (int k = 0; k < 4; k++)
                        {
                            float x = a.X + 22 * s + k * 26 * s;
                            using (var tb = Theme.Solid580(Color.FromArgb(40, 255, 255, 255))) g.FillRectangle(tb, x, a.Y + 40 * s, 18 * s, 170 * s);
                            g.FillRectangle(wb, x - 2 * s, a.Y + (80 + (k * 37) % 90) * s, 22 * s, 12 * s);
                            g.FillRectangle(new SolidBrush(k == 1 ? Color.FromArgb(0xff, 0x5a, 0x4f) : k == 2 ? Color.FromArgb(0x3d, 0xdc, 0x84) : Color.FromArgb(0x4a, 0xa3, 0xff)), x, a.Y + 34 * s, 18 * s, 4 * s);
                        }
                        for (int k = 0; k < 5; k++)
                            Theme.FillRound(g, k == 1 ? org : Theme.DigitalBlueTop, new RectangleF(a.Right - 66 * s, a.Y + 40 * s + k * 34 * s, 48 * s, 26 * s), 4 * s);
                        break;
                    case "undo":
                        g.DrawArc(pen, cx - 44 * s, cy - 40 * s, 88 * s, 80 * s, 200, 250);
                        g.FillPolygon(ob, new[] { new PointF(cx - 64 * s, cy - 30 * s), new PointF(cx - 30 * s, cy - 44 * s), new PointF(cx - 40 * s, cy - 6 * s) });
                        break;
                    case "live":
                        g.FillEllipse(ob, cx - 12 * s, cy - 12 * s, 24 * s, 24 * s);
                        for (int k = 1; k <= 3; k++)
                        {
                            float rr = 22 * s + k * 20 * s;
                            using (var p2 = Theme.Pen580(Color.FromArgb(255 - k * 50, white), 5 * s)) { g.DrawArc(p2, cx - rr, cy - rr, rr * 2, rr * 2, -50, 100); g.DrawArc(p2, cx - rr, cy - rr, rr * 2, rr * 2, 130, 100); }
                        }
                        break;
                    case "api":
                        g.DrawLines(pen, new[] { new PointF(cx - 30 * s, cy - 40 * s), new PointF(cx - 62 * s, cy), new PointF(cx - 30 * s, cy + 40 * s) });
                        g.DrawLines(pen, new[] { new PointF(cx + 30 * s, cy - 40 * s), new PointF(cx + 62 * s, cy), new PointF(cx + 30 * s, cy + 40 * s) });
                        using (var p2 = new Pen(org, 6 * s) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round }) g.DrawLine(p2, cx + 12 * s, cy - 46 * s, cx - 12 * s, cy + 46 * s);
                        break;
                    case "rules":
                        Theme.FillRound(g, Theme.DigitalBlueTop, new RectangleF(a.X + 18 * s, cy - 62 * s, a.Width - 36 * s, 40 * s), 8 * s);
                        Theme.FillRound(g, org, new RectangleF(a.X + 18 * s, cy + 22 * s, a.Width - 36 * s, 40 * s), 8 * s);
                        Theme.Str(g, "WENN …", Theme.Ui(12f, FontStyle.Bold), wb, new RectangleF(a.X + 18 * s, cy - 62 * s, a.Width - 36 * s, 40 * s), Theme.Center);
                        Theme.Str(g, "DANN …", Theme.Ui(12f, FontStyle.Bold), wb, new RectangleF(a.X + 18 * s, cy + 22 * s, a.Width - 36 * s, 40 * s), Theme.Center);
                        g.DrawLine(pen, cx, cy - 18 * s, cx, cy + 10 * s);
                        g.FillPolygon(wb, new[] { new PointF(cx - 10 * s, cy + 6 * s), new PointF(cx + 10 * s, cy + 6 * s), new PointF(cx, cy + 18 * s) });
                        break;
                    case "deck":
                        for (int k = 0; k < 6; k++)
                        {
                            var kr = new RectangleF(cx - 75 * s + (k % 3) * 52 * s, cy - 50 * s + (k / 3) * 52 * s, 44 * s, 44 * s);
                            Theme.FillRound(g, k == 0 ? Color.FromArgb(0x33, 0x38, 0x3f) : k == 1 ? Color.FromArgb(0xd9, 0x3b, 0x3b) : Color.FromArgb(0x26, 0x2a, 0x30), kr, 8 * s);
                            string t = new[] { "◂", "M", "−", "+", "S", "0" }[k];
                            Theme.Str(g, t, Theme.Ui(13f, FontStyle.Bold), wb, kr, Theme.Center);
                        }
                        break;
                    case "done":
                        g.DrawLines(pen, new[] { new PointF(cx - 44 * s, cy), new PointF(cx - 12 * s, cy + 32 * s), new PointF(cx + 48 * s, cy - 36 * s) });
                        break;
                    default:   // Willkommen: drei Fader
                        foreach (var f in new[] { new { X = -46f, Y = 20f, C = Color.FromArgb(0xff, 0x5a, 0x4f) }, new { X = 0f, Y = -30f, C = Color.FromArgb(0x3d, 0xdc, 0x84) }, new { X = 46f, Y = 34f, C = org } })
                        {
                            using (var tb = Theme.Solid580(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(tb, cx + f.X * s - 4 * s, cy - 80 * s, 8 * s, 160 * s);
                            using (var fb = Theme.Solid580(f.C)) g.FillRectangle(fb, cx + f.X * s - 4 * s, cy + f.Y * s, 8 * s, (80 - f.Y) * s);
                            Theme.FillRound(g, white, new RectangleF(cx + f.X * s - 18 * s, cy + f.Y * s - 12 * s, 36 * s, 24 * s), 5 * s);
                        }
                        Theme.Str(g, "5.0", Theme.Ui(22f, FontStyle.Bold), cb, new RectangleF(a.X, a.Bottom - 40 * s, a.Width, 30 * s), Theme.Center);
                        break;
                }
            }
        }
    }
}
