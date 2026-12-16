using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.6 Zuege bearbeiten (Name, Farbe, Icon, Beschreibung), Liste auf-/zuklappen und als Fenster, fluessiger
        [DataMember] public Dictionary<string, int> StripIcons;     // Icon je Zug (Kennung -> Symbol 1..)
        [DataMember] public Dictionary<string, int> StripColors;    // eigene Farbe fuer Zuege ohne Farbe (Ausgaenge, Stream, Mikro, ZG01)
        [DataMember] public Dictionary<string, string> StripNames;  // eigener Name fuer MASTER, STREAM, MIKRO und ZG01
        [DataMember] public bool IconsOff;                          // Icons ueberall aus
        [DataMember] public bool ListFoldIn, ListFoldOut;           // Liste: EINGAENGE / AUSGAENGE zugeklappt
        [DataMember] public string ListWinBounds;                   // Fenster „Alle Züge“: Lage und Groesse
        [DataMember] public bool SmoothFaderOff;                    // Fader ziehen wie frueher (ganzen Zug bei jeder Bewegung neu zeichnen)

        public const int StripNameMax = 24;

        internal void Normalize560()
        {
            var ic = new Dictionary<string, int>();
            if (StripIcons != null)
                foreach (var kv in StripIcons)
                    if (!string.IsNullOrWhiteSpace(kv.Key) && kv.Value >= 1 && kv.Value <= 40 && ic.Count < 300) ic[kv.Key] = kv.Value;
            StripIcons = ic;
            var co = new Dictionary<string, int>();
            if (StripColors != null)
                foreach (var kv in StripColors)
                    if (!string.IsNullOrWhiteSpace(kv.Key) && co.Count < 300) co[kv.Key] = kv.Value | unchecked((int)0xff000000);
            StripColors = co;
            var nm = new Dictionary<string, string>();
            if (StripNames != null)
                foreach (var kv in StripNames)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || string.IsNullOrWhiteSpace(kv.Value) || nm.Count >= 300) continue;
                    string t = kv.Value.Replace("\r", "").Replace("\n", " ").Trim();
                    nm[kv.Key] = t.Length > StripNameMax ? t.Substring(0, StripNameMax) : t;
                }
            StripNames = nm;
        }
    }
}
