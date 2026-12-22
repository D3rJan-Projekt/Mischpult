using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.11: Akku-Sparmodus – am Laptop im Akkubetrieb (oder nur bei Windows-Energiesparen) weniger Bilder pro Sekunde,
    /// Leucht-Effekte aus, dazu Stille-Sparen und Verdeckt-Pause. Am Netzteil wieder alles wie eingestellt. Standard aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal static readonly string[] BatteryModeNames5110 = { "Aus", "Im Akkubetrieb", "Nur bei Windows-Energiesparen" };
        internal static readonly int[] BatteryFpsValues5110 = { 30, 20, 45 };
        internal static readonly string[] BatteryFpsNames5110 = { "30", "20", "45" };

        private bool _battery5110;
        private string _batteryInfo5110 = "–";
        private Timer _batteryTimer5110;

        private int BatteryFps5110 => Array.IndexOf(BatteryFpsValues5110, _settings.BatteryFps) >= 0 ? _settings.BatteryFps : 30;
        /// <summary>Spart der Akku-Modus gerade Leucht-Effekte?</summary>
        private bool BatteryFxSaving5110 => _battery5110 && !_settings.BatteryFxKeep;
        /// <summary>Stille-Sparen und Verdeckt-Pause gerade vom Akku-Modus mit an?</summary>
        private bool BatteryExtras5110 => _battery5110 && !_settings.BatteryExtrasOff;

        [StructLayout(LayoutKind.Sequential)]
        private struct SystemPowerStatus5110
        {
            public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
            public int BatteryLifeTime, BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out SystemPowerStatus5110 s);

        /// <summary>Strom gerade: onBattery = Akku, saver = Windows-Energiesparen an, percent (−1 = unbekannt), hasBattery.</summary>
        private bool ReadPower5110(out bool onBattery, out bool saver, out int percent, out bool hasBattery)
        {
            onBattery = saver = false; percent = -1; hasBattery = false;
            string demo = _demo ? Environment.GetEnvironmentVariable("MISCHPULT_DEMO_BATTERY") : null;
            if (!string.IsNullOrEmpty(demo))
            {
                hasBattery = true; onBattery = demo == "1" || demo == "SAVER"; saver = demo == "SAVER"; percent = onBattery ? 47 : 100;
                return true;
            }
            if (!Win32.IsWindows) return false;
            try
            {
                if (!GetSystemPowerStatus(out var s)) return false;
                hasBattery = s.BatteryFlag != 128 && s.BatteryFlag != 255;
                onBattery = s.ACLineStatus == 0;
                saver = s.SystemStatusFlag == 1;
                percent = s.BatteryLifePercent <= 100 ? s.BatteryLifePercent : -1;
                return true;
            }
            catch { return false; }
        }

        private void SetBatteryWatch5110()
        {
            bool want = _settings.BatteryMode > 0;
            if (!want)
            {
                _batteryTimer5110?.Dispose(); _batteryTimer5110 = null;
                ApplyBattery5110(false, false);
                return;
            }
            if (_batteryTimer5110 == null)
            {
                _batteryTimer5110 = new Timer { Interval = 5000 };
                _batteryTimer5110.Tick += (s, e) => CheckBattery5110(true);
                _batteryTimer5110.Start();
            }
            CheckBattery5110(false);
        }

        private void CheckBattery5110(bool osd)
        {
            bool active = false;
            if (_settings.BatteryMode > 0 && ReadPower5110(out bool bat, out bool saver, out int pct, out bool has))
            {
                active = _settings.BatteryMode == 1 ? bat : saver;
                _batteryInfo5110 = !has ? "kein Akku gefunden" : (bat ? "Akku" : "Netzteil") + (pct >= 0 ? " " + pct + " %" : "") + (saver ? " · Windows-Energiesparen an" : "");
            }
            else _batteryInfo5110 = _settings.BatteryMode > 0 ? "unbekannt" : "–";
            ApplyBattery5110(active, osd);
        }

        private void ApplyBattery5110(bool active, bool osd)
        {
            if (active == _battery5110) return;
            bool fxBefore = GameFxSaving;
            _battery5110 = active;
            if (GameFxSaving != fxBefore) ApplyFxStatics(true);
            if (!active && _idleSlow580 && !_settings.IdleFpsOn) { _idleSlow580 = false; _quietSince580 = -1; }
            if (!active && _occluded580 && !_settings.OccludedPauseOn) { _occluded580 = false; SetGameState(_gaming, _coveredGame580); }
            UpdateFps();
            if (osd) ShowOsd("Akku-Sparmodus", active ? "AN · " + BatteryFps5110 + " Bilder/s" : "AUS · Netzteil", -1, active ? Theme.SoloAmber : Theme.LedGreen);
        }

        /// <summary>Fuer die Zeile „Gerade: …“ in den Leistungs-Einstellungen.</summary>
        private void AddBatteryStatus5110(List<string> parts)
        {
            if (_battery5110) parts.Add("Akku-Sparmodus → höchstens " + BatteryFps5110 + " Bilder/s" + (BatteryFxSaving5110 ? ", Leucht-Effekte gespart" : ""));
        }

        private void AddBattery5110(SPage p)
        {
            p.Choice("Akku-Sparmodus", () => "Am Laptop: läuft er auf Akku (oder nur, wenn Windows-Energiesparen an ist), zeichnet das Pult weniger Bilder pro Sekunde, spart die Leucht-Effekte " +
                    "und nutzt Stille-Sparen und Verdeckt-Pause mit – am Netzteil ist wieder alles wie eingestellt. Ton, Ducking und Push-to-Talk laufen ganz normal weiter. Gerade: " + _batteryInfo5110 +
                    (_battery5110 ? " → Sparmodus aktiv." : "."),
                BatteryModeNames5110, () => Math.Max(0, Math.Min(2, _settings.BatteryMode)), i => { _settings.BatteryMode = i; SetBatteryWatch5110(); ScheduleSave(); });
            p.Choice("Bilder pro Sekunde auf Akku", () => "Höchstens so viele Bilder pro Sekunde, solange gespart wird.", BatteryFpsNames5110,
                () => Math.Max(0, Array.IndexOf(BatteryFpsValues5110, BatteryFps5110)), i => { _settings.BatteryFps = BatteryFpsValues5110[Math.Max(0, Math.Min(2, i))]; UpdateFps(); ScheduleSave(); })
                .Visible = () => _settings.BatteryMode > 0;
            p.Toggle("Auf Akku Leucht-Effekte sparen", "Lichthöfe der LEDs, Nachglühen und Fader-Leuchten aus, solange gespart wird (wie im Spiele-Modus).",
                () => !_settings.BatteryFxKeep, v => { bool before = GameFxSaving; _settings.BatteryFxKeep = !v; if (GameFxSaving != before) ApplyFxStatics(true); ScheduleSave(); })
                .Visible = () => _settings.BatteryMode > 0;
            p.Toggle("Auf Akku auch Stille-Sparen und Verdeckt-Pause", "Wie die beiden Schalter darüber, aber nur solange gespart wird – auch wenn sie sonst aus sind.",
                () => !_settings.BatteryExtrasOff, v => { _settings.BatteryExtrasOff = !v; ScheduleSave(); })
                .Visible = () => _settings.BatteryMode > 0;
        }

        // ================================================================ Start

        private void Init5110()
        {
            SetCheckWatch5110();
            SetBatteryWatch5110();
            if (_demo)
            {
                if (DemoOn("STREAMCHECKON")) _settings.StreamCheckOn = true;
                if (DemoOn("ZGDUCKON")) _settings.Zg01DuckOn = true;
                string bm = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_BATTERYMODE");
                if (!string.IsNullOrEmpty(bm) && int.TryParse(bm, out int m)) { _settings.BatteryMode = m; SetBatteryWatch5110(); }
                if (DemoOn("STREAMCHECK")) { _settings.StreamCheckOn = true; Shown += (s, e) => BeginInvoke(new Action(() => ShowStreamCheck5110())); }
            }
        }
    }
}
