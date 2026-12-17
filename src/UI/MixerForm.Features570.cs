using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.7: Mehr ZG01 im Pult – Zug „ZG01 FX“ (Effekt waehlen, an/aus, Szenen 1–16 in Baenken, VC/FX/HALL, Hall-Fader)
    /// und „Im Stream stumm“ fuer Mikro, Voice und Game im Rechtsklick-Menue.
    /// </summary>
    internal sealed partial class MixerForm
    {
        /// <summary>Szenen-Bank (0..3) fuer den FX-Zug – eigene Wahl, sonst die von ZGDeck.</summary>
        internal int ZgBank570(ZgDeckClient zg)
        {
            int b = _settings.Zg01Bank;
            if (b >= 1 && b <= 4) return b - 1;
            return zg != null && zg.SceneBank >= 0 ? zg.SceneBank : 0;
        }

        internal void SetZgBank570(int bank)
        {
            _settings.Zg01Bank = Math.Max(0, Math.Min(3, bank)) + 1;
            ScheduleSave();
        }

        internal void ZgOsd570(string title, string text) => ShowOsd(title, text, -1, Zg01Strip.FxColor);

        /// <summary>Effekt-Auswahl: Kategorien aus ZGDeck als Untermenues.</summary>
        internal void ShowZgFxMenu570(Zg01Strip strip, Point at)
        {
            var z = _zg540;
            var m = NewMenu();
            if (z == null || !z.Connected) { m.Items.Add(new ToolStripMenuItem("ZGDeck läuft nicht") { Enabled = false }); m.Show(at); return; }
            string cur = strip.CurrentFx570 ?? "";
            var lib = z.FxLibrary;
            if (lib == null || lib.Count == 0) m.Items.Add(new ToolStripMenuItem("Keine Effekte von ZGDeck bekommen") { Enabled = false });
            foreach (var cat in lib ?? Enumerable.Empty<System.Collections.Generic.KeyValuePair<string, string[]>>())
            {
                var sub = new ToolStripMenuItem(cat.Key.Replace("&", "&&")) { Checked = cat.Value.Contains(cur) };   // & sonst als Tastenkuerzel
                foreach (var name in cat.Value)
                {
                    string n = name;
                    sub.DropDownItems.Add(new ToolStripMenuItem(n.Replace("&", "&&"), null, (o, e) => strip.PickFx570(n)) { Checked = n == cur });
                }
                m.Items.Add(sub);
            }
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Alle Effekte aus", null, (o, e) => strip.PickFx570("Aus")) { Enabled = z.Fx.Length > 0 || z.VcOn || z.VfxOn || z.RevOn });
            m.Items.Add(new ToolStripSeparator());
            AddZgCommon570(m, strip);
            m.Show(at);
        }

        /// <summary>5.7: Stream-Stumm fuer Mikro, Voice und Game (im Rechtsklick-Menue des Zugs).</summary>
        private void AddZgStream570(ToolStripItemCollection items, Zg01Strip strip)
        {
            var z = _zg540;
            if (z == null || !z.Connected) return;
            string param; bool on; string what;
            switch (strip.What)
            {
                case Zg01Strip.Kind.Mic: param = "strm_mic_mute"; on = z.StrmMicMute; what = "Mikro"; break;
                case Zg01Strip.Kind.Voice: param = "strm_voice_mute"; on = z.StrmVoiceMute; what = "Voice"; break;
                case Zg01Strip.Kind.Game: param = "strm_game_mute"; on = z.StrmGameMute; what = "Game"; break;
                default: return;
            }
            items.Add(new ToolStripMenuItem(what + " im Stream stumm", null, (o, e) => { z.SetSwitch(param, !on); strip.InvalidateChrome(); })
            {
                Checked = on,
                ToolTipText = "Nur der Stream-Mix des ZG01 (was über USB „Stream“ rausgeht) – im Kopfhörer bleibt es, wie es ist.",
            });
        }

        /// <summary>Was in jedem ZG01-Menue unten steht (ZGDeck-Zustand, Einstellungen, ausblenden).</summary>
        private void AddZgCommon570(ContextMenuStrip m, Zg01Strip strip)
        {
            m.Items.Add(new ToolStripMenuItem("ZGDeck: " + (_zg540?.Status ?? "aus")) { Enabled = false });
            m.Items.Add(new ToolStripMenuItem("Einstellungen …", null, (o, e) => ShowSettings("Fenster & Verbindungen")));
            AddZgShow590(m.Items);   // 5.9.1
            AddDescItem550(m.Items, strip);
            AddOutputMoveItems550(m.Items, strip);
            m.Items.Add(new ToolStripMenuItem("Diesen Zug ausblenden", null, (o, e) => ToggleHidden550(strip.BridgeKey)));
        }
    }
}
