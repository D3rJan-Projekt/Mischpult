using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Mischpult.Native;

namespace Mischpult
{
    /// <summary>
    /// 5.10: Schneller starten. (1) Startprofil: .NET merkt sich, welche Teile beim Start uebersetzt werden, und uebersetzt
    /// sie beim naechsten Start schon vorab auf den anderen Prozessorkernen (Multicore-JIT, Windows). (2) Zeitplan des Starts
    /// fuer die Bild-Statistik. Aus = Datei „aus.txt“ im Ordner „Startprofil“ (wird vor dem Laden der Einstellungen gelesen, darum nicht in settings.json).
    /// </summary>
    internal static class Start5100
    {
        private static readonly Stopwatch _sw = new Stopwatch();
        private static double _toMain = double.NaN;
        private static readonly List<KeyValuePair<string, double>> _marks = new List<KeyValuePair<string, double>>();
        /// <summary>Lief der Start mit Startprofil? (null = nicht versucht)</summary>
        public static bool? JitOn;
        /// <summary>Gab es schon ein Profil vom letzten Start (dann wirkt es jetzt)?</summary>
        public static bool JitHadProfile;
        /// <summary>Nur fuer Tests: anderer Ordner fuer das Startprofil.</summary>
        internal static string DirOverride;

        public static void Begin()
        {
            _sw.Restart();
            try { _toMain = Math.Max(0, (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds); } catch { _toMain = double.NaN; }
        }

        /// <summary>Zeitpunkt merken (einmal je Name).</summary>
        public static void Mark(string name)
        {
            lock (_marks)
            {
                if (_marks.Any(m => m.Key == name)) return;
                _marks.Add(new KeyValuePair<string, double>(name, _sw.Elapsed.TotalSeconds));
            }
        }

        public static bool Has(string name) { lock (_marks) return _marks.Any(m => m.Key == name); }

        /// <summary>Nur auf diesem PC (nie in der Cloud): %LocalAppData%\Mischpult\Startprofil, portabel neben den Daten.</summary>
        private static string ProfileDir
        {
            get
            {
                if (DirOverride != null) return DirOverride;
                if (MixerSettings.Portable) return Path.Combine(MixerSettings.PortableFolder, "Startprofil");
                string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(la)) la = Path.GetTempPath();
                return Path.Combine(la, "Mischpult", "Startprofil");
            }
        }
        private static string OffFile => Path.Combine(ProfileDir, "aus.txt");
        private static string ProfileName => "Mischpult-" + Program.Version + ".jit";

        /// <summary>Ganz am Anfang von Main (nicht in der Vorschau): Startprofil anwerfen.</summary>
        public static void BeginJit()
        {
            try
            {
                if (File.Exists(OffFile)) { JitOn = false; return; }
                Directory.CreateDirectory(ProfileDir);
                JitHadProfile = File.Exists(Path.Combine(ProfileDir, ProfileName));
                foreach (var f in Directory.GetFiles(ProfileDir, "Mischpult-*.jit"))   // Profile alter Versionen passen nicht mehr
                    if (!string.Equals(Path.GetFileName(f), ProfileName, StringComparison.OrdinalIgnoreCase)) try { File.Delete(f); } catch { }
                System.Runtime.ProfileOptimization.SetProfileRoot(ProfileDir);
                System.Runtime.ProfileOptimization.StartProfile(ProfileName);
                JitOn = true;
            }
            catch { JitOn = null; }
        }

        /// <summary>Schalter in den Einstellungen: aus = Datei anlegen und Profile loeschen, an = Datei weg.</summary>
        public static void SetEnabled(bool on)
        {
            try
            {
                Directory.CreateDirectory(ProfileDir);
                if (on) { if (File.Exists(OffFile)) File.Delete(OffFile); }
                else
                {
                    File.WriteAllText(OffFile, "Startprofil aus (Mischpult → OPTIONEN → Allgemein → „Schneller starten“).");
                    foreach (var f in Directory.GetFiles(ProfileDir, "*.jit")) try { File.Delete(f); } catch { }
                }
            }
            catch { }
        }

        /// <summary>Nach dem Laden der Einstellungen: Schalter und Datei „aus.txt“ in Einklang bringen (z. B. nach einem Import).</summary>
        public static void Sync(bool on)
        {
            if (on ? JitOn == false : JitOn != false) SetEnabled(on);
        }

        private static string S(double v) => v.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"));

        /// <summary>Zeilen fuer die Bild-Statistik.</summary>
        public static IEnumerable<string> Lines()
        {
            KeyValuePair<string, double>[] m;
            lock (_marks) m = _marks.ToArray();
            if (m.Length == 0) yield break;
            double pre = double.IsNaN(_toMain) ? 0 : _toMain;
            var last = m[m.Length - 1];
            yield return "Start bis „" + last.Key + "“: " + S(pre + last.Value) + " s" + (double.IsNaN(_toMain) ? "" : " (davon " + S(_toMain) + " s bis das Programm lief)");
            var parts = new List<string>();
            double prev = 0;
            foreach (var x in m) { parts.Add(x.Key + " +" + S(x.Value - prev)); prev = x.Value; }
            yield return string.Join(" · ", parts);
            yield return "Startprofil: " + (JitOn == true ? (JitHadProfile ? "an, hat diesmal geholfen" : "an, wird diesmal erst angelegt") : JitOn == false ? "aus" : Win32.IsWindows ? "–" : "– (nur unter Windows)");
        }
    }
}
