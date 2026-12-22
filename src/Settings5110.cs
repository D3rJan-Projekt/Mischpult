using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.11
        [DataMember] public bool ChangedFilterOff;
        [DataMember] public bool StreamCheckOn;      // Stream-Check (Studio-Leiste, Menues, Befehlssuche)
        [DataMember] public int StreamCheckAuto;     // 0 aus, 1 wenn OBS startet, 2 wenn der Stream in OBS losgeht, 3 beides
        [DataMember] public bool Zg01DuckOn;         // ZG01 im Ducking (GAME/VOICE im Kopfhoerer-Mix ueber ZGDeck)
        [DataMember] public int Zg01DuckWhich;       // 0 GAME, 1 VOICE, 2 beide
        [DataMember] public int Zg01DuckPct;         // um wie viel % der Regler runtergeht (0 = 50)
        [DataMember] public int BatteryMode;         // Akku-Sparmodus: 0 aus, 1 im Akkubetrieb, 2 nur bei Windows-Energiesparen
        [DataMember] public int BatteryFps;          // Bilder pro Sekunde beim Sparen (0 = 30)
        [DataMember] public bool BatteryFxKeep;      // beim Sparen die Leucht-Effekte trotzdem zeigen
        [DataMember] public bool BatteryExtrasOff;   // beim Sparen nicht zusaetzlich Stille-Sparen und Verdeckt-Pause   // kein Schalter „Nur Geändertes“ links unten in den OPTIONEN, kein Rechtsklick „Auf Standard zurück“
    }
}
