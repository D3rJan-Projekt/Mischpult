using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.9.2
        [DataMember] public bool Zg01NowOff;   // „ZG01-Pegel sofort“ aus: ZG01-Zuege zeigen nur, was ZGDeck schickt (wie bis 5.9.1)
    }
}
