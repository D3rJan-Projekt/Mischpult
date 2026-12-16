using System;
using System.Diagnostics;
using System.Drawing;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.6: Icon im Namensschild (alle Zuege), eigener Name und eigene Farbe fuer Zuege ohne eigene Einstellung
    /// (MASTER, Ausgaenge, Stream, Mikro, ZG01) – und fluessigeres Fader-Ziehen.
    /// </summary>
    internal abstract partial class StripBase
    {
        // ---------------------------------------------------------------- Icon, Name, Farbe

        /// <summary>Icon im Namensschild (0 = keins).</summary>
        public virtual int IconNow550 => Mixer?.IconOf560(BridgeKey) ?? 0;

        /// <summary>Zeichnet der Zug sein Icon selbst? (Kanaele seit 3.3)</summary>
        protected virtual bool OwnIconDrawing => false;

        /// <summary>Eigener Name (Einstellung) oder def.</summary>
        protected string Named560(string def) => Mixer?.CustomName560(BridgeKey) ?? def;

        /// <summary>Eigene Farbe (Einstellung) oder def.</summary>
        protected Color Colored560(Color def) => Mixer?.CustomColor560(BridgeKey) ?? def;

        /// <summary>Hat der Zug eine eigene Farbe bekommen?</summary>
        protected bool HasColor560 => Mixer?.CustomColor560(BridgeKey) != null;

        private RectangleF _plateRect560;
        private Color _plateColor560;

        private float IconSize560(RectangleF nr) => Math.Min(Theme.F(14), nr.Height - Theme.F(8));

        /// <summary>So viel Breite nimmt das Icon dem Namen (0 = keins).</summary>
        private float IconCut560(RectangleF nr)
        {
            if (OwnIconDrawing || nr.Width < Theme.F(60)) return 0f;
            int ic = IconNow550;
            return ic > 0 ? IconSize560(nr) + Theme.F(3) : 0f;
        }

        /// <summary>Aus NameTextRect: Schild merken, Platz fuer das Icon lassen.</summary>
        private RectangleF WithIcon560(RectangleF nr, RectangleF text)
        {
            _plateRect560 = nr;
            float cut = IconCut560(nr);
            if (cut > 0) text.Width = Math.Max(Theme.F(10), text.Width - cut);
            return text;
        }

        /// <summary>Farbe des Namensschilds (fuer die Farbe des Icons) – die Zuege melden sie beim Zeichnen.</summary>
        protected void PlateColorIs560(Color c) => _plateColor560 = c;

        /// <summary>Nach DrawTop: Icon rechts ins Namensschild.</summary>
        private void DrawPlateIcon560(Graphics g)
        {
            var nr = _plateRect560;
            if (nr.IsEmpty || IconCut560(nr) <= 0f) return;
            int ic = IconNow550;
            float s = IconSize560(nr);
            if (s < 6) return;
            var sr = new RectangleF((float)Math.Round(nr.Right - Theme.F(5) - s), (float)Math.Round(nr.Y + (nr.Height - s) / 2f), s, s);
            Color plate = _plateColor560.IsEmpty ? AccentColor : _plateColor560;
            Theme.DrawSymbol(g, sr, ic, Theme.Alpha(Theme.PlateText(plate), 215));
        }

        // ---------------------------------------------------------------- fluessiges Fader-Ziehen
        // Bisher wurde bei jeder Mausbewegung der ganze Zug neu gezeichnet (Knoepfe, Tasten, Skala, Schrift …).
        // Jetzt faehrt die Kappe live ueber das fertige Bild (wie beim Motorfader); der Wert darunter wird
        // hoechstens etwa zehnmal pro Sekunde aufgefrischt und beim Loslassen sofort.

        /// <summary>Aus = wie frueher (OPTIONEN → Kanäle &amp; Ausgänge).</summary>
        public static bool SmoothDrag = true;
        private bool _dragLive560, _dragChromeDue560;
        private long _dragChromeTs560;

        private float DragLivePos560 => _dragLive560 && _dragging ? FaderPos : -1f;

        private void BeginDragLive560()
        {
            _dragLive560 = SmoothDrag;
            _dragChromeDue560 = false;
            _dragChromeTs560 = Stopwatch.GetTimestamp();
            InvalidateChrome();   // Kappe raus aus dem Bild-Cache
        }

        private void DragMoved560()
        {
            if (!_dragLive560) { InvalidateChrome(); return; }
            Invalidate(FaderBounds);
            if (PartialChrome && !ReadoutRect.IsEmpty) { InvalidateChromeArea(ReadoutRect); return; }   // 5.8: Wert bei jeder Bewegung, nur das Feld
            _dragChromeDue560 = true;
            FlushDragChrome560();
        }

        /// <summary>Wert unter dem Fader nachziehen (hoechstens ca. 10x pro Sekunde) – auch aus dem Takt.</summary>
        private void FlushDragChrome560()
        {
            if (!_dragChromeDue560) return;
            long now = Stopwatch.GetTimestamp();
            if ((now - _dragChromeTs560) * 1000.0 / Stopwatch.Frequency < 90.0) return;
            _dragChromeTs560 = now;
            _dragChromeDue560 = false;
            InvalidateChrome();
        }

        private void EndDragLive560()
        {
            _dragLive560 = false;
            _dragChromeDue560 = false;
        }

        /// <summary>Hover: nur neu zeichnen, wenn sich am Aussehen etwas aendert (Tasten, Felder, Fader – nicht Pegel, Skala, leere Flaeche).</summary>
        private bool HoverMatters560(string a, string b) => HoverShows560(a) || HoverShows560(b);

        private bool HoverShows560(string z) => z != null && z != "#" && (z == "apps" || z == "desc" || IsClickable(z));
    }
}
