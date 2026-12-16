using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Mischpult.UI
{
    /// <summary>5.6: neun weitere Symbole fuer Kanaele und Ausgaenge (Mikrofon, Bildschirm, Glocke, Mond, Blitz, Funk, Kamera, Aufnahme, Stumm).</summary>
    internal static partial class Theme
    {
        /// <summary>Symbol 11..19 im Quadrat q (Kantenlaenge s).</summary>
        private static void DrawSymbol560(Graphics g, RectangleF q, float s, int sym, Pen pen, Brush b)
        {
            float cx = q.X + s / 2f, cy = q.Y + s / 2f;
            PointF P(float x, float y) => new PointF(q.X + s * x, q.Y + s * y);
            switch (sym)
            {
                case 11:   // Mikrofon
                    using (var path = Round(new RectangleF(cx - s * 0.13f, q.Y + s * 0.08f, s * 0.26f, s * 0.46f), s * 0.13f)) g.FillPath(b, path);
                    g.DrawArc(pen, cx - s * 0.25f, q.Y + s * 0.2f, s * 0.5f, s * 0.48f, 0, 180);
                    g.DrawLine(pen, cx, q.Y + s * 0.68f, cx, q.Y + s * 0.84f);
                    g.DrawLine(pen, cx - s * 0.16f, q.Y + s * 0.88f, cx + s * 0.16f, q.Y + s * 0.88f);
                    break;
                case 12:   // Bildschirm
                    using (var path = Round(new RectangleF(q.X + s * 0.08f, q.Y + s * 0.14f, s * 0.84f, s * 0.54f), s * 0.06f)) g.DrawPath(pen, path);
                    g.DrawLine(pen, cx, q.Y + s * 0.68f, cx, q.Y + s * 0.82f);
                    g.DrawLine(pen, cx - s * 0.2f, q.Y + s * 0.86f, cx + s * 0.2f, q.Y + s * 0.86f);
                    break;
                case 13:   // Glocke
                    using (var path = new GraphicsPath())
                    {
                        path.AddBezier(P(0.16f, 0.74f), P(0.3f, 0.6f), P(0.22f, 0.14f), P(0.5f, 0.14f));
                        path.AddBezier(P(0.5f, 0.14f), P(0.78f, 0.14f), P(0.7f, 0.6f), P(0.84f, 0.74f));
                        path.CloseFigure();
                        g.FillPath(b, path);
                    }
                    g.FillEllipse(b, cx - s * 0.09f, q.Y + s * 0.76f, s * 0.18f, s * 0.14f);
                    break;
                case 14:   // Mond
                    using (var path = new GraphicsPath())
                    {
                        path.AddBezier(P(0.58f, 0.1f), P(0.1f, 0.12f), P(0.1f, 0.88f), P(0.58f, 0.9f));
                        path.AddBezier(P(0.58f, 0.9f), P(0.84f, 0.92f), P(0.92f, 0.72f), P(0.9f, 0.64f));
                        path.AddBezier(P(0.9f, 0.64f), P(0.5f, 0.78f), P(0.32f, 0.36f), P(0.58f, 0.1f));
                        g.FillPath(b, path);
                    }
                    break;
                case 15:   // Blitz
                    g.FillPolygon(b, new[] { P(0.6f, 0.06f), P(0.2f, 0.56f), P(0.46f, 0.56f), P(0.36f, 0.94f), P(0.8f, 0.4f), P(0.54f, 0.4f), P(0.66f, 0.06f) });
                    break;
                case 16:   // Funk / Stream
                    g.FillEllipse(b, cx - s * 0.08f, cy - s * 0.08f, s * 0.16f, s * 0.16f);
                    g.DrawArc(pen, cx - s * 0.24f, cy - s * 0.24f, s * 0.48f, s * 0.48f, 140, 80);
                    g.DrawArc(pen, cx - s * 0.24f, cy - s * 0.24f, s * 0.48f, s * 0.48f, -40, 80);
                    g.DrawArc(pen, cx - s * 0.42f, cy - s * 0.42f, s * 0.84f, s * 0.84f, 140, 80);
                    g.DrawArc(pen, cx - s * 0.42f, cy - s * 0.42f, s * 0.84f, s * 0.84f, -40, 80);
                    break;
                case 17:   // Kamera
                    using (var path = Round(new RectangleF(q.X + s * 0.06f, q.Y + s * 0.28f, s * 0.6f, s * 0.44f), s * 0.08f)) g.DrawPath(pen, path);
                    g.FillPolygon(b, new[] { P(0.7f, 0.44f), P(0.94f, 0.3f), P(0.94f, 0.7f), P(0.7f, 0.56f) });
                    break;
                case 18:   // Aufnahme
                    g.DrawEllipse(pen, q.X + s * 0.1f, q.Y + s * 0.1f, s * 0.8f, s * 0.8f);
                    g.FillEllipse(b, cx - s * 0.2f, cy - s * 0.2f, s * 0.4f, s * 0.4f);
                    break;
                case 19:   // Stumm
                    g.FillPolygon(b, new[] { P(0.06f, 0.36f), P(0.24f, 0.36f), P(0.46f, 0.16f), P(0.46f, 0.84f), P(0.24f, 0.64f), P(0.06f, 0.64f) });
                    g.DrawLine(pen, P(0.6f, 0.36f), P(0.88f, 0.64f));
                    g.DrawLine(pen, P(0.6f, 0.64f), P(0.88f, 0.36f));
                    break;
            }
        }
    }
}
