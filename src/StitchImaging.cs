using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading;

namespace JoshieStill
{
    internal sealed class Luma
    {
        internal readonly int Width, Height;
        internal readonly byte[] Pixels;
        internal unsafe Luma(Bitmap bitmap, Rectangle area, int longest)
        {
            float scale = Math.Min(1F, longest / (float)Math.Max(area.Width, area.Height));
            Width = Math.Max(1, (int)Math.Round(area.Width * scale));
            Height = Math.Max(1, (int)Math.Round(area.Height * scale));
            Pixels = new byte[Width * Height];
            using (var small = new Bitmap(Width, Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(bitmap, new Rectangle(0, 0, Width, Height), area, GraphicsUnit.Pixel);
                }
                var bounds = new Rectangle(0, 0, Width, Height);
                BitmapData data = small.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                try
                {
                    for (int y = 0; y < Height; y++)
                    {
                        byte* pixel = (byte*)data.Scan0 + y * data.Stride;
                        for (int x = 0; x < Width; x++, pixel += 4)
                            Pixels[y * Width + x] = (byte)((19 * pixel[0] + 183 * pixel[1] + 54 * pixel[2]) >> 8);
                    }
                }
                finally { small.UnlockBits(data); }
            }
        }
        internal int At(int x, int y) { return Pixels[y * Width + x]; }
    }

    internal static class DeviceChromeDetector
    {
        internal static Rectangle[] Find(IList<Bitmap> source)
        {
            var images = source.Select(b => new Luma(b, new Rectangle(Point.Empty, b.Size), 640)).ToArray();
            var top = new int[images.Length];
            var bottom = new int[images.Length];
            for (int i = 0; i < images.Length; i++)
            {
                Luma frame = images[i];
                for (int k = 0; k < images.Length; k++)
                {
                    if (k == i || frame.Width != images[k].Width || frame.Height != images[k].Height ||
                        !CenterChanged(frame, images[k])) continue;
                    top[i] = Math.Max(top[i], StaticEdge(frame, images[k], false));
                    bottom[i] = Math.Max(bottom[i], StaticEdge(frame, images[k], true));
                }
                if (source[i].Height >= source[i].Width * 1.75 && frame.Width >= 36 ||
                    images.Length == 1 && source[i].Width > source[i].Height && frame.Width >= 180)
                {
                    top[i] = Math.Max(top[i], PhoneEdge(frame, false));
                    bottom[i] = Math.Max(bottom[i], PhoneEdge(frame, true));
                }
            }
            var bounds = new Rectangle[images.Length];
            for (int i = 0; i < bounds.Length; i++)
            {
                Bitmap frame = source[i];
                int head = (int)Math.Round(top[i] * frame.Height / (double)images[i].Height);
                int foot = (int)Math.Round(bottom[i] * frame.Height / (double)images[i].Height);
                bounds[i] = new Rectangle(0, head, frame.Width, Math.Max(1, frame.Height - head - foot));
            }
            return bounds;
        }

        private static bool CenterChanged(Luma a, Luma b)
        {
            double sum = 0;
            int count = 0;
            for (int y = a.Height / 4; y < a.Height * 3 / 4; y += 3)
                for (int x = a.Width / 7; x < a.Width * 6 / 7; x += 3)
                { sum += Math.Abs(a.At(x, y) - b.At(x, y)); count++; }
            return count > 0 && sum / count >= 4.5;
        }

        private static int StaticEdge(Luma a, Luma b, bool reverse)
        {
            int count = 0, stable = 0;
            int limit = Math.Min(a.Height / 6, 120);
            for (; count < limit; count++)
            {
                int y = reverse ? a.Height - count - 1 : count;
                int equal = 0, samples = 0;
                for (int x = a.Width / 24; x < a.Width - a.Width / 24; x += 2)
                {
                    if (Math.Abs(a.At(x, y) - b.At(x, y)) < 9) equal++;
                    samples++;
                }
                if (samples == 0 || equal * 100 < samples * 92) break;
                stable++;
            }
            return stable >= Math.Max(4, a.Height / 120) ? stable : 0;
        }

