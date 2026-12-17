namespace Mischpult.UI
{
    internal sealed partial class Zg01Strip
    {
        // ================================================================ 5.9: Zustand fuer Meterbridge und Studio-Leiste

        /// <summary>Kurzer Name fuer die Studio-Leiste.</summary>
        public string ShortName590 => What == Kind.Mic ? "MIC" : What == Kind.Voice ? "VOICE" : What == Kind.Game ? "GAME" : What == Kind.Fx ? "FX" : _zg.Speaker ? "LS" : "KH";

        /// <summary>Gibt es fuer diesen Zug „Im Stream stumm“? (Mikro, Voice, Game)</summary>
        public bool HasStream590 => What == Kind.Mic || What == Kind.Voice || What == Kind.Game;

        /// <summary>Stumm: Mikro (Taste oder Regler unten), Voice/Game/Kopfhoerer auf 0.</summary>
        public bool Muted590 => _zg.Connected && (What == Kind.Mic ? _zg.Muted : What == Kind.Fx ? false : Raw == 0);

        /// <summary>Geht es in den Stream? (nur Mikro, Voice, Game; sonst true)</summary>
        public bool InStream590 => What == Kind.Mic ? !_zg.StrmMicMute : What == Kind.Voice ? !_zg.StrmVoiceMute : What == Kind.Game ? !_zg.StrmGameMute : true;

        /// <summary>Kann man es gerade bedienen? (ZGDeck verbunden, ZG01 da)</summary>
        public bool Live590 => _zg.Connected && _zg.Device;

        /// <summary>Fuer die Meterbridge: 1 = stumm, 2 = geht in den Stream, 4 = nicht im Stream.</summary>
        public override int BridgeBadges590
        {
            get
            {
                if (!Live590) return 0;
                int b = Muted590 ? 1 : 0;
                if (HasStream590) b |= InStream590 ? 2 : 4;
                return b;
            }
        }

        public override string BridgeTip590
        {
            get
            {
                if (!_zg.Connected) return DisplayName + ": ZGDeck nicht verbunden";
                if (!_zg.Device) return DisplayName + ": ZG01 nicht angeschlossen";
                string t = DisplayName + ": " + (Muted590 ? "stumm" : "an");
                if (HasStream590) t += InStream590 ? " · geht in den Stream" : " · NICHT im Stream";
                return t;
            }
        }

        /// <summary>Stumm an/aus (wie die Taste im Zug; beim Kopfhoerer: Lautstaerke 0 und zurueck).</summary>
        public void PressMute590()
        {
            if (!_zg.Connected) return;
            if (What == Kind.Out)
            {
                int r = Raw;
                if (r > 0) { _restore = r; _zg.Set(ParamName, 0); }
                else _zg.Set(ParamName, _restore > 0 ? _restore : 64);
                InvalidateChrome();
                return;
            }
            if (What == Kind.Fx) return;
            PressKey();
        }

        /// <summary>„Im Stream stumm“ umschalten (nur Mikro, Voice, Game).</summary>
        public void ToggleStream590()
        {
            if (!_zg.Connected || !HasStream590) return;
            string p = What == Kind.Mic ? "strm_mic_mute" : What == Kind.Voice ? "strm_voice_mute" : "strm_game_mute";
            _zg.SetSwitch(p, InStream590);
            InvalidateChrome();
        }
    }
}
