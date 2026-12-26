using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.13: Profi-Look – legt sich ueber jedes Design. Regeln: Flaechen neutral und flach; die Kanalfarbe steht nur noch als
    /// Kante, Nummer und Strich auf der Kappe; es leuchtet nur, was etwas zu sagen hat. Normale Zustaende (EQ, COMP, SIG) sind leise,
    /// Warnungen (MUTE, SOLO, PEAK) laut. Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell.
    /// </summary>
    internal static partial class Theme
    {
        public static bool ProLook;

        private static void ProColors(int scheme)
        {
            if (ProDesk) { DeskColors(scheme); return; }   // 5.14
            LcdText = Text; ValueText = Text; LcdBg = Well;
            if (IsLight) { LcdBg = C(0x22262b); LcdText = C(0xf1f3f5); return; }
            Color body, panel, line;
            switch (scheme)
            {
                case 1: body = C(0x0d1118); panel = C(0x1a202b); line = C(0x2c3544); break;   // Mitternacht
                case 2: body = C(0x1b1c1e); panel = C(0x2a2c2f); line = C(0x3d4044); break;   // Graphit
                default: body = C(0x0f1012); panel = C(0x1c1e21); line = C(0x2d3034); break;
            }
            Body = body; WindowTop = Lighten(body, 0.05f); WindowBottom = body; BarBg = body;
            PanelTop = Lighten(panel, 0.025f); PanelBottom = panel; PanelHighlight = Lighten(panel, 0.10f); PanelEdge = line;
            Text = C(0xeceef0); TextDim = C(0xa6acb4); TextFaint = C(0x6f767f);
            Well = Darken(panel, 0.42f); WellHover = Darken(panel, 0.25f); WellEdge = Darken(panel, 0.12f);
            DispBg = Well; DispHover = WellHover; DispEdge = WellEdge; DispEdgeHover = Lighten(line, 0.25f);
            Hole = Darken(panel, 0.62f); Slot = Darken(panel, 0.7f); SegOff = Darken(panel, 0.22f);
            KeyTop = Lighten(panel, 0.085f); KeyBottom = Lighten(panel, 0.055f);
            KeyHoverTop = Lighten(panel, 0.15f); KeyHoverBottom = Lighten(panel, 0.12f); KeyEdge = Lighten(panel, 0.135f);
            BtnTop = KeyTop; BtnBottom = KeyBottom; BtnHoverTop = KeyHoverTop; BtnHoverBottom = KeyHoverBottom; BtnEdge = KeyEdge;
            ScaleTick = Lighten(panel, 0.22f); ScaleLabel = C(0x868d96); EngraveText = C(0x767d86); RingOff = Lighten(panel, 0.16f);
            Chip = Lighten(panel, 0.09f); BadgeBg = panel; BadgeEdge = line; DivDark = body; DivLight = line; AddIdle = line;
            LcdBg = Well; LcdText = Text; ValueText = Text;
            MenuBg = Lighten(panel, 0.02f); MenuHover = Lighten(panel, 0.12f); MenuBorder = line; MenuSep = line; MenuSepLight = MenuBg;
        }

        private static readonly Color ProLow = Color.FromArgb(0x3f, 0xb8, 0x74), ProMid = Color.FromArgb(0xe3, 0xb3, 0x41), ProTop = Color.FromArgb(0xe5, 0x48, 0x4d);

        /// <summary>Kanalfarbe etwas ruhiger (weniger Saettigung), bleibt aber gut unterscheidbar.</summary>
        public static Color ProTone(Color c)
        {
            float l = Luma(c);
            var grey = Color.FromArgb(c.A, (int)(l * 255), (int)(l * 255), (int)(l * 255));
            return Mix(c, grey, 0.16f);
        }

        /// <summary>Unbeleuchtetes Pegel-Segment: im Profi-Look neutral, sonst leicht in der Farbe des Segments.</summary>
        public static Color Unlit(Color ground, Color seg, float t) => ProLook ? (IsLight && !ProDesk ? Mix(ground, seg, t * 0.4f) : SegOff) : Mix(ground, seg, t);
        /// <summary>„Was eigentlich laeuft“ hinter dem Pegel: im Profi-Look dezenter.</summary>
        public static Color GhostSeg(Color seg) => ProLook ? Mix(SegOff, MeterGhost, 0.5f) : Mix(MeterGhost, seg, 0.14f);

        /// <summary>Muss sofort auffallen – volle Farbe. Alles andere wird nur getoent.</summary>
        private static bool ProLoud(string text) => text != null && (text.StartsWith("MUTE", StringComparison.Ordinal) || text.StartsWith("SOLO", StringComparison.Ordinal) || text.StartsWith("STUMM", StringComparison.Ordinal));

        private static void ProPanel(Graphics g, RectangleF r, float rad)
        {
            if (ProDesk) { DeskPanel(g, r, rad); return; }
            FillVertical(g, r, PanelTop, PanelBottom, rad);
            StrokeRound(g, PanelEdge, 1f, RectangleF.Inflate(r, -0.5f, -0.5f), rad);
        }

        private static void ProKey(Graphics g, RectangleF r, string text, bool on, Color lit, bool hover, bool half)
        {
            if (ProDesk) { DeskKey(g, r, text, on, lit, hover, half); return; }
            float rad = F(3f);
            lit = ProTone(lit);
            Color fill, edge, fg;
            if (on && ProLoud(text)) { fill = hover ? Lighten(lit, 0.08f) : lit; edge = fill; fg = TextOn(lit); }
            else if (on) { fill = Mix(KeyBottom, lit, hover ? 0.34f : 0.26f); edge = Mix(KeyBottom, lit, 0.7f); fg = IsLight ? Darken(lit, 0.45f) : Lighten(lit, 0.42f); }
            else { fill = hover ? KeyHoverBottom : KeyBottom; edge = half ? Mix(KeyEdge, lit, 0.55f) : KeyEdge; fg = half ? Mix(TextDim, lit, 0.55f) : hover ? Text : TextDim; }
            FillRound(g, fill, r, rad);
            StrokeRound(g, edge, 1f, RectangleF.Inflate(r, -0.5f, -0.5f), rad);
            Label(g, text, r, Center, fg, KeyPx(g, text, r.Width));
        }

        private static void ProPlate(Graphics g, RectangleF r, Color bg)
        {
            if (ProDesk) { DeskPlateName(g, r, bg); return; }
            FillRound(g, Mix(KeyBottom, ProTone(bg), IsLight ? 0.22f : 0.15f), r, F(3));
        }

        private static void ProKnob(Graphics g, PointF c, float radius, float value, Color led, bool bipolar, bool hover, float ringOffset)
        {
            if (ProDesk) { DeskKnob(g, c, radius, value, led, bipolar, hover, ringOffset); return; }
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float rr = radius + F(Math.Max(2.6f, ringOffset * 0.62f)), pos = Math.Max(0f, Math.Min(1f, bipolar ? (value + 1f) / 2f : value));
            var ring = new RectangleF(c.X - rr, c.Y - rr, rr * 2, rr * 2);
            float w = Math.Max(1.4f, F(1.8f));
            using (var pen = new Pen(RingOff, w)) g.DrawArc(pen, ring, 135, 270);
            float from = bipolar ? 270f : 135f, to = 135f + 270f * pos;
            if (Math.Abs(to - from) > 1.5f) using (var pen = new Pen(ProTone(led), w)) g.DrawArc(pen, ring, Math.Min(from, to), Math.Abs(to - from));
            Color body = IsLight ? C(0x3a3f46) : Lighten(PanelBottom, hover ? 0.24f : 0.17f);
            FillEllipse(g, body, c.X, c.Y, radius);
            using (var pen = new Pen(IsLight ? C(0x2a2e33) : Lighten(PanelBottom, 0.30f), 1f)) g.DrawEllipse(pen, c.X - radius + 0.5f, c.Y - radius + 0.5f, radius * 2 - 1, radius * 2 - 1);
            double a = (135 + 270 * pos) * Math.PI / 180;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            using (var pen = new Pen(C(0xf4f5f7), Math.Max(1.5f, F(1.8f))) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, c.X + ca * radius * 0.38f, c.Y + sa * radius * 0.38f, c.X + ca * radius * 0.80f, c.Y + sa * radius * 0.80f);
            g.SmoothingMode = sm;
        }

        private static void ProCap(Graphics g, RectangleF r, bool master, bool hover, Color accent)
        {
            if (ProDesk) { DeskCap(g, r, master, hover, accent); return; }
            float rad = F(3);
            FillRound(g, Color.FromArgb(90, 0, 0, 0), new RectangleF(r.X, r.Y + F(2), r.Width, r.Height), rad);
            Color a = C(0xd9dce0), b = C(0xaeb3ba);
            if (hover) { a = C(0xeef0f2); b = C(0xc4c8ce); }
            FillVertical(g, r, a, b, rad);
            StrokeRound(g, C(0x0b0c0e), 1f, RectangleF.Inflate(r, -0.5f, -0.5f), rad);
            ProCapLine(g, r, master ? C(0x15171a) : accent);
        }

        /// <summary>Ein Strich ueber die Mitte der Kappe – zeigt den Wert und die Kanalfarbe.</summary>
        private static void ProCapLine(Graphics g, RectangleF r, Color c)
        {
            if (ProDesk) return;   // am Pult ist der Strich weiss
            float h = Math.Max(2f, (float)Math.Round(F(3f)));
            using (var b = Solid580(Darken(ProTone(c), 0.12f))) g.FillRectangle(b, r.X + 1f, (float)Math.Round(r.Y + r.Height / 2f - h / 2f), r.Width - 2f, h);
        }

        private static void ProLcd(Graphics g, RectangleF r, string text, Color c)
        {
            if (ProDesk) { DeskLcd(g, r, text, c); return; }
            FillRound(g, LcdBg, r, F(3));
            using (var b = Solid580(c)) Str(g, text, UiSemi(12f), b, r, Center);
        }

        /// <summary>SIG: kleiner Punkt und leise Schrift. PEAK: aus = kaum zu sehen, an = rotes Feld.</summary>
        private static void ProLens(Graphics g, RectangleF r, string text, Color c, bool on, float px)
        {
            if (ProDesk) { DeskLens(g, r, text, c, on, px); return; }
            bool alarm = text != "SIG";
            float rad = F(3);
            if (alarm)
            {
                FillRound(g, on ? ProTop : LcdBg, r, rad);
                using (var b = Solid580(on ? Color.White : IsLight ? C(0x7c848e) : TextFaint)) Str(g, text, UiSemi(px), b, r, Center);
                return;
            }
            FillRound(g, LcdBg, r, rad);
            float tw = TextWidth(g, text, UiSemi(px)), dot = F(2.6f), gap = F(5), x = r.X + (r.Width - tw - gap - dot * 2) / 2f;
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FillEllipse(g, on ? ProTone(c) : RingOff, x + dot, r.Y + r.Height / 2f, dot);
            g.SmoothingMode = sm;
            using (var b = Solid580(on ? (IsLight ? C(0xd0d5da) : TextDim) : IsLight ? C(0x7c848e) : TextFaint)) Str(g, text, UiSemi(px), b, new RectangleF(x + dot * 2 + gap, r.Y, tw + F(6), r.Height), Left);
        }

        private static void ProLed(Graphics g, float cx, float cy, float r, Color c, bool on)
        {
            if (ProDesk) { DeskLed(g, cx, cy, r * 0.8f, c, on); return; }
            FillEllipse(g, on ? ProTone(c) : RingOff, cx, cy, r * 0.8f);
        }

        /// <summary>Farben einer Taste in der Studio-Leiste: aus, getoent (aktiv) oder voll (STUMM, AUFNAHME).</summary>
        public static void ProSideKey(Color lit, bool loud, bool hover, out Color fill, out Color edge, out Color fg)
        {
            if (lit.IsEmpty) { fill = hover ? KeyHoverBottom : KeyBottom; edge = KeyEdge; fg = hover ? Text : TextDim; return; }
            lit = ProTone(lit);
            if (loud) { fill = lit; edge = lit; fg = TextOn(lit); return; }
            fill = Mix(KeyBottom, lit, hover ? 0.32f : 0.24f); edge = Mix(KeyBottom, lit, 0.7f); fg = IsLight ? Darken(lit, 0.45f) : Lighten(lit, 0.45f);
        }
    }
}
