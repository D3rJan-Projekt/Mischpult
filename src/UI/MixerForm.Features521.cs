using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.2.1 – im Studio-Look ist die Leiste oben doppelt (Szenen, DUCKING, ZURÜCK stehen schon rechts).
    /// Sie wird ausgeblendet; was nur oben war, wandert in die Studio-Leiste: Hinweise, Musik-Tasten, AUFNAHME, NACHT,
    /// OPTIONEN und „⋯“ (Mini-Ansicht, Uhr und Sleep-Timer, Sperren, Bild, Zusatz-Tasten, Leiste wieder zeigen).
    /// Abschaltbar: „Leiste oben ausblenden“ unter OPTIONEN → Studio-Oberfläche.
    /// </summary>
    internal sealed partial class MixerForm
    {
        /// <summary>Leiste oben gerade ausgeblendet (Studio-Look an, Leiste nicht gewuenscht).</summary>
        private bool TopHidden521 => _settings != null && _settings.StudioUiOn && !_settings.StudioUiTopOn;

        private void ApplyTopHide521()
        {
            if (_top == null) return;
            bool show = !TopHidden521;
            SuspendLayout();
            _top.Visible = show;
            ResumeLayout(true);
            ApplyOwnTitle();   // ohne Leiste oben: wieder die Windows-Titelleiste (sonst liesse sich das Fenster nicht verschieben)
            _sideSig500 = null;
            MarkBgDirty();
        }

        private void SetTopShown521(bool show)
        {
            _settings.StudioUiTopOn = show;
            ApplyTopHide521();
            ScheduleSave();
        }

        // ================================================================ Studio-Leiste: was sonst oben steht

        /// <summary>where: 0 unter der Anzeige, 1 ueber ZURÜCK, 2 ganz unten.</summary>
        private void AddTopItems521(List<StudioSide500.Item> l, int where, NowPlayingInfo np)
        {
            switch (where)
            {
                case 0:   // (der Hinweis steht seit 5.3 im Baustein „Anzeige“)
                    l.Add(new StudioSide500.Item
                    {
                        Kind = 5,
                        Row = new List<StudioSide500.Item>
                        {
                            new StudioSide500.Item { Id = "prev", Icon = "prev" },
                            new StudioSide500.Item { Id = "play", Icon = np != null && np.Playing ? "pause" : "play" },
                            new StudioSide500.Item { Id = "next", Icon = "next" },
                        },
                    });
                    break;
                case 1:
                    l.Add(new StudioSide500.Item { Id = "rec", Text = _top.RecOn ? (_top.RecText ?? "REC") : "AUFNAHME", On = _top.RecOn });
                    l.Add(new StudioSide500.Item { Id = "night", Text = "NACHT", On = _settings.NightMode });
                    break;
                case 2:
                    l.Add(new StudioSide500.Item
                    {
                        Kind = 5,
                        Row = new List<StudioSide500.Item>
                        {
                            new StudioSide500.Item { Id = "opt", Text = "OPTIONEN", Weight = 2.6f },
                            new StudioSide500.Item { Id = "more", Icon = "more" },
                        },
                    });
                    break;
            }
        }

        private string SideTip521(string id)
        {
            switch (id)
            {
                case "status": return _top.Status;
                case "np": return "Musik: Play / Pause – Rechtsklick: Musik-Menü";
                case "prev": return "Musik: zurück (vorheriger Titel)";
                case "play": return "Musik: Play / Pause – Rechtsklick: Musik-Menü";
                case "next": return "Musik: weiter (nächster Titel)";
                case "rec": return "Aufnahme als WAV starten/stoppen – Rechtsklick: was aufnehmen, Ordner";
                case "night": return "Nachtmodus: Kompressor auf allen Kanälen\n(leise Stellen lauter, laute leiser)";
                case "opt": return "Einstellungen öffnen – Rechtsklick: Schnellmenü";
                case "more": return "Mehr: Mini-Ansicht, Uhr und Sleep-Timer … – und die Leiste oben wieder zeigen";
                case "replay": return "Die letzten Sekunden als Clip speichern (danach Strg+V in Discord) – Rechtsklick: Menü";
                default: return null;
            }
        }

        /// <summary>Klick auf eine Taste aus der Leiste oben (true = erledigt).</summary>
        private bool OnSide521(string id, bool right)
        {
            switch (id)
            {
                case "status": return true;
                case "np":
                case "play":
                    if (right) ShowMediaMenu400(Cursor.Position); else SendMedia("play", false);
                    return true;
                case "prev":
                case "next":
                    if (right) ShowMediaMenu400(Cursor.Position); else SendMedia(id, false);
                    return true;
                case "rec": if (right) ShowRecordMenu(); else ToggleRecording(); return true;
                case "night": if (!right) ToggleNight(false); return true;
                case "opt": if (right) ShowOptionsMenu(); else ShowSettings(); return true;
                case "more": ShowMore521(); return true;
                case "replay": if (right) ShowReplayMenu530(); else SaveReplay530(null); return true;   // 5.3
                default: return false;
            }
        }

        /// <summary>„⋯“: alles, was sonst nur in der Leiste oben steht.</summary>
        private void ShowMore521()
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Mehr"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Mini-Ansicht", null, (s, e) => BeginInvoke(new Action(() => SetMini(true)))) { ToolTipText = "Kleines Fenster, immer im Vordergrund" });
            m.Items.Add(new ToolStripMenuItem("Uhr, Sleep-Timer und Countdown …", null, (s, e) => { var p = Cursor.Position; BeginInvoke(new Action(() => ShowClockMenu(p))); }));
            m.Items.Add(new ToolStripMenuItem("Musik …", null, (s, e) => { var p = Cursor.Position; BeginInvoke(new Action(() => ShowMediaMenu400(p))); }));
            AddMenu5110(m);   // 5.11: Stream-Check
            if (_top.LockButton)
                m.Items.Add(new ToolStripMenuItem(_top.Locked ? "Pult entsperren" : "Pult sperren", null, (s, e) => ToggleLock()) { Checked = _top.Locked });
            if (_top.ShotButton)
                m.Items.Add(new ToolStripMenuItem("Bild vom Pult speichern", null, (s, e) => BeginInvoke(new Action(SavePultShot))));
            // Zusatz-Tasten von oben – ohne die, die schon rechts stehen (ZURÜCK, A/B, Mute-Gruppen)
            bool sideReplay = SideLayout530().Contains("replay");   // 5.3: REPLAY steht schon in der Leiste
            var keys = (_top.TopKeys ?? new List<TopKey>()).Where(k => k.Id != "undo" && k.Id != "ab" && !(k.Id ?? "").StartsWith("mg:") && !(sideReplay && k.Id == "replay")).ToList();
            if (keys.Count > 0)
            {
                m.Items.Add(new ToolStripSeparator());
                foreach (var k in keys)
                {
                    var kk = k;
                    string tip1 = (k.Tip ?? "").Split('\n')[0];
                    string name = !string.IsNullOrEmpty(k.Text) && k.Text.Trim().Length >= 3 ? k.Text : tip1.Length > 0 ? tip1 : k.Text ?? k.Id ?? "";
                    m.Items.Add(new ToolStripMenuItem(Amp520(name), null, (s, e) => { var p = Cursor.Position; BeginInvoke(new Action(() => OnTopKey400(kk.Id, false, p))); })
                    { Checked = k.On, ToolTipText = k.Tip });
                }
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Leiste oben wieder zeigen", null, (s, e) => SetTopShown521(true))
            { ToolTipText = "Abschalten geht auch unter OPTIONEN → Studio-Oberfläche → „Leiste oben ausblenden“." });
            m.Show(new Point(Cursor.Position.X - m.PreferredSize.Width, Cursor.Position.Y - m.PreferredSize.Height));
        }

        // ================================================================ Einstellungen

        private void AddStudioUi521(SPage p)
        {
            p.Toggle("Leiste oben ausblenden", "Im Studio-Look steht sonst vieles doppelt – Szenen, DUCKING und ZURÜCK sind schon rechts in der Studio-Leiste. " +
                    "An = die Leiste oben verschwindet, das Pult bekommt mehr Platz. Was nur oben war, wandert nach rechts: Musik-Tasten, AUFNAHME, NACHT, OPTIONEN und „⋯“ " +
                    "(Mini-Ansicht, Uhr und Sleep-Timer, Sperren, Bild vom Pult, eigene Tasten). Mit „Eigene Titelleiste“ kommt dann die normale Windows-Leiste zurück, damit du das Fenster verschieben kannst.",
                () => !_settings.StudioUiTopOn, v => SetTopShown521(!v))
                .Enabled = () => _settings.StudioUiOn;
        }
    }
}
