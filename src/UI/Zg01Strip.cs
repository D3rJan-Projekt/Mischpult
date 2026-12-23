using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.4: Ein Zug fuer das Yamaha ZG01 (ueber ZGDeck). Vier Arten:
    /// MIC (Mute + Selbst-Hoeren), VOICE und GAME im Kopfhoerer, KOPFHOERER/LAUTSPRECHER.
    /// Werte 0..127 wie am ZG01, angezeigt in Prozent.
    /// </summary>
    internal sealed partial class Zg01Strip : StripBase
    {
        public enum Kind { Mic, Voice, Game, Out, Fx }   // 5.7: Fx = Effekte & Szenen

        public readonly Kind What;
        private readonly ZgDeckClient _zg;
        private RectangleF _nameRect, _infoRect, _keyRect;
        private float _local = float.NaN;
        private DateTime _localUntil = DateTime.MinValue;
        private int _lastSent = -1;
        private int _restore = 64;   // Wert vor MUTE (Voice, Game, Selbst)

        public static readonly Color MicColor = Color.FromArgb(0x4f, 0xd1, 0xc5);
        public static readonly Color VoiceColor = Color.FromArgb(0x9f, 0x7a, 0xea);
        public static readonly Color GameColor = Color.FromArgb(0xf6, 0xad, 0x55);
        public static readonly Color OutColor = Color.FromArgb(0x63, 0xa4, 0xff);
        public static readonly Color FxColor = Color.FromArgb(0xed, 0x64, 0xa6);   // 5.7

        public Zg01Strip(MixerForm mixer, ZgDeckClient zg, Kind what) : base(mixer) { _zg = zg; What = what; }

        public override int StripWidth => Theme.Px(Mixer.Narrow ? 92 : 108);
        protected override bool Narrow => Mixer.Narrow;
        protected override Color AccentColor => Colored560(What == Kind.Mic ? MicColor : What == Kind.Voice ? VoiceColor : What == Kind.Game ? GameColor : What == Kind.Fx ? FxColor : OutColor);   // 5.6: eigene Farbe
        public override string DisplayName => Title;
        public override string BridgeKey => What == Kind.Mic ? "zg:mic" : What == Kind.Voice ? "zg:voice" : What == Kind.Game ? "zg:game" : What == Kind.Fx ? "zg:fx" : "zg:out";   // 5.8: ohne Text-Umwandlung
        protected override RectangleF MuteKey => _keyRect;
        protected override bool MuteLit => What == Kind.Mic ? _zg.Muted : What == Kind.Out || What == Kind.Fx ? false : Raw == 0;
        protected override bool Dimmed => !_zg.Connected || !_zg.Device || (What != Kind.Out && What != Kind.Mic && What != Kind.Fx && Raw == 0);
        protected override float MeterBarWidth => 6f;

        private string Title => Named560(What == Kind.Mic ? "ZG01 MIC" : What == Kind.Voice ? "VOICE" : What == Kind.Game ? "GAME" : What == Kind.Fx ? "ZG01 FX" : _zg.Speaker ? "LAUTSPR." : "KOPFHÖRER");   // 5.6: eigener Name
        private string ParamName => What == Kind.Mic ? "mon_level" : What == Kind.Voice ? "mon_vic_lvl" : What == Kind.Game ? "mon_gam_lvl" : What == Kind.Fx ? "vic_rev_wet" : _zg.Speaker ? "mon_sp_vol" : "mon_hp_vol";
        /// <summary>Wert am ZG01 (0..127) oder −1, solange nichts bekannt ist. 5.7: beim FX-Zug der Hall-Anteil.</summary>
        private int Raw => What == Kind.Mic ? _zg.Self : What == Kind.Voice ? _zg.Voice : What == Kind.Game ? _zg.Game : What == Kind.Fx ? _zg.RevWet : _zg.Speaker ? _zg.Sp : _zg.Hp;

        // 5.8: nur neu zeichnen, wenn sich an diesem Zug etwas aendert (vorher: alle vier bei jeder Aenderung am ZG01)
        private long _viewSig580 = long.MinValue;

        /// <summary>Was dieser Zug zeigt, als Zahl.</summary>
        internal long ViewSig580()
        {
            var z = _zg;
            long s = (z.Connected ? 1 : 0) | (z.Device ? 2 : 0);
            switch (What)
            {
                case Kind.Mic: s = (s * 16 + (z.Muted ? 1 : 0) + (z.MuteKey ? 2 : 0) + (z.FaderDown ? 4 : 0) + (z.StrmMicMute ? 8 : 0)) * 131 + z.Self; break;
                case Kind.Voice: s = (s * 2 + (z.StrmVoiceMute ? 1 : 0)) * 131 + z.Voice; break;
                case Kind.Game: s = (s * 2 + (z.StrmGameMute ? 1 : 0)) * 131 + z.Game; break;
                case Kind.Fx:   // 5.7-Zug: Effekt, Schalter, Szenen, Bank, Hall
                {
                    s = (s * 16 + (z.VcOn ? 1 : 0) + (z.VfxOn ? 2 : 0) + (z.RevOn ? 4 : 0) + (z.HasVoiceFx ? 8 : 0)) * 131 + z.RevWet;
                    s = (s * 7 + z.SceneBank) * 31 + (z.Fx?.GetHashCode() ?? 0);
                    s = s * 31 + (z.ActiveScene?.GetHashCode() ?? 0);
                    var sc = z.Scenes;
                    if (sc != null) foreach (var x in sc) s = s * 31 + (x?.GetHashCode() ?? 0);
                    break;
                }
                default: s = ((s * 2 + (z.Speaker ? 1 : 0)) * 131 + z.Hp) * 131 + z.Sp; break;
            }
            return s * 31 + (z.DeviceName?.GetHashCode() ?? 0);
        }

        /// <summary>Aus dem Takt (nur wenn sich am ZG01 etwas getan hat).</summary>
        internal void Refresh580(bool force)
        {
            long v = ViewSig580();
            if (!force && v == _viewSig580 && PartialChrome) return;   // „Nur Geaendertes neu zeichnen“ aus = wie 5.7: alle ZG01-Zuege neu
            _viewSig580 = v;
            InvalidateChrome();
        }

        protected override float FaderPos
        {
            get
            {
                if (!float.IsNaN(_local) && DateTime.UtcNow < _localUntil) return _local;
                int r = Raw;
                return r < 0 ? 0f : Math.Max(0f, Math.Min(1f, r / 127f));
            }
        }

        protected override string ReadoutText
        {
            get
            {
                if (!_zg.Connected) return "–";
                int pct = (int)Math.Round(FaderPos * 100f);
                return pct.ToString(CultureInfo.InvariantCulture) + " %";
            }
        }

        protected override IEnumerable<KeyValuePair<float, string>> ScaleMarks
        {
            get
            {
                yield return new KeyValuePair<float, string>(1f, "100");
                yield return new KeyValuePair<float, string>(0.75f, "75");
                yield return new KeyValuePair<float, string>(0.5f, "50");
                yield return new KeyValuePair<float, string>(0.25f, "25");
                yield return new KeyValuePair<float, string>(0f, "0");
            }
        }

        protected override string FaderTipSuffix =>
            What == Kind.Mic ? "  ·  Fader = dich selbst im Kopfhörer hören (Mic-Monitor)" :
            What == Kind.Fx ? "  ·  Fader = Hall-Anteil deiner Stimme (schaltet HALL ein)" :
            What == Kind.Out ? "  ·  Lautstärke am ZG01" : "  ·  Anteil im Kopfhörer – der Balance-Regler am ZG01 kann ihn ändern";

        protected override void OnFaderMoved(float pos, bool final)
        {
            _local = pos;
            _localUntil = DateTime.UtcNow.AddMilliseconds(1500);
            _dimFrom = -1;   // 5.5: von Hand bewegt = DIM vorbei
            int v = (int)Math.Round(Math.Max(0f, Math.Min(1f, pos)) * 127f);
            if (What == Kind.Fx)
            {
                v = Math.Max(1, v);   // vic_rev_wet geht von 1 bis 127
                if (!_zg.RevOn && !_revAsked) { _revAsked = true; _zg.SetSwitch("vic_rev_on", true); }
                if (final) _revAsked = false;
            }
            if (v != _lastSent || final) { _lastSent = v; _zg.Set(ParamName, v); }
            Invalidate();
        }

        protected override void OnMiddleClick() => PressKey();

        private void PressKey()
        {
            if (!_zg.Connected) return;
            switch (What)
            {
                case Kind.Mic: _zg.ToggleMute(); break;
                case Kind.Out: _zg.SetOutput(!_zg.Speaker); break;
                case Kind.Fx: PressFxState570(); break;
                default:
                {
                    int r = Raw;
                    if (r > 0) { _restore = r; _zg.Set(ParamName, 0); }
                    else _zg.Set(ParamName, _restore > 0 ? _restore : 64);
                    break;
                }
            }
            InvalidateChrome();
        }

        /// <summary>Pegel aus ZGDeck (dB) in den Zug.</summary>
        public void Feed(float dt)
        {
            bool fresh = (DateTime.UtcNow - _zg.MetersAt).TotalSeconds < 1.5;
            // 5.8.1: Werte fuers Bild (Take581) – lueckenlos, ohne neue Felder pro Bild
            float dl, dr;
            switch (What)
            {
                case Kind.Fx: dl = dr = _zg.FrameMicOut; break;   // 5.7: Mikro nach den Effekten
                // 5.9.2: Show* = Frame*, mit „ZG01-Pegel sofort“ vom Windows-Pegel vorgezogen
                case Kind.Mic: dl = _zg.ShowSelf[0]; dr = _zg.ShowSelf[1]; break;
                case Kind.Voice: dl = _zg.ShowVoice[0]; dr = _zg.ShowVoice[1]; break;
                case Kind.Game: dl = _zg.ShowGame[0]; dr = _zg.ShowGame[1]; break;
                default:
                    dl = Math.Max(_zg.ShowSelf[0], Math.Max(_zg.ShowVoice[0], _zg.ShowGame[0]));
                    dr = Math.Max(_zg.ShowSelf[1], Math.Max(_zg.ShowVoice[1], _zg.ShowGame[1]));
                    break;
            }
            float l = fresh ? Lin(dl) : 0f, r = fresh ? Lin(dr) : 0f;
            UpdateMeter(l, r, dt);
        }

        private static float Lin(float db) => db <= -90f ? 0f : (float)Math.Pow(10.0, db / 20.0);

        /// <summary>5.8.1: ZG01-Pegel kommen aus dem Geraet selbst (schon spaeter als die Windows-Pegel) – „Pegel an den Ton anpassen“
        /// verzoegert sie nicht noch einmal, ausser es ist eingestellt.</summary>
        public static bool DelayToo581;
        protected override bool NoMeterDelay => !DelayToo581;

        // ---------------------------------------------------------------- Oberteil (5.5: aufgebaut wie die anderen Ausgaenge)
        private RectangleF _stateBtn, _hintRect, _dimBtn, _vuRect, _hpBtn, _spBtn;
        private int _dimFrom = -1, _dimTo = -1;   // 5.5: DIM – Wert davor und danach (−1 = nicht gedimmt)
        private string _dimParam;
        private DateTime _dimAt;

        protected override RectangleF VuRect => VuOn ? _vuRect : RectangleF.Empty;

        /// <summary>DIM aktiv? (wird vergessen, wenn am ZG01 selbst gedreht wurde)</summary>
        private bool DimLit
        {
            get
            {
                if (_dimFrom < 0) return false;
                if ((DateTime.UtcNow - _dimAt).TotalSeconds > 2 && (_dimParam != ParamName || (Raw >= 0 && Raw != _dimTo))) { _dimFrom = -1; return false; }
                return true;
            }
        }

        /// <summary>5.5: DIM – Fader auf ein Drittel, nochmal = wieder wie vorher.</summary>
        private void PressDim()
        {
            if (!_zg.Connected) return;
            if (DimLit) { _zg.Set(_dimParam, _dimFrom); _dimFrom = -1; }
            else
            {
                int r = Raw;
                if (r <= 0) return;
                _dimFrom = r;
                _dimTo = Math.Max(1, (int)Math.Round(r / 3.0));
                _dimParam = ParamName;
                _dimAt = DateTime.UtcNow;
                _zg.Set(_dimParam, _dimTo);
            }
            InvalidateChrome();
        }

        /// <summary>Mithoeren (Mikro), Voice und Game: aus – nochmal = wieder wie vorher.</summary>
        private void PressZero()
        {
            if (!_zg.Connected) return;
            int r = Raw;
            if (r > 0) { _restore = r; _zg.Set(ParamName, 0); }
            else _zg.Set(ParamName, _restore > 0 ? _restore : 64);
            _dimFrom = -1;
            InvalidateChrome();
        }

        protected override void LayoutTop(float w)
        {
            if (What == Kind.Fx) { LayoutFx570(w); return; }   // 5.7
            float x = Theme.F(8), iw = w - Theme.F(17);
            _nameRect = new RectangleF(x, Theme.F(12), iw, Theme.F(24));
            _infoRect = new RectangleF(x, Theme.F(42), iw, Theme.F(44));
            _stateBtn = new RectangleF(x, Theme.F(90), iw, Theme.F(20));
            _hintRect = new RectangleF(x, Theme.F(138), iw, Theme.F(VuOn ? 26 : 44));
            _dimBtn = new RectangleF(x, Theme.F(VuOn ? 174 : 193), iw, Theme.F(17));
            float vt = (float)Math.Round(Theme.F(198)), vb = (float)Math.Round(Theme.F(230 + DynRow + RowOffset));
            _vuRect = new RectangleF((float)Math.Round(x + Theme.F(1)), vt, (float)Math.Round(iw - Theme.F(2)), vb - vt);
            _keyRect = new RectangleF(x, Theme.F(237 + DynRow + RowOffset), iw, Theme.F(22));
            float half = (iw - Theme.F(3)) / 2f;
            _hpBtn = new RectangleF(x, _keyRect.Y, half, _keyRect.Height);
            _spBtn = new RectangleF(x + half + Theme.F(3), _keyRect.Y, iw - half - Theme.F(3), _keyRect.Height);
            AddZone(_nameRect, "name");
            AddZone(_infoRect, "device");
            AddZone(_stateBtn, "state");
            AddZone(_hintRect, "info", false);
            AddZone(_dimBtn, What == Kind.Mic ? "self" : "dim");
            if (VuOn) AddZone(_vuRect, "vu", false);
            if (What == Kind.Out) { AddZone(_hpBtn, "hp"); AddZone(_spBtn, "sp"); }
            else AddZone(_keyRect, "mute");
        }

        /// <summary>Was das Feld unter „FADER“ sagt.</summary>
        private string HintText
        {
            get
            {
                if (!_zg.Connected) return "ZGDeck starten";
                if (!_zg.Device) return "ZG01 anschließen";
                switch (What)
                {
                    case Kind.Mic: return _zg.StrmMicMute ? "dich selbst hören\nNICHT IM STREAM" : "dich selbst hören";   // 5.7: Stream-Stumm
                    case Kind.Voice: return _zg.StrmVoiceMute ? "Chat im Kopfhörer\nNICHT IM STREAM" : "Chat im Kopfhörer";
                    case Kind.Game: return _zg.StrmGameMute ? "Spiel im Kopfhörer\nNICHT IM STREAM" : "Spiel im Kopfhörer";
                    default: return Narrow ? "KH " + Pct(_zg.Hp) + "\nLS " + Pct(_zg.Sp) : "KH " + Pct(_zg.Hp) + " · LS " + Pct(_zg.Sp);
                }
            }
        }

        private static string Pct(int raw) => raw < 0 ? "–" : ((int)Math.Round(raw * 100 / 127.0)).ToString(CultureInfo.InvariantCulture) + " %";

        protected override void DrawTop(Graphics g)
        {
            if (What == Kind.Fx) { DrawFx570(g); return; }   // 5.7
            Color col = AccentColor;
            float left = PanelRect.X + Theme.F(6), right = PanelRect.Right - Theme.F(6);
            Theme.DrawColorEdge(g, PanelRect, col);
            var nr = _nameRect;
            Theme.DrawPlateRim(g, nr);
            Color bg = Dimmed ? Theme.Darken(col, 0.45f) : col;
            Theme.DrawNamePlate(g, nr, bg);
            DrawPlateNumber(g, nr, bg);
            using (var b = Theme.Solid580(Theme.PlateText(bg)))
                Theme.Str(g, Title, Theme.FitPlate(g, Title, NameFitWidth(nr), 12.5f, 7.5f), b, NameTextRect(nr), Theme.Center);

            // Geraet (wie bei den Ausgaengen): ZG01 und der Zustand von ZGDeck
            var ir = _infoRect;
            bool hoverDev = HoverZone == "device" || HoverZone == "name";
            Theme.DrawWell(g, ir, hoverDev);
            string devName = _zg.Connected && _zg.Device && !string.IsNullOrEmpty(_zg.DeviceName) ? _zg.DeviceName : "ZG01";
            using (var b = Theme.Solid580(_zg.Connected && _zg.Device ? Theme.OnDisp(Theme.Text) : Theme.OnDisp(Theme.TextDim)))
                Theme.Str(g, devName, Theme.Fit(g, devName, ir.Width - Theme.F(8), 11.5f, 8.5f), b, new RectangleF(ir.X + Theme.F(3), ir.Y + Theme.F(4), ir.Width - Theme.F(6), Theme.F(18)), Theme.Center);
            string sub = !_zg.Connected ? "ZGDeck aus" : !_zg.Device ? "nicht angeschlossen" : "über ZGDeck";
            using (var b = Theme.Solid580(!_zg.Connected || !_zg.Device ? Theme.WarnText : Theme.OnDisp(Theme.TextDim)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                Theme.Str(g, sub, Theme.Ui(9f), b, new RectangleF(ir.X + Theme.F(3), ir.Y + Theme.F(23), ir.Width - Theme.F(6), Theme.F(16)), sf);

            // Zustand als Taste: ON AIR / STUMM, VOICE AN, KOPFHÖRER …
            string state; Color stCol;
            bool live = _zg.Connected && _zg.Device;
            if (!live) { state = "–"; stCol = Theme.TextDim; }
            else switch (What)
            {
                case Kind.Mic:
                    state = _zg.Muted ? (_zg.FaderDown && !_zg.MuteKey ? "FADER UNTEN" : "STUMM") : "ON AIR";
                    stCol = _zg.Muted ? Theme.MuteRed : Theme.OkText;
                    break;
                case Kind.Voice: state = Raw == 0 ? "VOICE AUS" : "VOICE AN"; stCol = Raw == 0 ? Theme.TextDim : Theme.Text; break;
                case Kind.Game: state = Raw == 0 ? "GAME AUS" : "GAME AN"; stCol = Raw == 0 ? Theme.TextDim : Theme.Text; break;
                default: state = _zg.Speaker ? "LAUTSPRECHER" : "KOPFHÖRER"; stCol = Theme.Text; break;
            }
            Theme.DrawDisplayButton(g, _stateBtn, state, HoverZone == "state", stCol, false);

            Theme.Engrave(g, left, right, Theme.F(116));
            Theme.Label(g, What == Kind.Out ? "LAUTSTÄRKE" : "FADER", new RectangleF(_hintRect.X, Theme.F(121), _hintRect.Width, Theme.F(14)), Theme.Center, Theme.TextFaint, 8.5f);
            Theme.DrawWell(g, _hintRect, false);
            string hint = HintText;
            using (var b = Theme.Solid580(!live || hint.EndsWith("NICHT IM STREAM", StringComparison.Ordinal) ? Theme.WarnText : Theme.OnDisp(Theme.Text)))
            using (var sf = new StringFormat(Theme.Center) { Trimming = StringTrimming.EllipsisWord })
                Theme.Str(g, hint, hint.Contains("\n") ? Theme.Ui(8f) : Theme.Fit(g, hint, _hintRect.Width - Theme.F(6), 9.5f, 7.5f), b, RectangleF.Inflate(_hintRect, -Theme.F(3), -Theme.F(1)), sf);

            Theme.Engrave(g, left, right, Theme.F(VuOn ? 169 : 188));
            if (What == Kind.Mic) Theme.DrawKey(g, _dimBtn, "MITHÖREN", live && Raw > 0, MicColor, HoverZone == "self");
            else Theme.DrawKey(g, _dimBtn, "DIM", DimLit, Theme.SoloAmber, HoverZone == "dim");
            if (!VuOn)
            {
                Theme.Engrave(g, left, right, Theme.F(188 + DynRow));
                var font = Theme.UiSemi(12f);
                float tw = Theme.MeasureSpaced(g, "ZG01", font, Theme.F(3));
                Theme.DrawSpaced(g, "ZG01", font, Theme.EngraveText, PanelRect.X + (PanelRect.Width - tw) / 2, Theme.F(202 + DynRow + RowOffset / 2), Theme.F(3));
                Theme.Engrave(g, left, right, Theme.F(232 + DynRow + RowOffset));
            }
            if (What == Kind.Out)
            {
                bool small = _hpBtn.Width < Theme.F(46);   // schmale Zuege: KH / LS
                Theme.DrawKey(g, _hpBtn, small ? "KH" : "KOPFH.", live && !_zg.Speaker, OutColor, HoverZone == "hp");
                Theme.DrawKey(g, _spBtn, small ? "LS" : "LAUTSPR.", live && _zg.Speaker, OutColor, HoverZone == "sp");
            }
            else DrawMuteKey(g, _keyRect, MuteLit);
            Theme.Engrave(g, left, right, Theme.F(TopSection - 3));
        }

        protected override bool IsMoveHandle(string zone) => zone == "name";
        protected override void OnHandleClick(string zone, MouseEventArgs e) => Mixer.ShowZgMenu540(this, PointToScreen(e.Location));

        protected override bool OnZoneMouseDown(string zone, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Mixer.ShowZgMenu540(this, PointToScreen(e.Location)); return false; }
            if (e.Button != MouseButtons.Left) return false;
            if (What == Kind.Fx) return FxMouseDown570(zone, e);   // 5.7
            switch (zone)
            {
                case "name":
                case "device": Mixer.ShowZgMenu540(this, PointToScreen(new Point((int)_stateBtn.X, (int)_stateBtn.Bottom + 2))); break;
                case "state": case "mute": PressKey(); break;
                case "self": PressZero(); break;
                case "dim": PressDim(); break;
                case "hp": if (_zg.Connected && _zg.Speaker) { _zg.SetOutput(false); InvalidateChrome(); } break;
                case "sp": if (_zg.Connected && !_zg.Speaker) { _zg.SetOutput(true); InvalidateChrome(); } break;
            }
            return false;
        }

        protected override string GetTooltip(string zone)
        {
            if (What == Kind.Fx) return FxTooltip570(zone);   // 5.7
            switch (zone)
            {
                case "name": return "ZG01 über ZGDeck" + (Parent is StripHost h && h.CanMove(this) ? " · Ziehen: verschieben" : "") + " · Klick oder Rechtsklick: Menü";
                case "device": return "ZGDeck: " + _zg.Status + "\nKlick: Menü (Einstellungen, ausblenden)";
                case "state":
                    return What == Kind.Mic ? "Mikrofon am ZG01 – Klick schaltet stumm bzw. wieder an.\nZählt auch als stumm, wenn der Mic-Regler am ZG01 ganz unten ist."
                         : What == Kind.Out ? "Klick: zwischen Kopfhörer und Lautsprecher am ZG01 umschalten."
                         : "Klick: im Kopfhörer aus bzw. wieder an (merkt sich die Lautstärke)";
                case "info": return What == Kind.Out ? "Lautstärke von Kopfhörer (KH) und Lautsprecher (LS) am ZG01" : "Was du mit diesem Fader im Kopfhörer hörst (Monitor-Mix des ZG01).";
                case "self": return "Dich selbst im Kopfhörer hören – aus bzw. wieder an (merkt sich die Lautstärke)";
                case "dim": return "DIM – auf ein Drittel leiser, nochmal: wieder wie vorher";
                case "hp": return "Ausgang des ZG01: Kopfhörer";
                case "sp": return "Ausgang des ZG01: Lautsprecher";
                case "mute":
                    return What == Kind.Mic ? "Mikrofon am ZG01 stumm schalten" : "Im Kopfhörer stumm (merkt sich die Lautstärke)";
            }
            return null;
        }
    }
}
