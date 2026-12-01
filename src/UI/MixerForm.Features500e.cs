using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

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
            public float PrevF = float.NaN;        // vorheriger Wert fuer „danach zurück“
            public bool PrevB, HasPrev;
            public Scene PrevScene;
        }

        private readonly Dictionary<string, RuleRun500> _ruleRun500 = new Dictionary<string, RuleRun500>();
        private double _nextRules500;
        private string _lastScene500;
        private RulesWindow500 _rulesWin500;

        internal List<Rule500> Rules500 => _settings.Rules ?? (_settings.Rules = new List<Rule500>());

        private void TickRules500(double now)
        {
            if (!_settings.RulesOn || _settings.Rules == null || _settings.Rules.Count == 0) { _lastScene500 = _sceneLit346; return; }
            if (now < _nextRules500) return;
            _nextRules500 = now + 0.25;
            var apps = new HashSet<string>(_snap.Apps.Where(a => a != null && a.Key != null).Select(a => a.Key), StringComparer.OrdinalIgnoreCase);
            string scene = _sceneLit346;
            bool sceneChanged = scene != _lastScene500;
            _lastScene500 = scene;
            var nowT = DateTime.Now;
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

        private void Fire500(Rule500 r, RuleRun500 run, double now)
        {
            if (now - run.FiredWindow > 10.0) { run.FiredWindow = now; run.Fired = 0; }
            if (++run.Fired > 4) return;   // Schutz: hoechstens 4x in 10 s
            if (PultLockedNow) return;
            NoteSrc500("Regel");
            run.HasPrev = false;
            run.PrevScene = null;
            var c = r.DoArg != null ? _settings.Channels.FirstOrDefault(x => x.Id == r.DoArg) : null;
            switch (r.Do)
            {
                case Rule500.DScene:
                {
                    var sc = _settings.Scenes.FirstOrDefault(x => x != null && x.Id == r.DoArg);
                    if (sc == null) return;
                    if (r.Back && r.HasEnd) { run.PrevScene = CaptureScene("vorher"); run.HasPrev = true; }
                    ApplyScene(sc, null);
                    break;
                }
                case Rule500.DMute:
                case Rule500.DUnmute:
                    if (c == null) return;
                    run.PrevB = c.Mute; run.HasPrev = true;
                    if (c.Mute != (r.Do == Rule500.DMute)) MiniToggleMute("ch:" + c.Id);
                    break;
                case Rule500.DVol:
                    if (c == null || c.FaderLock) return;
                    run.PrevF = c.Fader; run.HasPrev = true;
                    MiniSetLevel("ch:" + c.Id, r.DoNum <= -60f ? 0f : FaderLaw.DbToPos(Math.Min(0f, r.DoNum)));
                    break;
                case Rule500.DDuckOn:
                case Rule500.DDuckOff:
                    run.PrevB = _settings.DuckOn; run.HasPrev = true;
                    if (_settings.DuckOn != (r.Do == Rule500.DDuckOn)) ToggleDuck(false);
                    break;
                case Rule500.DOutVol:
                {
                    var d = RuleDevice500(r.DoArg, r.DoName);
                    if (d == null) return;
                    run.PrevF = d.Volume; run.HasPrev = true;
                    SetDeviceVol500(d, Math.Max(0f, Math.Min(1f, r.DoNum / 100f)));
                    break;
                }
                case Rule500.DMgOn:
                case Rule500.DMgOff:
                {
                    int i = MuteGroupIndex500(r.DoArg);
                    if (i < 0) return;
                    run.PrevB = _settings.MuteGroups[i].On; run.HasPrev = true;
                    if (_settings.MuteGroups[i].On != (r.Do == Rule500.DMgOn)) ToggleMuteGroup400(i);
                    break;
                }
                case Rule500.DPause:
                case Rule500.DPlay:
                {
                    var np = _nowPlaying?.Current;
                    bool playing = np != null && np.Playing;
                    run.PrevB = playing; run.HasPrev = np != null;
                    if (r.Do == Rule500.DPause ? playing : !playing) SendMedia("play", false);
                    break;
                }
                case Rule500.DHint:
                    ShowOsd("Regel", string.IsNullOrEmpty(r.DoArg) ? "Hinweis" : r.DoArg, -1, Theme.Accent);
                    return;
            }
            ShowOsd("Regel", WhenText500(r) + " → " + DoText500(r), -1, Theme.LedGreen);
            _rulesWin500?.Invalidate();
        }

        /// <summary>Bedingung vorbei: bei „danach zurück“ den vorherigen Wert wiederherstellen.</summary>
        private void End500(Rule500 r, RuleRun500 run)
        {
            if (!r.Back || !run.HasPrev || PultLockedNow) { run.HasPrev = false; return; }
            run.HasPrev = false;
            NoteSrc500("Regel");
            var c = r.DoArg != null ? _settings.Channels.FirstOrDefault(x => x.Id == r.DoArg) : null;
            switch (r.Do)
            {
                case Rule500.DScene: if (run.PrevScene != null) ApplyScene(run.PrevScene, null); run.PrevScene = null; break;
                case Rule500.DMute:
                case Rule500.DUnmute: if (c != null && c.Mute != run.PrevB) MiniToggleMute("ch:" + c.Id); break;
                case Rule500.DVol: if (c != null && !float.IsNaN(run.PrevF) && !c.FaderLock) MiniSetLevel("ch:" + c.Id, run.PrevF); break;
                case Rule500.DDuckOn:
                case Rule500.DDuckOff: if (_settings.DuckOn != run.PrevB) ToggleDuck(false); break;
                case Rule500.DOutVol: { var d = RuleDevice500(r.DoArg, r.DoName); if (d != null && !float.IsNaN(run.PrevF)) SetDeviceVol500(d, run.PrevF); break; }
                case Rule500.DMgOn:
                case Rule500.DMgOff: { int i = MuteGroupIndex500(r.DoArg); if (i >= 0 && _settings.MuteGroups[i].On != run.PrevB) ToggleMuteGroup400(i); break; }
                case Rule500.DPause:
                case Rule500.DPlay: { var np = _nowPlaying?.Current; if (np != null && np.Playing != run.PrevB) SendMedia("play", false); break; }
                default: return;
            }
            ShowOsd("Regel", "vorbei – wieder wie vorher", -1, Theme.TextDim);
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
            }
            return "Wenn … (wählen)";
        }

        internal string DoText500(Rule500 r)
        {
            switch (r.Do)
            {
                case Rule500.DScene: return "Szene „" + (_settings.Scenes.FirstOrDefault(x => x?.Id == r.DoArg)?.Name ?? r.DoName ?? "?") + "“ laden";
                case Rule500.DMute: return ChanName500(r.DoArg, r.DoName) + " stumm";
                case Rule500.DUnmute: return ChanName500(r.DoArg, r.DoName) + " wieder laut (MUTE aus)";
                case Rule500.DVol: return ChanName500(r.DoArg, r.DoName) + " auf " + DbText500(r.DoNum);
                case Rule500.DDuckOn: return "DUCKING an";
                case Rule500.DDuckOff: return "DUCKING aus";
                case Rule500.DOutVol: return (r.DoName ?? "Ausgang") + " auf " + (int)Math.Round(r.DoNum) + " %";
                case Rule500.DMgOn: return "Mute-Gruppe " + (r.DoArg ?? "?") + " an";
                case Rule500.DMgOff: return "Mute-Gruppe " + (r.DoArg ?? "?") + " aus";
                case Rule500.DPause: return "Musik pausieren";
                case Rule500.DPlay: return "Musik abspielen";
                case Rule500.DHint: return "Hinweis „" + (r.DoArg ?? "") + "“";
            }
            return "dann … (wählen)";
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
            m.Show(screen);
        }

        internal void ShowDoMenu500(Rule500 r, Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("… dann"));
            m.Items.Add(new ToolStripSeparator());
            var scn = Sub("Szene laden");
            foreach (var sc in _settings.Scenes.Where(x => x != null))
            {
                var s3 = sc;
                scn.DropDownItems.Add(Item500(sc.Name, () => { r.Do = Rule500.DScene; r.DoArg = s3.Id; r.DoName = s3.Name; RuleChanged500(r); }, r.Do == Rule500.DScene && r.DoArg == sc.Id));
            }
            if (scn.DropDownItems.Count > 0) m.Items.Add(scn);
            var mute = Sub("Kanal stumm");
            var unmute = Sub("Kanal wieder laut");
            var vol = Sub("Kanal-Lautstärke");
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                var cc = c;
                mute.DropDownItems.Add(Item500(c.Name, () => { r.Do = Rule500.DMute; r.DoArg = cc.Id; r.DoName = cc.Name; RuleChanged500(r); }, r.Do == Rule500.DMute && r.DoArg == c.Id));
                unmute.DropDownItems.Add(Item500(c.Name, () => { r.Do = Rule500.DUnmute; r.DoArg = cc.Id; r.DoName = cc.Name; RuleChanged500(r); }, r.Do == Rule500.DUnmute && r.DoArg == c.Id));
                var s2 = Sub(c.Name);
                foreach (float db in new[] { 0f, -3f, -6f, -10f, -15f, -20f, -30f, -40f })
                {
                    float d2 = db;
                    s2.DropDownItems.Add(Item500("auf " + DbText500(db), () => { r.Do = Rule500.DVol; r.DoArg = cc.Id; r.DoName = cc.Name; r.DoNum = d2; RuleChanged500(r); }, r.Do == Rule500.DVol && r.DoArg == c.Id && Math.Abs(r.DoNum - db) < 0.01f));
                }
                vol.DropDownItems.Add(s2);
            }
            m.Items.Add(mute);
            m.Items.Add(unmute);
            m.Items.Add(vol);
            m.Items.Add(Item500("DUCKING an", () => { r.Do = Rule500.DDuckOn; RuleChanged500(r); }, r.Do == Rule500.DDuckOn));
            m.Items.Add(Item500("DUCKING aus", () => { r.Do = Rule500.DDuckOff; RuleChanged500(r); }, r.Do == Rule500.DDuckOff));
            var outv = Sub("Ausgang-Lautstärke");
            foreach (var d in _snap.Devices.Where(x => x != null && !string.IsNullOrEmpty(x.Id)))
            {
                var dd = d;
                var s4 = Sub(string.IsNullOrEmpty(d.FullName) ? d.Name : d.FullName);
                foreach (int pc in new[] { 10, 20, 30, 40, 50, 60, 70, 80, 100 })
                {
                    int p2 = pc;
                    s4.DropDownItems.Add(Item500("auf " + pc + " %", () => { r.Do = Rule500.DOutVol; r.DoArg = dd.Id; r.DoName = dd.Name; r.DoNum = p2; RuleChanged500(r); }, r.Do == Rule500.DOutVol && r.DoArg == d.Id && Math.Abs(r.DoNum - pc) < 0.5f));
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
                    mon.DropDownItems.Add(Item500(n, () => { r.Do = Rule500.DMgOn; r.DoArg = n; RuleChanged500(r); }, r.Do == Rule500.DMgOn && r.DoArg == n));
                    moff.DropDownItems.Add(Item500(n, () => { r.Do = Rule500.DMgOff; r.DoArg = n; RuleChanged500(r); }, r.Do == Rule500.DMgOff && r.DoArg == n));
                }
                m.Items.Add(mon);
                m.Items.Add(moff);
            }
            m.Items.Add(Item500("Musik pausieren", () => { r.Do = Rule500.DPause; RuleChanged500(r); }, r.Do == Rule500.DPause));
            m.Items.Add(Item500("Musik abspielen", () => { r.Do = Rule500.DPlay; RuleChanged500(r); }, r.Do == Rule500.DPlay));
            m.Items.Add(Item500("Hinweis zeigen …", () => BeginInvoke(new Action(() =>
            {
                using (var dlg = new InputDialog("Regel", "Text des Hinweises:", r.Do == Rule500.DHint ? r.DoArg ?? "" : "", 80))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
                    r.Do = Rule500.DHint; r.DoArg = dlg.Value.Trim(); r.Back = false;
                    RuleChanged500(r);
                }
            })), r.Do == Rule500.DHint));
            m.Show(screen);
        }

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
            Fire500(r, run, Now);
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
                new Rule500 { Id = "r1", When = Rule500.WApp, WhenArg = "discord.exe", WhenName = "Discord", Do = Rule500.DVol, DoArg = Ch("SPIEL").Id, DoName = "SPIEL", DoNum = -20f, Back = true },
                new Rule500 { Id = "r2", When = Rule500.WPlays, WhenArg = Ch("CHAT").Id, WhenName = "CHAT", WhenNum = 1, Do = Rule500.DPause, Back = true },
                new Rule500 { Id = "r3", When = Rule500.WTime, WhenNum = 22 * 60, Days = 127, Do = Rule500.DScene, DoArg = _settings.Scenes.Count > 1 ? _settings.Scenes[1].Id : null, DoName = _settings.Scenes.Count > 1 ? _settings.Scenes[1].Name : "Nacht" },
                new Rule500 { Id = "r4", When = Rule500.WDevice, WhenArg = dev?.Id, WhenName = dev?.Name ?? "Headset", Do = Rule500.DOutVol, DoArg = dev?.Id, DoName = dev?.Name ?? "Headset", DoNum = 40, Back = false },
                new Rule500 { Id = "r5", When = Rule500.WSilent, WhenArg = Ch("MUSIK").Id, WhenName = "MUSIK", WhenNum = 300, Do = Rule500.DDuckOff, Off = true },
            };
            if (DemoOn("RULEMUTE")) { var r2 = _settings.Rules[1]; r2.Do = Rule500.DMute; r2.DoArg = Ch("MUSIK").Id; r2.DoName = "MUSIK"; }   // Vorschau-Test
            if (!DemoOn("RULESNOWIN")) DemoLater(ShowRules500);
        }
    }
}
