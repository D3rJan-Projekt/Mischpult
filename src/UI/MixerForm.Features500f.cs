using System;
using System.Collections.Generic;
using System.Drawing;

namespace Mischpult.UI
{
    /// <summary>5.0 – Tour nach dem Update (einmal, abschaltbar) und spaeter jederzeit ueber OPTIONEN → Allgemein.</summary>
    internal sealed partial class MixerForm
    {
        private TourWindow500 _tour500;

        private void ShowAfterUpdate500()
        {
            if (!_settings.Tour500Off && !_settings.Tour500Done && Program.Version.StartsWith("5.", StringComparison.Ordinal)) ShowTour500(0);
            else ShowWhatsNew();
        }

        private List<TourWindow500.Page> TourPages500() => new List<TourWindow500.Page>
        {
            new TourWindow500.Page { Glyph = "hello", Title = "Willkommen in Mischpult 5.0",
                Text = "Das große Update – in einer Minute durch das Neue. Alles ist zuerst aus: Schalte hier ein, was dir gefällt. Später geht alles unter OPTIONEN, jedes Teil einzeln." },
            new TourWindow500.Page { Glyph = "studio", Title = "Studio-Oberfläche am PC",
                Text = "Das Pult wie die Studio-Ansicht am Tablet – direkt hier im Fenster, ohne Browser: rechts die Studio-Leiste mit Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING und ALLE STUMM, dazu das neue Design „Digitalpult“. Ausschalten = alles wie vorher.",
                Toggle = "Studio-Oberfläche", Get = () => _settings.StudioUiOn, Set = SetStudioUi500 },
            new TourWindow500.Page { Glyph = "undo", Title = "Rückgängig und Verlauf",
                Text = "Strg+Z nimmt die letzte Änderung zurück, Strg+Y holt sie wieder. Strg+H zeigt den Verlauf: jede Änderung mit Uhrzeit und woher sie kam (PC, Handy, Studio-Fenster, Stream Deck …) – „Zurück hierhin“ springt auf einen früheren Stand.",
                Toggle = "Rückgängig und Verlauf", Get = () => _settings.UndoOn, Set = v => { _settings.UndoOn = v; if (!v) ClearHistory500(); RefreshTopKeys400(); ScheduleSave(); },
                Extra = "Verlauf öffnen", ExtraClick = () => ShowHistory500() },
            new TourWindow500.Page { Glyph = "live", Title = "Live-Verbindung",
                Text = "Handy, Tablet, Studio-Fenster und Stream Deck bekommen jede Änderung sofort geschickt, statt ständig nachzufragen – Fader, MUTE und Pegel ohne Verzögerung, und weniger Verkehr im WLAN.",
                Toggle = "Live-Verbindung", Get = () => _settings.LiveOn, Set = v => { _settings.LiveOn = v; _nextRemoteState = 0; _nextStudioState470 = 0; ScheduleSave(); } },
            new TourWindow500.Page { Glyph = "api", Title = "Offene Schnittstelle",
                Text = "Bitfocus Companion, Touch Portal, Streamer.bot, Home Assistant & Co. steuern das Pult über einfache Adressen wie …/api/v1/channel/MUSIK/mute – nur mit Schlüssel und nur auf diesem PC oder im Heimnetz.",
                Toggle = "Offene Schnittstelle", Get = () => _settings.ApiOn, Set = v => { _settings.ApiOn = v; if (v && !ValidApiKey500(_settings.ApiKey)) _settings.ApiKey = NewApiKey500(); _nextApi500 = 0; ScheduleSave(); },
                Extra = "Einstellungen und Schlüssel", ExtraClick = () => ShowSettings("Fenster & Verbindungen") },
            new TourWindow500.Page { Glyph = "rules", Title = "Regeln „Wenn … dann …“",
                Text = "Eigene Abläufe zusammenklicken: „Wenn Discord startet, dann SPIEL auf −20 dB – danach zurück“, „Wenn CHAT spielt, dann Musik pausieren“ oder „Um 22:00 Uhr Szene Nacht“.",
                Toggle = "Regeln", Get = () => _settings.RulesOn, Set = v => { _settings.RulesOn = v; _ruleRun500.Clear(); ScheduleSave(); },
                Extra = "Regeln öffnen", ExtraClick = () => ShowRules500() },
            new TourWindow500.Page { Glyph = "deck", Title = "Stream Deck: Kanal-Ordner",
                Text = "Druck auf eine Pegel-Taste: die Mischpult-Tasten der Seite werden zum Ordner für den Kanal – ZURÜCK, MUTE, LEISER, LAUTER, SOLO, 0 dB, EQ, COMP. Neu ist auch die Taste „Rückgängig“. Nach dem Update das Plugin einmal neu installieren.",
                Toggle = "Stream Deck", Get = () => _settings.StreamDeckOn, Set = v => { _settings.StreamDeckOn = v; if (v) StartStudio470(); else if (!LocalApiOn490) StopStudio470(); SyncSdConfig490(); ScheduleSave(); },
                Extra = "Plugin installieren …", ExtraClick = () => InstallSdPlugin490() },
            new TourWindow500.Page { Glyph = "done", Title = "Fertig!",
                Text = "Alles lässt sich jederzeit unter OPTIONEN an- und ausschalten. Die Tour findest du unter OPTIONEN → Allgemein → „Tour zu 5.0“.",
                Extra = "Alle Neuheiten ansehen", ExtraClick = () => ShowWhatsNew() },
        };

        internal void ShowTour500(int page)
        {
            _settings.Tour500Done = true;
            ScheduleSave();
            if (_tour500 != null && !_tour500.IsDisposed) { _tour500.Activate(); return; }
            _tour500 = new TourWindow500(TourPages500(), page);
            _tour500.FormClosed += (s, e) => _tour500 = null;
            _tour500.Location = OnScreen400(new Point(Left + (Width - _tour500.Width) / 2, Top + Theme.Px(100)), _tour500.Size);
            if (Visible) _tour500.Show(this); else _tour500.Show();
        }

        private void AddTour500(SPage p)
        {
            p.Toggle("Nach dem Update auf 5.0 die Tour zeigen", "Einmal nach dem Update: die Neuheiten Seite für Seite, jede mit Schalter zum gleich Einschalten.",
                () => !_settings.Tour500Off, v => { _settings.Tour500Off = !v; ScheduleSave(); });
            p.Button("Tour zu 5.0", "Studio-Oberfläche, Rückgängig, Live-Verbindung, Schnittstelle, Regeln und Stream Deck – Seite für Seite.", "Starten", r => ShowTour500(0));
        }

        private void DemoTour500()
        {
            if (!DemoOn("TOUR")) return;
            int.TryParse(Environment.GetEnvironmentVariable("MISCHPULT_DEMO_TOURPAGE"), out int pg);
            DemoLater(() => ShowTour500(pg));
        }
    }
}
