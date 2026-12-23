using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Mischpult.Audio;
using Mischpult.Native;

namespace Mischpult.UI
{
    internal sealed partial class MixerForm
    {
        // ================================================================ 5.14.1: Pegel laufen nie hinter dem Ton her
        // Bis 5.14 warteten im Gleichschritt alle Pegel auf den spaetesten – mit ZG01 (ueber ZGDeck 100–250 ms spaeter) hingen
        // dann Kanaele, Ausgaenge, Spektrum und VU-Fenster hinter dem Ton. Jetzt geben die Windows-Ausgaenge den Takt vor (das ist,
        // was man hoert): sie warten nie. Nur wer frueher kommt (Kanaele auf dem EQ-Weg), wird bis dahin angehalten.

        /// <summary>Hoechstens so lange wartet ein Pegel, der frueher kommt als der Ton.</summary>
        internal const int MaxWait5141 = 120;

        /// <summary>Verzoegerung je Gruppe (ms) ohne Nachlauf. lagCh/lagZg: Abstand zu den Ausgaengen, positiv = spaeter, NaN = unbekannt.</summary>
        internal static void Delays5141(double lagCh, double lagZg, out int dOut, out int dCh, out int dZg)
        {
            dOut = 0;
            dCh = double.IsNaN(lagCh) ? 0 : (int)Math.Max(0, Math.Min(MaxWait5141, -lagCh));
            dZg = double.IsNaN(lagZg) ? 0 : (int)Math.Max(0, Math.Min(MaxWait5141, -lagZg));
        }

        /// <summary>Laufen VOICE oder GAME gerade schon sofort (5.9.2)? Dann muss auch „auf den spaetesten warten“ nicht auf das ZG01 warten.</summary>
        private bool ZgInstant5141 => !_settings.Zg01NowOff && (_nowVoice592.Valid || _nowGame592.Valid);

        private void SetSyncWait5141(bool on)
        {
            _settings.SyncWaitOn = on;
            _nextEst581 = 0;   // gleich neu verteilen
            ScheduleSave();
        }

        // ---------------------------------------------------------------- „Alle Pegel sofort“

        /// <summary>Anzeige-Schalter setzen: mit „Alle Pegel sofort“ ohne Verzoegerung und Nachlauf, sonst wie eingestellt.</summary>
        private void ApplyMeterNow5141()
        {
            bool on = _settings.MeterNowOn;
            StripBase.MeterDelayMs = on ? 0 : MixerSettings.MeterDelayValues[Math.Max(0, Math.Min(MixerSettings.MeterDelayValues.Length - 1, _settings.MeterDelay))];
            MeterBallistics.Fall = on ? 3 : _settings.MeterFall ?? 1;
            MeterBallistics.OutFall = on ? -1 : _settings.MeterOutFall ?? -1;
            MeterBallistics.Mode = on ? 0 : _settings.MeterMode;
            MeterBallistics.OutMode = on ? -1 : _settings.MeterOutMode ?? -1;
            MeterBallistics.SmoothRise = !on && SmoothOn && _settings.LowLatencyOff;
            LevelFlow.FastPoll = on || !_settings.LowLatencyOff;
            LevelFlow.ChannelFast = on || !_settings.ChannelFastOff;
            bool soft = !on && !_settings.Zg01SmoothOff;
            if (ZgDeckClient.Smooth583 != soft) { ZgDeckClient.Smooth583 = soft; if (_settings.Zg01On) _zg540?.Subscribe583(); }
            Backend.SetRealtime((on || !_settings.MeterRealtimeOff) && !_bgSaving);
            if (on && _syncOut581 >= 0) ApplySync581(0, 0, 0);
        }

        /// <summary>Nach dem Aendern einer Pegel-Einstellung: „Alle Pegel sofort“ bleibt bestimmend.</summary>
        private void KeepMeterNow5141() { if (_settings.MeterNowOn) ApplyMeterNow5141(); }

        internal void SetMeterNow5141(bool on)
        {
            _settings.MeterNowOn = on;
            ApplyMeterNow5141();
            _nextEst581 = 0;
            ScheduleSave();
        }

        /// <summary>Was die Pegel gerade absichtlich spaeter zeigt.</summary>
        internal string DelayText5141()
        {
            if (_settings.MeterNowOn) return "nichts verzögert";
            var parts = new List<string>();
            if (StripBase.MeterDelayMs > 0) parts.Add("„Pegel an den Ton anpassen“ hält alle " + StripBase.MeterDelayMs + " ms zurück");
            if (_syncOut581 >= 0)
            {
                if (_syncOut581 > 0) parts.Add("Gleichschritt: Ausgänge +" + _syncOut581 + " ms");
                if (_syncCh581 > 0) parts.Add("Gleichschritt: Kanäle +" + _syncCh581 + " ms" + (_syncOut581 > 0 ? "" : " (bis der Ton am Ausgang ist)"));
                if (_settings.Zg01On && _syncZg581 > 0) parts.Add("Gleichschritt: ZG01 +" + _syncZg581 + " ms");
            }
            return parts.Count == 0 ? "nichts verzögert" : string.Join(" · ", parts);
        }

        private void AddMeterNow5141(SPage p)
        {
            p.Toggle("Alle Pegel sofort", () => "Ein Schalter gegen alles, was Pegel später zeigt oder nachlaufen lässt: übergeht „Pegel an den Ton anpassen“, „Pegel im Gleichschritt“, „ZG01-Pegel weich“, " +
                    "Mittelwert und langsamen Rücklauf – die Pegel folgen dem Ton direkt und zappeln dafür mehr. Deine Einstellungen darunter bleiben gemerkt und gelten beim Ausschalten wieder. " +
                    "Auch im Schnellmenü (Rechtsklick auf OPTIONEN). Standard aus.\nGerade: " + DelayText5141() + ".",
                () => _settings.MeterNowOn, v => SetMeterNow5141(v));
        }

        private void AddSyncWait5141(SPage p)
        {
            p.Toggle("Gleichschritt: auf den spätesten warten", "Aus (Standard seit 5.14.1): Die Ausgänge geben den Takt vor und warten nie – kein Pegel läuft hinter dem Ton her. Was früher kommt (Kanäle auf dem EQ-Weg), wartet höchstens " + MaxWait5141 +
                    " ms. An = wie bis 5.14: alle warten auf den spätesten Pegel, z. B. auf das ZG01 – dann laufen alle genau zusammen, aber bis zu 250 ms hinter dem Ton.",
                () => _settings.SyncWaitOn, v => SetSyncWait5141(v)).Visible = () => _settings.MeterSyncOn && !_settings.MeterNowOn;
        }

        private void AddMenu5141(ContextMenuStrip m) =>
            m.Items.Add(new ToolStripMenuItem("Alle Pegel sofort", null, (s, e) => SetMeterNow5141(!_settings.MeterNowOn))
            { Checked = _settings.MeterNowOn, ToolTipText = "Gerade: " + DelayText5141() });
    }
}
