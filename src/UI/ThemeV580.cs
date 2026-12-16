using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.8: weniger Speicher-Muell pro Bild – Pinsel, Stifte und runde Formen werden wiederverwendet statt jedes Bild neu
    /// angelegt, und Schriften werden ohne Text-Schluessel gefunden (vorher bei jeder Schrift: Zahl und Stil als Text).
    /// </summary>
    internal static partial class Theme
    {
        /// <summary>Aus = wie bisher (OPTIONEN → Kanäle &amp; Ausgänge → „Weniger Speicher-Müll“).</summary>
        public static bool Pool580 = true;

        [ThreadStatic] private static Dictionary<int, SolidBrush> _brushes580;
        [ThreadStatic] private static Dictionary<long, Pen> _pens580;
        [ThreadStatic] private static Dictionary<PathKey580, GraphicsPath> _paths580;

        /// <summary>Ausgemusterte Pinsel/Formen: werden erst freigegeben, wenn sicher niemand mehr damit zeichnet.</summary>
        [ThreadStatic] private static List<IDisposable> _retired580;

        /// <summary>Volle Vorraete nicht sofort freigeben (ein aeusseres using koennte den Pinsel noch benutzen),
        /// sondern beiseitelegen – Sweep580 gibt sie beim naechsten Takt frei.</summary>
        private static void Retire580<T>(IEnumerable<T> items, Action clear) where T : IDisposable
        {
            var l = _retired580 ?? (_retired580 = new List<IDisposable>());
            if (l.Count > 4096) { foreach (var x in l) x.Dispose(); l.Clear(); }   // Faden ohne Takt: aeltere Generation weg
            foreach (var x in items) l.Add(x);
            clear();
        }

        /// <summary>Beiseitegelegte Pinsel/Formen freigeben – nur ausserhalb vom Zeichnen aufrufen (Takt des Pults).</summary>
        public static void Sweep580()
        {
            var l = _retired580;
            if (l == null || l.Count == 0) return;
            foreach (var x in l) x.Dispose();
            l.Clear();
        }

        /// <summary>Wie viele Pinsel, Stifte und Formen gerade im Vorrat liegen (fuer die Bild-Statistik).</summary>
        internal static int PoolCount580 => (_brushes580?.Count ?? 0) + (_pens580?.Count ?? 0) + (_paths580?.Count ?? 0) + (_grads580?.Count ?? 0);

        /// <summary>Vorraete leeren (Design gewechselt, Speicher freigeben).</summary>
        public static void ClearPools580()
        {
            if (_brushes580 != null) Retire580(_brushes580.Values, _brushes580.Clear);
            if (_pens580 != null) Retire580(_pens580.Values, _pens580.Clear);
            if (_paths580 != null) Retire580(_paths580.Values, _paths580.Clear);
            if (_grads580 != null) Retire580(_grads580.Values, _grads580.Clear);
        }

        /// <summary>Zaehler fuer die Bild-Statistik: wie oft der Speicher fuer Formen geleert wurde.</summary>
        internal static int PathFlushes580;

        /// <summary>Einfarbiger Pinsel aus dem Vorrat – NICHT freigeben.</summary>
        public static SolidBrush BrushOf(Color c)
        {
            var d = _brushes580 ?? (_brushes580 = new Dictionary<int, SolidBrush>());
            int k = c.ToArgb();
            if (d.TryGetValue(k, out var b)) return b;
            if (d.Count >= 512) Retire580(d.Values, d.Clear);
            b = new SolidBrush(c);
            d[k] = b;
            return b;
        }

        /// <summary>Einfacher Stift aus dem Vorrat (Farbe, Breite) – NICHT freigeben und nicht veraendern.</summary>
        public static Pen PenOf(Color c, float width)
        {
            var d = _pens580 ?? (_pens580 = new Dictionary<long, Pen>());
            long k = ((long)(uint)c.ToArgb() << 32) | (uint)width.GetHashCode();
            if (d.TryGetValue(k, out var p)) return p;
            if (d.Count >= 512) Retire580(d.Values, d.Clear);
            p = new Pen(c, width);
            d[k] = p;
            return p;
        }

        private struct PathKey580 : IEquatable<PathKey580>
        {
            public readonly float X, Y, W, H, R;
            public PathKey580(RectangleF r, float rad) { X = r.X; Y = r.Y; W = r.Width; H = r.Height; R = rad; }
            public bool Equals(PathKey580 o) => X == o.X && Y == o.Y && W == o.W && H == o.H && R == o.R;
            public override bool Equals(object o) => o is PathKey580 k && Equals(k);
            public override int GetHashCode()
            {
                unchecked { int h = X.GetHashCode(); h = h * 397 ^ Y.GetHashCode(); h = h * 397 ^ W.GetHashCode(); h = h * 397 ^ H.GetHashCode(); return h * 397 ^ R.GetHashCode(); }
            }
        }

        /// <summary>Abgerundetes Rechteck aus dem Vorrat – NICHT freigeben und nicht veraendern.</summary>
        private static GraphicsPath RoundPooled(RectangleF r, float rad)
        {
            var d = _paths580 ?? (_paths580 = new Dictionary<PathKey580, GraphicsPath>());
            var k = new PathKey580(r, rad);
            if (d.TryGetValue(k, out var p)) return p;
            if (d.Count >= 2048) { Retire580(d.Values, d.Clear); PathFlushes580++; }
            p = Round(r, rad);
            d[k] = p;
            return p;
        }
    }

    /// <summary>5.8: Schluessel fuer den Schrift-Vorrat (ohne Text zusammenzubauen).</summary>
    internal struct FontKey580 : IEquatable<FontKey580>
    {
        public readonly string Family;
        public readonly float Px, S;
        public readonly FontStyle Style;
        public FontKey580(string family, float px, FontStyle style, float s) { Family = family; Px = px; Style = style; S = s; }
        public bool Equals(FontKey580 o) => Px == o.Px && S == o.S && Style == o.Style && string.Equals(Family, o.Family, StringComparison.Ordinal);
        public override bool Equals(object o) => o is FontKey580 k && Equals(k);
        public override int GetHashCode()
        {
            unchecked { return ((Family?.GetHashCode() ?? 0) * 397 ^ Px.GetHashCode()) * 397 ^ S.GetHashCode() * 31 ^ (int)Style; }
        }
    }
}

