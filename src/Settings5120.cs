using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.12: Bass-Boost
        [DataMember] public bool BassKeyOn;            // Taste BASS am MASTER (und Bass-Boost ueberhaupt)
        [DataMember] public bool BassOn;               // Bass-Boost gerade an
        [DataMember] public int BassDb;                // Anhebung in dB: 4, 6, 9 oder 12 (0 = 6)
        [DataMember] public List<string> BassSkip;     // Kanaele ohne Bass-Boost (null = noch nie gewaehlt: Sprach-Kanaele/Ducking-Ausloeser)
        [DataMember] public bool BassHeadroomOff;      // nicht leiser machen, um Uebersteuern zu vermeiden
    }
}
