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
                case 1: body = C(0x060708); top = C(0x16181b); bottom = C(0x0d0e10); break;   // dunkler
                case 2: body = C(0x15171a); top = C(0x26292e); bottom = C(0x1b1d21); break;   // heller
                default: body = C(0x0b0c0e); top = C(0x1c1e22); bottom = C(0x121315); break;
            }
            Body = body; WindowTop = C(0x30, 0x34, 0x3a); WindowBottom = body; BarBg = C(0x26, 0x29, 0x2e);
            PanelTop = top; PanelBottom = bottom; PanelHighlight = Lighten(top, 0.14f); PanelEdge = C(0x25, 0x28, 0x2d);
            Text = C(0xf2, 0xf4, 0xf6); TextDim = C(0xc4, 0xca, 0xd2); TextFaint = C(0x7d, 0x85, 0x90);
            MenuBg = C(0x1c, 0x1f, 0x24); MenuHover = C(0x2e, 0x33, 0x3b); MenuBorder = C(0x3a, 0x40, 0x49); MenuSep = C(0x2c, 0x30, 0x37); MenuSepLight = MenuBg;
            KeyTop = C(0x61, 0x67, 0x6f); KeyBottom = C(0x3a, 0x3f, 0x46); KeyHoverTop = C(0x70, 0x77, 0x80); KeyHoverBottom = C(0x46, 0x4c, 0x54); KeyEdge = C(0x16, 0x18, 0x1b);
            Well = C(0x05, 0x06, 0x07); WellHover = C(0x0b, 0x0c, 0x0e); WellEdge = C(0x23, 0x26, 0x2b);
            BadgeBg = C(0x05, 0x06, 0x07); BadgeEdge = C(0x3a, 0x40, 0x49); LogoCap = DigitalOrange;
            ScaleTick = C(0x8a, 0x93, 0x9e); ScaleLabel = C(0xc8, 0xcf, 0xd8); EngraveText = C(0xaa, 0xb2, 0xbc);
            DispBg = C(0x04, 0x07, 0x0a); DispHover = C(0x0a, 0x0e, 0x13); DispEdgeHover = DigitalCyan; ScrollThumbHover = DigitalOrange;
            Primary = C(0xde, 0x5a, 0x20); PrimaryHover = C(0xf0, 0x6c, 0x30);
            LcdBg = C(0x04, 0x07, 0x0a); LcdText = DigitalCyan; ValueText = DigitalOrange;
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
