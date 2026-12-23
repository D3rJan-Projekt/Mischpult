using System;
using System.Globalization;
using Mischpult.Audio;
using Mischpult.Native;

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // ================================================================ 5.9.2: ZG01-Pegel sofort
        // Die ZG01-Pegel kommen ueber ZGDeck (USB abfragen, senden, 5.8.3 weich) – sichtbar spaeter als die Windows-Pegel.
        // Fuer MIC, VOICE und GAME gibt es denselben Ton schon frueher am PC: am Windows-Geraet des ZG01 (Lautsprecher = GAME,
        // Voice = VOICE, Mikrofon = MIC). Mischpult misst laufend, wie viel spaeter und wie viel lauter/leiser der ZG01-Pegel
        // ist (Korrelation wie beim Gleichschritt), und zeigt dann max(ZG01-Pegel, Windows-Pegel + Abstand in dB):
        // der Anstieg (seit 5.14.1 auch das Abfallen) kommt sofort, alles, was nur am ZG01 ankommt (Line-In, Konsole …), zeigt der ZG01-Pegel weiter.
        // Nur wenn beide sicher zusammenpassen; nach einer Regler- oder Lautstaerke-Aenderung wird neu gemessen.

        private sealed class ZgNow592
        {
            public readonly LagMeter581 Lag = new LagMeter581();
            public bool Valid;           // Abstand sicher gemessen
            public double GainDb;        // ZG01 minus Windows (dB)
            public double LagMs;         // so viel spaeter kommt der ZG01-Pegel
            public double Quality;
            public string DevId;         // welches Windows-Geraet
            public double Key = double.NaN;   // Regler/Lautstaerke – aendert es sich, neu messen
            public double ZActiveAt = -100, POnsetAt = -100;
            public bool PActive;
            // 5.14.1: was der ZG01-Pegel hoechstens noch vom frueheren Windows-Ton zeigen kann (haelt Abstand + 150 ms, faellt dann 20 dB/s)
            public double EnvDb = -127, EnvHold = -100, EnvAt = double.NaN;
            public void NoteEnv(double now, double p)
            {
                double dt = double.IsNaN(EnvAt) ? 0 : Math.Max(0, Math.Min(1, now - EnvAt));
                EnvAt = now;
                if (p >= EnvDb) { EnvDb = p; EnvHold = now + LagMs / 1000.0 + 0.15; }
                else if (now > EnvHold) EnvDb = Math.Max(p, EnvDb - 20.0 * dt);
            }
            public void Reset() { Lag.Reset(); Valid = false; EnvDb = -127; EnvHold = -100; EnvAt = double.NaN; }
        }

        private readonly ZgNow592 _nowSelf592 = new ZgNow592(), _nowVoice592 = new ZgNow592(), _nowGame592 = new ZgNow592();
        private double _nextNow592;

        private static bool HasZg592(DeviceState d) =>
            d != null && ((d.FullName ?? "").IndexOf("ZG01", StringComparison.OrdinalIgnoreCase) >= 0 || (d.Name ?? "").IndexOf("ZG01", StringComparison.OrdinalIgnoreCase) >= 0);

        private static bool IsVoiceName592(DeviceState d)
        {
            string n = ((d.Name ?? "") + " " + (d.FullName ?? "")).ToLowerInvariant();
            return n.Contains("voice") || n.Contains("chat");
        }

        /// <summary>Windows-Ausgang des ZG01 fuer VOICE (voice=true) bzw. GAME.</summary>
        private DeviceState ZgDevice592(bool voice)
        {
            DeviceState pick = null;
            if (_snap?.Devices == null) return null;
            foreach (var d in _snap.Devices)
            {
                if (!HasZg592(d) || IsVoiceName592(d) != voice) continue;
                if (pick != null) return null;   // mehrere passen: lieber nichts vorziehen
                pick = d;
            }
            return pick;
        }

        private static float Db592(float lin) => lin <= 0.000001f ? -127f : 20f * (float)Math.Log10(lin);

        /// <summary>Jedes Bild nach Take581: Show* fuer die Zuege setzen.</summary>
        private void Now592(double now)
        {
            var z = _zg540;
            if (z == null) return;
            bool on = !_settings.Zg01NowOff && z.Connected && z.Device;
            var mic = _snap?.Mic;
            DeviceState dv = on ? ZgDevice592(true) : null, dg = on ? ZgDevice592(false) : null, dm = on && HasZg592(mic) ? mic : null;
            Chan592(_nowSelf592, now, z.FrameSelf, z.ShowSelf, dm, z.Self + (z.Muted ? 1000 : 0) + (dm != null ? Math.Round(dm.VolumeDb, 1) * 7 : 0), dm != null && !dm.Mute && !z.Muted);
            Chan592(_nowVoice592, now, z.FrameVoice, z.ShowVoice, dv, z.Voice + (dv != null ? Math.Round(dv.VolumeDb, 1) * 7 : 0), dv != null && !dv.Mute && z.Voice > 0);
            Chan592(_nowGame592, now, z.FrameGame, z.ShowGame, dg, z.Game + (dg != null ? Math.Round(dg.VolumeDb, 1) * 7 : 0), dg != null && !dg.Mute && z.Game > 0);
            if (now >= _nextNow592)
            {
                _nextNow592 = now + 1.0;
                Measure592(_nowSelf592); Measure592(_nowVoice592); Measure592(_nowGame592);
            }
        }

        private void Chan592(ZgNow592 c, double now, float[] frame, float[] show, DeviceState d, double key, bool allowed)
        {
            show[0] = frame[0]; show[1] = frame[1];
            if (d == null) { if (c.DevId != null) { c.DevId = null; c.Reset(); } return; }
            if (c.DevId != d.Id || !(Math.Abs(key - c.Key) < 0.01))   // anderes Geraet, Regler oder Lautstaerke: neu messen
            {
                c.DevId = d.Id; c.Key = key; c.Reset();
            }
            float sl = d.PeakL, sr = d.PeakR;
            float zLin = Math.Max(frame[0], frame[1]) <= -90f ? 0f : (float)Math.Pow(10.0, Math.Max(frame[0], frame[1]) / 20.0);
            c.Lag.Add(now, Math.Max(sl, sr), zLin);
            if (Math.Max(frame[0], frame[1]) > -60f) c.ZActiveAt = now;
            if (!c.Valid || !allowed) { c.PActive = false; return; }
            float pl = Db592(sl) + (float)c.GainDb, pr = Db592(sr) + (float)c.GainDb;
            bool pAct = Math.Max(pl, pr) > -60f;
            if (pAct && !c.PActive) c.POnsetAt = now;
            c.PActive = pAct;
            c.NoteEnv(now, Math.Max(-127f, Math.Max(pl, pr)));
            bool echo = Math.Max(frame[0], frame[1]) <= c.EnvDb + 4.0;   // 5.14.1: nur der aeltere Windows-Ton, nichts Eigenes vom ZG01
            if (!pAct)
            {
                if (echo) { show[0] = Math.Max(-127f, pl); show[1] = Math.Max(-127f, pr); }   // Ton am PC ist weg: nicht nachlaufen
                return;
            }
            // Schutz: kommt am ZG01 trotz Windows-Ton nichts an (stumm geschaltet, anders geroutet), nicht vorziehen
            double wait = c.LagMs / 1000.0 + 0.3;
            if (now - c.ZActiveAt > wait && now - c.POnsetAt > wait) return;
            if (echo) { show[0] = Math.Min(0f, pl); show[1] = Math.Min(0f, pr); return; }   // auch beim Abfallen genau mit dem Ton
            show[0] = Math.Max(show[0], Math.Min(0f, pl));
            show[1] = Math.Max(show[1], Math.Min(0f, pr));
        }

        private static void Measure592(ZgNow592 c)
        {
            if (c.DevId == null) return;
            var k = c.Lag.Estimate(-5, 40, out double q);
            c.Quality = q;
            if (k == null)
            {
                if (!double.IsNaN(q) && q > -1 && q < 0.35 && q != 0) c.Valid = false;   // Bewegung, aber passt nicht zusammen
                return;
            }
            double off = c.Lag.OffsetDb(k.Value);
            if (double.IsNaN(off)) return;
            c.LagMs = Math.Max(0, k.Value * 10);
            c.GainDb = Math.Max(-60, Math.Min(20, off));
            c.Valid = true;
        }

        private void SetZgNow592(bool on)
        {
            _settings.Zg01NowOff = !on;
            _nowSelf592.Reset(); _nowVoice592.Reset(); _nowGame592.Reset();
            ScheduleSave();
        }

        /// <summary>Fuer Bild-Statistik und Einstellungen: was gerade vorgezogen wird.</summary>
        private string ZgNowText592()
        {
            if (_settings.Zg01NowOff) return "aus";
            string One(string n, ZgNow592 c) => n + " " + (c.DevId == null ? "–" : c.Valid ? "✓ " + c.LagMs.ToString("0", CultureInfo.InvariantCulture) + " ms" : "misst");
            return One("MIC", _nowSelf592) + " · " + One("VOICE", _nowVoice592) + " · " + One("GAME", _nowGame592);
        }
    }
}
