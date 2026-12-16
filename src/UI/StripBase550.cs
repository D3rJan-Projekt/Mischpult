using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>5.5: Beschreibung ganz unten in jedem Zug (wie Klebeband am Pult) und kurzes Aufleuchten, wenn man ihn in der Liste anklickt.</summary>
    internal abstract partial class StripBase
    {
        /// <summary>Zeile fuer Beschreibungen – an, sobald ein Zug eine hat (alle Zuege bekommen sie, damit die Fader fluchten).</summary>
        public static bool DescRow;
        /// <summary>Hoehe der Zeile (unskaliert).</summary>
        public const float DescRowH = 32f;
        /// <summary>So viel (unskaliert) braucht die Zeile mit Abstand.</summary>
        public static float DescRowSpace => DescRow ? DescRowH + 5f : 0f;

        protected RectangleF DescRect { get; private set; }

        /// <summary>Beschreibung dieses Zugs (eigene oder null).</summary>
        public string DescText => Mixer?.DescOf550(this);

        /// <summary>Farbe fuer die Zug-Liste der Studio-Leiste.</summary>
        public Color ListColor550 => Color.FromArgb(255, AccentColor);

        private bool _spot550;
        /// <summary>Kurz hervorheben (Rahmen in der Akzentfarbe).</summary>
        public bool Spot550
        {
            get => _spot550;
            set { if (_spot550 == value) return; _spot550 = value; InvalidateChrome(); }
        }

        /// <summary>Aus DoLayout: Platz unten fuer die Beschreibung (gibt die neue Unterkante fuer Wert und Fader zurueck).</summary>
        private float LayoutDesc550(float bottom, float w)
        {
            if (!DescRow) { DescRect = RectangleF.Empty; return bottom; }
            float h = Theme.F(DescRowH);
            DescRect = new RectangleF(Theme.F(8), (float)Math.Round(bottom - h), w - Theme.F(17), (float)Math.Round(h));
            return DescRect.Y - Theme.F(5);
        }

        private void DrawDesc550(Graphics g)
        {
            var r = DescRect;
            if (r.IsEmpty) return;
            string t = DescText;
            bool hv = HoverZone == "desc";
            if (string.IsNullOrEmpty(t))
            {
                // leeres Feld: nur angedeutet, mit der Maus darauf „+ Beschreibung“
                if (hv)
                {
                    Theme.DrawWell(g, r, true);
                    Theme.Label(g, "+ Beschreibung", r, Theme.Center, Theme.TextDim, 8f);
                }
                else Theme.StrokeRound(g, Theme.Alpha(Theme.PanelEdge, 110), 1f, r, Theme.F(4));
                return;
            }
            Theme.DrawWell(g, r, hv);
            var inner = RectangleF.Inflate(r, -Theme.F(3), -Theme.F(1.5f));
            float size = 8.5f;
            var font = Theme.Ui(size, FontStyle.Bold);
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord })   // zwei Zeilen erlaubt
            {
                // so klein, dass es in zwei Zeilen passt (hoechstens bis 7 pt)
                while (size > 7f && g.MeasureString(t, font, (int)Math.Max(10f, inner.Width), sf).Height > inner.Height + Theme.F(1)) { size -= 0.5f; font = Theme.Ui(size, FontStyle.Bold); }
                using (var b = new SolidBrush(Dimmed ? Theme.TextFaint : Theme.Text))
                    Theme.Str(g, t, font, b, inner, sf);
            }
        }

        private void DrawSpot550(Graphics g)
        {
            if (!_spot550) return;
            var sm = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = RectangleF.Inflate(PanelRect, -Theme.F(1.5f), -Theme.F(1.5f));
            Theme.StrokeRound(g, Theme.Alpha(Theme.Accent, 90), Theme.F(5), r, Theme.PanelRad);
            Theme.StrokeRound(g, Theme.Accent, Theme.F(2), r, Theme.PanelRad);
            g.SmoothingMode = sm;
        }

        private string DescTip550()
        {
            string t = DescText;
            return string.IsNullOrEmpty(t) ? "Beschreibung – was dieser Zug macht (z. B. „Fader = Chat im Kopfhörer“)\nKlick: schreiben" : "Beschreibung: " + t + "\nKlick: ändern  ·  Rechtsklick: löschen";
        }
    }
}
