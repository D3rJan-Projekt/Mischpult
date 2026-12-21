using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.10
        [DataMember] public bool SyncAllOff;
        [DataMember] public bool FastStartOff;   // kein Startprofil, Infobereich-Symbol gleich beim Start (wie bis 5.9)   // Spektrum, VU-Fenster, Stereo-Bild, Oszilloskop und RGB nicht mitverzoegern (wie bis 5.9)
    }
}
