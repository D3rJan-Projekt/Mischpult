using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.14.1
        [DataMember] public bool SyncWaitOn;   // Gleichschritt: alle warten auf den spaetesten Pegel (wie bis 5.14) – sonst laeuft nichts hinter dem Ton her
        [DataMember] public bool MeterNowOn;   // „Alle Pegel sofort“: jede Verzoegerung und jeden Nachlauf uebergehen (Einstellungen bleiben gemerkt)
    }
}
