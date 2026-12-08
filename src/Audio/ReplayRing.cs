using System;
using System.IO;
using System.Text;

namespace Mischpult.Audio
{
    /// <summary>
    /// 5.3: Ringpuffer fuer das Replay – haelt immer die letzten N Sekunden (Stereo, 16 Bit) und gibt sie auf Wunsch
    /// als Float-Stereo heraus. Wird vom Loopback- bzw. Mikrofon-Mitschnitt befuellt.
    /// </summary>
    internal sealed class ReplayRing : ILoopbackSink
    {
        private readonly object _lock = new object();
        private readonly int _seconds;
        private short[] _buf;
        private int _pos;       // naechste Schreibstelle (Samples, nicht Frames)
        private long _frames;   // insgesamt geschrieben
        private int _rate;

        /// <summary>Stumm mitschneiden (z. B. Mikrofon im Pult stummgeschaltet).</summary>
        public volatile bool Silent;
        /// <summary>Letzter Pegel (0..1), fuer die Anzeige.</summary>
        public volatile float Peak;

        public ReplayRing(int seconds, int rate = 48000)
        {
            _seconds = Math.Max(1, seconds);
            Alloc(rate);
        }

        public int Seconds => _seconds;
        public int Rate { get { lock (_lock) return _rate; } }
        /// <summary>Wie viele Sekunden schon drin sind (hoechstens die Laenge des Puffers).</summary>
        public double Filled { get { lock (_lock) return Math.Min(_frames, _buf.Length / 2) / (double)_rate; } }

        private void Alloc(int rate)
        {
            _rate = rate > 0 ? rate : 48000;
            _buf = new short[_rate * _seconds * 2];
            _pos = 0;
            _frames = 0;
        }

        public void SetRate(int rate) { lock (_lock) if (rate > 0 && rate != _rate) Alloc(rate); }

        public void Write(float[] stereo, int frames)
        {
            if (frames <= 0) return;
            bool silent = Silent;
            float pk = 0f;
            lock (_lock)
            {
                int n = frames * 2, len = _buf.Length;
                for (int i = 0; i < n; i++)
                {
                    float v = silent ? 0f : stereo[i];
                    float a = v < 0 ? -v : v;
                    if (a > pk) pk = a;
                    if (v > 1f) v = 1f; else if (v < -1f) v = -1f;
                    _buf[_pos] = (short)(v * 32767f);
                    if (++_pos >= len) _pos = 0;
                }
                _frames += frames;
            }
            Peak = Math.Max(pk, Peak * 0.9f);
        }

        public void WriteSilence(int frames)
        {
            if (frames <= 0) return;
            lock (_lock)
            {
                int n = Math.Min(frames * 2, _buf.Length), len = _buf.Length;
                for (int i = 0; i < n; i++) { _buf[_pos] = 0; if (++_pos >= len) _pos = 0; }
                _frames += frames;
            }
            Peak *= 0.9f;
        }

        /// <summary>Die letzten <paramref name="seconds"/> Sekunden als Float-Stereo (aelteste zuerst).</summary>
        public float[] Snapshot(int seconds, out int frames, out int rate)
        {
            lock (_lock)
            {
                rate = _rate;
                long have = Math.Min(_frames, _buf.Length / 2);
                frames = (int)Math.Min(have, (long)Math.Max(1, seconds) * _rate);
                var res = new float[frames * 2];
                int len = _buf.Length, start = _pos - frames * 2;
                if (start < 0) start += len;
                for (int i = 0; i < frames * 2; i++)
                {
                    res[i] = _buf[start] / 32768f;
                    if (++start >= len) start = 0;
                }
                return res;
            }
        }

        /// <summary>Ausgang und Mikrofon zusammenmischen – am Ende ausgerichtet, das Mikrofon notfalls auf die Rate des Ausgangs umgerechnet; zu laut wird leiser gemacht statt zu verzerren.</summary>
        public static float[] Mix(float[] main, int frames, int rate, float[] mic, int micFrames, int micRate, float micGain = 1f)
        {
            var res = (float[])main.Clone();
            if (mic != null && micFrames > 0 && micRate > 0)
            {
                double step = micRate / (double)rate;
                for (int i = 0; i < frames; i++)
                {
                    double mp = micFrames - (frames - i) * step;   // Mikro-Frame fuer diesen Ausgangs-Frame (vom Ende her)
                    if (mp < 0) continue;
                    int a = (int)mp; double f = mp - a;
                    int b = Math.Min(micFrames - 1, a + 1);
                    if (a >= micFrames) break;
                    res[i * 2] += (float)((mic[a * 2] * (1 - f) + mic[b * 2] * f) * micGain);
                    res[i * 2 + 1] += (float)((mic[a * 2 + 1] * (1 - f) + mic[b * 2 + 1] * f) * micGain);
                }
            }
            float peak = 0f;
            foreach (var v in res) { float a = v < 0 ? -v : v; if (a > peak) peak = a; }
            if (peak > 0.98f) { float g = 0.98f / peak; for (int i = 0; i < res.Length; i++) res[i] *= g; }
            return res;
        }

        /// <summary>Float-Stereo als 16-Bit-WAV schreiben.</summary>
        public static void WriteWav(string file, float[] stereo, int rate)
        {
            int frames = stereo.Length / 2, dataBytes = frames * 4;
            using (var fs = new FileStream(file, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
                var buf = new byte[Math.Min(dataBytes, 1 << 20)];
                int bi = 0;
                for (int i = 0; i < stereo.Length; i++)
                {
                    float v = stereo[i];
                    if (v > 1f) v = 1f; else if (v < -1f) v = -1f;
                    short s = (short)(v * 32767f);
                    buf[bi++] = (byte)(s & 0xff); buf[bi++] = (byte)((s >> 8) & 0xff);
                    if (bi >= buf.Length) { w.Write(buf, 0, bi); bi = 0; }
                }
                if (bi > 0) w.Write(buf, 0, bi);
            }
        }
    }
}
