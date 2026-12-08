using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JoshieStill
{
    internal static class SecondarySymbols
    {
        internal static void Draw(Graphics g, string name, RectangleF rect, Color color)
        {
            var state = g.Save();
            g.TranslateTransform(rect.X, rect.Y);
            g.ScaleTransform(rect.Width / 16F, rect.Height / 16F);
            GlassPaint.Quality(g);
            using (var pen = new Pen(color, 1.5F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (name)
                {
                    case "Rect": Frame(g, pen, 2, 3, 12, 10); break;
                    case "Brush": Line(g, pen, 3, 10, 10, 3, 13, 6, 6, 13, 2, 14, 3, 10); break;
                    case "Privacy":
                        using (var shield = new GraphicsPath())
                        {
                            shield.AddLines(new[] { new PointF(2.4F, 4), new PointF(8, 1.8F), new PointF(13.6F, 4), new PointF(13, 8.3F) });
                            shield.AddBezier(13, 8.3F, 12.5F, 11.8F, 10, 13.2F, 8, 14.6F);
                            shield.AddBezier(8, 14.6F, 5, 12.8F, 3.2F, 11.1F, 3, 8.3F);
                            shield.CloseFigure(); g.DrawPath(pen, shield);
                        }
                        Line(g, pen, 8, 5, 8, 10.8F); Line(g, pen, 5.2F, 7.9F, 10.8F, 7.9F);
                        break;
                    case "MosaicSmall":
                        for (int i = 0; i < 9; i++)
                            GlassPaint.Fill(g, new RectangleF(2.6F + i % 3 * 3.8F, 2.6F + i / 3 * 3.8F, 3, 3), .55F,
                                Color.FromArgb((i % 4 == 0 ? 95 : i % 2 == 0 ? 38 : 63) * color.A / 100, color));
                        break;
                    case "BlurSmall":
                        using (var path = new GraphicsPath())
                        {
                            path.AddBezier(8, 1.8F, 6.8F, 4.7F, 3.6F, 7.3F, 3.6F, 10);
                            path.AddBezier(3.6F, 10, 3.6F, 15.6F, 12.4F, 15.6F, 12.4F, 10);
                            path.AddBezier(12.4F, 10, 12.4F, 7.3F, 9.2F, 4.7F, 8, 1.8F);
                            path.CloseFigure(); g.DrawPath(pen, path);
                        }
                        break;
                    case "Frost":
                        Frame(g, pen, 2, 3, 12, 10);
                        Line(g, pen, 4.8F, 10.4F, 8, 5.6F); Line(g, pen, 8, 10.4F, 11.2F, 5.6F); break;
                    case "Background":
                        Frame(g, pen, 2.1F, 3.1F, 11.8F, 9.8F);
                        using (var fill = new SolidBrush(Color.FromArgb(color.A / 3, color))) g.FillRectangle(fill, 3, 8, 10, 4);
                        Line(g, pen, 4, 7.5F, 12, 7.5F); break;
                    case "StitchV":
                    case "StitchH":
                        if (name == "StitchH") { g.TranslateTransform(16, 0); g.RotateTransform(90); }
                        Frame(g, pen, 2.5F, 2, 11, 5.2F); Frame(g, pen, 2.5F, 8.8F, 11, 5.2F);
                        Line(g, pen, 6.4F, 8, 9.6F, 8); break;
                    case "Stack":
                        Frame(g, pen, 2.4F, 2.5F, 11.2F, 4.1F); Frame(g, pen, 2.4F, 8.7F, 11.2F, 4.1F); break;
                    case "Subtitle":
                        Frame(g, pen, 1.8F, 3, 12.4F, 10);
                        Line(g, pen, 4.2F, 9.8F, 6.6F, 9.8F); Line(g, pen, 9, 9.8F, 11.8F, 9.8F); break;
                    case "Trim":
                        Frame(g, pen, 3, 2, 10, 12); Line(g, pen, 3, 5, 13, 5); Line(g, pen, 3, 11, 13, 11); break;
                    case "Seam":
                        Line(g, pen, 2, 8, 14, 8); g.DrawEllipse(pen, 5.8F, 5.8F, 4.4F, 4.4F);
                        Line(g, pen, 6.6F, 3.5F, 8, 2, 9.4F, 3.5F); Line(g, pen, 6.6F, 12.5F, 8, 14, 9.4F, 12.5F); break;
                    case "Apply": Line(g, pen, 3, 8.1F, 6.2F, 11.1F, 13.2F, 4.8F); break;
                    case "Dismiss": Line(g, pen, 4.3F, 4.3F, 11.7F, 11.7F); Line(g, pen, 11.7F, 4.3F, 4.3F, 11.7F); break;
                    case "Add": Line(g, pen, 3, 8, 13, 8); Line(g, pen, 8, 3, 8, 13); break;
                    case "Clear":
                        Line(g, pen, 3, 4.1F, 13, 4.1F); Line(g, pen, 6, 4.1F, 6, 2.3F, 10, 2.3F, 10, 4.1F);
                        Line(g, pen, 4.2F, 5.3F, 5, 13.8F, 11, 13.8F, 11.8F, 5.3F); break;
                    case "MoveUp":
                    case "MoveDown":
                        if (name == "MoveDown") { g.TranslateTransform(0, 16); g.ScaleTransform(1, -1); }
                        Line(g, pen, 4.5F, 7, 8, 3.5F, 11.5F, 7); Line(g, pen, 8, 3.5F, 8, 13); break;
                    case "ClipboardSmall":
                        Frame(g, pen, 3.3F, 3.4F, 9.4F, 10.7F); Frame(g, pen, 5.6F, 1.8F, 4.8F, 3.3F); break;
                    case "SaveSmall":
                        Line(g, pen, 8, 2.6F, 8, 10.3F); Line(g, pen, 5.6F, 8, 8, 10.5F, 10.4F, 8);
                        Line(g, pen, 3, 10.5F, 3, 13, 13, 13, 13, 10.5F); break;
                }
            }
            g.Restore(state);
        }

        private static void Frame(Graphics g, Pen p, float x, float y, float w, float h)
        {
            using (var box = GlassPaint.Round(new RectangleF(x, y, w, h), 1.25F)) g.DrawPath(p, box);
        }

        private static void Line(Graphics g, Pen p, params float[] values)
        {
            var points = new PointF[values.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(values[2 * i], values[2 * i + 1]);
            g.DrawLines(p, points);
        }
    }
}
