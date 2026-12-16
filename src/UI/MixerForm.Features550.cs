using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.5: Ausgaenge sortieren wie die Kanaele (auch ZG01, Stream und Mikro), ANSICHT in der Studio-Leiste
    /// (alle / nur Eingaenge / nur Ausgaenge), Liste aller Zuege in der Studio-Leiste (Klick zeigt, Auge blendet aus,
    /// Ziehen verschiebt) und eine Beschreibung fuer jeden Zug (ganz unten, wie Klebeband am Pult).
    /// </summary>
    internal sealed partial class MixerForm
    {
        // ================================================================ Reihenfolge der Ausgaenge

        /// <summary>Nach der gespeicherten Reihenfolge – was dort nicht steht, bleibt in seiner Reihenfolge hinten.</summary>
        private List<T> SortOutputs550<T>(List<T> items, Func<T, string> key)
        {
            var order = _settings.OutputOrder;
            if (order == null || order.Count == 0 || items.Count < 2) return items;
            var idx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < order.Count; i++) if (!idx.ContainsKey(order[i])) idx[order[i]] = i;
            return items.Select((x, i) => new { x, i, k = key(x) is string s && idx.TryGetValue(s, out int p) ? p : order.Count + i })
                        .OrderBy(a => a.k).ThenBy(a => a.i).Select(a => a.x).ToList();
        }

        /// <summary>Ausgaenge per Maus verschoben.</summary>
        private void OnOutputsReordered550(List<Control> order)
        {
            SaveOutputOrder550(order.OfType<StripBase>().Select(s => s.BridgeKey).Where(k => k != null).ToList());
            SyncOutputs();
            _sideSig500 = null;
            ScheduleSave();
        }

        /// <summary>Neue Reihenfolge merken – Zuege, die gerade nicht da sind, bleiben hinter ihrem bisherigen Vorgaenger.</summary>
        internal void SaveOutputOrder550(List<string> keys)
        {
            var res = new List<string>(keys);
            string prev = null;
            foreach (var k in _settings.OutputOrder ?? new List<string>())
            {
                if (res.Contains(k, StringComparer.OrdinalIgnoreCase)) { prev = k; continue; }
                int at = prev == null ? 0 : res.FindIndex(x => string.Equals(x, prev, StringComparison.OrdinalIgnoreCase)) + 1;
                res.Insert(Math.Max(0, Math.Min(res.Count, at)), k);
                prev = k;
            }
            _settings.OutputOrder = res;
        }

        /// <summary>Ausgang eins nach links (−1) oder rechts (+1).</summary>
        private void MoveOutput550(string key, int dir)
        {
            var keys = _outputHost.Items.OfType<StripBase>().Select(s => s.BridgeKey).Where(k => k != null).ToList();
            int i = keys.FindIndex(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)), j = i + dir;
            if (i < 0 || j < 0 || j >= keys.Count) return;
            keys.RemoveAt(i);
            keys.Insert(j, key);
            SaveOutputOrder550(keys);
            SyncOutputs();
            _sideSig500 = null;
            ScheduleSave();
        }

        /// <summary>„Nach links/rechts schieben“ fuer einen Ausgangszug.</summary>
        private void AddOutputMoveItems550(ToolStripItemCollection items, StripBase s)
        {
            string key = s?.BridgeKey;
            if (key == null || s.Parent != _outputHost) return;
            var keys = _outputHost.Items.OfType<StripBase>().Select(x => x.BridgeKey).ToList();
            int i = keys.IndexOf(key);
            if (i < 0 || keys.Count < 2) return;
            items.Add(new ToolStripMenuItem("Nach links schieben", null, (o, e) => MoveOutput550(key, -1)) { Enabled = i > 0 });
            items.Add(new ToolStripMenuItem("Nach rechts schieben", null, (o, e) => MoveOutput550(key, +1)) { Enabled = i < keys.Count - 1 });
        }

        /// <summary>Ausgaenge im Ausgangsbereich verschieben (abschaltbar).</summary>
        private string OutputKind550(Control c) => !_settings.OutputDragOff && c is StripBase ? "out" : null;

        // ================================================================ Ausgeblendete Zuege

        private bool HiddenKey550(string key) => key != null && _settings.HiddenStrips != null && _settings.HiddenStrips.Contains(key, StringComparer.OrdinalIgnoreCase);

        /// <summary>Gruppe, Master, Stream oder ZG01 ausgeblendet?</summary>
        internal bool StripHidden550(StripBase s) => HiddenKey550(s?.BridgeKey);

        private bool IsHidden550(string key)
        {
            if (key == "mic") return _settings.HideMic;
            if (key.StartsWith("ch:")) return _settings.Channels.FirstOrDefault(c => "ch:" + c.Id == key)?.Hidden ?? false;
            if (key.StartsWith("out:")) return _settings.HiddenOutputs.Contains(key.Substring(4), StringComparer.OrdinalIgnoreCase);
            return HiddenKey550(key);
        }

        /// <summary>Auge in der Liste: Zug aus- oder einblenden.</summary>
        private void ToggleHidden550(string key)
        {
            if (key == null) return;
            if (key == "mic") SetMicVisible(_settings.HideMic);
            else if (key.StartsWith("ch:"))
            {
                var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == key);
                if (c == null) return;
                if (!c.Hidden && _settings.Channels.Count(x => !x.Hidden) <= 1) { ShowOsd("Ausblenden", "Ein Kanal muss bleiben", -1, Theme.SoloAmber); return; }
                SetChannelHidden(c, !c.Hidden);
            }
            else if (key.StartsWith("out:"))
            {
                string id = key.Substring(4);
                if (_settings.HiddenOutputs.Contains(id, StringComparer.OrdinalIgnoreCase)) _settings.HiddenOutputs.RemoveAll(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
                else _settings.HiddenOutputs.Add(id);
                SyncOutputs();
                ScheduleSave();
            }
            else
            {
                if (HiddenKey550(key)) _settings.HiddenStrips.RemoveAll(x => string.Equals(x, key, StringComparison.OrdinalIgnoreCase));
                else _settings.HiddenStrips.Add(key);
                if (key.StartsWith("grp:")) BuildChannelStrips(); else SyncOutputs();
                ScheduleSave();
            }
            _sideSig500 = null;
            _nextSide500 = 0;
        }

        // ================================================================ ANSICHT: alle / nur Eingaenge / nur Ausgaenge

        /// <summary>Was gerade im Pult steht: 0 alles, 1 nur Eingaenge (Kanaele, Gruppen), 2 nur Ausgaenge.</summary>
        internal int View550 => _settings.StudioUiOn && !_settings.StudioViewKeysOff ? _settings.StudioView : 0;

        internal void SetView550(int v)
        {
            if (v < 0 || v > 2) v = 0;
            _settings.StudioView = v;
            ApplyView550();
            _sideSig500 = null;
            _nextSide500 = 0;
            ScheduleSave();
        }

        private void ApplyView550()
        {
            if (_channelHost == null || _outputHost == null || _divider == null) return;
            int v = View550;
            bool showIn = v != 2, showOut = v != 1;
            bool fill = !showIn;
            if (_channelHost.Visible == showIn && _outputHost.Visible == showOut && (_outputHost.Dock == DockStyle.Fill) == fill && _divider.Visible == (showIn && showOut)) return;
            SuspendLayout();
            _channelHost.Visible = showIn;
            _outputHost.Visible = showOut;
            _divider.Visible = showIn && showOut;
            _outputHost.Dock = fill ? DockStyle.Fill : DockStyle.Right;
            ResumeLayout(true);
            UpdateOutputHostWidth();
            try { BridgeLayoutChanged(); } catch { }
            MarkBgDirty();
        }

        // ================================================================ Liste aller Zuege

        private sealed class StripRef550
        {
            public string Key, Name, Grp;
            public Color Color;
            public bool Hidden;
        }

        private StripBase StripOf550(string key) =>
            AllStrips550().FirstOrDefault(s => s != null && string.Equals(s.BridgeKey, key, StringComparison.OrdinalIgnoreCase));

        /// <summary>Alle Zuege, die es gerade gibt (auch ausgeblendete Gruppen und Ebenen).</summary>
        private IEnumerable<StripBase> AllStrips550()
        {
            foreach (var s in _channelStrips) yield return s;
            foreach (var g in _groupStrips) yield return g;
            yield return _mic;
            yield return _master;
            foreach (var o in _outputStrips.Values) yield return o;
            if (_streamStrip != null) yield return _streamStrip;
            foreach (var z in ZgStrips540) yield return z;
        }

        private StripRef550 MicRef550(string grp) => new StripRef550 { Key = "mic", Name = _mic.DisplayName, Color = _mic.ListColor550, Hidden = _settings.HideMic, Grp = grp };

        /// <summary>Eingaenge in Pult-Reihenfolge: Kanaele (mit dem Mikro dazwischen) und Gruppen.</summary>
        private List<StripRef550> InputRefs550()
        {
            var l = new List<StripRef550>();
            var mic = _settings.MicWithOutputs ? null : MicRef550("ch");
            bool placed = false;
            if (mic != null && _settings.MicAfter == "^") { l.Add(mic); placed = true; }
            foreach (var c in _settings.Channels)
            {
                if (InBank(_settings, c))
                    l.Add(new StripRef550 { Key = "ch:" + c.Id, Name = c.Name ?? "Kanal", Color = Color.FromArgb(255, Color.FromArgb(c.Color)), Hidden = c.Hidden, Grp = "ch" });
                if (mic != null && !placed && c.Id == _settings.MicAfter) { l.Add(mic); placed = true; }
            }
            if (mic != null && !placed) l.Add(mic);
            foreach (var g in _settings.Groups)
                l.Add(new StripRef550 { Key = "grp:" + g.Id, Name = g.Name ?? "Gruppe", Color = Color.FromArgb(255, Color.FromArgb(g.Color)), Hidden = HiddenKey550("grp:" + g.Id), Grp = "grp" });
            return l;
        }

        /// <summary>Alle Ausgaenge (auch ausgeblendete) in der Reihenfolge des Pults.</summary>
        private List<StripRef550> OutputRefs550()
        {
            var l = new List<StripRef550>();
            if (_settings.MicWithOutputs) l.Add(MicRef550("out"));
            if (!MultiOutput) l.Add(new StripRef550 { Key = "master", Name = _master.DisplayName, Color = CustomColor560("master") ?? Theme.Accent, Hidden = HiddenKey550("master"), Grp = "out" });
            else
                foreach (var d in _snap.Devices)
                {
                    _outputStrips.TryGetValue(d.Id, out var os);
                    l.Add(new StripRef550
                    {
                        Key = "out:" + d.Id, Name = os != null ? os.DisplayName : (d.Name ?? "Ausgang").ToUpperInvariant(),
                        Color = CustomColor560("out:" + d.Id) ?? (d.IsDefault ? Theme.Accent : Color.FromArgb(0x9a, 0xa1, 0xab)),
                        Hidden = _settings.HiddenOutputs.Contains(d.Id, StringComparer.OrdinalIgnoreCase), Grp = "out",
                    });
                }
            if (_settings.StreamOn) l.Add(new StripRef550 { Key = "stream", Name = _streamStrip?.DisplayName ?? "STREAM", Color = _streamStrip?.ListColor550 ?? ChannelStrip.StreamColor, Hidden = HiddenKey550("stream"), Grp = "out" });
            foreach (var z in ZgStrips540)
                l.Add(new StripRef550 { Key = z.BridgeKey, Name = z.DisplayName, Color = z.ListColor550, Hidden = HiddenKey550(z.BridgeKey), Grp = "out" });
            return SortOutputs550(l, r => r.Key);
        }

        private StudioSide500.Item ListEntry550(StripRef550 r) =>
            new StudioSide500.Item { Id = r.Key, Text = r.Name, Color = r.Color, Off = r.Hidden, Grp = r.Grp, On = _spot550 != null && _spot550.BridgeKey == r.Key, Sym = ShownIcon560(r.Key) };

        /// <summary>Eintraege der Liste – je nach ANSICHT alle, nur Eingaenge oder nur Ausgaenge.</summary>
        private List<StudioSide500.Item> StripListEntries550()
        {
            var e = new List<StudioSide500.Item>();
            int v = View550;
            if (v != 2)
            {
                var ins = InputRefs550();   // 5.6: auf- und zuklappen
                e.Add(new StudioSide500.Item { Kind = 2, Id = "lf:in", Text = _settings.ListFoldIn ? "EINGÄNGE · " + ins.Count : "EINGÄNGE", On = _settings.ListFoldIn });
                if (!_settings.ListFoldIn) e.AddRange(ins.Select(ListEntry550));
            }
            if (v != 1)
            {
                var outs = OutputRefs550();
                e.Add(new StudioSide500.Item { Kind = 2, Id = "lf:out", Text = _settings.ListFoldOut ? "AUSGÄNGE · " + outs.Count : "AUSGÄNGE", On = _settings.ListFoldOut });
                if (!_settings.ListFoldOut) e.AddRange(outs.Select(ListEntry550));
            }
            return e;
        }

        /// <summary>In der Liste gezogen: key landet vor bzw. hinter target (nur innerhalb derselben Art).</summary>
        internal void OnListMoved550(string key, string target, bool after)
        {
            if (key == null || target == null || key == target) return;
            var outs = OutputRefs550().Select(r => r.Key).ToList();
            if (outs.Contains(key) && outs.Contains(target))
            {
                outs.Remove(key);
                outs.Insert(outs.IndexOf(target) + (after ? 1 : 0), key);
                SaveOutputOrder550(outs);
                SyncOutputs();
            }
            else
            {
                var keys = InputRefs550().Select(r => r.Key).ToList();
                if (!keys.Contains(key) || !keys.Contains(target)) return;
                keys.Remove(key);
                keys.Insert(keys.IndexOf(target) + (after ? 1 : 0), key);
                ApplyInputOrder550(keys);
            }
            _sideSig500 = null;
            _nextSide500 = 0;
            ScheduleSave();
        }

        /// <summary>Reihenfolge der Eingaenge uebernehmen: Kanaele (Kanaele anderer Baenke bleiben auf ihrem Platz), Mikro, Gruppen.</summary>
        private void ApplyInputOrder550(List<string> keys)
        {
            ChannelStrip.Renaming?.EndRename(true);
            var listed = keys.Where(k => k.StartsWith("ch:")).Select(k => k.Substring(3)).ToList();
            var chans = _settings.Channels.ToList();
            var slots = new List<int>();
            for (int i = 0; i < chans.Count; i++) if (listed.Contains(chans[i].Id)) slots.Add(i);
            var ordered = listed.Select(id => chans.FirstOrDefault(c => c.Id == id)).Where(c => c != null).ToList();
            for (int j = 0; j < slots.Count && j < ordered.Count; j++) chans[slots[j]] = ordered[j];
            _settings.Channels.Clear();
            _settings.Channels.AddRange(chans);

            int mi = keys.IndexOf("mic");
            if (mi >= 0)
            {
                string prev = null;
                for (int j = mi - 1; j >= 0; j--) if (keys[j].StartsWith("ch:")) { prev = keys[j].Substring(3); break; }
                bool behindAll = !keys.Skip(mi + 1).Any(k => k.StartsWith("ch:"));
                _settings.MicAfter = behindAll ? null : prev ?? "^";
            }

            var groups = keys.Where(k => k.StartsWith("grp:")).Select(k => _settings.Groups.FirstOrDefault(g => "grp:" + g.Id == k)).Where(g => g != null).ToList();
            foreach (var g in _settings.Groups) if (!groups.Contains(g)) groups.Add(g);
            _settings.Groups.Clear();
            _settings.Groups.AddRange(groups);
            BuildChannelStrips();
        }

        // ---- Zug im Pult zeigen

        private StripBase _spot550;
        private System.Windows.Forms.Timer _spotTimer550;

        /// <summary>Klick in der Liste: Zug ins Bild holen und kurz hervorheben (ausgeblendet = wieder einblenden).</summary>
        internal void RevealStrip550(string key)
        {
            if (key == null) return;
            if (IsHidden550(key)) ToggleHidden550(key);
            var s = StripOf550(key);
            if (s == null) return;
            if (!(s.Parent is StripHost) && _layer510 != 0) SetLayer510(0);   // 5.1: auf einer anderen Ebene
            if (!(s.Parent is StripHost host)) return;
            if (!host.Visible && _settings.StudioView != 0) SetView550(0);
            host.ScrollIntoView(s);
            Spotlight550(s);
        }

        private void Spotlight550(StripBase s)
        {
            if (_spot550 != null && _spot550 != s && !_spot550.IsDisposed) _spot550.Spot550 = false;
            _spot550 = s;
            s.Spot550 = true;
            if (_spotTimer550 == null)
            {
                _spotTimer550 = new System.Windows.Forms.Timer { Interval = 1600 };
                _spotTimer550.Tick += (o, e) =>
                {
                    _spotTimer550.Stop();
                    if (_spot550 != null && !_spot550.IsDisposed) _spot550.Spot550 = false;
                    _spot550 = null;
                    _sideSig500 = null;
                };
            }
            _spotTimer550.Stop();
            _spotTimer550.Start();
            _sideSig500 = null;
        }

        private string NameOf550(string key)
        {
            var r = InputRefs550().Concat(OutputRefs550()).FirstOrDefault(x => x.Key == key);
            return r?.Name ?? StripOf550(key)?.DisplayName ?? key;
        }

        /// <summary>Taste „ZÜGE ▾“ (die Leiste ist zu niedrig fuer die Liste): alle Zuege als Menue.</summary>
        private void ShowStripMenu550()
        {
            var m = NewMenu();
            m.ShowCheckMargin = true;
            m.ShowImageMargin = false;
            foreach (var e in StripListEntries550())
            {
                if (e.Kind == 2) { if (m.Items.Count > 0) m.Items.Add(new ToolStripSeparator()); m.Items.Add(Header(e.Text)); continue; }
                string key = e.Id;
                var it = new ToolStripMenuItem(e.Text, null, (o, a) => RevealStrip550(key)) { Checked = !e.Off, ToolTipText = DescFor550(key) };
                it.MouseDown += (o, a) => { if (a.Button == MouseButtons.Right) { m.Close(); BeginInvoke(new Action(() => ShowListMenu550(key))); } };
                m.Items.Add(it);
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Liste im großen Fenster …", null, (o, a) => ShowAllStrips560()));   // 5.6
            m.Items.Add(Hint("Haken = im Pult · Klick: zeigen · Rechtsklick: Menü"));
            m.Show(Cursor.Position);
        }

        /// <summary>Rechtsklick auf einen Zug in der Liste.</summary>
        private void ShowListMenu550(string key)
        {
            var m = NewMenu();
            bool hidden = IsHidden550(key);
            m.Items.Add(Header(NameOf550(key)));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Bearbeiten (Name, Farbe, Icon, Beschreibung) …", null, (o, e) => BeginInvoke(new Action(() => EditStrip560(key)))) { Font = Theme.Ui(12f, FontStyle.Bold) });   // 5.6
            m.Items.Add(new ToolStripMenuItem("Im Pult zeigen", null, (o, e) => RevealStrip550(key)) { Enabled = !hidden });
            m.Items.Add(new ToolStripMenuItem(hidden ? "Einblenden" : "Ausblenden", null, (o, e) => ToggleHidden550(key)));
            m.Items.Add(new ToolStripMenuItem(DescFor550(key) == null ? "Beschreibung …" : "Beschreibung ändern …", null, (o, e) => BeginInvoke(new Action(() => EditDesc550(key)))) { Enabled = !_settings.DescOff });
            if (DescFor550(key) != null) m.Items.Add(new ToolStripMenuItem("Beschreibung löschen", null, (o, e) => SetDesc550(key, null)));
            var refs = OutputRefs550().Any(r => r.Key == key) ? OutputRefs550() : InputRefs550();
            string grp = refs.FirstOrDefault(r => r.Key == key)?.Grp;
            var same = refs.Where(r => r.Grp == grp).Select(r => r.Key).ToList();
            int i = same.IndexOf(key);
            if (i >= 0 && same.Count > 1)
            {
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(new ToolStripMenuItem("Nach oben (im Pult nach links)", null, (o, e) => OnListMoved550(key, same[i - 1], false)) { Enabled = i > 0 });
                m.Items.Add(new ToolStripMenuItem("Nach unten (im Pult nach rechts)", null, (o, e) => OnListMoved550(key, same[i + 1], true)) { Enabled = i < same.Count - 1 });
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Liste im großen Fenster …", null, (o, e) => ShowAllStrips560()));   // 5.6
            m.Items.Add(new ToolStripMenuItem("Liste aus der Leiste nehmen", null, (o, e) => { _settings.StudioListOff = true; _sideSig500 = null; ScheduleSave(); }));
            m.Show(Cursor.Position);
        }

        // ---- Studio-Leiste: Klicks und Hinweise

        private bool OnSide550(string id, bool right)
        {
            if (id.StartsWith("view:") && int.TryParse(id.Substring(5), out int v))
            {
                SetView550(right ? 0 : v == View550 && v != 0 ? 0 : v);   // nochmal = wieder alle
                return true;
            }
            if (id.StartsWith("li:"))
            {
                if (right) ShowListMenu550(id.Substring(3)); else RevealStrip550(id.Substring(3));
                return true;
            }
            if (id == "listmore") { ShowStripMenu550(); return true; }
            if (OnSide560(id, right)) return true;   // 5.6: auf-/zuklappen, bearbeiten, grosses Fenster
            if (id.StartsWith("lh:"))
            {
                if (right) ShowListMenu550(id.Substring(3)); else ToggleHidden550(id.Substring(3));
                return true;
            }
            return false;
        }

        private string SideTip550(string id)
        {
            if (id.StartsWith("view:"))
                return id == "view:1" ? "Nur die Eingänge (Kanäle, Gruppen, Mikro) – nochmal: wieder alle"
                     : id == "view:2" ? "Nur die Ausgänge (Geräte, Stream, ZG01) – sie bekommen das ganze Pult\nNochmal: wieder alle"
                     : "Eingänge und Ausgänge";
            if (id.StartsWith("lh:")) return IsHidden550(id.Substring(3)) ? "Ausgeblendet – Klick: wieder ins Pult" : "Im Pult – Klick: ausblenden (läuft weiter)";
            if (id == "listmore") return "Alle Züge (für die Liste ist die Leiste gerade zu niedrig)";
            string t560 = SideTip560(id);
            if (t560 != null) return t560;
            if (id.StartsWith("li:"))
            {
                string d = DescFor550(id.Substring(3));
                return (d != null ? d + "\n" : "") + "Klick: im Pult zeigen  ·  Ziehen: verschieben  ·  Rechtsklick: Menü";
            }
            return null;
        }

        /// <summary>Die beiden 5.5-Bausteine der Studio-Leiste.</summary>
        private bool AddSideBlock550(List<StudioSide500.Item> l, string id)
        {
            switch (id)
            {
                case "view":
                    if (_settings.StudioViewKeysOff) return true;
                    int v = View550;
                    l.Add(new StudioSide500.Item { Kind = 2, Text = "ANSICHT" });
                    l.Add(new StudioSide500.Item { Id = "view:0", Text = "ALLE", On = v == 0, Short = true });
                    l.Add(new StudioSide500.Item { Id = "view:1", Text = "EINGÄNGE", On = v == 1, Short = true });
                    l.Add(new StudioSide500.Item { Id = "view:2", Text = "AUSGÄNGE", On = v == 2, Short = true });
                    return true;
                case "list":
                    if (_settings.StudioListOff) return true;
                    l.Add(new StudioSide500.Item { Kind = 2, Text = "ZÜGE" });
                    l.Add(new StudioSide500.Item { Kind = 6, Id = "list", Entries = StripListEntries550() });
                    return true;
            }
            return false;
        }

        // ================================================================ Beschreibung fuer jeden Zug

        private string DescFor550(string key)
        {
            if (key == null || _settings.DescOff || _settings.StripDescs == null) return null;
            return _settings.StripDescs.TryGetValue(key, out var t) && !string.IsNullOrWhiteSpace(t) ? t : null;
        }

        /// <summary>Text unten im Zug (null = keiner).</summary>
        internal string DescOf550(StripBase s) => DescFor550(s?.BridgeKey);

        /// <summary>Zeile fuer Beschreibungen an, sobald ein Zug eine hat.</summary>
        private void UpdateDescRow550()
        {
            bool on = !_settings.DescOff && _settings.StripDescs != null && _settings.StripDescs.Count > 0;
            if (StripBase.DescRow == on) { RefreshStrips(); return; }
            StripBase.DescRow = on;
            RelayoutAllStrips();
            UpdateBridgeVisibility();   // die Zuege brauchen etwas mehr Hoehe
        }

        internal void SetDesc550(string key, string text)
        {
            if (key == null) return;
            text = text?.Replace("\r", "").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(text)) _settings.StripDescs.Remove(key);
            else _settings.StripDescs[key] = text.Length > MixerSettings.DescMax ? text.Substring(0, MixerSettings.DescMax) : text;
            UpdateDescRow550();
            _sideSig500 = null;
            ScheduleSave();
        }

        internal void BeginEditDesc550(StripBase s)
        {
            string key = s?.BridgeKey;
            if (key != null) BeginInvoke(new Action(() => EditDesc550(key)));
        }

        private void EditDesc550(string key)
        {
            if (key == null || _settings.DescOff) return;
            string name = NameOf550(key);
            string cur = _settings.StripDescs.TryGetValue(key, out var t) ? t : Suggest550(key) ?? "";
            using (var d = new InputDialog("Beschreibung", "Was macht „" + name + "“?", cur, MixerSettings.DescMax))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                SetDesc550(key, d.Value);
            }
        }

        /// <summary>Rechtsklick auf die Beschreibung.</summary>
        internal void ShowDescMenu550(StripBase s, Point screen)
        {
            string key = s?.BridgeKey;
            if (key == null) return;
            var m = NewMenu();
            m.Items.Add(new ToolStripMenuItem(DescFor550(key) == null ? "Beschreibung …" : "Beschreibung ändern …", null, (o, e) => BeginInvoke(new Action(() => EditDesc550(key)))));
            if (DescFor550(key) != null) m.Items.Add(new ToolStripMenuItem("Beschreibung löschen", null, (o, e) => SetDesc550(key, null)));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Vorschläge für alle Züge ohne Beschreibung", null, (o, e) => SuggestAll550()));
            m.Items.Add(new ToolStripMenuItem("Beschreibungen ausblenden", null, (o, e) => { _settings.DescOff = true; UpdateDescRow550(); ScheduleSave(); }));
            m.Show(screen);
        }

        /// <summary>„Beschreibung …“ im Rechtsklick-Menue eines Zugs.</summary>
        private void AddDescItem550(ToolStripItemCollection items, StripBase s)
        {
            string key = s?.BridgeKey;
            if (key == null) return;
            items.Add(new ToolStripMenuItem("Bearbeiten (Name, Farbe, Icon, Beschreibung) …", null, (o, e) => BeginInvoke(new Action(() => EditStrip560(key)))));   // 5.6
            if (_settings.DescOff) return;
            items.Add(new ToolStripMenuItem(DescFor550(key) == null ? "Beschreibung …" : "Beschreibung ändern …", null, (o, e) => BeginInvoke(new Action(() => EditDesc550(key))))
            { ToolTipText = "Eine Zeile ganz unten im Zug, z. B. „Fader = Chat im Kopfhörer“" });
        }

        /// <summary>Vorschlag fuer einen Zug (was der Fader macht bzw. was dort spielt).</summary>
        internal string Suggest550(string key)
        {
            if (key == null) return null;
            switch (key)
            {
                case "mic": return "Fader = dein Mikro für die anderen";
                case "master": return "Fader = Lautstärke von Windows";
                case "stream": return "Fader = was im Stream zu hören ist";
                case "zg:mic": return "Fader = dich selbst im Kopfhörer hören";
                case "zg:voice": return "Fader = Chat im Kopfhörer";
                case "zg:game": return "Fader = Spiel im Kopfhörer";
                case "zg:out": return "Kopfhörer oder Lautsprecher am ZG01";
                case "zg:fx": return "Effekte & Szenen · Fader = Hall";   // 5.7
            }
            if (key.StartsWith("ch:"))
            {
                var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == key);
                if (c == null) return null;
                if (c.IsCatchAll) return "Fader = alles ohne eigenen Kanal";
                var apps = (c.Apps ?? new List<string>()).Select(a => AppDisplayName(a)).Where(a => !string.IsNullOrEmpty(a)).Distinct().ToList();
                if (apps.Count == 0) return "Fader = " + c.Name;
                return "Fader = " + string.Join(", ", apps.Take(2)) + (apps.Count > 2 ? " …" : "");
            }
            if (key.StartsWith("grp:"))
            {
                var g = _settings.Groups.FirstOrDefault(x => "grp:" + x.Id == key);
                if (g == null) return null;
                var names = g.Members.Select(id => _settings.Channels.FirstOrDefault(c => c.Id == id)?.Name).Where(n => n != null).ToList();
                return names.Count == 0 ? "Fader = mehrere Kanäle" : "Fader = " + string.Join(" + ", names.Take(3)) + (names.Count > 3 ? " …" : "");
            }
            if (key.StartsWith("out:"))
            {
                string id = key.Substring(4);
                var dev = _snap.Devices.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
                bool def = dev != null && dev.IsDefault;
                var here = _settings.Channels.Where(c => !c.Hidden && (string.Equals(c.OutputDevice, id, StringComparison.OrdinalIgnoreCase) || (string.IsNullOrEmpty(c.OutputDevice) && def)))
                                             .Select(c => c.Name).Where(n => !string.IsNullOrEmpty(n)).ToList();
                if (here.Count > 0) return "Hier: " + string.Join(", ", here.Take(3)) + (here.Count > 3 ? " …" : "");
                return "Fader = Lautstärke " + (dev?.Name ?? "des Geräts");
            }
            return null;
        }

        /// <summary>Allen Zuegen ohne Beschreibung einen Vorschlag geben.</summary>
        private void SuggestAll550()
        {
            int n = 0;
            foreach (var r in InputRefs550().Concat(OutputRefs550()))
            {
                if (_settings.StripDescs.ContainsKey(r.Key)) continue;
                string t = Suggest550(r.Key);
                if (string.IsNullOrEmpty(t)) continue;
                _settings.StripDescs[r.Key] = t;
                n++;
            }
            _settings.DescOff = false;
            UpdateDescRow550();
            _sideSig500 = null;
            ScheduleSave();
            ShowOsd("Beschreibungen", n == 0 ? "Alle Züge haben schon eine" : n + (n == 1 ? " Vorschlag eingetragen" : " Vorschläge eingetragen"), -1, Theme.LedGreen);
        }

        private void ClearDescs550()
        {
            _settings.StripDescs.Clear();
            UpdateDescRow550();
            _sideSig500 = null;
            ScheduleSave();
        }

        // ================================================================ Start, Vorschau, Einstellungen

        /// <summary>Einmal beim Start (nach dem Aufbau der Zuege).</summary>
        private void Init550()
        {
            if (_settings.StripDescs == null || _settings.OutputOrder == null || _settings.HiddenStrips == null) _settings.Normalize550();
            StripBase.DescRow = !_settings.DescOff && _settings.StripDescs.Count > 0;
            _outputHost.KindOf = OutputKind550;
            _outputHost.Reordered = OnOutputsReordered550;
        }

        /// <summary>Vorschau: MISCHPULT_DEMO_DESCS=1 (Vorschlaege), _STUDIOVIEW=0..2, _OUTORDER=Kennungen mit Komma.</summary>
        private void ApplyDemo550(MixerSettings s)
        {
            s.StudioView = DemoInt("STUDIOVIEW", s.StudioView);
            string order = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_OUTORDER");
            if (!string.IsNullOrEmpty(order)) s.OutputOrder = order.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            string hide = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_HIDESTRIPS");
            if (!string.IsNullOrEmpty(hide)) s.HiddenStrips = hide.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        }

        /// <summary>Nach dem Anzeigen (Vorschau): Vorschlaege eintragen.</summary>
        private void DemoShown550()
        {
            if (DemoOn("DESCS"))
            {
                SuggestAll550();
                var game = _settings.Channels.FirstOrDefault(c => string.Equals(c.Name, "SPIEL", StringComparison.OrdinalIgnoreCase));
                if (game != null) { _settings.StripDescs["ch:" + game.Id] = "Spiel – abends nicht zu laut!"; UpdateDescRow550(); }
            }
            string spot = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_SPOT");
            if (!string.IsNullOrEmpty(spot)) RevealStrip550(spot);
        }

        private void AddStudioUi550(SPage p)
        {
            p.Toggle("ANSICHT: ALLE / EINGÄNGE / AUSGÄNGE", "Drei Tasten in der Studio-Leiste: alles zeigen, nur die Eingänge (Kanäle, Gruppen) oder nur die Ausgänge – dann bekommen sie das ganze Pult.",
                () => !_settings.StudioViewKeysOff, v => { _settings.StudioViewKeysOff = !v; ApplyView550(); _sideSig500 = null; ScheduleSave(); })
                .Enabled = () => _settings.StudioUiOn;
            p.Toggle("Liste aller Züge", "In der Studio-Leiste: alle Eingänge und Ausgänge untereinander. Klick zeigt den Zug im Pult, das Auge blendet ihn aus und ein, " +
                    "Ziehen verschiebt ihn (Kanäle unter Kanälen, Ausgänge unter Ausgängen), Rechtsklick: Beschreibung und mehr.",
                () => !_settings.StudioListOff, v => { _settings.StudioListOff = !v; _sideSig500 = null; ScheduleSave(); })
                .Enabled = () => _settings.StudioUiOn;
        }

        private void AddOutputs550(SPage p)
        {
            p.Toggle("Ausgänge per Maus verschieben", "Wie bei den Kanälen: Namensschild oder eine freie Stelle eines Ausgangs packen und nach links oder rechts ziehen – auch Stream, Mikro und ZG01. " +
                    "Aus = die Reihenfolge bleibt, wie sie ist.",
                () => !_settings.OutputDragOff, v => { _settings.OutputDragOff = !v; ScheduleSave(); });
            p.Button("Reihenfolge der Ausgänge", "Zurück zur Standard-Reihenfolge (Mikro, Geräte, Stream, ZG01).", "Zurücksetzen", r =>
            {
                _settings.OutputOrder.Clear();
                SyncOutputs();
                _sideSig500 = null;
                ScheduleSave();
            }).Visible = () => _settings.OutputOrder.Count > 0;
            p.Section("Beschreibungen");
            p.Toggle("Beschreibung unter jedem Zug", "Eine Zeile ganz unten im Zug – wie Klebeband am Pult, z. B. „Fader = Chat im Kopfhörer“. Erscheint, sobald ein Zug eine hat: " +
                    "Rechtsklick auf einen Zug → Beschreibung …, oder Klick auf das Feld. Gilt für Kanäle, Gruppen, Mikro, Ausgänge, Stream und ZG01.",
                () => !_settings.DescOff, v => { _settings.DescOff = !v; UpdateDescRow550(); ScheduleSave(); });
            p.Button("Vorschläge eintragen", "Jeder Zug ohne Beschreibung bekommt einen Vorschlag (was der Fader macht bzw. was dort spielt) – danach einfach anklicken und ändern.", "Eintragen", r => SuggestAll550())
                .Visible = () => !_settings.DescOff;
            var clr = p.Button("Alle Beschreibungen löschen", null, "Löschen", r => ClearDescs550());
            clr.Visible = () => !_settings.DescOff && _settings.StripDescs.Count > 0;
            clr.Danger = true;
        }
    }
}
