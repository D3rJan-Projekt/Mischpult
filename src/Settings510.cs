using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.1 Verlauf nach einem Neustart behalten, A/B-Vergleich (Standard aus)
        [DataMember] public bool UndoKeepOn;
        [DataMember] public bool AbOn;
        [DataMember] public Dictionary<string, float[]> AbA, AbB;

        // ---- 5.1 Studio-Oberflaeche: grosse Tasten fuer Touchscreens
        [DataMember] public bool StudioUiTouch;

        // ---- 5.1 Home Assistant per MQTT (Standard aus)
        [DataMember] public bool MqttOn;
        [DataMember] public string MqttHost, MqttUser, MqttPassEnc;
        [DataMember] public int MqttPort;   // 0 = 1883

        // ---- 5.1 Companion: Werte als Variablen an Companion schicken (Standard aus)
        [DataMember] public bool CompanionOn;
        [DataMember] public string CompanionHost;   // null = 127.0.0.1
        [DataMember] public int CompanionPort;      // 0 = 8000

        // ---- 5.1 Gast-Code fuer die Fernbedienung (Standard aus): 0 nur zuschauen, 1 nur Musik, 2 Kanaele regeln
        [DataMember] public bool GuestOn;
        [DataMember] public string GuestCode;
        [DataMember] public int GuestLevel;
        [DataMember] public string GuestChannel;   // Kanal-Id fuer „nur Musik“
    }

    /// <summary>5.1: Datei „verlauf.json“ – Staende einmal, Eintraege zeigen darauf.</summary>
    [DataContract]
    internal sealed class HistFile510
    {
        [DataMember] public int V = 1;
        [DataMember] public int Pos;
        [DataMember] public List<Dictionary<string, float[]>> States;
        [DataMember] public List<HistEntry510> Entries;
    }

    [DataContract]
    internal sealed class HistEntry510
    {
        [DataMember] public string When;   // ISO, Ortszeit
        [DataMember] public string Src, Text;
        [DataMember] public int B, A;      // Index in States
    }
}
