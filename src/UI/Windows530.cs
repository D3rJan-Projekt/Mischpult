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
    /// 5.3: fertige Szenen-Vorlagen – Karten mit Namen, Erklaerung und „bei dir: SPIEL 0 · CHAT −3 · MUSIK −18“.
    /// „Anlegen“ speichert die Szene (vom jetzigen Mix ausgehend, nur die Lautstaerken der erkannten Kanaele anders),
    /// danach „Laden“. Gibt es die Szene schon, heisst der Knopf „Ersetzen“.
    /// </summary>
    internal sealed class SceneStartWindow530 : PultWin
    {
        private readonly MixerSettings _s;
        private readonly Func<string, ChannelConfig> _chan;
        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        private readonly HashSet<string> _made = new HashSet<string>();

        /// <summary>Szene anlegen (true = geklappt).</summary>
        public Func<SceneStarterPlan, bool> Create;
        /// <summary>Angelegte Szene laden.</summary>
        public Action<string> Load;
        /// <summary>„Eigene Szene speichern …“.</summary>
        public Action Custom;

        public SceneStartWindow530(MixerSettings s, Func<string, ChannelConfig> chan)
            : base("Szenen-Vorlagen", 860, 652)
        {
            _s = s; _chan = chan;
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
            if ((z.StartsWith("mk:") || z.StartsWith("ld:")) && int.TryParse(z.Substring(3), out int i) && i >= 0 && i < MixerSettings.SceneStarters.Length)
            {
                var st = MixerSettings.SceneStarters[i];
                if (z.StartsWith("ld:")) { Load?.Invoke(st.Name); Invalidate(); return true; }
                var plan = _s.PlanScene(st);
                if (plan.Ok && Create != null && Create(plan)) _made.Add(st.Key);
                Invalidate();
                return true;
            }
            switch (z)
            {
                case "custom": { var c = Custom; Close(); c?.Invoke(); break; }
                case "close": Close(); break;
            }
            return true;
        }

        private void Btn(Graphics g, RectangleF r, string id, string text, bool accent, bool enabled = true)
        {
            bool hov = enabled && Hover == id;
            Color bg = !enabled ? Theme.Alpha(Theme.Text, 12)
                : accent ? Theme.Alpha(Theme.Accent, hov ? 255 : 215)
                : Theme.Alpha(Theme.Text, hov ? 48 : 24);
            Theme.FillRound(g, bg, r, Theme.F(7));
            Label(g, text, r, !enabled ? Theme.TextFaint : accent ? Color.White : Theme.Text, 9.5f, true, Theme.Center);
            if (enabled) _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        internal static string DbText(float db) =>
            float.IsNegativeInfinity(db) ? "stumm" : db >= -0.05f ? "0 dB" : ((int)Math.Round(db)).ToString(CultureInfo.InvariantCulture).Replace("-", "−") + " dB";

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            using (var b = new SolidBrush(Theme.TextDim))
                Theme.Str(g, "Eine Szene ist ein gespeicherter Mix, den du mit einem Klick lädst. Such dir aus, wofür du sie brauchst – Mischpult stellt die Lautstärken für deine Kanäle passend ein. Alles andere bleibt, wie es gerade ist.",
                    Theme.Ui(10.5f), b, new RectangleF(r.X + Theme.F(4), r.Y + Theme.F(4), r.Width - Theme.F(8), Theme.F(42)), Theme.Wrap);

            float gap = Theme.F(10), cw = (r.Width - gap) / 2f, ch = Theme.F(120), y0 = r.Y + Theme.F(52);
            var all = MixerSettings.SceneStarters;
            for (int i = 0; i <= all.Length; i++)
            {
                var cr = new RectangleF(r.X + (i % 2) * (cw + gap), y0 + (i / 2) * (ch + gap), cw, ch);
                if (i < all.Length) Card(g, cr, i, all[i]);
                else CustomCard(g, cr);
            }

            float by = r.Bottom - Theme.F(32);
            float bx = r.Right - Theme.F(120);
            Btn(g, new RectangleF(bx, by, Theme.F(120), Theme.F(30)), "close", "Schließen", false);
            Label(g, "Szenen findest du danach unter SZENEN (und rechts in der Studio-Leiste). Dort kannst du sie auch umbenennen, überschreiben oder löschen.",
                new RectangleF(r.X + Theme.F(4), by - Theme.F(2), bx - r.X - Theme.F(16), Theme.F(34)), Theme.TextFaint, 9f, false, Theme.Wrap);
        }

        private void Card(Graphics g, RectangleF cr, int i, SceneStarter st)
        {
            var plan = _s.PlanScene(st);
            bool exists = _s.SceneNamed(st.Name) != null, made = _made.Contains(st.Key);
            bool hov = Hover != null && Hover.EndsWith(":" + i);
            Theme.FillRound(g, Theme.Alpha(Theme.Text, hov ? 22 : 13), cr, Theme.F(10));
            if (made) Theme.StrokeRound(g, Theme.Alpha(Theme.LedGreen, 200), Theme.F(1.6f), RectangleF.Inflate(cr, -0.8f, -0.8f), Theme.F(10));

            var ir = new RectangleF(cr.X + Theme.F(12), cr.Y + Theme.F(12), Theme.F(40), Theme.F(40));
            Theme.FillRound(g, made ? Theme.Alpha(Theme.LedGreen, 60) : Theme.Alpha(Theme.Accent, 38), ir, Theme.F(10));
            DuckStartWindow520.Glyph(g, ir, st.Glyph, made ? Theme.OkText : Theme.Accent);

            float x = cr.X + Theme.F(64), w = cr.Right - x - Theme.F(12), badge = 0f;
            if (made || exists)
            {
                badge = Theme.F(made ? 96 : 84);
                var br = new RectangleF(cr.Right - Theme.F(12) - badge, cr.Y + Theme.F(11), badge, Theme.F(20));
                Theme.FillRound(g, made ? Theme.Alpha(Theme.LedGreen, 50) : Theme.Alpha(Theme.Text, 26), br, Theme.F(10));
                Label(g, made ? "✓ ANGELEGT" : "GIBT ES SCHON", br, made ? Theme.OkText : Theme.TextDim, 8f, true, Theme.Center);
            }
            Label(g, st.Name, new RectangleF(x, cr.Y + Theme.F(9), w - badge - Theme.F(6), Theme.F(24)), Theme.Text, 12f, true);
            using (var b = new SolidBrush(Theme.TextDim)) Theme.Str(g, st.Short, Theme.Ui(9.5f), b, new RectangleF(x, cr.Y + Theme.F(32), w, Theme.F(34)), Theme.Wrap);

            float cy = cr.Y + Theme.F(65), cx = x, lim = cr.Right - Theme.F(12);
            if (plan.Ok)
            {
                Label(g, "BEI DIR", new RectangleF(cx, cy, Theme.F(48), Theme.F(18)), Theme.TextFaint, 8f, true);
                cx += Theme.F(50);
                for (int k = 0; k < plan.Set.Count; k++)
                {
                    float need = ChipW(g, ChipText(plan.Set[k].Key, plan.Set[k].Value)) + (k < plan.Set.Count - 1 ? Theme.F(34) : 0f);
                    if (cx + need > lim) { More(g, plan.Set.Count - k, cx, cy); break; }
                    cx = Chip(g, plan.Set[k].Key, plan.Set[k].Value, cx, cy, lim);
                }
            }
            else Label(g, "Dafür fehlen bei dir passende Kanäle (" + string.Join(", ", plan.Missing.Take(3)) + ").", new RectangleF(cx, cy, w, Theme.F(18)), Theme.WarnText, 9f, true);

            float by = cr.Bottom - Theme.F(30);
            string duck = st.Duck == true ? "Ducking an" : st.Duck == false ? "Ducking aus" : "Ducking bleibt";
            if (plan.Ok && plan.Missing.Count > 0) duck += " · ohne " + string.Join(", ", plan.Missing);
            float bw = Theme.F(made ? 96 : 112);
            Label(g, duck, new RectangleF(x, by + Theme.F(5), cr.Right - Theme.F(24) - bw - x, Theme.F(18)),
                plan.Ok && plan.Missing.Count > 0 ? Theme.WarnText : Theme.TextDim, 9f);
            var btn = new RectangleF(cr.Right - Theme.F(12) - bw, by - Theme.F(2), bw, Theme.F(26));
            if (!plan.Ok) Btn(g, btn, "mk:" + i, "Geht nicht", false, false);
            else if (made) Btn(g, btn, "ld:" + i, "Laden", true);
            else Btn(g, btn, "mk:" + i, exists ? "Ersetzen" : "Anlegen", !exists);
        }

        private void CustomCard(Graphics g, RectangleF cr)
        {
            bool hov = Hover == "custom";
            using (var pen = new Pen(Theme.Alpha(Theme.Text, hov ? 70 : 40), Theme.F(1.2f)) { DashStyle = DashStyle.Dash })
            using (var path = Theme.Round(RectangleF.Inflate(cr, -0.6f, -0.6f), Theme.F(10))) g.DrawPath(pen, path);
            var ir = new RectangleF(cr.X + Theme.F(12), cr.Y + Theme.F(12), Theme.F(40), Theme.F(40));
            Theme.FillRound(g, Theme.Alpha(Theme.Text, 20), ir, Theme.F(10));
            DuckStartWindow520.Glyph(g, ir, "custom", Theme.TextDim);
            float x = cr.X + Theme.F(64), w = cr.Right - x - Theme.F(12);
            Label(g, "Eigene Szene speichern", new RectangleF(x, cr.Y + Theme.F(9), w, Theme.F(24)), Theme.Text, 12f, true);
            using (var b = new SolidBrush(Theme.TextDim))
                Theme.Str(g, "Stell die Fader so, wie du es magst, und speichere den Mix unter einem eigenen Namen.",
                    Theme.Ui(9.5f), b, new RectangleF(x, cr.Y + Theme.F(32), w, Theme.F(52)), Theme.Wrap);
            float bw = Theme.F(112);
            Btn(g, new RectangleF(cr.Right - Theme.F(12) - bw, cr.Bottom - Theme.F(32), bw, Theme.F(26)), "custom", "Speichern …", false);
        }

        private string ChipText(string id, float db) => (_chan(id)?.Name ?? "?") + " " + DbText(db).Replace(" dB", "");
        private static float ChipW(Graphics g, string text) => g.MeasureString(text, Theme.Ui(8.5f, FontStyle.Bold)).Width + Theme.F(8);

        /// <summary>„+2“ fuer Kanaele, die nicht mehr in die Zeile passen.</summary>
        internal static void More(Graphics g, int n, float x, float y)
        {
            var r = new RectangleF(x, y, Theme.F(28), Theme.F(18));
            Theme.FillRound(g, Theme.Alpha(Theme.Text, 26), r, Theme.F(5));
            using (var b = new SolidBrush(Theme.TextDim)) Theme.Str(g, "+" + n, Theme.Ui(8.5f, FontStyle.Bold), b, r, Theme.Center);
        }

        private float Chip(Graphics g, string id, float db, float x, float y, float lim)
        {
            if (x >= lim - Theme.F(24)) return x;
            var ch = _chan(id);
            string name = ChipText(id, db);
            bool mute = float.IsNegativeInfinity(db);
            Color c = ch != null ? Color.FromArgb(255, Color.FromArgb(ch.Color)) : Theme.TextDim;
            var f = Theme.Ui(8.5f, FontStyle.Bold);
            float tw = g.MeasureString(name, f).Width + Theme.F(8);
            float w = Math.Min(tw, lim - x);
            var r = new RectangleF(x, y, w, Theme.F(18));
            Theme.FillRound(g, Theme.Alpha(c, mute ? 18 : 55), r, Theme.F(5));
            Theme.StrokeRound(g, Theme.Alpha(c, mute ? 70 : 150), Theme.F(1), r, Theme.F(5));
            using (var b = new SolidBrush(mute ? Theme.TextFaint : Theme.Text)) Theme.Str(g, name, f, b, r, Theme.Center);
            return x + w + Theme.F(5);
        }
    }
}

