using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 4.9 Stream Deck: eigenes Plugin, spricht ueber 127.0.0.1 mit dem Pult (Standard aus)
        [DataMember] public bool StreamDeckOn;
    }
}
