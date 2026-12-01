using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 Optik: Design „Digitalpult“ – wie die Studio-Ansicht am Tablet: fast schwarze Zuege, graue Tasten,
    /// Kanalfarbe als duenne Linie oben am Zug, Anzeigen in Cyan, Werte in Orange. Gehoert zur „Studio-Oberfläche“.
    /// </summary>
    internal static partial class Theme
    {
        public const int StyleDigital = 21;
        public static bool DigitalDesign => Design == StyleDigital;

        public static readonly Color DigitalCyan = Color.FromArgb(0x5f, 0xe3, 0xff), DigitalOrange = Color.FromArgb(0xff, 0x9a, 0x5c);
        public static readonly Color DigitalBlueTop = Color.FromArgb(0x46, 0x66, 0x9c), DigitalBlueBottom = Color.FromArgb(0x2a, 0x43, 0x70);

        private static void Designs500(int scheme)
        {
            if (DigitalDesign) DigitalColors(scheme);
        }

        /// <summary>Digitalpult: dunkle Zuege wie beim grossen Digitalpult, Tasten in Grau, Anzeigen Cyan.</summary>
        private static void DigitalColors(int scheme)
        {
            Color body, top, bottom;
            switch (scheme)
            {
                // 5.1.1: Zuege heller als der Grund und mit sichtbarer Kante – sonst verschwimmt alles im Schwarz
                case 1: body = C(0x07080a); top = C(0x22252a); bottom = C(0x17191c); break;   // dunkler
                case 2: body = C(0x15171a); top = C(0x31353b); bottom = C(0x24272c); break;   // heller
                default: body = C(0x0c0d0f); top = C(0x2a2d33); bottom = C(0x1c1f23); break;
            }
            Body = body; WindowTop = C(0x34, 0x38, 0x3e); WindowBottom = body; BarBg = C(0x23, 0x26, 0x2b);
            PanelTop = top; PanelBottom = bottom; PanelHighlight = Lighten(top, 0.16f); PanelEdge = C(0x3c, 0x41, 0x48);
            Text = C(0xf2, 0xf4, 0xf6); TextDim = C(0xc4, 0xca, 0xd2); TextFaint = C(0x7d, 0x85, 0x90);
            MenuBg = C(0x1c, 0x1f, 0x24); MenuHover = C(0x2e, 0x33, 0x3b); MenuBorder = C(0x3a, 0x40, 0x49); MenuSep = C(0x2c, 0x30, 0x37); MenuSepLight = MenuBg;
            KeyTop = C(0x61, 0x67, 0x6f); KeyBottom = C(0x3a, 0x3f, 0x46); KeyHoverTop = C(0x70, 0x77, 0x80); KeyHoverBottom = C(0x46, 0x4c, 0x54); KeyEdge = C(0x16, 0x18, 0x1b);
            Well = C(0x08, 0x09, 0x0b); WellHover = C(0x10, 0x12, 0x15); WellEdge = C(0x34, 0x38, 0x3e);
            BadgeBg = C(0x05, 0x06, 0x07); BadgeEdge = C(0x3a, 0x40, 0x49); LogoCap = DigitalOrange;
            ScaleTick = C(0x8a, 0x93, 0x9e); ScaleLabel = C(0xc8, 0xcf, 0xd8); EngraveText = C(0xaa, 0xb2, 0xbc);
            DispBg = C(0x04, 0x07, 0x0a); DispHover = C(0x0a, 0x0e, 0x13); DispEdgeHover = DigitalCyan; ScrollThumbHover = DigitalOrange;
            Primary = C(0xde, 0x5a, 0x20); PrimaryHover = C(0xf0, 0x6c, 0x30);
            LcdBg = C(0x04, 0x07, 0x0a); LcdText = DigitalCyan; ValueText = DigitalOrange;
        }

        /// <summary>5.1.1: Knopf des Digitalpults – hellgraue Kappe mit Rand, weisser Zeiger; gut sichtbar auf den dunklen Zuegen.</summary>
        private static void DigitalKnobBody(Graphics g, PointF c, float radius, float ca, float sa, bool hover)
        {
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            FillEllipse(g, Color.FromArgb(110, 0, 0, 0), c.X, c.Y + F(1.4f), radius + F(0.8f));
            var outer = new RectangleF(c.X - radius, c.Y - radius, radius * 2, radius * 2);
            using (var b = new LinearGradientBrush(new RectangleF(outer.X, outer.Y - 1, outer.Width, outer.Height + 2), hover ? C(0x8a9099) : C(0x787e87), C(0x3c4148), LinearGradientMode.Vertical))
                g.FillEllipse(b, outer);
            float ir = radius * 0.78f;
            var inner = new RectangleF(c.X - ir, c.Y - ir, ir * 2, ir * 2);
            using (var b = new LinearGradientBrush(new RectangleF(inner.X, inner.Y - 1, inner.Width, inner.Height + 2), hover ? C(0x5c626b) : C(0x4d535b), C(0x2a2e33), LinearGradientMode.Vertical))
                g.FillEllipse(b, inner);
            using (var pen = new Pen(Color.FromArgb(200, 0x10, 0x11, 0x13), Math.Max(1f, F(1)))) g.DrawEllipse(pen, outer);
            using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1f, F(0.8f)))) g.DrawArc(pen, inner, 200, 140);   // Glanz oben
            using (var pen = new Pen(Color.White, Math.Max(1.6f, F(2f))) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, c.X + ca * ir * 0.25f, c.Y + sa * ir * 0.25f, c.X + ca * radius * 0.9f, c.Y + sa * radius * 0.9f);
            g.SmoothingMode = sm;
        }

        /// <summary>Kanalfarbe als schmale Linie oben am Zug (wie das Namensfeld im Digitalpult).</summary>
        private static void PanelDeco500(Graphics g, RectangleF r, float rad, Color? tint)
        {
            if (!DigitalDesign || r.Width < F(14) || r.Height < F(14)) return;
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var c = tint ?? Color.FromArgb(0x5a, 0x60, 0x69);
            using (var b = new SolidBrush(c)) g.FillRectangle(b, r.X + rad * 0.6f, r.Y + F(0.5f), r.Width - rad * 1.2f, Math.Max(2f, F(2.2f)));
            using (var p = new Pen(Color.FromArgb(60, 255, 255, 255), 1f)) g.DrawLine(p, r.X + rad, r.Y + F(3.2f), r.Right - rad, r.Y + F(3.2f));
            g.SmoothingMode = sm;
        }
    }
}
