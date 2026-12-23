using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.14
        [DataMember] public bool ProFlatOn;   // Profi-Look: false = „Pult“ (wie echte Hardware), true = „Flach“ (5.13)
    }
}
