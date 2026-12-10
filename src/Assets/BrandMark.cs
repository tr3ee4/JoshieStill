using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace JoshieStill
{
    internal static class BrandMark
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        // Squircle optical mark, drawn on a 100-unit grid (= 44px master × 100/44):
        // plate radius 25 (≈11px), J stem 10.2 wide (≈4.5px) with a 45° CNC chamfer,
        // hook arc outer diameter 31.8 (≈14px), focus dot 7.3 (≈3.2px) ice blue #38BDF8.
        private static GraphicsPath Plate()
        {
            var p = new GraphicsPath();
            p.AddArc(2, 2, 50, 50, 180, 90);
            p.AddArc(48, 2, 50, 50, 270, 90);
            p.AddArc(48, 48, 50, 50, 0, 90);
            p.AddArc(2, 48, 50, 50, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static GraphicsPath Letter()
        {
            var p = new GraphicsPath();
            p.StartFigure();
            p.AddLine(70, 23.9F, 70, 65.9F);                    // stem right edge, down to arc start
            p.AddArc(38.2F, 50, 31.8F, 31.8F, 0, 180);          // outer hook arc through the bottom
            p.AddLine(38.2F, 65.9F, 38.2F, 58);                 // hook tip rises
            p.AddLine(38.2F, 58, 48.4F, 58);                    // tip top edge
            p.AddLine(48.4F, 58, 48.4F, 65.9F);                 // down to inner arc
            p.AddArc(48.4F, 60.2F, 11.4F, 11.4F, 180, -180);    // inner hook arc back
            p.AddLine(59.8F, 65.9F, 59.8F, 18.2F);              // stem left edge up
            p.AddLine(59.8F, 18.2F, 64.3F, 18.2F);              // top edge
            p.AddLine(64.3F, 18.2F, 70, 23.9F);                 // 45° chamfer
            p.CloseFigure();
            return p;
        }

        internal static void Draw(Graphics g, Rectangle bounds, bool tray, bool darkTaskbar)
        {
            GraphicsState state = g.Save();
            try
            {
                GlassPaint.Quality(g);
                g.TranslateTransform(bounds.X, bounds.Y);
                g.ScaleTransform(bounds.Width / 100F, bounds.Height / 100F);
                bool optical = !tray && bounds.Width >= 48;
                if (!tray)
                {
                    using (var plate = Plate())
                    using (var tint = new LinearGradientBrush(new Rectangle(0, 0, 100, 100),
                        Theme.Rgb(0x1E2128), Theme.Rgb(0x111318), LinearGradientMode.ForwardDiagonal))
                    using (var edge = new Pen(Color.FromArgb(31, Color.White), 100F / bounds.Width))
                    {
                        g.FillPath(tint, plate);
                        g.DrawPath(edge, plate);
                    }
                    if (optical)
                    {
                        using (var specular = new Pen(Color.FromArgb(105, Color.White), 100F / bounds.Width))
                        {
                            g.DrawBezier(specular, 8, 15, 12, 5, 18, 4, 28, 4);
                            g.DrawLine(specular, 28, 4, 72, 4);
                            g.DrawBezier(specular, 72, 4, 82, 4, 88, 5, 92, 15);
                        }
                    }
                }
                else
                {
                    g.TranslateTransform(-13, -13);
                    g.ScaleTransform(1.26F, 1.26F);
                }

                using (var letter = Letter())
                {
                    // Focus dot: 7.3 units (≈3.2px on the 44 grid), above-left of the J stem.
                    RectangleF focus = tray ? new RectangleF(46, 6, 10, 10) : new RectangleF(48.4F, 7.4F, 7.3F, 7.3F);
                    if (optical)
                    {
                        for (int i = 11; i >= 2; i -= 3)
                        {
                            using (var glow = new Pen(Color.FromArgb(i == 2 ? 16 : 10, Theme.Rgb(0x0A84FF)), i)
                                { LineJoin = LineJoin.Round })
                            {
                                g.DrawPath(glow, letter);
                            }
                        }
                    }
                    Color upper = tray && !darkTaskbar ? Theme.Rgb(0x242428) : Theme.Rgb(0xF8FAFC);
                    Color lower = tray ? upper : Theme.Rgb(0xDCE3EC);
                    using (var ice = new LinearGradientBrush(new Rectangle(0, 18, 100, 64),
                        upper, lower, LinearGradientMode.Vertical))
                    {
                        g.FillPath(ice, letter);
                        if (tray) g.FillEllipse(ice, focus);
                    }
                    if (!tray)
                    {
                        if (optical)
                        {
                            for (int i = 9; i >= 3; i -= 3)
                            {
                                using (var halo = new Pen(Color.FromArgb(12, Theme.Rgb(0x38BDF8)), i)
                                    { LineJoin = LineJoin.Round })
                                    g.DrawEllipse(halo, focus);
                            }
                        }
                        using (var dot = new SolidBrush(Theme.Rgb(0x38BDF8))) g.FillEllipse(dot, focus);
                    }
                }
            }
            finally { g.Restore(state); }
        }

        private static Bitmap Render(int size, bool tray, bool dark)
        {
            // 4× supersampling: draw on a 4× canvas, then bicubic-downscale to the target
            // size so arcs and the chamfer stay silk-smooth at every icon resolution.
            const int ss = 4;
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            try
            {
                using (var canvas = new Bitmap(size * ss, size * ss, PixelFormat.Format32bppArgb))
                {
                    using (var cg = Graphics.FromImage(canvas)) Draw(cg, new Rectangle(0, 0, size * ss, size * ss), tray, dark);
                    using (var g = Graphics.FromImage(bitmap))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(canvas, new Rectangle(0, 0, size, size));
                    }
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        internal static Icon TrayIcon(int size, bool dark)
        {
            using (var bitmap = Render(size, true, dark))
            {
                IntPtr handle = bitmap.GetHicon();
                try { return (Icon)Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        internal static void WriteIcon(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
            var frames = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
                using (var image = Render(sizes[i], false, true))
                using (var buffer = new MemoryStream())
                {
                    image.Save(buffer, ImageFormat.Png);
                    frames[i] = buffer.ToArray();
                }
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte side = (byte)(sizes[i] % 256);
                    file.Write(side);
                    file.Write(side);
                    file.Write((ushort)0);
                    file.Write((ushort)1);
                    file.Write((ushort)32);
                    file.Write(frames[i].Length);
                    file.Write(offset);
                    offset += frames[i].Length;
                }
                foreach (byte[] frame in frames) file.Write(frame);
            }
        }
    }

    internal static class IconBuilder
    {
        private static void Main(string[] args) { BrandMark.WriteIcon(args[0]); }
    }
}