namespace Mischpult.UI
{
    /// <summary>5.8: Pinsel fuer using – aus dem Vorrat (wird nicht freigegeben) oder neu (wie bisher).</summary>
    internal struct BrushLease580 : IDisposable
    {
        public readonly SolidBrush B;
        private readonly bool _own;
        public BrushLease580(SolidBrush b, bool own) { B = b; _own = own; }
        public void Dispose() { if (_own) B.Dispose(); }
        public static implicit operator Brush(BrushLease580 l) => l.B;
        public static implicit operator SolidBrush(BrushLease580 l) => l.B;
        public Color Color => B.Color;
    }

    internal static partial class Theme
    {
        /// <summary>Einfarbiger Pinsel fuer using (5.8: aus dem Vorrat).</summary>
        public static BrushLease580 Solid580(Color c) => Pool580 ? new BrushLease580(BrushOf(c), false) : new BrushLease580(new SolidBrush(c), true);
    }
}

namespace Mischpult.UI
{
    /// <summary>5.8: Stift fuer using – aus dem Vorrat (wird nicht freigegeben) oder neu (wie bisher).</summary>
    internal struct PenLease580 : IDisposable
    {
        public readonly Pen P;
        private readonly bool _own;
        public PenLease580(Pen p, bool own) { P = p; _own = own; }
        public void Dispose() { if (_own) P.Dispose(); }
        public static implicit operator Pen(PenLease580 l) => l.P;
        public Color Color => P.Color;
        public float Width => P.Width;
    }

    /// <summary>5.8: Farbverlauf fuer using – aus dem Vorrat (wird nicht freigegeben) oder neu (wie bisher).</summary>
    internal struct GradLease580 : IDisposable
    {
        public readonly LinearGradientBrush B;
        private readonly bool _own;
        public GradLease580(LinearGradientBrush b, bool own) { B = b; _own = own; }
        public void Dispose() { if (_own) B.Dispose(); }
        public static implicit operator Brush(GradLease580 l) => l.B;
        public static implicit operator LinearGradientBrush(GradLease580 l) => l.B;
    }

