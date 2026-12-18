using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mischpult.Native
{
    /// <summary>
    /// 5.4: Verbindung zu ZGDeck (Steuer-Programm fuer das Yamaha ZG01) ueber dessen lokale Schnittstelle
    /// ws://127.0.0.1:47812. Liest Mute, Ausgang, Lautstaerken und Pegel des Monitor-Mix und stellt sie ein.
    /// Laeuft im Hintergrund und verbindet sich von selbst neu.
    /// </summary>
    internal sealed class ZgDeckClient : IDisposable
    {
        public int Port = 47812;
        public volatile bool Connected;          // ZGDeck erreichbar
        public volatile bool Device;             // ZG01 an ZGDeck angeschlossen
        public volatile string DeviceName, Status = "nicht verbunden";
        public volatile bool MuteKey;            // Mute-Taste am ZG01
        public volatile bool Muted;              // Taste ODER Mic-Regler ganz unten (wie ZGDeck es sieht)
        public volatile bool FaderDown;
        public volatile bool Speaker;            // Lautsprecher statt Kopfhoerer
        /// <summary>Werte 0..127: Kopfhoerer, Lautsprecher, Selbst-Hoeren, Voice, Game.</summary>
        public volatile int Hp = -1, Sp = -1, Self = -1, Voice = -1, Game = -1;
        /// <summary>Pegel in dB (L/R) – Selbst-Hoeren, Voice, Game, Mikrofon-Eingang.</summary>
        public readonly float[] SelfDb = { -127f, -127f }, VoiceDb = { -127f, -127f }, GameDb = { -127f, -127f };
        public volatile float MicInDb = -127f;
        /// <summary>5.7: Mikro nach Gate/Kompressor/Effekten (was rausgeht).</summary>
        public volatile float MicOutDb = -127f;

        // ---- 5.7: Szenen, Effekte und Stream-Mix
        /// <summary>Belegte Szenen-Plaetze in ZGDeck ("1".."16"), aktive Szene ("" = keine), Bank in ZGDeck (0..3 = A..D).</summary>
        public volatile string[] Scenes = new string[0];
        public volatile string ActiveScene = "";
        public volatile int SceneBank = -1;
        /// <summary>Aktiver Effekt aus der ZGDeck-Bibliothek ("" = keiner).</summary>
        public volatile string Fx = "";
        /// <summary>Stimm-Effekte direkt im ZG01: Verwandler, Radio/Tremolo, Hall – und Hall-Anteil 1..127 (−1 = unbekannt).</summary>
        public volatile bool VcOn, VfxOn, RevOn;
        public volatile int RevWet = -1;
        public volatile bool HasVoiceFx;   // ZGDeck kennt voiceFx (ab 0.19.1)
        /// <summary>Im Stream stumm (Mikro, Voice, Game) und Stream-Anteile 0..127.</summary>
        public volatile bool StrmMicMute, StrmVoiceMute, StrmGameMute;
        public volatile int StrmMic = -1, StrmVoice = -1, StrmGame = -1;
        /// <summary>Effekt-Bibliothek: Kategorie → Namen.</summary>
        public volatile List<KeyValuePair<string, string[]>> FxLibrary = new List<KeyValuePair<string, string[]>>();
        /// <summary>Zaehlt bei jeder Zustands-Nachricht hoch (fuer „neu zeichnen?“).</summary>
        public int StateSerial;
        public DateTime MetersAt = DateTime.MinValue;

        // ---- 5.8.1: Pegel lueckenlos – hoechste Spitze aller Nachrichten seit dem letzten Bild (wie bei den Windows-Pegeln)
        private readonly object _acc581 = new object();
        private readonly float[] _aSelf = { -127f, -127f }, _aVoice = { -127f, -127f }, _aGame = { -127f, -127f };
        private float _aMicOut = -127f;
        private bool _aNew;
        /// <summary>Pegel fuer das aktuelle Bild (aus Take581) – die Zuege lesen nur diese.</summary>
        public readonly float[] FrameSelf = { -127f, -127f }, FrameVoice = { -127f, -127f }, FrameGame = { -127f, -127f };
        public float FrameMicOut = -127f;
        /// <summary>5.9.2: was die Zuege zeigen – wie Frame*, oder (ZG01-Pegel sofort) hoeher, wenn der Windows-Pegel
        /// desselben Kanals schon da ist. Setzt das Pult jedes Bild.</summary>
        public readonly float[] ShowSelf = { -127f, -127f }, ShowVoice = { -127f, -127f }, ShowGame = { -127f, -127f };
        /// <summary>Zaehlt jede Pegel-Nachricht (Bild-Statistik: wie oft ZGDeck Pegel schickt).</summary>
        public int MeterMsgs581;

        // ---- 5.8.3: weiche ZG01-Pegel – jede Messung mit Zeit merken und in jedem Bild den passenden Zwischenwert zeigen.
        // ZGDeck (ab 0.19.2) schickt jede Messung des ZG01 sofort mit Messzeit („raw“); aeltere ZGDeck-Versionen schicken
        // 30x pro Sekunde – dann zaehlt die Ankunftszeit. Die Anzeige laeuft dafuer ein paar Millisekunden hinterher
        // (so viel, wie zwischen zwei Messungen liegt plus wie unregelmaessig sie kommen).
        private struct Sample583 { public double T; public float S0, S1, V0, V1, G0, G1, Mo; }
        private readonly Sample583[] _ring583 = new Sample583[96];
        private int _head583, _count583;   // _head583 = aeltester Eintrag
        private readonly System.Diagnostics.Stopwatch _clock583 = System.Diagnostics.Stopwatch.StartNew();
        private double _offMin583 = double.NaN, _lastRawT583 = double.NaN, _iv583 = 33, _late583;
        /// <summary>Weiche Zwischenwerte an (OPTIONEN → Fenster &amp; Verbindungen → „ZG01-Pegel weich“).</summary>
        public static volatile bool Smooth583 = true;
        /// <summary>ZGDeck schickt Messzeiten (ab 0.19.2).</summary>
        public volatile bool HasTime583;
        /// <summary>So weit liegt die Anzeige hinter „jetzt“ (ms), und der Abstand zwischen zwei Messungen (ms).</summary>
        public double Delay583 => Math.Min(250, Math.Max(12, _iv583 + _late583 + 4));
        public double Interval583 => _iv583;

        private void AddSample583(double tMsg)
        {
            double arr = _clock583.Elapsed.TotalMilliseconds;
            double t;
            if (!double.IsNaN(tMsg))
            {
                HasTime583 = true;
                double off = arr - tMsg;
                // ZGDeck neu gestartet (Uhr springt) oder erster Wert: neu anfangen
                if (double.IsNaN(_offMin583) || Math.Abs(off - _offMin583) > 3000 || (!double.IsNaN(_lastRawT583) && tMsg < _lastRawT583 - 1000))
                { _offMin583 = off; _late583 = 0; _count583 = 0; }
                else _offMin583 = Math.Min(off, _offMin583 + 0.02);   // kleinster Abstand = schnellste Ankunft (folgt langsam, falls die Uhren auseinanderlaufen)
                _lastRawT583 = tMsg;
                t = tMsg + _offMin583;
                _late583 = Math.Max(arr - t, _late583 * 0.998);       // wie spaet Messungen hoechstens ankommen (vergisst langsam)
            }
            else { HasTime583 = false; t = arr; _offMin583 = double.NaN; _late583 *= 0.99; }
            if (_count583 > 0)
            {
                double last = _ring583[(_head583 + _count583 - 1) % _ring583.Length].T;
                double d = t - last;
                if (d <= 0.05) t = last + 0.05;                                   // gleiche Zeit: knapp dahinter
                else if (d < 300) _iv583 += (Math.Min(d, 150) - _iv583) * 0.06;   // Abstand der Messungen (gleitend)
            }
            if (_count583 == _ring583.Length) { _head583 = (_head583 + 1) % _ring583.Length; _count583--; }
            _ring583[(_head583 + _count583) % _ring583.Length] = new Sample583
            {
                T = t, S0 = SelfDb[0], S1 = SelfDb[1], V0 = VoiceDb[0], V1 = VoiceDb[1], G0 = GameDb[0], G1 = GameDb[1], Mo = MicOutDb,
            };
            _count583++;
        }

        /// <summary>Zwischenwert fuer jetzt minus Verzoegerung in die Frame-Werte. false = (noch) nichts da.</summary>
        private bool Interp583()
        {
            if (_count583 == 0) return false;
            double rt = _clock583.Elapsed.TotalMilliseconds - Delay583;
            int n = _ring583.Length;
            // neueste Messung, die nicht nach rt liegt
            int ia = -1;
            for (int k = _count583 - 1; k >= 0; k--) if (_ring583[(_head583 + k) % n].T <= rt) { ia = k; break; }
            if (ia < 0) { Set583(_ring583[_head583], _ring583[_head583], 0f); return true; }   // alles neuer: aelteste zeigen
            // Aelteres als a wird nicht mehr gebraucht
            if (ia > 0) { _head583 = (_head583 + ia) % n; _count583 -= ia; ia = 0; }
            var a = _ring583[_head583];
            if (_count583 == 1)
            {
                // nichts Neueres da: kurz halten, bei laengerer Luecke abklingen lassen
                if (rt - a.T > 150) { var z = a; z.S0 = z.S1 = z.V0 = z.V1 = z.G0 = z.G1 = z.Mo = -127f; Set583(z, z, 0f); }
                else Set583(a, a, 0f);
                return true;
            }
            var b = _ring583[(_head583 + 1) % n];
            float f = (float)Math.Max(0, Math.Min(1, (rt - a.T) / Math.Max(0.05, b.T - a.T)));
            Set583(a, b, f);
            return true;
        }

        private static float L583(float x, float y, float f) => x + (y - x) * f;
        private void Set583(Sample583 a, Sample583 b, float f)
        {
            FrameSelf[0] = L583(a.S0, b.S0, f); FrameSelf[1] = L583(a.S1, b.S1, f);
            FrameVoice[0] = L583(a.V0, b.V0, f); FrameVoice[1] = L583(a.V1, b.V1, f);
            FrameGame[0] = L583(a.G0, b.G0, f); FrameGame[1] = L583(a.G1, b.G1, f);
            FrameMicOut = L583(a.Mo, b.Mo, f);
        }

        /// <summary>Einmal pro Bild: Pegel fuer die Zuege uebernehmen. 5.8.3: weich = Zwischenwert zur passenden Zeit;
        /// sonst seamless = hoechste Spitze seit dem letzten Bild, oder wie bis 5.8 der zuletzt gekommene Wert.</summary>
        public void Take581(bool seamless)
        {
            if (Smooth583)
                lock (_acc581)
                    if (Interp583()) { _aNew = false; return; }
            if (!seamless)
            {
                Copy581(SelfDb, FrameSelf); Copy581(VoiceDb, FrameVoice); Copy581(GameDb, FrameGame);
                FrameMicOut = MicOutDb;
                return;
            }
            lock (_acc581)
            {
                if (!_aNew) return;
                Copy581(_aSelf, FrameSelf); Copy581(_aVoice, FrameVoice); Copy581(_aGame, FrameGame);
                FrameMicOut = _aMicOut;
                _aNew = false;
            }
        }

        private static void Copy581(float[] a, float[] b) { b[0] = a[0]; b[1] = a[1]; }
        private static void Max581(float[] into, float[] v, bool first) { into[0] = first ? v[0] : Math.Max(into[0], v[0]); into[1] = first ? v[1] : Math.Max(into[1], v[1]); }
        /// <summary>Zustand hat sich geaendert – aus einem Hintergrund-Thread.</summary>
        public event Action Changed;

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private Task _loop;
        private readonly SemaphoreSlim _send = new SemaphoreSlim(1, 1);

        public bool Running => _loop != null;

        public void Start()
        {
            if (_loop != null) return;
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            _loop = Task.Run(() => Run(ct));
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _ws?.Abort(); } catch { }
            _loop = null;
            Connected = false; Device = false;
            Status = "nicht verbunden";
            try { Changed?.Invoke(); } catch { }
        }

        private async Task Run(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try { await ConnectOnce(ct).ConfigureAwait(false); }
                catch (Exception ex) { if (!ct.IsCancellationRequested) Status = Short(ex); }
                Connected = false; Device = false;
                try { Changed?.Invoke(); } catch { }
                try { await Task.Delay(3000, ct).ConfigureAwait(false); } catch { break; }
            }
        }

        private static string Short(Exception ex)
        {
            var e = ex.InnerException ?? ex;
            if (e is System.Net.Sockets.SocketException) return "ZGDeck läuft nicht (oder die Schnittstelle ist aus)";
            string m = e.Message ?? e.GetType().Name;
            if (m.IndexOf("refused", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("verweigert", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Unable to connect", StringComparison.OrdinalIgnoreCase) >= 0)
                return "ZGDeck läuft nicht (oder die Schnittstelle ist aus)";
            return m.Length > 70 ? m.Substring(0, 70) + "…" : m;
        }

        private async Task ConnectOnce(CancellationToken ct)
        {
            try { _ws?.Dispose(); } catch { }
            _ws = new ClientWebSocket();
            Status = "verbinde …";
            await _ws.ConnectAsync(new Uri("ws://127.0.0.1:" + Port + "/"), ct).ConfigureAwait(false);
            Connected = true;
            Status = "verbunden";
            SendJson(new Dictionary<string, object> { ["type"] = "hello", ["name"] = "Mischpult" });
            lock (_acc581) { _count583 = 0; _offMin583 = double.NaN; _lastRawT583 = double.NaN; _late583 = 0; }   // 5.8.3: neu verbunden
            Subscribe583();
            try { Changed?.Invoke(); } catch { }
            var buf = new byte[65536];
            var sb = new StringBuilder();
            while (_ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                sb.Clear();
                WebSocketReceiveResult r;
                do
                {
                    r = await _ws.ReceiveAsync(new ArraySegment<byte>(buf), ct).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) { Status = "ZGDeck wurde beendet"; return; }
                    sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                } while (!r.EndOfMessage);
                try { Handle(sb.ToString()); } catch { }
            }
        }

        private static double Num(Dictionary<string, object> d, string k, double def) => d != null && d.TryGetValue(k, out var v) && v is double x ? x : def;

        private static void Pair(Dictionary<string, object> d, string k, float[] into)
        {
            if (d == null || !d.TryGetValue(k, out var v)) return;
            var l = v as List<object>;
            if (l == null || l.Count == 0) return;
            into[0] = l[0] is double a ? (float)a : -127f;
            into[1] = l.Count > 1 && l[1] is double b ? (float)b : into[0];
        }

        private void Handle(string json)
        {
            var o = MiniJson.Obj(MiniJson.Parse(json));
            if (o == null) return;
            switch (MiniJson.S(o, "type"))
            {
                case "state":
                {
                    Device = MiniJson.B(o, "connected");
                    DeviceName = MiniJson.S(o, "device");
                    MuteKey = MiniJson.B(o, "mute");
                    Muted = o.ContainsKey("muted") ? MiniJson.B(o, "muted") : MuteKey;
                    FaderDown = MiniJson.B(o, "faderDown");
                    Speaker = MiniJson.S(o, "output") == "speaker";
                    var lv = MiniJson.Obj(o.TryGetValue("levels", out var x) ? x : null);
                    var mon = MiniJson.Obj(lv != null && lv.TryGetValue("monitor", out var y) ? y : null);
                    if (mon != null)
                    {
                        Hp = (int)Num(mon, "hp", -1); Sp = (int)Num(mon, "sp", -1); Self = (int)Num(mon, "mic", -1);
                        Voice = (int)Num(mon, "voice", -1); Game = (int)Num(mon, "game", -1);
                    }
                    // 5.7: Szenen, Effekte, Stimm-Effekte, Stream
                    if (o.TryGetValue("scenes", out var sc) && sc is List<object> sl)
                    {
                        var list = new List<string>();
                        foreach (var e in sl) { if (e is string t) list.Add(t); else if (e is double d) list.Add(((int)d).ToString(System.Globalization.CultureInfo.InvariantCulture)); }
                        Scenes = list.ToArray();
                    }
                    ActiveScene = o.TryGetValue("activeScene", out var asv) ? (asv is string ast ? ast : asv is double asd ? ((int)asd).ToString(System.Globalization.CultureInfo.InvariantCulture) : "") : "";
                    if (o.ContainsKey("sceneBank")) SceneBank = Math.Max(0, Math.Min(3, (int)Num(o, "sceneBank", 0)));
                    Fx = MiniJson.S(o, "fx") ?? "";
                    var vf = MiniJson.Obj(o.TryGetValue("voiceFx", out var vfx) ? vfx : null);
                    if (vf != null)
                    {
                        HasVoiceFx = true;
                        VcOn = MiniJson.B(vf, "changer"); VfxOn = MiniJson.B(vf, "fx"); RevOn = MiniJson.B(vf, "reverb");
                        RevWet = (int)Num(vf, "wet", -1);
                    }
                    var mu = MiniJson.Obj(o.TryGetValue("mutes", out var mux) ? mux : null);
                    if (mu != null) { StrmMicMute = MiniJson.B(mu, "mic"); StrmVoiceMute = MiniJson.B(mu, "voice"); StrmGameMute = MiniJson.B(mu, "game"); }
                    var st = MiniJson.Obj(lv != null && lv.TryGetValue("stream", out var stx) ? stx : null);
                    if (st != null) { StrmMic = (int)Num(st, "mic", -1); StrmVoice = (int)Num(st, "voice", -1); StrmGame = (int)Num(st, "game", -1); }
                    var lib = MiniJson.Obj(o.TryGetValue("library", out var lb) ? lb : null);
                    if (lib != null && lib.TryGetValue("fx", out var fxl) && fxl is List<object> cats)
                    {
                        var res = new List<KeyValuePair<string, string[]>>();
                        foreach (var c in cats)
                        {
                            if (!(c is List<object> pair) || pair.Count < 2 || !(pair[0] is string cat) || !(pair[1] is List<object> items)) continue;
                            var names = new List<string>();
                            foreach (var it in items) if (it is string nm && nm.Length > 0) names.Add(nm);
                            if (names.Count > 0) res.Add(new KeyValuePair<string, string[]>(cat, names.ToArray()));
                        }
                        FxLibrary = res;
                    }
                    Interlocked.Increment(ref StateSerial);
                    Status = Device ? "verbunden" + (string.IsNullOrEmpty(DeviceName) ? "" : " · " + DeviceName) : "verbunden – ZG01 nicht angeschlossen";
                    try { Changed?.Invoke(); } catch { }
                    break;
                }
                case "meters":
                {
                    MicInDb = (float)Num(o, "micIn", -127);
                    MicOutDb = (float)Num(o, "micOut", -127);
                    var mon = MiniJson.Obj(o.TryGetValue("mon", out var x) ? x : null);
                    if (mon != null) { Pair(mon, "self", SelfDb); Pair(mon, "voice", VoiceDb); Pair(mon, "game", GameDb); }
                    else { SelfDb[0] = SelfDb[1] = (float)Num(o, "micOut", -127); }
                    MetersAt = DateTime.UtcNow;
                    lock (_acc581)
                    {
                        AddSample583(o.ContainsKey("t") ? Num(o, "t", double.NaN) : double.NaN);   // 5.8.3
                        bool first = !_aNew;
                        Max581(_aSelf, SelfDb, first); Max581(_aVoice, VoiceDb, first); Max581(_aGame, GameDb, first);
                        _aMicOut = first ? MicOutDb : Math.Max(_aMicOut, MicOutDb);
                        _aNew = true;
                    }
                    Interlocked.Increment(ref MeterMsgs581);
                    break;
                }
            }
        }

        /// <summary>5.8.3: Pegel bestellen – weich = jede Messung roh mit Zeit (ZGDeck ab 0.19.2, aeltere schicken wie bisher).</summary>
        public void Subscribe583() => SendJson(new Dictionary<string, object> { ["type"] = "subscribe", ["meters"] = true, ["raw"] = Smooth583 });

        // ---------------------------------------------------------------- Befehle
        /// <summary>Wert 0..127 setzen (Name wie in ZGDeck, z. B. mon_hp_vol).</summary>
        public void Set(string name, int value) => SendJson(new Dictionary<string, object> { ["type"] = "set", ["name"] = name, ["value"] = Math.Max(0, Math.Min(127, value)) });
        public void ToggleMute() => SendJson(new Dictionary<string, object> { ["type"] = "mute" });
        public void SetOutput(bool speaker) => SendJson(new Dictionary<string, object> { ["type"] = "output", ["value"] = speaker ? "speaker" : "headphone" });
        /// <summary>5.7: Szene 1..16 aus ZGDeck laden.</summary>
        public void Scene(string slot) => SendJson(new Dictionary<string, object> { ["type"] = "scene", ["slot"] = slot });
        /// <summary>5.7: Effekt aus der ZGDeck-Bibliothek laden ("Aus" = alle Stimm-Effekte aus).</summary>
        public void ApplyFx(string name) => SendJson(new Dictionary<string, object> { ["type"] = "fx", ["name"] = name });
        /// <summary>5.7: Schalter (0/1) umschalten, z. B. vic_rev_on oder strm_mic_mute.</summary>
        public void Toggle(string name) => SendJson(new Dictionary<string, object> { ["type"] = "toggle", ["name"] = name });
        /// <summary>5.7: Schalter direkt setzen.</summary>
        public void SetSwitch(string name, bool on) => SendJson(new Dictionary<string, object> { ["type"] = "set", ["name"] = name, ["value"] = on ? 1 : 0 });

        private async void SendJson(object o)
        {
            var ws = _ws;
            if (ws == null || ws.State != WebSocketState.Open) return;
            var bytes = Encoding.UTF8.GetBytes(MiniJson.Write(o));
            try
            {
                await _send.WaitAsync().ConfigureAwait(false);
                try { await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false); }
                finally { _send.Release(); }
            }
            catch { }
        }

        public void Dispose() { Stop(); try { _ws?.Dispose(); } catch { } }
    }
}
