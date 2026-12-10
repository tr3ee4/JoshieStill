using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading;

namespace JoshieStill
{
    internal static class Imaging
    {
        internal const int MaxSide = 24000;
        internal const long MaxPixels = 42000000;

        internal static bool Fits(int width, int height)
        {
            return width > 0 && height > 0 && width <= MaxSide && height <= MaxSide
                && (long)width * height <= MaxPixels;
        }

        internal static Bitmap Blank(int width, int height)
        {
            if (!Fits(width, height))
                throw new InvalidOperationException(L.T("图像超过尺寸上限（单边 24000 像素、总计 4200 万像素）。", "Image exceeds 24,000 pixels per side or 42 million pixels in total."));
            return new Bitmap(width, height, PixelFormat.Format32bppRgb);
        }

        internal static Bitmap Capture(Rectangle screen)
        {
            Bitmap bitmap = Blank(screen.Width, screen.Height);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                    Native.CopyDesktop(g, screen);
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        internal static Bitmap Read(string path)
        {
            using (var file = new FileStream(LocalMediaPath(path), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (Image image = Image.FromStream(file, false, true))
            {
                return Flatten(image);
            }
        }

        internal static Bitmap Cut(Bitmap source, Rectangle rectangle)
        {
            return source.Clone(rectangle, PixelFormat.Format32bppRgb);
        }

        internal static Rectangle RectangleFrom(Point first, Point second, bool includeEnd)
        {
            int end = includeEnd ? 1 : 0;
            return Rectangle.FromLTRB(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y),
                Math.Max(first.X, second.X) + end, Math.Max(first.Y, second.Y) + end);
        }

        internal static void Copy(Bitmap bitmap) { CaptureClipboard.CopyImage(bitmap); }

        internal static Bitmap ClipboardImage()
        {
            IDataObject data = Clipboard.GetDataObject();
            if (data == null) return null;
            var png = data.GetData("PNG", false) as Stream;
            if (png != null)
            {
                using (png)
                    try
                    {
                        if (png.CanSeek) png.Position = 0;
                        using (Image image = Image.FromStream(png)) return Flatten(image);
                    }
                    catch (ArgumentException) { }
            }
            using (Image image = Clipboard.GetImage()) return image == null ? null : Flatten(image);
        }

        private static Bitmap Flatten(Image image)
        {
            Bitmap bitmap = Blank(image.Width, image.Height);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.White);
                    g.DrawImage(image, new Rectangle(Point.Empty, bitmap.Size), 0, 0,
                        image.Width, image.Height, GraphicsUnit.Pixel);
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        internal static bool SaveDialog(IWin32Window owner, Bitmap bitmap, out string path)
        {
            path = null;
            using (var dialog = new SaveFileDialog {
                Title = L.T("保存图片", "Save Image"),
                FileName = L.T("截图_", "Capture_") + DateTime.Now.ToString("yyyyMMdd_HHmmss"),
                Filter = L.T("PNG 图像", "PNG image") + " (*.png)|*.png|" + L.T("JPEG 图像", "JPEG image") + " (*.jpg)|*.jpg;*.jpeg",
                DefaultExt = "png", AddExtension = true, OverwritePrompt = true, RestoreDirectory = true
            })
            {
                while (dialog.ShowDialog(owner) == DialogResult.OK)
                {
                    path = LocalMediaPath(dialog.FileName);
                    string extension = Path.GetExtension(path);
                    bool png = extension.Equals(".png", StringComparison.OrdinalIgnoreCase);
                    bool jpg = extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                        extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);
                    bool jpeg = jpg || !png && dialog.FilterIndex == 2;
                    if (!png && !jpg)
                    {
                        path += jpeg ? ".jpg" : ".png";
                        if (File.Exists(LocalMediaPath(path)))
                        {
                            // Return to the native overwrite prompt for the actual output path.
                            dialog.FileName = path;
                            continue;
                        }
                    }
                    Save(bitmap, path, jpeg);
                    return true;
                }
                return false;
            }
        }

        internal static string LocalMediaPath(string path)
        {
            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full);
            var error = L.T("请选择本地磁盘上的普通文件。网络路径、链接和重解析点不可用于图片读写。",
                "Use a regular file on a local drive. Network paths, links, and reparse points are unavailable for images.");
            if (root == null || root.Length != 3 || root[1] != ':' || root[2] != '\\' || full.IndexOf(':', 2) >= 0)
                throw new IOException(error);
            DriveType kind = new DriveInfo(root).DriveType;
            if (kind != DriveType.Fixed && kind != DriveType.Removable && kind != DriveType.Ram && kind != DriveType.CDRom)
                throw new IOException(error);
            string current = root;
            foreach (string piece in full.Substring(root.Length).Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, piece);
                try
                {
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException(error);
                }
                catch (FileNotFoundException) { break; }
                catch (DirectoryNotFoundException) { break; }
            }
            return full;
        }