namespace Mischpult.UI
{
    /// <summary>
    /// 5.3: Studio-Leiste zusammenstellen – Liste der Bausteine und eigenen Tasten mit ▲ ▼ ✕, dazu „＋ Baustein“,
    /// „＋ Eigene Taste“, links/rechts und „Standard“. Jede Aenderung ist sofort in der Leiste zu sehen.
    /// </summary>
    internal sealed class SideEditWindow530 : PultWin
    {
        public Func<List<string>> Entries;
        public Func<string, string> NameOf;
        public Func<bool> IsOwn;
        public bool SideIsLeft;
        public Action<List<string>> Changed;
        public Action Reset;
        public Action<bool> SideLeft;
        /// <summary>Menue zeigen: false = Baustein, true = eigene Taste; Bildschirmpunkt.</summary>
        public Action<bool, Point> AddMenu;

        private readonly List<KeyValuePair<RectangleF, string>> _zones = new List<KeyValuePair<RectangleF, string>>();
        private float _scroll, _maxScroll;

        public SideEditWindow530() : base("Studio-Leiste anpassen", 540, 640) { }

        protected override string ContentZone(Point p)
        {
            foreach (var z in _zones) if (z.Key.Contains(p)) return z.Value;
            return null;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll = Math.Max(0f, Math.Min(_maxScroll, _scroll - Math.Sign(e.Delta) * Theme.F(30)));
            Invalidate();
        }

