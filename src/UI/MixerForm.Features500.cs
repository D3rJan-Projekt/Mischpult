using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>Ein Stand des Mischpults: pro Kanal, Gruppe, Ausgang (und Stream, DUCKING) die Werte, die man rueckgaengig machen kann.</summary>
    internal sealed class MixState500
    {
        // Kanal: Fader, MUTE, SOLO, Balance, EQ, COMP, AUTO, LO, MID, HI, Stream-dB, Stream aus
        // Gruppe/Ausgang/Stream: Wert, MUTE · duck: an
        public readonly Dictionary<string, float[]> V = new Dictionary<string, float[]>(StringComparer.Ordinal);

        public static bool Eq(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return a == b;
            for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i] - b[i]) > 0.0015f) return false;
            return true;
        }

        public bool Same(MixState500 o)
        {
            if (o == null || o.V.Count != V.Count) return false;
            foreach (var kv in V) if (!o.V.TryGetValue(kv.Key, out var w) || !Eq(kv.Value, w)) return false;
            return true;
        }

        /// <summary>Ids, deren Werte sich unterscheiden (neu dazugekommene Kanaele zaehlen nicht).</summary>
        public List<string> Diff(MixState500 o)
        {
            var l = new List<string>();
            foreach (var kv in o.V) if (V.TryGetValue(kv.Key, out var w) && !Eq(kv.Value, w)) l.Add(kv.Key);
            return l;
        }
    }

    internal sealed class UndoEntry500
    {
        public DateTime When;
        public string Src, Text;
        public MixState500 Before, After;
    }

    /// <summary>
    /// 5.0 – Rueckgaengig (Strg+Z / Strg+Y) und Verlauf: Das Pult merkt sich jede Aenderung an Fadern, MUTE, SOLO, EQ, Balance,
    /// Ausgaengen und DUCKING – mit Uhrzeit und woher sie kam (PC, Handy, Studio-Fenster, Stream Deck, Schnittstelle, Regel).
    /// Im Fenster „Verlauf“ springt „Zurück hierhin“ auf einen frueheren Stand. Nur im Speicher, Schalter „Rückgängig und Verlauf“ (zuerst aus).
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal const int HistMax500 = 150;
        private readonly List<UndoEntry500> _hist500 = new List<UndoEntry500>();
        private int _pos500;   // so viele Eintraege gelten gerade – dahinter steht, was rueckgaengig gemacht wurde
        private MixState500 _base500, _pend500;
        private double _pendAt500, _pendFirst500, _absorbUntil500, _nextUndo500;
        private readonly List<KeyValuePair<string, double>> _srcNotes500 = new List<KeyValuePair<string, double>>();
        private string _why500;
        private double _whyAt500;
        private HistoryWindow500 _histWin500;

        internal IReadOnlyList<UndoEntry500> History500 => _hist500;
        internal int HistoryPos500 => _pos500;

        /// <summary>Woher die naechste Aenderung kommt (Handy, Stream Deck …). Ohne Notiz: „PC“.</summary>
        private void NoteSrc500(string src)
        {
            if (!_settings.UndoOn || string.IsNullOrEmpty(src)) return;
            _srcNotes500.Add(new KeyValuePair<string, double>(src, Now));
            if (_srcNotes500.Count > 20) _srcNotes500.RemoveAt(0);
        }

        /// <summary>Gleich aendert sich viel auf einmal (z. B. „Szene „Zocken““): Bisheriges zuerst als eigenen Schritt merken.</summary>
        private void BeginWhy500(string why)
        {
            if (!_settings.UndoOn) return;
            Flush500();
            _why500 = why;
            _whyAt500 = Now;
        }

        /// <summary>… und das, was sich dadurch geaendert hat, sofort als einen Schritt mit diesem Text merken.</summary>
        private void EndWhy500()
        {
            if (!_settings.UndoOn) return;
            if (_base500 != null && Now >= _absorbUntil500)
            {
                var cur = Capture500();
                if (!cur.Same(_base500)) { _pendFirst500 = Now; Commit500(cur); }
            }
            _why500 = null;
        }

        private static float B(bool b) => b ? 1f : 0f;

        private MixState500 Capture500()
        {
            var s = new MixState500();
            foreach (var c in _settings.Channels)
                if (c?.Id != null)
                    s.V["ch:" + c.Id] = new[] { c.Fader, B(c.Mute), B(c.Solo), c.Pan, B(c.EqOn), B(c.CompOn), B(c.AutoOn), c.EqLow, c.EqMid, c.EqHigh, c.StreamDb, B(c.StreamOff) };
            foreach (var g in _settings.Groups)
                if (g?.Id != null) s.V["grp:" + g.Id] = new[] { g.Fader, B(g.Mute) };
            foreach (var d in _snap.Devices)
                if (d != null && !string.IsNullOrEmpty(d.Id)) s.V["dev:" + d.Id] = new[] { d.Volume, B(d.Mute) };
            if (_settings.StreamOn) s.V["stream"] = new[] { _settings.StreamMasterDb, B(_settings.StreamMute) };
            s.V["duck"] = new[] { B(_settings.DuckOn) };
            return s;
        }

        private void Tick500(double now)
        {
            TickStudioUi500(now);   // Studio-Leiste
            TickApi500(now);        // Offene Schnittstelle
            TickRules500(now);      // Regeln „Wenn … dann …“
            TickHist510(now);       // 5.1: Verlauf speichern/laden
            TickMqtt510(now);       // 5.1: Home Assistant
            TickCompanion510(now);  // 5.1: Companion
            if (now >= _nextReplay530) { _nextReplay530 = now + 1; TickReplay530(); }   // 5.3: Replay
            if (!_settings.UndoOn)
            {
                if (_base500 != null) { _base500 = null; _pend500 = null; _srcNotes500.Clear(); }
                return;
            }
            if (now < _nextUndo500) return;
            _nextUndo500 = now + 0.15;
            var cur = Capture500();
            if (_base500 == null || now < _absorbUntil500) { _base500 = cur; _pend500 = null; return; }   // eigenes Zurueckspringen
            if (cur.Same(_base500))
            {
                _pend500 = null;
                _srcNotes500.RemoveAll(x => now - x.Value > 2.0);
                return;
            }
            if (_pend500 == null || !cur.Same(_pend500))
            {
                if (_pend500 == null) _pendFirst500 = now;
                _pend500 = cur;
                _pendAt500 = now;
                return;
            }
            // erst merken, wenn es kurz ruhig ist und keine Maustaste mehr gedrueckt ist (ein Fader-Zug = ein Schritt)
            bool held = Control.MouseButtons != MouseButtons.None || _ramps510.Count > 0;   // 5.1: langsamer Uebergang = ein Schritt
            if ((now - _pendAt500 < 0.8 || held) && now - _pendFirst500 < 20.0) return;
            Commit500(cur);
        }

        /// <summary>Eine noch nicht gemerkte Aenderung sofort merken (vor Strg+Z).</summary>
        private void Flush500()
        {
            if (!_settings.UndoOn || _base500 == null || Now < _absorbUntil500) return;
            var cur = Capture500();
            if (!cur.Same(_base500)) Commit500(cur);
        }

        private void Commit500(MixState500 cur)
        {
            double now = Now;
            var srcs = _srcNotes500.Where(x => x.Value >= _pendFirst500 - 3.0).Select(x => x.Key).Distinct().ToList();
            string src = srcs.Count == 0 ? "PC" : string.Join(" + ", srcs);
            string why = _why500;
            var e = new UndoEntry500 { When = DateTime.Now, Src = src, Text = Describe500(_base500, cur, why), Before = _base500, After = cur };
            if (_pos500 < _hist500.Count) _hist500.RemoveRange(_pos500, _hist500.Count - _pos500);   // Rueckgaengig gemachtes faellt weg
            _hist500.Add(e);
            while (_hist500.Count > HistMax500) _hist500.RemoveAt(0);
            _pos500 = _hist500.Count;
            _base500 = cur;
            _pend500 = null;
            _srcNotes500.Clear();
            _why500 = null;
            UndoChanged500();
        }

        // ================================================================ Text fuer den Verlauf

        private string RowName500(string id)
        {
            if (id.StartsWith("ch:")) { var c = _settings.Channels.FirstOrDefault(x => "ch:" + x.Id == id); return c?.Name ?? "Kanal"; }
            if (id.StartsWith("grp:")) { var g = _settings.Groups.FirstOrDefault(x => "grp:" + x.Id == id); return g?.Name ?? "Gruppe"; }
            if (id.StartsWith("dev:"))
            {
                var d = _snap.Devices.FirstOrDefault(x => x != null && "dev:" + x.Id == id);
                return d == null ? "AUSGANG" : (d.IsDefault ? "MASTER" : string.IsNullOrEmpty(d.Name) ? "AUSGANG" : d.Name.ToUpperInvariant());
            }
            if (id == "stream") return "STREAM";
            if (id == "duck") return "DUCKING";
            return id;
        }

        private static string An(bool on) => on ? "an" : "aus";
        private static string DbShort500(float pos) => FaderLaw.FormatDb(pos).Replace(" dB", "").Replace('-', '−').Replace('.', ',');
        private static string StreamDb500(float db) => db <= -60f ? "−∞" : db.ToString("0.0", CultureInfo.GetCultureInfo("de-DE")).Replace('-', '−');

        /// <summary>Was sich an einem Kanal (Gruppe, Ausgang …) geaendert hat, z. B. „−18,0 → −6,0 dB“ oder „MUTE an“.</summary>
        private static string What500(string id, float[] a, float[] b)
        {
            var p = new List<string>();
            if (id == "duck") return "DUCKING " + An(b[0] > 0.5f);
            if (id.StartsWith("dev:"))
            {
                if (Math.Abs(a[0] - b[0]) > 0.0015f) p.Add((int)Math.Round(a[0] * 100) + " → " + (int)Math.Round(b[0] * 100) + " %");
                if (a[1] != b[1]) p.Add("MUTE " + An(b[1] > 0.5f));
                return string.Join(", ", p);
            }
            if (id == "stream")
            {
                if (Math.Abs(a[0] - b[0]) > 0.0015f) p.Add(StreamDb500(a[0]) + " → " + StreamDb500(b[0]) + " dB");
                if (a[1] != b[1]) p.Add("MUTE " + An(b[1] > 0.5f));
                return string.Join(", ", p);
            }
            if (Math.Abs(a[0] - b[0]) > 0.0015f) p.Add(DbShort500(a[0]) + " → " + DbShort500(b[0]) + " dB");
            if (a[1] != b[1]) p.Add("MUTE " + An(b[1] > 0.5f));
            if (b.Length < 12) return string.Join(", ", p);
            if (a[2] != b[2]) p.Add("SOLO " + An(b[2] > 0.5f));
            if (Math.Abs(a[3] - b[3]) > 0.0015f) p.Add("Balance " + ChannelStrip.PanText(b[3]));
            if (a[4] != b[4]) p.Add("EQ " + An(b[4] > 0.5f));
            if (Math.Abs(a[7] - b[7]) > 0.0015f || Math.Abs(a[8] - b[8]) > 0.0015f || Math.Abs(a[9] - b[9]) > 0.0015f) p.Add("EQ-Klang");
            if (a[5] != b[5]) p.Add("COMP " + An(b[5] > 0.5f));
            if (a[6] != b[6]) p.Add("AUTO " + An(b[6] > 0.5f));
            if (Math.Abs(a[10] - b[10]) > 0.0015f || a[11] != b[11]) p.Add("Stream-Anteil");
            return string.Join(", ", p);
        }

        private string Describe500(MixState500 a, MixState500 b, string why)
        {
            var ids = a.Diff(b);
            if (why != null)
                return ids.Count == 0 ? why : ids.Count <= 2 ? why + ": " + Describe500(a, b, null) : why + " (" + ids.Count + " Kanäle)";
            if (ids.Count == 0) return "Änderung";
            if (ids.Count <= 2)
                return string.Join(" · ", ids.Select(id => id == "duck" ? What500(id, a.V[id], b.V[id]) : RowName500(id) + " " + What500(id, a.V[id], b.V[id])));
            var names = ids.Select(RowName500).ToList();
            // gleiche Aenderung ueberall (z. B. alle MUTE an)?
            var whats = ids.Where(id => id != "duck").Select(id => What500(id, a.V[id], b.V[id])).Distinct().ToList();
            string common = whats.Count == 1 && !whats[0].Contains("→") ? " – " + whats[0] : "";
            return ids.Count + " Kanäle" + common + ": " + string.Join(", ", names.Take(3)) + (names.Count > 3 ? " +" + (names.Count - 3) : "");
        }

        // ================================================================ Zurueckspringen

        private void Apply500(MixState500 s)
        {
            if (s == null) return;
            FinishAllFades();
            var motorFrom = new List<KeyValuePair<StripBase, float>>();
            foreach (var st in AllStrips()) if (st != null) motorFrom.Add(new KeyValuePair<StripBase, float>(st, st.MotorFrom));
            foreach (var c in _settings.Channels)
            {
                if (c?.Id == null || !s.V.TryGetValue("ch:" + c.Id, out var v) || v.Length < 12) continue;
                c.Fader = Math.Max(0f, Math.Min(1f, v[0]));
                c.Mute = v[1] > 0.5f; c.Solo = v[2] > 0.5f; c.Pan = v[3];
                c.EqOn = v[4] > 0.5f; c.CompOn = v[5] > 0.5f; c.AutoOn = v[6] > 0.5f;
                c.EqLow = v[7]; c.EqMid = v[8]; c.EqHigh = v[9];
                c.StreamDb = v[10]; c.StreamOff = v[11] > 0.5f;
            }
            foreach (var g in _settings.Groups)
            {
                if (g?.Id == null || !s.V.TryGetValue("grp:" + g.Id, out var v)) continue;
                g.Fader = Math.Max(0f, Math.Min(1f, v[0]));
                g.Mute = v[1] > 0.5f;
            }
            foreach (var d in _snap.Devices)
            {
                if (d == null || string.IsNullOrEmpty(d.Id) || !s.V.TryGetValue("dev:" + d.Id, out var v)) continue;
                if (Math.Abs(d.Volume - v[0]) > 0.0015f) { d.Volume = v[0]; Backend.SetDeviceVolume(d.Id, v[0]); _miniLocal[d.IsDefault ? "master" : "out:" + d.Id] = new KeyValuePair<float, double>(v[0], Now); }
                bool m = v[1] > 0.5f;
                if (d.Mute != m) { d.Mute = m; Backend.SetDeviceMute(d.Id, m); }
            }
            if (s.V.TryGetValue("stream", out var sv) && _settings.StreamOn)
            {
                if (Math.Abs(_settings.StreamMasterDb - sv[0]) > 0.0015f) SetStreamMaster(sv[0]);
                if (_settings.StreamMute != sv[1] > 0.5f) ToggleStreamMute();
            }
            if (s.V.TryGetValue("duck", out var dv) && _settings.DuckOn != dv[0] > 0.5f)
            {
                _settings.DuckOn = dv[0] > 0.5f;
                _top.DuckOn = _settings.DuckOn;
            }
            foreach (var st in _channelStrips) st.InvalidateChrome();
            foreach (var gs in _groupStrips) gs.InvalidateChrome();
            _streamStrip?.InvalidateChrome();
            foreach (var kv in motorFrom) kv.Key.StartMotor(kv.Value);   // Fader fahren sichtbar zurueck
            _top.Invalidate();
            PushPolicy();
            ScheduleSave();
            _base500 = s;
            _pend500 = null;
            _absorbUntil500 = Now + 0.6;   // was jetzt noch nachzieht, ist kein neuer Schritt
            _nextRemoteState = 0; _nextStudioState470 = 0;
        }

        internal void Undo500()
        {
            if (!_settings.UndoOn) return;
            Flush500();
            if (_pos500 <= 0) { ShowOsd("Rückgängig", "Nichts mehr rückgängig zu machen", -1, Theme.TextDim); return; }
            var e = _hist500[_pos500 - 1];
            Apply500(e.Before);
            _pos500--;
            ShowOsd("Rückgängig", e.Text, -1, Theme.Accent);
            UndoChanged500();
        }

        internal void Redo500()
        {
            if (!_settings.UndoOn) return;
            Flush500();
            if (_pos500 >= _hist500.Count) { ShowOsd("Wiederholen", "Nichts zum Wiederholen", -1, Theme.TextDim); return; }
            var e = _hist500[_pos500];
            Apply500(e.After);
            _pos500++;
            ShowOsd("Wiederholen", e.Text, -1, Theme.Accent);
            UndoChanged500();
        }

        /// <summary>Auf den Stand nach Eintrag i springen (i = -1: vor der ersten Aenderung im Verlauf).</summary>
        internal void GoTo500(int i)
        {
            if (!_settings.UndoOn || _hist500.Count == 0) return;
            Flush500();
            i = Math.Max(-1, Math.Min(_hist500.Count - 1, i));
            Apply500(i < 0 ? _hist500[0].Before : _hist500[i].After);
            _pos500 = i + 1;
            ShowOsd("Verlauf", i < 0 ? "Zurück zum Anfang (" + _hist500[0].When.ToString("HH:mm:ss") + ")" : "Zurück zu " + _hist500[i].When.ToString("HH:mm:ss"), -1, Theme.Accent);
            UndoChanged500();
        }

        internal void ClearHistory500()
        {
            DeleteHist510();   // 5.1
            _hist500.Clear();
            _pos500 = 0;
            _base500 = null;
            UndoChanged500();
        }

        private void UndoChanged500()
        {
            HistDirty510();   // 5.1: Verlauf behalten
            if (_histWin500 != null && !_histWin500.IsDisposed) _histWin500.Invalidate();
            RefreshTopKeys400();
            _nextRemoteState = 0; _nextStudioState470 = 0;
        }

        internal string UndoText500 => _pos500 > 0 && _pos500 <= _hist500.Count ? _hist500[_pos500 - 1].Text : null;
        internal string RedoText500 => _pos500 < _hist500.Count ? _hist500[_pos500].Text : null;

        internal void ShowHistory500()
        {
            if (!_settings.UndoOn) { ShowSettings("Steuerung"); return; }
            if (Open400(_histWin500)) { _histWin500.Activate(); return; }
            _histWin500 = new HistoryWindow500(this);
            _histWin500.Location = OnScreen400(new System.Drawing.Point(Right - Theme.Px(600), Top + Theme.Px(90)), _histWin500.Size);
            _histWin500.Show(this);
        }

        // ================================================================ Tasten, Menues, Fernbedienung

        /// <summary>Strg+Z, Strg+Y, Strg+Umschalt+Z, Strg+H (aus ProcessCmdKey).</summary>
        private bool HandleKeys500(Keys keyData)
        {
            if (!_settings.UndoOn) return false;
            if (keyData == (Keys.Control | Keys.Z)) { Undo500(); return true; }
            if (keyData == (Keys.Control | Keys.Y) || keyData == (Keys.Control | Keys.Shift | Keys.Z)) { Redo500(); return true; }
            if (keyData == (Keys.Control | Keys.H)) { ShowHistory500(); return true; }
            return false;
        }

        private void AddOptions500(ContextMenuStrip m)
        {
            AddOptions500b(m);   // Regeln
            if (!_settings.UndoOn) return;
            m.Items.Add(new ToolStripSeparator());
            string u = UndoText500, r = RedoText500;
            m.Items.Add(new ToolStripMenuItem("Rückgängig" + (u != null ? ": " + Short500(u) : ""), null, (s, e) => BeginInvoke(new Action(Undo500))) { Enabled = u != null || _pend500 != null, ShortcutKeyDisplayString = "Strg+Z" });
            m.Items.Add(new ToolStripMenuItem("Wiederholen" + (r != null ? ": " + Short500(r) : ""), null, (s, e) => BeginInvoke(new Action(Redo500))) { Enabled = r != null, ShortcutKeyDisplayString = "Strg+Y" });
            m.Items.Add(new ToolStripMenuItem("Verlauf …", null, (s, e) => BeginInvoke(new Action(ShowHistory500))) { ShortcutKeyDisplayString = "Strg+H" });
        }

        private static string Short500(string t) => t.Length > 46 ? t.Substring(0, 45) + "…" : t;

        private double _nextReplay530;

        private void AddTopKeys500(List<TopKey> l)
        {
            AddTopKeys530(l);   // 5.3: REPLAY
            AddTopKeys510(l);   // 5.1: A/B
            if (!_settings.UndoOn) return;
            string u = UndoText500;
            l.Add(new TopKey { Id = "undo", Text = "↶", Width = 30, Priority = 4, On = false, Lit = Theme.Accent,
                Tip = (u != null ? "Rückgängig: " + u + " (Strg+Z)" : "Rückgängig – noch nichts geändert") + "\nRechtsklick: Verlauf" });
        }

        private bool OnTopKey500(string id, bool right, System.Drawing.Point screen)
        {
            if (OnTopKey510(id, right, screen)) return true;   // 5.1: A/B
            if (OnTopKey530(id, right)) return true;           // 5.3: REPLAY
            if (id != "undo") return false;
            if (right) ShowHistory500(); else Undo500();
            return true;
        }

        private void AddHotkeyActions500(List<HotkeyAction> list)
        {
            AddHotkeyActions510(list);   // 5.1: Regeln per Tastenkuerzel
            AddHotkeyActionsAb510(list); // 5.1: A/B
            AddHotkeyActions530(list);   // 5.3: Replay
            if (!_settings.UndoOn) return;
            list.Add(new HotkeyAction("undo", "Rückgängig (letzte Änderung)", "Allgemein"));
            list.Add(new HotkeyAction("redo", "Wiederholen", "Allgemein"));
            list.Add(new HotkeyAction("win.history", "Verlauf öffnen", "Allgemein"));
        }

        private bool ExecuteHotkey500(string action)
        {
            if (ExecuteHotkey510(action) || ExecuteHotkeyAb510(action) || ExecuteHotkey530(action)) return true;   // 5.1, 5.3
            switch (action)
            {
                case "undo": Undo500(); return true;
                case "redo": Redo500(); return true;
                case "win.history": ShowHistory500(); return true;
            }
            return false;
        }

        /// <summary>Woher ein Befehl ueber die Server kommt (fuer den Verlauf).</summary>
        private static string RemoteSrc500(bool local, Dictionary<string, string> a)
        {
            a.TryGetValue("_via", out string via);
            if (via == "api") return "Schnittstelle";
            if (!local) return "Handy";
            return via == "streamdeck" ? "Stream Deck" : "Studio-Fenster";
        }

        /// <summary>„undo“ / „redo“ von Handy, Studio-Fenster und Stream Deck.</summary>
        private Action RemoteCommand500(string name, Dictionary<string, string> a)
        {
            if (name == "undo") return () => { if (_settings.UndoOn) Undo500(); };
            if (name == "redo") return () => { if (_settings.UndoOn) Redo500(); };
            if (name == "rule")   // 5.1: Regel per Stream-Deck-Taste
            {
                a.TryGetValue("id", out string rid);
                return () => { if (_settings.RulesOn) RunRule510(FindRule510(rid)); };
            }
            if (name == "ab") return () => { if (_settings.AbOn) AbSwitch510(); };   // 5.1: A/B umschalten
            return RemoteCommand530(name, a);   // 5.3: Ducking-Vorlage, Replay
        }

        private void AppendGlobal500(StringBuilder sb)
        {
            if (_settings.LiveOn) sb.Append(",\"live\":true");   // 5.0: Geraete duerfen /api/live benutzen
            AppendRules510(sb);   // 5.1: Regeln fuers Stream Deck
            AppendAb510(sb);      // 5.1: A/B
            AppendGlobal530(sb);  // 5.3: Ducking-Vorlagen, Replay
            if (!_settings.UndoOn) return;
            sb.Append(",\"undo\":{\"n\":").Append(_pos500.ToString(CultureInfo.InvariantCulture))
              .Append(",\"r\":").Append((_hist500.Count - _pos500).ToString(CultureInfo.InvariantCulture))
              .Append(",\"t\":").Append(J(UndoText500)).Append(",\"src\":").Append(J(_pos500 > 0 && _pos500 <= _hist500.Count ? _hist500[_pos500 - 1].Src : null)).Append('}');
        }

        // ================================================================ Vorschau (MISCHPULT_DEMO_HISTORY=1)

        private void DemoShown500()
        {
            DemoShown520();   // 5.2
            DemoShown530();   // 5.3
            DemoRules500();
            DemoTour500();
            if (!DemoOn("HISTORY")) return;
            var t = new Timer { Interval = 1500 };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); DemoHistory500(); };
            t.Start();
        }

        private void DemoHistory500()
        {
            _settings.UndoOn = true;
            _base500 = Capture500();
            var start = DateTime.Now.AddMinutes(-26);
            ChannelConfig Ch(string n) => _settings.Channels.FirstOrDefault(c => c.Name == n) ?? _settings.Channels.FirstOrDefault();
            int k = 0;
            void Step(string src, Action a, int min)
            {
                int before = _hist500.Count;
                _pendFirst500 = Now;
                if (src != null) NoteSrc500(src);
                a();
                var cur = Capture500();
                if (!cur.Same(_base500)) Commit500(cur);
                if (_hist500.Count == before) return;
                _hist500[_hist500.Count - 1].When = start.AddMinutes(min).AddSeconds((k++ * 17) % 60);
            }
            Step(null, () => Ch("MUSIK").Fader = FaderLaw.DbToPos(-12f), 0);
            Step("Handy", () => Ch("SPIEL").Mute = true, 3);
            Step("Stream Deck", () => Ch("CHAT").Fader = FaderLaw.DbToPos(-10f), 7);
            if (_settings.Scenes.Count > 0) Step("Studio-Fenster", () => ApplyScene(_settings.Scenes[0], null), 11);
            Step("Stream Deck", () => Ch("MUSIK").Mute = true, 15);
            Step(null, () => { Ch("BROWSER").EqOn = !Ch("BROWSER").EqOn; Ch("BROWSER").Pan = -0.3f; }, 19);
            Step(null, () => { _settings.DuckOn = !_settings.DuckOn; _top.DuckOn = _settings.DuckOn; }, 24);
            PushPolicy();
            foreach (var st in _channelStrips) st.InvalidateChrome();
            Undo500();
            ShowHistory500();
        }

        private void AddUndo500(SPage p)
        {
            p.Section("Rückgängig & Verlauf (5.0)");
            p.Toggle("Rückgängig und Verlauf", "Das Pult merkt sich jede Änderung an Fadern, MUTE, SOLO, EQ, Balance, Ausgängen und DUCKING – mit Uhrzeit und woher sie kam (PC, Handy, Studio-Fenster, Stream Deck). " +
                    "Strg+Z macht die letzte Änderung rückgängig, Strg+Y wiederholt sie, Strg+H öffnet den Verlauf. Im Verlauf springt „Zurück hierhin“ auf einen früheren Stand. Nur im Speicher.",
                () => _settings.UndoOn, v =>
                {
                    _settings.UndoOn = v;
                    if (!v) { ClearHistory500(); if (Open400(_histWin500)) _histWin500.Close(); }
                    RefreshTopKeys400();
                    ScheduleSave();
                });
            p.Button("Verlauf", "Alle Änderungen der Sitzung, die neueste oben.", "Öffnen", r => ShowHistory500(),
                () => _hist500.Count == 0 ? "noch leer" : _hist500.Count + (_hist500.Count == 1 ? " Schritt" : " Schritte")).Enabled = () => _settings.UndoOn;
            AddUndo510(p);   // 5.1: Verlauf behalten, A/B
        }
    }
}