        internal static void Save(Bitmap bitmap, string path, bool jpeg)
        {
            path = LocalMediaPath(path);
            // EXIF/metadata invariant: Flatten redraws the pixels into a brand-new Bitmap,
            // which carries no PropertyItems — every save/clipboard exit routes through it,
            // so exported images never contain source EXIF metadata.
            using (Bitmap pixels = Flatten(bitmap)) SavePixels(pixels, path, jpeg);
        }

        private static void SavePixels(Bitmap bitmap, string path, bool jpeg)
        {
            if (!jpeg)
            {
                bitmap.Save(path, ImageFormat.Png);
                return;
            }
            ImageCodecInfo codec = Array.Find(ImageCodecInfo.GetImageEncoders(),
                delegate(ImageCodecInfo item) { return item.FormatID == ImageFormat.Jpeg.Guid; });
            if (codec == null)
            {
                bitmap.Save(path, ImageFormat.Jpeg);
                return;
            }
            using (var parameters = new EncoderParameters(1))
            {
                parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 94L);
                bitmap.Save(path, codec, parameters);
            }
        }

        internal static unsafe void Mosaic(Bitmap bitmap, Rectangle area, int blockSize, CancellationToken cancellation = default(CancellationToken))
        {
            if (area.IsEmpty) return;
            BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
            try
            {
                byte* origin = (byte*)data.Scan0;
                for (int y = area.Top; y < area.Bottom; y += blockSize)
                {
                    cancellation.ThrowIfCancellationRequested();
                    int bottom = Math.Min(y + blockSize, area.Bottom);
                    for (int x = area.Left; x < area.Right; x += blockSize)
                    {
                        int right = Math.Min(x + blockSize, area.Right);
                        int count = (right - x) * (bottom - y);
                        int blue = 0, green = 0, red = 0;
                        for (int row = y; row < bottom; row++)
                        {
                            byte* pixel = origin + row * data.Stride + x * 4;
                            for (int column = x; column < right; column++, pixel += 4)
                            {
                                blue += pixel[0]; green += pixel[1]; red += pixel[2];
                            }
                        }
                        byte b = (byte)((blue + count / 2) / count);
                        byte g = (byte)((green + count / 2) / count);
                        byte r = (byte)((red + count / 2) / count);
                        for (int row = y; row < bottom; row++)
                        {
                            byte* pixel = origin + row * data.Stride + x * 4;
                            for (int column = x; column < right; column++, pixel += 4)
                            {
                                pixel[0] = b; pixel[1] = g; pixel[2] = r;
                            }
                        }
                    }
                }
            }
            finally { bitmap.UnlockBits(data); }
        }

        internal static unsafe void Blur(Bitmap bitmap, Rectangle area, int radius, CancellationToken cancellation = default(CancellationToken))
        {
            if (area.IsEmpty) return;
            BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
            try
            {
                byte* origin = (byte*)data.Scan0 + area.Top * data.Stride + area.Left * 4;
                var line = new byte[3 * Math.Max(area.Width, area.Height)];
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int y = 0; y < area.Height; y++)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        BlurLine(origin + y * data.Stride, 4, area.Width, radius, line);
                    }
                    for (int x = 0; x < area.Width; x++)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        BlurLine(origin + x * 4, data.Stride, area.Height, radius, line);
                    }
                }
            }
            finally { bitmap.UnlockBits(data); }
        }

        private static unsafe void BlurLine(byte* first, int step, int length, int radius, byte[] line)
        {
            int divisor = 2 * radius + 1;
            for (int i = 0; i < length; i++)
            {
                byte* pixel = first + i * step;
                line[i * 3] = pixel[0];
                line[i * 3 + 1] = pixel[1];
                line[i * 3 + 2] = pixel[2];
            }
            int blue = 0, green = 0, red = 0;
            for (int j = -radius; j <= radius; j++)
            {
                int index = Math.Max(0, Math.Min(length - 1, j)) * 3;
                blue += line[index]; green += line[index + 1]; red += line[index + 2];
            }
            for (int i = 0; i < length; i++)
            {
                byte* pixel = first + i * step;
                pixel[0] = (byte)((blue + divisor / 2) / divisor);
                pixel[1] = (byte)((green + divisor / 2) / divisor);
                pixel[2] = (byte)((red + divisor / 2) / divisor);
                int remove = Math.Max(0, i - radius) * 3;
                int add = Math.Min(length - 1, i + radius + 1) * 3;
                blue += line[add] - line[remove];
                green += line[add + 1] - line[remove + 1];
                red += line[add + 2] - line[remove + 2];
            }
        }
    }

    internal sealed class ScrollFrame
    {
        private const int Columns = 48;
        private readonly byte[] samples;
        internal readonly int Height;

        internal unsafe ScrollFrame(Bitmap bitmap)
        {
            Height = bitmap.Height;
            samples = new byte[Height * Columns];
            BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                int left = Math.Min(20, bitmap.Width / 5);
                int span = bitmap.Width - 2 * left;
                for (int y = 0; y < Height; y++)
                {
                    byte* row = (byte*)data.Scan0 + y * data.Stride;
                    for (int x = 0; x < Columns; x++)
                    {
                        byte* pixel = row + (left + (2 * x + 1) * span / (2 * Columns)) * 4;
                        samples[y * Columns + x] = (byte)((29 * pixel[0] + 150 * pixel[1] + 77 * pixel[2]) >> 8);
                    }
                }
            }
            finally { bitmap.UnlockBits(data); }
        }

        internal bool SameView(ScrollFrame next)
        {
            if (Height != next.Height) return false;
            return Difference(next, 0, 0, Height, 83, true) < 0.48;
        }

        internal int ForwardShift(ScrollFrame next)
        {
            int top, bottom;
            return ForwardShift(next, out top, out bottom);
        }

        internal int ForwardShift(ScrollFrame next, out int top, out int bottom)
        {
            top = bottom = 0;
            if (Height != next.Height || SameView(next)) return 0;
            int inset = Math.Min(Height / 4, 175);
            top = FixedEdge(next, inset, false);
            bottom = FixedEdge(next, inset, true);
            int shift = Match(next, top, bottom);
            if (shift == 0 && (top != 0 || bottom != 0))
            {
                top = bottom = 0;
                shift = Match(next, top, bottom);
            }
            return shift;
        }

        private int FixedEdge(ScrollFrame next, int limit, bool reverse)
        {
            int count = 0;
            for (; count < limit; count++)
            {
                int y = reverse ? Height - 1 - count : count;
                if (Difference(next, y, y, 1, 1, true) > .95) break;
            }
            return count >= 6 ? count : 0;
        }

        private int Match(ScrollFrame next, int top, int bottom)
        {
            int span = Height - top - bottom;
            int maxShift = span - Math.Max(35, span / 4);
            if (maxShift < 2) return 0;
            double bestLoss = double.PositiveInfinity;
            int best = 0;
            var losses = new double[maxShift + 1];
            for (int shift = 2; shift <= maxShift; shift++)
            {
                int overlap = span - shift;
                double loss = Difference(next, top + shift, top, overlap, 50, false);
                losses[shift] = loss;
                if (loss >= bestLoss) continue;
                bestLoss = loss;
                best = shift;
            }
            if (best == 0 || bestLoss > 9) return 0;

            int matchedRows = span - best;
            double evidence = Activity(top + best, matchedRows);
            double verifiedLoss = Difference(next, top + best, top, matchedRows, 153, true);
            if (evidence < 0.9 || verifiedLoss > Math.Min(7, 0.75 + 0.34 * evidence)) return 0;

            // Reject distant alternatives and backwards motion when the content is repetitive.
            for (int shift = 2; shift <= maxShift; shift++)
            {
                if (Math.Abs(shift - best) > 2 && losses[shift] <= bestLoss + 0.24)
                {
                    double alternative = Difference(next, top + shift, top, span - shift, 125, true);
                    if (alternative <= verifiedLoss + 0.22) return 0;
                }

                int overlap = span - shift;
                double backwards = Difference(next, top, top + shift, overlap, 41, false);
                if (backwards <= verifiedLoss + 0.18 &&
                    Difference(next, top, top + shift, overlap, 125, true) <= verifiedLoss + 0.18)
                    return 0;
            }

            int radius = Math.Min(2, best - 2);
            for (int offset = -radius; offset <= 2; offset++)
            {
                int shifted = best + offset;
                if (offset == 0 || shifted > maxShift) continue;
                double loss = Difference(next, top + shifted, top, span - shifted, 153, true);
                if (loss + 0.06 < verifiedLoss) return 0;
            }
            return best;
        }

        private double Difference(ScrollFrame next, int from, int to, int length, int maxRows, bool dense)
        {
            int rows = Math.Min(maxRows, length);
            int step = dense ? 1 : 2;
            int total = 0;
            for (int row = 0; row < rows; row++)
            {
                int y = (2 * row + 1) * length / (2 * rows);
                int a = (from + y) * Columns;
                int b = (to + y) * Columns;
                for (int x = 0; x < Columns; x += step)
                    total += Math.Abs(samples[a + x] - next.samples[b + x]);
            }
            return (double)total / (rows * (Columns / step));
        }

        private double Activity(int from, int length)
        {
            int rows = Math.Min(153, length - 3);
            int total = 0;
            for (int row = 0; row < rows; row++)
            {
                int a = (from + row * (length - 3) / rows) * Columns;
                int b = a + 3 * Columns;
                for (int x = 0; x < Columns; x++)
                    total += Math.Abs(samples[a + x] - samples[b + x]);
            }
            return (double)total / (rows * Columns);
        }
    }

    internal sealed class Stitch : IDisposable
    {
        private sealed class Part : IDisposable
        {
            internal Bitmap Body, Footer;
            internal int Tail;
            public void Dispose() { if (Body != null) Body.Dispose(); if (Footer != null) Footer.Dispose(); }
        }

        private readonly Bitmap first;
        private readonly List<Part> parts = new List<Part>();
        private readonly int width, frameHeight;
        internal int Height { get; private set; }
        internal int Count { get { return 1 + parts.Count; } }

        internal Stitch(Bitmap image)
        {
            width = image.Width;
            frameHeight = image.Height;
            Height = frameHeight;
            first = Imaging.Cut(image, new Rectangle(Point.Empty, image.Size));
        }

        internal bool Append(Bitmap frame, int shift, int fixedBottom = 0)
        {
            if (frame.Width != width || frame.Height != frameHeight || shift <= 0 ||
                fixedBottom < 0 || shift + fixedBottom > frameHeight)
                throw new ArgumentException(L.T("拼接图像尺寸不一致。", "The scrolling frames have different dimensions."));
            if (!Imaging.Fits(width, Height + shift)) return false;
            var part = new Part { Tail = fixedBottom };
            try
            {
                part.Body = Imaging.Cut(frame, new Rectangle(0, frameHeight - fixedBottom - shift, width, shift));
                if (fixedBottom > 0)
                    part.Footer = Imaging.Cut(frame, new Rectangle(0, frameHeight - fixedBottom, width, fixedBottom));
                parts.Add(part);
                Height += shift;
            }
            catch { part.Dispose(); throw; }
            return true;
        }

        internal bool Undo()
        {
            if (parts.Count == 0) return false;
            Part part = parts[parts.Count - 1];
            Height -= part.Body.Height;
            parts.RemoveAt(parts.Count - 1);
            part.Dispose();
            return true;
        }

        internal void Draw(Graphics g, Rectangle target)
        {
            if (target.Width <= 0 || target.Height <= 0) return;
            float sy = (float)target.Height / Height;
            int trim = parts.Count == 0 ? 0 : parts[0].Tail;
            int row = 0;
            DrawPart(g, target, first, first.Height - trim, sy, ref row);
            foreach (Part part in parts) DrawPart(g, target, part.Body, part.Body.Height, sy, ref row);
            if (parts.Count == 0 || trim == 0) return;
            Bitmap footer = parts[parts.Count - 1].Footer;
            if (footer != null) DrawPart(g, target, footer, footer.Height, sy, ref row);
        }

        private static void DrawPart(Graphics g, Rectangle target, Bitmap image, int rows, float sy, ref int row)
        {
            int y = target.Top + (int)Math.Round(row * sy);
            row += rows;
            int bottom = target.Top + (int)Math.Round(row * sy);
            if (bottom > y)
                g.DrawImage(image, new Rectangle(target.Left, y, target.Width, bottom - y),
                    new Rectangle(0, 0, image.Width, rows), GraphicsUnit.Pixel);
        }

        internal Bitmap Finish()
        {
            Bitmap bitmap = Imaging.Blank(width, Height);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    Draw(g, new Rectangle(0, 0, width, Height));
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        public void Dispose()
        {
            first.Dispose();
            foreach (Part part in parts) part.Dispose();
            parts.Clear();
        }
    }
}
