using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.8.1 Pegel
        [DataMember] public bool MeterSyncOn;      // „Pegel im Gleichschritt“: schnellere Pegel so verzoegern, dass alle zusammen laufen (Standard aus)
        [DataMember] public bool Zg01DelayToo;     // ZG01-Pegel auch mit „Pegel an den Ton anpassen“ verzoegern (bis 5.8 so)
    }
}
