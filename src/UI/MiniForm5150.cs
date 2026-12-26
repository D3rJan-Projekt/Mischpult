using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    internal sealed partial class MiniForm
    {
        // ================================================================ 5.15: Mini-Pult im Profi-Look „Pult“
        private static bool Desk => Theme.DeskSmall;
        private readonly Theme.DeskBack _back5150 = new Theme.DeskBack();
        /// <summary>Breite des Fensters: mit Displays und Kappen etwas mehr.</summary>
        private int WantW => Theme.Px(Desk ? 340 : 300);
        private RectangleF LcdRect(Rectangle row) => new RectangleF(Theme.F(9), row.Y + Theme.F(6), Theme.F(84), row.Height - Theme.F(12));

        private void PaintDesk5150(Graphics g)
        {
            // fertiges Bild: neu nur, wenn sich Stellung, Name, Maus oder Zustand aendert – je Bild kommen nur die leuchtenden LEDs dazu
            var sb = _sig5150; sb.Clear();
            sb.Append(_hoverRow).Append('/').Append(_hoverPart).Append('/').Append(_dragRow);
            foreach (var r in _rows) sb.Append('|').Append(r.Id).Append(';').Append(r.Name).Append(';').Append(r.Color.ToArgb()).Append(';').Append((int)(r.Pos * 1000)).Append(r.Mute ? 'm' : '-').Append(r.Badge).Append(';').Append(_hoverRow == r.Id || _dragRow == r.Id ? r.Value : null);
            _back5150.Draw(g, ClientSize, Theme.F(4), sb.ToString(), PaintStill5150);
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                float f = 0f, pre = 0f;
                if (_meters.TryGetValue(row.Id, out var m)) f = Math.Max(m.FracL, m.FracR);
                if (Theme.GhostOn && _preMeters.TryGetValue(row.Id, out var pm)) pre = Math.Max(pm.FracL, pm.FracR);
                Theme.DeskLedLit(g, LedRect(RowRect(i)), f, pre, true, row.Mute);
            }
        }

        private readonly System.Text.StringBuilder _sig5150 = new System.Text.StringBuilder(256);
        private RectangleF LedRect(Rectangle rr) { var tr = TrackRect(rr); return new RectangleF(tr.X, rr.Bottom - Theme.F(11), tr.Width, Theme.F(5)); }

        private void PaintStill5150(Graphics g)
        {
            // Kopf: aufgedruckt
            Theme.DrawSpaced(g, "MISCHPULT", Theme.Ui(10f, FontStyle.Bold), Theme.DeskPrint, Theme.F(12), Theme.F(8), Theme.F(2f));
            using (var b = Theme.Solid580(Theme.TextFaint))
                Theme.Str(g, "made by " + Program.Author, Theme.Ui(8.5f), b, new RectangleF(Theme.F(112), 0, Theme.F(120), HeadH), Theme.Left);
            DrawHeadButton(g, ExpandRect, "expand");
            DrawHeadButton(g, CloseRect, "close");

            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var rr = RowRect(i);
                bool hover = _hoverRow == row.Id || _dragRow == row.Id, drag = _dragRow == row.Id;
                Theme.DeskGrooveH(g, Theme.F(2), Width - Theme.F(2), rr.Y);

                // Display: Name – unter der Maus der Wert
                bool val = hover && row.Value != null;
                Theme.DeskNameLcd(g, LcdRect(rr), val ? row.Value : row.Name, row.Color, row.Mute, val, val ? 11f : 10.5f);

                // Pegel-LEDs unter dem Schlitz
                var tr = TrackRect(rr);
                Theme.DeskLedOff(g, LedRect(rr), true);

                // Fader
                float cy = tr.Y + tr.Height / 2f, pos = Math.Max(0, Math.Min(1, row.Pos));
                Theme.DeskSlotH(g, tr.X - Theme.F(6), tr.Right + Theme.F(6), cy);
                float cw = Theme.F(26), ch = Theme.F(17);
                Theme.DeskCapH(g, new RectangleF((float)Math.Round(tr.X + tr.Width * pos - cw / 2f), (float)Math.Round(cy - ch / 2f), cw, ch), row.Id == "master", hover && (drag || _hoverPart == "track"), row.Color);

                Theme.DeskKeyLoud(g, MuteRect(rr), "M", row.Mute, Theme.MuteRed, _hoverRow == row.Id && _hoverPart == "mute");
                if (row.Badge != null)   // DUCK, LEISER, PTT: klein unter der Taste
                {
                    var br = new RectangleF(Width - Theme.F(46), rr.Bottom - Theme.F(13), Theme.F(44), Theme.F(10));
                    using (var b = Theme.Solid580(Theme.IsLight ? Theme.Darken(Theme.WarnText, 0.25f) : Theme.WarnText))
                        Theme.Str(g, row.Badge, Theme.Fit(g, row.Badge, br.Width, 7.5f, 6f), b, br, Theme.Center);
                }
            }
        }
    }
}