        private static int PhoneEdge(Luma f, bool reverse)
        {

            int baseline = Math.Min(3, Math.Max(0, f.Height - 1));
            int reference = Median(f, reverse ? f.Height - 1 - baseline : baseline);
            int extent = Math.Min(f.Height / 13, f.Width / 5), density = 0, quiet = 0, lastInk = 0, candidate = 0;
            for (int j = Math.Min(2, baseline); j < extent; j++)
            {
                int y = reverse ? f.Height - 1 - j : j, off = 0;
                for (int x = 0; x < f.Width; x++)
                    if (Math.Abs(f.At(x, y) - reference) > 29) off++;
                if (off > f.Width * .36)
                {
                    return candidate > 0 && j - candidate > extent / 2 ? candidate :
                        DenseEnough(density, lastInk, f.Height) ? j : candidate;
                }
                if (off >= Math.Max(2, f.Width / 28)) { density++; lastInk = j + 1; quiet = 0; }
                else quiet++;

                if (candidate == 0 && DenseEnough(density, lastInk, f.Height) && quiet >= Math.Max(3, f.Height / 145))
                    candidate = Math.Min(extent, lastInk + Math.Max(2, f.Height / 200));
            }
            return candidate;
        }

        private static bool DenseEnough(int rows, int end, int height)
        {
            return rows >= 2 && end >= 4 && end < height / 12;
        }

        private static int Median(Luma f, int row)
        {
            int[] sample = new int[17];
            for (int i = 0; i < sample.Length; i++) sample[i] = f.At((2 * i + 1) * f.Width / 34, row);
            Array.Sort(sample);
            return sample[8];
        }
    }

    internal enum StitchMode { Vertical, Horizontal, Stack, Subtitles }

    internal sealed class StitchPlan
    {
        internal readonly Rectangle[] Source, Chrome, Full, Visible;
        internal readonly int[] Overlaps;
        internal readonly bool[] LowConfidence;
        internal readonly bool Horizontal, Rounded;
        internal readonly Size Size;

        internal StitchPlan(Rectangle[] source, Rectangle[] chrome, Rectangle[] full, Rectangle[] visible, int[] seams,
            bool[] lowConfidence, bool horizontal, bool rounded, Size size)
        {
            Source = source; Chrome = chrome; Full = full; Visible = visible; Overlaps = seams;
            LowConfidence = lowConfidence; Horizontal = horizontal; Rounded = rounded; Size = size;
        }

        internal void Draw(Graphics g, IList<Bitmap> files)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            for (int i = 0; i < Full.Length; i++)
            {
                if (!g.IsVisible(Visible[i])) continue;
                GraphicsState restore = g.Save();
                try
                {
                    g.SetClip(Visible[i], CombineMode.Intersect);
                    if (Rounded)
                        using (var path = GlassPaint.Round(Full[i], 12)) g.SetClip(path, CombineMode.Intersect);
                    using (var edge = new ImageAttributes())
                    {
                        edge.SetWrapMode(WrapMode.TileFlipXY);
                        Rectangle r = Source[i];
                        g.DrawImage(files[i], Full[i], r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel, edge);
                    }
                }
                finally { g.Restore(restore); }
            }
        }

