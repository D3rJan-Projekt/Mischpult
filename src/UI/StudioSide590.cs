using System;
using System.Collections.Generic;
using System.Drawing;

namespace Mischpult.UI
{
    internal sealed partial class StudioSide500
    {
        // ================================================================ 5.9: Baustein „ZG01“ – je Kanal eine Zeile mit Pegel, MUTE und Stream-Licht
        // Item Kind 7: Id = "zgr:<art>", Text = Name, Color = Zugfarbe, On = stumm, Act = geht in den Stream,
        // Warn = nicht im Stream, Off = ZG01 nicht da. Der Pegel wird live gezeichnet (nicht im fertigen Bild).

        /// <summary>Zug zu einer Zeile ("zgr:mic" …) – fuer den Pegel.</summary>
        public Func<string, StripBase> ZgStrip590;
        private readonly List<KeyValuePair<RectangleF, string>> _zgMeters590 = new List<KeyValuePair<RectangleF, string>>();
        private readonly Dictionary<string, long> _zgLast590 = new Dictionary<string, long>();
        /// <summary>Wie oft ein ZG01-Pegel neu gezeichnet wurde (fuer Tests).</summary>
        public static int ZgMeterPaints590;

        private void ZgRow590(Graphics g, RectangleF r, Item it, bool live)
        {
            string key = it.Id != null && it.Id.Length > 4 ? it.Id.Substring(4) : "";
            bool dim = it.Off;
            // Grund
            using (var b = Theme.Solid580(DesignColors ? Theme.LcdBg : Color.FromArgb(0x04, 0x07, 0x0a))) Theme.FillRound(g, b, r, Theme.F(4));
            Theme.StrokeRound(g, DesignColors ? Theme.DispEdge : Color.FromArgb(0x16, 0x18, 0x1b), 1f, r, Theme.F(4));
            // oben: Farbkante, Name, Tasten – unten ueber die ganze Breite der Pegel (L und R)
            float meterH = Theme.F(5) * Big, pad = Theme.F(3);
            var top = new RectangleF(r.X + pad, r.Y + Theme.F(2), r.Width - pad * 2, r.Height - meterH - Theme.F(6));
            var chip = new RectangleF(top.X, top.Y + Theme.F(2), Theme.F(3), top.Height - Theme.F(4));
            using (var b = Theme.Solid580(dim ? Theme.Darken(it.Color, 0.5f) : it.Color)) g.FillRectangle(b, chip);
            float bs = Math.Min(top.Height, Theme.F(17) * Big), bx = top.Right - bs;
            bool hasStream = it.Act || it.Warn;
            if (hasStream)
            {
                ZgKey590(g, new RectangleF(bx, top.Y + (top.Height - bs) / 2f, bs, bs), "zgs:" + key, false, it.Act, it.Warn, dim, it.On);   // stumm: Licht schwaecher
                bx -= bs + Theme.F(3);
            }
            var mr = new RectangleF(bx, top.Y + (top.Height - bs) / 2f, bs, bs);
            ZgKey590(g, mr, "zgm:" + key, true, it.On, false, dim);
            var nr = new RectangleF(chip.Right + Theme.F(4), top.Y, Math.Max(0f, mr.Left - Theme.F(3) - chip.Right - Theme.F(4)), top.Height);
            using (var b = Theme.Solid580(dim ? Theme.TextDim : DesignColors ? Theme.LcdText : Color.FromArgb(0xe8, 0xeb, 0xef)))
                Theme.Str(g, it.Text ?? "", Theme.Fit(g, it.Text ?? "", nr.Width, 8.5f, 6.5f, FontStyleBold590), b, nr, Theme.Left);
            _hits.Add(new KeyValuePair<RectangleF, string>(nr, it.Id));
            var meter = new RectangleF(chip.X, r.Bottom - meterH - Theme.F(3), r.Width - pad * 2, meterH);
            if (meter.Width < Theme.F(12)) return;
            _zgMeters590.Add(new KeyValuePair<RectangleF, string>(meter, it.Id));
            using (var b = Theme.Solid580(Color.FromArgb(0x10, 0x13, 0x17))) g.FillRectangle(b, meter);
            if (live) DrawZgMeter590(g, meter, it.Id);
        }

        private const System.Drawing.FontStyle FontStyleBold590 = System.Drawing.FontStyle.Bold;

