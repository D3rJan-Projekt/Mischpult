using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.16: Ein fertig zusammengestelltes Pult.</summary>
    internal sealed class DeskPreset5160
    {
        public string Name, Hint;
        public int Metal, Cap;
        public bool RedMaster = true, Lit;

        public static readonly DeskPreset5160[] All =
        {
            new DeskPreset5160 { Name = "Klassiker", Hint = "Metall wie das Farbschema", Metal = 0, Cap = 0 },
            new DeskPreset5160 { Name = "Studio Schwarz", Hint = "Schwarz, silberne Kappen", Metal = 1, Cap = 0 },
            new DeskPreset5160 { Name = "Rundfunk Silber", Hint = "Silber, schwarze Kappen", Metal = 3, Cap = 1 },
            new DeskPreset5160 { Name = "Digitalpult bunt", Hint = "Anthrazit, farbige Displays", Metal = 2, Cap = 1, Lit = true },
            new DeskPreset5160 { Name = "Regie Blau", Hint = "Blau, weiße Kappen", Metal = 4, Cap = 2 },
            new DeskPreset5160 { Name = "Champagner", Hint = "Warm und hell, weiße Kappen", Metal = 5, Cap = 2 },
            new DeskPreset5160 { Name = "Kanalfarben", Hint = "Kappen und Displays bunt", Metal = 1, Cap = 3, Lit = true },
            new DeskPreset5160 { Name = "Nachtschicht", Hint = "Alles schwarz, keine rote Kappe", Metal = 1, Cap = 1, RedMaster = false },
        };
    }

    /// <summary>5.16: Fertige Pulte als kleine Bilder – Klick stellt das ganze Pult um.</summary>
    internal sealed class DeskGallery5160 : PultWin
    {
        public event Action<int> Pick;
        public event Action Back;
        public Func<int> Current;
        public Func<KeyValuePair<Color, bool>> Scheme;   // Metall „Wie Farbschema“ und ob es hell ist
        private readonly List<RectangleF> _rects = new List<RectangleF>();
        private RectangleF _back;
        private const float CardW = 176, CardH = 176, Gap = 12;
        private const int Cols = 4;

        public DeskGallery5160() : base("Fertige Pulte", 768, 454) { }

        protected override string ContentZone(Point p)
        {
            for (int i = 0; i < _rects.Count; i++) if (_rects[i].Contains(p)) return "d" + i;
            return _back.Contains(p) ? "back" : null;
        }

        protected override bool ContentDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return false;
            string z = ContentZone(e.Location);
            if (z == null) return false;
            if (z == "back") Back?.Invoke(); else Pick?.Invoke(int.Parse(z.Substring(1)));
            return true;
        }

        protected override void PaintContent(Graphics g, RectangleF r)
        {
            _rects.Clear();
            float cw = Theme.F(CardW), ch = Theme.F(CardH), gap = Theme.F(Gap);
            float x0 = r.X + (r.Width - (Cols * cw + (Cols - 1) * gap)) / 2f, y0 = r.Y + Theme.F(4);
            int now = Current?.Invoke() ?? -1;
            var sch = Scheme?.Invoke() ?? new KeyValuePair<Color, bool>(Theme.DeskSchemeMetal(0, false), false);
            for (int i = 0; i < DeskPreset5160.All.Length; i++)
            {
                var d = DeskPreset5160.All[i];
                var rc = new RectangleF(x0 + (i % Cols) * (cw + gap), y0 + (i / Cols) * (ch + gap), cw, ch);
                _rects.Add(rc);
                bool on = i == now, hover = Hover == "d" + i;
                Theme.FillRound(g, hover ? Theme.Lighten(Theme.Well, 0.10f) : Theme.Well, rc, Theme.F(5));
                Theme.DeskPreview(g, new RectangleF(rc.X + Theme.F(6), rc.Y + Theme.F(6), rc.Width - Theme.F(12), rc.Height - Theme.F(48)), d.Metal, d.Cap, d.RedMaster, d.Lit, sch.Key, sch.Value);
                Theme.StrokeRound(g, on ? Theme.Accent : hover ? Theme.TextDim : Theme.PanelEdge, Theme.F(on ? 2 : 1), rc, Theme.F(5));
                // Schrift auf der dunklen Karte: am hellen Pult die Farbe der Anzeigen
                Label(g, d.Name + (on ? "  ✓" : ""), new RectangleF(rc.X + Theme.F(9), rc.Bottom - Theme.F(38), rc.Width - Theme.F(18), Theme.F(18)), Theme.On(Theme.Well, 0), 10.5f, true);
                Label(g, d.Hint, new RectangleF(rc.X + Theme.F(9), rc.Bottom - Theme.F(20), rc.Width - Theme.F(18), Theme.F(14)), Theme.On(Theme.Well, 1), 8f);
            }
            _back = new RectangleF(r.Right - Theme.F(118), r.Bottom - Theme.F(28), Theme.F(114), Theme.F(24));
            Theme.DrawKey(g, _back, "WIE VORHER", false, Theme.Accent, Hover == "back");
            Label(g, "Klick: übernehmen. Metall, Kappen und Displays kannst du danach unter OPTIONEN → Aussehen einzeln ändern.",
                new RectangleF(r.X + Theme.F(6), r.Bottom - Theme.F(28), r.Width - Theme.F(134), Theme.F(24)), Theme.TextDim, 8.5f);
        }
    }

    internal static partial class Theme
    {
        /// <summary>Lesbare Schrift auf einer beliebigen Flaeche (0 = kraeftig, 1 = zurueckhaltend).</summary>
        public static Color On(Color bg, int dim) => bg.GetBrightness() > 0.5f ? (dim == 0 ? C(0x16181b) : C(0x3f454c)) : (dim == 0 ? C(0xf2f4f6) : C(0xa6acb4));

        private static readonly int[] PreviewCols = { 0xff5a52, 0x45e08c, 0x9a6bff, 0x4aa8ff };
        private static readonly float[] PreviewPos = { 0.78f, 0.52f, 0.66f, 0.36f, 0.6f }, PreviewLev = { 0.62f, 0.44f, 0.8f, 0.2f, 0.7f };

        /// <summary>Kleines Bild eines Pults: vier Kanaele, eine Blindplatte, MASTER. Unabhaengig vom gerade eingestellten Aussehen.</summary>
        public static void DeskPreview(Graphics g, RectangleF r, int metal, int cap, bool redMaster, bool lit, Color scheme, bool schemeLight)
        {
            bool own = metal > 0 && metal < DeskMetals.Length;
            Color m = own ? C(DeskMetals[metal]) : scheme;
            bool light = own ? metal == 3 || metal == 5 : schemeLight;
            int oldKind = DeskCapKind; bool oldRed = DeskRedMaster;
            var st = g.Save();
            try
            {
                DeskCapKind = cap; DeskRedMaster = redMaster;   // Farben der Kappen wie am echten Pult
                r = new RectangleF((float)Math.Round(r.X), (float)Math.Round(r.Y), (float)Math.Round(r.Width), (float)Math.Round(r.Height));
                g.SetClip(r, CombineMode.Intersect);
                using (var b = Grad580(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Lighten(m, 0.07f), Darken(m, 0.10f), LinearGradientMode.Vertical)) g.FillRectangle(b, r);
                DeskGrain(g, r, Point.Empty);
                float slot = (float)Math.Floor(r.Width / 6f);
                for (int i = 0; i < 6; i++)
                {
                    float x = r.X + i * slot, w = i == 5 ? r.Right - x : slot;
                    if (i > 0)
                    {
                        g.SmoothingMode = SmoothingMode.None;
                        using (var b = Solid580(Color.FromArgb(light ? 110 : 170, 0, 0, 0))) g.FillRectangle(b, x, r.Y, 1, r.Height);
                        using (var b = Solid580(Alpha(Color.White, light ? 150 : 30))) g.FillRectangle(b, x + 1, r.Y, 1, r.Height);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                    }
                    if (i == 4)   // Blindplatte
                    {
                        foreach (float sy in new[] { r.Y + F(5), r.Bottom - F(5) })
                            using (var b = Solid580(Color.FromArgb(light ? 90 : 150, 0, 0, 0))) g.FillEllipse(b, x + w / 2f - F(1.5f), sy - F(1.5f), F(3), F(3));
                        continue;
                    }
                    bool master = i == 5;
                    int k = master ? 4 : i;
                    Color col = master ? C(0xdbdfe4) : C(PreviewCols[i]);
                    // Display
                    var glass = new RectangleF(x + F(3), r.Y + F(4), w - F(6), F(26));
                    FillRound(g, C(0x060708), glass, F(2));
                    var name = new RectangleF(glass.X + 1, glass.Y + 1, glass.Width - 2, F(10));
                    if (lit)
                    {
                        using (var b = Solid580(Color.FromArgb(50, col))) g.FillRectangle(b, glass);
                        FillRound(g, col, name, F(1.5f));
                    }
                    else using (var b = Solid580(col)) g.FillRectangle(b, name.X, name.Bottom - Math.Max(1f, F(1.5f)), name.Width, Math.Max(1f, F(1.5f)));
                    using (var b = Solid580(lit ? TextOn(col) : C(0xe8ebee))) g.FillRectangle(b, name.X + name.Width * 0.22f, name.Y + F(4), name.Width * 0.56f, Math.Max(1f, F(1.6f)));
                    // Tasten
                    for (int t = 0; t < 2; t++)
                        FillRound(g, light ? C(0xe9ebed) : C(0x25272a), new RectangleF(x + F(3) + t * (w - F(5)) / 2f, r.Y + F(35), (w - F(9)) / 2f, F(6)), F(1));
                    // Schlitz, Pegel, Kappe
                    float top = r.Y + F(50), bot = r.Bottom - F(8), cx = x + w * 0.4f;
                    FillRound(g, C(0x030304), new RectangleF(cx - F(1), top, F(2), bot - top), F(1));
                    var led = new RectangleF((float)Math.Round(x + w - F(7)), top, (float)Math.Round(F(3)), bot - top);
                    g.SmoothingMode = SmoothingMode.None;
                    using (var b = Solid580(C(0x060708))) g.FillRectangle(b, led.X - 1, led.Y - 1, led.Width + 2, led.Height + 2);
                    float step = Math.Max(2f, (float)Math.Round(F(3))); int n = (int)(led.Height / step);
                    for (int q = 0; q < n; q++)
                    {
                        float at = (q + 0.5f) / n;
                        Color lc = at > PreviewLev[k] ? C(0x1c1f22) : at > 0.75f ? C(0xf0b43c) : C(0x44c878);
                        using (var b = Solid580(lc)) g.FillRectangle(b, led.X, led.Bottom - (q + 1) * step + 1, led.Width, step - 1);
                    }
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float cw = F(11), chh = F(19), y = bot - PreviewPos[k] * (bot - top);
                    DeskCap(g, new RectangleF((float)Math.Round(cx - cw / 2f), (float)Math.Round(y - chh / 2f), (float)Math.Round(cw), (float)Math.Round(chh)), master, false, col);
                }
            }
            finally { DeskCapKind = oldKind; DeskRedMaster = oldRed; g.Restore(st); }
            StrokeRound(g, Color.FromArgb(170, 0, 0, 0), 1f, r, F(1));
        }
    }
}