        protected override bool ContentDown(MouseEventArgs e)
        {
            string z = ContentZone(e.Location);
            if (z == null || e.Button != MouseButtons.Left) return false;
            var l = Entries();
            if (z.Length > 3 && z[2] == ':' && int.TryParse(z.Substring(3), out int i) && i >= 0 && i < l.Count)
            {
                switch (z.Substring(0, 2))
                {
                    case "up": if (i > 0) { var t = l[i]; l[i] = l[i - 1]; l[i - 1] = t; Changed?.Invoke(l); } break;
                    case "dn": if (i < l.Count - 1) { var t = l[i]; l[i] = l[i + 1]; l[i + 1] = t; Changed?.Invoke(l); } break;
                    case "rm": l.RemoveAt(i); Changed?.Invoke(l); break;
                }
                Invalidate();
                return true;
            }
            switch (z)
            {
                case "left": SideIsLeft = true; SideLeft?.Invoke(true); break;
                case "right": SideIsLeft = false; SideLeft?.Invoke(false); break;
                case "addb": AddMenu?.Invoke(false, Cursor.Position); break;
                case "addk": AddMenu?.Invoke(true, Cursor.Position); break;
                case "reset": Reset?.Invoke(); _scroll = 0; break;
                case "close": Close(); break;
            }
            Invalidate();
            return true;
        }

