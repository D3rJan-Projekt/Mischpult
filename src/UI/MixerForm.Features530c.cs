using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Mischpult.Audio;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.3 – Replay: schneidet im Hintergrund immer die letzten Sekunden mit (was du hoerst, auf Wunsch mit deinem Mikrofon).
    /// Ein Druck auf REPLAY (Taste, Tastenkuerzel, Stream Deck, Handy, Home Assistant, Schnittstelle) speichert sie als Clip
    /// (MP3 oder WAV) und legt die Datei in die Zwischenablage – Strg+V in Discord, fertig. Standard aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private ReplayRing _ringOut530, _ringMic530;
        private LoopbackRecorder _recOut530, _recMic530;
        private Thread _replayDemo530;
        private volatile bool _replayDemoRun530;
        private double _replaySavedAt530 = -10;
        private string _replaySig530;
        private int _replayBusy530;

        private bool ReplaySavedRecently530 => Now - _replaySavedAt530 < 4;

        /// <summary>Mitschnitt starten/stoppen, wie es die Einstellungen sagen.</summary>
        internal void ApplyReplay530()
        {
            string sig = _settings.ReplayOn ? _settings.ReplaySecondsOrDefault + "|" + _settings.ReplayNoMic + "|" + (_snap?.Mic?.Id ?? "") : "";
            if (sig == _replaySig530) return;
            _replaySig530 = sig;
            StopReplay530();
            if (!_settings.ReplayOn) { RefreshTopKeys400(); return; }
            int sec = _settings.ReplaySecondsOrDefault;
            var ro = _ringOut530 = new ReplayRing(sec);
            var rm = _ringMic530 = _settings.ReplayNoMic ? null : new ReplayRing(sec);
            if (_demo) StartReplayDemo530(ro, rm);
            else
            {
                string micId = _snap?.Mic?.Id;
                ThreadPool.QueueUserWorkItem(_ =>   // das Oeffnen kann kurz dauern – nicht im Fenster-Thread
                {
                    LoopbackRecorder a = null, b = null;
                    try { a = new LoopbackRecorder(null, ro); } catch { }
                    if (rm != null) try { b = new LoopbackRecorder(micId, rm, true); } catch { }
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            if (_ringOut530 != ro) { a?.Dispose(); b?.Dispose(); return; }   // inzwischen umgestellt
                            _recOut530 = a; _recMic530 = b;
                        }));
                    }
                    catch { a?.Dispose(); b?.Dispose(); }
                });
            }
            RefreshTopKeys400();
        }

        private void StopReplay530()
        {
            _replayDemoRun530 = false;
            _replayDemo530?.Join(300);
            _replayDemo530 = null;
            var a = _recOut530; var b = _recMic530;
            _recOut530 = null; _recMic530 = null;
            if (a != null || b != null) ThreadPool.QueueUserWorkItem(_ => { try { a?.Dispose(); } catch { } try { b?.Dispose(); } catch { } });
            _ringOut530 = null; _ringMic530 = null;
        }

        /// <summary>Nur Vorschau: ein Akkord mit etwas Rhythmus statt echtem Ton.</summary>
        private void StartReplayDemo530(ReplayRing ro, ReplayRing rm)
        {
            _replayDemoRun530 = true;
            _replayDemo530 = new Thread(() =>
            {
                var buf = new float[480 * 2];
                long t = 0;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                long done = 0;
                while (_replayDemoRun530)
                {
                    long due = sw.ElapsedMilliseconds * 48;
                    while (done < due)
                    {
                        for (int i = 0; i < 480; i++, t++)
                        {
                            double s = t / 48000.0, env = 0.5 + 0.5 * Math.Sin(s * Math.PI * 2 * 2);
                            float v = (float)(0.12 * env * (Math.Sin(s * 2 * Math.PI * 220) + Math.Sin(s * 2 * Math.PI * 277.2) + Math.Sin(s * 2 * Math.PI * 329.6)));
                            buf[i * 2] = v; buf[i * 2 + 1] = v;
                        }
                        ro.Write(buf, 480);
                        rm?.WriteSilence(480);
                        done += 480;
                    }
                    Thread.Sleep(10);
                }
            }) { IsBackground = true, Name = "Mischpult Replay (Vorschau)" };
            _replayDemo530.Start();
        }

        /// <summary>Jede Sekunde: Mikro stumm im Pult = stumm im Replay, Geraetewechsel beachten.</summary>
        private void TickReplay530()
        {
            ApplyReplay530();
            var rm = _ringMic530;
            if (rm != null) rm.Silent = _snap?.Mic == null || _snap.Mic.Mute;
        }

        // ================================================================ Speichern

        /// <summary>Die letzten Sekunden als Clip speichern (secArg: Sekunden oder null = wie eingestellt).</summary>
        internal void SaveReplay530(string secArg)
        {
            var ro = _ringOut530;
            if (!_settings.ReplayOn || ro == null) { ShowOsd("Replay ist aus", "OPTIONEN → Ton → Replay", -1, Theme.WarnText); return; }
            if (Interlocked.CompareExchange(ref _replayBusy530, 1, 0) != 0) return;   // speichert gerade
            int sec = int.TryParse(secArg, NumberStyles.Integer, CultureInfo.InvariantCulture, out int s) && s > 0 ? Math.Min(s, ro.Seconds) : ro.Seconds;
            var main = ro.Snapshot(sec, out int frames, out int rate);
            if (frames < rate / 2) { Interlocked.Exchange(ref _replayBusy530, 0); ShowOsd("Replay", "Noch nichts mitgeschnitten", -1, Theme.WarnText); return; }
            float[] mic = null; int mf = 0, mr = 0;
            var rm = _ringMic530;
            if (rm != null) mic = rm.Snapshot(sec, out mf, out mr);
            string folder = _settings.RecordFolder;
            bool mp3 = !_settings.ReplayWav, clip = !_settings.ReplayNoClip;
            int kbps = Mp3Kbps;
            _replaySavedAt530 = Now;
            _sideSig500 = null;
            RefreshTopKeys400();
            ShowOsd("Replay", "die letzten " + (int)Math.Round(frames / (double)rate) + " s werden gespeichert …", -1, Theme.LedGreen);
            var th = new Thread(() =>
            {
                string file = null, err = null;
                try
                {
                    var mix = ReplayRing.Mix(main, frames, rate, mic, mf, mr);
                    Directory.CreateDirectory(folder);
                    file = Path.Combine(folder, "Replay " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + ".wav");
                    ReplayRing.WriteWav(file, mix, rate);
                    if (mp3) file = RecordingExport.Convert(file, 2, kbps, out err);   // klappt MP3 nicht, bleibt WAV
                }
                catch (Exception ex) { err = ex.Message; }
                finally { Interlocked.Exchange(ref _replayBusy530, 0); }
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (file == null || !File.Exists(file)) { ShowOsd("Replay nicht gespeichert", err ?? "", -1, Theme.MuteRed); return; }
                        _lastRecording = file;
                        bool inClip = false;
                        if (clip)
                            try { Clipboard.SetFileDropList(new StringCollection { file }); inClip = true; } catch { }
                        ShowOsd("Replay gespeichert" + (inClip ? " – Strg+V in Discord" : ""), Path.GetFileName(file) + (err != null ? " (" + err + ")" : ""), -1, Theme.LedGreen);
                        _nextRemoteState = 0; _nextStudioState470 = 0;
                    }));
                }
                catch { }
            }) { IsBackground = false, Name = "Mischpult Replay", Priority = ThreadPriority.BelowNormal };
            th.Start();
        }

        // ================================================================ Tasten, Tastenkuerzel, Handy, Stream Deck

        private void AddTopKeys530(List<TopKey> l)
        {
            if (!_settings.ReplayOn) return;
            l.Add(new TopKey { Id = "replay", Text = "REPLAY", Width = 62, Priority = 4, On = ReplaySavedRecently530, Lit = Theme.LedGreen,
                Tip = "Die letzten " + _settings.ReplaySecondsOrDefault + " Sekunden als Clip speichern" + (_settings.ReplayNoClip ? "" : " (danach Strg+V in Discord)") + "\nRechtsklick: Replay-Menü" });
        }

        private bool OnTopKey530(string id, bool right)
        {
            if (id != "replay") return false;
            if (right) ShowReplayMenu530(); else SaveReplay530(null);
            return true;
        }

        private void ShowReplayMenu530()
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Replay"));
            m.Items.Add(new ToolStripSeparator());
            foreach (int s in MixerSettings.ReplayLengths)
            {
                int ss = s;
                m.Items.Add(new ToolStripMenuItem("Letzte " + (s >= 60 ? (s / 60) + " min" : s + " s") + " speichern", null, (o, e) => SaveReplay530(ss.ToString(CultureInfo.InvariantCulture)))
                { Enabled = s <= _settings.ReplaySecondsOrDefault });
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Mit meinem Mikrofon", null, (o, e) => { _settings.ReplayNoMic = !_settings.ReplayNoMic; ApplyReplay530(); ScheduleSave(); }) { Checked = !_settings.ReplayNoMic });
            m.Items.Add(new ToolStripMenuItem("In die Zwischenablage legen", null, (o, e) => { _settings.ReplayNoClip = !_settings.ReplayNoClip; ScheduleSave(); }) { Checked = !_settings.ReplayNoClip });
            m.Items.Add(new ToolStripMenuItem("Ordner öffnen", null, (o, e) => { try { System.Diagnostics.Process.Start(_settings.RecordFolder); } catch { } }));
            m.Show(Cursor.Position);
        }

        private void AddHotkeyActions530(List<HotkeyAction> list)
        {
            if (_settings.ReplayOn) list.Add(new HotkeyAction("replay", "Replay: letzte Sekunden speichern", "Aufnahme"));
        }

        private bool ExecuteHotkey530(string action)
        {
            if (action != "replay") return false;
            SaveReplay530(null);
            return true;
        }

        private void AppendReplay530(StringBuilder sb)
        {
            if (!_settings.ReplayOn) return;
            sb.Append(",\"replay\":{\"on\":true,\"s\":").Append(_settings.ReplaySecondsOrDefault.ToString(CultureInfo.InvariantCulture))
              .Append(",\"saved\":").Append(ReplaySavedRecently530 ? "true" : "false").Append('}');
        }

        // ================================================================ Einstellungen (Aufnahme)

        private void AddReplay530(SPage p)
        {
            p.Section("Replay");
            p.Toggle("Replay", "Schneidet im Hintergrund immer die letzten Sekunden mit – was du hörst, auf Wunsch mit deinem Mikrofon. War gerade etwas lustig? REPLAY drücken: Der Clip wird gespeichert und liegt in der Zwischenablage, mit Strg+V schickst du ihn direkt in Discord. Taste oben (bzw. in der Studio-Leiste), Tastenkürzel, Stream Deck, Handy und Home Assistant. Braucht etwas Arbeitsspeicher (30 s ≈ 6 MB).",
                () => _settings.ReplayOn, v => { _settings.ReplayOn = v; ApplyReplay530(); _sideSig500 = null; ScheduleSave(); });
            p.Choice("Länge", () => "Wie viel zuletzt Gehörtes gespeichert wird.", MixerSettings.ReplayLengths.Select(s => s >= 60 ? (s / 60) + " Minute" + (s > 60 ? "n" : "") : s + " Sekunden").ToArray(),
                () => Array.IndexOf(MixerSettings.ReplayLengths, _settings.ReplaySecondsOrDefault), i => { _settings.ReplaySeconds = MixerSettings.ReplayLengths[i]; ApplyReplay530(); ScheduleSave(); })
                .Enabled = () => _settings.ReplayOn;
            p.Toggle("Mit meinem Mikrofon", "Deine Stimme kommt mit in den Clip. Ist das Mikro im Pult stumm, bleibt sie auch im Clip stumm.",
                () => !_settings.ReplayNoMic, v => { _settings.ReplayNoMic = !v; ApplyReplay530(); ScheduleSave(); }).Enabled = () => _settings.ReplayOn;
            p.Toggle("Als MP3 speichern", "Klein genug für Discord (30 s ≈ 0,7 MB). Aus = WAV in voller Qualität (30 s ≈ 5,5 MB).",
                () => !_settings.ReplayWav, v => { _settings.ReplayWav = !v; ScheduleSave(); }).Enabled = () => _settings.ReplayOn;
            p.Toggle("In die Zwischenablage legen", "Nach dem Speichern liegt die Datei in der Zwischenablage – in Discord, WhatsApp Web oder im Explorer einfach mit Strg+V einfügen.",
                () => !_settings.ReplayNoClip, v => { _settings.ReplayNoClip = !v; ScheduleSave(); }).Enabled = () => _settings.ReplayOn;
        }
    }
}
