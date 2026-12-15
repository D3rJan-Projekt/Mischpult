using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 – Offene Schnittstelle: einfache Web-Adressen zum Steuern und Abfragen des Pults – fuer Bitfocus Companion,
    /// Touch Portal, Streamer.bot, Home Assistant und alles, was eine Adresse aufrufen kann. Eigener Port (Standard 8768),
    /// eigener Schluessel, nur dieser PC oder nur das Heimnetz. Das Mikrofon bleibt draussen. Schalter „Offene Schnittstelle“ (zuerst aus).
    /// </summary>
    internal sealed partial class MixerForm
    {
        private RemoteServer440 _api500;
        private string _apiSig500, _apiErr500;
        private double _apiRetry500, _nextApi500;
        private static string _apiPage500;

        internal static string NewApiKey500()
        {
            const string abc = "abcdefghjkmnpqrstuvwxyz23456789";   // ohne 0/o, 1/l/i
            var b = new byte[12];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            var sb = new StringBuilder(12);
            foreach (var x in b) sb.Append(abc[x % abc.Length]);
            return sb.ToString();
        }

        internal static bool ValidApiKey500(string k) => !string.IsNullOrEmpty(k) && k.Length >= 8 && k.Length <= 64 && k.All(c => c < 128 && char.IsLetterOrDigit(c));

        private void TickApi500(double now)
        {
            if (now < _nextApi500) return;
            _nextApi500 = now + 1.0;
            SyncApi500(now);
        }

        private void SyncApi500(double now)
        {
            if (!_settings.ApiOn) { StopApi500(); _apiErr500 = null; _apiSig500 = null; return; }
            if (_settings.ApiPort < 1024 || _settings.ApiPort > 65535) _settings.ApiPort = 8768;   // alte Einstellungen ohne Port
            string demoKey = _demo ? Environment.GetEnvironmentVariable("MISCHPULT_DEMO_APIKEY") : null;   // nur Vorschau
            if (ValidApiKey500(demoKey)) _settings.ApiKey = demoKey;
            if (!ValidApiKey500(_settings.ApiKey)) { _settings.ApiKey = NewApiKey500(); ScheduleSave(); }
            string sig = _settings.ApiPort.ToString(CultureInfo.InvariantCulture) + "|" + _settings.ApiLanOn;
            if (_api500 != null && sig == _apiSig500) { _api500.Code = _settings.ApiKey; return; }
            StopApi500();
            if (sig == _apiSig500 && _apiErr500 != null && now < _apiRetry500) return;   // gerade erst gescheitert
            _apiSig500 = sig;
            var srv = new RemoteServer440(_settings.ApiPort) { Code = _settings.ApiKey, LoopbackOnly = !_settings.ApiLanOn, Page = ApiPage500(), Api = Api500 };
            if (!srv.Start()) { _apiErr500 = srv.Error; _apiRetry500 = now + 10.0; srv.Dispose(); return; }
            _api500 = srv;
            _apiErr500 = null;
        }

        private void StopApi500()
        {
            try { _api500?.Dispose(); } catch { }
            _api500 = null;
        }

        // ================================================================ Befehle (vom Server-Faden, ausgefuehrt im UI-Faden)

        private static KeyValuePair<int, string> R500(int status, string json) => new KeyValuePair<int, string>(status, json);
        private static KeyValuePair<int, string> Err500(int status, string msg) => R500(status, "{\"ok\":false,\"err\":" + J(msg) + "}");

        private KeyValuePair<int, string> Api500(string method, string path, Dictionary<string, string> args)
        {
            if (!_settings.ApiOn) return Err500(404, "Schnittstelle ist aus");
            var parts = (path ?? "").Trim('/').Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
            if (parts.Length == 0) return Err500(404, "Pfad fehlt – siehe Anleitung auf der Startseite");
            try
            {
                var res = R500(500, "{\"ok\":false}");
                Invoke(new Action(() => { res = ApiRun500(parts, args); }));
                return res;
            }
            catch (Exception ex) { return Err500(500, ex.Message); }
        }

        private static bool? OnOff500(string s)
        {
            switch ((s ?? "toggle").ToLowerInvariant())
            {
                case "on": case "an": case "1": case "true": case "ein": return true;
                case "off": case "aus": case "0": case "false": return false;
                default: return null;   // umschalten
            }
        }

        private KeyValuePair<int, string> ApiRun500(string[] p, Dictionary<string, string> args)
        {
            string what = p[0].ToLowerInvariant();
            bool write = !(what == "state" || what == "status" || what == "mix" || (p.Length == 2 && (what == "channel" || what == "kanal" || what == "group" || what == "gruppe" || what == "output" || what == "ausgang")));
            if (write && _settings.ApiReadOnly) return Err500(403, "Nur lesen – Steuern ist in den Einstellungen aus");
            if (write && PultLockedNow) return Err500(423, "Das Pult ist gesperrt");
            if (write) NoteSrc500("Schnittstelle");
            switch (what)
            {
                case "state": case "status": return R500(200, ApiState500());
                case "mix": return R500(200, ApiMix540());   // 5.4.1: alles fuer ein zweites Pult (ZGDeck) – mit Pegeln
                case "channel": case "kanal": case "group": case "gruppe": return ApiStrip500(p, what == "group" || what == "gruppe");
                case "output": case "ausgang": return ApiOutput500(p);
                case "scene": case "szene":
                {
                    if (p.Length < 2) return Err500(400, "Name der Szene fehlt");
                    var sc = _settings.Scenes.FirstOrDefault(x => x != null && (string.Equals(x.Name, p[1], StringComparison.CurrentCultureIgnoreCase) || x.Id == p[1]))
                        ?? (int.TryParse(p[1], out int n) && n >= 1 && n <= _settings.Scenes.Count ? _settings.Scenes[n - 1] : null);
                    if (sc == null) return Err500(404, "Szene nicht gefunden: " + p[1]);
                    ApplyScene(sc, "Szene (Schnittstelle)");
                    return R500(200, "{\"ok\":true,\"scene\":" + J(sc.Name) + "}");
                }
                case "duck": case "ducking":
                {
                    if (p.Length > 2 && (p[1].ToLowerInvariant() == "preset" || p[1].ToLowerInvariant() == "vorlage")) return ApiDuckPreset520(p[2]);   // 5.2
                    bool? v = OnOff500(p.Length > 1 ? p[1] : null);
                    if (v == null || v.Value != _settings.DuckOn) ToggleDuck(true);
                    return R500(200, "{\"ok\":true,\"duck\":" + (_settings.DuckOn ? "true" : "false") + "}");
                }
                case "muteall": case "allestumm":
                {
                    var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
                    bool all = ch.Count > 0 && ch.All(c => c.Mute);
                    bool? v = OnOff500(p.Length > 1 ? p[1] : null);
                    if (v == null || v.Value != all) MuteAll500();
                    all = ch.Count > 0 && ch.All(c => c.Mute);
                    return R500(200, "{\"ok\":true,\"muteall\":" + (all ? "true" : "false") + "}");
                }
                case "mutegroup": case "mutegruppe":
                {
                    var l = _settings.MuteGroups;
                    if (!_settings.MuteGroupsOn || l == null || l.Count == 0) return Err500(404, "Keine Mute-Gruppen");
                    if (p.Length < 2) return Err500(400, "Name der Mute-Gruppe fehlt");
                    int i = l.FindIndex(g => string.Equals(g.Name, p[1], StringComparison.CurrentCultureIgnoreCase));
                    if (i < 0 && int.TryParse(p[1], out int n) && n >= 1 && n <= l.Count) i = n - 1;
                    if (i < 0) return Err500(404, "Mute-Gruppe nicht gefunden: " + p[1]);
                    bool? v = OnOff500(p.Length > 2 ? p[2] : null);
                    if (v == null || v.Value != l[i].On) ToggleMuteGroup400(i);
                    return R500(200, "{\"ok\":true,\"mutegroup\":" + J(l[i].Name) + ",\"on\":" + (l[i].On ? "true" : "false") + "}");
                }
                case "media": case "musik":
                {
                    string k = p.Length > 1 ? p[1].ToLowerInvariant() : "play";
                    if (k == "pause") k = "play";
                    if (k != "play" && k != "next" && k != "prev") return Err500(400, "media/play, media/next oder media/prev");
                    SendMedia(k, false);
                    return R500(200, "{\"ok\":true}");
                }
                case "record": case "aufnahme":
                {
                    bool? v = OnOff500(p.Length > 1 ? (p[1] == "start" ? "on" : p[1] == "stop" ? "off" : p[1]) : null);
                    bool on = _recWriter != null;
                    if (v == null || v.Value != on) ToggleRecording();
                    return R500(200, "{\"ok\":true,\"record\":" + (_recWriter != null ? "true" : "false") + "}");
                }
                case "replay":   // 5.3: letzte Sekunden als Clip
                {
                    if (!_settings.ReplayOn) return Err500(409, "„Replay“ ist aus");
                    SaveReplay530(p.Length > 1 ? p[1] : null);
                    return R500(200, "{\"ok\":true,\"replay\":" + _settings.ReplaySecondsOrDefault + "}");
                }
                case "rule": case "regel":   // 5.1
                {
                    if (!_settings.RulesOn) return Err500(409, "„Regeln“ ist aus");
                    var rr = p.Length > 1 ? FindRule510(p[1]) : null;
                    if (rr == null) return Err500(404, "Regel nicht gefunden");
                    if (!RunRule510(rr)) return Err500(409, "Regel ist aus oder unvollständig");
                    return R500(200, "{\"ok\":true,\"rule\":" + J(RuleLabel510(rr, _settings.Rules.IndexOf(rr))) + ",\"active\":" + (RuleActive510(rr) ? "true" : "false") + "}");
                }
                case "ab":   // 5.1: A/B-Vergleich
                {
                    if (!_settings.AbOn) return Err500(409, "„A/B-Vergleich“ ist aus");
                    string k = p.Length > 1 ? p[1].ToLowerInvariant() : "toggle";
                    if (k == "a" || k == "b") AbRecall510(k == "a" ? 0 : 1); else AbSwitch510();
                    return R500(200, "{\"ok\":true,\"ab\":" + J(_abCur510 == 0 ? "A" : _abCur510 == 1 ? "B" : null) + "}");
                }
                case "undo": case "redo":
                    if (!_settings.UndoOn) return Err500(409, "„Rückgängig und Verlauf“ ist aus");
                    if (what == "undo") Undo500(); else Redo500();
                    return R500(200, "{\"ok\":true,\"steps\":" + _pos500.ToString(CultureInfo.InvariantCulture) + "}");
            }
            return Err500(404, "Unbekannt: " + p[0] + " – siehe Anleitung auf der Startseite");
        }

        /// <summary>Kanal/Gruppe nach Name, Id („ch:…“) oder Nummer (1 = erster Kanal).</summary>
        private object FindStrip500(string key, bool group)
        {
            if (group)
            {
                var gl = _settings.Groups;
                return gl.FirstOrDefault(g => string.Equals(g.Name, key, StringComparison.CurrentCultureIgnoreCase) || "grp:" + g.Id == key || g.Id == key)
                    ?? (int.TryParse(key, out int n) && n >= 1 && n <= gl.Count ? gl[n - 1] : null);
            }
            var cl = _settings.Channels.Where(c => !c.Hidden).ToList();
            return cl.FirstOrDefault(c => string.Equals(c.Name, key, StringComparison.CurrentCultureIgnoreCase) || "ch:" + c.Id == key || c.Id == key)
                ?? (object)(int.TryParse(key, out int m) && m >= 1 && m <= cl.Count ? cl[m - 1] : null);
        }

        private static string Db500(float pos)
        {
            float db = FaderLaw.PosToDb(pos);
            return float.IsNegativeInfinity(db) || db < -100f ? "null" : Math.Round(db, 1).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string StripJson500(string id, string name, float pos, bool mute, bool? solo)
        {
            return "{\"id\":" + J(id) + ",\"name\":" + J(name) + ",\"db\":" + Db500(pos) + ",\"percent\":" + ((int)Math.Round(pos * 100)).ToString(CultureInfo.InvariantCulture) +
                ",\"mute\":" + (mute ? "true" : "false") + (solo.HasValue ? ",\"solo\":" + (solo.Value ? "true" : "false") : "") + "}";
        }

        /// <summary>„-12“ / „-12db“ = dB, „50%“ = Weg des Faders, „up“/„down“ (+ Schritt in dB) = lauter/leiser.</summary>
        private static bool ParseLevel500(string[] p, int i, float cur, bool percentOnly, out float pos)
        {
            pos = cur;
            if (p.Length <= i) return false;
            string v = p[i].ToLowerInvariant().Replace(',', '.');
            if (v == "up" || v == "down" || v == "lauter" || v == "leiser")
            {
                int dir = v == "up" || v == "lauter" ? 1 : -1;
                float step = percentOnly ? 5f : 2f;
                if (p.Length > i + 1 && float.TryParse(p[i + 1].Replace(',', '.').TrimEnd('%').Replace("db", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float s) && s > 0 && s <= 60) step = s;
                if (percentOnly) { pos = Math.Max(0f, Math.Min(1f, cur + dir * step / 100f)); return true; }
                float db = FaderLaw.PosToDb(cur);
                if (float.IsNegativeInfinity(db) || db < -60f) db = -60f;
                db = Math.Min(0f, db + dir * step);
                pos = db <= -60f ? 0f : FaderLaw.DbToPos(db);
                return true;
            }
            if (v.EndsWith("%") || percentOnly)
            {
                if (!float.TryParse(v.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out float pc) || float.IsNaN(pc)) return false;
                pos = Math.Max(0f, Math.Min(1f, pc / 100f));
                return true;
            }
            if (v == "-inf" || v == "-∞") { pos = 0f; return true; }
            if (!float.TryParse(v.Replace("db", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float d) || float.IsNaN(d)) return false;
            d = Math.Min(0f, d);
            pos = d <= -60f ? 0f : FaderLaw.DbToPos(d);
            return true;
        }

        private KeyValuePair<int, string> ApiStrip500(string[] p, bool group)
        {
            if (p.Length < 2) return R500(200, ApiState500());
            var o = FindStrip500(p[1], group);
            if (o == null) return Err500(404, (group ? "Gruppe" : "Kanal") + " nicht gefunden: " + p[1]);
            var c = o as ChannelConfig;
            var g = o as GroupConfig;
            string id = c != null ? "ch:" + c.Id : "grp:" + g.Id;
            Func<string> now = () => c != null ? StripJson500(id, c.Name, c.Fader, c.Mute, c.Solo) : StripJson500(id, g.Name, g.Fader, g.Mute, null);
            if (p.Length == 2) return R500(200, "{\"ok\":true,\"strip\":" + now() + "}");
            string act = p[2].ToLowerInvariant();
            switch (act)
            {
                case "mute":
                {
                    bool? v = OnOff500(p.Length > 3 ? p[3] : null);
                    bool cur = c != null ? c.Mute : g.Mute;
                    if (v == null || v.Value != cur) MiniToggleMute(id);
                    break;
                }
                case "solo":
                {
                    if (c == null) return Err500(400, "Gruppen haben kein SOLO");
                    bool? v = OnOff500(p.Length > 3 ? p[3] : null);
                    bool on = v ?? !c.Solo;
                    if (c.Solo != on) { c.Solo = on; OnChannelChanged(c, false); foreach (var s in _channelStrips) s.InvalidateChrome(); }
                    break;
                }
                case "volume": case "lautstaerke": case "lautstärke": case "fader":
                {
                    float cur = c != null ? c.Fader : g.Fader;
                    if (!ParseLevel500(p, 3, cur, false, out float pos)) return Err500(400, "Wert fehlt: z. B. …/volume/-12, …/volume/50%, …/volume/up oder …/volume/down/3");
                    if (c != null && c.FaderLock || g != null && g.FaderLock) return Err500(423, "Fader ist gesperrt");
                    MiniSetLevel(id, pos);
                    break;
                }
                default: return Err500(404, "Unbekannt: " + p[2] + " (mute, solo, volume)");
            }
            return R500(200, "{\"ok\":true,\"strip\":" + now() + "}");
        }

        private List<Audio.DeviceState> ApiDevices500()
        {
            var l = new List<Audio.DeviceState>();
            var def = DefaultDevice;
            if (def != null) l.Add(def);
            l.AddRange(RemoteOutDevices451());
            return l;
        }

        private KeyValuePair<int, string> ApiOutput500(string[] p)
        {
            var devs = ApiDevices500();
            if (p.Length < 2) return R500(200, ApiState500());
            string key = p[1];
            var d = key.Equals("master", StringComparison.OrdinalIgnoreCase) || key.Equals("standard", StringComparison.OrdinalIgnoreCase) ? DefaultDevice
                : devs.FirstOrDefault(x => string.Equals(x.Name, key, StringComparison.CurrentCultureIgnoreCase) || string.Equals(x.FullName, key, StringComparison.CurrentCultureIgnoreCase) || "out:" + x.Id == key || x.Id == key)
                ?? (int.TryParse(key, out int n) && n >= 1 && n <= devs.Count ? devs[n - 1] : null);
            if (d == null) return Err500(404, "Ausgang nicht gefunden: " + key);
            Func<string> now = () => "{\"ok\":true,\"output\":{\"id\":" + J("out:" + d.Id) + ",\"name\":" + J(d.Name) + ",\"default\":" + (d == DefaultDevice ? "true" : "false") +
                ",\"percent\":" + ((int)Math.Round(d.Volume * 100)).ToString(CultureInfo.InvariantCulture) + ",\"mute\":" + (d.Mute ? "true" : "false") + "}}";
            if (p.Length == 2) return R500(200, now());
            switch (p[2].ToLowerInvariant())
            {
                case "mute":
                {
                    bool? v = OnOff500(p.Length > 3 ? p[3] : null);
                    bool on = v ?? !d.Mute;
                    if (d.Mute != on) { d.Mute = on; Backend.SetDeviceMute(d.Id, on); }
                    break;
                }
                case "volume": case "lautstaerke": case "lautstärke":
                {
                    if (!ParseLevel500(p, 3, d.Volume, true, out float v)) return Err500(400, "Wert fehlt: z. B. …/volume/40, …/volume/up oder …/volume/down/10");
                    d.Volume = v;
                    _miniLocal[d == DefaultDevice ? "master" : "out:" + d.Id] = new KeyValuePair<float, double>(v, Now);
                    Backend.SetDeviceVolume(d.Id, v);
                    break;
                }
                default: return Err500(404, "Unbekannt: " + p[2] + " (mute, volume)");
            }
            _master?.InvalidateChrome();
            return R500(200, now());
        }

        /// <summary>Alles auf einen Blick (ohne Mikrofon und ohne Pegel – die aendern sich zu schnell fuer solche Programme).</summary>
        private string ApiState500()
        {
            var sb = new StringBuilder(2048);
            sb.Append("{\"ok\":true,\"version\":").Append(J(Program.Version)).Append(",\"pc\":").Append(J(Environment.MachineName)).Append(",\"channels\":[");
            bool first = true;
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(StripJson500("ch:" + c.Id, c.Name, c.Fader, c.Mute, c.Solo));
            }
            sb.Append("],\"groups\":[");
            first = true;
            foreach (var g in _settings.Groups)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(StripJson500("grp:" + g.Id, g.Name, g.Fader, g.Mute, null));
            }
            sb.Append("],\"outputs\":[");
            first = true;
            var def = DefaultDevice;
            foreach (var d in ApiDevices500())
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\":").Append(J("out:" + d.Id)).Append(",\"name\":").Append(J(d.Name)).Append(",\"default\":").Append(d == def ? "true" : "false")
                  .Append(",\"percent\":").Append(((int)Math.Round(d.Volume * 100)).ToString(CultureInfo.InvariantCulture)).Append(",\"mute\":").Append(d.Mute ? "true" : "false").Append('}');
            }
            sb.Append("],\"scenes\":[");
            first = true;
            foreach (var sc in _settings.Scenes.Where(x => x != null))
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\":").Append(J(sc.Id)).Append(",\"name\":").Append(J(sc.Name)).Append(",\"active\":").Append(sc.Id == _sceneLit346 ? "true" : "false").Append('}');
            }
            sb.Append("],\"duck\":{\"on\":").Append(_settings.DuckOn ? "true" : "false").Append(",\"active\":").Append(_duckActive ? "true" : "false").Append('}');
            if (_settings.MuteGroupsOn && _settings.MuteGroups != null)
            {
                sb.Append(",\"mutegroups\":[");
                for (int i = 0; i < _settings.MuteGroups.Count; i++)
                    sb.Append(i > 0 ? "," : "").Append("{\"name\":").Append(J(_settings.MuteGroups[i].Name)).Append(",\"on\":").Append(_settings.MuteGroups[i].On ? "true" : "false").Append('}');
                sb.Append(']');
            }
            var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
            sb.Append(",\"muteall\":").Append(ch.Count > 0 && ch.All(c => c.Mute) ? "true" : "false");
            sb.Append(",\"record\":").Append(_recWriter != null ? "true" : "false");
            if (_settings.UndoOn) sb.Append(",\"undo\":{\"steps\":").Append(_pos500.ToString(CultureInfo.InvariantCulture)).Append(",\"last\":").Append(J(UndoText500)).Append('}');
            var np = !_settings.NowPlayingOff ? _nowPlaying?.Current : null;
            if (np != null && (!string.IsNullOrEmpty(np.Title) || !string.IsNullOrEmpty(np.Artist)))
                sb.Append(",\"playing\":{\"title\":").Append(J(np.Title)).Append(",\"artist\":").Append(J(np.Artist)).Append(",\"on\":").Append(np.Playing ? "true" : "false").Append('}');
            sb.Append(",\"readonly\":").Append(_settings.ApiReadOnly ? "true" : "false").Append('}');
            return sb.ToString();
        }

        // ================================================================ Anleitung (Startseite der Schnittstelle, ohne Schluessel)

        private static string ApiPage500()
        {
            if (_apiPage500 != null) return _apiPage500;
            try
            {
                using (var s = typeof(MixerForm).Assembly.GetManifestResourceStream("Mischpult.api.html"))
                using (var r = new System.IO.StreamReader(s, Encoding.UTF8)) _apiPage500 = r.ReadToEnd();
            }
            catch { _apiPage500 = "<!doctype html><meta charset=utf-8><title>Mischpult</title><p>Mischpult-Schnittstelle: /api/v1/state?key=…</p>"; }
            return _apiPage500;
        }

        // ================================================================ Einstellungen

        private string ApiUrl500()
        {
            string host = "127.0.0.1";
            if (_settings.ApiLanOn)
            {
                var ips = RemoteServer440.LocalAddresses();
                string demoIp = _demo ? Environment.GetEnvironmentVariable("MISCHPULT_DEMO_REMOTEIP") : null;
                if (!string.IsNullOrEmpty(demoIp)) ips.Insert(0, demoIp);
                if (ips.Count > 0) host = ips[0];
            }
            return "http://" + host + ":" + _settings.ApiPort.ToString(CultureInfo.InvariantCulture);
        }

        private string ApiStatus500()
        {
            if (!_settings.ApiOn) return "Aus.";
            if (_apiErr500 != null) return _apiErr500;
            if (_api500 == null) return "Startet …";
            var last = _api500.Recent().LastOrDefault();
            return "Bereit – " + (_settings.ApiLanOn ? "im Heimnetz" : "nur auf diesem PC") + ", Port " + _api500.Port.ToString(CultureInfo.InvariantCulture) + "." +
                (last != null ? " Zuletzt " + last.When.ToString("HH:mm:ss") + ": " + last.Text + (last.Ok ? "" : " (abgelehnt)") : " Noch kein Aufruf.");
        }

        /// <summary>Ports fuer die Firewall-Regel: Fernbedienung und (im Heimnetz) die Schnittstelle.</summary>
        private string FirewallPortArgs500()
        {
            var l = new List<int>();
            if (_settings.RemoteOn) l.Add(_settings.RemotePort);
            if (_settings.ApiOn && _settings.ApiLanOn && !l.Contains(_settings.ApiPort)) l.Add(_settings.ApiPort);
            if (l.Count == 0) l.Add(_settings.RemotePort);
            return string.Concat(l.Select(x => " --port " + x.ToString(CultureInfo.InvariantCulture)));
        }

        private void AskApiPort500()
        {
            using (var d = new InputDialog("Schnittstelle", "Port (1024 bis 65535, Standard 8768):", _settings.ApiPort.ToString(CultureInfo.InvariantCulture), 5))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!int.TryParse(d.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int port) || port < 1024 || port > 65535 || port == _settings.RemotePort)
                {
                    ShowOsd("Schnittstelle", "Ungültiger oder schon benutzter Port", -1, Theme.MuteRed);
                    return;
                }
                _settings.ApiPort = port;
                _nextApi500 = 0;
                ScheduleSave();
            }
        }

        private void AddApi500(SPage p)
        {
            if (_settings.ApiPort < 1024 || _settings.ApiPort > 65535) _settings.ApiPort = 8768;
            p.Section("Offene Schnittstelle (5.0)");
            p.Toggle("Offene Schnittstelle", "Einfache Web-Adressen zum Steuern und Abfragen – für Bitfocus Companion, Touch Portal, Streamer.bot, Home Assistant und alles, was eine Adresse aufrufen kann. " +
                    "Z. B. …/api/v1/channel/MUSIK/mute oder …/api/v1/scene/Zocken. Nur mit Schlüssel, das Mikrofon bleibt draußen.",
                () => _settings.ApiOn, v => { _settings.ApiOn = v; if (v && !ValidApiKey500(_settings.ApiKey)) _settings.ApiKey = NewApiKey500(); _nextApi500 = 0; ScheduleSave(); });
            p.Choice("Wer darf zugreifen", () => _settings.ApiLanOn ? "Geräte im eigenen Heimnetz (z. B. Home Assistant oder ein zweiter PC) – andere Netze werden abgewiesen." : "Nur Programme auf diesem PC (Companion, Touch Portal, Streamer.bot).",
                new[] { "Nur dieser PC", "Heimnetz" }, () => _settings.ApiLanOn ? 1 : 0, i => { _settings.ApiLanOn = i == 1; _nextApi500 = 0; if (i == 1) _nextFw440 = 0; ScheduleSave(); })
                .Visible = () => _settings.ApiOn;
            p.Toggle("Nur lesen", "Programme dürfen den Zustand abfragen, aber nichts verändern.",
                () => _settings.ApiReadOnly, v => { _settings.ApiReadOnly = v; ScheduleSave(); }).Visible = () => _settings.ApiOn;
            p.Button("Schlüssel", "Gehört in jede Adresse (…?key=SCHLÜSSEL) oder als Kopfzeile „Authorization: Bearer SCHLÜSSEL“. Nicht weitergeben.", "Kopieren",
                r => { try { Clipboard.SetText(_settings.ApiKey ?? ""); ShowOsd("Schnittstelle", "Schlüssel kopiert", -1, Theme.Accent); } catch { } },
                () => _settings.ApiKey).Visible = () => _settings.ApiOn;
            p.Button("Neuer Schlüssel", "Der alte gilt dann nicht mehr – in allen Programmen den neuen eintragen.", "Neu …",
                r => { if (MessageBox.Show(this, "Neuen Schlüssel erzeugen? Programme mit dem alten Schlüssel werden abgewiesen.", "Schnittstelle", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) { _settings.ApiKey = NewApiKey500(); _nextApi500 = 0; ScheduleSave(); } })
                .Visible = () => _settings.ApiOn;
            p.Button("Anleitung und Beispiele", () => "Alle Adressen mit Beispielen für Companion, Touch Portal, Streamer.bot und Home Assistant: " + ApiUrl500() + "/", () => "Öffnen",
                r => OpenUri("http://127.0.0.1:" + _settings.ApiPort.ToString(CultureInfo.InvariantCulture) + "/")).Visible = () => _settings.ApiOn;
            p.Button("Port", "Nur ändern, wenn ein anderes Programm denselben Port benutzt. Standard ist 8768.", "Ändern …", r => AskApiPort500(),
                () => _settings.ApiPort.ToString(CultureInfo.InvariantCulture)).Visible = () => _settings.ApiOn;
            p.Button("Firewall freigeben", "Damit Geräte im Heimnetz (z. B. Home Assistant) das Pult erreichen – nur fürs eigene Heimnetz. Windows fragt nach Admin-Rechten.", "Freigeben …",
                r => FixFirewall440()).Visible = () => _settings.ApiOn && _settings.ApiLanOn && Win32.IsWindows;
            p.Info("Zustand", () => ApiStatus500()).Visible = () => _settings.ApiOn;
        }
    }
}
