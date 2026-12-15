using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.4 Yamaha ZG01 ueber ZGDeck
        [DataMember] public bool Zg01On;    // ZG01-Bereich im Pult (Standard aus)
        [DataMember] public int Zg01Port;   // Port der ZGDeck-Schnittstelle (0 = 47812)

        public int Zg01PortOrDefault => Zg01Port >= 1024 && Zg01Port <= 65535 ? Zg01Port : 47812;
    }
}
