using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.11: Stream-Check – vor dem Live-Gehen: Mikro stumm? ZG01 im Stream stumm? Stream-Mix stumm? Kanaele stumm,
    /// Ducking, Nacht-Modus, Aufnahme, OBS – und die Pegel der letzten 10 Sekunden (zu leise / uebersteuert).
    /// Auf Wunsch von selbst, wenn OBS startet oder der Stream in OBS losgeht. Standard aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private StreamCheckWindow _check5110;
        private Timer _checkWatch5110;
        private bool _checkObsRun5110, _checkObsKnown5110, _checkStreamWas5110;
        private int _checkWarnN5110 = -1;
        private double _checkWarnAt5110 = -10;

        // Pegel der letzten 10 s (nur solange das Fenster offen ist)
        private struct PeakSample5110 { public double T; public float Mic, Out, Stream; }
        private readonly Queue<PeakSample5110> _checkPeaks5110 = new Queue<PeakSample5110>();
        private double _checkSince5110 = double.NaN;

        internal static readonly string[] CheckAutoNames5110 = { "Aus", "Wenn OBS startet", "Wenn der Stream in OBS losgeht", "Beides" };
        private static readonly string[] ObsProcs5110 = { "obs64", "obs32", "obs", "streamlabs obs", "streamlabs desktop", "twitchstudio", "xsplit.core" };

        private bool MicMutedNow5110
        {
            get
            {
                var mic = _snap.Mic;
                return _settings.PttMode != 0 ? _micHardMute : PathMute ? _pathMuted : mic != null && mic.Mute;
            }
        }

        private static string Db5110(float lin) => lin <= 0.00001f ? "–∞ dB" : (20f * (float)Math.Log10(lin)).ToString("0.0", CultureInfo.GetCultureInfo("de-DE")) + " dB";

        /// <summary>Pegel mitschreiben (vom Fenster, alle 0,1 s).</summary>
        private void SampleCheck5110()
        {
            double now = Now;
            if (double.IsNaN(_checkSince5110)) _checkSince5110 = now;
            var mic = _snap.Mic;
            var dev = DefaultDevice;
            var sp = _snap.StreamPeak;
            _checkPeaks5110.Enqueue(new PeakSample5110
            {
                T = now,
                Mic = mic != null ? Math.Max(mic.PeakL, mic.PeakR) : 0f,
                Out = dev != null ? Math.Max(dev.PeakL, dev.PeakR) : 0f,
                Stream = sp != null && sp.Length > 1 ? Math.Max(sp[0], sp[1]) : 0f,
            });
            while (_checkPeaks5110.Count > 0 && now - _checkPeaks5110.Peek().T > 10.0) _checkPeaks5110.Dequeue();
            while (_checkPeaks5110.Count > 400) _checkPeaks5110.Dequeue();
        }

        /// <summary>Alle Pruefpunkte. peaks = auch die Pegel der letzten Sekunden bewerten (nur im Fenster).</summary>
        internal List<StreamCheckWindow.Item> StreamChecks5110(bool peaks)
        {
            var l = new List<StreamCheckWindow.Item>();
            Func<int, string, string, string, Action, StreamCheckWindow.Item> add = (lv, t, d, ft, fx) =>
            {
                var it = new StreamCheckWindow.Item { Level = lv, Title = t, Detail = d, FixText = ft, Fix = fx };
                l.Add(it);
                return it;
            };
            double since = double.IsNaN(_checkSince5110) ? 0 : Now - _checkSince5110;
            bool measured = peaks && since >= 3.0 && _checkPeaks5110.Count >= 10;
            float micMax = 0, outMax = 0, streamMax = 0;
            if (measured) foreach (var s in _checkPeaks5110) { micMax = Math.Max(micMax, s.Mic); outMax = Math.Max(outMax, s.Out); streamMax = Math.Max(streamMax, s.Stream); }

            // ---- Mikrofon
            var mic = _snap.Mic;
            if (mic == null && !(_settings.Zg01On && ZgStrips540.Any(z => z.What == Zg01Strip.Kind.Mic)))
                add(3, "Kein Mikrofon gefunden", "Windows meldet kein Aufnahmegerät. Ist das Headset oder Mikro angeschlossen?", null, null);
            else if (mic != null)
            {
                if (MicMutedNow5110)
                    add(3, "Mikro ist stumm", _settings.PttMode != 0 ? "Push-to-Talk ist hart stummgeschaltet – auch die Taste schaltet es nicht frei." : PathMute ? "Stumm im Sprach-Ausgang." : "Dein Mikrofon ist in Windows stummgeschaltet.", "Einschalten", () => ToggleMicMute(true));
                else if (_settings.PttMode == 1)
                    add(1, "Push-to-Talk ist an", "Man hört dich nur, solange du die Taste hältst.", null, null);
                else if (_settings.PttMode == 2)
                    add(1, "Push-to-Mute ist an", "Solange du die Taste hältst, bist du stumm.", null, null);
                else if (measured && _snap.MicLive && micMax < 0.001f)
                    add(2, "Vom Mikro kommt nichts an", "In den letzten Sekunden war das Mikro still (" + Db5110(micMax) + "). Sag mal kurz was – oder ist das falsche Mikro eingestellt? (" + (mic.Name ?? "?") + ")", null, null);
                else
                    add(0, "Mikro ist an", (mic.FullName ?? mic.Name) + (measured && _snap.MicLive ? " · lautester Moment " + Db5110(micMax) : ""), null, null);
            }

            // ---- ZG01
            if (_settings.Zg01On && _zg540 != null)
            {
                if (!_zg540.Connected) add(2, "ZGDeck ist nicht verbunden", "Die ZG01-Züge zeigen gerade nichts. Läuft ZGDeck?", null, null);
                else if (!_zg540.Device) add(2, "ZG01 ist nicht angeschlossen", "ZGDeck läuft, sieht aber kein ZG01.", null, null);
                else
                {
                    foreach (var z in ZgStrips540)
                    {
                        if (!z.HasStream590) continue;
                        var zz = z;
                        string n = z.ShortName590;
                        if (z.What == Zg01Strip.Kind.Mic && z.Muted590)
                            add(3, "ZG01-Mikro ist stumm", "Mute-Taste am ZG01 oder Mikro-Regler ganz unten.", z.Muted590 && _zg540.MuteKey ? "Einschalten" : null, _zg540.MuteKey ? (Action)(() => zz.PressMute590()) : null);
                        if (!z.InStream590)
                            add(z.What == Zg01Strip.Kind.Mic ? 3 : 1, "ZG01 " + n + ": im Stream stumm",
                                z.What == Zg01Strip.Kind.Mic ? "Dein ZG01-Mikro geht NICHT in den Stream – die Zuschauer hören dich nicht." :
                                z.What == Zg01Strip.Kind.Voice ? "Voice (z. B. Discord) geht nicht in den Stream – oft so gewollt." : "Game geht nicht in den Stream.",
                                "In den Stream", () => zz.ToggleStream590());
                    }
                    if (!l.Any(i => i.Title.StartsWith("ZG01", StringComparison.Ordinal)))
                        add(0, "ZG01 passt", "Mikro an, MIC, VOICE und GAME gehen in den Stream.", null, null);
                }
            }

            // ---- Stream-Mix
            if (_settings.StreamOn)
            {
                if (_settings.StreamMute) add(3, "Stream-Mix ist stumm", "Was über den Stream-Mix läuft, hört gerade niemand.", "Einschalten", ToggleStreamMute);
                var outCh = _settings.Channels.Where(c => c.StreamOff).Select(c => c.Name).ToList();
                if (outCh.Count > 0) add(1, "Nicht im Stream-Mix: " + string.Join(", ", outCh), "Diese Kanäle hörst nur du.", null, null);
                if (measured && streamMax >= 0.989f)
                    add(2, "Stream-Mix übersteuert", "Lautester Moment " + Db5110(streamMax) + " – das kann im Stream kratzen. Fader etwas runter" + (_settings.StreamLimitOn ? "." : " oder den Stream-Limiter einschalten."), null, null);
                else if (measured && streamMax < 0.001f)
                    add(1, "Im Stream-Mix kommt nichts an", "In den letzten Sekunden war der Stream-Mix still (" + Db5110(streamMax) + "). Läuft gerade nichts – oder ist das Stream-Gerät richtig gewählt?", null, null);
                else if (measured && streamMax < 0.03f)
                    add(1, "Stream-Mix ist sehr leise", "Lautester Moment " + Db5110(streamMax) + ".", null, null);
                else if (measured) add(0, "Stream-Mix: Pegel passt", "Lautester Moment " + Db5110(streamMax) + ".", null, null);
            }
            else if (measured && outMax >= 0.989f)
                add(2, "Ausgang übersteuert", "Lautester Moment " + Db5110(outMax) + " – nimmt OBS den Ausgang auf, kann es im Stream kratzen.", null, null);

            // ---- Kanaele, Ausgang
            var muted = _settings.Channels.Where(c => c.Mute).ToList();
            if (muted.Count > 0)
                add(1, "Stumm: " + string.Join(", ", muted.Select(c => c.Name)), muted.Count == 1 ? "Dieser Kanal ist stummgeschaltet." : "Diese Kanäle sind stummgeschaltet.",
                    muted.Count == 1 ? "Einschalten" : "Alle einschalten", () => { foreach (var c in muted) if (c.Mute) MiniToggleMute("ch:" + c.Id); });
            var dev = DefaultDevice;
            if (dev != null && dev.Mute) add(1, "Dein Ausgang ist stumm", (dev.FullName ?? dev.Name) + " – du hörst gerade nichts.", "Einschalten", () => MiniToggleMute("master"));

            // ---- Ducking, Nacht, Aufnahme
            add(_settings.DuckOn ? 0 : 1, _settings.DuckOn ? "Ducking ist an" : "Ducking ist aus", _settings.DuckOn ? "Musik & Co. werden leiser, wenn jemand spricht." : "Musik & Co. bleiben gleich laut, auch wenn jemand spricht.",
                _settings.DuckOn ? null : "Einschalten", _settings.DuckOn ? null : (Action)(() => ToggleDuck(true)));
            if (_settings.NightMode) add(1, "Nacht-Modus ist an", "Alle Kanäle werden komprimiert (leise Stellen lauter, laute leiser).", "Ausschalten", () => ToggleNight(true));
            if (_recWriter != null) add(1, "Aufnahme läuft", _top?.RecText ?? "REC", null, null);

            // ---- OBS
            if (_settings.ObsOn)
            {
                if (_obs == null || !_obs.Connected) add(1, "OBS ist nicht verbunden", "OBS: " + (_obs?.Status ?? "aus") + ". Für den Stream-Check nicht nötig.", null, null);
                else add(_obs.Streaming ? 1 : 0, _obs.Streaming ? "OBS: Stream läuft" : "OBS ist verbunden", "Szene: " + (_obs.CurrentScene ?? "–") + (_obs.Recording ? " · Aufnahme läuft" : ""), null, null);
            }

            if (peaks && !measured) add(1, "Pegel werden gemessen …", "Noch " + Math.Max(1, (int)Math.Ceiling(3 - since)) + " s – lass ruhig etwas laufen und sag kurz was.", null, null);

            return l.OrderByDescending(i => i.Level).ToList();   // Wichtiges zuerst (stabil: sonst Reihenfolge wie oben)
        }

        /// <summary>Wie viele Punkte zu pruefen sind (ohne Pegel; hoechstens einmal pro Sekunde gerechnet).</summary>
        private int CheckWarnings5110()
        {
            double now = Now;
            if (now - _checkWarnAt5110 >= 1.0 || _checkWarnN5110 < 0)
            {
                _checkWarnAt5110 = now;
                try { _checkWarnN5110 = StreamChecks5110(false).Count(i => i.Level >= 2); } catch { _checkWarnN5110 = 0; }
            }
            return _checkWarnN5110;
        }

        public void ShowStreamCheck5110(bool activate = true)
        {
            if (_check5110 != null && !_check5110.IsDisposed)
            {
                if (_check5110.WindowState == FormWindowState.Minimized) _check5110.WindowState = FormWindowState.Normal;
                if (activate) _check5110.Activate();
                return;
            }
            _checkPeaks5110.Clear();
            _checkSince5110 = double.NaN;
            _check5110 = new StreamCheckWindow(() => StreamChecks5110(true), SampleCheck5110) { Icon = Icon };
            _check5110.FormClosed += (s, e) => { _check5110 = null; _checkPeaks5110.Clear(); _checkSince5110 = double.NaN; _checkWarnN5110 = -1; _sideSig500 = null; };
            _check5110.Show(this);
        }

        /// <summary>Automatisch: nur ein Fenster, wenn etwas nicht passt – sonst ein kurzer Hinweis.</summary>
        private void AutoCheck5110(string why)
        {
            if (!_settings.StreamCheckOn) return;
            int n = 0;
            try { n = StreamChecks5110(false).Count(i => i.Level >= 2); } catch { }
            if (n > 0) ShowStreamCheck5110(false);
            else ShowOsd("Stream-Check", why + ": alles bereit", -1, Theme.LedGreen);
        }

        /// <summary>OBS-Verbindung hat sich geaendert (aus OnObsChanged400): Stream gerade losgegangen?</summary>
        private void ObsChanged5110()
        {
            bool live = _obs != null && _obs.Connected && _obs.Streaming;
            bool was = _checkStreamWas5110;
            _checkStreamWas5110 = live;
            if (live && !was && (_settings.StreamCheckAuto == 2 || _settings.StreamCheckAuto == 3)) AutoCheck5110("Stream läuft");
        }

        /// <summary>Alle 3 s: ist OBS (oder Streamlabs, Twitch Studio, XSplit) gerade gestartet?</summary>
        private void SetCheckWatch5110()
        {
            bool want = _settings.StreamCheckOn && (_settings.StreamCheckAuto == 1 || _settings.StreamCheckAuto == 3) && (Win32.IsWindows || _demo);
            if (!want)
            {
                if (_checkWatch5110 != null) { _checkWatch5110.Dispose(); _checkWatch5110 = null; }
                _checkObsKnown5110 = false;
                return;
            }
            if (_checkWatch5110 != null) return;
            _checkWatch5110 = new Timer { Interval = 3000 };
            _checkWatch5110.Tick += (s, e) => WatchObs5110(ObsRunning5110());
            _checkWatch5110.Start();
        }

        private static bool ObsRunning5110()
        {
            if (Environment.GetEnvironmentVariable("MISCHPULT_DEMO_OBSRUN") is string d && d.Length > 0) return d == "1";
            Process[] all = null;
            try
            {
                all = Process.GetProcesses();
                foreach (var p in all)
                {
                    string n;
                    try { n = p.ProcessName; } catch { continue; }
                    if (ObsProcs5110.Contains(n.ToLowerInvariant())) return true;
                }
            }
            catch { }
            finally { if (all != null) foreach (var p in all) try { p.Dispose(); } catch { } }
            return false;
        }

        /// <summary>Zustand von OBS weitergeben – beim Wechsel von aus auf an pruefen (nicht beim ersten Blick: lief schon).</summary>
        private void WatchObs5110(bool running)
        {
            bool known = _checkObsKnown5110, was = _checkObsRun5110;
            _checkObsKnown5110 = true;
            _checkObsRun5110 = running;
            if (known && running && !was) BeginInvoke(new Action(() => AutoCheck5110("OBS gestartet")));
        }

        // ---------------------------------------------------------------- Einstiege

        /// <summary>Studio-Leiste: Taste unter NACHT.</summary>
        private void AddSide5110(List<StudioSide500.Item> l)
        {
            if (!_settings.StreamCheckOn) return;
            int n = CheckWarnings5110();
            l.Add(new StudioSide500.Item { Id = "scheck", Text = n > 0 ? "STREAM-CHECK (" + n + ")" : "STREAM-CHECK", On = n > 0 });
        }

        private bool OnSide5110(string id, bool right)
        {
            if (id != "scheck") return false;
            ShowStreamCheck5110();
            return true;
        }

        private string SideTip5110(string id) =>
            id == "scheck" ? (CheckWarnings5110() is int n && n > 0 ? n + (n == 1 ? " Sache solltest" : " Sachen solltest") + " du vor dem Stream prüfen – Klick: Stream-Check" : "Stream-Check: Mikro, Stream-Mix, ZG01, Pegel – alles bereit?") : null;

        private void AddMenu5110(ContextMenuStrip m)
        {
            if (!_settings.StreamCheckOn) return;
            m.Items.Add(new ToolStripMenuItem("Stream-Check …", null, (s, e) => BeginInvoke(new Action(() => ShowStreamCheck5110()))));
        }

        // ---------------------------------------------------------------- Einstellungen

        private void AddStreamCheck5110(SPage p)
        {
            p.Section("5.11 Stream-Check");
            p.Toggle("Stream-Check", "Vor dem Live-Gehen ein Klick: Ist das Mikro stumm? Geht das ZG01-Mikro in den Stream? Ist der Stream-Mix stumm, ein Kanal stumm, Ducking an? Übersteuert etwas oder kommt vom Mikro nichts an? " +
                    "Jeder Punkt hat einen Knopf zum Beheben. Zu finden in der Studio-Leiste (unter NACHT), im Schnellmenü (Rechtsklick auf OPTIONEN), unter „⋯“, im Infobereich und in der Befehlssuche.",
                () => _settings.StreamCheckOn, v => { _settings.StreamCheckOn = v; SetCheckWatch5110(); _sideSig500 = null; _checkWarnN5110 = -1; ScheduleSave(); });
            p.Choice("Automatisch prüfen", () => "Startet OBS (oder Streamlabs, Twitch Studio, XSplit), prüft das Mischpult von selbst – und zeigt das Fenster nur, wenn etwas nicht passt, sonst kurz „alles bereit“. " +
                    "„Wenn der Stream in OBS losgeht“ braucht die OBS-Verbindung (Fenster & Verbindungen → OBS)." + (_settings.ObsOn ? "" : " Die ist gerade aus."),
                CheckAutoNames5110, () => Math.Max(0, Math.Min(3, _settings.StreamCheckAuto)), i => { _settings.StreamCheckAuto = i; SetCheckWatch5110(); ScheduleSave(); })
                .Visible = () => _settings.StreamCheckOn;
            p.Button("Jetzt prüfen", () => { int n = CheckWarnings5110(); return n == 0 ? "Gerade passt alles (ohne Pegel – die misst das Fenster)." : n + (n == 1 ? " Sache solltest" : " Sachen solltest") + " du prüfen."; },
                () => "Stream-Check …", r => ShowStreamCheck5110()).Visible = () => _settings.StreamCheckOn;
        }
    }
}
