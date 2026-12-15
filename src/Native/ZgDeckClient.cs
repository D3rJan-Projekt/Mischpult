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
        public DateTime MetersAt = DateTime.MinValue;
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
            SendJson(new Dictionary<string, object> { ["type"] = "subscribe", ["meters"] = true });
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
                    Status = Device ? "verbunden" + (string.IsNullOrEmpty(DeviceName) ? "" : " · " + DeviceName) : "verbunden – ZG01 nicht angeschlossen";
                    try { Changed?.Invoke(); } catch { }
                    break;
                }
                case "meters":
                {
                    MicInDb = (float)Num(o, "micIn", -127);
                    var mon = MiniJson.Obj(o.TryGetValue("mon", out var x) ? x : null);
                    if (mon != null) { Pair(mon, "self", SelfDb); Pair(mon, "voice", VoiceDb); Pair(mon, "game", GameDb); }
                    else { SelfDb[0] = SelfDb[1] = (float)Num(o, "micOut", -127); }
                    MetersAt = DateTime.UtcNow;
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- Befehle
        /// <summary>Wert 0..127 setzen (Name wie in ZGDeck, z. B. mon_hp_vol).</summary>
        public void Set(string name, int value) => SendJson(new Dictionary<string, object> { ["type"] = "set", ["name"] = name, ["value"] = Math.Max(0, Math.Min(127, value)) });
        public void ToggleMute() => SendJson(new Dictionary<string, object> { ["type"] = "mute" });
        public void SetOutput(bool speaker) => SendJson(new Dictionary<string, object> { ["type"] = "output", ["value"] = speaker ? "speaker" : "headphone" });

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
