using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.7: Der Zug „ZG01 FX“ – Effekt aus der ZGDeck-Bibliothek waehlen und an/aus, Szenen 1–4 (Bank A–D) laden,
    /// die drei Stimm-Effekte des ZG01 einzeln schalten (VC = Verwandler, FX = Radio/Tremolo, HALL) und der
    /// Fader regelt den Hall-Anteil. Der Pegel zeigt das Mikro nach den Effekten.
    /// </summary>
    internal sealed partial class Zg01Strip
    {
        private bool _revAsked;
        private readonly RectangleF[] _scn = new RectangleF[4];
        private RectangleF _bankRect, _vcBtn, _vfxBtn, _revBtn;
        private string _lastFx;   // zuletzt benutzter Effekt (fuer „Effekt an“)

        private static readonly string[] Banks = { "A", "B", "C", "D" };
        private int Bank => Mixer.ZgBank570(_zg);
        private string SlotOf(int i) => (Bank * 4 + i + 1).ToString(CultureInfo.InvariantCulture);
        private bool SceneFilled(string slot) { foreach (var s in _zg.Scenes) if (s == slot) return true; return false; }
        private bool AnyFx => !string.IsNullOrEmpty(_zg.Fx) || _zg.VcOn || _zg.VfxOn || _zg.RevOn;

        private void LayoutFx570(float w)
        {
            float x = Theme.F(8), iw = w - Theme.F(17);
            _nameRect = new RectangleF(x, Theme.F(12), iw, Theme.F(24));
            _infoRect = new RectangleF(x, Theme.F(42), iw, Theme.F(44));
            _stateBtn = new RectangleF(x, Theme.F(90), iw, Theme.F(20));
            _bankRect = new RectangleF(x, Theme.F(119), iw, Theme.F(17));
            float sh = Theme.F(VuOn ? 26 : 40), gap = Theme.F(3);
            float bw = (iw - gap * 3) / 4f;
            for (int i = 0; i < 4; i++) _scn[i] = new RectangleF(x + i * (bw + gap), Theme.F(139), bw, sh);
            float ky = Theme.F(VuOn ? 174 : 193), kh = Theme.F(17);
            float w3 = (iw - gap * 2) / 3f;
            _vcBtn = new RectangleF(x, ky, w3, kh);
            _vfxBtn = new RectangleF(x + w3 + gap, ky, w3, kh);
            _revBtn = new RectangleF(x + (w3 + gap) * 2, ky, iw - (w3 + gap) * 2, kh);
            float vt = (float)Math.Round(Theme.F(198)), vb = (float)Math.Round(Theme.F(230 + DynRow + RowOffset));
            _vuRect = new RectangleF((float)Math.Round(x + Theme.F(1)), vt, (float)Math.Round(iw - Theme.F(2)), vb - vt);
            _keyRect = new RectangleF(x, Theme.F(237 + DynRow + RowOffset), iw, Theme.F(22));
            AddZone(_nameRect, "name");
            AddZone(_infoRect, "fxpick");
            AddZone(_stateBtn, "state");
            AddZone(_bankRect, "bank");
            for (int i = 0; i < 4; i++) AddZone(_scn[i], "scn" + i.ToString(CultureInfo.InvariantCulture));
            AddZone(_vcBtn, "vc");
            AddZone(_vfxBtn, "vfx");
            AddZone(_revBtn, "rev");
            if (VuOn) AddZone(_vuRect, "vu", false);
            AddZone(_keyRect, "fxoff");
        }

        private void DrawFx570(Graphics g)
        {
            Color col = AccentColor;
            float left = PanelRect.X + Theme.F(6), right = PanelRect.Right - Theme.F(6);
            bool live = _zg.Connected && _zg.Device;
            Theme.DrawColorEdge(g, PanelRect, col);
            var nr = _nameRect;
            Theme.DrawPlateRim(g, nr);
            Color bg = Dimmed ? Theme.Darken(col, 0.45f) : col;
            Theme.DrawNamePlate(g, nr, bg);
            DrawPlateNumber(g, nr, bg);
            using (var b = Theme.Solid580(Theme.PlateText(bg)))
                Theme.Str(g, Title, Theme.FitPlate(g, Title, NameFitWidth(nr), 12.5f, 7.5f), b, NameTextRect(nr), Theme.Center);

            // Effekt (Klick: Auswahl aus der Bibliothek von ZGDeck)
            var ir = _infoRect;
            Theme.DrawWell(g, ir, HoverZone == "fxpick");
            Theme.Label(g, "EFFEKT", new RectangleF(ir.X, ir.Y + Theme.F(3), ir.Width, Theme.F(13)), Theme.Center, Theme.OnDisp(Theme.TextFaint), 8f);
            string fx = !_zg.Connected ? "ZGDeck aus" : !_zg.Device ? "ZG01 fehlt" : !string.IsNullOrEmpty(_zg.Fx) ? _zg.Fx : AnyFx ? "eigene Einstellung" : "keiner";
            Color fc = !live ? Theme.WarnText : !string.IsNullOrEmpty(_zg.Fx) ? Theme.OnDisp(Theme.Text) : Theme.OnDisp(Theme.TextDim);
            using (var b = Theme.Solid580(fc))
            using (var sf = new StringFormat(Theme.Center) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                Theme.Str(g, fx + " ▾", Theme.Fit(g, fx + " ▾", ir.Width - Theme.F(8), 11f, 7.5f), b, new RectangleF(ir.X + Theme.F(3), ir.Y + Theme.F(18), ir.Width - Theme.F(6), Theme.F(22)), sf);

            // Zustand: EFFEKT AN / KEIN EFFEKT
            string state = !live ? "–" : AnyFx ? "EFFEKT AN" : "KEIN EFFEKT";
            Theme.DrawDisplayButton(g, _stateBtn, state, HoverZone == "state", !live ? Theme.TextDim : AnyFx ? FxColor : Theme.TextDim, false);

            // Szenen 1–4 der Bank (Klick auf „SZENE A“ = naechste Bank)
            Theme.Engrave(g, left, right, Theme.F(116));
            string bankTxt = "SZENE " + Banks[Bank] + " ▸";
            Theme.Label(g, bankTxt, _bankRect, Theme.Center, HoverZone == "bank" ? Theme.Text : Theme.TextFaint, 8.5f);
            for (int i = 0; i < 4; i++)
            {
                string slot = SlotOf(i);
                bool filled = SceneFilled(slot), active = live && _zg.ActiveScene == slot;
                string z = "scn" + i.ToString(CultureInfo.InvariantCulture);
                Theme.DrawKey(g, _scn[i], slot, active, col, HoverZone == z, false);
                if (!filled && !active)   // leer: abgedunkelt
                    using (var b = Theme.Solid580(Color.FromArgb(150, Theme.Text.GetBrightness() > 0.5f ? Color.Black : Color.White)))
                        g.FillRectangle(b, RectangleF.Inflate(_scn[i], -Theme.F(1), -Theme.F(1)));
            }

            // Stimm-Effekte des ZG01 einzeln
            Theme.Engrave(g, left, right, Theme.F(VuOn ? 169 : 188));
            bool small = _vcBtn.Width < Theme.F(25);
            Theme.DrawKey(g, _vcBtn, "VC", live && _zg.VcOn, col, HoverZone == "vc");
            Theme.DrawKey(g, _vfxBtn, "FX", live && _zg.VfxOn, col, HoverZone == "vfx");
            Theme.DrawKey(g, _revBtn, small ? "HL" : "HALL", live && _zg.RevOn, col, HoverZone == "rev");
            if (!VuOn)
            {
                Theme.Engrave(g, left, right, Theme.F(188 + DynRow));
                var font = Theme.UiSemi(12f);
                float tw = Theme.MeasureSpaced(g, "ZG01", font, Theme.F(3));
                Theme.DrawSpaced(g, "ZG01", font, Theme.EngraveText, PanelRect.X + (PanelRect.Width - tw) / 2, Theme.F(202 + DynRow + RowOffset / 2), Theme.F(3));
                Theme.Engrave(g, left, right, Theme.F(232 + DynRow + RowOffset));
            }
            Theme.DrawKey(g, _keyRect, "FX AUS", false, Theme.MuteRed, HoverZone == "fxoff");
            Theme.Engrave(g, left, right, Theme.F(TopSection - 3));
        }

        /// <summary>Klick auf „EFFEKT AN / KEIN EFFEKT“ (oder Mausrad-Klick): aus – bzw. den letzten Effekt wieder an.</summary>
        private void PressFxState570()
        {
            if (!_zg.Connected) return;
            if (AnyFx)
            {
                if (!string.IsNullOrEmpty(_zg.Fx)) _lastFx = _zg.Fx;
                _zg.ApplyFx("Aus");
            }
            else if (!string.IsNullOrEmpty(_lastFx)) _zg.ApplyFx(_lastFx);
            else { Mixer.ShowZgFxMenu570(this, PointToScreen(new Point((int)_infoRect.X, (int)_infoRect.Bottom + 2))); return; }
            InvalidateChrome();
        }

        /// <summary>Effekt aus dem Menue gewaehlt.</summary>
        internal void PickFx570(string name)
        {
            if (!_zg.Connected) return;
            if (!string.Equals(name, "Aus", StringComparison.OrdinalIgnoreCase)) _lastFx = name;
            _zg.ApplyFx(name);
            InvalidateChrome();
        }

        internal string CurrentFx570 => _zg.Fx;

        private bool FxMouseDown570(string zone, MouseEventArgs e)
        {
            switch (zone)
            {
                case "name":
                case "fxpick": Mixer.ShowZgFxMenu570(this, PointToScreen(new Point((int)_infoRect.X, (int)_infoRect.Bottom + 2))); return false;
                case "state": PressFxState570(); return false;
                case "bank": Mixer.SetZgBank570((Bank + 1) % 4); InvalidateChrome(); return false;
                case "vc": if (_zg.Connected) { _zg.SetSwitch("vic_trn_on", !_zg.VcOn); InvalidateChrome(); } return false;
                case "vfx": if (_zg.Connected) { _zg.SetSwitch("vic_fx_on", !_zg.VfxOn); InvalidateChrome(); } return false;
                case "rev": if (_zg.Connected) { _zg.SetSwitch("vic_rev_on", !_zg.RevOn); InvalidateChrome(); } return false;
                case "fxoff": if (_zg.Connected) { if (!string.IsNullOrEmpty(_zg.Fx)) _lastFx = _zg.Fx; _zg.ApplyFx("Aus"); InvalidateChrome(); } return false;
            }
            if (zone != null && zone.StartsWith("scn", StringComparison.Ordinal) && int.TryParse(zone.Substring(3), out int i))
            {
                if (!_zg.Connected) return false;
                string slot = SlotOf(i);
                if (SceneFilled(slot)) _zg.Scene(slot);
                else Mixer.ZgOsd570("Szene " + slot, "leer – in ZGDeck speichern (Rechtsklick auf die Szene)");
                InvalidateChrome();
            }
            return false;
        }

        private string FxTooltip570(string zone)
        {
            switch (zone)
            {
                case "name": return "Effekte & Szenen des ZG01 über ZGDeck" + (Parent is StripHost h && h.CanMove(this) ? " · Ziehen: verschieben" : "") + " · Klick: Effekt wählen · Rechtsklick: Menü";
                case "fxpick": return "Effekt aus ZGDeck wählen (Stimme, Spaß & Gaming, Funk & Technik, Raum)" + (string.IsNullOrEmpty(_zg.Fx) ? "" : "\nGerade: " + _zg.Fx);
                case "state": return AnyFx ? "Klick: alle Stimm-Effekte aus" : string.IsNullOrEmpty(_lastFx) ? "Klick: Effekt wählen" : "Klick: „" + _lastFx + "“ wieder an";
                case "bank": return "Szenen-Bank wechseln (A = 1–4, B = 5–8, C = 9–12, D = 13–16)";
                case "vc": return "Stimm-Verwandler im ZG01 (Pitch / Harmony) an oder aus";
                case "vfx": return "Radio / Tremolo im ZG01 an oder aus";
                case "rev": return "Hall auf der Stimme an oder aus – den Anteil regelt der Fader";
                case "vu": return "Mikro nach den Effekten (was rausgeht)";
                case "fxoff": return "Alle Stimm-Effekte aus";
            }
            if (zone != null && zone.StartsWith("scn", StringComparison.Ordinal) && int.TryParse(zone.Substring(3), out int i))
            {
                string slot = SlotOf(i);
                return SceneFilled(slot) ? "Szene " + slot + " aus ZGDeck laden" + (_zg.ActiveScene == slot ? " (gerade geladen)" : "") : "Szene " + slot + " ist leer – in ZGDeck oben per Rechtsklick auf die Szene speichern";
            }
            return null;
        }
    }
}
