using System;
using System.Globalization;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.0 – Live-Verbindung: Handy/Tablet, Studio-Fenster und Stream Deck bekommen jede Aenderung sofort geschickt
    /// (Server-Sent Events unter /api/live), statt mehrmals pro Sekunde nachzufragen. Faellt die Verbindung weg,
    /// fragen die Geraete wie bisher nach. Schalter „Live-Verbindung“ (zuerst aus).
    /// </summary>
    internal sealed partial class MixerForm
    {
        private string LiveStatus500()
        {
            if (!_settings.LiveOn) return "Aus – die Geräte fragen wie bisher mehrmals pro Sekunde nach.";
            int a = _remote?.LiveClients ?? 0, b = _studio470?.LiveClients ?? 0;
            if (a + b == 0) return "An – noch kein Gerät live verbunden (Handy, Studio-Fenster oder Stream Deck einmal neu laden).";
            var parts = new System.Collections.Generic.List<string>();
            if (a > 0) parts.Add(a.ToString(CultureInfo.InvariantCulture) + (a == 1 ? " Gerät im Heimnetz" : " Geräte im Heimnetz"));
            if (b > 0) parts.Add(b.ToString(CultureInfo.InvariantCulture) + " auf diesem PC (Studio-Fenster/Stream Deck)");
            return "Live verbunden: " + string.Join(", ", parts) + ".";
        }

        private void AddLive500(SPage p)
        {
            p.Section("Live-Verbindung (5.0)");
            p.Toggle("Live-Verbindung", "Handy, Tablet, Studio-Fenster und Stream Deck bekommen jede Änderung sofort geschickt, statt ständig nachzufragen – Fader, MUTE und Pegel erscheinen ohne Verzögerung, und es läuft weniger über das WLAN. " +
                    "Klappt die Verbindung einmal nicht, fragen die Geräte einfach wie bisher nach.",
                () => _settings.LiveOn, v => { _settings.LiveOn = v; _nextRemoteState = 0; _nextStudioState470 = 0; ScheduleSave(); });
            p.Info("Zustand", () => LiveStatus500()).Visible = () => _settings.LiveOn;
        }
    }
}
