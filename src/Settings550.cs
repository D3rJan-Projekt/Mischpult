using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Mischpult
{
    internal sealed partial class MixerSettings
    {
        // ---- 5.5 Ausgaenge sortieren, Ansicht und Zug-Liste in der Studio-Leiste, Beschreibung fuer jeden Zug
        [DataMember] public List<string> OutputOrder;               // Reihenfolge der Ausgangszuege (Kennung je Zug: master, out:<Geraet>, stream, zg:mic …, mic)
        [DataMember] public bool OutputDragOff;                     // Ausgaenge nicht per Maus verschieben
        [DataMember] public List<string> HiddenStrips;              // ausgeblendete Zuege ohne eigenen Schalter (Gruppen, Master, Stream, ZG01)
        [DataMember] public Dictionary<string, string> StripDescs;  // Beschreibung je Zug (Kennung -> Text)
        [DataMember] public bool DescOff;                           // Beschreibungen unter den Zuegen aus (Standard an – erscheinen erst, wenn ein Zug eine hat)
        [DataMember] public int StudioView;                         // Studio-Leiste ANSICHT: 0 alle, 1 nur Eingaenge, 2 nur Ausgaenge
        [DataMember] public bool StudioViewKeysOff;                 // ANSICHT-Tasten nicht in der Studio-Leiste
        [DataMember] public bool StudioListOff;                     // Liste aller Zuege nicht in der Studio-Leiste
        [DataMember] public bool Side550Added;                      // ANSICHT und Liste einmal in eine eigene Leiste gelegt

        public const int DescMax = 80;

        internal void Normalize550()
        {
            OutputOrder = (OutputOrder ?? new List<string>()).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct(StringComparer.OrdinalIgnoreCase).Take(300).ToList();
            HiddenStrips = (HiddenStrips ?? new List<string>()).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct(StringComparer.OrdinalIgnoreCase).Take(300).ToList();
            var d = new Dictionary<string, string>();
            if (StripDescs != null)
                foreach (var kv in StripDescs)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key) || string.IsNullOrWhiteSpace(kv.Value) || d.Count >= 300) continue;
                    string t = kv.Value.Replace("\r", "").Trim();
                    d[kv.Key] = t.Length > DescMax ? t.Substring(0, DescMax) : t;
                }
            StripDescs = d;
            if (StudioView < 0 || StudioView > 2) StudioView = 0;
            // eigene Studio-Leiste aus 5.3: ANSICHT und Liste einmal dazulegen (im Editor wieder herausnehmbar)
            if (!Side550Added)
            {
                Side550Added = true;
                var l = StudioSideLayout;
                if (l != null && l.Count > 0)
                {
                    if (!l.Contains("view")) { int i = l.IndexOf("disp"); l.Insert(i >= 0 ? i + 1 : 0, "view"); }
                    if (!l.Contains("list"))
                    {
                        int i = l.IndexOf("gap");
                        if (i < 0) i = l.IndexOf("undo");
                        if (i < 0) i = l.IndexOf("duck");
                        if (i < 0) l.Add("list"); else l.Insert(i, "list");
                    }
                }
            }
        }
    }
}