        internal Bitmap Render(IList<Bitmap> files)
        {
            Bitmap bitmap = Imaging.Blank(Size.Width, Size.Height);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap)) { g.Clear(Color.White); Draw(g, files); }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }
    }

    internal static class StitchPlanner
    {
        internal static StitchPlan Create(IList<Bitmap> files, StitchMode mode, bool sideBySide, bool trim,
            bool keepEnds, int spacing, bool rounded, int?[] overrides, CancellationToken cancel,
            StitchPlan alignment = null)
        {
            if (files.Count == 0) return null;
            bool horizontal = mode == StitchMode.Horizontal || mode == StitchMode.Stack && sideBySide;
            var original = files.Select(b => new Rectangle(Point.Empty, b.Size)).ToArray();

            var source = (Rectangle[])original.Clone();
            Rectangle[] trimmed = alignment == null ? DeviceChromeDetector.Find(files) : alignment.Chrome;
            if (trim)
            {
                for (int i = 0; i < source.Length; i++)
                {
                    int top = keepEnds && i == 0 ? 0 : trimmed[i].Top;
                    int end = keepEnds && i == source.Length - 1 ? source[i].Bottom : trimmed[i].Bottom;
                    source[i] = Rectangle.FromLTRB(0, top, source[i].Right, end);
                }
            }
            if (mode == StitchMode.Subtitles)
                for (int i = 1; i < source.Length; i++)
                {
                    Rectangle r = source[i];
                    if (overrides == null || !overrides[i].HasValue)
                        source[i] = alignment == null ? Subtitle(files[i], r) : alignment.Source[i];
                    else
                        source[i] = Rectangle.FromLTRB(r.Left, Math.Max(r.Top, r.Bottom - Math.Max(1, overrides[i].Value)), r.Right, r.Bottom);
                }
            int cross = source.Min(r => horizontal ? r.Height : r.Width);
            int margin = rounded ? 12 : 0;
            int cursor = margin;
            var output = new Rectangle[files.Count];
            var visible = new Rectangle[files.Count];
            var seams = new int[files.Count];
            var low = new bool[files.Count];
            float previousScale = 1;
            for (int i = 0; i < files.Count; i++)
            {
                cancel.ThrowIfCancellationRequested();
                Rectangle r = source[i];
                float unit = cross / (float)(horizontal ? r.Height : r.Width);
                int axis = Math.Max(1, (int)Math.Round((horizontal ? r.Width : r.Height) * unit));
                int overlap = 0;
                if (i > 0 && (mode == StitchMode.Vertical || mode == StitchMode.Horizontal))
                {
                    if (overrides != null && overrides[i].HasValue) overlap = overrides[i].Value;
                    else if (alignment != null) { overlap = alignment.Overlaps[i]; low[i] = alignment.LowConfidence[i]; }
                    else
                    {
                        Rectangle priorMatch = trimmed[i - 1], nextMatch = trimmed[i];
                        overlap = Overlap(files[i - 1], priorMatch, files[i], nextMatch, horizontal, previousScale,
                            unit, cancel, out low[i]);
                        if (!horizontal && overlap > 0)
                            overlap += (int)Math.Round((source[i - 1].Bottom - priorMatch.Bottom) * previousScale +
                                (nextMatch.Top - r.Top) * unit);
                    }
                }
                else if (i > 0 && mode == StitchMode.Stack)
                    overlap = overrides != null && overrides[i].HasValue ? overrides[i].Value : -spacing;
                if (i > 0 && mode != StitchMode.Subtitles)
                {
                    int previous = horizontal ? output[i - 1].Width : output[i - 1].Height;
                    overlap = Math.Max(-256, Math.Min(Math.Min(previous, axis) - 1, overlap));
                }
                if (overlap < 0) cursor -= overlap;
                int clipped = Math.Max(0, overlap);
                output[i] = horizontal ? new Rectangle(cursor - clipped, margin, axis, cross) :
                    new Rectangle(margin, cursor - clipped, cross, axis);
                visible[i] = horizontal ? new Rectangle(cursor, margin, axis - clipped, cross) :
                    new Rectangle(margin, cursor, cross, axis - clipped);
                cursor += axis - clipped;
                seams[i] = mode == StitchMode.Subtitles ? r.Height : overlap;
                previousScale = unit;
                if (!Imaging.Fits(horizontal ? cursor + margin : cross + margin * 2,
                    horizontal ? cross + margin * 2 : cursor + margin))
                    throw new InvalidOperationException(L.T("拼接超过图像尺寸预算。", "The stitch exceeds the image size limit."));
            }
            var size = horizontal ? new Size(cursor + margin, cross + margin * 2) : new Size(cross + margin * 2, cursor + margin);
            return new StitchPlan(source, trimmed, output, visible, seams, low, horizontal, rounded, size);
        }

        private static Rectangle Subtitle(Bitmap image, Rectangle content)
        {
            var scan = new Luma(image, content, 520);
            int end = scan.Height - 1, start = scan.Height, last = -200;
            int limit = (int)(scan.Height * .62);
            for (int y = end - 1; y >= limit && y > 0; y--)
            {
                int contrast = 0, white = 0;
                for (int x = scan.Width / 9 + 1; x < scan.Width * 8 / 9 && x < scan.Width - 1; x++)
                {
                    int p = scan.At(x, y);
                    if (p > 182) white++;
                    if (p > 185 && Math.Min(scan.At(x - 1, y), scan.At(x + 1, y)) < p - 60) contrast++;
                }
                if (contrast < Math.Max(2, scan.Width / 85) || white > scan.Width / 2) continue;
                if (start != scan.Height && start - y > scan.Height / 13) break;
                start = y;
                if (last < 0) last = y;
            }
            int cut = start == scan.Height ? (int)(content.Height * .84) :
                Math.Max(content.Height * 58 / 100, (start - Math.Max(3, (last - start) / 3)) * content.Height / scan.Height);
            return Rectangle.FromLTRB(content.Left, content.Top + cut, content.Right, content.Bottom);
        }

        private static int Overlap(Bitmap left, Rectangle a, Bitmap right, Rectangle b, bool horizontal,
            float scaleA, float scaleB, CancellationToken stop, out bool weak)
        {
            int cross = Math.Min((int)((horizontal ? a.Height : a.Width) * scaleA),
                (int)((horizontal ? b.Height : b.Width) * scaleB));
            double stretch = Math.Max((horizontal ? a.Width : a.Height) / (double)(horizontal ? a.Height : a.Width),
                (horizontal ? b.Width : b.Height) / (double)(horizontal ? b.Height : b.Width));
            int n = Math.Max(8, Math.Min(Math.Min(248, Math.Max(12, cross)), (int)(1660 / Math.Max(1, stretch))));
            var x = new EdgeMap(left, a, horizontal, n);
            var y = new EdgeMap(right, b, horizontal, n);
            IgnoreStationary(x, y);
            int max = Math.Min(x.Axis, y.Axis) - 2;
            int min = Math.Max(8, Math.Min(x.Axis, y.Axis) / 24);
            int best = 0;
            double score = Double.MinValue, runner = -1;
            var coarse = new List<Tuple<int, double>>();
            for (int p = min; p <= max; p += 4)
            {
                stop.ThrowIfCancellationRequested();
                coarse.Add(Tuple.Create(p, Correlation(x, y, p, 48, 4)));
            }
            var candidates = new HashSet<int>();
            foreach (var pair in coarse.OrderByDescending(p => p.Item2).Take(9))
                for (int i = Math.Max(min, pair.Item1 - 5); i <= Math.Min(max, pair.Item1 + 5); i++) candidates.Add(i);
            // The second scale samples farther apart to tolerate compression and rescaling.
            // A lightweight parity sweep covers sparse exact edges missed by coarse sampling.
            for (int i = min; i <= max; i++)
            {
                stop.ThrowIfCancellationRequested();
                double s = Correlation(x, y, i, candidates.Contains(i) ? 104 : 36, candidates.Contains(i) ? 2 : 5);
                if (s <= score) { if (Math.Abs(i - best) > 4) runner = Math.Max(runner, s); continue; }
                if (Math.Abs(i - best) > 4) runner = Math.Max(runner, score);
                best = i; score = s;
            }

            weak = score < .62 || score - runner < .035 && score < .985;
            // An ambiguous textured match is still useful as a reviewable starting point.
            if (score < .56) return 0;
            int guess = (int)Math.Round(best * ((horizontal ? b.Width : b.Height) * scaleB) / y.Axis);
            return Refine(left, a, right, b, horizontal, scaleA, scaleB, guess, n, cross, stop);
        }

        private static int Refine(Bitmap left, Rectangle ar, Bitmap right, Rectangle br, bool horizontal,
            float scaleA, float scaleB, int guess, int samples, int across, CancellationToken stop)
        {
            int aLength = (int)Math.Round((horizontal ? ar.Width : ar.Height) * scaleA);
            int bLength = (int)Math.Round((horizontal ? br.Width : br.Height) * scaleB);
            int tolerance = Math.Max(2, Math.Min(22, across / Math.Max(1, samples) * 2 + 2));
            var a = new Luma(left, ar, 3900);
            var b = new Luma(right, br, 3900);
            double best = -2;
            int selected = guess;
            int from = Math.Max(6, guess - tolerance), to = Math.Min(Math.Min(aLength, bLength) - 1, guess + tolerance);
            for (int o = from; o <= to; o++)
            {
                stop.ThrowIfCancellationRequested();
                double xx = 0, yy = 0, xy = 0, sx = 0, sy = 0;
                int count = 0;
                for (int j = 1; j < 46; j++)
                {
                    int y = j * (o - 2) / 46 + 1;
                    double ai = (aLength - o + y + .5) / aLength, bi = (y + .5) / bLength;
                    for (int k = 4; k <= 42; k++)
                    {
                        double cross = (k + .5) / 46;
                        double p = Sample(a, ai, cross, horizontal), q = Sample(b, bi, cross, horizontal);
                        sx += p; sy += q; xx += p * p; yy += q * q; xy += p * q; count++;
                    }
                }
                double aa = xx - sx * sx / count, bb = yy - sy * sy / count;
                if (aa < 1 || bb < 1) continue;
                double score = (xy - sx * sy / count) / Math.Sqrt(aa * bb) - Math.Abs(o - guess) * .0002;
                if (score > best) { best = score; selected = o; }
            }
            return selected;
        }

        private static int Sample(Luma image, double axis, double cross, bool horizontal)
        {
            int x = Math.Min(image.Width - 1, (int)((horizontal ? axis : cross) * image.Width));
            int y = Math.Min(image.Height - 1, (int)((horizontal ? cross : axis) * image.Height));
            return image.At(x, y);
        }

        private static double Correlation(EdgeMap a, EdgeMap b, int overlap, int rows, int lateral)
        {
            double sa = 0, sb = 0, aa = 0, bb = 0, ab = 0;
            int start = Math.Max(2, a.Cross / 12), end = a.Cross - start;
            int step = Math.Max(1, overlap / rows), count = 0;
            for (int y = 1; y < overlap - 1; y += step)
                for (int x = start; x < end; x += lateral)
                {
                    int ia = (a.Axis - overlap + y) * a.Cross + x, ib = y * b.Cross + x;
                    if (a.Static[ia] || b.Static[ib]) continue;
                    int p = a.Gradient[ia], q = b.Gradient[ib];
                    if (p == 0 && q == 0) continue;
                    sa += p; sb += q; aa += p * p; bb += q * q; ab += p * q; count++;
                }
            if (count < 32) return -1;
            double da = aa - sa * sa / count, db = bb - sb * sb / count;
            return da < count * 6 || db < count * 6 ? -1 : (ab - sa * sb / count) / Math.Sqrt(da * db);
        }

        private static void IgnoreStationary(EdgeMap a, EdgeMap b)
        {
            int axis = Math.Min(a.Axis, b.Axis);
            const int cell = 16;
            for (int y = 0; y + cell <= axis; y += cell)
                for (int x = 0; x + cell <= a.Cross; x += cell)
                {
                    int differing = 0, strong = 0;
                    for (int j = y; j < y + cell; j++)
                        for (int k = x; k < x + cell; k++)
                        {
                            int i = j * a.Cross + k;
                            int p = a.Gradient[i], q = b.Gradient[i];
                            if (Math.Abs(p) > 18 || Math.Abs(q) > 18) strong++;
                            if (Math.Abs(p - q) > 9) differing++;
                        }
                    // Empty cells are not obscurations; do not mask uniform document whitespace.
                    if (strong < 12 || differing > 3) continue;
                    for (int j = y; j < y + cell; j++)
                        for (int k = x; k < x + cell; k++)
                        {
                            int i = j * a.Cross + k;
                            a.Static[i] = b.Static[i] = true;
                        }
                }
        }

        private sealed class EdgeMap
        {
            internal readonly int Cross, Axis;
            internal readonly short[] Gradient;
            internal readonly bool[] Static;
            internal EdgeMap(Bitmap image, Rectangle r, bool horizontal, int across)
            {
                Cross = across;
                Axis = Math.Max(1, Math.Min(1700, (int)Math.Round(across *
                    (horizontal ? r.Width / (double)r.Height : r.Height / (double)r.Width))));
                using (var normalized = Imaging.Blank(horizontal ? Axis : Cross, horizontal ? Cross : Axis))
                {
                    using (var g = Graphics.FromImage(normalized))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        g.DrawImage(image, new Rectangle(Point.Empty, normalized.Size), r, GraphicsUnit.Pixel);
                    }
                    var luma = new Luma(normalized, new Rectangle(Point.Empty, normalized.Size), 1700);
                    Gradient = new short[Cross * Axis];
                    Static = new bool[Gradient.Length];
                    for (int y = 1; y < Axis - 1; y++)
                        for (int x = 0; x < Cross; x++)
                            Gradient[y * Cross + x] = (short)(horizontal ?
                                luma.At(y + 1, x) - luma.At(y - 1, x) : luma.At(x, y + 1) - luma.At(x, y - 1));
                }
            }
        }
    }
}