        private void Btn(Graphics g, RectangleF r, string id, string text, bool accent, bool on = false, float size = 9.5f)
        {
            bool hov = Hover == id;
            Color bg = on ? Theme.Alpha(Theme.Accent, 230) : accent ? Theme.Alpha(Theme.Accent, hov ? 255 : 215) : Theme.Alpha(Theme.Text, hov ? 48 : 24);
            Theme.FillRound(g, bg, r, Theme.F(6));
            Label(g, text, r, accent || on ? Color.White : Theme.Text, size, true, Theme.Center);
            _zones.Add(new KeyValuePair<RectangleF, string>(r, id));
        }

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _zones.Clear();
            using (var b = new SolidBrush(Theme.TextDim))
                Theme.Str(g, "Von oben nach unten so, wie es in der Leiste steht. ▲ ▼ verschieben, ✕ nimmt raus – du siehst es sofort im Pult. Rechtsklick auf eine eigene Taste in der Leiste öffnet dieses Fenster wieder.",
                    Theme.Ui(10f), b, new RectangleF(r.X + Theme.F(4), r.Y + Theme.F(2), r.Width - Theme.F(8), Theme.F(40)), Theme.Wrap);

            // Seite
            float y = r.Y + Theme.F(48);
            Label(g, "LEISTE", new RectangleF(r.X + Theme.F(4), y + Theme.F(5), Theme.F(70), Theme.F(18)), Theme.TextFaint, 8.5f, true);
            Btn(g, new RectangleF(r.X + Theme.F(76), y, Theme.F(90), Theme.F(28)), "left", "◧  links", false, SideIsLeft);
            Btn(g, new RectangleF(r.X + Theme.F(172), y, Theme.F(90), Theme.F(28)), "right", "rechts  ◨", false, !SideIsLeft);
            Label(g, IsOwn() ? "eigene Reihenfolge" : "Standard", new RectangleF(r.Right - Theme.F(170), y + Theme.F(5), Theme.F(166), Theme.F(18)), Theme.TextDim, 9f, false, Theme.Right);

