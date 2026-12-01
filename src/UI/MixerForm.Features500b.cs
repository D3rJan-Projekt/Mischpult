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
                _side500.Clicked += OnSide500;
                SuspendLayout();
                Controls.Add(_side500);
                Controls.SetChildIndex(_side500, Controls.GetChildIndex(_bridge));   // vor der Meterbridge andocken = darunter, ganz rechts
                ResumeLayout(true);
                _sideSig500 = null;
            }
            else if (!_settings.StudioUiOn && _side500 != null)
            {
                SuspendLayout();
                Controls.Remove(_side500);
                _side500.Dispose();
                _side500 = null;
                ResumeLayout(true);
            }
            UpdateOutputHostWidth();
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
                l.Add(new StudioSide500.Item { Kind = 4, Small = np.Playing ? "▶ LÄUFT" : "❚❚ PAUSE", Text = string.Join(" – ", new[] { np.Artist, np.Title }.Where(x => !string.IsNullOrEmpty(x))) });
            else l.Add(new StudioSide500.Item { Kind = 4, Small = sc != null ? "SZENE" : "MISCHPULT", Text = sc != null ? sc.Name : Environment.MachineName });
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
            if (_settings.UndoOn)
            {
                string u = UndoText500;
                l.Add(new StudioSide500.Item { Id = "undo", Text = "↶ ZURÜCK", Small = u ?? "nichts", Off = u == null });
            }
            string who = _settings.DuckOn ? RemoteDuckWho440(DuckSources430(_sideNow500)) : null;
            l.Add(new StudioSide500.Item { Id = "duck", Kind = 1, Text = "DUCKING", Small = _settings.DuckOn ? (who ?? "AN") : "AUS", On = _settings.DuckOn, Act = _settings.DuckOn && _duckActive });
            var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
            l.Add(new StudioSide500.Item { Id = "mall", Kind = 1, Text = "ALLE\nSTUMM", On = ch.Count > 0 && ch.All(c => c.Mute) });
            return l;
        }

        private string SideTip500(string id)
        {
            if (id == null) return null;
            if (id.StartsWith("sc:")) return "Szene laden";
            if (id == "scadd") return "Aktuellen Mix als neue Szene speichern";
            if (id.StartsWith("mg:")) return "Mute-Gruppe an/aus";
            if (id == "undo") return (UndoText500 != null ? "Rückgängig: " + UndoText500 : "Nichts mehr rückgängig zu machen") + "\nRechtsklick: Verlauf";
            if (id == "duck") return "DUCKING an/aus\nRechtsklick: einstellen";
            if (id == "mall") return "Alle Kanäle stumm – nochmal: wieder wie vorher";
            return null;
        }

        private void OnSide500(string id, bool right)
        {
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
        }
    }
}
