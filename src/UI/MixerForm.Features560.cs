using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.6: jeden Zug selbst bearbeiten (Name, Farbe, Icon, Beschreibung, im Pult) – aus der Liste rechts, dem grossen
    /// Fenster „Alle Züge“ oder per Rechtsklick. Icons im Namensschild, in der Liste und in der Meterbridge.
    /// Liste auf- und zuklappen. Dazu fluessigeres Fader-Ziehen.
    /// </summary>
    internal sealed partial class MixerForm
    {
        // ================================================================ Icon, Name, Farbe je Zug

        internal bool IconsOff560 => _settings.IconsOff;

        /// <summary>Selbst gewaehltes Icon (0 = keins).</summary>
        internal int IconOf560(string key) =>
            key == null || _settings.IconsOff || _settings.StripIcons == null ? 0 : _settings.StripIcons.TryGetValue(key, out int v) ? v : 0;

        internal string CustomName560(string key) =>
            key != null && _settings.StripNames != null && _settings.StripNames.TryGetValue(key, out var n) && !string.IsNullOrWhiteSpace(n) ? n : null;

        internal Color? CustomColor560(string key) =>
            key != null && _settings.StripColors != null && _settings.StripColors.TryGetValue(key, out int c) ? Color.FromArgb(255, Color.FromArgb(c)) : (Color?)null;

        /// <summary>Icon, wie es zu sehen ist (bei Kanaelen auch das automatische Symbol aus 3.3).</summary>
        private int ShownIcon560(string key)
        {
            if (key == null || _settings.IconsOff) return 0;
            if (key.StartsWith("ch:"))
            {
                var s = _channelStrips.FirstOrDefault(x => x.BridgeKey == key);
                if (s != null) return s.IconNow550;
            }
            return IconOf560(key);
        }

        private static string Kind560(string key) =>
            key == "mic" ? "Mikro" : key == "master" ? "Ausgang (Windows-Standard)" : key == "stream" ? "Stream-Mix" : key.StartsWith("ch:") ? "Kanal" : key.StartsWith("grp:") ? "Gruppe"
            : key.StartsWith("out:") ? "Ausgang" : key.StartsWith("zg:") ? "Yamaha ZG01" : "Zug";

        /// <summary>Was der Dialog anzeigt.</summary>
        private StripEdit560 EditModel560(string key)
        {
            if (key == null) return null;
            var m = new StripEdit560 { Key = key, Kind = Kind560(key), Desc = _settings.StripDescs.TryGetValue(key, out var d) ? d : "", DescOn = !_settings.DescOff, Icon = ShownIcon560(key) };
            m.Hidden = IsHidden550(key);
            m.CanHide = true;
            var strip = StripOf550(key);
            if (key.StartsWith("ch:"))
            {
                var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == key);
                if (c == null) return null;
                m.Name = c.Name; m.CanRename = true; m.OwnColor = true; m.HasColor = true; m.Color = Color.FromArgb(255, Color.FromArgb(c.Color)); m.DefColor = m.Color;
                return m;
            }
            if (key.StartsWith("grp:"))
            {
                var g = _settings.Groups.FirstOrDefault(x => "grp:" + x.Id == key);
                if (g == null) return null;
                m.Name = g.Name; m.CanRename = true; m.OwnColor = true; m.HasColor = true; m.Color = Color.FromArgb(255, Color.FromArgb(g.Color)); m.DefColor = m.Color;
                return m;
            }
            var cc = CustomColor560(key);
            m.DefColor = DefaultColor560(key);
            m.HasColor = cc != null;
            m.Color = cc ?? m.DefColor;
            if (key.StartsWith("out:"))
            {
                string id = key.Substring(4);
                var dev = _snap.Devices.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
                m.Name = OutputNameOf(id) ?? OrigName(id) ?? dev?.Name ?? "Ausgang";
                m.CanRename = true;
            }
            else
            {
                m.Name = CustomName560(key) ?? DefaultName560(key);
                m.CanRename = true;
            }
            return m;
        }

        private static string DefaultName560(string key)
        {
            switch (key)
            {
                case "mic": return "MIKRO";
                case "master": return "MASTER";
                case "stream": return "STREAM";
                case "zg:mic": return "ZG01 MIC";
                case "zg:voice": return "VOICE";
                case "zg:game": return "GAME";
                case "zg:out": return "KOPFHÖRER";
            }
            return key;
        }

        private static Color DefaultColor560(string key)
        {
            switch (key)
            {
                case "mic": return Color.FromArgb(MixerSettings.Palette[7]);
                case "stream": return ChannelStrip.StreamColor;
                case "zg:mic": return Zg01Strip.MicColor;
                case "zg:voice": return Zg01Strip.VoiceColor;
                case "zg:game": return Zg01Strip.GameColor;
                case "zg:out": return Zg01Strip.OutColor;
            }
            return Color.FromArgb(0xdb, 0xdf, 0xe4);
        }

        /// <summary>Zug bearbeiten – Dialog oeffnen.</summary>
        internal void EditStrip560(string key)
        {
            var m = EditModel560(key);
            if (m == null) return;
            var keep = m.Copy();
            using (var d = new StripEditWindow560(m, () => Suggest550(key)))
            {
                if (d.ShowDialog((IWin32Window)_allStrips560 ?? this) != DialogResult.OK) return;
                ApplyStripEdit560(d.Value, keep);
            }
        }

        /// <summary>Aenderungen uebernehmen (nur was sich geaendert hat).</summary>
        internal void ApplyStripEdit560(StripEdit560 v, StripEdit560 was)
        {
            string key = v.Key;
            string name = (v.Name ?? "").Replace("\r", "").Replace("\n", " ").Trim();
            if (name.Length > MixerSettings.StripNameMax) name = name.Substring(0, MixerSettings.StripNameMax);
            bool nameChanged = v.CanRename && name != (was.Name ?? "").Trim();
            if (key.StartsWith("ch:"))
            {
                var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == key);
                if (c == null) return;
                if (nameChanged && name.Length > 0) { c.Name = name; OnChannelChanged(c, false); }
                if (v.Color.ToArgb() != was.Color.ToArgb()) c.Color = v.Color.ToArgb();
                if (v.Icon != was.Icon && v.Icon == 0 && _settings.SymbolsOn) c.Symbol = 99;   // 3.3: auch kein automatisches Symbol
                else if (v.Icon != was.Icon && v.Icon > 0 && c.Symbol == 99) c.Symbol = 0;
            }
            else if (key.StartsWith("grp:"))
            {
                var g = _settings.Groups.FirstOrDefault(x => "grp:" + x.Id == key);
                if (g == null) return;
                if (nameChanged && name.Length > 0) g.Name = name.ToUpperInvariant();
                if (v.Color.ToArgb() != was.Color.ToArgb()) g.Color = v.Color.ToArgb();
                OnGroupChanged(g);
            }
            else
            {
                if (key.StartsWith("out:"))
                {
                    if (nameChanged)
                    {
                        string id = key.Substring(4), orig = OrigName(id);
                        if (_settings.OutputNames == null) _settings.OutputNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        if (name.Length == 0 || name == orig) _settings.OutputNames.Remove(id); else _settings.OutputNames[id] = name;
                        if (_settings.OutputNames.Count == 0) _settings.OutputNames = null;
                        _settings.OutputNamesOff = false;
                        _namedSnap = null;
                    }
                }
                else if (nameChanged)
                {
                    if (name.Length == 0 || name == DefaultName560(key)) _settings.StripNames.Remove(key); else _settings.StripNames[key] = name;
                }
                if (v.HasColor != was.HasColor || v.Color.ToArgb() != was.Color.ToArgb())
                {
                    if (v.HasColor) _settings.StripColors[key] = v.Color.ToArgb(); else _settings.StripColors.Remove(key);
                }
            }
            if (v.Icon != was.Icon)
            {
                if (v.Icon > 0) _settings.StripIcons[key] = v.Icon; else _settings.StripIcons.Remove(key);
                if (v.Icon > 0 && _settings.IconsOff) _settings.IconsOff = false;
            }
            if ((v.Desc ?? "").Trim() != (was.Desc ?? "").Trim()) SetDesc550(key, v.Desc);
            if (v.Hidden != was.Hidden && v.CanHide && v.Hidden != IsHidden550(key)) ToggleHidden550(key);
            AfterStripEdit560();
        }

        /// <summary>Nach einer Aenderung: Zuege, Meterbridge, Leiste und Liste auffrischen.</summary>
        private void AfterStripEdit560()
        {
            RelayoutAllStrips();   // Name/Icon aendern die Breite des Namens
            try { BridgeLayoutChanged(); } catch { }
            _sideSig500 = null;
            _nextSide500 = 0;
            _allStrips560?.Table.RefreshRows(true);
            ScheduleSave();
        }

        // ================================================================ Liste: auf-/zuklappen, grosses Fenster

        private bool OnSide560(string id, bool right)
        {
            if (id == "lf:in" || id == "lf:out")
            {
                if (id == "lf:in") _settings.ListFoldIn = !_settings.ListFoldIn; else _settings.ListFoldOut = !_settings.ListFoldOut;
                _sideSig500 = null;
                ScheduleSave();
                return true;
            }
            if (id.StartsWith("le:")) { string k = id.Substring(3); BeginInvoke(new Action(() => EditStrip560(k))); return true; }
            if (id == "listwin") { ShowAllStrips560(); return true; }
            return false;
        }

        private string SideTip560(string id)
        {
            if (id == "lf:in") return _settings.ListFoldIn ? "Eingänge aufklappen" : "Eingänge zuklappen";
            if (id == "lf:out") return _settings.ListFoldOut ? "Ausgänge aufklappen" : "Ausgänge zuklappen";
            if (id.StartsWith("le:")) return "Bearbeiten: Name, Farbe, Icon, Beschreibung";
            if (id == "listwin") return "Alle Züge im großen Fenster";
            return null;
        }

        private AllStripsWindow560 _allStrips560;

        /// <summary>Zeilen fuer das grosse Fenster (immer alle Zuege, unabhaengig von der ANSICHT).</summary>
        private List<StripRow560> AllStripRows560()
        {
            var l = new List<StripRow560>();
            var ins = InputRefs550();
            var outs = OutputRefs550();
            l.Add(new StripRow560 { Kind = 2, Key = "in", Name = "EINGÄNGE", Folded = _settings.ListFoldIn, Count = ins.Count });
            if (!_settings.ListFoldIn) l.AddRange(ins.Select(Row560));
            l.Add(new StripRow560 { Kind = 2, Key = "out", Name = "AUSGÄNGE", Folded = _settings.ListFoldOut, Count = outs.Count });
            if (!_settings.ListFoldOut) l.AddRange(outs.Select(Row560));
            return l;
        }

        private StripRow560 Row560(StripRef550 r) =>
            new StripRow560 { Key = r.Key, Name = r.Name, Color = r.Color, Hidden = r.Hidden, Grp = r.Grp, Sym = ShownIcon560(r.Key), Desc = DescFor550(r.Key) };

        /// <summary>Fenster „Alle Züge“ zeigen (oder nach vorn holen).</summary>
        internal void ShowAllStrips560()
        {
            if (_allStrips560 != null && !_allStrips560.IsDisposed)
            {
                if (_allStrips560.WindowState == FormWindowState.Minimized) _allStrips560.WindowState = FormWindowState.Normal;
                _allStrips560.Activate();
                return;
            }
            var w = new AllStripsWindow560(this, AllStripRows560) { Owner = this, TopMost = TopMost };
            var t = w.Table;
            t.Reveal = k => RevealStrip550(k);
            t.ToggleHidden = k => { ToggleHidden550(k); t.RefreshRows(true); };
            t.Edit = k => BeginInvoke(new Action(() => EditStrip560(k)));
            t.Fold = k => { if (k == "in") _settings.ListFoldIn = !_settings.ListFoldIn; else _settings.ListFoldOut = !_settings.ListFoldOut; _sideSig500 = null; ScheduleSave(); t.RefreshRows(true); };
            t.Menu = k => ShowListMenu550(k);
            t.Moved = (k, target, after) => { OnListMoved550(k, target, after); t.RefreshRows(true); };
            if (!RestoreBounds560(w))
            {
                var sc = Screen.FromControl(this).WorkingArea;
                w.Location = new Point(Math.Max(sc.X, Math.Min(sc.Right - w.Width, Right - w.Width - Theme.Px(40))), Math.Max(sc.Y, Top + Theme.Px(80)));
            }
            w.FormClosed += (s, e) => { SaveBounds560(w); if (_allStrips560 == w) _allStrips560 = null; };
            _allStrips560 = w;
            w.Show(this);
        }

        private bool RestoreBounds560(Form w)
        {
            var p = (_settings.ListWinBounds ?? "").Split(',');
            if (p.Length != 4) return false;
            var v = new int[4];
            for (int i = 0; i < 4; i++) if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return false;
            var r = new Rectangle(v[0], v[1], Math.Max(w.MinimumSize.Width, v[2]), Math.Max(w.MinimumSize.Height, v[3]));
            if (!Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(new Rectangle(r.X, r.Y, Math.Min(r.Width, 200), 40)))) return false;
            w.Bounds = r;
            return true;
        }

        private void SaveBounds560(Form w)
        {
            if (w.WindowState != FormWindowState.Normal) return;
            var b = w.Bounds;
            _settings.ListWinBounds = string.Join(",", new[] { b.X, b.Y, b.Width, b.Height }.Select(x => x.ToString(CultureInfo.InvariantCulture)));
            ScheduleSave();
        }

        // ================================================================ fluessig: Kanal-Fader ziehen
        // Beim Ziehen kommen sehr viele Mausbewegungen – die Lautstaerken an Windows gehen hoechstens alle 15 ms raus,
        // die letzte Stellung immer (spaetestens im naechsten Takt, beim Loslassen sofort).

        private long _lastPush560;
        private bool _pushDue560;

        /// <summary>Aus ChannelStrip.OnFaderMoved (final = false).</summary>
        internal void OnChannelDragged560(ChannelConfig c)
        {
            long now = Stopwatch.GetTimestamp();
            if (!_settings.SmoothFaderOff && (now - _lastPush560) * 1000.0 / Stopwatch.Frequency < 15.0) { _pushDue560 = true; return; }
            _lastPush560 = now;
            _pushDue560 = false;
            OnChannelChanged(c, false);
        }

        private GroupConfig _groupPaintDue560;
        private long _lastGroupPaint560;

        /// <summary>Aus GroupStrip.OnFaderMoved (final = false): Lautstaerke wie beim Kanal, die Kanaele der Gruppe hoechstens ~10x pro Sekunde neu zeichnen.</summary>
        internal void OnGroupDragged560(GroupConfig g)
        {
            long now = Stopwatch.GetTimestamp();
            if (_settings.SmoothFaderOff) { OnGroupChanged(g); return; }
            if ((now - _lastPush560) * 1000.0 / Stopwatch.Frequency < 15.0) _pushDue560 = true;
            else { _lastPush560 = now; _pushDue560 = false; PushPolicy(); ScheduleSave(); }
            _groupPaintDue560 = g;
            FlushGroupPaint560(now);
        }

        private void FlushGroupPaint560(long now)
        {
            var g = _groupPaintDue560;
            if (g == null || (now - _lastGroupPaint560) * 1000.0 / Stopwatch.Frequency < 90.0) return;
            _groupPaintDue560 = null;
            _lastGroupPaint560 = now;
            foreach (var s in _channelStrips) if (g.Members.Contains(s.Config.Id) || ChannelStrip.GroupBracketsOn) s.InvalidateChrome();
        }

        /// <summary>Aus dem UI-Takt: ausstehende Lautstaerken senden.</summary>
        private void FlushPush560()
        {
            if (_groupPaintDue560 != null) FlushGroupPaint560(Stopwatch.GetTimestamp());
            if (!_pushDue560) return;
            _pushDue560 = false;
            _lastPush560 = Stopwatch.GetTimestamp();
            PushPolicy();
            ScheduleSave();
        }

        // ================================================================ Einstellungen und Start

        private void Init560()
        {
            if (_settings.StripIcons == null || _settings.StripColors == null || _settings.StripNames == null) _settings.Normalize560();
            if (_demo && DemoOn("SMOOTHOFF")) _settings.SmoothFaderOff = true;   // Vorschau: zum Vergleichen
            StripBase.SmoothDrag = !_settings.SmoothFaderOff;
        }

        private void AddStrips560(SPage p)
        {
            p.Section("Züge bearbeiten");
            p.Button("Alle Züge", "Ein großes Fenster mit allen Eingängen und Ausgängen: Farbe, Icon, Name und Beschreibung auf einen Blick. Klick zeigt den Zug im Pult, " +
                    "✎ oder Doppelklick bearbeitet ihn (Name, Farbe, Icon, Beschreibung), das Auge blendet ihn aus und ein, ≡ ziehen verschiebt ihn.", "Öffnen …", r => ShowAllStrips560());
            p.Toggle("Icons", "Ein kleines Symbol rechts im Namensschild, in der Liste und in der Meterbridge – für jeden Zug selbst wählbar (Rechtsklick auf den Zug → Bearbeiten …).",
                () => !_settings.IconsOff, v => { _settings.IconsOff = !v; AfterStripEdit560(); });
            p.Toggle("Fader flüssig ziehen", "Beim Ziehen fährt nur die Fader-Kappe mit, statt bei jeder Mausbewegung den ganzen Zug neu zu zeichnen; die Lautstärke geht höchstens alle 15 ms an Windows. " +
                    "Aus = wie früher.",
                () => !_settings.SmoothFaderOff, v => { _settings.SmoothFaderOff = !v; StripBase.SmoothDrag = v; ScheduleSave(); });
        }

        /// <summary>Vorschau: MISCHPULT_DEMO_ICONS=1 (Icons fuer alle), _ALLSTRIPS=1 (Fenster), _EDITSTRIP=Kennung (Dialog), _FOLD=in|out.</summary>
        private void DemoShown560()
        {
            if (DemoOn("ICONS"))
            {
                var map = new Dictionary<string, int> { { "mic", 11 }, { "master", 10 }, { "stream", 16 }, { "zg:mic", 11 }, { "zg:voice", 3 }, { "zg:game", 1 }, { "zg:out", 7 } };
                foreach (var c in _settings.Channels) { int s = Theme.SymbolFor(c.Name); if (s > 0) map["ch:" + c.Id] = s; }
                foreach (var d in _snap.Devices) map["out:" + d.Id] = (d.Name ?? "").IndexOf("Kopf", StringComparison.OrdinalIgnoreCase) >= 0 || (d.Name ?? "").IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0 ? 7 : 10;
                foreach (var kv in map) _settings.StripIcons[kv.Key] = kv.Value;
                AfterStripEdit560();
            }
            string fold = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_FOLD");
            if (fold == "in") _settings.ListFoldIn = true;
            if (fold == "out") _settings.ListFoldOut = true;
            if (DemoOn("ALLSTRIPS")) ShowAllStrips560();
            string ed = Environment.GetEnvironmentVariable("MISCHPULT_DEMO_EDITSTRIP");
            if (!string.IsNullOrEmpty(ed)) BeginInvoke(new Action(() => EditStrip560(ed)));
        }
    }
}
