using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.9 ZG01 in Meterbridge und Studio-Leiste (Standard aus, wie alles Neue)
        [DataMember] public bool Zg01BridgeOn;   // ZG01-Spalten der Meterbridge zeigen MUTE und ob es in den Stream geht
        [DataMember] public bool Zg01SideOn;     // Baustein „ZG01“ in der Studio-Leiste: Pegel, Stumm, Stream
    }
}
