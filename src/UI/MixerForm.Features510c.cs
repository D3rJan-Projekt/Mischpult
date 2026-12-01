using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.1 – Gast-Code fuer die Fernbedienung: ein zweiter Code, z. B. fuer Freunde. Gaeste duerfen nur zuschauen,
    /// nur die Musik steuern (Play/Pause, Weiter, Zurueck und einen Kanal) oder Kanaele regeln (ohne Ausgaenge,
    /// EQ, Aufnahme, Szenen speichern, Namen …). Das Pult prueft jeden Befehl selbst. Schalter „Gast-Code“ (zuerst aus).
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal static readonly string[] GuestLevelNames510 = { "nur zuschauen", "nur Musik", "Kanäle regeln" };

        private ChannelConfig GuestMusicChannel510()
        {
            var l = _settings.Channels.Where(c => !c.Hidden).ToList();
            return l.FirstOrDefault(c => c.Id == _settings.GuestChannel)
                ?? l.FirstOrDefault(c => string.Equals(c.Name, "MUSIK", StringComparison.CurrentCultureIgnoreCase))
                ?? l.FirstOrDefault();
        }

        /// <summary>Gast-Code und Gast-Infos an den Server geben (oder wegnehmen).</summary>
        private void SyncGuest510()
        {
            if (_remote == null) return;
            if (!_settings.GuestOn) { _remote.GuestCode = null; _remote.GuestInfo = null; return; }
            string demo = _demo ? Environment.GetEnvironmentVariable("MISCHPULT_DEMO_GUESTCODE") : null;   // nur Vorschau
            if (MixerSettings.ValidRemoteCode(demo)) { _settings.GuestCode = demo; int.TryParse(Environment.GetEnvironmentVariable("MISCHPULT_DEMO_GUESTLEVEL"), out int gl); _settings.GuestLevel = gl; }
            if (!MixerSettings.ValidRemoteCode(_settings.GuestCode) || _settings.GuestCode == _settings.RemoteCode) { _settings.GuestCode = NewGuestCode510(); ScheduleSave(); }
            int lvl = Math.Max(0, Math.Min(2, _settings.GuestLevel));
            var mc = lvl == 1 ? GuestMusicChannel510() : null;
            _remote.GuestInfo = "{\"lvl\":" + lvl.ToString(CultureInfo.InvariantCulture) + ",\"txt\":" + J("Gast: " + GuestLevelNames510[lvl]) + (mc != null ? ",\"ch\":" + J("ch:" + mc.Id) : "") + "}";
            _remote.GuestCode = _settings.GuestCode;
        }

        private string NewGuestCode510()
        {
            string c;
            do c = MixerSettings.NewRemoteCode(); while (c == _settings.RemoteCode);
            return c;
        }

        /// <summary>Darf ein Gast diesen Befehl? (wird im Server-Faden aufgerufen – nur lesen)</summary>
        internal bool GuestAllowed510(string name, string id, Dictionary<string, string> a)
        {
            if (!_settings.GuestOn) return false;
            int lvl = _settings.GuestLevel;
            if (lvl <= 0) return false;
            if (name == "media") return true;
            if (lvl == 1)
            {
                var mc = GuestMusicChannel510();
                return mc != null && (name == "pos" || name == "mute") && id == "ch:" + mc.Id;
            }
            // Kanaele regeln: Lautstaerke, MUTE, Apps, Szenen laden – keine Ausgaenge, kein Stream, nichts Bleibendes
            switch (name)
            {
                case "pos":
                case "mute":
                    return id != null && (id.StartsWith("ch:") || id.StartsWith("grp:"));
                case "app":
                case "scene":
                case "solo":
                    return true;
            }
            return false;
        }

        private void AddGuest510(SPage p)
        {
            p.Toggle("Gast-Code", () => "Ein zweiter Code für Freunde oder die Familie: Sie öffnen dieselbe Adresse, dürfen aber weniger – " + GuestLevelNames510[Math.Max(0, Math.Min(2, _settings.GuestLevel))] + ". Das Pult prüft jeden Befehl selbst. Dein normaler Code bleibt, wie er ist.",
                () => _settings.GuestOn, v => { _settings.GuestOn = v; if (v && !MixerSettings.ValidRemoteCode(_settings.GuestCode)) _settings.GuestCode = NewGuestCode510(); SyncGuest510(); ScheduleSave(); })
                .Visible = () => _settings.RemoteOn;
            p.Choice("Gäste dürfen", () => _settings.GuestLevel == 0 ? "Alles sehen (Pegel, Fader, was läuft), aber nichts verändern."
                    : _settings.GuestLevel == 1 ? "Nur Play/Pause, Weiter, Zurück und Lautstärke/MUTE des Musik-Kanals (" + (GuestMusicChannel510()?.Name ?? "–") + ")."
                    : "Kanäle und Apps lauter, leiser, stumm, SOLO und Szenen laden – aber keine Ausgänge, kein EQ, keine Aufnahme, nichts umbenennen oder speichern.",
                GuestLevelNames510, () => Math.Max(0, Math.Min(2, _settings.GuestLevel)), i => { _settings.GuestLevel = i; SyncGuest510(); ScheduleSave(); })
                .Visible = () => _settings.RemoteOn && _settings.GuestOn;
            p.Button("Musik-Kanal für Gäste", "Diesen Kanal dürfen Gäste bei „nur Musik“ lauter, leiser und stumm schalten.", "Wählen ▾", r =>
            {
                var m = NewMenu();
                m.ShowCheckMargin = true; m.ShowImageMargin = false;
                var cur = GuestMusicChannel510();
                foreach (var c in _settings.Channels.Where(x => !x.Hidden))
                {
                    var cc = c;
                    m.Items.Add(new ToolStripMenuItem(c.Name, null, (s, e) => { _settings.GuestChannel = cc.Id; SyncGuest510(); ScheduleSave(); }) { Checked = cur == c });
                }
                ShowMenuAt(m, r);
            }, () => GuestMusicChannel510()?.Name).Visible = () => _settings.RemoteOn && _settings.GuestOn && _settings.GuestLevel == 1;
            p.Button("Gast-Code", "Den Gästen diesen Code geben – oder den Link (der Code ist dann schon drin).", "Link kopieren",
                r =>
                {
                    string u = RemoteUrl440();
                    if (u == null) { ShowOsd("Gast-Code", "Kein Heimnetz gefunden", -1, Theme.MuteRed); return; }
                    try { Clipboard.SetText(u + "/#c=" + _settings.GuestCode); ShowOsd("Gast-Code", "Link kopiert", -1, Theme.Accent); } catch { }
                }, () => _settings.GuestCode).Visible = () => _settings.RemoteOn && _settings.GuestOn;
            p.Button("Neuer Gast-Code", "Der alte Gast-Code gilt danach nicht mehr.", "Neuer Code", r => { _settings.GuestCode = NewGuestCode510(); SyncGuest510(); ScheduleSave(); })
                .Visible = () => _settings.RemoteOn && _settings.GuestOn;
        }
    }
}
