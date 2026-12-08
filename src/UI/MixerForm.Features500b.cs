using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 – Studio-Oberflaeche am PC: das Pult wie die Studio-Ansicht am Tablet, direkt im Mischpult-Fenster (ohne Browser).
    /// Rechts die Studio-Leiste (Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING, ALLE STUMM), dazu das Design „Digitalpult“.
    /// Schalter „Studio-Oberfläche“ (zuerst aus) – aus = alles wie vorher, auch das Design.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private StudioSide500 _side500;
        private string _sideSig500;
        private double _nextSide500, _sideNow500;
        private List<string> _muteAllSet500;
        private int _layer510;   // 5.1: Ebene der Studio-Leiste: 0 alle, 1 Kanaele, 2 Gruppen

        /// <summary>5.1: zeigt das Pult diese Ebene? (1 = Kanaele, 2 = Gruppen)</summary>
        private bool LayerShows510(int kind) => !_settings.StudioUiOn || _layer510 == 0 || _layer510 == kind || (kind == 2 && _settings.Groups.Count == 0);

        private void SetLayer510(int l)
        {
            if (_layer510 == l) return;
            _layer510 = l;
            BuildChannelStrips();
            _sideSig500 = null;
        }

        private void SetStudioUi500(bool on)
        {
            _settings.StudioUiOn = on;
            SetStudioDesign500(on && !_settings.StudioUiDesignOff);
            ApplyStudioUi500();
            ScheduleSave();
        }

        /// <summary>Design „Digitalpult“ an (vorheriges merken) oder wieder das vorherige Design.</summary>
        private void SetStudioDesign500(bool on)
        {
            if (on)
            {
                if (_settings.UiStyle == Theme.StyleDigital) { _settings.StudioUiPrevStyle = -1; return; }   // war schon gewaehlt: beim Ausschalten bleibt es
                _settings.StudioUiPrevStyle = _settings.UiStyle;
                SetScheme(_settings.ColorScheme, _settings.AccentColor, Theme.StyleDigital);
            }
            else
            {
                if (_settings.UiStyle == Theme.StyleDigital && _settings.StudioUiPrevStyle >= 0 && _settings.StudioUiPrevStyle <= MixerSettings.MaxStyle && _settings.StudioUiPrevStyle != Theme.StyleDigital)
                    SetScheme(_settings.ColorScheme, _settings.AccentColor, _settings.StudioUiPrevStyle);
                _settings.StudioUiPrevStyle = -1;
            }
        }

        /// <summary>Studio-Leiste rechts ein- oder ausbauen (unter der Meterbridge, rechts neben den Ausgaengen).</summary>
        private void ApplyStudioUi500()
        {
            if (_settings.StudioUiOn && _side500 == null)
            {
                _side500 = new StudioSide500 { Dock = DockStyle.Right, Items = SideItems500, Tip = SideTip500 };
                ApplyTouch510();
                _side500.Clicked += OnSide500;
                SuspendLayout();
                Controls.Add(_side500);
                Controls.SetChildIndex(_side500, Controls.GetChildIndex(_bridge));   // vor der Meterbridge andocken = darunter, ganz rechts
                ResumeLayout(true);
                _sideSig500 = null;
            }
            else if (!_settings.StudioUiOn && _side500 != null)
            {
                if (_layer510 != 0) { _layer510 = 0; BuildChannelStrips(); }
                SuspendLayout();
                Controls.Remove(_side500);
                _side500.Dispose();
                _side500 = null;
                ResumeLayout(true);
            }
            UpdateOutputHostWidth();
            ApplyTopHide521();   // 5.2.1: Leiste oben im Studio-Look ausblenden
            MarkBgDirty();
        }

        private void TickStudioUi500(double now)
        {
            _sideNow500 = now;
            if (_side500 == null || now < _nextSide500) return;
            _nextSide500 = now + 0.15;
            var items = SideItems500();
            string sig = Theme.Design + "|" + _side500.Width + "|" + string.Join(";", items.Select(i => i.Id + "," + i.Text + "," + i.Small + "," + i.On + "," + i.Act + "," + i.Off));
            if (sig != _sideSig500) { _sideSig500 = sig; _side500.Invalidate(); }
        }

        private List<StudioSide500.Item> SideItems500()
        {
            var l = new List<StudioSide500.Item>();
            // Anzeige: Szene oder was gerade laeuft
            var sc = _settings.Scenes.FirstOrDefault(x => x != null && x.Id == _sceneLit346);
            var np = !_settings.NowPlayingOff ? _nowPlaying?.Current : null;
            if (np != null && (!string.IsNullOrEmpty(np.Title) || !string.IsNullOrEmpty(np.Artist)))
                l.Add(new StudioSide500.Item { Kind = 4, Id = TopHidden521 ? "np" : null, Small = np.Playing ? "▶ LÄUFT" : "❚❚ PAUSE", Text = string.Join(" – ", new[] { np.Artist, np.Title }.Where(x => !string.IsNullOrEmpty(x))) });
            else l.Add(new StudioSide500.Item { Kind = 4, Small = sc != null ? "SZENE" : "MISCHPULT", Text = sc != null ? sc.Name : Environment.MachineName });
            if (TopHidden521) AddTopItems521(l, 0, np);   // 5.2.1: Hinweis und Musik-Tasten aus der Leiste oben
            // 5.1: Ebenen (nur mit Gruppen), EDIT mit grosser EQ-Kurve, A/B
            if (_settings.Groups.Count > 0)
            {
                l.Add(new StudioSide500.Item { Kind = 2, Text = "EBENE" });
                l.Add(new StudioSide500.Item { Id = "lay:0", Text = "ALLE", On = _layer510 == 0 });
                l.Add(new StudioSide500.Item { Id = "lay:1", Text = "KANÄLE", On = _layer510 == 1 });
                l.Add(new StudioSide500.Item { Id = "lay:2", Text = "GRUPPEN", On = _layer510 == 2 });
            }
            l.Add(new StudioSide500.Item { Id = "edit", Text = "EDIT ▾", Small = "EQ-Kurve" });
            if (_settings.AbOn)
                l.Add(new StudioSide500.Item { Id = "ab", Text = "A / B", Small = _settings.AbA == null ? "A merken" : _settings.AbB == null ? "B merken" : _abCur510 == 1 ? "jetzt B" : _abCur510 == 0 ? "jetzt A" : "wechseln", On = _abCur510 >= 0 && _settings.AbB != null });
            l.Add(new StudioSide500.Item { Kind = 2, Text = "SZENEN" });
            foreach (var s in _settings.Scenes)
                if (s != null && !string.IsNullOrEmpty(s.Id)) l.Add(new StudioSide500.Item { Id = "sc:" + s.Id, Text = s.Name ?? "Szene", On = s.Id == _sceneLit346 });
            l.Add(new StudioSide500.Item { Id = "scadd", Text = "＋ SPEICHERN" });
            if (_settings.MuteGroupsOn && _settings.MuteGroups != null && _settings.MuteGroups.Count > 0)
            {
                l.Add(new StudioSide500.Item { Kind = 2, Text = "MUTE-GRUPPEN" });
                for (int i = 0; i < _settings.MuteGroups.Count; i++)
                    l.Add(new StudioSide500.Item { Id = "mg:" + i, Text = _settings.MuteGroups[i].Name ?? "Gruppe", On = _settings.MuteGroups[i].On });
            }
            l.Add(new StudioSide500.Item { Kind = 3 });
            if (TopHidden521) AddTopItems521(l, 1, np);   // 5.2.1: AUFNAHME, NACHT
            if (_settings.UndoOn)
            {
                string u = UndoText500;
                l.Add(new StudioSide500.Item { Id = "undo", Text = "↶ ZURÜCK", Small = u ?? "nichts", Off = u == null });
            }
            string who = _settings.DuckOn ? RemoteDuckWho440(DuckSources430(_sideNow500)) : null;
            l.Add(new StudioSide500.Item { Id = "duck", Kind = 1, Text = "DUCKING", Small = _settings.DuckOn ? (who ?? "AN") : "AUS", On = _settings.DuckOn, Act = _settings.DuckOn && _duckActive });
            var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
            l.Add(new StudioSide500.Item { Id = "mall", Kind = 1, Text = "ALLE\nSTUMM", On = ch.Count > 0 && ch.All(c => c.Mute) });
            if (TopHidden521) AddTopItems521(l, 2, np);   // 5.2.1: OPTIONEN und „mehr“
            return l;
        }

        private string SideTip500(string id)
        {
            if (id == null) return null;
            if (id.StartsWith("sc:")) return "Szene laden";
            if (id == "scmore") return "Alle Szenen";
            if (id.StartsWith("lay:")) return "Welche Züge im Pult stehen";
            if (id == "edit") return "Große EQ-Kurve für einen Kanal";
            if (id == "ab") return "A/B-Vergleich – Rechtsklick: Menü";
            if (id == "scadd") return "Aktuellen Mix als neue Szene speichern";
            if (id.StartsWith("mg:")) return "Mute-Gruppe an/aus";
            if (id == "undo") return (UndoText500 != null ? "Rückgängig: " + UndoText500 : "Nichts mehr rückgängig zu machen") + "\nRechtsklick: Verlauf";
            if (id == "duck") return "DUCKING an/aus\nRechtsklick: einstellen";
            if (id == "mall") return "Alle Kanäle stumm – nochmal: wieder wie vorher";
            return SideTip521(id);
        }

        private void OnSide500(string id, bool right)
        {
            if (id == "scmore") { ShowScenesMenu(); return; }
            if (OnSide521(id, right)) { _sideSig500 = null; _nextSide500 = 0; return; }   // 5.2.1
            if (id.StartsWith("lay:") && int.TryParse(id.Substring(4), out int lay)) { SetLayer510(lay); return; }
            if (id == "edit") { ShowEditMenu510(); return; }
            if (id == "ab") { if (right) ShowAbMenu510(Cursor.Position); else AbSwitch510(); _sideSig500 = null; return; }
            if (id.StartsWith("sc:"))
            {
                if (right) { ShowScenesMenu(); return; }
                var sc = _settings.Scenes.FirstOrDefault(x => x != null && "sc:" + x.Id == id);
                if (sc != null) ApplyScene(sc, "Szene");
            }
            else if (id == "scadd") BeginInvoke(new Action(SaveNewScene));
            else if (id.StartsWith("mg:") && int.TryParse(id.Substring(3), out int i)) ToggleMuteGroup400(i);
            else if (id == "undo") { if (right) ShowHistory500(); else Undo500(); }
            else if (id == "duck") { if (right) { if (_settings.DuckPresetsOn) ShowDuckMenu430(); else ShowDuckDialog(); } else ToggleDuck(false); }
            else if (id == "mall") MuteAll500();
            _sideSig500 = null;
            _nextSide500 = 0;
        }

        /// <summary>ALLE STUMM: alle Kanaele stumm – nochmal: die vorher hoerbaren wieder an.</summary>
        private void MuteAll500()
        {
            var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
            if (ch.Count == 0) return;
            if (!ch.All(c => c.Mute))
            {
                _muteAllSet500 = ch.Where(c => !c.Mute).Select(c => c.Id).ToList();
                foreach (var id in _muteAllSet500) MiniToggleMute("ch:" + id);
            }
            else
            {
                var ids = _muteAllSet500 != null && _muteAllSet500.Count > 0 ? _muteAllSet500 : ch.Select(c => c.Id).ToList();
                foreach (var id in ids) { var c = ch.FirstOrDefault(x => x.Id == id); if (c != null && c.Mute) MiniToggleMute("ch:" + id); }
                _muteAllSet500 = null;
            }
        }

        private void AddStudioUi500(SPage p)
        {
            p.Section("Studio-Oberfläche (5.0)");
            p.Toggle("Studio-Oberfläche", "Das Pult am PC wie die Studio-Ansicht am Tablet – direkt im Mischpult-Fenster, ohne Browser: rechts die Studio-Leiste mit Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING und ALLE STUMM, dazu das Design „Digitalpult“. " +
                    "Ausschalten = alles wie vorher, auch das Design.",
                () => _settings.StudioUiOn, v => SetStudioUi500(v));
            p.Toggle("… mit Design „Digitalpult“", "Fast schwarze Züge mit Linie in der Kanalfarbe, graue Tasten, Anzeigen in Cyan. Aus = nur die Studio-Leiste, dein Design bleibt.",
                () => !_settings.StudioUiDesignOff, v => { _settings.StudioUiDesignOff = !v; SetStudioDesign500(v && _settings.StudioUiOn); ScheduleSave(); })
                .Enabled = () => _settings.StudioUiOn;
            p.Toggle("Große Tasten für Touchscreens", "Die Studio-Leiste wird breiter und ihre Tasten größer – gut zum Tippen auf Touchscreen-PCs und Tablets mit Windows.",
                () => _settings.StudioUiTouch, v => { _settings.StudioUiTouch = v; ApplyTouch510(); ScheduleSave(); })
                .Enabled = () => _settings.StudioUiOn;
            AddStudioUi521(p);   // 5.2.1
        }

        /// <summary>5.1: Breite und Tastengroesse der Studio-Leiste (normal oder fuer Touch).</summary>
        private void ApplyTouch510()
        {
            if (_side500 == null) return;
            _side500.Big = _settings.StudioUiTouch ? 1.35f : 1f;
            _side500.Width = Theme.Px(_settings.StudioUiTouch ? 158 : 118);
            _sideSig500 = null;
            _side500.Invalidate();
        }

        /// <summary>5.1: EDIT – grosse EQ-Kurve fuer einen Kanal (wie EDIT in der Studio-Ansicht am Tablet).</summary>
        private void ShowEditMenu510()
        {
            var m = NewMenu();
            m.ShowCheckMargin = false; m.ShowImageMargin = false;
            m.Items.Add(Header("EDIT – EQ-Kurve für …"));
            m.Items.Add(new ToolStripSeparator());
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                var cc = c;
                m.Items.Add(new ToolStripMenuItem(c.Name, null, (s, e) => BeginInvoke(new Action(() => ShowBigEq(cc)))) { ForeColor = System.Drawing.Color.FromArgb(c.Color) });
            }
            m.Show(Cursor.Position);
        }
    }
}
