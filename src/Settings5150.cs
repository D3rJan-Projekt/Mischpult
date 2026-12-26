using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.15: Profi-Look „Pult“ selbst zusammenstellen
        [DataMember] public int DeskMetal;            // 0 wie Farbschema, 1 Schwarz, 2 Anthrazit, 3 Silber, 4 Blau, 5 Champagner
        [DataMember] public int DeskCap;              // 0 Silber, 1 Schwarz, 2 Weiss, 3 Kanalfarbe
        [DataMember] public bool DeskRedMasterOff;    // Kappen der Ausgaenge wie die anderen statt rot
        [DataMember] public bool DeskLitOn;           // farbige Namensdisplays
        [DataMember] public bool DeskBlanksOff;       // Blindplatten im leeren Bereich
        [DataMember] public bool DeskBrandOff;        // Schriftzug auf dem Pult
        [DataMember] public string DeskBrandText;     // null = MISCHPULT
        [DataMember] public bool DeskSmallOff;        // Mini-Pult und Schnell-Fenster wie das Pult
    }
}
