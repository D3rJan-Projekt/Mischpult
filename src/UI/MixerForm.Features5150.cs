using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.15: Pult selbst zusammenstellen (Metall, Kappen, farbige Displays, Blindplatten, Schriftzug), Mini-Pult und Schnell-Fenster im Pult-Look.</summary>
    internal sealed partial class MixerForm
    {
        internal static void ApplyDeskStatics5150(MixerSettings s)
        {
            Theme.DeskVer++;
            Theme.DeskMetal = Math.Max(0, Math.Min(Theme.DeskMetalNames.Length - 1, s.DeskMetal));
            Theme.DeskCapKind = Math.Max(0, Math.Min(Theme.DeskCapNames.Length - 1, s.DeskCap));
            Theme.DeskRedMaster = !s.DeskRedMasterOff;
            Theme.DeskLitOn = s.DeskLitOn;
            Theme.DeskBlanksShown = !s.DeskBlanksOff;
            Theme.DeskBrandShown = !s.DeskBrandOff;
            Theme.DeskBrandText = s.DeskBrandText;
            Theme.DeskSmallOn = !s.DeskSmallOff;
        }

        private static void DeskDemo5150(MixerSettings s)
        {
            string e(string n) => Environment.GetEnvironmentVariable("MISCHPULT_DEMO_" + n);
            if (int.TryParse(e("DESKMETAL"), out int m)) s.DeskMetal = m;
            if (int.TryParse(e("DESKCAP"), out int c)) s.DeskCap = c;
            if (DemoOn("DESKLIT")) s.DeskLitOn = true;
            if (DemoOn("DESKBLANKSOFF")) s.DeskBlanksOff = true;
            if (DemoOn("DESKBRANDOFF")) s.DeskBrandOff = true;
            if (DemoOn("DESKREDOFF")) s.DeskRedMasterOff = true;
            if (!string.IsNullOrEmpty(e("DESKBRAND"))) s.DeskBrandText = e("DESKBRAND");
        }

        /// <summary>Etwas am Pult aendern: merken, uebernehmen, alles neu zeichnen.</summary>
        internal void SetDesk5150(Action<MixerSettings> change)
        {
            change(_settings);
            ApplyDeskStatics5150(_settings);
            if (_settings.ProLookOn) SetProLook5130(true); else ScheduleSave();
            _mini?.Invalidate();
            if (_quick != null && _quick.Visible) _quick.Invalidate();
        }

        private bool DeskShown5150() => _settings.ProLookOn && !_settings.ProFlatOn;

        private void AddDesk5150(SPage p)
        {
            p.Choice("Metall", () => _settings.DeskMetal == 0 ? "Farbe des Pults kommt vom Farbschema: Dunkel, Mitternacht (blau) oder Graphit; helle Designs werden hellgrau."
                    : "Eigene Farbe des Pults: " + Theme.DeskMetalNames[Theme.DeskMetal] + (Theme.DeskMetal == 3 || Theme.DeskMetal == 5 ? " – mit dunkler Schrift, auch die Fenster werden hell." : "."),
                Theme.DeskMetalNames, () => Theme.DeskMetal, i => SetDesk5150(s => s.DeskMetal = i)).Visible = DeskShown5150;
            p.Choice("Kappen am Pult", () => _settings.DeskCap == 3 ? "Jede Faderkappe in der Farbe ihres Kanals." : "Alle Faderkappen: " + Theme.DeskCapNames[Theme.DeskCapKind] + ".",
                Theme.DeskCapNames, () => Theme.DeskCapKind, i => SetDesk5150(s => s.DeskCap = i)).Visible = DeskShown5150;
            p.Toggle("Ausgänge mit roter Kappe", "Die Fader von MASTER und den Ausgängen haben eine rote Kappe, damit man sie sofort findet. Aus = gleiche Kappen wie die Kanäle.",
                () => !_settings.DeskRedMasterOff, v => SetDesk5150(s => s.DeskRedMasterOff = !v)).Visible = DeskShown5150;
            p.Toggle("Farbige Displays", "Das Namensdisplay jedes Zugs leuchtet ganz in der Kanalfarbe, wie an großen Digitalpulten – so findest du einen Kanal schneller. Aus = schwarzes Display mit farbigem Strich. Standard aus.",
                () => _settings.DeskLitOn, v => SetDesk5150(s => s.DeskLitOn = v)).Visible = DeskShown5150;
            p.Toggle("Blindplatten", "Verschraubte Platten, wo kein Zug steckt. Aus = glatte Fläche.",
                () => !_settings.DeskBlanksOff, v => SetDesk5150(s => s.DeskBlanksOff = !v)).Visible = DeskShown5150;
            p.Toggle("Schriftzug auf dem Pult", () => "Aufgedruckt im freien Bereich rechts neben den Kanälen: „" + BrandText5150 + "“. Ist kein Platz frei, sieht man ihn nicht.",
                () => !_settings.DeskBrandOff, v => SetDesk5150(s => s.DeskBrandOff = !v)).Visible = DeskShown5150;
            var b = p.Button("Eigener Schriftzug", "Zum Beispiel der Name deines Studios. Leer lassen = MISCHPULT.", "Ändern …", r => AskBrand5150(), () => BrandText5150);
            b.Visible = DeskShown5150;
            b.Enabled = () => !_settings.DeskBrandOff;
            p.Toggle("Mini-Pult und Schnell-Fenster wie das Pult", "Mini-Pult und das kleine Fader-Fenster am Symbol neben der Uhr bekommen Metall, Displays, Fader-Kappen und LED-Pegel wie das große Pult. Aus = wie bisher.",
                () => !_settings.DeskSmallOff, v => SetDesk5150(s => s.DeskSmallOff = !v)).Visible = DeskShown5150;
        }

        private string BrandText5150 => string.IsNullOrWhiteSpace(_settings.DeskBrandText) ? "MISCHPULT" : _settings.DeskBrandText.Trim().ToUpperInvariant();

        private void AskBrand5150()
        {
            using (var dlg = new InputDialog("Schriftzug", "Text auf dem Pult (z. B. „Mein Studio“, leer = MISCHPULT):", _settings.DeskBrandText ?? "", 24))
            {
                if (dlg.ShowDialog(_settingsWin ?? (IWin32Window)this) != DialogResult.OK) return;
                string t = string.IsNullOrWhiteSpace(dlg.Value) ? null : dlg.Value.Trim();
                SetDesk5150(s => s.DeskBrandText = t);
            }
        }

        // ---------------------------------------------------------------- Schnell-Fenster
        private sealed partial class QuickPopup
        {
            private static bool Desk => Theme.DeskSmall;
            private readonly Theme.DeskBack _back5150 = new Theme.DeskBack();
            protected override void Dispose(bool disposing) { if (disposing) _back5150.Dispose(); base.Dispose(disposing); }

            private Rectangle DeskTrack(int i)
            {
                var c = Col(i);
                int top = c.Y + HeadH + Theme.Px(22), bottom = MuteRect(i).Y - Theme.Px(48);
                return new Rectangle(c.X + c.Width / 2 - Theme.Px(10), top, Theme.Px(8), Math.Max(Theme.Px(40), bottom - top));
            }

            private void PaintDesk5150(Graphics g)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append(_hover).Append('/').Append(_drag);
                for (int i = 0; i < _items.Count; i++)
                    sb.Append('|').Append((_items[i] as ChannelConfig)?.Name).Append(';').Append((_items[i] as ChannelConfig)?.Color ?? 0).Append(';').Append((int)(PosOf(i) * 1000)).Append(MuteOf(i) ? 'm' : '-').Append(ValueOf(i));
                _back5150.Draw(g, ClientSize, Theme.F(2), sb.ToString(), PaintStill5150);
                for (int i = 0; i < _items.Count; i++)
                {
                    _shownLevel.TryGetValue(i, out var lv);
                    Theme.DeskLedLit(g, LedRect(i), MeterBallistics.Iec(MeterBallistics.ToDb(lv)), 0f, false, MuteOf(i));
                }
            }

            private RectangleF LedRect(int i) { var tr = DeskTrack(i); return new RectangleF(Col(i).Right - Theme.F(14), tr.Y - Theme.F(8), Theme.F(6), tr.Height + Theme.F(16)); }
            private string ValueOf(int i)
            {
                var c = _items[i] as ChannelConfig; var md = c == null ? _m.DefaultDevice : null;
                return c != null ? FaderLaw.FormatDb(c.Fader) : OutputStrip.DbMode && md != null ? (OutputStrip.DbPos(md) <= 0f ? "-∞ dB" : OutputStrip.OutDbText(md.VolumeDb)) : (int)Math.Round(PosOf(i) * 100) + " %";
            }

            private void PaintStill5150(Graphics g)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    var col = Col(i);
                    var c = _items[i] as ChannelConfig;
                    Color cc = c != null ? Color.FromArgb(255, Color.FromArgb(c.Color)) : Color.FromArgb(0xdb, 0xdf, 0xe4);
                    bool mute = MuteOf(i), hover = _hover == i || _drag == i;
                    if (i > 0) Theme.DeskGrooveV(g, col.X, Theme.F(3), OpenRect.Y - Theme.F(5));
                    Theme.DeskNameLcd(g, new RectangleF(col.X + Theme.F(4), col.Y + Theme.F(2), col.Width - Theme.F(7), HeadH - Theme.F(4)), c?.Name ?? "MASTER", cc, mute, false, 9f);

                    var tr = DeskTrack(i);
                    // Skala, Schlitz, Pegel
                    using (var pen = Theme.Pen580(Theme.Alpha(Theme.ScaleTick, 170)))
                        for (int k = 0; k <= 4; k++) { float ty = (float)Math.Round(tr.Y + tr.Height * k / 4f); g.DrawLine(pen, tr.X - Theme.F(10), ty, tr.X - Theme.F(4), ty); }
                    Theme.DeskSlotV(g, new RectangleF(tr.X, tr.Y - Theme.F(8), tr.Width, tr.Height + Theme.F(16)));
                    Theme.DeskLedOff(g, LedRect(i), false);
                    float cw = Theme.F(20), ch = Theme.F(34), y = tr.Bottom - PosOf(i) * tr.Height;
                    var cap = new RectangleF((float)Math.Round(tr.X + tr.Width / 2f - cw / 2f), (float)Math.Round(y - ch / 2f), cw, ch);
                    Theme.DrawFaderCap(g, cap, c == null, hover, cc);

                    var mr = MuteRect(i);
                    Theme.DeskValueLcd(g, new RectangleF(mr.X, mr.Y - Theme.F(21), mr.Width, Theme.F(16)), ValueOf(i), 8.5f);
                    Theme.DrawKey(g, mr, "MUTE", mute, Theme.MuteRed, false);
                }
                Theme.DeskGrooveH(g, Theme.F(2), ClientSize.Width - Theme.F(2), OpenRect.Y - Theme.F(5));
                Theme.DrawKey(g, OpenRect, "PULT ÖFFNEN", false, Theme.Accent, _hover == -2);
            }
        }
    }
}
