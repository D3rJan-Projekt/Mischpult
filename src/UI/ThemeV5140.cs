using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.14: Profi-Look „Pult“ – wie echte Hardware: eine durchgehende, pulverbeschichtete Metallflaeche mit Rillen zwischen den
    /// Zuegen, oben je Zug ein schwarzes Glas-Display, gummierte Tasten mit Leuchtbalken, Drehgeber mit LED-Kranz, tiefe
    /// Faderschlitze mit hohen Kappen, aufgedruckte Beschriftung, Blindplatten im leeren Bereich, Metallkante am Rand.
    /// </summary>
    internal static partial class Theme
    {
        public static bool ProFlat;
        public static bool ProDesk => ProLook && !ProFlat;

        /// <summary>Wird gerade ein Zug gezeichnet? Dann liegt bis zu dieser Hoehe das Glas-Display (0 = keins).</summary>
        public static float DeskGlassBottom;
        public static Color DeskGlass = Color.FromArgb(0x08, 0x09, 0x0b), DeskGroove = Color.FromArgb(0x0c, 0x0d, 0x0e), DeskPrint = Color.FromArgb(0xcf, 0xd3, 0xd8);
        private static Color DeskSurf = Color.FromArgb(0x33, 0x35, 0x39);

        /// <summary>Metall „Wie Farbschema“: helles Pult, Mitternacht, Graphit oder Dunkel.</summary>
        internal static Color DeskSchemeMetal(int scheme, bool light) => light ? C(0xc3c6ca) : scheme == 1 ? C(0x2b3240) : scheme == 2 ? C(0x4a4c50) : C(0x34363a);

        private static void DeskColors(int scheme)
        {
            Color s;
            if (DeskMetal > 0 && DeskMetal < DeskMetals.Length) s = C(DeskMetals[DeskMetal]);   // 5.15: eigenes Metall
            else s = DeskSchemeMetal(scheme, IsLight);
            bool lt = IsLight;
            DeskSurf = s; DeskVer++;
            DeskGroove = lt ? C(0x55595e) : Darken(s, 0.78f);
            DeskPrint = lt ? C(0x24282d) : C(0xd3d7dc);
            DeskGlass = C(0x08090b);
            Body = s; WindowTop = Lighten(s, 0.05f); WindowBottom = s; BarBg = Darken(s, lt ? 0.06f : 0.18f);
            PanelTop = Lighten(s, 0.04f); PanelBottom = s; PanelHighlight = Lighten(s, lt ? 0.6f : 0.16f); PanelEdge = DeskGroove;
            Text = lt ? C(0x1b1e22) : C(0xf1f3f5); TextDim = lt ? C(0x3f454c) : C(0xb9bec5); TextFaint = lt ? C(0x5d646c) : C(0x949aa2);
            EngraveText = TextDim;
            Well = DeskGlass; WellHover = C(0x14171b); WellEdge = C(0x000000);
            DispBg = DeskGlass; DispHover = C(0x15181c); DispEdge = C(0x2b2f35); DispEdgeHover = C(0x5a616a);
            Hole = C(0x050607); Slot = C(0x030304); SegOff = C(0x191c1f);
            KeyTop = lt ? C(0xeceef0) : C(0x26282b); KeyBottom = lt ? C(0xd6d9dd) : C(0x191b1d);
            KeyHoverTop = lt ? C(0xffffff) : C(0x36393d); KeyHoverBottom = lt ? C(0xe6e8eb) : C(0x26282b); KeyEdge = lt ? C(0x70757b) : C(0x0a0b0c);
            BtnTop = KeyTop; BtnBottom = KeyBottom; BtnHoverTop = KeyHoverTop; BtnHoverBottom = KeyHoverBottom; BtnEdge = KeyEdge;
            ScaleTick = lt ? C(0x4a5057) : C(0x9aa0a8); ScaleLabel = lt ? C(0x33383e) : C(0xb4b9c0); RingOff = lt ? C(0x8b9097) : C(0x16181a);
            Chip = C(0x2a2e33); BadgeBg = DeskGlass; BadgeEdge = DeskGroove; DivDark = DeskGroove; DivLight = PanelHighlight; AddIdle = TextFaint;
            LcdBg = DeskGlass; LcdText = C(0xeef1f4); ValueText = lt ? C(0x1b1e22) : C(0xf1f3f5);
            if (!lt)
            {
                MenuBg = C(0x232528); MenuHover = C(0x34373b); MenuBorder = C(0x0c0d0e); MenuSep = C(0x3a3d41); MenuSepLight = MenuBg;
            }
        }

        // ---------------------------------------------------------------- Flaeche
        private static Bitmap _deskNoise;

        /// <summary>Feines Korn der Pulverbeschichtung (128 px Kachel, einmal erzeugt).</summary>
        private static Bitmap DeskNoise
        {
            get
            {
                if (_deskNoise != null) return _deskNoise;
                const int n = 128;
                var rnd = new Random(5140);
                var bmp = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int v = rnd.Next(-9, 10), a = Math.Abs(v);
                        bmp.SetPixel(x, y, v < 0 ? Color.FromArgb(a, 0, 0, 0) : Color.FromArgb(a, 255, 255, 255));
                    }
                return _deskNoise = bmp;
            }
        }

        public static void DeskGrain(Graphics g, RectangleF area, Point origin)
        {
            using (var tb = new TextureBrush(DeskNoise, WrapMode.Tile))
            {
                tb.TranslateTransform(-(origin.X % 128), -(origin.Y % 128));
                g.FillRectangle(tb, area);
            }
        }

        /// <summary>Ein Zug: keine Karte, nur die durchgehende Flaeche mit Licht- und Schattenkante an den Rillen.</summary>
        private static void DeskPanel(Graphics g, RectangleF r, float rad)
        {
            if (DeskGlassBottom > 0)   // Kanalzug
            {
                var sm = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.None;
                using (var b = Solid580(Alpha(Color.White, IsLight ? 150 : 26))) g.FillRectangle(b, 0, 0, 1, r.Bottom + F(8));
                using (var b = Solid580(Color.FromArgb(IsLight ? 40 : 70, 0, 0, 0))) g.FillRectangle(b, r.Right + 1, 0, 2, r.Bottom + F(8));
                g.SmoothingMode = sm;
                return;
            }
            DeskPlate(g, r, true);
        }

        /// <summary>Aufgeschraubte Platte (Studio-Leiste, Blindplatte).</summary>
        public static void DeskPlate(Graphics g, RectangleF r, bool screws)
        {
            FillVertical(g, r, PanelTop, PanelBottom, F(3));
            StrokeRound(g, DeskGroove, Math.Max(1f, F(1.2f)), r, F(3));
            using (var p = Pen580(Alpha(Color.White, IsLight ? 170 : 34), 1f)) g.DrawLine(p, r.X + F(4), r.Y + 1.5f, r.Right - F(4), r.Y + 1.5f);
        }

        /// <summary>Innensechskant-Schraube, schwarz.</summary>
        public static void DeskScrew(Graphics g, float cx, float cy)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = F(4f);
            FillEllipse(g, Color.FromArgb(90, 0, 0, 0), cx, cy + F(0.8f), r + F(0.6f));
            using (var b = new LinearGradientBrush(new RectangleF(cx - r, cy - r - 1, r * 2, r * 2 + 2), C(0x5a5e64), C(0x1b1d1f), LinearGradientMode.ForwardDiagonal)) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3 + 0.4; pts[i] = new PointF(cx + (float)Math.Cos(a) * r * 0.5f, cy + (float)Math.Sin(a) * r * 0.5f); }
            using (var b = Solid580(C(0x060708))) g.FillPolygon(b, pts);
            g.SmoothingMode = sm;
        }

        /// <summary>Glas-Display oben im Zug, darunter Name, Apps und Geraet; Lichtband in der Kanalfarbe unter dem Namen.</summary>
        private static void DeskDisplay(Graphics g, RectangleF panel, Color col)
        {
            float bottom = DeskGlassBottom;
            if (bottom <= 0) return;
            var r = new RectangleF((float)Math.Round(F(4)), (float)Math.Round(F(6)), (float)Math.Round(panel.Right - F(3)) - (float)Math.Round(F(4)), 0);
            r.Height = (float)Math.Round(bottom) - r.Y;
            DeskInset(g, r, F(3));
            DeskLitGlass(g, r, col);   // 5.15
        }

        /// <summary>Schwarzes Fenster, in die Flaeche eingelassen: oben Schatten, unten Lichtkante.</summary>
        private static void DeskInset(Graphics g, RectangleF r, float rad)
        {
            FillRound(g, Color.FromArgb(IsLight ? 120 : 150, 0, 0, 0), RectangleF.Inflate(r, 1f, 1f), rad + 1f);
            FillRound(g, DeskGlass, r, rad);
            using (var p = Pen580(Alpha(Color.White, IsLight ? 200 : 44), 1f)) g.DrawLine(p, r.X + rad, r.Bottom + 1.5f, r.Right - rad, r.Bottom + 1.5f);
        }

        /// <summary>Schriftfarbe auf einem Display: am hellen Pult ist die Flaeche hell, das Glas aber schwarz.</summary>
        public static Color OnDisp(Color c) => !ProDesk || !IsLight ? c : c == Text ? LcdText : c == TextDim ? C(0xa6acb4) : c == TextFaint ? C(0x7f868f) : c;

        private static bool OnGlass(RectangleF r) => DeskGlassBottom > 0 && r.Bottom <= DeskGlassBottom + 1f;

        private static void DeskWell(Graphics g, RectangleF r, bool hover)
        {
            if (!OnGlass(r)) DeskInset(g, r, F(3));
            if (hover) FillRound(g, WellHover, RectangleF.Inflate(r, -1f, -1f), F(3));
        }

        private static void DeskPlateName(Graphics g, RectangleF r, Color bg)
        {
            if (DeskLit) { DeskLitName(g, r, bg); return; }   // 5.15
            // Lichtband unter dem Namen, wie bei beschreibbaren Anzeigen am grossen Pult
            var band = new RectangleF(r.X, (float)Math.Round(r.Bottom), r.Width, Math.Max(2f, (float)Math.Round(F(3))));
            using (var b = Solid580(bg)) g.FillRectangle(b, band);
            using (var b = Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(0, bg), Color.FromArgb(70, bg), LinearGradientMode.Vertical)) g.FillRectangle(b, r);
        }

        /// <summary>Rille quer ueber den ganzen Zug – die Reihen laufen so ueber das ganze Pult durch.</summary>
        private static void DeskEngrave(Graphics g, float x1, float x2, float y)
        {
            if (DeskGlassBottom > 0) { x1 = 0; x2 += F(14); }
            y = (float)Math.Round(y);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = Solid580(Color.FromArgb(IsLight ? 90 : 130, 0, 0, 0))) g.FillRectangle(b, x1, y, x2 - x1, 1);
            using (var b = Solid580(Alpha(Color.White, IsLight ? 150 : 28))) g.FillRectangle(b, x1, y + 1, x2 - x1, 1);
            g.SmoothingMode = sm;
        }

        /// <summary>Fuge zwischen Bedienfeld und Faderbank.</summary>
        public static void DeskSeam(Graphics g, float w, float y)
        {
            y = (float)Math.Round(y);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            float h = Math.Max(2f, (float)Math.Round(F(2)));
            using (var b = Solid580(DeskGroove)) g.FillRectangle(b, 0, y - 1, w, h);
            using (var b = Solid580(Alpha(Color.White, IsLight ? 190 : 46))) g.FillRectangle(b, 0, y - 1 + h, w, 1);
            g.SmoothingMode = sm;
        }

        // ---------------------------------------------------------------- Tasten
        /// <summary>Taste ohne Schrift: Fassung, Kappe, Lichtkante. full = ganze Kappe leuchtet.</summary>
        public static void DeskKeyBody(Graphics g, RectangleF r, bool hover, Color lit, bool full)
        {
            float rad = F(3);
            FillRound(g, IsLight ? C(0x62676d) : C(0x08090a), r, rad);
            using (var p = Pen580(Alpha(Color.White, IsLight ? 170 : 36), 1f)) g.DrawLine(p, r.X + rad, r.Bottom + 0.5f, r.Right - rad, r.Bottom + 0.5f);
            var c = RectangleF.Inflate(r, -1f, -1f);
            Color a = hover ? KeyHoverTop : KeyTop, b2 = hover ? KeyHoverBottom : KeyBottom;
            if (full) { a = Lighten(lit, hover ? 0.38f : 0.26f); b2 = Darken(lit, 0.10f); }
            FillVertical(g, c, a, b2, Math.Max(1f, rad - 1f));
            using (var p = Pen580(Alpha(Color.White, full ? 110 : IsLight ? 220 : 40), 1f)) g.DrawLine(p, c.X + rad, c.Y + 0.5f, c.Right - rad, c.Y + 0.5f);
            if (full) StrokeRound(g, Alpha(lit, 80), F(1.6f), RectangleF.Inflate(r, F(1f), F(1f)), rad + F(1));
        }

        private static void DeskKey(Graphics g, RectangleF r, string text, bool on, Color lit, bool hover, bool half)
        {
            bool full = on && ProLoud(text);
            DeskKeyBody(g, r, hover, lit, full);
            if (string.IsNullOrEmpty(text)) return;
            Color fg = full ? TextOn(lit) : on ? (IsLight ? Darken(lit, 0.45f) : Lighten(lit, 0.45f)) : half ? Mix(TextDim, lit, 0.6f) : hover ? Text : IsLight ? C(0x2c3136) : C(0xc6cbd1);
            var tr = r;
            if (!full)
            {
                // Leuchtbalken oben in der Kappe
                float bw = (float)Math.Round(Math.Min(F(18), r.Width * 0.5f)), bh = Math.Max(2f, (float)Math.Round(F(2)));
                var bar = new RectangleF((float)Math.Round(r.X + (r.Width - bw) / 2f), (float)Math.Round(r.Y + F(r.Height < F(19) ? 2f : 3f)), bw, bh);
                using (var b = Solid580(on ? lit : half ? Mix(C(0x0a0b0c), lit, 0.5f) : IsLight ? C(0x9da2a8) : C(0x0a0b0c))) g.FillRectangle(b, bar);
                if (on) { using (var b = Solid580(Alpha(lit, 60))) g.FillRectangle(b, RectangleF.Inflate(bar, 1f, 1f)); using (var b = Solid580(Lighten(lit, 0.25f))) g.FillRectangle(b, bar); }
                tr = new RectangleF(r.X, r.Y + F(2f), r.Width, r.Height - F(1.5f));
            }
            Label(g, text, tr, Center, fg, KeyPx(g, text, r.Width));
        }

        // ---------------------------------------------------------------- Drehgeber
        private static void DeskKnob(Graphics g, PointF c, float radius, float value, Color led, bool bipolar, bool hover, float ringOffset)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float pos = Math.Max(0f, Math.Min(1f, bipolar ? (value + 1f) / 2f : value));
            // LED-Kranz
            float rr = radius + F(ringOffset >= 6f ? 5f : ringOffset >= 5f ? 4.4f : 3.4f);
            int n = radius < F(8) ? 9 : 13;
            float dr = Math.Max(0.9f, F(1.25f));
            float at = pos * (n - 1), mid = (n - 1) / 2f;
            for (int i = 0; i < n; i++)
            {
                double a = (135 + 270.0 * i / (n - 1)) * Math.PI / 180;
                float x = c.X + (float)Math.Cos(a) * rr, y = c.Y + (float)Math.Sin(a) * rr;
                bool on = bipolar ? (i >= Math.Min(at, mid) - 0.5f && i <= Math.Max(at, mid) + 0.5f) : i <= at + 0.01f;
                FillEllipse(g, on ? Lighten(led, 0.18f) : RingOff, x, y, dr);
            }
            // Schatten, Gummimantel, Deckel
            FillEllipse(g, Color.FromArgb(70, 0, 0, 0), c.X + F(0.6f), c.Y + F(2.2f), radius + F(0.6f));
            FillEllipse(g, Color.FromArgb(90, 0, 0, 0), c.X + F(0.3f), c.Y + F(1.2f), radius + F(0.2f));
            var or = new RectangleF(c.X - radius, c.Y - radius, radius * 2, radius * 2);
            using (var b = new LinearGradientBrush(RectangleF.Inflate(or, 1, 1), C(0x54585d), C(0x0c0d0e), LinearGradientMode.ForwardDiagonal)) g.FillEllipse(b, or);
            using (var p = new Pen(Color.FromArgb(120, 0, 0, 0), 1f))   // Riffelung
                for (int i = 0; i < 20; i++)
                {
                    double a = i * Math.PI / 10;
                    float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    g.DrawLine(p, c.X + ca * radius * 0.84f, c.Y + sa * radius * 0.84f, c.X + ca * radius * 0.99f, c.Y + sa * radius * 0.99f);
                }
            float ir = radius * 0.78f;
            var inr = new RectangleF(c.X - ir, c.Y - ir, ir * 2, ir * 2);
            using (var b = new LinearGradientBrush(RectangleF.Inflate(inr, 1, 1), hover ? C(0x5b6066) : C(0x474b50), hover ? C(0x2c2f33) : C(0x1d1f22), LinearGradientMode.Vertical)) g.FillEllipse(b, inr);
            using (var p = new Pen(Color.FromArgb(90, 255, 255, 255), 1f)) g.DrawArc(p, inr, 205, 130);
            double ang = (135 + 270 * pos) * Math.PI / 180;
            float cx = (float)Math.Cos(ang), sx = (float)Math.Sin(ang);
            using (var p = new Pen(C(0xffffff), Math.Max(1.6f, F(2f))))
                g.DrawLine(p, c.X + cx * radius * 0.28f, c.Y + sx * radius * 0.28f, c.X + cx * radius * 0.92f, c.Y + sx * radius * 0.92f);
            g.SmoothingMode = sm;
        }

        // ---------------------------------------------------------------- Fader
        private static void DeskSlot(Graphics g, RectangleF r)
        {
            float w = Math.Max(3f, (float)Math.Round(F(4)));
            var s = new RectangleF((float)Math.Round(r.X + r.Width / 2f - w / 2f), r.Y, w, r.Height);
            FillRound(g, Color.FromArgb(IsLight ? 60 : 80, 0, 0, 0), RectangleF.Inflate(s, F(1.5f), F(1.5f)), F(3));
            FillRound(g, C(0x020203), s, w / 2f);
            using (var p = Pen580(Alpha(Color.White, IsLight ? 210 : 52), 1f)) g.DrawLine(p, s.Right + 0.5f, s.Y + F(3), s.Right + 0.5f, s.Bottom - F(3));
        }

        private static readonly float[] CapPos = { 0f, 0.05f, 0.13f, 0.44f, 0.50f, 0.56f, 0.87f, 0.95f, 1f };
        private static readonly int[] CapGrey = { 0x8d9196, 0xe2e5e8, 0xb9bdc2, 0x6d7176, 0x4c4f53, 0x858a8f, 0xc9cdd1, 0xeef0f2, 0x5e6266 };
        private static readonly int[] CapRed = { 0x8a2a2c, 0xf0908c, 0xd8504c, 0x8e2426, 0x651719, 0xa62d2e, 0xdf5a55, 0xf59b96, 0x5c1517 };

        private static void DeskCap(Graphics g, RectangleF r, bool master, bool hover, Color accent)
        {
            float rad = F(2.5f);
            // weicher Schatten auf der Pultflaeche
            FillRound(g, Color.FromArgb(38, 0, 0, 0), new RectangleF(r.X - F(1.5f), r.Y + F(2), r.Width + F(3), r.Height + F(4)), rad + F(2));
            FillRound(g, Color.FromArgb(60, 0, 0, 0), new RectangleF(r.X - F(0.5f), r.Y + F(1.5f), r.Width + F(1), r.Height + F(2)), rad + F(1));
            var cols = DeskCapColors(master, hover, accent, out Color mark);   // 5.15: Farbe waehlbar
            using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 0.5f, r.Width, r.Height + 1f), cols[0], cols[cols.Length - 1], LinearGradientMode.Vertical))
            {
                b.InterpolationColors = new ColorBlend { Colors = cols, Positions = CapPos };
                FillRound(g, b, r, rad);
            }
            // Seiten etwas dunkler, damit die Kappe rund wirkt
            using (var b = Solid580(Color.FromArgb(46, 0, 0, 0))) { g.FillRectangle(b, r.X, r.Y + rad, F(1.5f), r.Height - rad * 2); g.FillRectangle(b, r.Right - F(1.5f), r.Y + rad, F(1.5f), r.Height - rad * 2); }
            StrokeRound(g, C(0x060708), 1f, r, rad);
            // Strich
            float h = Math.Max(2f, (float)Math.Round(F(2))), y = (float)Math.Round(r.Y + r.Height / 2f - h / 2f);
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = Solid580(mark.GetBrightness() > 0.5f ? Color.FromArgb(150, 0, 0, 0) : Color.FromArgb(150, 255, 255, 255))) g.FillRectangle(b, r.X + 1, y - 1, r.Width - 2, h + 2);
            using (var b = Solid580(mark)) g.FillRectangle(b, r.X + 1, y, r.Width - 2, h);
            g.SmoothingMode = sm;
        }

        // ---------------------------------------------------------------- Anzeigen
        /// <summary>Eingelassene LED mit aufgedruckter Beschriftung.</summary>
        private static void DeskLens(Graphics g, RectangleF r, string text, Color c, bool on, float px)
        {
            var f = UiSemi(px);
            float tw = TextWidth(g, text, f), d = F(3.2f), gap = F(4), x = r.X + (r.Width - tw - gap - d * 2) / 2f, cy = r.Y + r.Height / 2f;
            DeskLed(g, x + d, cy, d, c, on);
            using (var b = Solid580(on && text != "SIG" ? Lighten(c, 0.2f) : TextDim)) Str(g, text, f, b, new RectangleF(x + d * 2 + gap, r.Y, tw + F(6), r.Height), Left);
        }

        private static void DeskLed(Graphics g, float cx, float cy, float r, Color c, bool on)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FillEllipse(g, C(0x050607), cx, cy, r + F(1));
            if (on) FillEllipse(g, Alpha(c, 60), cx, cy, r + F(2.2f));
            FillEllipse(g, on ? c : Mix(C(0x15171a), c, 0.22f), cx, cy, r);
            FillEllipse(g, Color.FromArgb(on ? 170 : 50, 255, 255, 255), cx - r * 0.25f, cy - r * 0.35f, r * 0.36f);
            g.SmoothingMode = sm;
        }

        private static void DeskLcd(Graphics g, RectangleF r, string text, Color c)
        {
            DeskInset(g, r, F(3));
            using (var b = Solid580(c)) Str(g, text, UiSemi(12.5f), b, r, Center);
        }

        // ---------------------------------------------------------------- Leerer Bereich
        /// <summary>Blindplatten rechts neben den Zuegen: geschlossen, verschraubt, mit Lueftungsschlitzen – wie bei einem nicht voll bestueckten Pult.</summary>
        public static void DeskBlanks(Graphics g, RectangleF area, float pitch, float seamY)
        {
            float x = area.X; bool brand = !DeskBrandShown;   // 5.15: Schriftzug abschaltbar
            while (x < area.Right - 1)
            {
                float w = Math.Min(pitch, area.Right - x);
                if (area.Right - x - w < pitch * 0.45f) w = area.Right - x;
                DeskBlank(g, new RectangleF(x, area.Y, w, area.Height));
                if (!brand && w >= F(76) && area.Height > F(300)) { DeskBrand(g, new RectangleF(x, area.Y, w, area.Height)); brand = true; }
                x += w;
            }
        }

        /// <summary>Aufgedruckter Schriftzug, senkrecht auf der ersten Blindplatte.</summary>
        private static void DeskBrand(Graphics g, RectangleF r)
        {
            // 5.15: eigener Text; lange Texte werden kleiner
            string big = string.IsNullOrWhiteSpace(DeskBrandText) ? "MISCHPULT" : DeskBrandText.Trim().ToUpperInvariant(), small = string.IsNullOrWhiteSpace(DeskBrandText) ? "D3R_JAN" : "MISCHPULT · D3R_JAN";
            float px = 17f, sp = F(5f), sp2 = F(2.2f);
            var f = Ui(px, FontStyle.Bold); var f2 = UiSemi(9f);
            float w1 = MeasureSpaced(g, big, f, sp), w2 = MeasureSpaced(g, small, f2, sp2), room = r.Height - F(100);
            while (w1 > room && px > 8f) { px -= 1f; sp *= 0.92f; f = Ui(px, FontStyle.Bold); w1 = MeasureSpaced(g, big, f, sp); }
            var st = g.Save();
            g.TranslateTransform(r.X + r.Width / 2f, r.Bottom - F(44));
            g.RotateTransform(-90);
            DrawSpaced(g, big, f, Alpha(DeskPrint, 210), 0, -F(16), sp);
            DrawSpaced(g, small, f2, Alpha(DeskPrint, 130), F(1), F(8), sp2);
            if (w1 - w2 > F(20)) using (var b = Solid580(Accent)) g.FillRectangle(b, w2 + F(8), F(13), w1 - w2 - F(10), Math.Max(1f, F(1.5f)));
            g.Restore(st);
        }

        public static void DeskBlank(Graphics g, RectangleF r)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            float gw = Math.Max(2f, (float)Math.Round(F(2)));
            using (var b = Solid580(DeskGroove)) g.FillRectangle(b, (float)Math.Round(r.Right - gw), r.Y, gw, r.Height);
            using (var b = Solid580(Alpha(Color.White, IsLight ? 150 : 26))) g.FillRectangle(b, r.X, r.Y, 1, r.Height);
            g.SmoothingMode = sm;
            float m = F(11);
            if (r.Width < F(34) || r.Height < F(80)) return;
            DeskScrew(g, r.X + m, r.Y + m); DeskScrew(g, r.Right - m - gw, r.Y + m);
            DeskScrew(g, r.X + m, r.Bottom - m); DeskScrew(g, r.Right - m - gw, r.Bottom - m);
        }
    }
}
