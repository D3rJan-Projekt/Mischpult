using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Mischpult.Native
{
    /// <summary>
    /// 5.1 – kleiner MQTT-Client (Version 3.1.1, QoS 0) fuer Home Assistant: verbinden (mit Benutzer/Passwort und „letztem Willen“),
    /// veroeffentlichen, abonnieren, Lebenszeichen. Verbindet sich nach einem Abbruch alle 15 s neu. Alles laeuft in einem eigenen Faden.
    /// </summary>
    internal sealed class Mqtt510 : IDisposable
    {
        public string Host = "127.0.0.1", User, Pass, ClientId = "mischpult", WillTopic, WillPayload = "offline";
        public int Port = 1883;
        public const int KeepAlive = 30;

        /// <summary>Nachricht vom Broker (Thema, Inhalt) – im Empfangs-Faden.</summary>
        public event Action<string, string> Message;
        /// <summary>Verbunden (nach CONNACK) – im Empfangs-Faden.</summary>
        public event Action Connected;

        public volatile bool IsConnected;
        public volatile string Error;
        public DateTime ConnectedAt;

        private TcpClient _tc;
        private Stream _ns;
        private readonly object _w = new object();
        private volatile bool _stop;
        private Thread _thread;
        private int _pid = 1;
        private long _lastSend;

        public void Start()
        {
            if (_thread != null) return;
            _thread = new Thread(Run) { IsBackground = true, Name = "Mischpult-MQTT" };
            _thread.Start();
        }

        public void Dispose()
        {
            _stop = true;
            try { if (IsConnected) Send(new byte[] { 0xE0, 0x00 }); } catch { }   // DISCONNECT (der Wille wird dann nicht verschickt – also vorher „offline“ melden)
            Close();
        }

        private void Close()
        {
            IsConnected = false;
            try { _ns?.Dispose(); } catch { }
            try { _tc?.Close(); } catch { }
            _ns = null; _tc = null;
        }

        private void Run()
        {
            while (!_stop)
            {
                try
                {
                    Connect();
                    ReadLoop();
                }
                catch (Exception ex)
                {
                    if (!_stop && Error == null) Error = ex is SocketException se ? Explain(se) : ex.Message;
                }
                Close();
                for (int i = 0; i < 150 && !_stop; i++) Thread.Sleep(100);   // 15 s bis zum naechsten Versuch
            }
        }

        private static string Explain(SocketException se)
        {
            switch (se.SocketErrorCode)
            {
                case SocketError.ConnectionRefused: return "Der MQTT-Broker antwortet nicht (Adresse/Port prüfen, läuft z. B. Mosquitto?).";
                case SocketError.TimedOut: return "Zeitüberschreitung – ist der Broker im Heimnetz erreichbar?";
                case SocketError.HostNotFound: case SocketError.NoData: return "Adresse nicht gefunden.";
            }
            return se.Message;
        }

        // ================================================================ Pakete

        private static void Str(List<byte> b, string s)
        {
            var x = Encoding.UTF8.GetBytes(s ?? "");
            b.Add((byte)(x.Length >> 8)); b.Add((byte)(x.Length & 0xFF));
            b.AddRange(x);
        }

        private static byte[] Packet(byte head, List<byte> body)
        {
            var p = new List<byte>(body.Count + 5) { head };
            int len = body.Count;
            do { byte d = (byte)(len % 128); len /= 128; if (len > 0) d |= 0x80; p.Add(d); } while (len > 0);
            p.AddRange(body);
            return p.ToArray();
        }

        /// <summary>CONNECT-Paket (oeffentlich fuer die Tests).</summary>
        internal static byte[] ConnectPacket(string clientId, string user, string pass, string willTopic, string willPayload, int keepAlive)
        {
            var b = new List<byte>();
            Str(b, "MQTT");
            b.Add(4);   // 3.1.1
            byte flags = 0x02;   // clean session
            if (!string.IsNullOrEmpty(willTopic)) flags |= 0x04 | 0x20;   // Wille, QoS 0, behalten
            if (!string.IsNullOrEmpty(user)) flags |= 0x80;
            if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass)) flags |= 0x40;
            b.Add(flags);
            b.Add((byte)(keepAlive >> 8)); b.Add((byte)(keepAlive & 0xFF));
            Str(b, clientId);
            if (!string.IsNullOrEmpty(willTopic)) { Str(b, willTopic); Str(b, willPayload ?? ""); }
            if (!string.IsNullOrEmpty(user)) Str(b, user);
            if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass)) Str(b, pass);
            return Packet(0x10, b);
        }

        internal static byte[] PublishPacket(string topic, string payload, bool retain)
        {
            var b = new List<byte>();
            Str(b, topic);
            b.AddRange(Encoding.UTF8.GetBytes(payload ?? ""));
            return Packet((byte)(0x30 | (retain ? 1 : 0)), b);
        }

        private void Send(byte[] p)
        {
            lock (_w)
            {
                var ns = _ns;
                if (ns == null) throw new IOException("nicht verbunden");
                ns.Write(p, 0, p.Length);
                ns.Flush();
                Interlocked.Exchange(ref _lastSend, DateTime.UtcNow.Ticks);
            }
        }

        public bool Publish(string topic, string payload, bool retain = true)
        {
            if (!IsConnected) return false;
            try { Send(PublishPacket(topic, payload, retain)); return true; }
            catch { Close(); return false; }
        }

        public bool Subscribe(string filter)
        {
            if (!IsConnected) return false;
            var b = new List<byte>();
            int id = Interlocked.Increment(ref _pid) & 0xFFFF;
            if (id == 0) id = 1;
            b.Add((byte)(id >> 8)); b.Add((byte)(id & 0xFF));
            Str(b, filter);
            b.Add(0);   // QoS 0
            try { Send(Packet(0x82, b)); return true; }
            catch { Close(); return false; }
        }

        private void Connect()
        {
            Error = null;
            var tc = new TcpClient { NoDelay = true, SendTimeout = 5000 };
            var ar = tc.BeginConnect(Host, Port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(5000)) { try { tc.Close(); } catch { } throw new SocketException((int)SocketError.TimedOut); }
            tc.EndConnect(ar);
            _tc = tc;
            _ns = tc.GetStream();
            tc.ReceiveTimeout = 1000;
            Send(ConnectPacket(ClientId, User, Pass, WillTopic, WillPayload, KeepAlive));
            // CONNACK abwarten (bis 5 s)
            var until = DateTime.UtcNow.AddSeconds(5);
            while (true)
            {
                var pk = ReadPacket(out byte head, until);
                if (pk == null) throw new IOException("Keine Antwort vom Broker.");
                if ((head >> 4) != 2) continue;
                int rc = pk.Length >= 2 ? pk[1] : 255;
                if (rc != 0)
                {
                    Error = rc == 4 || rc == 5 ? "Benutzername oder Passwort stimmt nicht (oder fehlt)." : "Der Broker lehnt ab (Code " + rc + ").";
                    throw new IOException(Error);
                }
                break;
            }
            ConnectedAt = DateTime.Now;
            IsConnected = true;
            try { Connected?.Invoke(); } catch { }
        }

        private void ReadLoop()
        {
            while (!_stop && _ns != null)
            {
                // Lebenszeichen
                if ((DateTime.UtcNow - new DateTime(Interlocked.Read(ref _lastSend), DateTimeKind.Utc)).TotalSeconds > KeepAlive / 2) Send(new byte[] { 0xC0, 0x00 });
                var pk = ReadPacket(out byte head, DateTime.UtcNow.AddSeconds(1));
                if (pk == null) continue;   // nichts gekommen
                int type = head >> 4;
                if (type == 3) HandlePublish(head, pk);
            }
        }

        private void HandlePublish(byte head, byte[] pk)
        {
            if (pk.Length < 2) return;
            int tl = (pk[0] << 8) | pk[1];
            if (2 + tl > pk.Length) return;
            string topic = Encoding.UTF8.GetString(pk, 2, tl);
            int pos = 2 + tl;
            int qos = (head >> 1) & 3;
            if (qos > 0) pos += 2;   // Paket-Nummer (wir abonnieren nur QoS 0)
            string payload = pos <= pk.Length ? Encoding.UTF8.GetString(pk, pos, pk.Length - pos) : "";
            try { Message?.Invoke(topic, payload); } catch { }
        }

        /// <summary>Ein Paket lesen; null = bis „until“ nichts gekommen. Abbruch der Verbindung = Ausnahme.</summary>
        private byte[] ReadPacket(out byte head, DateTime until)
        {
            head = 0;
            var ns = _ns;
            if (ns == null) throw new IOException("getrennt");
            int h;
            while (true)
            {
                try { h = ns.ReadByte(); break; }
                catch (IOException ex) when (ex.InnerException is SocketException se && se.SocketErrorCode == SocketError.TimedOut)
                {
                    if (DateTime.UtcNow >= until || _stop) return null;
                }
            }
            if (h < 0) throw new IOException("Der Broker hat die Verbindung getrennt.");
            head = (byte)h;
            int len = 0, mul = 1;
            for (int i = 0; i < 4; i++)
            {
                int d = ReadByteBlocking(ns);
                len += (d & 0x7F) * mul;
                if ((d & 0x80) == 0) break;
                mul *= 128;
            }
            if (len > 1 << 20) throw new IOException("Paket zu groß.");
            var buf = new byte[len];
            int got = 0;
            while (got < len)
            {
                int n;
                try { n = ns.Read(buf, got, len - got); }
                catch (IOException ex) when (ex.InnerException is SocketException se && se.SocketErrorCode == SocketError.TimedOut) { continue; }
                if (n <= 0) throw new IOException("getrennt");
                got += n;
            }
            return buf;
        }

        private static int ReadByteBlocking(Stream ns)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                try { int b = ns.ReadByte(); if (b < 0) throw new IOException("getrennt"); return b; }
                catch (IOException ex) when (ex.InnerException is SocketException se && se.SocketErrorCode == SocketError.TimedOut) { }
            }
            throw new IOException("Zeitüberschreitung");
        }
    }
}
