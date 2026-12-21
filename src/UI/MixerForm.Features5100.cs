using System;
using Mischpult.Audio;

namespace Mischpult.UI
{
    /// <summary>5.10: Werte mit Zeitstempel merken und den von vor ms zurueckgeben (fuer Anzeigen, die nicht ueber einen Zug laufen).</summary>
    internal sealed class DelayLine5100<T>
    {
        private readonly double[] _t;
        private readonly T[] _v;
        private int _head, _count;

        public DelayLine5100(int cap = 256) { _t = new double[cap]; _v = new T[cap]; }

        /// <summary>Wert ablegen, den von vor ms zurueck. ok = false: noch nichts so Altes da (Anfang).</summary>
        public T Push(double nowMs, T v, int ms, out bool ok)
        {
            ok = true;
            if (ms <= 0) { _count = 0; return v; }
            int cap = _t.Length;
            int w = (_head + _count) % cap;
            if (_count == cap) { _head = (_head + 1) % cap; _count--; w = (_head + _count) % cap; }
            _t[w] = nowMs; _v[w] = v; _count++;
            int use = -1;
            for (int k = 0; k < _count; k++) { int i = (_head + k) % cap; if (_t[i] <= nowMs - ms) use = k; else break; }
            if (use < 0) { ok = false; return default(T); }
            int u = (_head + use) % cap;
            var res = _v[u];
            _head = u; _count -= use;
            return res;
        }

        public void Clear() { _count = 0; }
    }

    internal sealed partial class MixerForm
    {
        // ================================================================ 5.10: Gleichschritt ueberall
        // Zuege, Meterbridge-Spalten, Leucht-Effekte nach dem MASTER und die ZG01-Zeilen der Studio-Leiste laufen schon mit
        // ihren Zuegen. Was direkt vom Ton kommt – Spektrum (auch hinter den Kanaelen, WLED, Wallpaper), grosses VU-Fenster,
        // Stereo-Bild (Goniometer), Oszilloskop und die RGB-Beleuchtung – bekommt jetzt dieselbe Verzoegerung wie die Ausgaenge:
        // „Pegel an den Ton anpassen“ plus „Pegel im Gleichschritt“.

        /// <summary>So viel spaeter zeigen Anzeigen, die zu den Ausgaengen gehoeren (ms).</summary>
        private int DisplayDelayMs5100()
        {
            int ms = StripBase.MeterDelayMs;
            if (!_settings.SyncAllOff) ms += Math.Max(0, _syncOut581);
            return Math.Max(0, Math.Min(600, ms));
        }

        private sealed class ScopeFrame5100 { public float[] S; public float C; }
        private readonly DelayLine5100<ScopeFrame5100> _scopeLine5100 = new DelayLine5100<ScopeFrame5100>();
        private ScopeFrame5100 _scopeLast5100;
        private readonly DelayLine5100<float[]> _rgbLine5100 = new DelayLine5100<float[]>();

        /// <summary>Stereo-Bild und Oszilloskop: Messwerte von vor DisplayDelayMs5100 (sonst die aktuellen).</summary>
        private float[] DelayedScope5100(out float corr)
        {
            int ms = _settings.SyncAllOff ? 0 : DisplayDelayMs5100();   // bis 5.9 nie verzoegert
            if (ms <= 0) { _scopeLine5100.Clear(); corr = _snap.ScopeCorr; return _snap.Scope; }
            if (_scopeLast5100 == null || !ReferenceEquals(_scopeLast5100.S, _snap.Scope))
                _scopeLast5100 = new ScopeFrame5100 { S = _snap.Scope, C = _snap.ScopeCorr };
            var f = _scopeLine5100.Push(_clock.Elapsed.TotalMilliseconds, _scopeLast5100, ms, out bool ok);
            corr = ok && f != null ? f.C : 0f;
            return ok ? f?.S : null;
        }

        /// <summary>RGB-Beleuchtung: Pegel [L, R] des Geraets von vor DisplayDelayMs5100.</summary>
        private float DelayedRgbPeak5100(DeviceState d)
        {
            float v = d == null || d.Mute ? 0f : Math.Max(d.PeakL, d.PeakR);
            int ms = _settings.SyncAllOff ? 0 : DisplayDelayMs5100();
            if (ms <= 0) { _rgbLine5100.Clear(); return v; }
            var r = _rgbLine5100.Push(_clock.Elapsed.TotalMilliseconds, new[] { v }, ms, out bool ok);
            return ok && r != null ? r[0] : 0f;
        }

        private void SetSyncAll5100(bool on)
        {
            _settings.SyncAllOff = !on;
            _scopeLine5100.Clear(); _rgbLine5100.Clear();
            ScheduleSave();
        }
    }
}
