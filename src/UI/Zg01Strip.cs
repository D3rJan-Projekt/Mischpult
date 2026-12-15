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
    internal sealed class Zg01Strip : StripBase
    {
        public enum Kind { Mic, Voice, Game, Out }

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

        public Zg01Strip(MixerForm mixer, ZgDeckClient zg, Kind what) : base(mixer) { _zg = zg; What = what; }

        public override int StripWidth => Theme.Px(Mixer.Narrow ? 92 : 108);
        protected override bool Narrow => Mixer.Narrow;
        protected override Color AccentColor => What == Kind.Mic ? MicColor : What == Kind.Voice ? VoiceColor : What == Kind.Game ? GameColor : OutColor;
        public override string DisplayName => Title;
        public override string BridgeKey => "zg:" + What.ToString().ToLowerInvariant();
        protected override RectangleF MuteKey => _keyRect;
        protected override bool MuteLit => What == Kind.Mic ? _zg.Muted : What == Kind.Out ? false : Raw == 0;
        protected override bool Dimmed => !_zg.Connected || !_zg.Device || (What != Kind.Out && What != Kind.Mic && Raw == 0);
        protected override float MeterBarWidth => 6f;

        private string Title => What == Kind.Mic ? "ZG01 MIC" : What == Kind.Voice ? "VOICE" : What == Kind.Game ? "GAME" : _zg.Speaker ? "LAUTSPR." : "KOPFHÖRER";
        private string ParamName => What == Kind.Mic ? "mon_level" : What == Kind.Voice ? "mon_vic_lvl" : What == Kind.Game ? "mon_gam_lvl" : _zg.Speaker ? "mon_sp_vol" : "mon_hp_vol";
        /// <summary>Wert am ZG01 (0..127) oder −1, solange nichts bekannt ist.</summary>
        private int Raw => What == Kind.Mic ? _zg.Self : What == Kind.Voice ? _zg.Voice : What == Kind.Game ? _zg.Game : _zg.Speaker ? _zg.Sp : _zg.Hp;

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
            What == Kind.Out ? "  ·  Lautstärke am ZG01" : "  ·  Anteil im Kopfhörer – der Balance-Regler am ZG01 kann ihn ändern";

        protected override void OnFaderMoved(float pos, bool final)
        {
            _local = pos;
            _localUntil = DateTime.UtcNow.AddMilliseconds(1500);
            int v = (int)Math.Round(Math.Max(0f, Math.Min(1f, pos)) * 127f);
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
            float[] db;
            switch (What)
            {
                case Kind.Mic: db = _zg.SelfDb; break;
                case Kind.Voice: db = _zg.VoiceDb; break;
                case Kind.Game: db = _zg.GameDb; break;
                default:
                    db = new[] { Math.Max(_zg.SelfDb[0], Math.Max(_zg.VoiceDb[0], _zg.GameDb[0])), Math.Max(_zg.SelfDb[1], Math.Max(_zg.VoiceDb[1], _zg.GameDb[1])) };
                    break;
            }
            float l = fresh ? Lin(db[0]) : 0f, r = fresh ? Lin(db[1]) : 0f;
            UpdateMeter(l, r, dt);
        }

        private static float Lin(float db) => db <= -90f ? 0f : (float)Math.Pow(10.0, db / 20.0);

        // ---------------------------------------------------------------- Oberteil
        protected override void LayoutTop(float w)
        {
            float x = Theme.F(8), iw = w - Theme.F(17);
            _nameRect = new RectangleF(x, Theme.F(12), iw, Theme.F(24));
            _infoRect = new RectangleF(x, Theme.F(42), iw, Theme.F(184 + RowOffset));
            _keyRect = new RectangleF(x, Theme.F(237 + DynRow + RowOffset), iw, Theme.F(22));
            AddZone(_nameRect, "name");
            AddZone(_infoRect, What == Kind.Out ? "out" : "info", What == Kind.Out || What == Kind.Mic);
            AddZone(_keyRect, "mute");
        }

        protected override void DrawTop(Graphics g)
        {
            Color col = AccentColor;
            float left = PanelRect.X + Theme.F(6), right = PanelRect.Right - Theme.F(6);
            Theme.DrawColorEdge(g, PanelRect, col);
            var nr = _nameRect;
            Theme.DrawPlateRim(g, nr);
            Color bg = Dimmed ? Theme.Darken(col, 0.45f) : col;
            Theme.DrawNamePlate(g, nr, bg);
            DrawPlateNumber(g, nr, bg);
            using (var b = new SolidBrush(Theme.PlateText(bg)))
                Theme.Str(g, Title, Theme.FitPlate(g, Title, NameFitWidth(nr), 12.5f, 7.5f), b, NameTextRect(nr), Theme.Center);

            var r = _infoRect;
            bool hover = HoverZone == "out" || (What == Kind.Mic && HoverZone == "info");
            Theme.DrawWell(g, r, hover);
            Theme.Label(g, "ZG01", new RectangleF(r.X, r.Y + Theme.F(4), r.Width, Theme.F(12)), Theme.Center, Theme.TextFaint, 8f);

            string big, small;
            Color bigCol;
            if (!_zg.Connected) { big = "ZGDECK\nAUS"; small = "ZGDeck\nstarten"; bigCol = Theme.TextDim; }
            else if (!_zg.Device) { big = "ZG01\nFEHLT"; small = "ZG01\nanschließen"; bigCol = Theme.WarnText; }
            else
            {
                switch (What)
                {
                    case Kind.Mic:
                        big = _zg.Muted ? (_zg.FaderDown && !_zg.MuteKey ? "FADER\nUNTEN" : "STUMM") : "ON AIR";
                        bigCol = _zg.Muted ? Theme.MuteRed : Theme.LedGreen;
                        small = "Fader =\nselbst hören";
                        break;
                    case Kind.Voice: big = Raw == 0 ? "AUS" : "VOICE"; bigCol = Raw == 0 ? Theme.TextDim : VoiceColor; small = "Chat\nim Kopfhörer"; break;
                    case Kind.Game: big = Raw == 0 ? "AUS" : "GAME"; bigCol = Raw == 0 ? Theme.TextDim : GameColor; small = "Spiel\nim Kopfhörer"; break;
                    default: big = _zg.Speaker ? "LAUT-\nSPRECHER" : "KOPF-\nHÖRER"; bigCol = OutColor; small = "Klick =\numschalten"; break;
                }
            }
            float bh = Theme.F(64);
            var br = new RectangleF(r.X + Theme.F(3), r.Y + Theme.F(22), r.Width - Theme.F(6), bh);
            if (_zg.Connected && _zg.Device && What == Kind.Mic)
            {
                // Leuchtfeld wie ein ON-AIR-Schild
                var lamp = new RectangleF(br.X + Theme.F(2), br.Y + Theme.F(6), br.Width - Theme.F(4), Theme.F(40));
                Theme.FillRound(g, Theme.Alpha(bigCol, _zg.Muted ? 70 : 55), lamp, Theme.F(5));
                using (var pen = new Pen(Theme.Alpha(bigCol, 200), Math.Max(1f, Theme.F(1.5f)))) g.DrawRectangle(pen, lamp.X, lamp.Y, lamp.Width, lamp.Height);
                using (var b = new SolidBrush(Theme.IsLight ? Theme.Darken(bigCol, 0.4f) : bigCol))
                    Theme.Str(g, big, Theme.Fit(g, big.Replace("\n", " "), lamp.Width - Theme.F(6), 14f, 8f), b, lamp, Theme.Center);
            }
            else
                using (var b = new SolidBrush(bigCol))
                    Theme.Str(g, big, Theme.Ui(big.Contains("\n") ? 11f : 13f, FontStyle.Bold), b, br, Theme.Center);
            using (var b = new SolidBrush(Theme.TextDim))
            using (var sf = new StringFormat(Theme.Center) { Trimming = StringTrimming.EllipsisWord })
                Theme.Str(g, small, Theme.Ui(8.5f), b, new RectangleF(r.X + Theme.F(4), br.Bottom + Theme.F(4), r.Width - Theme.F(8), r.Bottom - br.Bottom - Theme.F(8)), sf);

            Theme.Engrave(g, left, right, Theme.F(232 + DynRow + RowOffset));
            if (What == Kind.Out) Theme.DrawKey(g, _keyRect, _zg.Speaker ? "LAUTSPR." : "KOPFH.", _zg.Speaker, OutColor, HoverZone == "mute");
            else DrawMuteKey(g, _keyRect, MuteLit);
            Theme.Engrave(g, left, right, Theme.F(TopSection - 3));
        }

        protected override bool OnZoneMouseDown(string zone, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Mixer.ShowZgMenu540(this, PointToScreen(e.Location)); return false; }
            if (e.Button != MouseButtons.Left) return false;
            if (zone == "mute" || zone == "out" || (zone == "info" && What == Kind.Mic)) PressKey();
            return false;
        }

        protected override string GetTooltip(string zone)
        {
            switch (zone)
            {
                case "name": return "ZG01 über ZGDeck · Rechtsklick: Einstellungen oder ausblenden";
                case "info":
                    return What == Kind.Mic ? "Mikrofon am ZG01 – Klick schaltet stumm bzw. wieder an.\nZählt auch als stumm, wenn der Mic-Regler am ZG01 ganz unten ist." : "Was du im Kopfhörer hörst (Monitor-Mix des ZG01).";
                case "out": return "Klick: zwischen Kopfhörer und Lautsprecher am ZG01 umschalten.";
                case "mute":
                    return What == Kind.Mic ? "Mikrofon am ZG01 stumm schalten" : What == Kind.Out ? "Zwischen Kopfhörer und Lautsprecher umschalten" : "Im Kopfhörer stumm (merkt sich die Lautstärke)";
            }
            return null;
        }
    }
}
