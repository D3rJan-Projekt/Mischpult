using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.1 – Verlauf nach einem Neustart behalten (Datei „verlauf.json“ neben den Einstellungen) und A/B-Vergleich:
    /// zwei Staende merken und per Klick hin- und herschalten. Beide Schalter zuerst aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private double _histSaveAt510 = -1;
        private bool _histLoaded510;
        private int _abCur510 = -1;   // -1 keiner, 0 = A, 1 = B

        internal static string HistPath510() => Path.Combine(MixerSettings.Folder, "verlauf.json");

        private static DataContractJsonSerializer HistSer510() =>
            new DataContractJsonSerializer(typeof(HistFile510), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });

        /// <summary>Nach einer Aenderung am Verlauf: in 3 s speichern (mehrere Aenderungen = einmal schreiben).</summary>
        private void HistDirty510()
        {
            if (_settings.UndoOn && _settings.UndoKeepOn && !_demo) _histSaveAt510 = Now + 3.0;
        }

        private void TickHist510(double now)
        {
            if (!_histLoaded510 && _settings.UndoOn && _settings.UndoKeepOn) { _histLoaded510 = true; LoadHist510(); }
            if (_histSaveAt510 >= 0 && now >= _histSaveAt510) { _histSaveAt510 = -1; SaveHist510(); }
        }

        internal static HistFile510 BuildHist510(IList<UndoEntry500> hist, int pos)
        {
            var f = new HistFile510 { Pos = pos, States = new List<Dictionary<string, float[]>>(), Entries = new List<HistEntry510>() };
            var idx = new Dictionary<MixState500, int>();
            int Of(MixState500 s)
            {
                if (s == null) return -1;
                if (idx.TryGetValue(s, out int i)) return i;
                f.States.Add(s.V.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => (float)Math.Round(x, 4)).ToArray()));
                idx[s] = f.States.Count - 1;
                return f.States.Count - 1;
            }
            foreach (var e in hist)
                f.Entries.Add(new HistEntry510 { When = e.When.ToString("s", CultureInfo.InvariantCulture), Src = e.Src, Text = e.Text, B = Of(e.Before), A = Of(e.After) });
            return f;
        }

        internal static List<UndoEntry500> ReadHist510(HistFile510 f, out int pos)
        {
            pos = 0;
            var l = new List<UndoEntry500>();
            if (f?.States == null || f.Entries == null) return l;
            var states = f.States.Select(d =>
            {
                var s = new MixState500();
                if (d != null) foreach (var kv in d) if (kv.Key != null && kv.Value != null) s.V[kv.Key] = kv.Value;
                return s;
            }).ToList();
            foreach (var e in f.Entries)
            {
                if (e == null || e.B < 0 || e.A < 0 || e.B >= states.Count || e.A >= states.Count) continue;
                DateTime.TryParse(e.When, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime w);
                l.Add(new UndoEntry500 { When = w, Src = e.Src ?? "PC", Text = e.Text ?? "Änderung", Before = states[e.B], After = states[e.A] });
            }
            while (l.Count > HistMax500) l.RemoveAt(0);
            pos = Math.Max(0, Math.Min(l.Count, f.Pos));
            return l;
        }

        private void SaveHist510()
        {
            if (!_settings.UndoOn || !_settings.UndoKeepOn || _demo) return;
            try
            {
                var f = BuildHist510(_hist500, _pos500);
                string p = HistPath510();
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                using (var ms = new MemoryStream())
                {
                    HistSer510().WriteObject(ms, f);
                    File.WriteAllBytes(p + ".neu", ms.ToArray());
                }
                if (File.Exists(p)) File.Delete(p);
                File.Move(p + ".neu", p);
            }
            catch { }
        }

        private void LoadHist510()
        {
            if (_demo || _hist500.Count > 0) return;
            try
            {
                string p = HistPath510();
                if (!File.Exists(p)) return;
                HistFile510 f;
                using (var fs = File.OpenRead(p)) f = (HistFile510)HistSer510().ReadObject(fs);
                var l = ReadHist510(f, out int pos);
                if (l.Count == 0) return;
                _hist500.AddRange(l);
                _pos500 = pos;
                if (_pos500 < _hist500.Count) _hist500.RemoveRange(_pos500, _hist500.Count - _pos500);   // was rueckgaengig war, faellt beim Neustart weg
                UndoChanged500();
            }
            catch { }
        }

        private void DeleteHist510()
        {
            try { var p = HistPath510(); if (File.Exists(p)) File.Delete(p); } catch { }
        }

        // ================================================================ A/B-Vergleich

        private static MixState500 AbState510(Dictionary<string, float[]> d)
        {
            if (d == null || d.Count == 0) return null;
            var s = new MixState500();
            foreach (var kv in d) if (kv.Key != null && kv.Value != null) s.V[kv.Key] = kv.Value;
            return s;
        }

        private static Dictionary<string, float[]> AbDict510(MixState500 s) => s.V.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => (float)Math.Round(x, 4)).ToArray());

        internal void AbStore510(int slot)
        {
            if (!_settings.AbOn) return;
            var d = AbDict510(Capture500());
            if (slot == 0) _settings.AbA = d; else _settings.AbB = d;
            _abCur510 = slot;
            ScheduleSave();
            ShowOsd("A/B-Vergleich", (slot == 0 ? "A" : "B") + " gemerkt" + (slot == 0 && _settings.AbB == null ? " – jetzt ändern und B merken" : ""), -1, Theme.Accent);
            AbChanged510();
        }

        internal void AbRecall510(int slot)
        {
            if (!_settings.AbOn) return;
            var s = AbState510(slot == 0 ? _settings.AbA : _settings.AbB);
            if (s == null) { ShowOsd("A/B-Vergleich", (slot == 0 ? "A" : "B") + " ist noch leer", -1, Theme.TextDim); return; }
            Flush500();
            Apply500(s);
            _abCur510 = slot;
            ShowOsd("A/B-Vergleich", slot == 0 ? "A" : "B", -1, slot == 0 ? Theme.Accent : Theme.LedGreen);
            AbChanged510();
        }

        /// <summary>Ein Knopf fuer alles: erst A merken, dann B merken, danach zwischen A und B wechseln.</summary>
        internal void AbSwitch510()
        {
            if (!_settings.AbOn) return;
            if (_settings.AbA == null) { AbStore510(0); return; }
            if (_settings.AbB == null) { AbStore510(1); return; }
            AbRecall510(_abCur510 == 0 ? 1 : 0);
        }

        internal void AbClear510()
        {
            _settings.AbA = null; _settings.AbB = null; _abCur510 = -1;
            ScheduleSave();
            ShowOsd("A/B-Vergleich", "gelöscht", -1, Theme.TextDim);
            AbChanged510();
        }

        private void AbChanged510()
        {
            RefreshTopKeys400();
            _sideSig500 = null;
            _nextRemoteState = 0; _nextStudioState470 = 0;
        }

        private string AbKeyText510 => _settings.AbA == null ? "A/B" : _settings.AbB == null ? "→B" : _abCur510 == 1 ? "B" : _abCur510 == 0 ? "A" : "A/B";

        private void AddTopKeys510(List<TopKey> l)
        {
            if (!_settings.AbOn) return;
            string tip = _settings.AbA == null ? "A/B-Vergleich: Klick = jetzigen Stand als A merken"
                : _settings.AbB == null ? "Klick = jetzigen Stand als B merken (vorher etwas ändern)"
                : "Klick = zwischen A und B wechseln (gerade: " + (_abCur510 == 1 ? "B" : _abCur510 == 0 ? "A" : "keiner") + ")";
            l.Add(new TopKey { Id = "ab", Text = AbKeyText510, Width = 38, Priority = 4, On = _abCur510 >= 0 && _settings.AbB != null, Lit = _abCur510 == 1 ? Theme.LedGreen : Theme.Accent, Tip = tip + "\nRechtsklick: A/B-Menü" });
        }

        private bool OnTopKey510(string id, bool right, System.Drawing.Point screen)
        {
            if (id != "ab") return false;
            if (!right) { AbSwitch510(); return true; }
            ShowAbMenu510(screen);
            return true;
        }

        internal void ShowAbMenu510(System.Drawing.Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("A/B-Vergleich"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Jetzigen Stand als A merken", null, (s, e) => AbStore510(0)) { Checked = _settings.AbA != null });
            m.Items.Add(new ToolStripMenuItem("Jetzigen Stand als B merken", null, (s, e) => AbStore510(1)) { Checked = _settings.AbB != null });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("A laden", null, (s, e) => AbRecall510(0)) { Enabled = _settings.AbA != null, Checked = _abCur510 == 0 });
            m.Items.Add(new ToolStripMenuItem("B laden", null, (s, e) => AbRecall510(1)) { Enabled = _settings.AbB != null, Checked = _abCur510 == 1 });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("A und B löschen", null, (s, e) => AbClear510()) { Enabled = _settings.AbA != null || _settings.AbB != null });
            m.Show(screen);
        }

        private void AppendAb510(StringBuilder sb)
        {
            if (!_settings.AbOn) return;
            sb.Append(",\"ab\":{\"a\":").Append(_settings.AbA != null ? "true" : "false").Append(",\"b\":").Append(_settings.AbB != null ? "true" : "false")
              .Append(",\"cur\":").Append(J(_abCur510 == 0 ? "A" : _abCur510 == 1 ? "B" : null)).Append('}');
        }

        private void AddHotkeyActionsAb510(List<HotkeyAction> list)
        {
            if (!_settings.AbOn) return;
            list.Add(new HotkeyAction("ab.switch", "A/B: merken bzw. umschalten", "Allgemein"));
            list.Add(new HotkeyAction("ab.a", "A/B: jetzigen Stand als A merken", "Allgemein"));
            list.Add(new HotkeyAction("ab.b", "A/B: jetzigen Stand als B merken", "Allgemein"));
        }

        private bool ExecuteHotkeyAb510(string action)
        {
            switch (action)
            {
                case "ab.switch": AbSwitch510(); return true;
                case "ab.a": AbStore510(0); return true;
                case "ab.b": AbStore510(1); return true;
            }
            return false;
        }

        private void AddUndo510(SPage p)
        {
            p.Toggle("Verlauf nach einem Neustart behalten", "Der Verlauf wird in „verlauf.json“ bei den Einstellungen gespeichert – nach einem Neustart des PCs geht Strg+Z noch auf die Änderungen von vorher zurück (bis 150 Schritte).",
                () => _settings.UndoKeepOn, v => { _settings.UndoKeepOn = v; if (v) { _histLoaded510 = true; SaveHist510(); } else DeleteHist510(); ScheduleSave(); })
                .Enabled = () => _settings.UndoOn;
            p.Toggle("A/B-Vergleich", "Zwei Stände merken und per Klick hin- und herschalten, um zu hören, was besser klingt. Oben kommt die Taste A/B dazu: 1. Klick merkt A, dann etwas ändern, 2. Klick merkt B, danach wechselt jeder Klick. Rechtsklick: Menü. Auch per Tastenkürzel, in der Studio-Leiste und über die Schnittstelle.",
                () => _settings.AbOn, v => { _settings.AbOn = v; if (!v) _abCur510 = -1; AbChanged510(); ScheduleSave(); });
        }
    }
}
