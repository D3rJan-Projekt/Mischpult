using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.0 Rueckgaengig (Strg+Z) und Verlauf – wer hat was wann geaendert (Standard aus)
        [DataMember] public bool UndoOn;

        // ---- 5.0 Studio-Oberflaeche am PC: Studio-Leiste rechts + Design „Digitalpult“ (Standard aus)
        [DataMember] public bool StudioUiOn;
        [DataMember] public bool StudioUiDesignOff;          // nur die Leiste, Design bleibt
        [DataMember] public int StudioUiPrevStyle = -1;      // Design vor dem Einschalten (zum Zurueckstellen)

        // ---- 5.0 Live-Verbindung: Handy, Studio-Fenster und Stream Deck bekommen Aenderungen sofort geschickt (Standard aus)
        [DataMember] public bool LiveOn;

        // ---- 5.0 Offene Schnittstelle: /api/v1/… fuer Companion, Touch Portal, Streamer.bot, Home Assistant (Standard aus)
        [DataMember] public bool ApiOn;
        [DataMember] public bool ApiLanOn;         // false = nur dieser PC, true = Heimnetz
        [DataMember] public bool ApiReadOnly;      // nur abfragen
        [DataMember] public string ApiKey;
        [DataMember] public int ApiPort = 8768;

        // ---- 5.0 Tour nach dem Update (Standard: einmal zeigen)
        [DataMember] public bool Tour500Off, Tour500Done;

        // ---- 5.0 Regeln „Wenn … dann …“ (Standard aus)
        [DataMember] public bool RulesOn;
        [DataMember] public List<Rule500> Rules;
    }

    /// <summary>5.0: eine Regel „Wenn … dann …“ (optional: wenn vorbei, wieder wie vorher).</summary>
    [DataContract]
    internal sealed class Rule500
    {
        // Wenn: 0 App startet, 1 App wird beendet, 2 Uhrzeit, 3 Kanal spielt, 4 Kanal ist still, 5 Ausgang wird Standard, 6 Szene wird geladen
        //       5.1: 7 nur per Taste (Tastenkuerzel, Stream Deck, Schnittstelle), 8 PC wird gesperrt, 9 PC wird entsperrt, 10 Kopfhoerer-Akku unter …
        public const int WApp = 0, WAppEnd = 1, WTime = 2, WPlays = 3, WSilent = 4, WDevice = 5, WScene = 6, WManual = 7, WLock = 8, WUnlock = 9, WBattery = 10;
        // 5.1 Nur wenn: 0 immer, 1 ein Spiel laeuft, 2 kein Spiel laeuft, 3 zwischen OnlyFrom und OnlyTo Uhr, 4 Mo–Fr, 5 Sa + So
        public const int OAlways = 0, OGame = 1, ONoGame = 2, OHours = 3, OWorkdays = 4, OWeekend = 5;
        // Dann: 0 Szene, 1 Kanal stumm, 2 Kanal laut, 3 Kanal-Lautstaerke, 4 DUCKING an, 5 DUCKING aus, 6 Ausgang-Lautstaerke,
        //       7 Mute-Gruppe an, 8 Mute-Gruppe aus, 9 Musik pausieren, 10 Musik abspielen, 11 Hinweis
        public const int DScene = 0, DMute = 1, DUnmute = 2, DVol = 3, DDuckOn = 4, DDuckOff = 5, DOutVol = 6, DMgOn = 7, DMgOff = 8, DPause = 9, DPlay = 10, DHint = 11;

        [DataMember] public string Id;
        [DataMember] public bool Off;          // false = aktiv
        [DataMember] public int When = -1;     // -1 = noch nicht gewaehlt
        [DataMember] public string WhenArg;    // App-Key, Kanal-Id, Geraet-Id, Szene-Id
        [DataMember] public string WhenName;   // Anzeigename dazu
        [DataMember] public int WhenNum;       // Uhrzeit: Minute seit Mitternacht; Kanal: Sekunden
        [DataMember] public int Days = 127;    // Uhrzeit: Bit 0 = Montag …
        [DataMember] public int Do = -1;
        [DataMember] public string DoArg;      // Szene-Id, Kanal-Id, Geraet-Id, Mute-Gruppen-Name, Hinweis-Text
        [DataMember] public string DoName;
        [DataMember] public float DoNum;       // dB (Kanal) bzw. % (Ausgang)
        [DataMember] public bool Back;         // wenn vorbei: wieder wie vorher
        // ---- 5.1
        [DataMember] public string Name;       // fuer Tastenkuerzel, Stream Deck und Schnittstelle
        [DataMember] public int Fade;          // Uebergang der Haupt-Aktion in Sekunden (Lautstaerke)
        [DataMember] public int Only;          // Bedingung „nur wenn …“
        [DataMember] public int OnlyFrom, OnlyTo;   // Minuten seit Mitternacht
        [DataMember] public List<RuleAct510> More;  // weitere Aktionen („und …“)

        /// <summary>Regeln, die einen Zustand haben (laeuft/spielt/ist Standard) – nur die koennen „danach zurück“.</summary>
        public bool HasEnd => When == WApp || When == WPlays || When == WSilent || When == WDevice || When == WManual || When == WLock || When == WBattery;
        public bool Ready => When >= 0 && Do >= 0;
    }

    /// <summary>5.1: eine weitere Aktion einer Regel („… und dann …“).</summary>
    [DataContract]
    internal sealed class RuleAct510
    {
        [DataMember] public int Do = -1;
        [DataMember] public string DoArg;
        [DataMember] public string DoName;
        [DataMember] public float DoNum;
        [DataMember] public int Fade;   // Sekunden
    }
}
