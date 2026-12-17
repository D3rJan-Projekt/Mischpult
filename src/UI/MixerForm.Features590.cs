using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // ================================================================ 5.9: ZG01 in Meterbridge und Studio-Leiste

        private void Init590()
        {
            if (_demo)
            {
                if (DemoOn("ZG01BRIDGE")) _settings.Zg01BridgeOn = true;
                if (DemoOn("ZG01SIDE")) _settings.Zg01SideOn = true;
            }
            MeterBridge.ZgBadges590 = _settings.Zg01BridgeOn;
        }

        private void SetZgBridge590(bool on)
        {
            _settings.Zg01BridgeOn = on;
            MeterBridge.ZgBadges590 = on;
            _bridge?.Restyle();
            if (_bridgeWin != null && !_bridgeWin.IsDisposed) _bridgeWin.Bridge.Restyle();
            ScheduleSave();
        }

        private void SetZgSide590(bool on)
        {
            _settings.Zg01SideOn = on;
            _sideSig500 = null; _nextSide500 = 0;
            ScheduleSave();
        }

        /// <summary>Steht der Baustein „ZG01“ gerade in der Studio-Leiste?</summary>
        private bool ZgSideShown590 => _settings.Zg01SideOn && _settings.Zg01On && _zgStrips540.Count > 0;

        private static string ZgKey590(Zg01Strip s) => s?.BridgeKey != null && s.BridgeKey.Length > 3 ? s.BridgeKey.Substring(3) : "";

        /// <summary>Zeile "zgr:mic" (oder "zgm:mic", "zgs:mic") → ZG01-Zug.</summary>
        private Zg01Strip ZgStripFor590(string id)
        {
            if (id == null || id.Length < 5) return null;
            string k = id.Substring(4);
            foreach (var s in _zgStrips540) if (ZgKey590(s) == k) return s;
            return null;
        }

        /// <summary>Baustein „ZG01“: Ueberschrift und je Kanal eine Zeile (Pegel, M, Stream-Licht). FX hat keinen eigenen Pegel – bleibt weg.</summary>
        private void AddZgSide590(List<StudioSide500.Item> l)
        {
            if (!ZgSideShown590) return;
            var z = _zg540;
            bool live = z != null && z.Connected && z.Device;
            l.Add(new StudioSide500.Item { Kind = 2, Text = live ? "ZG01" : z != null && z.Connected ? "ZG01 – NICHT ANGESCHLOSSEN" : "ZG01 – ZGDECK FEHLT" });
            foreach (var s in _zgStrips540)
            {
                if (s.What == Zg01Strip.Kind.Fx || StripHidden550(s)) continue;
                l.Add(new StudioSide500.Item
                {
                    Kind = 7, Id = "zgr:" + ZgKey590(s), Text = s.ShortName590, Color = s.DisplayColor,
                    On = s.Muted590, Act = s.HasStream590 && s.Live590 && s.InStream590, Warn = s.HasStream590 && s.Live590 && !s.InStream590, Off = !s.Live590,
                });
            }
        }

        private bool OnSide590(string id, bool right)
        {
            if (id == null || !(id.StartsWith("zgm:") || id.StartsWith("zgs:") || id.StartsWith("zgr:"))) return false;
            var s = ZgStripFor590(id);
            if (s == null) return true;
            if (id.StartsWith("zgm:")) s.PressMute590();
            else if (id.StartsWith("zgs:")) s.ToggleStream590();
            else RevealStrip550(s.BridgeKey);   // Name: zum Zug springen
            return true;
        }

        private string SideTip590(string id)
        {
            if (id == null) return null;
            var s = ZgStripFor590(id);
            if (s == null) return null;
            if (id.StartsWith("zgm:")) return s.What == Zg01Strip.Kind.Mic ? "Mikrofon am ZG01 stumm an/aus" : "Im Kopfhörer stumm an/aus (merkt sich die Lautstärke)";
            if (id.StartsWith("zgs:")) return (s.InStream590 ? "Geht in den Stream – Klick: im Stream stumm" : "NICHT im Stream – Klick: wieder in den Stream")
                + "\nNur der Stream-Mix des ZG01 (USB „Stream“) – im Kopfhörer bleibt es, wie es ist.";
            if (id.StartsWith("zgr:")) return s.BridgeTip590 + "\nKlick: zum Zug springen";
            return null;
        }

        /// <summary>Jedes Bild (aus UpdateZg540): ZG01-Pegel in der Studio-Leiste nachziehen.</summary>
        private void TickSide590()
        {
            if (_side500 == null || !ZgSideShown590) return;
            if (_side500.ZgStrip590 == null) _side500.ZgStrip590 = id => ZgStripFor590(id);
            _side500.TickZg590();
        }

        /// <summary>5.9.1: im Rechtsklick-Menue jedes ZG01-Zugs – Leiste und Meterbridge direkt an/aus, ohne zu suchen.</summary>
        private void AddZgShow590(ToolStripItemCollection items)
        {
            items.Add(new ToolStripMenuItem("In der Studio-Leiste zeigen (Pegel, M, Stream)", null, (o, e) => SetZgSide590(!_settings.Zg01SideOn))
            {
                Checked = _settings.Zg01SideOn,
                Enabled = _settings.StudioUiOn,
                ToolTipText = _settings.StudioUiOn ? "Baustein „ZG01“ in der Leiste rechts, unter SZENEN" : "Braucht die Studio-Oberfläche (Leiste rechts)",
            });
            items.Add(new ToolStripMenuItem("MUTE und Stream-Licht in der Meterbridge", null, (o, e) =>
            {
                bool on = !_settings.Zg01BridgeOn;
                SetZgBridge590(on);
                if (on && _settings.BridgeOff) SetBridge(true);   // ohne Meterbridge saehe man nichts
            })
            {
                Checked = _settings.Zg01BridgeOn,
                ToolTipText = _settings.BridgeOff ? "Schaltet auch die Meterbridge (große Pegel oben) ein" : "Über den ZG01-Spalten der Meterbridge oben",
            });
        }
    }
}