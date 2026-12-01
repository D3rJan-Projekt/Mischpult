using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 – Regeln „Wenn … dann …“: z. B. „Wenn Discord startet, dann SPIEL auf −20 dB – danach zurück“ oder
    /// „Wenn CHAT spielt, dann Musik pausieren“. Ausloeser: App startet/endet, Uhrzeit, Kanal spielt/ist still,
    /// Ausgang wird Standard, Szene wird geladen. Fenster „Regeln“ zum Zusammenklicken. Schalter „Regeln“ (zuerst aus).
    /// </summary>
    internal sealed partial class MixerForm
    {
        private sealed class RuleRun500
        {
            public bool Active, Known;
            public double Since = -1;              // seit wann die Bedingung (Kanal spielt/still) erfuellt bzw. nicht mehr erfuellt ist
            public int Fired;                      // Zaehler gegen Endlos-Schleifen
            public double FiredWindow;
            public string TimeDone;                // Uhrzeit: heute schon ausgeloest
            public bool HasPrev;                   // „danach zurück“ hat etwas zum Zurueckstellen
            public readonly List<ActPrev> Prev = new List<ActPrev>();   // 5.1: pro Aktion
            public float BatLast = -1;
        }

        private sealed class ActPrev
        {
            public float F = float.NaN;
            public bool B, Has;
            public Scene Scene;
        }

        private readonly Dictionary<string, RuleRun500> _ruleRun500 = new Dictionary<string, RuleRun500>();
        private double _nextRules500;
        private string _lastScene500;
        private RulesWindow500 _rulesWin500;

        internal List<Rule500> Rules500 => _settings.Rules ?? (_settings.Rules = new List<Rule500>());

        private void TickRules500(double now)
        {
            TickRamps510(now);   // 5.1: langsame Uebergaenge
            if (!_settings.RulesOn || _settings.Rules == null || _settings.Rules.Count == 0) { _lastScene500 = _sceneLit346; _lockEdge510 = 0; return; }
            HookLock510();
            if (now < _nextRules500) return;
            _nextRules500 = now + 0.25;
            var apps = new HashSet<string>(_snap.Apps.Where(a => a != null && a.Key != null).Select(a => a.Key), StringComparer.OrdinalIgnoreCase);
            string scene = _sceneLit346;
            bool sceneChanged = scene != _lastScene500;
            _lastScene500 = scene;
            var nowT = DateTime.Now;
            int lockEdge = _lockEdge510;
            _lockEdge510 = 0;
            int bat = _settings.BatteryOn ? _top.BatteryPct : -1;
            foreach (var r in _settings.Rules.ToList())
            {
                if (r == null || !r.Ready || r.Off) continue;
                if (r.Id == null) r.Id = Guid.NewGuid().ToString("N");
                if (!_ruleRun500.TryGetValue(r.Id, out var run)) _ruleRun500[r.Id] = run = new RuleRun500();
                switch (r.When)
                {
                    case Rule500.WApp:
                    case Rule500.WAppEnd:
                    {
                        bool on = r.WhenArg != null && apps.Contains(r.WhenArg);
                        if (!run.Known) { run.Known = true; run.Active = on; break; }   // beim Start: was schon laeuft, loest nicht aus
                        if (on == run.Active) break;
                        run.Active = on;
                        if (r.When == Rule500.WApp) { if (on) Fire500(r, run, now); else End500(r, run); }
                        else if (!on) Fire500(r, run, now);
                        break;
                    }
                    case Rule500.WTime:
                    {
                        if (nowT.Hour * 60 + nowT.Minute != r.WhenNum || (r.Days & SceneSchedule.DayBit(nowT.DayOfWeek)) == 0) break;
                        string day = nowT.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        if (run.TimeDone == day) break;
                        run.TimeDone = day;
                        Fire500(r, run, now);
                        break;
                    }
                    case Rule500.WPlays:
                    case Rule500.WSilent:
                    {
                        bool sig = ChannelSignal500(r.WhenArg);
                        bool want = r.When == Rule500.WPlays ? sig : !sig;
                        double need = r.When == Rule500.WPlays ? Math.Max(0.5, r.WhenNum) : Math.Max(1, r.WhenNum);
                        double release = r.When == Rule500.WPlays ? 3.0 : 0.5;   // spielt: erst nach 3 s Stille vorbei
                        if (want == run.Active) { run.Since = -1; break; }
                        if (run.Since < 0) run.Since = now;
                        if (now - run.Since < (run.Active ? release : need)) break;
                        run.Since = -1;
                        run.Active = want;
                        if (want) Fire500(r, run, now); else End500(r, run);
                        break;
                    }
                    case Rule500.WDevice:
                    {
                        var d = DefaultDevice;
                        bool on = d != null && (string.Equals(d.Id, r.WhenArg, StringComparison.OrdinalIgnoreCase) || string.Equals(d.Name, r.WhenName, StringComparison.CurrentCultureIgnoreCase));
                        if (!run.Known) { run.Known = true; run.Active = on; break; }
                        if (on == run.Active) break;
                        run.Active = on;
                        if (on) Fire500(r, run, now); else End500(r, run);
                        break;
                    }
                    case Rule500.WScene:
                        if (sceneChanged && scene != null && scene == r.WhenArg) Fire500(r, run, now);
                        break;
                    case Rule500.WLock:   // 5.1: gesperrt = an, entsperrt = vorbei
                        if (lockEdge == 1 && !run.Active) { run.Active = true; Fire500(r, run, now); }
                        else if (lockEdge == 2 && run.Active) { run.Active = false; End500(r, run); }
                        break;
                    case Rule500.WUnlock:
                        if (lockEdge == 2) Fire500(r, run, now);
                        break;
                    case Rule500.WBattery:   // 5.1: Akku unter … % (erst ab 5 % darueber wieder vorbei)
                    {
                        if (bat < 0) break;
                        if (!run.Active && bat < r.WhenNum) { run.Active = true; Fire500(r, run, now); }
                        else if (run.Active && bat >= r.WhenNum + 5) { run.Active = false; End500(r, run); }
                        break;
                    }
                }
            }
        }

        /// <summary>Spielt der Kanal gerade etwas (Pegel vor Fader und MUTE, damit die Regel sich nicht selbst ausschaltet)?</summary>
        private bool ChannelSignal500(string id)
        {
            if (id == null || !_channelPeak.TryGetValue(id, out var pk) || pk == null) return false;
            float v = pk.Length >= 4 ? Math.Max(Math.Max(pk[2], pk[3]), Math.Max(pk[0], pk[1])) : Math.Max(pk[0], pk[1]);
            return v > 0.004f;   // etwa −48 dBFS
        }

        /// <summary>5.1: alle Aktionen einer Regel – die erste steht direkt in der Regel, weitere in More.</summary>
        internal static List<RuleAct510> Acts510(Rule500 r)
        {
            var l = new List<RuleAct510> { new RuleAct510 { Do = r.Do, DoArg = r.DoArg, DoName = r.DoName, DoNum = r.DoNum, Fade = r.Fade } };
            if (r.More != null) l.AddRange(r.More.Where(x => x != null && x.Do >= 0));
            return l;
        }

        /// <summary>5.1: „nur wenn …“ erfuellt?</summary>
        private bool OnlyOk510(Rule500 r)
        {
            var t = DateTime.Now;
            switch (r.Only)
            {
                case Rule500.OGame: return GameRunning430;
                case Rule500.ONoGame: return !GameRunning430;
                case Rule500.OHours:
                {
                    int m = t.Hour * 60 + t.Minute;
                    return r.OnlyFrom <= r.OnlyTo ? m >= r.OnlyFrom && m < r.OnlyTo : m >= r.OnlyFrom || m < r.OnlyTo;   // ueber Mitternacht
                }
                case Rule500.OWorkdays: return t.DayOfWeek != DayOfWeek.Saturday && t.DayOfWeek != DayOfWeek.Sunday;
                case Rule500.OWeekend: return t.DayOfWeek == DayOfWeek.Saturday || t.DayOfWeek == DayOfWeek.Sunday;
            }
            return true;
        }

        private void Fire500(Rule500 r, RuleRun500 run, double now, bool force = false)
        {
            if (now - run.FiredWindow > 10.0) { run.FiredWindow = now; run.Fired = 0; }
            if (++run.Fired > 4) return;   // Schutz: hoechstens 4x in 10 s
            if (PultLockedNow || (!force && !OnlyOk510(r))) return;
            NoteSrc500("Regel");
            var acts = Acts510(r);
            run.HasPrev = false;
            run.Prev.Clear();
            bool any = false, hintOnly = true;
            foreach (var a in acts)
            {
                var prev = new ActPrev();
                run.Prev.Add(prev);
                if (DoAct510(r, a, prev)) any = true;
                if (a.Do != Rule500.DHint) hintOnly = false;
            }
            run.HasPrev = run.Prev.Any(x => x.Has);
            if (any && !hintOnly) ShowOsd("Regel", WhenText500(r) + " → " + DoText500(r), -1, Theme.LedGreen);
            _rulesWin500?.Invalidate();
        }

        /// <summary>Eine Aktion ausfuehren; prev bekommt den Wert vorher (fuer „danach zurück“). false = ging nicht.</summary>
        private bool DoAct510(Rule500 r, RuleAct510 a, ActPrev prev)
        {
            var c = a.DoArg != null ? _settings.Channels.FirstOrDefault(x => x.Id == a.DoArg) : null;
            switch (a.Do)
            {
                case Rule500.DScene:
                {
                    var sc = _settings.Scenes.FirstOrDefault(x => x != null && x.Id == a.DoArg);
                    if (sc == null) return false;
                    if (r.Back && r.HasEnd) { prev.Scene = CaptureScene("vorher"); prev.Has = true; }
                    ApplyScene(sc, null);
                    return true;
                }
                case Rule500.DMute:
                case Rule500.DUnmute:
                    if (c == null) return false;
                    prev.B = c.Mute; prev.Has = true;
                    if (c.Mute != (a.Do == Rule500.DMute)) MiniToggleMute("ch:" + c.Id);
                    return true;
                case Rule500.DVol:
                    if (c == null || c.FaderLock) return false;
                    prev.F = c.Fader; prev.Has = true;
                    Ramp510("ch:" + c.Id, a.DoNum <= -60f ? 0f : FaderLaw.DbToPos(Math.Min(0f, a.DoNum)), a.Fade);
                    return true;
                case Rule500.DDuckOn:
                case Rule500.DDuckOff:
                    prev.B = _settings.DuckOn; prev.Has = true;
                    if (_settings.DuckOn != (a.Do == Rule500.DDuckOn)) ToggleDuck(false);
                    return true;
                case Rule500.DOutVol:
                {
                    var d = RuleDevice500(a.DoArg, a.DoName);
                    if (d == null) return false;
                    prev.F = d.Volume; prev.Has = true;
                    Ramp510("dev:" + d.Id, Math.Max(0f, Math.Min(1f, a.DoNum / 100f)), a.Fade);
                    return true;
                }
                case Rule500.DMgOn:
                case Rule500.DMgOff:
                {
                    int i = MuteGroupIndex500(a.DoArg);
                    if (i < 0) return false;
                    prev.B = _settings.MuteGroups[i].On; prev.Has = true;
                    if (_settings.MuteGroups[i].On != (a.Do == Rule500.DMgOn)) ToggleMuteGroup400(i);
                    return true;
                }
                case Rule500.DPause:
                case Rule500.DPlay:
                {
                    var np = _nowPlaying?.Current;
                    bool playing = np != null && np.Playing;
                    prev.B = playing; prev.Has = np != null;
                    if (a.Do == Rule500.DPause ? playing : !playing) SendMedia("play", false);
                    return true;
                }
                case Rule500.DHint:
                    ShowOsd("Regel", string.IsNullOrEmpty(a.DoArg) ? "Hinweis" : a.DoArg, -1, Theme.Accent);
                    return true;
            }
            return false;
        }

        /// <summary>Bedingung vorbei: bei „danach zurück“ die vorherigen Werte wiederherstellen (rueckwaerts).</summary>
        private void End500(Rule500 r, RuleRun500 run)
        {
            if (!r.Back || !run.HasPrev || PultLockedNow) { run.HasPrev = false; run.Prev.Clear(); return; }
            run.HasPrev = false;
            NoteSrc500("Regel");
            var acts = Acts510(r);
            for (int k = Math.Min(acts.Count, run.Prev.Count) - 1; k >= 0; k--)
            {
                var a = acts[k];
                var prev = run.Prev[k];
                if (!prev.Has) continue;
                var c = a.DoArg != null ? _settings.Channels.FirstOrDefault(x => x.Id == a.DoArg) : null;
                switch (a.Do)
                {
                    case Rule500.DScene: if (prev.Scene != null) ApplyScene(prev.Scene, null); break;
                    case Rule500.DMute:
                    case Rule500.DUnmute: if (c != null && c.Mute != prev.B) MiniToggleMute("ch:" + c.Id); break;
                    case Rule500.DVol: if (c != null && !float.IsNaN(prev.F) && !c.FaderLock) Ramp510("ch:" + c.Id, prev.F, a.Fade); break;
                    case Rule500.DDuckOn:
                    case Rule500.DDuckOff: if (_settings.DuckOn != prev.B) ToggleDuck(false); break;
                    case Rule500.DOutVol: { var d = RuleDevice500(a.DoArg, a.DoName); if (d != null && !float.IsNaN(prev.F)) Ramp510("dev:" + d.Id, prev.F, a.Fade); break; }
                    case Rule500.DMgOn:
                    case Rule500.DMgOff: { int i = MuteGroupIndex500(a.DoArg); if (i >= 0 && _settings.MuteGroups[i].On != prev.B) ToggleMuteGroup400(i); break; }
                    case Rule500.DPause:
                    case Rule500.DPlay: { var np = _nowPlaying?.Current; if (np != null && np.Playing != prev.B) SendMedia("play", false); break; }
                }
            }
            run.Prev.Clear();
            ShowOsd("Regel", "vorbei – wieder wie vorher", -1, Theme.TextDim);
            _rulesWin500?.Invalidate();
        }

        // ================================================================ 5.1 Langsame Uebergaenge

        private sealed class Ramp
        {
            public string Id;                 // "ch:…" oder "dev:…"
            public float From, To;            // Kanal: dB (−60 … 0), Ausgang: 0 … 1
            public double Start, Dur;
            public double Next;
        }
        private readonly List<Ramp> _ramps510 = new List<Ramp>();

        /// <summary>Kanal/Ausgang auf einen Wert bringen – sofort oder langsam ueber sec Sekunden (Kanaele in dB, damit es gleichmaessig klingt).</summary>
        private void Ramp510(string id, float target, int sec)
        {
            _ramps510.RemoveAll(x => x.Id == id);
            if (id.StartsWith("ch:"))
            {
                var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == id);
                if (c == null) return;
                if (sec <= 0) { MiniSetLevel(id, target); return; }
                float from = FaderLaw.PosToDb(c.Fader), to = FaderLaw.PosToDb(target);
                _ramps510.Add(new Ramp { Id = id, From = float.IsNegativeInfinity(from) ? -60f : Math.Max(-60f, from), To = float.IsNegativeInfinity(to) ? -60f : Math.Max(-60f, to), Start = Now, Dur = sec });
            }
            else
            {
                var d = _snap.Devices.FirstOrDefault(x => x != null && "dev:" + x.Id == id);
                if (d == null) return;
                if (sec <= 0) { SetDeviceVol500(d, target); return; }
                _ramps510.Add(new Ramp { Id = id, From = d.Volume, To = target, Start = Now, Dur = sec });
            }
        }

        private void TickRamps510(double now)
        {
            if (_ramps510.Count == 0) return;
            foreach (var rp in _ramps510.ToList())
            {
                if (now < rp.Next) continue;
                rp.Next = now + 0.05;   // 20 Schritte pro Sekunde
                double f = Math.Max(0, Math.Min(1, (now - rp.Start) / rp.Dur));
                float v = (float)(rp.From + (rp.To - rp.From) * f);
                if (rp.Id.StartsWith("ch:"))
                {
                    var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == rp.Id);
                    if (c == null || c.FaderLock) { _ramps510.Remove(rp); continue; }
                    MiniSetLevel(rp.Id, v <= -59.9f ? 0f : FaderLaw.DbToPos(Math.Min(0f, v)));
                }
                else
                {
                    var d = _snap.Devices.FirstOrDefault(x => x != null && "dev:" + x.Id == rp.Id);
                    if (d == null) { _ramps510.Remove(rp); continue; }
                    SetDeviceVol500(d, v);
                }
                if (f >= 1) _ramps510.Remove(rp);
            }
        }

        // ================================================================ 5.1 Regel per Taste ausloesen (Tastenkuerzel, Stream Deck, Schnittstelle)

        /// <summary>Regel nach Id, Name oder Nummer (1 = erste).</summary>
        internal Rule500 FindRule510(string key)
        {
            if (string.IsNullOrEmpty(key) || _settings.Rules == null) return null;
            return _settings.Rules.FirstOrDefault(x => x != null && (x.Id == key || string.Equals(x.Name, key, StringComparison.CurrentCultureIgnoreCase)))
                ?? (int.TryParse(key, out int n) && n >= 1 && n <= _settings.Rules.Count ? _settings.Rules[n - 1] : null);
        }

        internal static string RuleLabel510(Rule500 r, int index) => !string.IsNullOrEmpty(r.Name) ? r.Name : "Regel " + (index + 1);

        /// <summary>„Nur per Taste“ mit „danach zurück“ = umschalten (an/aus), sonst einfach ausfuehren.</summary>
        internal bool RunRule510(Rule500 r)
        {
            if (r == null || !r.Ready || r.Off || !_settings.RulesOn) return false;
            if (r.Id == null) r.Id = Guid.NewGuid().ToString("N");
            if (!_ruleRun500.TryGetValue(r.Id, out var run)) _ruleRun500[r.Id] = run = new RuleRun500();
            if (r.When == Rule500.WManual && r.Back)
            {
                if (run.Active) { run.Active = false; End500(r, run); }
                else { run.Active = true; Fire500(r, run, Now); }
            }
            else Fire500(r, run, Now);
            _nextRemoteState = 0; _nextStudioState470 = 0;
            return true;
        }

        internal bool RuleActive510(Rule500 r) => r?.Id != null && _ruleRun500.TryGetValue(r.Id, out var run) && run.Active && r.HasEnd;

        // ---- PC gesperrt / entsperrt (Windows meldet das ueber SystemEvents)
        private bool _lockHooked510, _pcLocked510;
        private int _lockEdge510;   // 1 = gerade gesperrt, 2 = gerade entsperrt

        private void HookLock510()
        {
            if (_lockHooked510 || !Win32.IsWindows) return;
            _lockHooked510 = true;
            try { Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch510; } catch { }
        }

        private void UnhookLock510()
        {
            if (!_lockHooked510) return;
            _lockHooked510 = false;
            try { Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch510; } catch { }
        }

        private void OnSessionSwitch510(object sender, Microsoft.Win32.SessionSwitchEventArgs e)
        {
            bool? locked = e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLock ? true : e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock ? false : (bool?)null;
            if (locked == null) return;
            try { BeginInvoke(new Action(() => { _pcLocked510 = locked.Value; _lockEdge510 = locked.Value ? 1 : 2; _nextRules500 = 0; })); } catch { }
        }

        private void AddHotkeyActions510(List<HotkeyAction> list)
        {
            if (!_settings.RulesOn || _settings.Rules == null) return;
            for (int i = 0; i < _settings.Rules.Count; i++)
            {
                var r = _settings.Rules[i];
                if (r?.Id == null || !r.Ready) continue;
                list.Add(new HotkeyAction("rule:" + r.Id, "Regel: " + RuleLabel510(r, i) + (r.When == Rule500.WManual ? "" : " (" + WhenText500(r) + ")"), "Regeln"));
            }
        }

        private bool ExecuteHotkey510(string action)
        {
            if (action == null || !action.StartsWith("rule:")) return false;
            RunRule510(FindRule510(action.Substring(5)));
            return true;
        }

        /// <summary>Regeln fuer Handy/Stream Deck (Name, an/aus) – nur wenn „Regeln“ an ist.</summary>
        private void AppendRules510(StringBuilder sb)
        {
            if (!_settings.RulesOn || _settings.Rules == null) return;
            sb.Append(",\"rules\":[");
            bool first = true;
            for (int i = 0; i < _settings.Rules.Count; i++)
            {
                var r = _settings.Rules[i];
                if (r?.Id == null || !r.Ready) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\":").Append(J(r.Id)).Append(",\"n\":").Append(J(RuleLabel510(r, i))).Append(",\"on\":").Append(RuleActive510(r) ? "true" : "false")
                  .Append(",\"off\":").Append(r.Off ? "true" : "false").Append(",\"tg\":").Append(r.When == Rule500.WManual && r.Back ? "true" : "false").Append('}');
            }
            sb.Append(']');
        }

        private Audio.DeviceState RuleDevice500(string id, string name) =>
            _snap.Devices.FirstOrDefault(x => x != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? _snap.Devices.FirstOrDefault(x => x != null && name != null && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));

        private void SetDeviceVol500(Audio.DeviceState d, float v)
        {
            d.Volume = v;
            _miniLocal[d.IsDefault ? "master" : "out:" + d.Id] = new KeyValuePair<float, double>(v, Now);
            Backend.SetDeviceVolume(d.Id, v);
            _master?.InvalidateChrome();
        }

        private int MuteGroupIndex500(string name)
        {
            var l = _settings.MuteGroups;
            if (!_settings.MuteGroupsOn || l == null || name == null) return -1;
            return l.FindIndex(g => string.Equals(g.Name, name, StringComparison.CurrentCultureIgnoreCase));
        }

        // ================================================================ Texte

        private string ChanName500(string id, string fallback) => _settings.Channels.FirstOrDefault(c => c.Id == id)?.Name ?? fallback ?? "Kanal";
        private static string Secs500(int s) => s >= 60 ? (s / 60) + " min" : s + " s";
        private static string DbText500(float db) => db <= -60f ? "−∞ dB" : (db >= 0f ? "0" : db.ToString("0.#", CultureInfo.GetCultureInfo("de-DE")).Replace('-', '−')) + " dB";

        internal string WhenText500(Rule500 r)
        {
            switch (r.When)
            {
                case Rule500.WApp: return "Wenn " + (r.WhenName ?? r.WhenArg ?? "App") + " startet";
                case Rule500.WAppEnd: return "Wenn " + (r.WhenName ?? r.WhenArg ?? "App") + " beendet wird";
                case Rule500.WTime:
                {
                    string t = (r.WhenNum / 60).ToString("00") + ":" + (r.WhenNum % 60).ToString("00");
                    string days = (r.Days & 127) == 127 ? "täglich" : (r.Days & 127) == 31 ? "Mo–Fr" : (r.Days & 127) == 96 ? "Sa + So" : "an manchen Tagen";
                    return "Wenn es " + t + " Uhr ist (" + days + ")";
                }
                case Rule500.WPlays: return "Wenn " + ChanName500(r.WhenArg, r.WhenName) + " spielt";
                case Rule500.WSilent: return "Wenn " + ChanName500(r.WhenArg, r.WhenName) + " " + Secs500(Math.Max(1, r.WhenNum)) + " still ist";
                case Rule500.WDevice: return "Wenn " + (r.WhenName ?? "der Ausgang") + " Standard wird";
                case Rule500.WScene: return "Wenn Szene „" + (_settings.Scenes.FirstOrDefault(x => x?.Id == r.WhenArg)?.Name ?? r.WhenName ?? "?") + "“ geladen wird";
                case Rule500.WManual: return "Wenn ich „" + (string.IsNullOrEmpty(r.Name) ? "die Taste" : r.Name) + "“ drücke";
                case Rule500.WLock: return "Wenn der PC gesperrt wird";
                case Rule500.WUnlock: return "Wenn der PC entsperrt wird";
                case Rule500.WBattery: return "Wenn der Kopfhörer-Akku unter " + r.WhenNum + " % ist";
            }
            return "Wenn … (wählen)";
        }

        internal string ActText510(RuleAct510 a)
        {
            string fade = a.Fade > 0 && (a.Do == Rule500.DVol || a.Do == Rule500.DOutVol) ? " (in " + Secs500(a.Fade) + ")" : "";
            switch (a.Do)
            {
                case Rule500.DScene: return "Szene „" + (_settings.Scenes.FirstOrDefault(x => x?.Id == a.DoArg)?.Name ?? a.DoName ?? "?") + "“ laden";
                case Rule500.DMute: return ChanName500(a.DoArg, a.DoName) + " stumm";
                case Rule500.DUnmute: return ChanName500(a.DoArg, a.DoName) + " wieder laut (MUTE aus)";
                case Rule500.DVol: return ChanName500(a.DoArg, a.DoName) + " auf " + DbText500(a.DoNum) + fade;
                case Rule500.DDuckOn: return "DUCKING an";
                case Rule500.DDuckOff: return "DUCKING aus";
                case Rule500.DOutVol: return (a.DoName ?? "Ausgang") + " auf " + (int)Math.Round(a.DoNum) + " %" + fade;
                case Rule500.DMgOn: return "Mute-Gruppe " + (a.DoArg ?? "?") + " an";
                case Rule500.DMgOff: return "Mute-Gruppe " + (a.DoArg ?? "?") + " aus";
                case Rule500.DPause: return "Musik pausieren";
                case Rule500.DPlay: return "Musik abspielen";
                case Rule500.DHint: return "Hinweis „" + (a.DoArg ?? "") + "“";
            }
            return "… (wählen)";
        }

        /// <summary>Alle Aktionen als Text („SPIEL auf −20 dB + DUCKING an“).</summary>
        internal string DoText500(Rule500 r) => r.Do < 0 ? "dann … (wählen)" : string.Join(" + ", Acts510(r).Select(ActText510));

        internal static string OnlyText510(Rule500 r)
        {
            switch (r.Only)
            {
                case Rule500.OGame: return "nur wenn ein Spiel läuft";
                case Rule500.ONoGame: return "nur wenn kein Spiel läuft";
                case Rule500.OHours: return "nur " + (r.OnlyFrom / 60).ToString("00") + ":" + (r.OnlyFrom % 60).ToString("00") + "–" + (r.OnlyTo / 60).ToString("00") + ":" + (r.OnlyTo % 60).ToString("00") + " Uhr";
                case Rule500.OWorkdays: return "nur Mo–Fr";
                case Rule500.OWeekend: return "nur Sa + So";
            }
            return "immer";
        }

        // ================================================================ Auswahl-Menues (aus dem Fenster „Regeln“)

        private List<KeyValuePair<string, string>> RuleApps500()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in _snap.Apps) if (a?.Key != null && !a.Key.StartsWith("#")) d[a.Key] = string.IsNullOrEmpty(a.Name) ? a.Key : a.Name;
            foreach (var s in _channelStrips) foreach (var a in s.Apps) if (a?.Key != null && !a.Key.StartsWith("#") && !d.ContainsKey(a.Key)) d[a.Key] = string.IsNullOrEmpty(a.Name) ? a.Key : a.Name;
            return d.OrderBy(kv => kv.Value, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private void RuleChanged500(Rule500 r)
        {
            if (r?.Id != null) _ruleRun500.Remove(r.Id);   // neu beginnen
            ScheduleSave();
            _rulesWin500?.Invalidate();
        }

        private static ToolStripMenuItem Item500(string text, Action a, bool check = false) => new ToolStripMenuItem(text, null, (s, e) => a()) { Checked = check };

        internal void ShowWhenMenu500(Rule500 r, Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Wenn …"));
            m.Items.Add(new ToolStripSeparator());
            void AppSub(string title, int kind)
            {
                var sub = Sub(title);
                foreach (var kv in RuleApps500()) { var k = kv; sub.DropDownItems.Add(Item500(k.Value, () => { r.When = kind; r.WhenArg = k.Key; r.WhenName = k.Value; RuleChanged500(r); }, r.When == kind && r.WhenArg == k.Key)); }
                if (sub.DropDownItems.Count > 0) sub.DropDownItems.Add(new ToolStripSeparator());
                sub.DropDownItems.Add(Item500("Andere App eintippen …", () => BeginInvoke(new Action(() =>
                {
                    using (var dlg = new InputDialog("Regel", "Programm (z. B. discord.exe):", r.When == kind ? r.WhenArg ?? "" : "", 60))
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
                        string key = Audio.AppKeys.FromExe(dlg.Value.Trim());
                        r.When = kind; r.WhenArg = key; r.WhenName = key.EndsWith(".exe") ? key.Substring(0, key.Length - 4) : key;
                        RuleChanged500(r);
                    }
                }))));
                m.Items.Add(sub);
            }
            AppSub("App startet", Rule500.WApp);
            AppSub("App wird beendet", Rule500.WAppEnd);
            var time = Sub("Uhrzeit");
            foreach (var kv in new[] { new KeyValuePair<string, int>("täglich um …", 127), new KeyValuePair<string, int>("Mo–Fr um …", 31), new KeyValuePair<string, int>("Sa + So um …", 96) })
            {
                var k = kv;
                time.DropDownItems.Add(Item500(k.Key, () => BeginInvoke(new Action(() =>
                {
                    string cur = r.When == Rule500.WTime ? (r.WhenNum / 60).ToString("00") + ":" + (r.WhenNum % 60).ToString("00") : "22:00";
                    using (var dlg = new InputDialog("Regel", "Uhrzeit (HH:MM):", cur, 5))
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) return;
                        var p = (dlg.Value ?? "").Trim().Replace('.', ':').Split(':');
                        if (p.Length != 2 || !int.TryParse(p[0], out int h) || !int.TryParse(p[1], out int mi) || h < 0 || h > 23 || mi < 0 || mi > 59) { ShowOsd("Regel", "Uhrzeit bitte als HH:MM", -1, Theme.MuteRed); return; }
                        r.When = Rule500.WTime; r.WhenNum = h * 60 + mi; r.Days = k.Value; r.Back = false;
                        RuleChanged500(r);
                    }
                })), r.When == Rule500.WTime && r.Days == k.Value));
            }
            m.Items.Add(time);
            var plays = Sub("Kanal spielt");
            var silent = Sub("Kanal ist still");
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                var cc = c;
                plays.DropDownItems.Add(Item500(c.Name, () => { r.When = Rule500.WPlays; r.WhenArg = cc.Id; r.WhenName = cc.Name; r.WhenNum = 1; RuleChanged500(r); }, r.When == Rule500.WPlays && r.WhenArg == c.Id));
                var s2 = Sub(c.Name);
                foreach (int sec in new[] { 10, 30, 60, 300, 900 })
                {
                    int ss = sec;
                    s2.DropDownItems.Add(Item500("seit " + Secs500(sec), () => { r.When = Rule500.WSilent; r.WhenArg = cc.Id; r.WhenName = cc.Name; r.WhenNum = ss; RuleChanged500(r); }, r.When == Rule500.WSilent && r.WhenArg == cc.Id && r.WhenNum == sec));
                }
                silent.DropDownItems.Add(s2);
            }
            m.Items.Add(plays);
            m.Items.Add(silent);
            var dev = Sub("Ausgang wird Standard");
            foreach (var d in _snap.Devices.Where(x => x != null && !string.IsNullOrEmpty(x.Id)))
            {
                var dd = d;
                dev.DropDownItems.Add(Item500(string.IsNullOrEmpty(d.FullName) ? d.Name : d.FullName, () => { r.When = Rule500.WDevice; r.WhenArg = dd.Id; r.WhenName = dd.Name; RuleChanged500(r); }, r.When == Rule500.WDevice && r.WhenArg == d.Id));
            }
            if (dev.DropDownItems.Count > 0) m.Items.Add(dev);
            var scn = Sub("Szene wird geladen");
            foreach (var sc in _settings.Scenes.Where(x => x != null))
            {
                var s3 = sc;
                scn.DropDownItems.Add(Item500(sc.Name, () => { r.When = Rule500.WScene; r.WhenArg = s3.Id; r.WhenName = s3.Name; r.Back = false; RuleChanged500(r); }, r.When == Rule500.WScene && r.WhenArg == sc.Id));
            }
            if (scn.DropDownItems.Count > 0) m.Items.Add(scn);
            // 5.1
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Item500("Nur per Taste (Tastenkürzel, Stream Deck, Schnittstelle) …", () => BeginInvoke(new Action(() =>
            {
                int idx = Rules500.IndexOf(r);
                using (var dlg = new InputDialog("Regel", "Name der Regel (erscheint beim Tastenkürzel, am Stream Deck und in der Schnittstelle):", string.IsNullOrEmpty(r.Name) ? "Regel " + (idx + 1) : r.Name, 30))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    string n = (dlg.Value ?? "").Trim();
                    r.When = Rule500.WManual; r.WhenArg = null; r.WhenName = null; r.Name = string.IsNullOrEmpty(n) ? null : n;
                    RuleChanged500(r);
                }
            })), r.When == Rule500.WManual));
            m.Items.Add(Item500("PC wird gesperrt (Windows+L)", () => { r.When = Rule500.WLock; RuleChanged500(r); }, r.When == Rule500.WLock));
            m.Items.Add(Item500("PC wird entsperrt", () => { r.When = Rule500.WUnlock; r.Back = false; RuleChanged500(r); }, r.When == Rule500.WUnlock));
            var bat = Sub(_settings.BatteryOn ? "Kopfhörer-Akku unter" : "Kopfhörer-Akku unter (Akku-Anzeige ist aus)");
            foreach (int pc in new[] { 40, 30, 20, 10 })
            {
                int p2 = pc;
                bat.DropDownItems.Add(Item500(pc + " %", () => { r.When = Rule500.WBattery; r.WhenNum = p2; RuleChanged500(r); }, r.When == Rule500.WBattery && r.WhenNum == pc));
            }
            m.Items.Add(bat);
            m.Show(screen);
        }

        /// <summary>Menue „dann …“ fuer die Haupt-Aktion (idx = -1) oder eine weitere Aktion (idx = Index in More).</summary>
        internal void ShowDoMenu500(Rule500 r, Point screen) => ShowDoMenu510(r, -1, screen);

        internal void ShowDoMenu510(Rule500 r, int idx, Point screen)
        {
            RuleAct510 cur = idx < 0 ? new RuleAct510 { Do = r.Do, DoArg = r.DoArg, DoName = r.DoName, DoNum = r.DoNum, Fade = r.Fade } : (r.More != null && idx < r.More.Count ? r.More[idx] : null);
            if (cur == null) return;
            void Set(int kind, string arg, string name, float num)
            {
                if (idx < 0) { r.Do = kind; r.DoArg = arg; r.DoName = name; r.DoNum = num; }
                else { var x = r.More[idx]; x.Do = kind; x.DoArg = arg; x.DoName = name; x.DoNum = num; }
                RuleChanged500(r);
            }
            bool Is(int kind, string arg = null) => cur.Do == kind && (arg == null || cur.DoArg == arg);
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header(idx < 0 ? "… dann" : "… und"));
            m.Items.Add(new ToolStripSeparator());
            var scn = Sub("Szene laden");
            foreach (var sc in _settings.Scenes.Where(x => x != null))
            {
                var s3 = sc;
                scn.DropDownItems.Add(Item500(sc.Name, () => Set(Rule500.DScene, s3.Id, s3.Name, 0), Is(Rule500.DScene, sc.Id)));
            }
            if (scn.DropDownItems.Count > 0) m.Items.Add(scn);
            var mute = Sub("Kanal stumm");
            var unmute = Sub("Kanal wieder laut");
            var vol = Sub("Kanal-Lautstärke");
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                var cc = c;
                mute.DropDownItems.Add(Item500(c.Name, () => Set(Rule500.DMute, cc.Id, cc.Name, 0), Is(Rule500.DMute, c.Id)));
                unmute.DropDownItems.Add(Item500(c.Name, () => Set(Rule500.DUnmute, cc.Id, cc.Name, 0), Is(Rule500.DUnmute, c.Id)));
                var s2 = Sub(c.Name);
                foreach (float db in new[] { 0f, -3f, -6f, -10f, -15f, -20f, -30f, -40f, -60f })
                {
                    float d2 = db;
                    s2.DropDownItems.Add(Item500("auf " + DbText500(db), () => Set(Rule500.DVol, cc.Id, cc.Name, d2), Is(Rule500.DVol, c.Id) && Math.Abs(cur.DoNum - db) < 0.01f));
                }
                vol.DropDownItems.Add(s2);
            }
            m.Items.Add(mute);
            m.Items.Add(unmute);
            m.Items.Add(vol);
            m.Items.Add(Item500("DUCKING an", () => Set(Rule500.DDuckOn, null, null, 0), Is(Rule500.DDuckOn)));
            m.Items.Add(Item500("DUCKING aus", () => Set(Rule500.DDuckOff, null, null, 0), Is(Rule500.DDuckOff)));
            var outv = Sub("Ausgang-Lautstärke");
            foreach (var d in _snap.Devices.Where(x => x != null && !string.IsNullOrEmpty(x.Id)))
            {
                var dd = d;
                var s4 = Sub(string.IsNullOrEmpty(d.FullName) ? d.Name : d.FullName);
                foreach (int pc in new[] { 0, 10, 20, 30, 40, 50, 60, 70, 80, 100 })
                {
                    int p2 = pc;
                    s4.DropDownItems.Add(Item500("auf " + pc + " %", () => Set(Rule500.DOutVol, dd.Id, dd.Name, p2), Is(Rule500.DOutVol, d.Id) && Math.Abs(cur.DoNum - pc) < 0.5f));
                }
                outv.DropDownItems.Add(s4);
            }
            if (outv.DropDownItems.Count > 0) m.Items.Add(outv);
            if (_settings.MuteGroupsOn && _settings.MuteGroups != null && _settings.MuteGroups.Count > 0)
            {
                var mon = Sub("Mute-Gruppe an");
                var moff = Sub("Mute-Gruppe aus");
                foreach (var g in _settings.MuteGroups)
                {
                    string n = g.Name;
                    mon.DropDownItems.Add(Item500(n, () => Set(Rule500.DMgOn, n, null, 0), Is(Rule500.DMgOn, n)));
                    moff.DropDownItems.Add(Item500(n, () => Set(Rule500.DMgOff, n, null, 0), Is(Rule500.DMgOff, n)));
                }
                m.Items.Add(mon);
                m.Items.Add(moff);
            }
            m.Items.Add(Item500("Musik pausieren", () => Set(Rule500.DPause, null, null, 0), Is(Rule500.DPause)));
            m.Items.Add(Item500("Musik abspielen", () => Set(Rule500.DPlay, null, null, 0), Is(Rule500.DPlay)));
            m.Items.Add(Item500("Hinweis zeigen …", () => BeginInvoke(new Action(() =>
            {
                using (var dlg = new InputDialog("Regel", "Text des Hinweises:", cur.Do == Rule500.DHint ? cur.DoArg ?? "" : "", 80))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
                    Set(Rule500.DHint, dlg.Value.Trim(), null, 0);
                }
            })), Is(Rule500.DHint)));
            if (idx >= 0)
            {
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(Item500("Diese Aktion entfernen", () => { r.More.RemoveAt(idx); if (r.More.Count == 0) r.More = null; RuleChanged500(r); }));
            }
            m.Show(screen);
        }

        /// <summary>5.1: weitere Aktion anhaengen („+ UND …“) – danach gleich auswaehlen.</summary>
        internal int AddAct510(Rule500 r)
        {
            if (r.More == null) r.More = new List<RuleAct510>();
            if (r.More.Count >= 4) return -1;
            r.More.Add(new RuleAct510());
            RuleChanged500(r);
            return r.More.Count - 1;
        }

        /// <summary>5.1: Menue „nur wenn …“.</summary>
        internal void ShowOnlyMenu510(Rule500 r, Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Nur wenn …"));
            m.Items.Add(new ToolStripSeparator());
            void Add(string t, int o) => m.Items.Add(Item500(t, () => { r.Only = o; RuleChanged500(r); }, r.Only == o));
            Add("immer", Rule500.OAlways);
            Add("ein Spiel läuft", Rule500.OGame);
            Add("kein Spiel läuft", Rule500.ONoGame);
            m.Items.Add(Item500("zwischen … und … Uhr", () => BeginInvoke(new Action(() =>
            {
                string cur = r.Only == Rule500.OHours ? (r.OnlyFrom / 60).ToString("00") + ":" + (r.OnlyFrom % 60).ToString("00") + "-" + (r.OnlyTo / 60).ToString("00") + ":" + (r.OnlyTo % 60).ToString("00") : "22:00-06:00";
                using (var dlg = new InputDialog("Regel", "Von–bis (z. B. 22:00-06:00):", cur, 11))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    var parts = (dlg.Value ?? "").Replace('–', '-').Replace(" ", "").Split('-');
                    int? Min(string x)
                    {
                        var q = x.Replace('.', ':').Split(':');
                        return q.Length == 2 && int.TryParse(q[0], out int h) && int.TryParse(q[1], out int mi) && h >= 0 && h <= 24 && mi >= 0 && mi <= 59 ? (int?)Math.Min(1439, h * 60 + mi) : null;
                    }
                    var f = parts.Length == 2 ? Min(parts[0]) : null;
                    var t = parts.Length == 2 ? Min(parts[1]) : null;
                    if (f == null || t == null || f == t) { ShowOsd("Regel", "Bitte so: 22:00-06:00", -1, Theme.MuteRed); return; }
                    r.Only = Rule500.OHours; r.OnlyFrom = f.Value; r.OnlyTo = t.Value;
                    RuleChanged500(r);
                }
            })), r.Only == Rule500.OHours));
            Add("Mo–Fr", Rule500.OWorkdays);
            Add("Sa + So", Rule500.OWeekend);
            m.Show(screen);
        }

        /// <summary>5.1: Menue „Übergang“ fuer Lautstaerke-Aktionen (alle Lautstaerke-Aktionen der Regel).</summary>
        internal void ShowFadeMenu510(Rule500 r, Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Lautstärke ändert sich …"));
            m.Items.Add(new ToolStripSeparator());
            foreach (int sec in new[] { 0, 5, 30, 60, 300, 600, 1800 })
            {
                int s2 = sec;
                m.Items.Add(Item500(sec == 0 ? "sofort" : "langsam in " + Secs500(sec), () =>
                {
                    r.Fade = s2;
                    if (r.More != null) foreach (var a in r.More) a.Fade = s2;
                    RuleChanged500(r);
                }, r.Fade == sec));
            }
            m.Show(screen);
        }

        internal static bool HasVolAct510(Rule500 r) => Acts510(r).Any(a => a.Do == Rule500.DVol || a.Do == Rule500.DOutVol);

        internal Rule500 AddRule500()
        {
            var r = new Rule500 { Id = Guid.NewGuid().ToString("N"), Back = true };
            Rules500.Add(r);
            ScheduleSave();
            return r;
        }

        internal void RemoveRule500(Rule500 r)
        {
            Rules500.Remove(r);
            if (r.Id != null) _ruleRun500.Remove(r.Id);
            ScheduleSave();
        }

        internal void RuleToggled500(Rule500 r) => RuleChanged500(r);

        /// <summary>Regel gleich einmal ausprobieren (ohne auf den Ausloeser zu warten).</summary>
        internal void TestRule500(Rule500 r)
        {
            if (!r.Ready) return;
            var run = new RuleRun500();
            Fire500(r, run, Now, true);   // ausprobieren: auch wenn „nur wenn …“ gerade nicht passt
        }

        internal void ShowRules500()
        {
            if (!_settings.RulesOn) { ShowSettings("Automatik"); return; }
            if (Open400(_rulesWin500)) { _rulesWin500.Activate(); return; }
            _rulesWin500 = new RulesWindow500(this);
            _rulesWin500.Location = OnScreen400(new Point(Left + Theme.Px(80), Top + Theme.Px(110)), _rulesWin500.Size);
            _rulesWin500.Show(this);
        }

        private void AddRules500(SPage p)
        {
            p.Section("Regeln „Wenn … dann …“ (5.0)");
            p.Toggle("Regeln", "Eigene Abläufe zusammenklicken: z. B. „Wenn Discord startet, dann SPIEL auf −20 dB – danach zurück“, „Wenn CHAT spielt, dann Musik pausieren“ oder „Um 22:00 Uhr Szene Nacht“. " +
                    "Auslöser: App startet/endet, Uhrzeit, Kanal spielt/ist still, Ausgang wird Standard, Szene wird geladen.",
                () => _settings.RulesOn, v => { _settings.RulesOn = v; _ruleRun500.Clear(); if (!v && Open400(_rulesWin500)) _rulesWin500.Close(); ScheduleSave(); });
            p.Button("Regeln bearbeiten", "Regeln anlegen, ändern, ausprobieren und einzeln an- und ausschalten.", "Öffnen …", r => ShowRules500(),
                () => { int n = Rules500.Count(x => x.Ready && !x.Off); return Rules500.Count == 0 ? "keine" : n + " aktiv"; }).Enabled = () => _settings.RulesOn;
        }

        private void AddOptions500b(ContextMenuStrip m)
        {
            if (_settings.RulesOn) m.Items.Add(new ToolStripMenuItem("Regeln …", null, (s, e) => BeginInvoke(new Action(ShowRules500))));
        }

        // ================================================================ Vorschau (MISCHPULT_DEMO_RULES=1)

        private void DemoRules500()
        {
            if (!DemoOn("RULES")) return;
            _settings.RulesOn = true;
            ChannelConfig Ch(string n) => _settings.Channels.FirstOrDefault(c => c.Name == n) ?? _settings.Channels.FirstOrDefault();
            var dev = _snap.Devices.FirstOrDefault(d => d != null && !d.IsDefault) ?? _snap.Devices.FirstOrDefault();
            _settings.Rules = new List<Rule500>
            {
                new Rule500 { Id = "r1", When = Rule500.WApp, WhenArg = "discord.exe", WhenName = "Discord", Do = Rule500.DVol, DoArg = Ch("SPIEL").Id, DoName = "SPIEL", DoNum = -20f, Back = true, Fade = 5, Only = Rule500.OGame,
                    More = new List<RuleAct510> { new RuleAct510 { Do = Rule500.DDuckOn } } },
                new Rule500 { Id = "r2", When = Rule500.WPlays, WhenArg = Ch("CHAT").Id, WhenName = "CHAT", WhenNum = 1, Do = Rule500.DPause, Back = true },
                new Rule500 { Id = "r3", When = Rule500.WTime, WhenNum = 22 * 60, Days = 127, Do = Rule500.DScene, DoArg = _settings.Scenes.Count > 1 ? _settings.Scenes[1].Id : null, DoName = _settings.Scenes.Count > 1 ? _settings.Scenes[1].Name : "Nacht" },
                new Rule500 { Id = "r4", When = Rule500.WDevice, WhenArg = dev?.Id, WhenName = dev?.Name ?? "Headset", Do = Rule500.DOutVol, DoArg = dev?.Id, DoName = dev?.Name ?? "Headset", DoNum = 40, Back = false },
                new Rule500 { Id = "r6", When = Rule500.WManual, Name = "Stream", Do = Rule500.DMute, DoArg = Ch("MUSIK").Id, DoName = "MUSIK", Back = true,
                    More = new List<RuleAct510> { new RuleAct510 { Do = Rule500.DVol, DoArg = Ch("CHAT").Id, DoName = "CHAT", DoNum = 0f } } },
                new Rule500 { Id = "r7", When = Rule500.WTime, WhenNum = 23 * 60, Days = 127, Do = Rule500.DOutVol, DoArg = dev?.Id, DoName = dev?.Name ?? "Headset", DoNum = 20, Fade = 600, Only = Rule500.OWorkdays },
                new Rule500 { Id = "r5", When = Rule500.WSilent, WhenArg = Ch("MUSIK").Id, WhenName = "MUSIK", WhenNum = 300, Do = Rule500.DDuckOff, Off = true },
            };
            if (DemoOn("RULEMUTE")) { var r2 = _settings.Rules[1]; r2.Do = Rule500.DMute; r2.DoArg = Ch("MUSIK").Id; r2.DoName = "MUSIK"; }   // Vorschau-Test
            if (!DemoOn("RULESNOWIN")) DemoLater(ShowRules500);
        }
    }
}