        /// <summary>Kleine Taste: M (rot, wenn stumm) oder Stream-Licht (rot = geht in den Stream, Ring mit Strich = nicht).</summary>
        private void ZgKey590(Graphics g, RectangleF r, string id, bool mute, bool lit, bool warn, bool dim, bool soft = false)
        {
            _hits.Add(new KeyValuePair<RectangleF, string>(r, id));
            bool hov = _hover == id && !dim;
            Color bg = mute && lit ? Color.FromArgb(0xd8, 0x2c, 0x24) : hov ? Color.FromArgb(0x3a, 0x40, 0x48) : Color.FromArgb(0x26, 0x2a, 0x30);
            Theme.FillRound(g, dim ? Theme.Darken(bg, 0.5f) : bg, r, Theme.F(3));
            Theme.StrokeRound(g, Color.FromArgb(0x0c, 0x0d, 0x10), 1f, r, Theme.F(3));
            if (mute)
            {
                using (var b = Theme.Solid580(lit ? Color.White : dim ? Theme.TextDim : Color.FromArgb(0xc8, 0xcc, 0xd2)))
                    Theme.Str(g, "M", Theme.Ui(7.5f, System.Drawing.FontStyle.Bold), b, r, Theme.Center);
                return;
            }
            float d = Math.Min(r.Width, r.Height) * 0.5f;
            var dot = new RectangleF(r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
            if (lit)
            {
                bool weak = dim || soft;
                using (var b = Theme.Solid580(Color.FromArgb(weak ? 30 : 80, 255, 60, 50))) g.FillEllipse(b, RectangleF.Inflate(dot, Theme.F(1.5f), Theme.F(1.5f)));
                using (var b = Theme.Solid580(weak ? Color.FromArgb(0x80, 0x30, 0x2c) : Color.FromArgb(0xff, 0x3b, 0x30))) g.FillEllipse(b, dot);
            }
            else if (warn)
                using (var p = Theme.Pen580(dim ? Color.FromArgb(0x70, 0x58, 0x30) : Color.FromArgb(0xe0, 0xa0, 0x30), Theme.F(1.2f)))
                {
                    g.DrawEllipse(p, dot);
                    g.DrawLine(p, dot.Left + d * 0.2f, dot.Bottom - d * 0.2f, dot.Right - d * 0.2f, dot.Top + d * 0.2f);
                }
        }

        /// <summary>Zwei duenne Balken (L oben, R unten) wie im Zug: gruen, ab etwa −18 dB gelb, ab −6 dB rot, dazu der Haltewert.</summary>
        private void DrawZgMeter590(Graphics g, RectangleF m, string id)
        {
            var s = ZgStrip590?.Invoke(id);
            ZgMeterPaints590++;
            using (var b = Theme.Solid580(Color.FromArgb(0x10, 0x13, 0x17))) g.FillRectangle(b, m);
            if (s == null) return;
            bool dim = s.IsDimmed || (s.BridgeBadges590 & 1) != 0;
            float gap = Theme.F(1f), bh = (m.Height - gap) / 2f;
            Bar(new RectangleF(m.X, m.Y, m.Width, bh), s.ShowL, s.ShowHoldL);
            Bar(new RectangleF(m.X, m.Y + bh + gap, m.Width, bh), s.ShowR, s.ShowHoldR);

            void Bar(RectangleF br, float v, float hold)
            {
                v = Math.Max(0f, Math.Min(1f, v));
                float y1 = MeterBallistics.Iec(-18), y2 = MeterBallistics.Iec(-6);
                Seg(0f, Math.Min(v, y1), Color.FromArgb(0x2e, 0xc4, 0x5a));
                Seg(y1, Math.Min(v, y2), Color.FromArgb(0xf0, 0xc0, 0x30));
                Seg(y2, v, Color.FromArgb(0xff, 0x45, 0x3a));
                if (hold > 0.01f)
                    using (var b = Theme.Solid580(dim ? Color.FromArgb(0x60, 0x66, 0x6e) : Color.FromArgb(0xe8, 0xeb, 0xef)))
                        g.FillRectangle(b, br.X + br.Width * Math.Min(1f, hold) - Theme.F(1), br.Y, Theme.F(1.5f), br.Height);

                void Seg(float a, float e, Color c)
                {
                    if (e <= a) return;
                    using (var b = Theme.Solid580(dim ? Theme.Darken(c, 0.55f) : c))
                        g.FillRectangle(b, br.X + br.Width * a, br.Y, br.Width * (e - a), br.Height);
                }
            }
        }

        /// <summary>Jedes Bild: nur die ZG01-Pegel neu zeichnen, die sich um mindestens einen Pixel geaendert haben.</summary>
        public void TickZg590()
        {
            if (_zgMeters590.Count == 0 || !Visible) return;
            foreach (var kv in _zgMeters590)
            {
                var s = ZgStrip590?.Invoke(kv.Value);
                long sig = 0;
                if (s != null)
                {
                    float w = kv.Key.Width;
                    unchecked
                    {
                        sig = (long)(s.ShowL * w) * 4099 + (long)(s.ShowR * w) * 131 + (long)(s.ShowHoldL * w) * 7 + (long)(s.ShowHoldR * w) * 3 + (s.IsDimmed ? 1 : 0);
                        sig = sig * 31 + s.BridgeBadges590;
                    }
                }
                if (_zgLast590.TryGetValue(kv.Value, out long old) && old == sig) continue;
                _zgLast590[kv.Value] = sig;
                Invalidate(Rectangle.Inflate(Rectangle.Ceiling(kv.Key), 1, 1));
            }
        }

        /// <summary>Aus dem Zeichnen mit fertigem Bild: Pegel ueber das Bild legen (nur, was im neu zu zeichnenden Bereich liegt).</summary>
        private void DrawZgLive590(Graphics g, Rectangle clip)
        {
            foreach (var kv in _zgMeters590)
                if (clip.IntersectsWith(Rectangle.Ceiling(kv.Key))) DrawZgMeter590(g, kv.Key, kv.Value);
        }
    }
}
