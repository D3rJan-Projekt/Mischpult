using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.12: Bass-Boost – Taste BASS am MASTER: hebt den Bass (Tiefen-Regal bei 120 Hz, wie der EQ) um 4, 6, 9 oder 12 dB an,
    /// fuer alle Kanaele ausser denen, die du ausnimmst (am Anfang: die Sprach-Kanaele, also die Ducking-Ausloeser).
    /// Damit nichts uebersteuert, wird der Kanal dabei um die Haelfte der Anhebung leiser (abschaltbar). Standard aus.
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal static readonly int[] BassDbValues5120 = { 4, 6, 9, 12 };
        internal static readonly string[] BassNames5120 = { "Leicht (+4 dB)", "Mittel (+6 dB)", "Stark (+9 dB)", "Extra (+12 dB)" };
        internal static readonly Color BassColor5120 = Color.FromArgb(0xff, 0x6a, 0x3d);

        /// <summary>Anhebung in dB (4, 6, 9, 12).</summary>
        public int BassDb5120 => BassDbValues5120.Contains(_settings.BassDb) ? _settings.BassDb : 6;

        /// <summary>Bass-Boost wirkt gerade (Taste da, an, Windows kann den EQ-Weg).</summary>
        public bool BassActive5120 => _settings.BassKeyOn && _settings.BassOn && _snap.EqSupported;

        /// <summary>Taste BASS leuchtet (an – auch wenn Windows es nicht kann, dann durchgestrichen).</summary>
        public bool BassKeyLit5120 => _settings.BassOn;

        /// <summary>Eintrag im Schnellmenue und im Infobereich.</summary>
        private void AddMenu5120(ContextMenuStrip m)
        {
            if (!_settings.BassKeyOn) return;
            m.Items.Add(new ToolStripMenuItem("Bass-Boost", null, (s, e) => ToggleBass5120(true)) { Checked = _settings.BassOn });
        }

        /// <summary>An, aber auf diesem Windows nicht moeglich.</summary>
        public bool BassUnavailable5120 => _settings.BassKeyOn && _settings.BassOn && !_snap.EqSupported && _snap.Structure != "";

        /// <summary>Kanaele ohne Bass-Boost – beim ersten Mal: die Sprach-Kanaele (Ducking-Ausloeser), da droehnt Bass nur.</summary>
        private List<string> BassSkip5120
        {
            get
            {
                if (_settings.BassSkip == null)
                    _settings.BassSkip = _settings.Channels.Where(c => !c.IsCatchAll && _settings.IsDuckTrigger(c.Id)).Select(c => c.Id).ToList();
                return _settings.BassSkip;
            }
        }

        /// <summary>Anhebung fuer einen Kanal (0 = keine).</summary>
        private float BassBoostFor5120(ChannelConfig c)
        {
            if (c == null || !BassActive5120) return 0f;
            return BassSkip5120.Contains(c.Id) ? 0f : BassDb5120;
        }

        /// <summary>Wie viel leiser der Kanal dafuer wird (gegen Uebersteuern).</summary>
        private float BassHeadroom5120(float boost) => _settings.BassHeadroomOff ? 0f : boost * 0.5f;

        public void ToggleBass5120(bool osd)
        {
            if (!_settings.BassKeyOn) return;
            if (!_snap.EqSupported && _snap.Structure != "" && !_settings.BassOn)
            {
                if (osd) ShowOsd("Bass-Boost", "nicht verfügbar", -1, Theme.MuteRed);
                else MessageBox.Show(this, _snap.EqStatus ?? "Bass-Boost braucht Windows 10 Version 2004 oder neuer (wie der EQ).", "Mischpult", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SetBass5120(!_settings.BassOn, osd);
        }

        public void SetBass5120(bool on, bool osd)
        {
            _settings.BassOn = on;
            PushPolicy();
            RefreshOutputKeys();
            foreach (var s in _channelStrips) s.InvalidateChrome();
            ScheduleSave();
            if (osd) ShowOsd("Bass-Boost", on ? "AN · +" + BassDb5120 + " dB" : "AUS", -1, on ? BassColor5120 : Theme.TextDim);
        }

        private void SetBassDb5120(int db)
        {
            _settings.BassDb = BassDbValues5120.Contains(db) ? db : 6;
            if (_settings.BassOn) PushPolicy();
            RefreshOutputKeys();
            ScheduleSave();
        }

        private void SetBassSkip5120(string id, bool skip)
        {
            var l = BassSkip5120;
            if (skip && !l.Contains(id)) l.Add(id);
            if (!skip) l.Remove(id);
            if (_settings.BassOn) PushPolicy();
            RefreshOutputKeys();
            ScheduleSave();
        }

        private void SetBassKey5120(bool on)
        {
            _settings.BassKeyOn = on;
            OutputStrip.BassKeyOn = on;
            if (on) { var _ = BassSkip5120; }   // Sprach-Kanaele gleich ausnehmen
            RelayoutAllStrips();
            RefreshStrips();
            PushPolicy();
            ScheduleSave();
        }

        /// <summary>Was der Bass-Boost gerade tut (Tooltip, Einstellungen).</summary>
        public string BassText5120()
        {
            if (!_settings.BassKeyOn) return "Taste BASS ist aus.";
            if (BassUnavailable5120) return "Auf diesem Windows nicht verfügbar (braucht Windows 10 Version 2004 oder neuer).";
            var skip = _settings.Channels.Where(c => BassSkip5120.Contains(c.Id)).Select(c => c.Name).ToList();
            return (_settings.BassOn ? "An: +" + BassDb5120 + " dB Bass" : "Aus (+" + BassDb5120 + " dB, wenn an)") +
                   (skip.Count > 0 ? ", nicht für " + string.Join(", ", skip) : ", für alle Kanäle") + ".";
        }

        public string BassTip5120() =>
            "Bass-Boost " + (_settings.BassOn ? "an" : "aus") + ": mehr Bass für Musik, Filme und Spiele\n" + BassText5120() +
            "\nLäuft wie der EQ durch das Mischpult · Rechtsklick: Stärke und Kanäle";

        public void ShowBassMenu5120(Point screen)
        {
            var m = NewMenu();
            m.ShowCheckMargin = true;
            m.ShowImageMargin = false;
            m.Items.Add(Header("Bass-Boost – mehr Bass"));
            m.Items.Add(Hint("Hebt die Tiefen an (bis 120 Hz), wie der Bass-Regler im EQ."));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Bass-Boost an", null, (s, e) => ToggleBass5120(false)) { Checked = _settings.BassOn });
            m.Items.Add(new ToolStripSeparator());
            for (int i = 0; i < BassDbValues5120.Length; i++)
            {
                int db = BassDbValues5120[i];
                m.Items.Add(new ToolStripMenuItem(BassNames5120[i] + (db == 6 ? "  – Standard" : ""), null, (s, e) => SetBassDb5120(db)) { Checked = BassDb5120 == db });
            }
            m.Items.Add(new ToolStripSeparator());
            var ch = new ToolStripMenuItem("Für welche Kanäle");
            foreach (var c in _settings.Channels)
            {
                var cc = c;
                bool on = !BassSkip5120.Contains(c.Id);
                var it = new ToolStripMenuItem(c.Name + (_settings.IsDuckTrigger(c.Id) ? "  (Sprache)" : "")) { Checked = on, CheckOnClick = true };
                it.CheckedChanged += (s, e) => SetBassSkip5120(cc.Id, !it.Checked);
                ch.DropDownItems.Add(it);
            }
            ch.DropDown.Closing += (s, e) => { if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true; };   // mehrere anklicken
            m.Items.Add(ch);
            m.Items.Add(new ToolStripMenuItem("Lautstärke ausgleichen (gegen Übersteuern)", null, (s, e) => { _settings.BassHeadroomOff = !_settings.BassHeadroomOff; PushPolicy(); ScheduleSave(); })
            {
                Checked = !_settings.BassHeadroomOff,
                ToolTipText = "An: der Kanal wird um die Hälfte der Anhebung leiser – so verzerrt es bei lauten Stellen nicht.\nAus: voller Pegel (kann bei lauter Musik übersteuern)."
            });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Taste BASS ausblenden", null, (s, e) => SetBassKey5120(false)));
            m.Show(screen);
        }

        /// <summary>Einstellungen (Ton, nach Loudness).</summary>
        private void AddBass5120(SPage p)
        {
            p.Section("Bass-Boost");
            p.Toggle("Bass-Boost (Taste BASS)", "Neben GEHÖRSCHUTZ am MASTER eine Taste BASS: hebt die Tiefen an (bis 120 Hz) – für Musik, Filme und Spiele. Sprach-Kanäle (die das Ducking auslösen) sind zuerst ausgenommen, " +
                    "damit Stimmen nicht dröhnen. Rechtsklick auf BASS: Stärke und Kanäle. Auch als Tastenkürzel und in der Kopfleiste. Solange er an ist, laufen die Kanäle wie beim EQ durch das Mischpult (ca. 30–50 ms Verzögerung). Braucht Windows 10 Version 2004 oder neuer.",
                () => _settings.BassKeyOn, v => SetBassKey5120(v));
            p.Toggle("Bass-Boost an", () => BassText5120(), () => _settings.BassOn, v => { if (v != _settings.BassOn) SetBass5120(v, false); })
                .Visible = () => _settings.BassKeyOn;
            p.Choice("Bass-Boost: Stärke", () => "Wie viel mehr Bass.", BassNames5120,
                () => Math.Max(0, Array.IndexOf(BassDbValues5120, BassDb5120)), i => SetBassDb5120(BassDbValues5120[Math.Max(0, Math.Min(3, i))]))
                .Visible = () => _settings.BassKeyOn;
            p.Toggle("Bass-Boost: Lautstärke ausgleichen", "Der Kanal wird um die Hälfte der Anhebung leiser, damit laute Stellen nicht verzerren. Aus = voller Pegel.",
                () => !_settings.BassHeadroomOff, v => { _settings.BassHeadroomOff = !v; PushPolicy(); ScheduleSave(); })
                .Visible = () => _settings.BassKeyOn;
            p.Button("Bass-Boost: Kanäle", () => BassText5120(), () => "Auswählen …", r => ShowBassMenu5120(Cursor.Position))
                .Visible = () => _settings.BassKeyOn;
        }
    }
}
