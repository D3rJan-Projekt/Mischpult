using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8: „Wo die Zeit hingeht“ fuer die Bild-Statistik – Zeichenzeit je Bereich (Zuege, Meterbridge, Kopfleiste,
    /// Studio-Leiste), ganze und teilweise neu gezeichnete Zuege, der langsamste Zug, Speicher, Speicher-Muell pro Sekunde
    /// und wie oft .NET aufraeumt. Sammelt nur, solange die Bild-Statistik mit den genauen Messwerten zu sehen ist.
    /// </summary>
    internal static class Perf580
    {
        /// <summary>Sammeln an (Bild-Statistik sichtbar und „genaue Messwerte“ an).</summary>
        public static bool On;

        public const int Other = 0, Strips = 1, Bridge = 2, Top = 3, Side = 4;
        private static readonly long[] _paint = new long[5];
        private static int _full, _part;
        private static long _fullT, _partT, _slowT;
        private static string _slowName;
        private static int _side0, _list0;
        private static long _winStart = Stopwatch.GetTimestamp();
        private static long _alloc0 = -1;
        private static readonly int[] _gc0 = new int[3];
        private static readonly int[] _gcRing = new int[10], _gc2Ring = new int[10];
        private static int _ringPos;

        // ---- Werte der letzten vollen Sekunde
        public static bool HasData { get; private set; }
        public static readonly double[] PaintMsPerSec = new double[5];
        public static double FullPerSec, PartPerSec, FullAvgMs, PartAvgMs, SideBasePerSec, SideListPerSec, SlowMs;
        public static string SlowName;
        /// <summary>Speicher-Muell (neu angelegt) in MB pro Sekunde, NaN = nicht messbar.</summary>
        public static double AllocMBs = double.NaN;
        public static long ManagedBytes, WorkingSet;
        /// <summary>Wie oft .NET in den letzten 10 Sekunden aufgeraeumt hat (klein / gross).</summary>
        public static int Gc0In10, Gc2In10;

        /// <summary>Start bis zum ersten fertigen Bild (Sekunden), NaN = noch nicht.</summary>
        public static double StartSec = double.NaN;
        /// <summary>Zuletzt Speicher freigegeben: wann (Stopwatch) und wie viel (MB).</summary>
        public static long TrimAt;
        public static double TrimMB;

        private static double Ms(long t) => t * 1000.0 / Stopwatch.Frequency;

        public static void AddPaint(int part, long ticks)
        {
            if (!On || ticks <= 0) return;
            if (part < 0 || part >= _paint.Length) part = Other;
            _paint[part] += ticks;
        }

        /// <summary>Ein Zug hat sein Bild (ganz oder einen Teil) neu gezeichnet.</summary>
        public static void AddChrome(bool full, long ticks)
        {
            if (!On) return;
            if (full) { _full++; _fullT += ticks; } else { _part++; _partT += ticks; }
        }

        /// <summary>Ein Zug wurde gezeichnet (WM_PAINT) – fuer „langsamster Zug“.</summary>
        public static void StripPaint(StripBase s, long ticks)
        {
            if (!On || ticks <= _slowT) return;
            _slowT = ticks;
            _slowName = s.DisplayName;
        }

        // ---- Speicher-Muell messen: pro Faden (wenn es das gibt), sonst fuer das ganze Programm (Windows)
        private static Func<long> _allocFn;
        private static bool _allocTried;

        private static long Allocated()
        {
            if (!_allocTried)
            {
                _allocTried = true;
                try
                {
                    var m = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static);
                    if (m != null) _allocFn = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), m);
                }
                catch { _allocFn = null; }
                if (_allocFn == null)
                {
                    try
                    {
                        AppDomain.MonitoringIsEnabled = true;
                        long probe = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
                        _allocFn = () => AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
                    }
                    catch { _allocFn = null; }
                }
            }
            if (_allocFn == null) return -1;
            try { return _allocFn(); } catch { _allocFn = null; return -1; }
        }

        /// <summary>Aus FrameStats, wenn eine Sekunde voll ist.</summary>
        public static void Roll()
        {
            long now = Stopwatch.GetTimestamp();
            double sec = Math.Max(0.2, (now - _winStart) / (double)Stopwatch.Frequency);
            _winStart = now;
            int sb = StudioSide500.BaseRenders580, sl = StudioSide500.ListRenders580;
            if (!On)
            {
                Array.Clear(_paint, 0, _paint.Length);
                _full = _part = 0; _fullT = _partT = _slowT = 0; _slowName = null;
                _side0 = sb; _list0 = sl; _alloc0 = -1; HasData = false;
                return;
            }
            for (int i = 0; i < _paint.Length; i++) PaintMsPerSec[i] = Ms(_paint[i]) / sec;
            FullPerSec = _full / sec; PartPerSec = _part / sec;
            FullAvgMs = _full > 0 ? Ms(_fullT) / _full : 0;
            PartAvgMs = _part > 0 ? Ms(_partT) / _part : 0;
            SlowMs = Ms(_slowT); SlowName = _slowName;
            SideBasePerSec = (sb - _side0) / sec; SideListPerSec = (sl - _list0) / sec;
            _side0 = sb; _list0 = sl;
            long a = Allocated();
            AllocMBs = a >= 0 && _alloc0 >= 0 ? Math.Max(0, a - _alloc0) / 1048576.0 / sec : double.NaN;
            _alloc0 = a;
            try { ManagedBytes = GC.GetTotalMemory(false); WorkingSet = Environment.WorkingSet; } catch { }
            int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2);
            if (HasData)
            {
                _gcRing[_ringPos] = g0 - _gc0[0];
                _gc2Ring[_ringPos] = g2 - _gc0[2];
                _ringPos = (_ringPos + 1) % _gcRing.Length;
            }
            _gc0[0] = g0; _gc0[2] = g2;
            Gc0In10 = 0; Gc2In10 = 0;
            for (int i = 0; i < _gcRing.Length; i++) { Gc0In10 += _gcRing[i]; Gc2In10 += _gc2Ring[i]; }
            Array.Clear(_paint, 0, _paint.Length);
            _full = _part = 0; _fullT = _partT = _slowT = 0; _slowName = null;
            HasData = true;
        }

        private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
        private static string N1(double v) => v.ToString("0.0", De);
        private static string N0(double v) => v.ToString("0", De);

        /// <summary>Zeilen fuer die Bild-Statistik (ohne Ueberschrift). side: Studio-Leiste zu sehen.</summary>
        public static string[] Lines(bool side)
        {
            if (!HasData) return new[] { "misst …" };
            var l = new System.Collections.Generic.List<string>();
            l.Add("Zeichnen je s: Züge " + N0(PaintMsPerSec[Strips]) + " ms · Bridge " + N0(PaintMsPerSec[Bridge])
                + " · oben " + N0(PaintMsPerSec[Top]) + (side ? " · rechts " + N0(PaintMsPerSec[Side]) : ""));
            l.Add("Zug-Bilder: " + N0(FullPerSec) + "× ganz (Ø " + N1(FullAvgMs) + " ms) · " + N0(PartPerSec) + "× Teil (Ø " + N1(PartAvgMs) + " ms)");
            if (!string.IsNullOrEmpty(SlowName) && SlowMs > 0) l.Add("Langsamster Zug: " + SlowName + " " + N1(SlowMs) + " ms");
            if (side) l.Add("Leiste rechts: " + N0(SideBasePerSec) + "× Grundbild · " + N0(SideListPerSec) + "× Liste");
            l.Add("Speicher " + (WorkingSet > 0 ? N0(WorkingSet / 1048576.0) + " MB · " : "") + ".NET " + N0(ManagedBytes / 1048576.0) + " MB"
                + (double.IsNaN(AllocMBs) ? "" : " · Müll " + (AllocMBs < 10 ? AllocMBs.ToString("0.00", De) : N1(AllocMBs)) + " MB/s"));
            l.Add("Aufräumen (GC) in 10 s: " + Gc0In10 + "× klein · " + Gc2In10 + "× groß");
            if (Theme.Pool580) l.Add("Vorrat: " + Theme.PoolCount580 + " Pinsel/Stifte/Formen");
            if (!double.IsNaN(StartSec) && !Start5100.Has("erstes Bild")) l.Add("Start bis erstes Bild: " + N1(StartSec) + " s");
            if (TrimAt != 0)
            {
                double ago = (Stopwatch.GetTimestamp() - TrimAt) / (double)Stopwatch.Frequency;
                l.Add("Speicher freigegeben: vor " + (ago < 120 ? N0(ago) + " s" : N0(ago / 60) + " min") + " · −" + N0(TrimMB) + " MB");
            }
            return l.ToArray();
        }
    }
}
