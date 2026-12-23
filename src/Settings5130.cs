using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.13
        [DataMember] public bool ProLookOn;   // Profi-Look: ruhige, flache Optik ueber jedem Design (das gewaehlte Design bleibt gemerkt)
    }
}
