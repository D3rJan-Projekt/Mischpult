using System;
using System.Collections.Generic;
using System.Drawing;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8: nur einen Teil des fertigen Zug-Bilds neu zeichnen – fuer Maus ueber Tasten, Feldern und Fader und fuer den
    /// dB-Wert beim Ziehen. Vorher wurde dafuer jedes Mal der ganze Zug gezeichnet (Schilder, Knoepfe, Skala, Schrift …).
    /// Gezeichnet wird mit demselben Code, nur mit Ausschnitt: was ausserhalb liegt, bleibt, wie es war.
    /// </summary>
    internal abstract partial class StripBase
    {
        /// <summary>Aus = immer den ganzen Zug (OPTIONEN → Kanäle &amp; Ausgänge → „Nur Geändertes neu zeichnen“).</summary>
        public static bool PartialChrome = true;

        /// <summary>Dieser Teil wartet aufs Neuzeichnen (leer = nichts).</summary>
        private Rectangle _chromePart;

        /// <summary>Zaehler fuer die Bild-Statistik.</summary>
        internal static int ChromeFull580, ChromePart580;

        /// <summary>Nur diesen Bereich des Zug-Bilds neu zeichnen (mit etwas Rand fuer Leuchten und Schatten).</summary>
        public void InvalidateChromeArea(RectangleF r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            if (!PartialChrome) { InvalidateChrome(); return; }
            var rr = Rectangle.Ceiling(RectangleF.Inflate(r, Theme.F(10), Theme.F(10)));
            rr.Intersect(new Rectangle(0, 0, Width, Height));
            if (rr.Width <= 0 || rr.Height <= 0) return;
            if (!_chromeDirty) _chromePart = _chromePart.IsEmpty ? rr : Rectangle.Union(_chromePart, rr);
            Invalidate(rr);
        }

        /// <summary>Aus PaintStrip: ganz oder nur den wartenden Teil neu zeichnen.</summary>
        private void EnsureChrome580()
        {
            if (!_chrome.Fits(Width, Height) || _chromeDirty)
            {
                _chromePart = Rectangle.Empty;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                RenderChrome(Rectangle.Empty);
                Perf580.AddChrome(true, System.Diagnostics.Stopwatch.GetTimestamp() - t0);
                ChromeFull580++;
                return;
            }
            if (_chromePart.IsEmpty) return;
            var p = _chromePart;
            _chromePart = Rectangle.Empty;
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            RenderChrome(p);
            Perf580.AddChrome(false, System.Diagnostics.Stopwatch.GetTimestamp() - t1);
            ChromePart580++;
        }

        /// <summary>Welche Zonen sehen anders aus, wenn die Maus auf z steht? (z selbst und was dazugehoert)</summary>
        private static readonly Dictionary<string, string[]> HoverAlso580 = new Dictionary<string, string[]>
        {
            { "apps", new[] { "appsbtn" } }, { "appsbtn", new[] { "apps" } },
            { "name", new[] { "device" } }, { "device", new[] { "name" } },
        };

        /// <summary>Maus wechselt von Zone a nach b: nur deren Flaechen neu zeichnen (sonst den ganzen Zug).</summary>
        private void InvalidateHover580(string a, string b)
        {
            if (!PartialChrome) { InvalidateChrome(); return; }
            var r = RectangleF.Empty;
            bool found = AddHoverRects580(a, ref r) | AddHoverRects580(b, ref r);
            if (!found || r.IsEmpty) { InvalidateChrome(); return; }
            InvalidateChromeArea(r);
        }

        private bool AddHoverRects580(string id, ref RectangleF r)
        {
            if (id == null || id == "#") return false;
            bool any = false;
            string[] also;
            HoverAlso580.TryGetValue(id, out also);
            foreach (var z in Zones)
            {
                if (z.Id != id && (also == null || Array.IndexOf(also, z.Id) < 0)) continue;
                r = r.IsEmpty ? z.Rect : RectangleF.Union(r, z.Rect);
                any = true;
            }
            if (id == "mute" && !MuteKey.IsEmpty) { var m = MapTop(MuteKey); r = r.IsEmpty ? m : RectangleF.Union(r, m); any = true; }
            if (id == "fader") { r = r.IsEmpty ? FaderBounds : RectangleF.Union(r, FaderBounds); any = true; }
            return any;
        }
    }
}

namespace Mischpult.UI
{
    internal abstract partial class StripBase
    {
        // 5.8: die vier Leucht-Ringe um das Namensschild haengen nur von dessen Groesse ab – einmal bauen, dann nur noch fuellen
        private System.Drawing.Drawing2D.GraphicsPath[] _rings580;
        private RectangleF _ringsFor580;
        private float _ringsS580;

        private void DrawGlowRings580(Graphics g, RectangleF pr, Color col, float a)
        {
            if (_rings580 == null || _ringsFor580 != pr || _ringsS580 != Theme.S)
            {
                if (_rings580 != null) foreach (var p in _rings580) p?.Dispose();
                _rings580 = new System.Drawing.Drawing2D.GraphicsPath[5];
                _ringsFor580 = pr; _ringsS580 = Theme.S;
                using (var inner = Theme.Round(RectangleF.Inflate(pr, Theme.F(1), Theme.F(1)), Theme.F(4.5f)))
                    for (int i = 4; i >= 1; i--)
                    {
                        float d = Theme.F(i * 1.4f);
                        var ring = new System.Drawing.Drawing2D.GraphicsPath(System.Drawing.Drawing2D.FillMode.Alternate);
                        using (var outer = Theme.Round(RectangleF.Inflate(pr, d + Theme.F(1), d + Theme.F(1)), Theme.F(4.5f) + d))
                        {
                            ring.AddPath(outer, false);
                            ring.AddPath(inner, false);
                        }
                        _rings580[i] = ring;
                    }
            }
            for (int i = 4; i >= 1; i--)
            {
                int alpha = (int)(a * (Theme.IsLight ? 40 : 34 + (4 - i) * 24));
                if (alpha <= 0) continue;
                g.FillPath(Theme.BrushOf(Theme.Alpha(col, alpha)), _rings580[i]);
            }
        }
    }
}

namespace Mischpult.UI
{
    internal abstract partial class StripBase
    {
        // 5.8: dB-Zahlen der Spitzenanzeige einmal bauen statt jedes Bild neu (−99 … +99)
        private static readonly string[] _peakTexts580 = new string[199];

        private static string PeakText580(int v)
        {
            if (v < -99 || v > 99) return (v > 0 ? "+" : "") + v.ToString();
            return _peakTexts580[v + 99] ?? (_peakTexts580[v + 99] = (v > 0 ? "+" : "") + v.ToString());
        }
    }
}

namespace Mischpult.UI
{
    internal abstract partial class StripBase
    {
        /// <summary>5.8: Zwischenbilder freigeben (Pult laenger versteckt) – beim naechsten Zeichnen ganz neu.</summary>
        public void Release580()
        {
            _chrome.Release();
            _lit.Release();
            _litOk = false;
            _chromePart = Rectangle.Empty;
            _chromeDirty = true;
            if (_rings580 != null) { foreach (var p in _rings580) p?.Dispose(); _rings580 = null; }
        }
    }
}