    internal static partial class Theme
    {
        /// <summary>Einfacher Stift fuer using (5.8: aus dem Vorrat, nicht veraendern).</summary>
        public static PenLease580 Pen580(Color c, float width = 1f) => Pool580 ? new PenLease580(PenOf(c, width), false) : new PenLease580(new Pen(c, width), true);

        private struct GradKey580 : IEquatable<GradKey580>
        {
            public readonly float A, B, C, D, E;
            public readonly int Ca, Cb, Kind;
            public GradKey580(float a, float b, float c, float d, float e, Color ca, Color cb, int kind) { A = a; B = b; C = c; D = d; E = e; Ca = ca.ToArgb(); Cb = cb.ToArgb(); Kind = kind; }
            public bool Equals(GradKey580 o) => A == o.A && B == o.B && C == o.C && D == o.D && E == o.E && Ca == o.Ca && Cb == o.Cb && Kind == o.Kind;
            public override bool Equals(object o) => o is GradKey580 k && Equals(k);
            public override int GetHashCode()
            {
                unchecked
                {
                    int h = A.GetHashCode(); h = h * 397 ^ B.GetHashCode(); h = h * 397 ^ C.GetHashCode(); h = h * 397 ^ D.GetHashCode();
                    h = h * 397 ^ E.GetHashCode(); h = h * 397 ^ Ca; h = h * 397 ^ Cb; return h * 397 ^ Kind;
                }
            }
        }

        [ThreadStatic] private static Dictionary<GradKey580, LinearGradientBrush> _grads580;

        private static bool GradHit580(GradKey580 k, out LinearGradientBrush b)
        {
            var d = _grads580 ?? (_grads580 = new Dictionary<GradKey580, LinearGradientBrush>());
            return d.TryGetValue(k, out b);
        }

        private static GradLease580 GradAdd580(GradKey580 k, LinearGradientBrush b)
        {
            var d = _grads580;
            if (d.Count >= 512) Retire580(d.Values, d.Clear);
            d[k] = b;
            return new GradLease580(b, false);
        }

        /// <summary>Farbverlauf fuer using (5.8: aus dem Vorrat, nicht veraendern) – wie new LinearGradientBrush(…).</summary>
        public static GradLease580 Grad580(RectangleF r, Color a, Color b, LinearGradientMode mode)
        {
            if (!Pool580 || r.Width <= 0 || r.Height <= 0) return new GradLease580(new LinearGradientBrush(r, a, b, mode), true);
            var k = new GradKey580(r.X, r.Y, r.Width, r.Height, (float)mode, a, b, 1);
            return GradHit580(k, out var hit) ? new GradLease580(hit, false) : GradAdd580(k, new LinearGradientBrush(r, a, b, mode));
        }

        /// <summary>Farbverlauf mit Winkel fuer using (5.8: aus dem Vorrat, nicht veraendern).</summary>
        public static GradLease580 Grad580(RectangleF r, Color a, Color b, float angle)
        {
            if (!Pool580 || r.Width <= 0 || r.Height <= 0) return new GradLease580(new LinearGradientBrush(r, a, b, angle), true);
            var k = new GradKey580(r.X, r.Y, r.Width, r.Height, angle, a, b, 2);
            return GradHit580(k, out var hit) ? new GradLease580(hit, false) : GradAdd580(k, new LinearGradientBrush(r, a, b, angle));
        }

        /// <summary>Farbverlauf zwischen zwei Punkten fuer using (5.8: aus dem Vorrat, nicht veraendern).</summary>
        public static GradLease580 Grad580(PointF p1, PointF p2, Color a, Color b)
        {
            if (!Pool580 || p1 == p2) return new GradLease580(new LinearGradientBrush(p1, p2, a, b), true);
            var k = new GradKey580(p1.X, p1.Y, p2.X, p2.Y, 0f, a, b, 3);
            return GradHit580(k, out var hit) ? new GradLease580(hit, false) : GradAdd580(k, new LinearGradientBrush(p1, p2, a, b));
        }
    }
}
