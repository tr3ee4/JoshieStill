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

        private static GraphicsPath Plate()
        {
            var p = new GraphicsPath();
            p.StartFigure();
            p.AddLine(24, 2, 76, 2);
            p.AddBezier(76, 2, 91, 2, 98, 9, 98, 24);
            p.AddLine(98, 24, 98, 76);
            p.AddBezier(98, 76, 98, 91, 91, 98, 76, 98);
            p.AddLine(76, 98, 24, 98);
            p.AddBezier(24, 98, 9, 98, 2, 91, 2, 76);
            p.AddLine(2, 76, 2, 24);
            p.AddBezier(2, 24, 2, 9, 9, 2, 24, 2);
            p.CloseFigure();
            return p;
        }

        private static GraphicsPath Letter()
        {
            var p = new GraphicsPath();
            p.AddLine(73, 20, 73, 57);
            p.AddArc(24, 33, 49, 49, 0, 164);
            p.AddLine(25, 64, 36, 60);
            p.AddArc(36, 45, 25, 25, 164, -164);
            p.AddLine(61, 57, 61, 25);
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
                        Theme.Rgb(0x2E2E33), Theme.Rgb(0x141417), LinearGradientMode.Vertical))
                    using (var edge = new Pen(Color.FromArgb(178, Color.Black), 0.85F))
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
                    RectangleF focus = new RectangleF(43, 22, tray ? 10 : 8, tray ? 10 : 8);
                    if (optical)
                    {
                        for (int i = 11; i >= 2; i -= 3)
                        {
                            using (var glow = new Pen(Color.FromArgb(i == 2 ? 16 : 10, Theme.Rgb(0x0A84FF)), i)
                                { LineJoin = LineJoin.Round })
                            {
                                g.DrawPath(glow, letter);
                                g.DrawEllipse(glow, focus);
                            }
                        }
                    }
                    Color upper = tray && !darkTaskbar ? Theme.Rgb(0x242428) : Color.White;
                    Color lower = tray ? upper : Theme.Rgb(0xDCE6FF);
                    using (var ice = new LinearGradientBrush(new Rectangle(0, 19, 100, 64),
                        upper, lower, LinearGradientMode.Vertical))
                    {
                        g.FillPath(ice, letter);
                        g.FillEllipse(ice, focus);
                    }
                }
            }
            finally { g.Restore(state); }
        }

        private static Bitmap Render(int size, bool tray, bool dark)
        {
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            try
            {
                using (var g = Graphics.FromImage(bitmap)) Draw(g, new Rectangle(0, 0, size, size), tray, dark);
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
