using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Linq;
using Mischpult.Audio;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8: Optimierungen – Studio-Leiste als fertiges Bild, nur Geaendertes neu zeichnen, weniger Speicher-Muell pro Bild,
    /// genauere Bild-Statistik (wo die Zeit hingeht) und Extras.
    /// </summary>
    internal sealed partial class MixerForm
    {
        /// <summary>Alles, was die Studio-Leiste zeigt, als Zahl (alle 0,15 s – frueher ein langer Text).</summary>
        private string SideSig580(List<StudioSide500.Item> items)
        {
            unchecked
            {
                long h = 1469598103934665603L;
                void A(long v) { h = (h ^ v) * 1099511628211L; }
                long S(string s) => s == null ? 7 : s.GetHashCode();
                A(Theme.Design); A(_settings.StudioSideBlue ? 1 : 2); A(Theme.Accent.ToArgb()); A(_side500.Width); A(_side500.Height);
                foreach (var i in items)
                {
                    A(i.Kind); A(S(i.Id)); A(S(i.Text)); A(S(i.Small)); A(S(i.Icon)); A(i.Sym);
                    A((i.On ? 1 : 0) | (i.Act ? 2 : 0) | (i.Off ? 4 : 0) | (i.Warn ? 8 : 0) | (i.Short ? 16 : 0));
                    A(i.Color.ToArgb());   // 5.9
                    if (i.Row != null) foreach (var k in i.Row) { A(S(k.Id)); A(S(k.Icon)); A(S(k.Text)); A((k.On ? 1 : 0) | (k.Act ? 2 : 0) | (k.Off ? 4 : 0)); }
                    if (i.Entries != null)
                        foreach (var k in i.Entries) { A(k.Kind); A(S(k.Id)); A(S(k.Text)); A(k.Color.ToArgb()); A(k.Sym); A(S(k.Grp)); A((k.On ? 1 : 0) | (k.Off ? 4 : 0)); }
                }
                return h.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // 5.8: Puffer, die jeden Takt wiederverwendet werden (Schalter: Theme.Pool580)
        private readonly Dictionary<ChannelConfig, float[]> _peaks580 = new Dictionary<ChannelConfig, float[]>();
        private readonly List<KeyValuePair<string, Color>> _members580 = new List<KeyValuePair<string, Color>>();
        private readonly float[] _pk580 = new float[4];

        /// <summary>Kanalpegel-Sammler fuer diesen Takt: alte Felder auf 0 (gleiches Ergebnis wie ein neues Woerterbuch).</summary>
        private Dictionary<ChannelConfig, float[]> Peaks580()
        {
            if (!Theme.Pool580) return new Dictionary<ChannelConfig, float[]>();
            if (_peaks580.Count > Math.Max(64, _settings.Channels.Count * 4)) _peaks580.Clear();   // alte Kanaele (Profil gewechselt)
            foreach (var p in _peaks580.Values) Array.Clear(p, 0, p.Length);
            return _peaks580;
        }

        /// <summary>Wie GroupPeak, aber in einen Puffer (sofort verbrauchen!).</summary>
        private float[] GroupPeak580(GroupConfig g)
        {
            var r = _pk580;
            Array.Clear(r, 0, 4);
            foreach (var id in g.Members)
                if (_channelPeak.TryGetValue(id, out var pk))
                    for (int i = 0; i < 4 && i < pk.Length; i++) r[i] = Math.Max(r[i], pk[i]);
            return r;
        }

        /// <summary>Wie MicPeak, aber in einen Puffer (sofort verbrauchen!).</summary>
        private float[] MicPeak580()
        {
            var r = _pk580;
            var m = _snap.Mic;
            if (m == null) { Array.Clear(r, 0, 4); return r; }
            bool off = PathMute ? _pathMuted : m.Mute;
            r[0] = off ? 0f : m.PeakL; r[1] = off ? 0f : m.PeakR; r[2] = m.PeakL; r[3] = m.PeakR;
            return r;
        }

        /// <summary>Wie DevicePeak, aber in einen Puffer (sofort verbrauchen!).</summary>
        private float[] DevicePeak580(DeviceState d)
        {
            var r = _pk580;
            if (d == null) { Array.Clear(r, 0, 4); return r; }
            float g = d.Mute ? 0f : (float)Math.Pow(10, Math.Max(-100f, Math.Min(0f, d.VolumeDb)) / 20.0);
            r[0] = d.PeakL * g; r[1] = d.PeakR * g; r[2] = d.PeakL; r[3] = d.PeakR;
            return r;
        }
    }
}

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // ================================================================ 5.8 Start und Schalter

        private void Init580()
        {
            if (_demo)
            {
                // Vorschau: zum Vergleichen und Testen
                if (DemoOn("PARTIALOFF")) _settings.PartialChromeOff = true;
                if (DemoOn("SIDECACHEOFF")) _settings.SideCacheOff = true;
                if (DemoOn("POOLOFF")) _settings.PoolOff = true;
                if (DemoOn("STATSDETAILOFF")) _settings.StatsDetailOff = true;
                if (DemoOn("IDLEFPS")) _settings.IdleFpsOn = true;
                if (DemoOn("OCCLUDEDPAUSE")) _settings.OccludedPauseOn = true;
                if (DemoOn("TRIMMEM")) _settings.TrimMemoryOn = true;
            }
            ApplyStatics580();
            Activated += (s, e) => OnActivated580();
        }

        /// <summary>Statische Schalter aus den Einstellungen.</summary>
        private void ApplyStatics580()
        {
            StripBase.PartialChrome = !_settings.PartialChromeOff;
            StudioSide500.CacheOn580 = !_settings.SideCacheOff;
            Theme.Pool580 = !_settings.PoolOff;
            Perf580.On = _settings.StatsOverlay && !_settings.StatsDetailOff;
        }

        /// <summary>Alles neu zeichnen (nach einem Schalter, der das Zeichnen betrifft).</summary>
        private void RepaintAll580()
        {
            foreach (var s in BridgeStrips()) s.InvalidateChrome();
            _side500?.Changed();
            _bridge?.Restyle();
            _top?.Invalidate();
        }

        private void SetPartial580(bool on) { _settings.PartialChromeOff = !on; ApplyStatics580(); RepaintAll580(); ScheduleSave(); }
        private void SetSideCache580(bool on) { _settings.SideCacheOff = !on; ApplyStatics580(); _side500?.Changed(); ScheduleSave(); }

        private void SetPool580(bool on)
        {
            _settings.PoolOff = !on;
            ApplyStatics580();
            if (!on) Theme.ClearPools580();   // Vorrat beim naechsten Takt freigeben
            RepaintAll580();
            ScheduleSave();
        }

        private void SetStatsDetail580(bool on) { _settings.StatsDetailOff = !on; ApplyStatics580(); UpdateStatsOverlay(); ScheduleSave(); }

        private void SetIdleFps580(bool on)
        {
            _settings.IdleFpsOn = on;
            if (!on && _idleSlow580) { _idleSlow580 = false; UpdateFps(); }
            ScheduleSave();
        }

        private void SetOccluded580(bool on)
        {
            _settings.OccludedPauseOn = on;
            if (!on && _occluded580) { _occluded580 = false; SetGameState(_gaming, _coveredGame580); }
            ScheduleSave();
        }

        private void SetTrim580(bool on) { _settings.TrimMemoryOn = on; _bgSince580 = -1; ScheduleSave(); }

        // ================================================================ 5.8 Takt

        private bool _idleSlow580, _occluded580, _coveredGame580, _trimmed580, _demoTrim580;
        private double _quietSince580 = -1, _bgSince580 = -1;

        /// <summary>Aus dem Takt (jedes Bild): Startzeit, Messwerte an/aus, Stille, Speicher freigeben.</summary>
        private void Tick580(double now)
        {
            Perf580.On = _settings.StatsOverlay && !_settings.StatsDetailOff;
            if (double.IsNaN(Perf580.StartSec) && PultShown)   // erster Takt mit sichtbarem Pult = erstes Bild
            {
                Start5100.Mark("erstes Bild");   // 5.10
                try { Perf580.StartSec = Math.Max(0, (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds); }
                catch { Perf580.StartSec = 0; }
            }
            TickIdle580(now);
            TickTrim580(now);
        }

        // ---- Bei Stille weniger Bilder
        private void TickIdle580(double now)
        {
            bool idle = false;
            if ((_settings.IdleFpsOn || BatteryExtras5110) && PultShown)   // 5.11: auch im Akku-Sparmodus
            {
                bool quiet;
                long inputMs;
                if (_demo && DemoOn("IDLENOW")) { quiet = true; inputMs = long.MaxValue; }
                else
                {
                    quiet = MaxLevel580() < 0.002f;   // etwa −54 dB: nichts spielt
                    inputMs = Native.Win32.IsWindows ? FullScreen.IdleMs() : 0;
                }
                if (!quiet || inputMs < 3000) _quietSince580 = -1;
                else if (_quietSince580 < 0) _quietSince580 = now;
                idle = _quietSince580 >= 0 && now - _quietSince580 >= 3.0;
            }
            else _quietSince580 = -1;
            if (idle == _idleSlow580) return;
            _idleSlow580 = idle;
            UpdateFps();
        }

        /// <summary>Lautester Pegel gerade (Kanaele vor dem Fader, Mikro, Ausgaenge).</summary>
        private float MaxLevel580()
        {
            float m = 0f;
            foreach (var pk in _channelPeak.Values)
                if (pk != null) for (int i = 0; i < pk.Length; i++) m = Math.Max(m, pk[i]);
            if (_snap?.Mic != null) m = Math.Max(m, Math.Max(_snap.Mic.PeakL, _snap.Mic.PeakR));
            if (_snap?.Devices != null) foreach (var d in _snap.Devices) m = Math.Max(m, Math.Max(d.PeakL, d.PeakR));
            return m;
        }

        // ---- Speicher freigeben, wenn das Pult laenger versteckt ist
        private void TickTrim580(double now)
        {
            if (_demo && DemoOn("TRIMNOW") && !_demoTrim580 && now > 4) { _demoTrim580 = true; Trim580(); return; }   // Vorschau: einmal
            if (!_settings.TrimMemoryOn || !_bgSaving) { _bgSince580 = -1; if (!_bgSaving) _trimmed580 = false; return; }
            if (_bgSince580 < 0) _bgSince580 = now;
            if (_trimmed580 || now - _bgSince580 < 60) return;
            _trimmed580 = true;
            Trim580();
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr min, IntPtr max);

        /// <summary>Zwischenbilder, Vorrat und nicht mehr gebrauchten Speicher freigeben. Beim Zurueckholen wird alles einmal neu gezeichnet.</summary>
        internal void Trim580()
        {
            long before = 0;
            try { before = Environment.WorkingSet; } catch { }
            foreach (var s in BridgeStrips()) s.Release580();
            _side500?.Release580();
            _bridge?.Release580();
            if (BridgeWinShown == false && _bridgeWin != null && !_bridgeWin.IsDisposed) _bridgeWin.Bridge.Release580();
            Theme.ClearPools580();
            Theme.Sweep580();
            try
            {
                System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
            catch { }
            if (Native.Win32.IsWindows && !_demo)
                try { SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { }
            long after = before;
            try { after = Environment.WorkingSet; } catch { }
            Perf580.TrimAt = System.Diagnostics.Stopwatch.GetTimestamp();
            Perf580.TrimMB = Math.Max(0, before - after) / 1048576.0;
        }

        // ---- Verdecktes Pult nicht zeichnen
        /// <summary>Liegt ueberall ueber dem Pult ein Fenster eines anderen Programms? (20 Punkte im Fenster)</summary>
        private bool Occluded580()
        {
            if (_demo) return DemoOn("OCCLUDEDNOW");
            if (!Native.Win32.IsWindows || !IsHandleCreated || !Visible || WindowState == FormWindowState.Minimized) return false;
            try
            {
                var cr = ClientRectangle;
                if (cr.Width < 20 || cr.Height < 20) return false;
                for (int iy = 0; iy < 4; iy++)
                    for (int ix = 0; ix < 5; ix++)
                    {
                        var p = PointToScreen(new System.Drawing.Point(cr.Left + cr.Width * (2 * ix + 1) / 10, cr.Top + cr.Height * (2 * iy + 1) / 8));
                        IntPtr h = Native.Win32.WindowFromPoint(new Native.Win32.POINT(p.X, p.Y));
                        if (h == IntPtr.Zero) continue;   // ausserhalb aller Bildschirme
                        IntPtr root = GetAncestor(h, 2);   // GA_ROOT
                        if (root == Handle) return false;   // hier ist das Pult zu sehen
                        Native.Win32.GetWindowThreadProcessId(root != IntPtr.Zero ? root : h, out uint pid);
                        if (pid == OwnPid) return false;    // eigenes Fenster (Einstellungen, Einblendung …): lieber weiterzeichnen
                    }
                return true;
            }
            catch { return false; }
        }

        /// <summary>Aus TickPerf (zweimal pro Sekunde): verdeckt-Zustand aus Spiel und anderen Fenstern.</summary>
        private bool Covered580(bool coveredByGame)
        {
            _coveredGame580 = coveredByGame;
            _occluded580 = (_settings.OccludedPauseOn || BatteryExtras5110) && !coveredByGame && Occluded580();   // 5.11: auch im Akku-Sparmodus
            return coveredByGame || _occluded580;
        }

        /// <summary>Pult wieder vorne: sofort pruefen statt bis zu einer halben Sekunde ein altes Bild zu zeigen.</summary>
        private void OnActivated580()
        {
            if (!_occluded580) return;
            _occluded580 = false;
            SetGameState(_gaming, _coveredGame580);
        }
    }
}

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // ================================================================ 5.8 Bild-Statistik: wo die Zeit hingeht

        private double _statsCopied580 = -1;

        private void AddStatsLines580(List<StatsOverlay.Line> l)
        {
            if (!_settings.StatsDetailOff)
            {
                l.Add(new StatsOverlay.Line("WO DIE ZEIT HINGEHT", 1));
                foreach (var t in Perf580.Lines(_side500 != null && _side500.Visible)) l.Add(new StatsOverlay.Line(t));
                var on = new List<string>();
                if (StripBase.PartialChrome) on.Add("nur Geändertes");
                if (StudioSide500.CacheOn580 && _side500 != null) on.Add("Leisten-Bild");
                if (Theme.Pool580) on.Add("Vorrat");
                if (_settings.IdleFpsOn) on.Add("Stille-Sparen");
                if (_settings.OccludedPauseOn) on.Add("verdeckt-Pause");
                if (_settings.TrimMemoryOn) on.Add("Speicher frei");
                if (_battery5110) on.Add("Akku-Sparen (" + BatteryFps5110 + " Bilder/s)");   // 5.11
                if (on.Count > 0) l.Add(new StatsOverlay.Line("An: " + string.Join(" · ", on), 4));
                l.Add(new StatsOverlay.Line("START", 1));   // 5.10: wie lange der Start gedauert hat, und wofuer
                foreach (var t in Start5100.Lines()) l.Add(new StatsOverlay.Line(t));
                l.Add(new StatsOverlay.Line("PEGEL", 1));   // 5.8.1: woher die Pegel kommen, wie weit sie auseinander liegen
                foreach (var t in PegelLines581()) l.Add(new StatsOverlay.Line(t));
            }
            if (_statsCopied580 >= 0 && _clock.Elapsed.TotalSeconds - _statsCopied580 < 2.5)
                l.Add(new StatsOverlay.Line("✓ Messwerte in die Zwischenablage kopiert", 2));
        }

        /// <summary>Alle Zeilen der Bild-Statistik als Text (zum Einfuegen in eine Nachricht).</summary>
        internal string StatsText580()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("Mischpult ").Append(Program.Version).Append(" · ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append("\r\n");
            foreach (var line in StatsLines())
            {
                if (line.Text.StartsWith("✓", StringComparison.Ordinal)) continue;
                sb.Append(line.Kind == 1 ? "\r\n" + line.Text : line.Text).Append("\r\n");
            }
            return sb.ToString();
        }

        private void CopyStats580()
        {
            string t = StatsText580();
            try { Clipboard.SetText(t); _statsCopied580 = _clock.Elapsed.TotalSeconds; }
            catch { _statsCopied580 = -1; }
            UpdateStatsOverlay();
        }

        private void AddStats580(SPage p)
        {
            p.Toggle("Genaue Messwerte in der Bild-Statistik", "Zeigt dazu, wo die Zeit hingeht: wie lange Züge, Meterbridge, Kopfleiste und Studio-Leiste pro Sekunde zeichnen, wie oft ein Zug ganz oder nur teilweise neu gezeichnet wird, den langsamsten Zug, Speicher, Speicher-Müll pro Sekunde und wie oft aufgeräumt wird. Gemessen wird nur, solange die Bild-Statistik zu sehen ist.",
                () => !_settings.StatsDetailOff, v => SetStatsDetail580(v)).Enabled = () => _settings.StatsOverlay;
            p.Button("Messwerte kopieren", "Alle Zeilen der Bild-Statistik als Text in die Zwischenablage – zum Einfügen in eine Nachricht, wenn etwas ruckelt. Geht auch mit dem Kopier-Knopf neben dem × oder Rechtsklick auf die Statistik.",
                "Kopieren", r => CopyStats580());
        }

        private void AddPerf580(SPage p)
        {
            p.Section("Sparsamer zeichnen");
            p.Toggle("Nur Geändertes neu zeichnen", "Fährt die Maus über Tasten, Felder oder den Fader oder ändert sich beim Ziehen der dB-Wert, wird nur diese Stelle des Zugs neu gezeichnet statt der ganze Zug mit Schildern, Knöpfen, Skala und Schrift – rund dreimal schneller. Sieht gleich aus. Aus = wie bis 5.7.",
                () => !_settings.PartialChromeOff, v => SetPartial580(v));
            p.Toggle("Studio-Leiste als fertiges Bild", "Die Leiste rechts im Studio-Design wird einmal gezeichnet und dann nur noch hingesetzt; neu gezeichnet wird nur die Liste der Züge oder was sich wirklich ändert – etwa fünfmal schneller. Aus = jedes Mal ganz zeichnen wie bis 5.7.",
                () => !_settings.SideCacheOff, v => SetSideCache580(v));
            p.Toggle("Weniger Speicher-Müll", "Pinsel, Stifte, runde Formen, Schriften und Puffer werden wiederverwendet statt bei jedem Bild neu angelegt – deutlich weniger Müll, .NET muss seltener aufräumen (das kann kurz ruckeln). Sieht gleich aus. Aus = wie bis 5.7.",
                () => !_settings.PoolOff, v => SetPool580(v));
            p.Toggle("Bei Stille weniger Bilder", "Spielt nichts (alle Pegel unten) und wird 3 Sekunden lang weder Maus noch Tastatur benutzt, zeichnet das Pult nur noch 20 Bilder pro Sekunde. Sobald Ton kommt oder du die Maus bewegst, geht es sofort wieder voll weiter. Standard aus.",
                () => _settings.IdleFpsOn, v => SetIdleFps580(v));
            p.Toggle("Verdecktes Pult nicht zeichnen", "Liegt ein anderes Fenster ganz über dem Pult (nicht nur ein Vollbild-Spiel), stehen Pegel und Anzeigen still, bis wieder etwas vom Pult zu sehen ist. Ton, Tastenkürzel und Automatik laufen weiter. Geprüft wird zweimal pro Sekunde an 20 Stellen im Fenster. Standard aus.",
                () => _settings.OccludedPauseOn, v => SetOccluded580(v)).Enabled = () => Native.Win32.IsWindows;
            p.Toggle("Speicher freigeben, wenn versteckt", "Ist das Pult eine Minute lang versteckt oder minimiert (und zeigt kein anderes Fenster Pegel), gibt es seine Zwischenbilder und den nicht mehr gebrauchten Speicher an Windows zurück. Beim Zurückholen wird einmal alles neu gezeichnet – das kann einen Moment dauern. Standard aus.",
                () => _settings.TrimMemoryOn, v => SetTrim580(v));
            AddBattery5110(p);   // 5.11: Akku-Sparmodus
            p.Toggle("Schneller starten", "Beim Start übersetzt .NET das Programm Stück für Stück – das kostet die meiste Zeit. Mit Startprofil merkt sich Windows, welche Teile gebraucht werden, " +   // 5.10
                    "und übersetzt sie beim nächsten Start schon vorab auf den anderen Prozessorkernen (wirkt ab dem zweiten Start, nach einem Update einmal neu). Dazu kommt das Symbol im Infobereich " +
                    "erst, wenn das Pult zu sehen ist. Wie lange der Start dauert, steht in der Bild-Statistik unter START. Aus = wie bis 5.9 (das Profil wird gelöscht).",
                () => !_settings.FastStartOff, v => { _settings.FastStartOff = !v; Start5100.SetEnabled(v); ScheduleSave(); });
            p.Button("Speicher jetzt freigeben", "Zwischenbilder, Vorrat und nicht gebrauchten Speicher sofort freigeben (zum Ausprobieren). Danach wird einmal alles neu gezeichnet.",
                "Freigeben", r => { Trim580(); RepaintAll580(); });
        }
    }
}
