using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.8 Optimierungen (an = Standard, Feld "…Off") und Extras (aus = Standard, Feld "…On")
        [DataMember] public bool PartialChromeOff;   // Maus ueber Tasten/Feldern und dB-Wert beim Ziehen: wieder den ganzen Zug neu zeichnen
        [DataMember] public bool SideCacheOff;       // Studio-Leiste rechts jedes Mal komplett zeichnen (kein fertiges Bild)
        [DataMember] public bool PoolOff;            // Pinsel, Stifte, Formen und Puffer wieder jedes Bild neu anlegen
        [DataMember] public bool StatsDetailOff;     // Bild-Statistik ohne „Wo die Zeit hingeht“
        [DataMember] public bool OccludedPauseOn;    // Pult nicht zeichnen, solange ein anderes Fenster es ganz verdeckt
        [DataMember] public bool IdleFpsOn;          // bei Stille (nichts spielt, keine Eingabe) nur 20 Bilder pro Sekunde
        [DataMember] public bool TrimMemoryOn;       // Pult laenger versteckt: Zwischenbilder und Speicher freigeben
    }
}
