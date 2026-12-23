using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.11: ZG01 im Ducking – spricht jemand (Ausloeser wie beim normalen Ducking), gehen auch GAME und/oder VOICE am ZG01
    /// (Kopfhoerer-Mix, ueber ZGDeck) mit runter und danach wieder auf den alten Wert. Dreht man waehrenddessen selbst am ZG01,
    /// bleibt es dabei. Stuerzt das Pult waehrend des Duckings ab, stellt der naechste Start die Werte wieder her. Standard aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal static readonly string[] ZgDuckWhichNames5110 = { "GAME", "VOICE", "GAME und VOICE" };
        internal static readonly int[] ZgDuckPctValues5110 = { 25, 50, 75 };
        internal static readonly string[] ZgDuckPctNames5110 = { "etwas (−25 %)", "deutlich (−50 %)", "stark (−75 %)" };

        private readonly Dictionary<string, int> _zgDuckBase5110 = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _zgDuckSent5110 = new Dictionary<string, int>();
        private readonly Dictionary<string, double> _zgDuckAt5110 = new Dictionary<string, double>();
        private readonly HashSet<string> _zgDuckLeft5110 = new HashSet<string>();
        private bool _zgDuckRestoreChecked5110;
        /// <summary>5.12.1: gerade zurueckgestellt (Wert, Zeit) – bis ZGDeck das bestaetigt, zaehlt dieser Wert als „vorher“, sonst wuerde der Regler bei jedem Mal etwas leiser.</summary>
        private readonly Dictionary<string, KeyValuePair<int, double>> _zgDuckBack5110 = new Dictionary<string, KeyValuePair<int, double>>();

        private void ZgBack5110(ZgDeckClient z, string param, int value)
        {
            z.Set(param, value);
            _zgDuckBack5110[param] = new KeyValuePair<int, double>(value, Now);
        }

        private int ZgDuckPct5110 => ZgDuckPctValues5110.Contains(_settings.Zg01DuckPct) ? _settings.Zg01DuckPct : 50;

        /// <summary>Welche ZG01-Regler mitgehen: (ZGDeck-Name, aktueller Wert 0..127 oder −1).</summary>
        private IEnumerable<KeyValuePair<string, int>> ZgDuckTargets5110(ZgDeckClient z)
        {
            int w = Math.Max(0, Math.Min(2, _settings.Zg01DuckWhich));
            if (w == 0 || w == 2) yield return new KeyValuePair<string, int>("mon_gam_lvl", z.Game);
            if (w == 1 || w == 2) yield return new KeyValuePair<string, int>("mon_vic_lvl", z.Voice);
        }

        private static int ZgRaw5110(ZgDeckClient z, string param) => param == "mon_gam_lvl" ? z.Game : param == "mon_vic_lvl" ? z.Voice : -1;

        /// <summary>Aus UpdateDucking (jedes Bild): ZG01-Regler dem Ducking nachfuehren.</summary>
        private void DuckZg5110()
        {
            var z = _zg540;
            bool live = z != null && z.Connected && z.Device && z.StateSerial > 0;   // 5.12.1: erst, wenn die Reglerwerte da sind
            if (live && !_zgDuckRestoreChecked5110) { _zgDuckRestoreChecked5110 = true; RestoreAfterCrash5110(z); }
            bool on = live && _settings.Zg01On && _settings.Zg01DuckOn;
            float amount = _settings.DuckAmount;
            float r = on && amount < -0.1f ? Math.Max(0f, Math.Min(1f, _duckDb / amount)) : 0f;
            if (!on)
            {
                if (_zgDuckBase5110.Count > 0) EndZgDuck5110(false);
                return;
            }
            double now = Now;
            float depth = ZgDuckPct5110 / 100f;
            bool changed = false;
            foreach (var t in ZgDuckTargets5110(z).ToList())
            {
                string param = t.Key; int raw = t.Value;
                if (r <= 0.001f)
                {
                    if (_zgDuckBase5110.TryGetValue(param, out int b))
                    {
                        ZgBack5110(z, param, b);   // wieder wie vorher
                        _zgDuckBase5110.Remove(param); _zgDuckSent5110.Remove(param); _zgDuckAt5110.Remove(param);
                        changed = true;
                    }
                    continue;
                }
                if (_zgDuckLeft5110.Contains(param)) continue;
                if (!_zgDuckBase5110.TryGetValue(param, out int bas))
                {
                    if (raw <= 0) continue;   // aus oder unbekannt: nichts zu ducken
                    bas = raw;
                    if (_zgDuckBack5110.TryGetValue(param, out var back) && now - back.Value < 1.0) bas = back.Key;   // 5.12.1
                    _zgDuckBase5110[param] = bas;
                    changed = true;
                }
                // selbst am ZG01 gedreht (Wert passt seit einer Sekunde nicht mehr zu dem, was wir geschickt haben)? Dann bleibt es dabei.
                if (_zgDuckSent5110.TryGetValue(param, out int sent) && raw >= 0 && raw != sent && now - _zgDuckAt5110[param] > 1.0)
                {
                    _zgDuckBase5110.Remove(param); _zgDuckSent5110.Remove(param); _zgDuckAt5110.Remove(param);
                    _zgDuckLeft5110.Add(param);
                    changed = true;
                    continue;
                }
                int target = Math.Max(0, Math.Min(127, (int)Math.Round(bas * (1f - depth * r))));
                if (!_zgDuckSent5110.TryGetValue(param, out int s0) || s0 != target)
                {
                    z.Set(param, target);
                    _zgDuckSent5110[param] = target;
                    _zgDuckAt5110[param] = now;
                }
            }
            if (r <= 0.001f) _zgDuckLeft5110.Clear();
            // Regler, die nicht mehr mitgehen sollen (Auswahl geaendert): zurueck
            foreach (var param in _zgDuckBase5110.Keys.Except(ZgDuckTargets5110(z).Select(t => t.Key)).ToList())
            {
                ZgBack5110(z, param, _zgDuckBase5110[param]);
                _zgDuckBase5110.Remove(param); _zgDuckSent5110.Remove(param); _zgDuckAt5110.Remove(param);
                changed = true;
            }
            if (changed) WriteZgDuckFile5110();
        }

        /// <summary>Alles zurueck auf die Werte von vorher (Schalter aus, ZG01 weg, Beenden).</summary>
        private void EndZgDuck5110(bool exiting)
        {
            var z = _zg540;
            bool sent = false;
            if (z != null && z.Connected)
                foreach (var kv in _zgDuckBase5110.ToList()) { ZgBack5110(z, kv.Key, kv.Value); sent = true; }
            if (z != null && z.Connected) { _zgDuckBase5110.Clear(); _zgDuckSent5110.Clear(); _zgDuckAt5110.Clear(); _zgDuckLeft5110.Clear(); }
            if (_zgDuckBase5110.Count == 0 && _zgDuckRestoreChecked5110) WriteZgDuckFile5110();   // 5.12.1: Sicherung vom Absturz nicht loeschen, bevor das ZG01 da war
            if (exiting && sent) System.Threading.Thread.Sleep(250);   // Nachricht noch rausgehen lassen
        }

        // ---- Absturz-Schutz: Werte von vorher in einer kleinen Datei (nur auf diesem PC)
        private string ZgDuckFile5110
        {
            get
            {
                if (_demo) return Path.Combine(Path.GetTempPath(), "mischpult-demo-zg01-ducking.txt");
                string dir = MixerSettings.Portable ? MixerSettings.PortableFolder : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mischpult");
                return Path.Combine(dir, "zg01-ducking.txt");
            }
        }

        private void WriteZgDuckFile5110()
        {
            try
            {
                string f = ZgDuckFile5110;
                if (_zgDuckBase5110.Count == 0) { if (File.Exists(f)) File.Delete(f); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, string.Join("\n", _zgDuckBase5110.Select(kv => kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture))));
            }
            catch { }
        }

        /// <summary>Beim ersten Kontakt mit dem ZG01: lag noch etwas geduckt (Absturz)? Dann zurueckstellen – nur, wenn der Regler noch tiefer steht.</summary>
        private void RestoreAfterCrash5110(ZgDeckClient z)
        {
            try
            {
                string f = ZgDuckFile5110;
                if (!File.Exists(f)) return;
                foreach (var line in File.ReadAllLines(f))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0 || !int.TryParse(line.Substring(i + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int b)) continue;
                    string param = line.Substring(0, i);
                    int raw = ZgRaw5110(z, param);
                    if (raw >= 0 && raw < b && b <= 127) ZgBack5110(z, param, b);
                }
                File.Delete(f);
            }
            catch { }
        }

        private string ZgDuckText5110()
        {
            if (!_settings.Zg01DuckOn) return "";
            var z = _zg540;
            if (z == null || !z.Connected) return "ZGDeck nicht verbunden.";
            if (_zgDuckBase5110.Count == 0) return "Gerade nicht geduckt.";
            return "Gerade geduckt: " + string.Join(", ", _zgDuckBase5110.Select(kv => (kv.Key == "mon_gam_lvl" ? "GAME" : "VOICE") + " " +
                (int)Math.Round(kv.Value * 100 / 127.0) + " % → " + (_zgDuckSent5110.TryGetValue(kv.Key, out int s) ? (int)Math.Round(s * 100 / 127.0) + " %" : "…"))) + ".";
        }

        /// <summary>Einstellungen (ZG01-Abschnitt).</summary>
        private void AddZgDuck5110(SPage p)
        {
            p.Toggle("ZG01 im Ducking", () => "Spricht jemand (Auslöser wie beim Ducking), gehen auch Regler am ZG01 mit runter – im Kopfhörer-Mix des ZG01, über ZGDeck – und danach wieder auf den alten Wert. " +
                    "Gut für Ton, der am Mischpult vorbei direkt ins ZG01 läuft. Drehst du währenddessen selbst am ZG01, bleibt es dabei. Braucht „Ducking“ an. " + ZgDuckText5110(),
                () => _settings.Zg01DuckOn, v => { _settings.Zg01DuckOn = v; if (!v) EndZgDuck5110(false); ScheduleSave(); }).Visible = () => _settings.Zg01On;
            p.Choice("ZG01: was mitgeht", () => "Welche ZG01-Regler beim Ducking leiser werden.", ZgDuckWhichNames5110,
                () => Math.Max(0, Math.Min(2, _settings.Zg01DuckWhich)), i => { _settings.Zg01DuckWhich = i; ScheduleSave(); })
                .Visible = () => _settings.Zg01On && _settings.Zg01DuckOn;
            p.Choice("ZG01: wie viel leiser", () => "Um wie viel der Regler am ZG01 heruntergeht (vom aktuellen Wert). Das Tempo folgt dem Ducking.", ZgDuckPctNames5110,
                () => Math.Max(0, Array.IndexOf(ZgDuckPctValues5110, ZgDuckPct5110)), i => { _settings.Zg01DuckPct = ZgDuckPctValues5110[Math.Max(0, Math.Min(2, i))]; ScheduleSave(); })
                .Visible = () => _settings.Zg01On && _settings.Zg01DuckOn;
        }
    }
}