            // Liste
            var list = Entries();
            var lr = new RectangleF(r.X, y + Theme.F(40), r.Width, r.Bottom - Theme.F(88) - (y + Theme.F(40)));
            Theme.FillRound(g, Theme.Alpha(Theme.Text, 10), lr, Theme.F(8));
            float rh = Theme.F(30);
            _maxScroll = Math.Max(0f, list.Count * rh + Theme.F(8) - lr.Height);
            _scroll = Math.Min(_scroll, _maxScroll);
            var clip = g.Clip;
            g.SetClip(lr);
            for (int i = 0; i < list.Count; i++)
            {
                var rr = new RectangleF(lr.X + Theme.F(6), lr.Y + Theme.F(4) + i * rh - _scroll, lr.Width - Theme.F(12), rh - Theme.F(4));
                if (rr.Bottom < lr.Y || rr.Y > lr.Bottom) continue;
                string id = list[i];
                bool own = id.StartsWith("k:");
                Theme.FillRound(g, own ? Theme.Alpha(Theme.Accent, 30) : Theme.Alpha(Theme.Text, 16), rr, Theme.F(5));
                Label(g, (i + 1) + ".", new RectangleF(rr.X + Theme.F(6), rr.Y, Theme.F(26), rr.Height), Theme.TextFaint, 9f, true);
                Label(g, NameOf(id), new RectangleF(rr.X + Theme.F(32), rr.Y, rr.Width - Theme.F(32) - Theme.F(104), rr.Height), id == "opt" ? Theme.TextDim : Theme.Text, 10f, own);
                float bx = rr.Right - Theme.F(100);
                if (rr.Y >= lr.Y && rr.Bottom <= lr.Bottom)
                {
                    if (i > 0) Btn(g, new RectangleF(bx, rr.Y + Theme.F(2), Theme.F(30), rr.Height - Theme.F(4)), "up:" + i, "▲", false, false, 8.5f);
                    if (i < list.Count - 1) Btn(g, new RectangleF(bx + Theme.F(34), rr.Y + Theme.F(2), Theme.F(30), rr.Height - Theme.F(4)), "dn:" + i, "▼", false, false, 8.5f);
                    Btn(g, new RectangleF(bx + Theme.F(68), rr.Y + Theme.F(2), Theme.F(30), rr.Height - Theme.F(4)), "rm:" + i, "✕", false, false, 8.5f);
                }
            }
            g.Clip = clip;
            if (_maxScroll > 0)   // Rollbalken: es gibt mehr, als hineinpasst
            {
                float th = lr.Height * lr.Height / (lr.Height + _maxScroll), ty = lr.Y + (lr.Height - th) * (_scroll / _maxScroll);
                Theme.FillRound(g, Theme.Alpha(Theme.Text, 70), new RectangleF(lr.Right - Theme.F(4), ty + Theme.F(2), Theme.F(3), th - Theme.F(4)), Theme.F(1.5f));
            }

            // unten
            float by = r.Bottom - Theme.F(78);
            Btn(g, new RectangleF(r.X, by, Theme.F(160), Theme.F(30)), "addb", "＋ Baustein ▾", true);
            Btn(g, new RectangleF(r.X + Theme.F(168), by, Theme.F(180), Theme.F(30)), "addk", "＋ Eigene Taste ▾", true);
            float y2 = r.Bottom - Theme.F(36);
            Label(g, "Ohne „Leiste oben“ kommt OPTIONEN immer mit, damit die Einstellungen erreichbar bleiben.", new RectangleF(r.X + Theme.F(2), y2 - Theme.F(2), r.Width - Theme.F(250), Theme.F(34)), Theme.TextFaint, 8.5f, false, Theme.Wrap);
            Btn(g, new RectangleF(r.Right - Theme.F(236), y2, Theme.F(110), Theme.F(30)), "reset", "Standard", false);
            Btn(g, new RectangleF(r.Right - Theme.F(120), y2, Theme.F(120), Theme.F(30)), "close", "Fertig", false);
        }
    }
}
