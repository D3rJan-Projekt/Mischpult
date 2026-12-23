using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8: Studio-Leiste schneller – die Tasten und Anzeigen liegen als fertiges Bild bereit und werden nur neu gezeichnet,
    /// wenn sich daran etwas aendert. Die Zug-Liste kommt jedes Mal frisch darueber; Maus, Ziehen und Blaettern in der
    /// Liste zeichnen nur noch die Liste neu. Die Tasten holt sich die Leiste vom Pult (alle 0,15 s) statt bei jedem Zeichnen.
    /// </summary>
    internal sealed partial class StudioSide500
    {
        /// <summary>Aus = jedes Mal alles zeichnen (OPTIONEN → Studio-Oberfläche).</summary>
        public static bool CacheOn580 = true;

        /// <summary>Vom Pult gesetzt (Takt) – sonst fragt die Leiste selbst (Items).</summary>
        public List<Item> Current;

        private readonly PaintCache _base580 = new PaintCache();
        private long _baseSig580;
        private readonly List<KeyValuePair<RectangleF, string>> _baseHits580 = new List<KeyValuePair<RectangleF, string>>();
        private RectangleF _baseList580;

        /// <summary>Zaehler fuer die Bild-Statistik.</summary>
        internal static int BaseRenders580, ListRenders580;

        /// <summary>Inhalt hat sich geaendert: alles neu.</summary>
        public void Changed()
        {
            _baseSig580 = 0;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try { Paint580(e); }
            finally { FrameStats.AddPaint(System.Diagnostics.Stopwatch.GetTimestamp() - t0, Perf580.Side); }   // 5.8: fuer die Bild-Statistik
        }

        /// <summary>5.8: fertiges Bild freigeben (Pult laenger versteckt).</summary>
        public void Release580()
        {
            _base580.Release();
            _baseSig580 = 0;
        }

        private void Paint580(PaintEventArgs e)
        {
            var src = Current ?? Items?.Invoke() ?? new List<Item>();
            var items = new List<Item>(src);   // PaintAll nimmt Eintraege heraus (zu wenig Platz)
            if (!CacheOn580)
            {
                PaintAll(e.Graphics, items, true);
                return;
            }
            long sig = BaseSig580(items);
            if (sig != _baseSig580 || !_base580.Fits(Width, Height))
            {
                _base580.Ensure(Width, Height);
                var copy = new List<Item>(items);
                _base580.Render(bg => PaintAll(bg, copy, false));
                _baseHits580.Clear();
                _baseHits580.AddRange(_hits);
                _baseList580 = _listRect;
                _baseSig580 = sig;
                BaseRenders580++;
            }
            _base580.Draw(e.Graphics, e.ClipRectangle);
            _hits.Clear();
            _hits.AddRange(_baseHits580);
            _listRect = _baseList580;
            var g = e.Graphics;
            if (_zgMeters590.Count > 0) { Theme.Setup(g); DrawZgLive590(g, e.ClipRectangle); }   // 5.9: ZG01-Pegel ueber dem fertigen Bild
            if (_listRect.IsEmpty) return;
            if (!e.ClipRectangle.IntersectsWith(Rectangle.Inflate(Rectangle.Ceiling(_listRect), 2, 2))) return;   // 5.9: nur Pegel neu – Liste bleibt stehen
            var li = items.FirstOrDefault(i => i.Kind == 6);
            if (li == null) return;
            Theme.Setup(g);
            ListBox(g, _listRect, li);
            ListRenders580++;
        }

        private static bool IsListId(string id) =>
            id != null && (id.StartsWith("li:") || id.StartsWith("lh:") || id.StartsWith("le:") || id.StartsWith("lf:") || id == "listwin");

        /// <summary>Maus/Klick wechselt von a nach b: betrifft es nur die Liste, nur sie neu zeichnen.</summary>
        private void InvalidateFor580(string a, string b)
        {
            bool baseA = a != null && !IsListId(a), baseB = b != null && !IsListId(b);
            if (!baseA && !baseB && CacheOn580 && !_listRect.IsEmpty) InvalidateList580();
            else Invalidate();
        }

        private void InvalidateList580()
        {
            if (CacheOn580 && !_listRect.IsEmpty) Invalidate(Rectangle.Inflate(Rectangle.Ceiling(_listRect), 2, 2));
            else Invalidate();
        }

        /// <summary>Alles, was das fertige Bild der Tasten aendert – als Zahl (ohne Liste, ohne Maus ueber der Liste).</summary>
        private long BaseSig580(List<Item> items)
        {
            unchecked
            {
                long h = 1469598103934665603L;
                void A(long v) { h = (h ^ v) * 1099511628211L; }
                long S(string s) => s == null ? 7 : s.GetHashCode();
                A(Width); A(Height); A(DesignColors ? 1 : 2); A(Big.GetHashCode()); A(Theme.S.GetHashCode());
                A(Theme.Design.GetHashCode()); A(Theme.ProLook ? 1 : 0); A(Theme.Accent.ToArgb()); A(Theme.PanelTop.ToArgb()); A(Theme.KeyTop.ToArgb()); A(Theme.LcdBg.ToArgb());
                A((Parent?.BackColor ?? Theme.Body).ToArgb());
                A(S(_hover != null && !IsListId(_hover) ? _hover : null));
                A(S(_down != null && !IsListId(_down) ? _down : null));
                foreach (var it in items)
                {
                    A(it.Kind); A(S(it.Id)); A(S(it.Text)); A(S(it.Small)); A(S(it.Icon));
                    A((it.On ? 1 : 0) | (it.Act ? 2 : 0) | (it.Off ? 4 : 0) | (it.Warn ? 8 : 0) | (it.Short ? 16 : 0));
                    A(it.Color.ToArgb());   // 5.9: ZG01-Zeilen haben eine Farbe
                    if (it.Row != null)
                        foreach (var k in it.Row) { A(S(k.Id)); A(S(k.Text)); A(S(k.Icon)); A((k.On ? 1 : 0) | (k.Act ? 2 : 0) | (k.Off ? 4 : 0)); A(k.Weight.GetHashCode()); }
                }
                return h == 0 ? 1 : h;
            }
        }
    }
}
