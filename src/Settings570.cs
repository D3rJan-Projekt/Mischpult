using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.7 Mehr ZG01 im Pult: Zug „ZG01 FX“ (Effekte & Szenen), Stream-Stumm im Menue
        [DataMember] public bool Zg01FxOn;    // Zug „ZG01 FX“ (Standard aus, wie alle neuen Funktionen)
        [DataMember] public int Zg01Bank;     // Szenen-Bank im Zug: 0 = wie in ZGDeck, 1..4 = A..D
    }
}
