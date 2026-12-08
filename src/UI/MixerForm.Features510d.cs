using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.1 – Home Assistant per MQTT: Das Pult meldet sich selbst an (MQTT-Discovery) – jeder Kanal als Regler (dB) und
    /// Schalter (stumm), dazu Ausgang, Szene, DUCKING, was laeuft, „Nur per Taste“-Regeln und Rueckgaengig als Knoepfe.
    /// Und Companion: Werte (dB, MUTE, Szene …) als eigene Variablen an Companion schicken, damit Tasten sie anzeigen koennen.
    /// Beide zuerst aus. Das Mikrofon bleibt draussen.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private Mqtt510 _mqtt510;
        private string _mqttSig510, _mqttDiscSig510;
        private double _nextMqtt510, _nextMqttState510;
        private volatile bool _mqttFresh510;
        private readonly Dictionary<string, string> _mqttSent510 = new Dictionary<string, string>();
        private readonly HashSet<string> _mqttConfigs510 = new HashSet<string>();

        internal static string Slug510(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in (s ?? "").ToLowerInvariant())
            {
                switch (ch)
                {
                    case 'ä': sb.Append("ae"); continue;
                    case 'ö': sb.Append("oe"); continue;
                    case 'ü': sb.Append("ue"); continue;
                    case 'ß': sb.Append("ss"); continue;
                }
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) sb.Append(ch);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            string r = sb.ToString().Trim('_');
            return r.Length == 0 ? "x" : r.Length > 40 ? r.Substring(0, 40) : r;
        }

        private string MqttNode510 => "mischpult_" + Slug510(Environment.MachineName);
        private string MqttBase510 => "mischpult/" + Slug510(Environment.MachineName);

        // ================================================================ Verbindung

        private void TickMqtt510(double now)
        {
            if (now >= _nextMqtt510)
            {
                _nextMqtt510 = now + 1.0;
                SyncMqtt510();
            }
            var m = _mqtt510;
            if (m == null || !m.IsConnected) return;
            if (_mqttFresh510) { _mqttFresh510 = false; _mqttSent510.Clear(); _mqttDiscSig510 = null; m.Publish(MqttBase510 + "/status", "online"); m.Subscribe(MqttBase510 + "/#"); }
            if (now < _nextMqttState510) return;
            _nextMqttState510 = now + 0.3;
            PublishDiscovery510(m);
            foreach (var kv in MqttStates510())
            {
                if (_mqttSent510.TryGetValue(kv.Key, out string old) && old == kv.Value) continue;
                if (m.Publish(kv.Key, kv.Value)) _mqttSent510[kv.Key] = kv.Value;
            }
        }

        private void SyncMqtt510()
        {
            if (_demo && Environment.GetEnvironmentVariable("MISCHPULT_DEMO_MQTTHOST") is string dh && dh.Length > 0 && _settings.MqttHost != dh)   // nur Vorschau
            {
                _settings.MqttHost = dh;
                _settings.MqttUser = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_MQTTUSER");
                _settings.MqttPassEnc = ProtectPass(Environment.GetEnvironmentVariable("MISCHPULT_DEMO_MQTTPASS"));
            }
            if (_demo && Environment.GetEnvironmentVariable("MISCHPULT_DEMO_COMPPORT") is string cp && int.TryParse(cp, out int cpp)) _settings.CompanionPort = cpp;
            string host = string.IsNullOrWhiteSpace(_settings.MqttHost) ? null : _settings.MqttHost.Trim();
            int port = _settings.MqttPort > 0 && _settings.MqttPort < 65536 ? _settings.MqttPort : 1883;
            string sig = _settings.MqttOn && host != null ? host + "|" + port + "|" + _settings.MqttUser + "|" + _settings.MqttPassEnc : null;
            if (sig == _mqttSig510) return;
            StopMqtt510();
            _mqttSig510 = sig;
            if (sig == null) return;
            var m = new Mqtt510 { Host = host, Port = port, User = _settings.MqttUser, Pass = UnprotectPass(_settings.MqttPassEnc), ClientId = MqttNode510, WillTopic = MqttBase510 + "/status" };
            m.Connected += () => _mqttFresh510 = true;
            m.Message += OnMqtt510;
            m.Start();
            _mqtt510 = m;
        }

        private void StopMqtt510()
        {
            var m = _mqtt510;
            _mqtt510 = null;
            if (m == null) return;
            try { m.Publish(MqttBase510 + "/status", "offline"); } catch { }
            try { m.Dispose(); } catch { }
            _mqttSent510.Clear();
            _mqttConfigs510.Clear();
            _mqttDiscSig510 = null;
        }

        private string MqttStatus510()
        {
            if (!_settings.MqttOn) return "Aus.";
            if (string.IsNullOrWhiteSpace(_settings.MqttHost)) return "Bitte die Adresse des MQTT-Brokers eintragen (z. B. die von Home Assistant mit dem Mosquitto-Add-on).";
            var m = _mqtt510;
            if (m == null) return "Startet …";
            if (m.IsConnected) return "Verbunden seit " + m.ConnectedAt.ToString("HH:mm") + " – in Home Assistant unter Einstellungen → Geräte → MQTT erscheint „Mischpult " + Environment.MachineName + "“.";
            return m.Error != null ? "Nicht verbunden: " + m.Error + " Neuer Versuch alle 15 s." : "Verbindet …";
        }

        // ================================================================ Discovery (Home Assistant legt die Geraete selbst an)

        private string DeviceJson510() =>
            "{\"identifiers\":[" + J(MqttNode510) + "],\"name\":" + J("Mischpult " + Environment.MachineName) + ",\"manufacturer\":\"D3r_Jan\",\"model\":\"Mischpult\",\"sw_version\":" + J(Program.Version) + "}";

        /// <summary>Alle Geraete-Teile: Thema der Anmeldung -> Inhalt (JSON). Oeffentlich fuer die Tests.</summary>
        internal List<KeyValuePair<string, string>> Discovery510()
        {
            var l = new List<KeyValuePair<string, string>>();
            string node = MqttNode510, b = MqttBase510, dev = DeviceJson510();
            string avail = ",\"availability_topic\":" + J(b + "/status") + ",\"device\":" + dev;
            void Add(string comp, string id, string body) => l.Add(new KeyValuePair<string, string>("homeassistant/" + comp + "/" + node + "/" + id + "/config", "{" + body + ",\"unique_id\":" + J(node + "_" + id) + avail + "}"));
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                string id = "ch_" + Slug510(c.Id), t = b + "/ch/" + Slug510(c.Id);
                Add("number", id + "_vol", "\"name\":" + J(c.Name + " Lautstärke") + ",\"state_topic\":" + J(t + "/vol") + ",\"command_topic\":" + J(t + "/vol/set") +
                    ",\"min\":-60,\"max\":0,\"step\":0.5,\"unit_of_measurement\":\"dB\",\"mode\":\"slider\",\"icon\":\"mdi:volume-high\"");
                Add("switch", id + "_mute", "\"name\":" + J(c.Name + " stumm") + ",\"state_topic\":" + J(t + "/mute") + ",\"command_topic\":" + J(t + "/mute/set") + ",\"icon\":\"mdi:volume-off\"");
            }
            Add("number", "master_vol", "\"name\":\"Ausgang Lautstärke\",\"state_topic\":" + J(b + "/master/vol") + ",\"command_topic\":" + J(b + "/master/vol/set") + ",\"min\":0,\"max\":100,\"step\":1,\"unit_of_measurement\":\"%\",\"mode\":\"slider\",\"icon\":\"mdi:speaker\"");
            Add("switch", "master_mute", "\"name\":\"Ausgang stumm\",\"state_topic\":" + J(b + "/master/mute") + ",\"command_topic\":" + J(b + "/master/mute/set") + ",\"icon\":\"mdi:speaker-off\"");
            var scenes = _settings.Scenes.Where(x => x != null && !string.IsNullOrEmpty(x.Name)).Select(x => x.Name).Distinct().ToList();
            if (scenes.Count > 0)
                Add("select", "scene", "\"name\":\"Szene\",\"state_topic\":" + J(b + "/scene") + ",\"command_topic\":" + J(b + "/scene/set") + ",\"options\":[" + string.Join(",", scenes.Select(J)) + "],\"icon\":\"mdi:tune-variant\"");
            Add("switch", "duck", "\"name\":\"DUCKING\",\"state_topic\":" + J(b + "/duck") + ",\"command_topic\":" + J(b + "/duck/set") + ",\"icon\":\"mdi:account-voice\"");
            var dps = DuckPresetList530().Select(x => x.Value).ToList();   // 5.3: Ducking-Vorlage als Auswahl
            if (dps.Count > 0)
                Add("select", "duckpreset", "\"name\":\"Ducking-Vorlage\",\"state_topic\":" + J(b + "/duckpreset") + ",\"command_topic\":" + J(b + "/duckpreset/set") + ",\"options\":[" + string.Join(",", dps.Select(J)) + "],\"icon\":\"mdi:account-voice\"");
            if (_settings.ReplayOn) Add("button", "replay", "\"name\":\"Replay speichern\",\"command_topic\":" + J(b + "/replay/press") + ",\"icon\":\"mdi:replay\"");   // 5.3
            Add("sensor", "playing", "\"name\":\"Läuft gerade\",\"state_topic\":" + J(b + "/playing") + ",\"icon\":\"mdi:music\"");
            if (_settings.UndoOn) Add("button", "undo", "\"name\":\"Rückgängig\",\"command_topic\":" + J(b + "/undo/press") + ",\"icon\":\"mdi:undo\"");
            if (_settings.RulesOn && _settings.Rules != null)
                for (int i = 0; i < _settings.Rules.Count; i++)
                {
                    var r = _settings.Rules[i];
                    if (r?.Id == null || !r.Ready || r.When != Rule500.WManual) continue;
                    Add("button", "rule_" + Slug510(r.Id), "\"name\":" + J("Regel " + RuleLabel510(r, i)) + ",\"command_topic\":" + J(b + "/rule/" + Slug510(r.Id) + "/press") + ",\"icon\":\"mdi:play-box-outline\"");
                }
            return l;
        }

        private void PublishDiscovery510(Mqtt510 m)
        {
            var disc = Discovery510();
            string sig = string.Join("\n", disc.Select(x => x.Key + "=" + x.Value));
            if (sig == _mqttDiscSig510) return;
            _mqttDiscSig510 = sig;
            var now = new HashSet<string>(disc.Select(x => x.Key));
            foreach (var old in _mqttConfigs510.Where(x => !now.Contains(x)).ToList()) { m.Publish(old, ""); _mqttConfigs510.Remove(old); }   // geloeschte Kanaele abmelden
            foreach (var kv in disc) if (m.Publish(kv.Key, kv.Value)) _mqttConfigs510.Add(kv.Key);
        }

        private static string Num510(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>Aktuelle Werte: Thema -> Inhalt (nur Geaendertes wird geschickt).</summary>
        internal List<KeyValuePair<string, string>> MqttStates510()
        {
            var l = new List<KeyValuePair<string, string>>();
            string b = MqttBase510;
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                string t = b + "/ch/" + Slug510(c.Id);
                float db = FaderLaw.PosToDb(c.Fader);
                l.Add(new KeyValuePair<string, string>(t + "/vol", Num510(float.IsNegativeInfinity(db) || db < -60f ? -60f : Math.Min(0f, db))));
                l.Add(new KeyValuePair<string, string>(t + "/mute", c.Mute ? "ON" : "OFF"));
            }
            var d = DefaultDevice;
            if (d != null)
            {
                l.Add(new KeyValuePair<string, string>(b + "/master/vol", ((int)Math.Round(d.Volume * 100)).ToString(CultureInfo.InvariantCulture)));
                l.Add(new KeyValuePair<string, string>(b + "/master/mute", d.Mute ? "ON" : "OFF"));
            }
            var sc = _settings.Scenes.FirstOrDefault(x => x != null && x.Id == _sceneLit346);
            if (sc != null) l.Add(new KeyValuePair<string, string>(b + "/scene", sc.Name));
            l.Add(new KeyValuePair<string, string>(b + "/duck", _settings.DuckOn ? "ON" : "OFF"));
            var dpOn = DuckPresetList530().FirstOrDefault(x => DuckPresetActive530(x.Key));   // 5.3
            if (dpOn.Value != null) l.Add(new KeyValuePair<string, string>(b + "/duckpreset", dpOn.Value));
            var np = !_settings.NowPlayingOff ? _nowPlaying?.Current : null;
            string pl = np != null && (!string.IsNullOrEmpty(np.Title) || !string.IsNullOrEmpty(np.Artist)) ? string.Join(" – ", new[] { np.Artist, np.Title }.Where(x => !string.IsNullOrEmpty(x))) : "–";
            l.Add(new KeyValuePair<string, string>(b + "/playing", pl.Length > 240 ? pl.Substring(0, 240) : pl));
            return l;
        }

        // ================================================================ Befehle von Home Assistant

        private void OnMqtt510(string topic, string payload)
        {
            string b = MqttBase510 + "/";
            if (topic == null || !topic.StartsWith(b)) return;
            string rest = topic.Substring(b.Length);
            if (!rest.EndsWith("/set") && !rest.EndsWith("/press")) return;   // eigene Zustaende ignorieren
            try { BeginInvoke(new Action(() => MqttCommand510(rest, (payload ?? "").Trim()))); } catch { }
        }

        internal void MqttCommand510(string rest, string payload)
        {
            if (!_settings.MqttOn || PultLockedNow) return;
            var p = rest.Split('/');
            NoteSrc500("Home Assistant");
            bool on = payload.Equals("ON", StringComparison.OrdinalIgnoreCase) || payload == "1" || payload.Equals("true", StringComparison.OrdinalIgnoreCase);
            if (p.Length == 4 && p[0] == "ch")
            {
                var c = _settings.Channels.FirstOrDefault(x => !x.Hidden && Slug510(x.Id) == p[1]);
                if (c == null) return;
                if (p[2] == "vol" && float.TryParse(payload, NumberStyles.Float, CultureInfo.InvariantCulture, out float db) && !float.IsNaN(db))
                    MiniSetLevel("ch:" + c.Id, db <= -60f ? 0f : FaderLaw.DbToPos(Math.Min(0f, db)));
                else if (p[2] == "mute" && c.Mute != on) MiniToggleMute("ch:" + c.Id);
            }
            else if (p.Length == 3 && p[0] == "master")
            {
                var d = DefaultDevice;
                if (d == null) return;
                if (p[1] == "vol" && float.TryParse(payload, NumberStyles.Float, CultureInfo.InvariantCulture, out float pc) && !float.IsNaN(pc)) SetDeviceVol500(d, Math.Max(0f, Math.Min(1f, pc / 100f)));
                else if (p[1] == "mute" && d.Mute != on) { d.Mute = on; Backend.SetDeviceMute(d.Id, on); _master?.InvalidateChrome(); }
            }
            else if (p.Length == 2 && p[0] == "scene")
            {
                var sc = _settings.Scenes.FirstOrDefault(x => x != null && x.Name == payload);
                if (sc != null) ApplyScene(sc, "Szene (Home Assistant)");
            }
            else if (p.Length == 2 && p[0] == "duck") { if (_settings.DuckOn != on) ToggleDuck(true); }
            else if (p.Length == 2 && p[0] == "duckpreset")   // 5.3: Name aus der Auswahl
            {
                var hit = DuckPresetList530().FirstOrDefault(x => x.Value == payload);
                if (hit.Key != null) ApplyDuckByName530(hit.Key);
            }
            else if (p.Length == 2 && p[0] == "replay") SaveReplay530(null);   // 5.3
            else if (p.Length == 2 && p[0] == "undo") { if (_settings.UndoOn) Undo500(); }
            else if (p.Length == 3 && p[0] == "rule")
            {
                var r = _settings.Rules?.FirstOrDefault(x => x?.Id != null && Slug510(x.Id) == p[1]);
                if (r != null) RunRule510(r);
            }
            _nextMqttState510 = 0;
        }

        // ================================================================ Companion: Werte als Variablen schicken

        private readonly Dictionary<string, string> _compSent510 = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _compQueue510 = new Dictionary<string, string>();
        private readonly AutoResetEvent _compWake510 = new AutoResetEvent(false);
        private Thread _compThread510;
        private double _nextComp510, _compAll510;
        private volatile string _compErr510;
        private DateTime _compOkAt510;
        private volatile bool _compStop510;

        /// <summary>Variablen fuer Companion: Name -> Wert (z. B. mp_musik_db = -18.0, mp_musik_mute = 1).</summary>
        internal List<KeyValuePair<string, string>> CompanionVars510()
        {
            var l = new List<KeyValuePair<string, string>>();
            var used = new HashSet<string>();
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                string n = "mp_" + Slug510(c.Name);
                if (!used.Add(n)) n += "_" + Slug510(c.Id).Substring(0, Math.Min(4, Slug510(c.Id).Length));
                float db = FaderLaw.PosToDb(c.Fader);
                l.Add(new KeyValuePair<string, string>(n + "_db", float.IsNegativeInfinity(db) || db < -60f ? "-inf" : Math.Min(0f, db).ToString("0.0", CultureInfo.InvariantCulture)));
                l.Add(new KeyValuePair<string, string>(n + "_mute", c.Mute ? "1" : "0"));
            }
            var d = DefaultDevice;
            if (d != null)
            {
                l.Add(new KeyValuePair<string, string>("mp_master", ((int)Math.Round(d.Volume * 100)).ToString(CultureInfo.InvariantCulture)));
                l.Add(new KeyValuePair<string, string>("mp_master_mute", d.Mute ? "1" : "0"));
            }
            l.Add(new KeyValuePair<string, string>("mp_scene", _settings.Scenes.FirstOrDefault(x => x != null && x.Id == _sceneLit346)?.Name ?? ""));
            l.Add(new KeyValuePair<string, string>("mp_duck", _settings.DuckOn ? "1" : "0"));
            var ch = _settings.Channels.Where(x => !x.Hidden).ToList();
            l.Add(new KeyValuePair<string, string>("mp_muteall", ch.Count > 0 && ch.All(x => x.Mute) ? "1" : "0"));
            l.Add(new KeyValuePair<string, string>("mp_rec", _recWriter != null ? "1" : "0"));
            var np = !_settings.NowPlayingOff ? _nowPlaying?.Current : null;
            l.Add(new KeyValuePair<string, string>("mp_playing", np != null ? string.Join(" – ", new[] { np.Artist, np.Title }.Where(x => !string.IsNullOrEmpty(x))) : ""));
            if (_settings.AbOn) l.Add(new KeyValuePair<string, string>("mp_ab", _abCur510 == 0 ? "A" : _abCur510 == 1 ? "B" : ""));
            return l;
        }

        private void TickCompanion510(double now)
        {
            if (!_settings.CompanionOn) { if (_compThread510 != null) StopCompanion510(); return; }
            if (now < _nextComp510) return;
            _nextComp510 = now + 0.25;
            if (_compThread510 == null)
            {
                _compStop510 = false;
                _compThread510 = new Thread(CompanionWorker510) { IsBackground = true, Name = "Mischpult-Companion" };
                _compThread510.Start();
            }
            bool all = now >= _compAll510;   // jede Minute alles einmal (falls Companion neu gestartet wurde)
            if (all) _compAll510 = now + 60.0;
            bool any = false;
            lock (_compQueue510)
                foreach (var kv in CompanionVars510())
                {
                    if (!all && _compSent510.TryGetValue(kv.Key, out string old) && old == kv.Value) continue;
                    _compSent510[kv.Key] = kv.Value;
                    _compQueue510[kv.Key] = kv.Value;
                    any = true;
                }
            if (any) _compWake510.Set();
        }

        private void StopCompanion510()
        {
            _compStop510 = true;
            _compWake510.Set();
            _compThread510 = null;
            lock (_compQueue510) { _compQueue510.Clear(); _compSent510.Clear(); }
        }

        private void CompanionWorker510()
        {
            while (!_compStop510)
            {
                _compWake510.WaitOne(2000);
                if (_compStop510) return;
                List<KeyValuePair<string, string>> job;
                lock (_compQueue510) { job = _compQueue510.ToList(); _compQueue510.Clear(); }
                string host = string.IsNullOrWhiteSpace(_settings.CompanionHost) ? "127.0.0.1" : _settings.CompanionHost.Trim();
                int port = _settings.CompanionPort > 0 && _settings.CompanionPort < 65536 ? _settings.CompanionPort : 8000;
                foreach (var kv in job)
                {
                    if (_compStop510) return;
                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create("http://" + host + ":" + port.ToString(CultureInfo.InvariantCulture) + "/api/custom-variable/" + Uri.EscapeDataString(kv.Key) + "/value?value=" + Uri.EscapeDataString(kv.Value));
                        req.Method = "POST";
                        req.Timeout = 1500;
                        req.ContentLength = 0;
                        req.Proxy = null;
                        using (var resp = (HttpWebResponse)req.GetResponse()) { }
                        _compErr510 = null;
                        _compOkAt510 = DateTime.Now;
                    }
                    catch (WebException ex) when (ex.Response is HttpWebResponse hr && (int)hr.StatusCode == 404)
                    {
                        _compErr510 = "Companion kennt die Variable „" + kv.Key + "“ noch nicht – unter Variables → Custom Variables anlegen.";
                        _compOkAt510 = DateTime.Now;
                    }
                    catch (Exception ex)
                    {
                        _compErr510 = "Companion antwortet nicht (" + host + ":" + port + "): " + ex.Message;
                        lock (_compQueue510) foreach (var x in job) if (!_compQueue510.ContainsKey(x.Key)) _compQueue510[x.Key] = x.Value;   // spaeter nochmal
                        for (int i = 0; i < 50 && !_compStop510; i++) Thread.Sleep(100);
                        break;
                    }
                }
            }
        }

        private string CompanionStatus510()
        {
            if (!_settings.CompanionOn) return "Aus.";
            if (_compErr510 != null) return _compErr510;
            return _compOkAt510 == default(DateTime) ? "Schickt gleich die ersten Werte …" : "Läuft – zuletzt " + _compOkAt510.ToString("HH:mm:ss") + " geschickt.";
        }

        // ================================================================ Einstellungen

        private void AddSmartHome510(SPage p)
        {
            p.Section("Home Assistant und Companion (5.1)");
            p.Toggle("Home Assistant (MQTT)", "Das Mischpult meldet sich per MQTT selbst bei Home Assistant an – ohne YAML: jeder Kanal als Regler (dB) und Schalter (stumm), dazu Ausgang, Szene, DUCKING, „Läuft gerade“ und Knöpfe für Rückgängig und „Nur per Taste“-Regeln. " +
                    "Braucht einen MQTT-Broker, z. B. das Mosquitto-Add-on in Home Assistant. Das Mikrofon bleibt draußen.",
                () => _settings.MqttOn, v => { _settings.MqttOn = v; _nextMqtt510 = 0; ScheduleSave(); });
            p.Button("MQTT-Broker", "Adresse von Home Assistant bzw. dem Broker im Heimnetz, z. B. 192.168.178.30 (Port 1883 ist Standard, sonst Adresse:Port).", "Ändern …", r =>
            {
                string cur = (_settings.MqttHost ?? "") + (_settings.MqttPort > 0 && _settings.MqttPort != 1883 ? ":" + _settings.MqttPort : "");
                using (var d = new InputDialog("Home Assistant", "Adresse des MQTT-Brokers (z. B. 192.168.178.30):", cur, 80))
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    string v = d.Value.Trim();
                    int port = 1883, c = v.LastIndexOf(':');
                    if (c > 0 && int.TryParse(v.Substring(c + 1), out int pp) && pp > 0 && pp < 65536) { port = pp; v = v.Substring(0, c); }
                    _settings.MqttHost = v; _settings.MqttPort = port; _nextMqtt510 = 0; ScheduleSave();
                }
            }, () => string.IsNullOrWhiteSpace(_settings.MqttHost) ? "nicht eingetragen" : _settings.MqttHost + ":" + (_settings.MqttPort > 0 ? _settings.MqttPort : 1883)).Visible = () => _settings.MqttOn;
            p.Button("Benutzer und Passwort", "Für den Broker (beim Mosquitto-Add-on: ein Home-Assistant-Benutzer). Das Passwort wird verschlüsselt gespeichert.", "Ändern …", r =>
            {
                using (var d = new InputDialog("Home Assistant", "MQTT-Benutzername:", _settings.MqttUser ?? "", 60))
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    _settings.MqttUser = d.Value.Trim();
                }
                using (var d = new InputDialog("Home Assistant", "MQTT-Passwort:", "", 120, true))
                {
                    if (d.ShowDialog(this) == DialogResult.OK) _settings.MqttPassEnc = ProtectPass(d.Value);
                }
                _nextMqtt510 = 0; ScheduleSave();
            }, () => string.IsNullOrEmpty(_settings.MqttUser) ? "ohne Anmeldung" : _settings.MqttUser).Visible = () => _settings.MqttOn;
            p.Info("Zustand", () => MqttStatus510()).Visible = () => _settings.MqttOn;
            p.Toggle("Companion: Werte schicken", "Schickt Lautstärke, MUTE, Szene, DUCKING, Aufnahme und was läuft als eigene Variablen an Bitfocus Companion (z. B. $(custom:mp_musik_db), $(custom:mp_musik_mute)) – so zeigen Companion-Tasten den Zustand an. " +
                    "In Companion die Variablen unter Variables → Custom Variables anlegen (Namen: „Namen kopieren“).",
                () => _settings.CompanionOn, v => { _settings.CompanionOn = v; _compAll510 = 0; ScheduleSave(); });
            p.Button("Companion-Adresse", "Wo Companion läuft – meist auf diesem PC (127.0.0.1, Port 8000).", "Ändern …", r =>
            {
                string cur = (_settings.CompanionHost ?? "127.0.0.1") + ":" + (_settings.CompanionPort > 0 ? _settings.CompanionPort : 8000);
                using (var d = new InputDialog("Companion", "Adresse und Port von Companion (z. B. 127.0.0.1:8000):", cur, 80))
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    string v = d.Value.Trim();
                    int port = 8000, c = v.LastIndexOf(':');
                    if (c > 0 && int.TryParse(v.Substring(c + 1), out int pp) && pp > 0 && pp < 65536) { port = pp; v = v.Substring(0, c); }
                    _settings.CompanionHost = v; _settings.CompanionPort = port; _compAll510 = 0; ScheduleSave();
                }
            }, () => (_settings.CompanionHost ?? "127.0.0.1") + ":" + (_settings.CompanionPort > 0 ? _settings.CompanionPort : 8000)).Visible = () => _settings.CompanionOn;
            p.Button("Variablen-Namen", "Alle Namen, die das Mischpult schickt – zum Anlegen in Companion.", "Namen kopieren", r =>
            {
                try { Clipboard.SetText(string.Join(Environment.NewLine, CompanionVars510().Select(x => x.Key))); ShowOsd("Companion", "Namen kopiert", -1, Theme.Accent); } catch { }
            }, () => CompanionVars510().Count + " Variablen").Visible = () => _settings.CompanionOn;
            p.Info("Zustand Companion", () => CompanionStatus510()).Visible = () => _settings.CompanionOn;
        }
    }
}
