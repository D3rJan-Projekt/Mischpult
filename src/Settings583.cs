using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.8.3: ZG01-Pegel weich (Zwischenwerte aus Messungen mit Zeit). Standard an – behebt ruckelnde ZG01-Pegel.
        [DataMember] public bool Zg01SmoothOff;
    }
}
