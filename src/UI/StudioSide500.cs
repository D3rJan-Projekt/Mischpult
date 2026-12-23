using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 – Studio-Leiste rechts am Pult (wie in der Studio-Ansicht am Tablet): Anzeige oben, Szenen, Mute-Gruppen,
    /// unten ZURÜCK, DUCKING und ALLE STUMM. Die Werte kommen bei jedem Zeichnen frisch vom Pult (Items).
    /// </summary>
    internal sealed partial class StudioSide500 : Control
    {
        internal sealed class Item
        {
            public string Id, Text, Small;
            public bool On, Act, Off;
            public int Kind;   // 0 Taste, 1 grosse Taste, 2 Ueberschrift, 3 Luecke (Rest), 4 Anzeige, 5 Reihe (5.2.1), 6 Liste (5.5, nimmt den Rest)
            /// <summary>5.2.1: Tasten nebeneinander (Kind 5) – Breite nach Weight.</summary>
            public List<Item> Row;
            public float Weight = 1f;
            /// <summary>5.2.1: Zeichen statt Text: prev, play, pause, next, more.</summary>
            public string Icon;
            /// <summary>5.2.1: Anzeige als Hinweis (bernstein).</summary>
            public bool Warn;
            /// <summary>5.5: flachere Taste (auch fuer eine Reihe).</summary>
            public bool Short;
            /// <summary>5.5: Eintraege der Liste (Kind 6): Kind 2 = Abschnitt, sonst ein Zug (Id, Text, Color, Off = ausgeblendet).</summary>
            public List<Item> Entries;
            public Color Color;
            /// <summary>5.5: Eintraege mit gleicher Art lassen sich gegeneinander verschieben (null = gar nicht).</summary>
            public string Grp;
            /// <summary>5.6: Icon des Zugs (Symbol 1.., 0 = keins); bei Abschnitten: zugeklappt = On.</summary>
            public int Sym;
        }

        public Func<List<Item>> Items;
        /// <summary>5.1: groessere Tasten fuer Touchscreens (1 = normal).</summary>
        public float Big = 1f;
        public event Action<string, bool> Clicked;   // Id, rechte Maustaste
        private readonly List<KeyValuePair<RectangleF, string>> _hits = new List<KeyValuePair<RectangleF, string>>();
        private string _hover, _down;
        private readonly ToolTip _tip = new ToolTip { InitialDelay = 500, ReshowDelay = 200 };
        private string _tipFor;

        public StudioSide500()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Width = Theme.Px(118);
        }

        protected override void Dispose(bool disposing) { if (disposing) { _tip.Dispose(); _base580.Dispose(); } base.Dispose(disposing); }

        private static readonly Color LblBlue = Color.FromArgb(0x9a, 0xa8, 0xc2), EdgeBlue = Color.FromArgb(0x2d, 0x3e, 0x61);

        /// <summary>5.3.1: in den Farben des Designs (Panel, Tasten, Display, Akzent) statt im festen Digitalpult-Blau.</summary>
        public bool DesignColorsSet;
        public bool DesignColors { get => DesignColorsSet || Theme.ProLook; set => DesignColorsSet = value; }   // 5.13
        private Color Lbl => DesignColors ? Theme.TextDim : LblBlue;
        private Color EdgeC => DesignColors ? Theme.PanelEdge : EdgeBlue;

        /// <summary>Alles zeichnen; withList = false: die Liste nur als leeren Kasten (5.8: ihre Zeilen kommen live darueber).</summary>
        private void PaintAll(Graphics g, List<Item> items, bool withList)
        {
            Theme.Setup(g);
            using (var b = Theme.Solid580(Parent?.BackColor ?? Theme.Body)) g.FillRectangle(b, ClientRectangle);
            var r = new RectangleF(Theme.F(4), Theme.F(6), Width - Theme.F(10), Height - Theme.F(12));
            using (var b = Theme.Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2),
                DesignColors ? Theme.PanelTop : Color.FromArgb(0x20, 0x30, 0x4d), DesignColors ? Theme.PanelBottom : Color.FromArgb(0x14, 0x1d, 0x33), LinearGradientMode.Vertical))
                Theme.FillRound(g, b, r, Theme.F(8));
            Theme.StrokeRound(g, EdgeC, 1f, r, Theme.F(8));
            if (DesignColors)   // obere Lichtkante wie bei den Kanalzuegen
                using (var p = Theme.Pen580(Theme.Alpha(Theme.PanelHighlight, 140), 1f)) g.DrawLine(p, r.X + Theme.F(8), r.Y + 1f, r.Right - Theme.F(8), r.Y + 1f);
            _hits.Clear();
            _zgMeters590.Clear();   // 5.9
            _listRect = RectangleF.Empty;
            float pad = Theme.F(6), x = r.X + pad, w = r.Width - pad * 2, gap = Theme.F(5);
            // Hoehen: alles ausser der Luecke (5.5: die Liste hat eine Mindesthoehe und bekommt den Rest)
            float listH = Theme.F(124) * Big;
            bool tight = false;   // 5.5: zu eng – alles etwas flacher
            float H(Item it)
            {
                if (it.Kind == 6) return listH;
                if (it.Kind == 2) return Theme.F(tight ? 14 : 16);
                if (it.Kind == 7) return Theme.F(tight ? 25 : 28) * Big;   // 5.9: ZG01-Zeile (oben Name und Tasten, unten Pegel)
                float h = it.Kind == 1 ? (tight ? 40 : 50) : it.Kind == 4 ? (tight ? 40 : 46) : it.Kind == 3 ? 0f
                    : it.Short ? (tight ? 22 : 25) : it.Kind == 5 && it.Row != null && it.Row.All(k => k.Icon != null) ? (tight ? 24 : 28)
                    : tight && string.IsNullOrEmpty(it.Small) ? 26 : tight ? 30 : 32;
                return Theme.F(h) * Big;
            }
            float Total() { float t = 0; foreach (var it in items) t += H(it) + gap; return t; }
            bool hasList = items.Any(i => i.Kind == 6);
            float fixedH = Total();
            float avail = r.Height - pad * 2;
            // 5.5: zu wenig Platz – zuerst wird die Liste kuerzer (bis etwa drei Zeilen), dann alles etwas flacher
            if (hasList && fixedH > avail)
            {
                float cut = Math.Min(fixedH - avail, listH - Theme.F(70) * Big);
                if (cut > 0) { listH -= cut; fixedH -= cut; }
            }
            if (fixedH > avail) { tight = true; gap = Theme.F(4); fixedH = Total(); }
            // 5.1: zu wenig Platz – hintere Szenen weglassen und „+N SZENEN“ zeigen
            int dropped = 0;
            while (fixedH > avail)
            {
                int k = items.FindLastIndex(x => x.Id != null && x.Id.StartsWith("sc:"));
                if (k < 0) break;
                fixedH -= H(items[k]) + gap;
                items.RemoveAt(k);
                if (dropped++ == 0) fixedH += H(new Item()) + gap;   // Platz fuer „+N SZENEN“
            }
            if (dropped > 0)
            {
                int k = items.FindLastIndex(x => x.Id != null && x.Id.StartsWith("sc:"));
                if (k < 0) k = items.FindIndex(x => x.Kind == 2 && x.Text == "SZENEN");
                items.Insert(k + 1, new Item { Id = "scmore", Text = "+" + dropped + " SZENEN ▾" });
            }
            // 5.5: immer noch zu eng – die Liste faellt weg, damit unten nichts abgeschnitten wird (OPTIONEN)
            if (hasList && fixedH > avail)
            {
                int k = items.FindIndex(i => i.Kind == 6);
                fixedH -= listH + gap;
                items.RemoveAt(k);
                if (k > 0 && items[k - 1].Kind == 2) { fixedH -= H(items[k - 1]) + gap; items.RemoveAt(--k); }
                hasList = false;
                // statt der Liste eine Taste, die sie als Menue zeigt
                var more = new Item { Id = "listmore", Text = "ZÜGE ▾" };
                items.Insert(k, more);
                fixedH += H(more) + gap;
            }
            // 5.5: sehr niedriges Fenster – Unwichtigeres weglassen, damit unten DUCKING, ALLE STUMM und OPTIONEN bleiben
            foreach (var pfx in new[] { "status", "night", "rec", "replay", "prev", "lay:", "zgr:", "ab", "view:", "edit", "listmore", "undo" })
            {
                if (fixedH <= avail) break;
                for (int k = items.Count - 1; k >= 0; k--)
                {
                    var it = items[k];
                    bool hit = it.Id != null && (it.Id == pfx || (pfx.EndsWith(":") && it.Id.StartsWith(pfx))) || (it.Row != null && it.Row.Any(z => z.Id == pfx));
                    if (!hit) continue;
                    fixedH -= H(it) + gap;
                    items.RemoveAt(k);
                }
                for (int k = items.Count - 1; k >= 0; k--)   // Ueberschriften ohne Tasten darunter
                    if (items[k].Kind == 2 && (k == items.Count - 1 || items[k + 1].Kind == 2 || items[k + 1].Kind == 3))
                    {
                        fixedH -= H(items[k]) + gap;
                        items.RemoveAt(k);
                    }
            }
            float rest = Math.Max(0f, r.Height - pad * 2 - fixedH);
            float y = r.Y + pad;
            foreach (var it in items)
            {
                float h = it.Kind == 3 ? (hasList ? 0f : rest) : it.Kind == 6 ? H(it) + rest : H(it);
                var ir = new RectangleF(x, y, w, h);
                y += h + gap;
                if (h <= 0) continue;
                if (ir.Bottom > r.Bottom - pad + 1) break;
                switch (it.Kind)
                {
                    case 2:
                        using (var b = Theme.Solid580(Lbl)) Theme.DrawSpaced(g, it.Text, Theme.UiSemi(7.5f), Lbl, ir.X + Theme.F(1), ir.Y + Theme.F(2), Theme.F(1.3f));
                        break;
                    case 4: Display(g, ir, it); if (it.Id != null) _hits.Add(new KeyValuePair<RectangleF, string>(ir, it.Id)); break;
                    case 5:
                        if (it.Row == null || it.Row.Count == 0) break;
                        {
                            float rg = Theme.F(4), tw = 0f; foreach (var k in it.Row) tw += k.Weight;
                            float kx = ir.X, avail2 = ir.Width - rg * (it.Row.Count - 1);
                            foreach (var k in it.Row)
                            {
                                var kr = new RectangleF(kx, ir.Y, avail2 * k.Weight / tw, ir.Height);
                                kx = kr.Right + rg;
                                Key(g, kr, k);
                                _hits.Add(new KeyValuePair<RectangleF, string>(kr, k.Id));
                            }
                        }
                        break;
                    case 0:
                    case 1: Key(g, ir, it); _hits.Add(new KeyValuePair<RectangleF, string>(ir, it.Id)); break;
                    case 6: if (withList) ListBox(g, ir, it); else ListFrame(g, ir); break;
                    case 7: ZgRow590(g, ir, it, withList); break;   // 5.9: ZG01 – Pegel live nur ohne fertiges Bild
                }
            }
        }

        private void Display(Graphics g, RectangleF r, Item it)
        {
            bool hv = it.Id != null && _hover == it.Id;
            using (var b = Theme.Solid580(DesignColors ? Theme.LcdBg : Color.FromArgb(0x04, 0x07, 0x0a))) Theme.FillRound(g, b, r, Theme.F(5));
            Theme.StrokeRound(g, DesignColors ? (hv ? Theme.DispEdgeHover : Theme.DispEdge) : hv ? Color.FromArgb(0x3a, 0x4a, 0x5a) : Color.FromArgb(0x16, 0x18, 0x1b), 1f, r, Theme.F(5));
            var dc = it.Warn ? Theme.SoloAmber : DesignColors ? Theme.LcdText : Theme.DigitalCyan;
            using (var b = Theme.Solid580(Color.FromArgb(150, dc)))
                Theme.Str(g, it.Small ?? "", Theme.UiSemi(7.5f), b, new RectangleF(r.X + Theme.F(6), r.Y + Theme.F(4), r.Width - Theme.F(12), Theme.F(14)), Theme.Left);
            using (var b = Theme.Solid580(dc))
                Theme.Str(g, it.Text ?? "", Theme.Ui(9.5f, FontStyle.Bold), b, new RectangleF(r.X + Theme.F(6), r.Y + Theme.F(18), r.Width - Theme.F(12), Theme.F(22)), Theme.Left);
        }

        private void Key(Graphics g, RectangleF r, Item it)
        {
            bool hov = _hover == it.Id && !it.Off, down = _down == it.Id && hov;
            Color top, bot, fg = Color.White;
            if (DesignColors) { DesignKey(g, r, it, hov, down); return; }
            if (it.Act) { top = Color.FromArgb(0xff, 0xe0, 0x7a); bot = Color.FromArgb(0xe0, 0xa5, 0x1c); fg = Color.FromArgb(0x2a, 0x1d, 0x00); }
            else if (it.On && it.Id == "duck") { top = Color.FromArgb(0x5f, 0xf0, 0xa2); bot = Color.FromArgb(0x22, 0xa9, 0x5a); fg = Color.FromArgb(0x04, 0x23, 0x0f); }
            else if (it.On && (it.Id == "mall" || it.Id == "rec")) { top = Color.FromArgb(0xff, 0x6b, 0x6b); bot = Color.FromArgb(0xcf, 0x2c, 0x2c); }
            else if (it.On && it.Id == "night") { top = Color.FromArgb(0x8f, 0xb6, 0xff); bot = Color.FromArgb(0x4a, 0x76, 0xd8); }
            else if (it.On) { top = Theme.DigitalOrange; bot = Color.FromArgb(0xde, 0x5a, 0x20); }
            else { top = Theme.DigitalBlueTop; bot = Theme.DigitalBlueBottom; }
            if (hov) { top = Theme.Lighten(top, 0.12f); bot = Theme.Lighten(bot, 0.1f); }
            if (down) { var t = top; top = bot; bot = t; }
            using (var b = Theme.Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), top, bot, LinearGradientMode.Vertical)) Theme.FillRound(g, b, r, Theme.F(5));
            Theme.StrokeRound(g, Color.FromArgb(0x0b, 0x11, 0x20), 1f, r, Theme.F(5));
            using (var p = Theme.Pen580(Color.FromArgb(56, 255, 255, 255), 1f)) g.DrawLine(p, r.X + Theme.F(4), r.Y + 1.5f, r.Right - Theme.F(4), r.Y + 1.5f);
            int a = it.Off ? 110 : 255;
            if (it.Icon != null) { Glyph(g, r, it.Icon, Color.FromArgb(a, fg)); return; }
            bool two = !string.IsNullOrEmpty(it.Small);
            float th = (it.Kind == 1 ? Theme.F(18) : Theme.F(16)) * Big;
            var tr = two ? new RectangleF(r.X + Theme.F(3), r.Y + (r.Height - th - Theme.F(13)) / 2f, r.Width - Theme.F(6), th) : new RectangleF(r.X + Theme.F(3), r.Y, r.Width - Theme.F(6), r.Height);
            using (var b = Theme.Solid580(Color.FromArgb(a, fg)))
            {
                var lines = it.Text.Split('\n');
                if (lines.Length == 2 && !two)
                {
                    Theme.Str(g, lines[0], Theme.Ui((it.Kind == 1 ? 10f : 9f) * Big, FontStyle.Bold), b, new RectangleF(tr.X, r.Y + r.Height / 2f - Theme.F(15) * Big, tr.Width, Theme.F(15) * Big), Theme.Center);
                    Theme.Str(g, lines[1], Theme.Ui((it.Kind == 1 ? 10f : 9f) * Big, FontStyle.Bold), b, new RectangleF(tr.X, r.Y + r.Height / 2f, tr.Width, Theme.F(15) * Big), Theme.Center);
                }
                else Theme.Str(g, it.Text, Fit(g, it.Text, (it.Kind == 1 ? 10f : 9f) * Big, tr.Width), b, tr, Theme.Center);
                if (two)
                    using (var sb = Theme.Solid580(Color.FromArgb(it.Off ? 90 : 215, fg)))
                        Theme.Str(g, it.Small, Theme.Ui(7.5f * Big), sb, new RectangleF(r.X + Theme.F(3), tr.Bottom, r.Width - Theme.F(6), Theme.F(14) * Big), Theme.Center);
            }
        }

        /// <summary>5.3.1: Taste in den Farben des Designs – leuchtende Tasten in Akzent, Gruen (DUCKING), Rot (STUMM, AUFNAHME), Gelb (wirkt gerade).</summary>
        private void DesignKey(Graphics g, RectangleF r, Item it, bool hov, bool down)
        {
            Color lit = it.Act ? Theme.SoloAmber
                : !it.On ? Color.Empty
                : it.Id == "duck" || it.Id == "replay" ? Theme.LedGreen
                : it.Id == "mall" || it.Id == "rec" || (it.Id != null && it.Id.StartsWith("k:mute:")) ? Theme.MuteRed
                : Theme.Accent;
            Color top, bot, fg, edge;
            if (Theme.ProLook)   // 5.13
            {
                if (Theme.ProDesk)   // 5.14
                {
                    bool full = lit == Theme.MuteRed;
                    Theme.DeskKeyBody(g, r, hov || down, lit, full);
                    if (!lit.IsEmpty && !full)
                    {
                        float bw = (float)Math.Round(r.Width * 0.34f);
                        var bar = new RectangleF((float)Math.Round(r.X + (r.Width - bw) / 2f), (float)Math.Round(r.Y + Theme.F(3)), bw, Math.Max(2f, (float)Math.Round(Theme.F(2))));
                        using (var b = Theme.Solid580(Theme.Alpha(lit, 60))) g.FillRectangle(b, RectangleF.Inflate(bar, 1f, 1f));
                        using (var b = Theme.Solid580(Theme.Lighten(lit, 0.2f))) g.FillRectangle(b, bar);
                    }
                    KeyText(g, r, it, full ? Theme.TextOn(lit) : !lit.IsEmpty ? (Theme.IsLight ? Theme.Darken(lit, 0.45f) : Theme.Lighten(lit, 0.45f)) : hov ? Theme.Text : Theme.IsLight ? Theme.Text : Color.FromArgb(0xc6, 0xcb, 0xd1));
                    return;
                }
                Theme.ProSideKey(lit, lit == Theme.MuteRed, hov || down, out var pf, out var pe, out fg);
                Theme.FillRound(g, pf, r, Theme.F(4));
                Theme.StrokeRound(g, pe, 1f, r, Theme.F(4));
                KeyText(g, r, it, fg);
                return;
            }
            if (lit.IsEmpty)
            {
                top = hov ? Theme.KeyHoverTop : Theme.KeyTop;
                bot = hov ? Theme.KeyHoverBottom : Theme.KeyBottom;
                fg = hov ? Theme.Text : Theme.Mix(Theme.TextDim, Theme.Text, 0.55f);
                edge = Theme.KeyEdge;
            }
            else
            {
                top = Theme.Lighten(lit, hov ? 0.22f : 0.12f);
                bot = Theme.Darken(lit, hov ? 0.12f : 0.22f);
                fg = Theme.TextOn(lit);
                edge = Theme.Darken(lit, 0.5f);
            }
            if (down) { var t = top; top = bot; bot = t; }
            using (var b = Theme.Solid580(Color.FromArgb(110, 0, 0, 0))) Theme.FillRound(g, b, new RectangleF(r.X, r.Y + Theme.F(1.2f), r.Width, r.Height), Theme.F(5));   // Schatten
            using (var b = Theme.Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), top, bot, LinearGradientMode.Vertical)) Theme.FillRound(g, b, r, Theme.F(5));
            Theme.StrokeRound(g, edge, 1f, r, Theme.F(5));
            using (var p = Theme.Pen580(Color.FromArgb(lit.IsEmpty ? 34 : 70, 255, 255, 255), 1f)) g.DrawLine(p, r.X + Theme.F(4), r.Y + 1.5f, r.Right - Theme.F(4), r.Y + 1.5f);
            if (!lit.IsEmpty && !it.Act)   // Glimmen um leuchtende Tasten
                Theme.StrokeRound(g, Theme.Alpha(lit, 70), Theme.F(1.4f), RectangleF.Inflate(r, Theme.F(1.2f), Theme.F(1.2f)), Theme.F(6));
            KeyText(g, r, it, fg);
        }

        /// <summary>Beschriftung einer Taste (eine oder zwei Zeilen, darunter klein).</summary>
        private void KeyText(Graphics g, RectangleF r, Item it, Color fg)
        {
            int a = it.Off ? 110 : 255;
            if (it.Icon != null) { Glyph(g, r, it.Icon, Color.FromArgb(a, fg)); return; }
            bool two = !string.IsNullOrEmpty(it.Small);
            float th = (it.Kind == 1 ? Theme.F(18) : Theme.F(16)) * Big;
            var tr = two ? new RectangleF(r.X + Theme.F(3), r.Y + (r.Height - th - Theme.F(13)) / 2f, r.Width - Theme.F(6), th) : new RectangleF(r.X + Theme.F(3), r.Y, r.Width - Theme.F(6), r.Height);
            using (var b = Theme.Solid580(Color.FromArgb(a, fg)))
            {
                var lines = (it.Text ?? "").Split('\n');
                if (lines.Length == 2 && !two)
                {
                    Theme.Str(g, lines[0], Theme.Ui((it.Kind == 1 ? 10f : 9f) * Big, FontStyle.Bold), b, new RectangleF(tr.X, r.Y + r.Height / 2f - Theme.F(15) * Big, tr.Width, Theme.F(15) * Big), Theme.Center);
                    Theme.Str(g, lines[1], Theme.Ui((it.Kind == 1 ? 10f : 9f) * Big, FontStyle.Bold), b, new RectangleF(tr.X, r.Y + r.Height / 2f, tr.Width, Theme.F(15) * Big), Theme.Center);
                }
                else Theme.Str(g, it.Text ?? "", Fit(g, it.Text ?? "", (it.Kind == 1 ? 10f : 9f) * Big, tr.Width), b, tr, Theme.Center);
                if (two)
                    using (var sb = Theme.Solid580(Color.FromArgb(it.Off ? 90 : 215, fg)))
                        Theme.Str(g, it.Small, Theme.Ui(7.5f * Big), sb, new RectangleF(r.X + Theme.F(3), tr.Bottom, r.Width - Theme.F(6), Theme.F(14) * Big), Theme.Center);
            }
        }

        /// <summary>5.2.1: Schrift so klein, dass der Text in die Taste passt (hoechstens bis 7 pt).</summary>
        private static Font Fit(Graphics g, string text, float size, float width)
        {
            var f = Theme.Ui(size, FontStyle.Bold);
            while (size > 7f && g.MeasureString(text, f).Width > width + Theme.F(2)) { size -= 0.5f; f = Theme.Ui(size, FontStyle.Bold); }
            return f;
        }

        /// <summary>5.2.1: Zeichen fuer Musik-Tasten und „mehr“.</summary>
        private static void Glyph(Graphics g, RectangleF r, string icon, Color c)
        {
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, s = Theme.F(1);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = Theme.Solid580(c))
            {
                PointF[] Tri(float x, float dir) => new[] { new PointF(x, cy - 5 * s), new PointF(x + dir * 7 * s, cy), new PointF(x, cy + 5 * s) };
                switch (icon)
                {
                    case "prev":
                        g.FillRectangle(b, cx - 8 * s, cy - 5 * s, 2 * s, 10 * s);
                        g.FillPolygon(b, Tri(cx + 1 * s, -1)); g.FillPolygon(b, Tri(cx + 8 * s, -1));
                        break;
                    case "next":
                        g.FillPolygon(b, Tri(cx - 8 * s, 1)); g.FillPolygon(b, Tri(cx - 1 * s, 1));
                        g.FillRectangle(b, cx + 6 * s, cy - 5 * s, 2 * s, 10 * s);
                        break;
                    case "pause":
                        g.FillRectangle(b, cx - 5 * s, cy - 5.5f * s, 3.5f * s, 11 * s);
                        g.FillRectangle(b, cx + 1.5f * s, cy - 5.5f * s, 3.5f * s, 11 * s);
                        break;
                    case "play":
                        g.FillPolygon(b, new[] { new PointF(cx - 4 * s, cy - 6 * s), new PointF(cx + 6 * s, cy), new PointF(cx - 4 * s, cy + 6 * s) });
                        break;
                    default:   // more: drei Punkte
                        for (int i = -1; i <= 1; i++) g.FillEllipse(b, cx + i * 6 * s - 2 * s, cy - 2 * s, 4 * s, 4 * s);
                        break;
                }
            }
            g.SmoothingMode = sm;
        }

        private string HitAt(Point p) { foreach (var h in _hits) if (h.Key.Contains(p)) return h.Value; return null; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (ListDragMove550(e)) return;   // 5.5: Zug in der Liste ziehen
            string h = HitAt(e.Location);
            if (h != _hover) { string was = _hover; _hover = h; Cursor = h != null ? Cursors.Hand : Cursors.Default; InvalidateFor580(was, h); }   // 5.8: in der Liste nur die Liste
            string tip = h == null ? null : Tip?.Invoke(h);
            if (tip != _tipFor) { _tipFor = tip; _tip.SetToolTip(this, tip ?? ""); }
        }

        public Func<string, string> Tip;

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_listDrag) return; _hover = null; _down = null; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _down = HitAt(e.Location);
            ListDragStart550(e);   // 5.5
            InvalidateFor580(null, _down);
            if (_down != null && e.Button == MouseButtons.Right) { Clicked?.Invoke(_down, true); _down = null; }
            else if (_down == null && e.Button == MouseButtons.Right) Clicked?.Invoke("side", true);   // 5.3: freie Stelle = Leiste anpassen
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (ListDragEnd550(e)) { _down = null; Invalidate(); return; }   // 5.5: abgelegt
            string h = HitAt(e.Location);
            string was = _down;
            if (e.Button == MouseButtons.Left && h != null && h == _down) Clicked?.Invoke(h, false);
            _down = null;
            InvalidateFor580(was, null);
        }
    }
}
