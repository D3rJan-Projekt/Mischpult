using System;
using System.Collections.Generic;
using System.Globalization;
using Mischpult.Audio;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8.1: Misst, wie viel spaeter ein Pegel b laeuft als ein Pegel a (Huellkurven in dB, 10-ms-Schritte, Korrelation).
    /// Gebraucht fuer „Pegel im Gleichschritt“: Kanaele (Mess-Aufnahme der Apps) und ZG01 (ueber ZGDeck) kommen etwas
    /// spaeter als die Ausgaenge (Windows misst die direkt).
    /// </summary>
    internal sealed class LagMeter581
    {
        public const int Bins = 400;   // 4 s in 10-ms-Schritten
        private readonly float[] _a = new float[Bins], _b = new float[Bins];
        private int _pos, _filled;
        private long _bin = long.MinValue;
        private float _curA, _curB, _lastA = -70f, _lastB = -70f;

        public static float Db(float lin) => lin <= 0.000316f ? -70f : Math.Max(-70f, 20f * (float)Math.Log10(lin));

        public void Reset() { _pos = 0; _filled = 0; _bin = long.MinValue; }

        /// <summary>Ein Wert pro Bild (linear). sec = Zeit in Sekunden.</summary>
        public void Add(double sec, float aLin, float bLin)
        {
            long bin = (long)Math.Floor(sec * 100.0);
            float a = Db(aLin), b = Db(bLin);
            if (_bin == long.MinValue || bin < _bin || bin - _bin > 50) { Reset(); _bin = bin; _curA = a; _curB = b; _lastA = a; _lastB = b; return; }
            if (bin == _bin) { _curA = Math.Max(_curA, a); _curB = Math.Max(_curB, b); }
            else
            {
                Push(_curA, _curB);
                for (long k = _bin + 1; k < bin; k++) Push(_lastA, _lastB);   // dazwischen kein Bild: letzten Wert halten
                _bin = bin; _curA = a; _curB = b;
            }
            _lastA = a; _lastB = b;
        }

        private void Push(float a, float b)
        {
            _a[_pos] = a; _b[_pos] = b;
            _pos = (_pos + 1) % Bins;
            if (_filled < Bins) _filled++;
        }

        private float A(int t) => _a[(_pos + t) % Bins];
        private float B(int t) => _b[(_pos + t) % Bins];

        /// <summary>5.9.2: Wie viel dB b ueber a liegt (Median), wenn b um lag Schritte spaeter kommt – nur wo beide laufen.
        /// NaN = zu wenig gemeinsame Werte.</summary>
        public double OffsetDb(int lag)
        {
            if (_filled < Bins) return double.NaN;
            var d = new List<float>();
            int t0 = Math.Max(0, lag), t1 = Math.Min(Bins, Bins + lag);
            for (int t = t0; t < t1; t++)
            {
                float a = A(t - lag), b = B(t);
                if (a > -55f && b > -55f) d.Add(b - a);
            }
            if (d.Count < 40) return double.NaN;
            d.Sort();
            return d[d.Count / 2];
        }

        /// <summary>Wie viele 10-ms-Schritte b nach a kommt (negativ = vorher). null = gerade nicht messbar
        /// (zu wenig Bewegung im Ton oder die beiden passen nicht zusammen).</summary>
        public int? Estimate(int minLag, int maxLag, out double quality)
        {
            quality = 0;
            if (_filled < Bins) return null;
            double sa = 0, sb = 0, saa = 0, sbb = 0;
            for (int t = 0; t < Bins; t++) { double a = A(t), b = B(t); sa += a; sb += b; saa += a * a; sbb += b * b; }
            double va = saa / Bins - (sa / Bins) * (sa / Bins), vb = sbb / Bins - (sb / Bins) * (sb / Bins);
            if (va < 9.0 || vb < 9.0) return null;   // weniger als 3 dB Bewegung: nichts zu vergleichen
            int best = 0; double bestR = double.MinValue;
            var rs = new double[Math.Max(1, maxLag - minLag + 1)];
            for (int i = 0; i < rs.Length; i++) rs[i] = double.NaN;
            for (int k = minLag; k <= maxLag; k++)
            {
                int t0 = Math.Max(0, k), t1 = Math.Min(Bins, Bins + k);
                int n = t1 - t0;
                if (n < Bins / 2) continue;
                double xa = 0, xb = 0, xaa = 0, xbb = 0, xab = 0;
                for (int t = t0; t < t1; t++)
                {
                    double a = A(t - k), b = B(t);
                    xa += a; xb += b; xaa += a * a; xbb += b * b; xab += a * b;
                }
                double cva = xaa / n - (xa / n) * (xa / n), cvb = xbb / n - (xb / n) * (xb / n);
                if (cva < 1e-6 || cvb < 1e-6) continue;
                double r = (xab / n - (xa / n) * (xb / n)) / Math.Sqrt(cva * cvb);
                rs[k - minLag] = r;
                if (r > bestR) { bestR = r; best = k; }
            }
            quality = bestR;
            if (bestR < 0.6) return null;
            // 5.14.1: Musik mit gleichmaessigem Takt passt auch um einen Schlag verschoben fast genauso gut – dann gilt der naechste Gipfel an 0
            int near = best;
            for (int k = minLag; k <= maxLag; k++)
            {
                double r = rs[k - minLag];
                if (double.IsNaN(r) || r < 0.6 || r < bestR - 0.06 || Math.Abs(k) >= Math.Abs(near)) continue;
                double valley = r;   // eigener Gipfel: dazwischen muss es deutlich schlechter passen
                for (int j = Math.Min(k, best); j <= Math.Max(k, best); j++) if (rs[j - minLag] < valley) valley = rs[j - minLag];
                bool top = (k == minLag || !(rs[k - 1 - minLag] > r)) && (k == maxLag || !(rs[k + 1 - minLag] > r));
                if (top && valley < r - 0.08) near = k;
            }
            return near;
        }
    }

    internal sealed partial class MixerForm
    {
        // ================================================================ 5.8.1 Pegel im Gleichschritt

        private readonly LagMeter581 _lagCh581 = new LagMeter581(), _lagZg581 = new LagMeter581();
        private readonly List<int> _estCh581 = new List<int>(), _estZg581 = new List<int>();
        /// <summary>Gemessener Abstand zu den Ausgaengen in ms (NaN = noch nicht gemessen).</summary>
        private double _lagChMs581 = double.NaN, _lagZgMs581 = double.NaN;
        private double _nextEst581;
        private int _syncOut581 = -1, _syncCh581 = -1, _syncZg581 = -1;

        // ZG01-Takt fuer die Bild-Statistik
        private int _zgMsgs0581, _zgAgeN581;
        private double _zgAgeSum581, _zgRate581 = double.NaN, _zgAge581 = double.NaN;

        private void Init581()
        {
            if (_demo && DemoOn("METERSYNC")) _settings.MeterSyncOn = true;
            Zg01Strip.DelayToo581 = _settings.Zg01DelayToo;
        }

        /// <summary>Aus UpdateZg540 (jedes Bild): wie alt die ZG01-Pegel gerade sind.</summary>
        private void Note581(ZgDeckClient z)
        {
            double age = (DateTime.UtcNow - z.MetersAt).TotalMilliseconds;
            if (age >= 0 && age < 1500) { _zgAgeSum581 += age; _zgAgeN581++; }
        }

        private static bool IsZgDevice581(DeviceState d) =>
            d != null && ((d.FullName ?? "").IndexOf("ZG01", StringComparison.OrdinalIgnoreCase) >= 0 || (d.Name ?? "").IndexOf("ZG01", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Am Ende des Takts (alle Zuege haben ihre Pegel): messen und – wenn an – Verzoegerungen setzen.</summary>
        private void Tick581(double now)
        {
            bool sync = _settings.MeterSyncOn && !_settings.MeterNowOn;   // 5.14.1: „Alle Pegel sofort“ geht vor
            bool measure = sync || Perf580.On;
            if (!measure) { if (_syncOut581 >= 0) ApplySync581(0, 0, 0); return; }

            float outLin = 0f, zgDevLin = 0f;
            bool anyZgDev = false;
            if (_snap?.Devices != null)
                foreach (var d in _snap.Devices)
                {
                    float v = Math.Max(d.PeakL, d.PeakR);
                    outLin = Math.Max(outLin, v);
                    if (IsZgDevice581(d)) { anyZgDev = true; zgDevLin = Math.Max(zgDevLin, v); }
                }
            float chLin = 0f;
            foreach (var c in _settings.Channels)
                if (_channelPeak.TryGetValue(c.Id, out var pk) && pk != null && pk.Length >= 2) chLin = Math.Max(chLin, Math.Max(pk[0], pk[1]));
            _lagCh581.Add(now, outLin, chLin);

            var z = _zg540;
            bool zgOn = _settings.Zg01On && z != null && z.Connected && (DateTime.UtcNow - z.MetersAt).TotalSeconds < 1.5;
            if (zgOn)
            {
                float zgDb = Math.Max(Math.Max(z.FrameVoice[0], z.FrameVoice[1]), Math.Max(z.FrameGame[0], z.FrameGame[1]));
                _lagZg581.Add(now, anyZgDev ? zgDevLin : outLin, zgDb <= -90f ? 0f : (float)Math.Pow(10.0, zgDb / 20.0));
            }

            if (now < _nextEst581) return;
            _nextEst581 = now + 1.0;
            // ZG01-Takt (pro Sekunde)
            if (z != null)
            {
                int m = z.MeterMsgs581;
                _zgRate581 = zgOn ? m - _zgMsgs0581 : double.NaN;
                _zgMsgs0581 = m;
                _zgAge581 = _zgAgeN581 > 0 ? _zgAgeSum581 / _zgAgeN581 : double.NaN;
                _zgAgeSum581 = 0; _zgAgeN581 = 0;
            }
            _lagChMs581 = Track581(_lagCh581, _estCh581, _lagChMs581);
            _lagZgMs581 = zgOn ? Track581(_lagZg581, _estZg581, _lagZgMs581) : double.NaN;

            if (!sync) { if (_syncOut581 >= 0) ApplySync581(0, 0, 0); return; }
            int dOut, dCh, dZg;
            double zgLag = ZgInstant5141 ? 0 : _lagZgMs581;   // 5.14.1: ZG01 laeuft schon mit dem Windows-Pegel
            if (_settings.SyncWaitOn) Delays582(_lagChMs581, zgLag, out dOut, out dCh, out dZg);
            else Delays5141(_lagChMs581, zgLag, out dOut, out dCh, out dZg);
            ApplySync581(dOut, dCh, dZg);
        }

        /// <summary>5.8.2: Verzoegerung je Gruppe aus dem Abstand zu den Ausgaengen (ms, positiv = spaeter, negativ = frueher,
        /// NaN = unbekannt = wie die Ausgaenge). Alle warten auf die spaeteste Quelle – auch wenn die Ausgaenge hinterherhaengen
        /// (EQ-Weg: der Ton geht erst durch den Mischer, die Kanaele messen ihn vorher). Hoechstens 250 ms.</summary>
        internal static void Delays582(double lagCh, double lagZg, out int dOut, out int dCh, out int dZg)
        {
            double ch = double.IsNaN(lagCh) ? 0 : Math.Max(-250, Math.Min(250, lagCh));
            double zg = double.IsNaN(lagZg) ? 0 : Math.Max(-250, Math.Min(250, lagZg));
            double latest = Math.Max(0, Math.Max(ch, zg));   // Ausgaenge = 0
            dOut = (int)Math.Min(250, latest);
            dCh = (int)Math.Min(250, latest - ch);
            dZg = (int)Math.Min(250, latest - zg);
        }

        /// <summary>Neue Messung in die Liste der letzten fuenf, Mittel (Median) davon zurueck.</summary>
        private static double Track581(LagMeter581 m, List<int> est, double old)
        {
            var k = m.Estimate(-25, 25, out double q);   // 5.8.2: auch bis 250 ms frueher (Ausgaenge haengen hinterher)
            if (k == null) return old;
            est.Add(k.Value * 10);
            if (est.Count > 5) est.RemoveAt(0);
            var s = new List<int>(est);
            s.Sort();
            return s[s.Count / 2];
        }

        /// <summary>Verzoegerung je Gruppe setzen (Werte aendern sich erst ab 8 ms Unterschied). Wird jede Sekunde
        /// neu verteilt – so bekommen auch neu angelegte Zuege ihren Wert.</summary>
        private void ApplySync581(int outMs, int chMs, int zgMs)
        {
            bool off = outMs == 0 && chMs == 0 && zgMs == 0;
            if (!off && _syncOut581 >= 0 && Math.Abs(outMs - _syncOut581) < 8 && Math.Abs(chMs - _syncCh581) < 8 && Math.Abs(zgMs - _syncZg581) < 8)
            { outMs = _syncOut581; chMs = _syncCh581; zgMs = _syncZg581; }
            _syncOut581 = off ? -1 : outMs; _syncCh581 = chMs; _syncZg581 = zgMs;
            foreach (var s in BridgeStrips()) SyncOne581(s, outMs, chMs, zgMs);
            foreach (var s in _channelStrips) SyncOne581(s, outMs, chMs, zgMs);
            foreach (var s in _groupStrips) SyncOne581(s, outMs, chMs, zgMs);
            foreach (var s in _outputStrips.Values) SyncOne581(s, outMs, chMs, zgMs);
            foreach (var s in _zgStrips540) SyncOne581(s, outMs, chMs, zgMs);
            SyncOne581(_mic, outMs, chMs, zgMs);
            SyncOne581(_master, outMs, chMs, zgMs);
            SyncOne581(_streamStrip, outMs, chMs, zgMs);
            SyncOne581(_noiseStrip, outMs, chMs, zgMs);
        }

        private static void SyncOne581(StripBase s, int outMs, int chMs, int zgMs)
        {
            if (s == null) return;
            if (s is Zg01Strip) s.SyncDelayMs581 = zgMs;
            else if (s is ChannelStrip || s is GroupStrip || s is StreamStrip || s is NoiseStrip) s.SyncDelayMs581 = chMs;
            else s.SyncDelayMs581 = outMs;   // Ausgaenge, MASTER, Mikro
        }

        private void SetMeterSync581(bool on)
        {
            _settings.MeterSyncOn = on;
            _nextEst581 = 0;
            if (!on) ApplySync581(0, 0, 0);
            ScheduleSave();
        }

        private void SetZgDelayToo581(bool on)
        {
            _settings.Zg01DelayToo = on;
            Zg01Strip.DelayToo581 = on;
            ScheduleSave();
        }

        private static string Ms581(double v) => double.IsNaN(v) ? "–" : Math.Abs(v) < 5 ? "gleich" : Math.Abs(v).ToString("0", CultureInfo.InvariantCulture) + " ms " + (v > 0 ? "später" : "früher");

        /// <summary>Zeilen fuer die Bild-Statistik: woher die Pegel kommen und wie weit sie auseinander liegen.</summary>
        private IEnumerable<string> PegelLines581()
        {
            bool fast = Backend is AudioEngine ae && ae.FastLevelsRunning;
            string src = "Ausgänge/Mikro " + (fast ? "schnell (alle 4 ms)" : "mit der Ton-Messung");
            var z = _zg540;
            if (_settings.Zg01On && z != null)
                src += " · ZG01 " + (double.IsNaN(_zgRate581) ? "keine Pegel" : _zgRate581.ToString("0", CultureInfo.InvariantCulture) + "×/s, Ø " + (double.IsNaN(_zgAge581) ? "–" : _zgAge581.ToString("0", CultureInfo.InvariantCulture) + " ms") + " alt");
            yield return src;
            bool zgShown = _settings.Zg01On && z != null;
            string lag = "Gegenüber den Ausgängen: Kanäle " + Ms581(_lagChMs581);
            if (zgShown) lag += " · ZG01 " + Ms581(_lagZgMs581);
            yield return lag;
            if (double.IsNaN(_lagChMs581) || (zgShown && double.IsNaN(_lagZgMs581))) yield return "(– = misst noch, braucht Ton mit Bewegung)";
            yield return "Absichtlich später: " + DelayText5141() + (_settings.MeterNowOn ? " (Alle Pegel sofort)" : "");   // 5.14.1
            if (_settings.MeterSyncOn && !_settings.MeterNowOn)
                yield return _syncOut581 < 0 ? "Gleichschritt: an, alles gleich (nichts zu verzögern)"
                    : "Gleichschritt: Ausgänge +" + _syncOut581 + " ms · Kanäle +" + _syncCh581 + " ms" + (_settings.Zg01On ? " · ZG01 +" + _syncZg581 + " ms" : "");
            if (_settings.Zg01On && z != null) yield return "ZG01 sofort: " + ZgNowText592();   // 5.9.2
            if (StripBase.MeterDelayMs > 0)
                yield return "Pegel an den Ton angepasst: +" + StripBase.MeterDelayMs + " ms (nicht Mikro" + (Zg01Strip.DelayToo581 ? ")" : ", ZG01)");
        }

        private void AddPegel581(SPage p)
        {
            p.Toggle("Pegel im Gleichschritt", () =>
                "Die Pegel kommen aus verschiedenen Quellen: Ausgänge und Mikro misst Windows am Gerät, die Kanäle kommen aus einer Messung der Apps " +
                "und die ZG01-Züge über ZGDeck. Je nach Weg laufen sie nicht genau zusammen – mit EQ geht der Ton erst durch den Mischer, dann hängen die Ausgänge hinterher; " +
                "ZG01 kommt meist etwas später. An: Mischpult misst laufend, wie weit sie auseinander liegen, und hält Kanäle, die zu früh kommen, so lange zurück, bis der Ton am Ausgang ist. " +
                "Die Ausgänge warten nie – kein Pegel läuft hinter dem Ton her. Gemessen wird, während Ton läuft. Standard aus." +
                "\nGerade gemessen: Kanäle " + (double.IsNaN(_lagChMs581) ? "–" : Ms581(_lagChMs581)) +
                (_settings.Zg01On ? " · ZG01 " + (double.IsNaN(_lagZgMs581) ? "–" : Ms581(_lagZgMs581)) : "") +
                " (gegenüber den Ausgängen; misst nur, solange die Bild-Statistik oder der Gleichschritt an ist)",
                () => _settings.MeterSyncOn, v => SetMeterSync581(v));
            AddSyncWait5141(p);   // 5.14.1
            p.Toggle("Auch Spektrum, VU-Fenster und Stereo-Bild", "Was direkt vom Ton kommt und nicht über einen Zug läuft – Spektrum (auch hinter den Kanälen, WLED, Wallpaper), großes VU-Fenster, " +   // 5.10
                    "Stereo-Bild (Goniometer), Oszilloskop und RGB-Beleuchtung – wird genauso verzögert wie die Ausgänge (Gleichschritt und „Pegel an den Ton anpassen“). " +
                    "Meterbridge-Spalten, Leucht-Effekte und ZG01-Zeilen laufen ohnehin mit ihren Zügen. Aus = wie bis 5.9.",
                () => !_settings.SyncAllOff, v => SetSyncAll5100(v));
        }
    }
}
