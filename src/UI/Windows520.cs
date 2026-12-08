using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.2: fertige Ducking-Vorlagen fuer Einsteiger – Karten mit Namen, Erklaerung, „bei dir: CHAT → MUSIK“ und Uebernehmen.
    /// Aus dem Ducking-Fenster heraus (Auswahl-Modus) wird nur ausgewaehlt; das Ducking-Fenster uebernimmt mit OK.
    /// </summary>
    internal sealed class DuckStartWindow520 : PultWin
    {
        private readonly MixerSettings _s;
        private readonly Func<string, ChannelConfig> _chan;
        private readonly bool _pick;
        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        private string _down;

        /// <summary>Uebernehmen (nicht im Auswahl-Modus).</summary>
        public Action<DuckStarterPlan> ApplyPlan;
        /// <summary>Gedrueckt halten = anhoeren.</summary>
        public Action<bool> Preview;
        /// <summary>„Alles selbst einstellen“.</summary>
        public Action Custom;
        /// <summary>Vorherige Einstellung zurueck (null = gibt es nicht).</summary>
        public Func<bool> CanUndo;
        public Action Undo;
        /// <summary>Auswahl-Modus: die gewaehlte Vorlage.</summary>
        public DuckPreset Picked { get; private set; }

        public DuckStartWindow520(MixerSettings s, Func<string, ChannelConfig> chan, bool pick)
            : base("Ducking-Vorlagen", 860, 652)
        {
            _s = s; _chan = chan; _pick = pick;
        }

        protected override string ContentZone(Point p)
        {
            foreach (var z in _zones) if (z.Key.Contains(p)) return z.Value;
            return null;
        }

        protected override bool ContentDown(MouseEventArgs e)
        {
            string z = ContentZone(e.Location);
            if (z == null || e.Button != MouseButtons.Left) return false;
            if (z.StartsWith("pv:")) { _down = z; Preview?.Invoke(true); Invalidate(); return true; }
            if (z.StartsWith("ap:") && int.TryParse(z.Substring(3), out int i) && i >= 0 && i < MixerSettings.DuckStarters.Length)
            {
                var plan = _s.PlanStarter(MixerSettings.DuckStarters[i]);
                if (!plan.Ok) return true;
                if (_pick) { Picked = plan.Preset; DialogResult = DialogResult.OK; Close(); return true; }
                ApplyPlan?.Invoke(plan);
                Invalidate();
                return true;
            }
            switch (z)
            {
                case "custom":
                    if (_pick) { DialogResult = DialogResult.Cancel; Close(); }
                    else { var c = Custom; Close(); c?.Invoke(); }
                    break;
                case "undo": Undo?.Invoke(); Invalidate(); break;
                case "close": DialogResult = DialogResult.Cancel; Close(); break;
            }
            return true;
        }

        protected override void ContentUp(MouseEventArgs e) => StopPreview();
        protected override void OnMouseLeave(EventArgs e) { StopPreview(); base.OnMouseLeave(e); }
        protected override void OnDeactivate(EventArgs e) { StopPreview(); base.OnDeactivate(e); }
        protected override void OnFormClosed(FormClosedEventArgs e) { StopPreview(); base.OnFormClosed(e); }

        private void StopPreview()
        {
            if (_down == null) return;
            _down = null;
            Preview?.Invoke(false);
            Invalidate();
        }

        // ================================================================ Zeichnen

        private void Btn(Graphics g, RectangleF r, string id, string text, bool accent, bool enabled = true)
        {
            bool hov = enabled && Hover == id, down = _down == id;
            Color bg = !enabled ? Theme.Alpha(Theme.Text, 12)
                : down ? Theme.LedGreen
                : accent ? Theme.Alpha(Theme.Accent, hov ? 255 : 215)
                : Theme.Alpha(Theme.Text, hov ? 48 : 24);
            Theme.FillRound(g, bg, r, Theme.F(7));
            Label(g, text, r, !enabled ? Theme.TextFaint : accent || down ? Color.White : Theme.Text, 9.5f, true, Theme.Center);
            if (enabled) _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        /// <summary>1 (etwas) … 5 (fast stumm).</summary>
        internal static int Strength(float db) => db >= -7f ? 1 : db >= -11f ? 2 : db >= -16f ? 3 : db >= -22f ? 4 : 5;
        internal static string StrengthWord(float db) => new[] { "etwas leiser", "deutlich leiser", "viel leiser", "sehr viel leiser", "fast stumm" }[Strength(db) - 1];

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            string intro = _pick
                ? "Such dir aus, wofür du das Pult benutzt – die Vorlage wird ins Ducking-Fenster geladen. Mit OK übernimmst du sie, danach kannst du noch alles anpassen."
                : "Ducking macht Musik & Co. automatisch leiser, solange jemand spricht. Such dir aus, wofür du das Pult benutzt – Mischpult stellt es für deine Kanäle passend ein. Danach kannst du alles noch anpassen.";
            using (var b = new SolidBrush(Theme.TextDim)) Theme.Str(g, intro, Theme.Ui(10.5f), b, new RectangleF(r.X + Theme.F(4), r.Y + Theme.F(4), r.Width - Theme.F(8), Theme.F(42)), Theme.Wrap);

            var cur = _s.CurrentStarter();
            float gap = Theme.F(10), cw = (r.Width - gap) / 2f, ch = Theme.F(120), y0 = r.Y + Theme.F(52);
            var all = MixerSettings.DuckStarters;
            for (int i = 0; i <= all.Length; i++)
            {
                var cr = new RectangleF(r.X + (i % 2) * (cw + gap), y0 + (i / 2) * (ch + gap), cw, ch);
                if (i < all.Length) Card(g, cr, i, all[i], all[i] == cur);
                else CustomCard(g, cr);
            }

            // unten: Hinweis und Knoepfe
            float by = r.Bottom - Theme.F(32);
            float bx = r.Right - Theme.F(120);
            Btn(g, new RectangleF(bx, by, Theme.F(120), Theme.F(30)), "close", _pick ? "Abbrechen" : "Schließen", false);
            if (!_pick && CanUndo != null && CanUndo())
            {
                bx -= Theme.F(170);
                Btn(g, new RectangleF(bx, by, Theme.F(160), Theme.F(30)), "undo", "↶  Wie vorher", false);
            }
            Label(g, "Mischpult erkennt deine Kanäle am Namen (CHAT, MUSIK, SPIEL, BROWSER) und an den Apps darin (Discord, Spotify, Chrome …).",
                new RectangleF(r.X + Theme.F(4), by - Theme.F(2), bx - r.X - Theme.F(16), Theme.F(34)), Theme.TextFaint, 9f, false, Theme.Wrap);
        }

        private void Card(Graphics g, RectangleF cr, int i, DuckStarter st, bool active)
        {
            var plan = _s.PlanStarter(st);
            bool hov = Hover != null && Hover.EndsWith(":" + i);
            Theme.FillRound(g, Theme.Alpha(Theme.Text, hov ? 22 : 13), cr, Theme.F(10));
            if (active) Theme.StrokeRound(g, Theme.Alpha(Theme.LedGreen, 200), Theme.F(1.6f), RectangleF.Inflate(cr, -0.8f, -0.8f), Theme.F(10));

            var ir = new RectangleF(cr.X + Theme.F(12), cr.Y + Theme.F(12), Theme.F(40), Theme.F(40));
            Theme.FillRound(g, active ? Theme.Alpha(Theme.LedGreen, 60) : Theme.Alpha(Theme.Accent, 38), ir, Theme.F(10));
            Glyph(g, ir, st.Glyph, active ? Theme.OkText : Theme.Accent);

            float x = cr.X + Theme.F(64), w = cr.Right - x - Theme.F(12);
            float badge = 0f;
            if (active)
            {
                badge = Theme.F(70);
                var br = new RectangleF(cr.Right - Theme.F(12) - badge, cr.Y + Theme.F(11), badge, Theme.F(20));
                Theme.FillRound(g, Theme.Alpha(Theme.LedGreen, 50), br, Theme.F(10));
                Label(g, "✓ AKTIV", br, Theme.OkText, 8.5f, true, Theme.Center);
            }
            Label(g, st.Name, new RectangleF(x, cr.Y + Theme.F(9), w - badge - Theme.F(6), Theme.F(24)), Theme.Text, 12f, true);
            using (var b = new SolidBrush(Theme.TextDim)) Theme.Str(g, st.Short, Theme.Ui(9.5f), b, new RectangleF(x, cr.Y + Theme.F(32), w, Theme.F(36)), Theme.Wrap);

            // bei dir: CHAT → MUSIK, SPIEL
            float cy = cr.Y + Theme.F(65), cx = x;
            if (plan.Ok)
            {
                Label(g, "BEI DIR", new RectangleF(cx, cy, Theme.F(48), Theme.F(18)), Theme.TextFaint, 8f, true);
                cx += Theme.F(50);
                float lim = cr.Right - Theme.F(12);
                foreach (var t in plan.Triggers) cx = Chip(g, t, cx, cy, lim);
                if (cx < lim - Theme.F(20)) { Label(g, "→", new RectangleF(cx, cy - Theme.F(1), Theme.F(20), Theme.F(18)), Theme.TextDim, 10f, true, Theme.Center); cx += Theme.F(20); }
                for (int k = 0; k < plan.Targets.Count; k++)   // 5.3: passt ein Kanal nicht mehr, steht „+N“ da
                {
                    float need = g.MeasureString(ChipName(plan.Targets[k]), Theme.Ui(8.5f, FontStyle.Bold)).Width + Theme.F(8) + (k < plan.Targets.Count - 1 ? Theme.F(34) : 0f);
                    if (cx + need > lim) { SceneStartWindow530.More(g, plan.Targets.Count - k, cx, cy); break; }
                    cx = Chip(g, plan.Targets[k], cx, cy, lim);
                }
            }
            else
            {
                string miss = plan.Triggers.Count == 0 ? (plan.Missing.FirstOrDefault() ?? "Chat") : string.Join(", ", plan.Missing);
                Label(g, "Dafür fehlt bei dir ein Kanal für " + miss + ".", new RectangleF(cx, cy, w, Theme.F(18)), Theme.WarnText, 9f, true);
            }

            // Staerke und Knopf
            float by = cr.Bottom - Theme.F(30);
            int n = Strength(st.Amount);
            for (int k = 0; k < 5; k++)
            {
                float bh = Theme.F(5 + k * 3);
                var bar = new RectangleF(x + k * Theme.F(7), by + Theme.F(20) - bh, Theme.F(5), bh);
                using (var b = new SolidBrush(k < n ? Theme.Accent : Theme.Alpha(Theme.Text, 40))) g.FillRectangle(b, bar);
            }
            string info = StrengthWord(st.Amount) + " (" + ((int)Math.Round(st.Amount)).ToString(CultureInfo.InvariantCulture).Replace("-", "−") + " dB)";
            if (plan.Ok && plan.Missing.Count > 0) info += " · ohne " + string.Join(", ", plan.Missing);
            float bw = Theme.F(active && !_pick ? 136 : 112);
            Label(g, info, new RectangleF(x + Theme.F(42), by + Theme.F(5), cr.Right - Theme.F(24) - bw - x - Theme.F(42), Theme.F(18)),
                plan.Ok && plan.Missing.Count > 0 ? Theme.WarnText : Theme.TextDim, 9f);
            var btn = new RectangleF(cr.Right - Theme.F(12) - bw, by - Theme.F(2), bw, Theme.F(26));
            if (!plan.Ok) Btn(g, btn, "ap:" + i, "Geht nicht", false, false);
            else if (_pick) Btn(g, btn, "ap:" + i, "Auswählen", true);
            else if (active) Btn(g, btn, "pv:" + i, _down == "pv:" + i ? "… so klingt's" : "Halten = anhören", false);
            else Btn(g, btn, "ap:" + i, "Übernehmen", true);
        }

        private void CustomCard(Graphics g, RectangleF cr)
        {
            bool hov = Hover == "custom";
            using (var pen = new Pen(Theme.Alpha(Theme.Text, hov ? 70 : 40), Theme.F(1.2f)) { DashStyle = DashStyle.Dash })
            using (var path = Theme.Round(RectangleF.Inflate(cr, -0.6f, -0.6f), Theme.F(10))) g.DrawPath(pen, path);
            var ir = new RectangleF(cr.X + Theme.F(12), cr.Y + Theme.F(12), Theme.F(40), Theme.F(40));
            Theme.FillRound(g, Theme.Alpha(Theme.Text, 20), ir, Theme.F(10));
            Glyph(g, ir, "custom", Theme.TextDim);
            float x = cr.X + Theme.F(64), w = cr.Right - x - Theme.F(12);
            Label(g, _pick ? "Lieber selbst einstellen" : "Alles selbst einstellen", new RectangleF(x, cr.Y + Theme.F(9), w, Theme.F(24)), Theme.Text, 12f, true);
            using (var b = new SolidBrush(Theme.TextDim))
                Theme.Str(g, "Auslöser, Kanäle, wie viel leiser und wie schnell – alles im Ducking-Fenster. Eigene Einstellungen speicherst du per Rechtsklick auf DUCKING als Vorlage mit Namen.",
                    Theme.Ui(9.5f), b, new RectangleF(x, cr.Y + Theme.F(32), w, Theme.F(52)), Theme.Wrap);
            float bw = Theme.F(112);
            Btn(g, new RectangleF(cr.Right - Theme.F(12) - bw, cr.Bottom - Theme.F(32), bw, Theme.F(26)), "custom", _pick ? "Zurück" : "Einstellen …", false);
        }

        private string ChipName(string id) => id == MixerSettings.DuckMicId ? "MIKRO" : _chan(id)?.Name ?? "?";

        private float Chip(Graphics g, string id, float x, float y, float lim)
        {
            if (x >= lim - Theme.F(24)) return x;
            string name; Color c;
            if (id == MixerSettings.DuckMicId) { name = "MIKRO"; c = Color.FromArgb(0xff, 0x6b, 0x6b); }
            else { var ch = _chan(id); name = ch?.Name ?? "?"; c = ch != null ? Color.FromArgb(255, Color.FromArgb(ch.Color)) : Theme.TextDim; }
            var f = Theme.Ui(8.5f, FontStyle.Bold);
            float tw = g.MeasureString(name, f).Width + Theme.F(8);
            float w = Math.Min(tw, lim - x);
            var r = new RectangleF(x, y, w, Theme.F(18));
            Theme.FillRound(g, Theme.Alpha(c, 55), r, Theme.F(5));
            Theme.StrokeRound(g, Theme.Alpha(c, 150), Theme.F(1), r, Theme.F(5));
            using (var b = new SolidBrush(Theme.Text)) Theme.Str(g, name, f, b, r, Theme.Center);
            return x + w + Theme.F(5);
        }

        /// <summary>Kleine Zeichnung pro Vorlage.</summary>
        internal static void Glyph(Graphics g, RectangleF a, string kind, Color c)
        {
            float cx = a.X + a.Width / 2f, cy = a.Y + a.Height / 2f, s = a.Width / 40f;
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(c, 2.4f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var b = new SolidBrush(c))
            {
                switch (kind)
                {
                    case "chat":
                    {
                        var r = new RectangleF(cx - 12 * s, cy - 10 * s, 24 * s, 16 * s);
                        using (var p = Theme.Round(r, 5 * s)) g.DrawPath(pen, p);
                        g.DrawLines(pen, new[] { new PointF(cx - 6 * s, cy + 6 * s), new PointF(cx - 8 * s, cy + 12 * s), new PointF(cx, cy + 6 * s) });
                        for (int k = -1; k <= 1; k++) g.FillEllipse(b, cx + k * 6 * s - 1.6f * s, cy - 2 * s - 1.6f * s, 3.2f * s, 3.2f * s);
                        break;
                    }
                    case "game":
                    {
                        var r = new RectangleF(cx - 14 * s, cy - 8 * s, 28 * s, 16 * s);
                        using (var p = Theme.Round(r, 7 * s)) g.DrawPath(pen, p);
                        g.DrawLine(pen, cx - 8 * s, cy - 3 * s, cx - 8 * s, cy + 3 * s);
                        g.DrawLine(pen, cx - 11 * s, cy, cx - 5 * s, cy);
                        g.FillEllipse(b, cx + 5 * s, cy - 4 * s, 3.4f * s, 3.4f * s);
                        g.FillEllipse(b, cx + 8.5f * s, cy + 0.5f * s, 3.4f * s, 3.4f * s);
                        break;
                    }
                    case "mic":
                    {
                        var r = new RectangleF(cx - 5 * s, cy - 14 * s, 10 * s, 17 * s);
                        using (var p = Theme.Round(r, 5 * s)) g.FillPath(b, p);
                        g.DrawArc(pen, cx - 9 * s, cy - 8 * s, 18 * s, 16 * s, 0, 180);
                        g.DrawLine(pen, cx, cy + 8 * s, cx, cy + 13 * s);
                        g.DrawLine(pen, cx - 5 * s, cy + 13 * s, cx + 5 * s, cy + 13 * s);
                        break;
                    }
                    case "call":
                    {
                        g.DrawArc(pen, cx - 12 * s, cy - 13 * s, 24 * s, 24 * s, 180, 180);
                        using (var p = Theme.Round(new RectangleF(cx - 14 * s, cy - 2 * s, 6 * s, 11 * s), 2.5f * s)) g.FillPath(b, p);
                        using (var p = Theme.Round(new RectangleF(cx + 8 * s, cy - 2 * s, 6 * s, 11 * s), 2.5f * s)) g.FillPath(b, p);
                        g.DrawArc(pen, cx - 11 * s, cy + 2 * s, 18 * s, 12 * s, 90, 80);
                        g.FillEllipse(b, cx - 3 * s, cy + 11 * s, 4 * s, 4 * s);
                        break;
                    }
                    case "film":
                    {
                        var r = new RectangleF(cx - 14 * s, cy - 10 * s, 28 * s, 20 * s);
                        using (var p = Theme.Round(r, 3 * s)) g.DrawPath(pen, p);
                        g.FillPolygon(b, new[] { new PointF(cx - 4 * s, cy - 6 * s), new PointF(cx + 6 * s, cy), new PointF(cx - 4 * s, cy + 6 * s) });
                        break;
                    }
                    case "soft":
                    {
                        var pts = new List<PointF>();
                        for (int k = 0; k <= 24; k++) { float t = k / 24f; pts.Add(new PointF(cx - 14 * s + t * 28 * s, cy + (float)Math.Sin(t * Math.PI * 3) * 4 * s)); }
                        g.DrawLines(pen, pts.ToArray());
                        using (var p2 = new Pen(Theme.Alpha(c, 110), 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawLine(p2, cx - 14 * s, cy + 11 * s, cx + 14 * s, cy + 11 * s);
                        break;
                    }
                    case "strong":
                    {
                        g.FillPolygon(b, new[] { new PointF(cx - 13 * s, cy - 5 * s), new PointF(cx - 7 * s, cy - 5 * s), new PointF(cx, cy - 11 * s), new PointF(cx, cy + 11 * s), new PointF(cx - 7 * s, cy + 5 * s), new PointF(cx - 13 * s, cy + 5 * s) });
                        g.DrawLine(pen, cx + 5 * s, cy - 5 * s, cx + 13 * s, cy + 5 * s);
                        g.DrawLine(pen, cx + 13 * s, cy - 5 * s, cx + 5 * s, cy + 5 * s);
                        break;
                    }
                    case "music":   // 5.3: Note
                    {
                        g.FillEllipse(b, cx - 11 * s, cy + 4 * s, 9 * s, 7 * s);
                        g.FillEllipse(b, cx + 3 * s, cy + 1 * s, 9 * s, 7 * s);
                        g.DrawLine(pen, cx - 3 * s, cy + 7 * s, cx - 3 * s, cy - 11 * s);
                        g.DrawLine(pen, cx + 11 * s, cy + 4 * s, cx + 11 * s, cy - 14 * s);
                        g.DrawLine(pen, cx - 3 * s, cy - 11 * s, cx + 11 * s, cy - 14 * s);
                        break;
                    }
                    case "moon":   // 5.3: Mondsichel und Sterne
                    {
                        using (var path = new GraphicsPath())
                        {
                            path.AddEllipse(cx - 12 * s, cy - 12 * s, 22 * s, 22 * s);
                            using (var cut = new GraphicsPath())
                            {
                                cut.AddEllipse(cx - 5 * s, cy - 16 * s, 22 * s, 22 * s);
                                var reg = new Region(path); reg.Exclude(cut);
                                g.FillRegion(b, reg); reg.Dispose();
                            }
                        }
                        g.FillEllipse(b, cx + 8 * s, cy + 5 * s, 3 * s, 3 * s);
                        g.FillEllipse(b, cx + 12 * s, cy - 2 * s, 2.4f * s, 2.4f * s);
                        break;
                    }
                    case "focus":   // 5.3: Zielscheibe
                        g.DrawEllipse(pen, cx - 13 * s, cy - 13 * s, 26 * s, 26 * s);
                        g.DrawEllipse(pen, cx - 7 * s, cy - 7 * s, 14 * s, 14 * s);
                        g.FillEllipse(b, cx - 2.5f * s, cy - 2.5f * s, 5 * s, 5 * s);
                        break;
                    default:   // custom: drei Regler
                        for (int k = -1; k <= 1; k++)
                        {
                            float x = cx + k * 9 * s;
                            g.DrawLine(pen, x, cy - 12 * s, x, cy + 12 * s);
                            float ky = cy + new[] { 4f, -6f, 7f }[k + 1] * s;
                            using (var p = Theme.Round(new RectangleF(x - 4 * s, ky - 3 * s, 8 * s, 6 * s), 2 * s)) g.FillPath(b, p);
                        }
                        break;
                }
            }
            g.SmoothingMode = sm;
        }
    }
}
