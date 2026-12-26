using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>5.15: Profi-Look „Pult“ einstellbar – Metall, Kappen, farbige Displays, Blindplatten, Schriftzug – und Teile fuer Mini-Pult und Schnell-Fenster.</summary>
    internal static partial class Theme
    {
        public static int DeskMetal, DeskCapKind;
        public static bool DeskRedMaster = true, DeskLitOn, DeskBlanksShown = true, DeskBrandShown = true, DeskSmallOn = true;
        public static string DeskBrandText;

        public static readonly string[] DeskMetalNames = { "Wie Farbschema", "Schwarz", "Anthrazit", "Silber", "Blau", "Champagner" };
        public static readonly string[] DeskCapNames = { "Silber", "Schwarz", "Weiß", "Kanalfarbe" };
        private static readonly int[] DeskMetals = { 0, 0x1d1e20, 0x34363a, 0xb6babf, 0x20344f, 0xc9bca4 };

        /// <summary>Helles Metall braucht dunkle Schrift – dann gilt die helle Grundlage.</summary>
        private static bool DeskMetalLight => DeskMetal == 3 || DeskMetal == 5;
        public static bool DeskLit => ProDesk && DeskLitOn;
        /// <summary>Mini-Pult und Schnell-Fenster wie das grosse Pult zeichnen?</summary>
        public static bool DeskSmall => ProDesk && DeskSmallOn;

        // ---------------------------------------------------------------- Kappen
        private static readonly int[] CapBlack = { 0x4b4e52, 0x8e9297, 0x4a4d51, 0x1f2123, 0x131415, 0x27292c, 0x505357, 0x7d8186, 0x111213 };
        private static readonly int[] CapWhite = { 0xc2c5c8, 0xffffff, 0xf3f4f5, 0xc7cacd, 0xa9acb0, 0xd6d8da, 0xf7f8f9, 0xffffff, 0x9a9da1 };

        /// <summary>Verlauf einer Kappe von oben nach unten; mark = Farbe des Strichs.</summary>
        private static Color[] DeskCapColors(bool master, bool hover, Color accent, out Color mark)
        {
            mark = Color.White;
            var cols = new Color[CapGrey.Length];
            bool red = master && DeskRedMaster;
            var src = red ? CapRed : DeskCapKind == 1 ? CapBlack : DeskCapKind == 2 ? CapWhite : CapGrey;
            if (!red && DeskCapKind == 2) mark = C(0x111214);
            if (!red && DeskCapKind == 3)
            {
                var c = Color.FromArgb(255, ProTone(accent));
                for (int i = 0; i < cols.Length; i++)
                {
                    float f = (CapGrey[i] & 255) / (float)0xc4;   // Helligkeit der Silberkappe an dieser Stelle
                    cols[i] = f >= 1f ? Lighten(c, Math.Min(0.6f, (f - 1f) * 2.4f)) : Darken(c, (1f - f) * 0.92f);
                }
                if (TextOn(c).GetBrightness() < 0.5f) mark = C(0x111214);
            }
            else for (int i = 0; i < cols.Length; i++) cols[i] = C(src[i]);
            if (hover) for (int i = 0; i < cols.Length; i++) cols[i] = Lighten(cols[i], 0.16f);
            return cols;
        }

        /// <summary>Kappe eines waagerechten Faders (Mini-Pult): gleiche Form, um 90 Grad gedreht.</summary>
        public static void DeskCapH(Graphics g, RectangleF r, bool master, bool hover, Color accent)
        {
            float rad = F(2.5f);
            FillRound(g, Color.FromArgb(46, 0, 0, 0), new RectangleF(r.X - F(1), r.Y + F(1.5f), r.Width + F(2), r.Height + F(2.5f)), rad + F(1));
            var cols = DeskCapColors(master, hover, accent, out Color mark);
            using (var b = new LinearGradientBrush(new RectangleF(r.X - 0.5f, r.Y, r.Width + 1f, r.Height), cols[0], cols[cols.Length - 1], LinearGradientMode.Horizontal))
            {
                b.InterpolationColors = new ColorBlend { Colors = cols, Positions = CapPos };
                FillRound(g, b, r, rad);
            }
            StrokeRound(g, C(0x060708), 1f, r, rad);
            float w = Math.Max(2f, (float)Math.Round(F(2))), x = (float)Math.Round(r.X + r.Width / 2f - w / 2f);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = Solid580(mark.GetBrightness() > 0.5f ? Color.FromArgb(150, 0, 0, 0) : Color.FromArgb(150, 255, 255, 255))) g.FillRectangle(b, x - 1, r.Y + 1, w + 2, r.Height - 2);
            using (var b = Solid580(mark)) g.FillRectangle(b, x, r.Y + 1, w, r.Height - 2);
            g.SmoothingMode = sm;
        }

        // ---------------------------------------------------------------- Farbige Displays
        /// <summary>Hinterleuchtetes Namensfeld in der Kanalfarbe.</summary>
        private static void DeskLitName(Graphics g, RectangleF r, Color bg)
        {
            FillRound(g, Color.FromArgb(46, bg), RectangleF.Inflate(r, F(1.5f), F(1.5f)), F(3.5f));
            FillVertical(g, r, Lighten(bg, 0.12f), Darken(bg, 0.10f), F(2.5f));
            using (var p = Pen580(Alpha(Color.White, 90), 1f)) g.DrawLine(p, r.X + F(3), r.Y + 0.5f, r.Right - F(3), r.Y + 0.5f);
        }

        /// <summary>Schimmer der Kanalfarbe auf dem restlichen Glas.</summary>
        private static void DeskLitGlass(Graphics g, RectangleF r, Color col)
        {
            if (!DeskLit || r.Width < 2 || r.Height < 2) return;
            using (var b = Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(58, col), Color.FromArgb(10, col), LinearGradientMode.Vertical)) g.FillRectangle(b, RectangleF.Inflate(r, -1f, -1f));
        }

        // ---------------------------------------------------------------- Teile fuer Mini-Pult und Schnell-Fenster
        /// <summary>Zaehlt mit jeder Farb- oder Pult-Aenderung hoch: fertige Bilder der kleinen Fenster gelten dann nicht mehr.</summary>
        public static int DeskVer;

        /// <summary>Fertiges Bild eines kleinen Fensters: alles ausser den leuchtenden Pegel-LEDs. Neu gezeichnet wird es nur, wenn sich sig aendert.</summary>
        internal sealed class DeskBack : IDisposable
        {
            private Bitmap _bmp; private Size _sz; private int _ver = -1; private string _sig;
            internal int Builds;
            public void Draw(Graphics g, Size sz, float rad, string sig, Action<Graphics> paint)
            {
                if (sz.Width < 1 || sz.Height < 1) return;
                if (_bmp == null || _sz != sz || _ver != DeskVer || _sig != sig)
                {
                    if (_bmp == null || _sz != sz) { Dispose(); _bmp = new Bitmap(sz.Width, sz.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }
                    using (var bg = Graphics.FromImage(_bmp)) { Setup(bg); DeskWindow(bg, sz, rad); paint(bg); }
                    _sz = sz; _ver = DeskVer; _sig = sig; Builds++;
                }
                var cm = g.CompositingMode;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(_bmp, new Rectangle(0, 0, sz.Width, sz.Height), 0, 0, sz.Width, sz.Height, GraphicsUnit.Pixel);
                g.CompositingMode = cm;
            }
            public void Dispose() { _bmp?.Dispose(); _bmp = null; }
        }

        /// <summary>Metallflaeche eines kleinen Fensters mit Lichtkante und Rand.</summary>
        private static void DeskWindow(Graphics g, Size sz, float rad)
        {
            var all = new RectangleF(0, 0, sz.Width, sz.Height);
            using (var b = Grad580(new RectangleF(0, -1, sz.Width, sz.Height + 2), PanelTop, PanelBottom, LinearGradientMode.Vertical)) g.FillRectangle(b, all);
            DeskGrain(g, all, Point.Empty);
            var e = new RectangleF(0.5f, 0.5f, sz.Width - 1.5f, sz.Height - 1.5f);
            StrokeRound(g, IsLight ? C(0x55595e) : C(0x050607), Math.Max(1f, F(1.4f)), e, rad);
            StrokeRound(g, Alpha(Color.White, IsLight ? 150 : 40), 1f, RectangleF.Inflate(e, -F(1.4f), -F(1.4f)), Math.Max(1f, rad - F(1)));
        }

        public static void DeskGrooveH(Graphics g, float x1, float x2, float y)
        {
            y = (float)Math.Round(y);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = Solid580(Color.FromArgb(IsLight ? 90 : 130, 0, 0, 0))) g.FillRectangle(b, x1, y, x2 - x1, 1);
            using (var b = Solid580(Alpha(Color.White, IsLight ? 150 : 28))) g.FillRectangle(b, x1, y + 1, x2 - x1, 1);
            g.SmoothingMode = sm;
        }

        public static void DeskGrooveV(Graphics g, float x, float y1, float y2)
        {
            x = (float)Math.Round(x);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = Solid580(Color.FromArgb(IsLight ? 110 : 170, 0, 0, 0))) g.FillRectangle(b, x, y1, 1, y2 - y1);
            using (var b = Solid580(Alpha(Color.White, IsLight ? 150 : 28))) g.FillRectangle(b, x + 1, y1, 1, y2 - y1);
            g.SmoothingMode = sm;
        }

        /// <summary>Kleines Namensdisplay: schwarzes Glas, Schrift, Lichtband (oder ganz in Kanalfarbe). text ohne value-Schrift = Name.</summary>
        public static void DeskNameLcd(Graphics g, RectangleF r, string text, Color col, bool dim, bool value, float px)
        {
            DeskInset(g, r, F(3));
            if (dim) col = Darken(col, 0.5f);
            bool lit = DeskLit && !value;
            var tr = new RectangleF(r.X + F(3), r.Y, r.Width - F(6), r.Height);
            if (lit) DeskLitName(g, RectangleF.Inflate(r, -F(1.5f), -F(1.5f)), col);
            else
            {
                float h = Math.Max(2f, (float)Math.Round(F(2.5f)));
                var sm = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.None;
                using (var b = Solid580(col)) g.FillRectangle(b, (float)Math.Round(r.X + F(3)), (float)Math.Round(r.Bottom - F(2) - h), (float)Math.Round(r.Width - F(6)), h);
                g.SmoothingMode = sm;
                tr.Height -= F(3.5f);
            }
            Color fg = lit ? TextOn(col) : dim && !value ? C(0x8a9098) : LcdText;
            using (var sf = new StringFormat(Center) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var b = Solid580(fg)) Str(g, text ?? "", value ? UiSemi(px) : Fit(g, text ?? "", tr.Width, px, 6.5f, FontStyle.Bold), b, tr, sf);
        }

        /// <summary>Kleine Anzeige fuer einen Wert.</summary>
        public static void DeskValueLcd(Graphics g, RectangleF r, string text, float px)
        {
            DeskInset(g, r, F(2.5f));
            using (var b = Solid580(LcdText)) Str(g, text ?? "", UiSemi(px), b, r, Center);
        }

        private static void DeskLedGrid(ref RectangleF r, bool horizontal, out float seg, out float step, out int n)
        {
            r = new RectangleF((float)Math.Round(r.X), (float)Math.Round(r.Y), (float)Math.Round(r.Width), (float)Math.Round(r.Height));
            seg = Math.Max(2f, (float)Math.Round(F(3)));
            float gap = Math.Max(1f, (float)Math.Round(F(1)));
            step = seg + gap;
            n = Math.Max(4, (int)(((horizontal ? r.Width : r.Height) + gap) / step));
        }

        /// <summary>Pegel aus einzelnen LEDs hinter schwarzem Glas: Fassung und dunkle LEDs (liegt im fertigen Bild).</summary>
        public static void DeskLedOff(Graphics g, RectangleF r, bool horizontal)
        {
            DeskLedGrid(ref r, horizontal, out float seg, out float step, out int n);
            FillRound(g, C(0x050607), RectangleF.Inflate(r, F(1.5f), F(1.5f)), F(2));
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var off = Solid580(C(0x1a1d20)))
                for (int i = 0; i < n; i++)
                    if (horizontal) g.FillRectangle(off, r.X + i * step, r.Y, seg, r.Height); else g.FillRectangle(off, r.X, r.Bottom - i * step - seg, r.Width, seg);
            g.SmoothingMode = sm;
        }

        /// <summary>Nur die leuchtenden LEDs; frac und pre = 0..1 (Laenge), pre = vor dem Fader.</summary>
        public static void DeskLedLit(Graphics g, RectangleF r, float frac, float pre, bool horizontal, bool dim)
        {
            if (frac <= 0f && pre <= 0f) return;
            DeskLedGrid(ref r, horizontal, out float seg, out float step, out int n);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var gh = Solid580(C(0x3a4046)))
            using (var gr = Solid580(dim ? Darken(MeterGreen, 0.5f) : MeterGreen))
            using (var ye = Solid580(dim ? Darken(MeterYellow, 0.5f) : MeterYellow))
            using (var re = Solid580(dim ? Darken(MeterRed, 0.5f) : MeterRed))
                for (int i = 0; i < n; i++)
                {
                    float at = (i + 0.5f) / n;
                    if (at > frac && at > pre) break;
                    var b = at <= frac ? (at > 0.92f ? re : at > 0.75f ? ye : gr) : gh;
                    if (horizontal) g.FillRectangle(b, r.X + i * step, r.Y, seg, r.Height); else g.FillRectangle(b, r.X, r.Bottom - i * step - seg, r.Width, seg);
                }
            g.SmoothingMode = sm;
        }

        /// <summary>Waagerechter Faderschlitz.</summary>
        public static void DeskSlotH(Graphics g, float x1, float x2, float cy)
        {
            float h = Math.Max(3f, (float)Math.Round(F(3.5f)));
            var s = new RectangleF(x1, (float)Math.Round(cy - h / 2f), x2 - x1, h);
            FillRound(g, Color.FromArgb(IsLight ? 60 : 80, 0, 0, 0), RectangleF.Inflate(s, F(1.5f), F(1.5f)), F(3));
            FillRound(g, C(0x020203), s, h / 2f);
            using (var p = Pen580(Alpha(Color.White, IsLight ? 210 : 52), 1f)) g.DrawLine(p, s.X + F(3), s.Bottom + 0.5f, s.Right - F(3), s.Bottom + 0.5f);
        }

        public static void DeskSlotV(Graphics g, RectangleF r) => DeskSlot(g, r);

        /// <summary>Taste, die beim Einschalten ganz leuchtet (z. B. „M“).</summary>
        public static void DeskKeyLoud(Graphics g, RectangleF r, string text, bool on, Color lit, bool hover)
        {
            DeskKeyBody(g, r, hover, lit, on);
            Label(g, text, r, Center, on ? TextOn(lit) : hover ? Text : IsLight ? C(0x2c3136) : C(0xc6cbd1), KeyPx(g, text, r.Width));
        }

        /// <summary>Freier Bereich rechts der Zuege: Blindplatten und/oder Schriftzug, je nach Einstellung.</summary>
        public static void DeskFree(Graphics g, RectangleF area, float pitch)
        {
            if (DeskBlanksShown) DeskBlanks(g, area, pitch, 0);
            else if (DeskBrandShown && area.Width >= F(60) && area.Height > F(300)) DeskBrand(g, new RectangleF(area.X, area.Y, Math.Min(pitch, area.Width), area.Height));
        }
    }
}
