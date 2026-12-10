using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;

namespace JoshieStill
{
    internal static class PrivacyVision
    {
        private sealed class Finder
        {
            internal float X, Y, Module;
            internal int Hits = 1;
        }

        internal static List<Rectangle> Find(Bitmap bitmap, CancellationToken stop)
        {
            var result = new List<Rectangle>();
            Size size = bitmap.Size;
            var overview = new Luma(bitmap, new Rectangle(Point.Empty, size), 1300);
            result.AddRange(Avatars(overview, size));
            // Preserve enough detail to read small finder runs on a very long image.
            for (int y = 0; y < size.Height; y += 1360)
                for (int x = 0; x < size.Width; x += 1360)
                {
                    stop.ThrowIfCancellationRequested();
                    var area = new Rectangle(x, y, Math.Min(1550, size.Width - x), Math.Min(1550, size.Height - y));
                    var luma = new Luma(bitmap, area, 1550);
                    foreach (Rectangle box in Qr(luma, stop))
                    {
                        var mapped = Rectangle.FromLTRB(x + box.Left * area.Width / luma.Width, y + box.Top * area.Height / luma.Height,
                            x + box.Right * area.Width / luma.Width, y + box.Bottom * area.Height / luma.Height);
                        if (!result.Any(r => Similar(r, mapped))) result.Add(mapped);
                    }
                }
            return result;
        }

        private static bool Similar(Rectangle a, Rectangle b)
        {
            var intersection = Rectangle.Intersect(a, b);
            return intersection.Width * (double)intersection.Height >= Math.Min(a.Width * (double)a.Height, b.Width * (double)b.Height) * .5;
        }

        private static IEnumerable<Rectangle> Qr(Luma image, CancellationToken stop)
        {
            var points = new List<Finder>();
            int[] runs = new int[5];
            for (int y = 1; y < image.Height - 1; y++)
            {
                stop.ThrowIfCancellationRequested();
                Array.Clear(runs, 0, runs.Length);
                bool black = image.At(0, y) < 128;
                int width = 1;
                for (int x = 1; x <= image.Width; x++)
                {
                    bool next = x < image.Width && image.At(x, y) < 128;
                    if (next == black && x < image.Width) { width++; continue; }
                    Array.Copy(runs, 1, runs, 0, 4);
                    runs[4] = width;
                    if (black && Ratio(runs))
                    {
                        float center = x - runs[4] - runs[3] - runs[2] / 2F;
                        int radius = runs.Sum();
                        float vertical, vmodule;
                        if (Cross(image, (int)center, y, radius, out vertical, out vmodule))
                            Gather(points, center, vertical, (radius / 7F + vmodule) / 2F);
                    }
                    black = next; width = 1;
                }
            }
            foreach (Finder corner in points.Where(p => p.Hits >= 2))
                foreach (Finder along in points.Where(p => p != corner && p.Hits >= 2))
                    foreach (Finder down in points.Where(p => p != corner && p != along && p.Hits >= 2))
                    {
                        if (stop.IsCancellationRequested) stop.ThrowIfCancellationRequested();
                        float ax = along.X - corner.X, ay = along.Y - corner.Y, bx = down.X - corner.X, by = down.Y - corner.Y;
                        float a = (float)Math.Sqrt(ax * ax + ay * ay), b = (float)Math.Sqrt(bx * bx + by * by);
                        if (a < corner.Module * 10 || b < corner.Module * 10 || a / b < .79F || a / b > 1.27F) continue;
                        if (Math.Abs((ax * bx + ay * by) / (a * b)) > .2F || Math.Abs(along.Module - corner.Module) > corner.Module * .48F ||
                            Math.Abs(down.Module - corner.Module) > corner.Module * .48F) continue;
                        if (ax * by - ay * bx < 0) continue;
                        float fourthX = along.X + down.X - corner.X, fourthY = along.Y + down.Y - corner.Y;
                        float pad = 5.7F * corner.Module;
                        yield return Rectangle.Intersect(new Rectangle(0, 0, image.Width, image.Height),
                            Rectangle.FromLTRB((int)Math.Floor(Math.Min(Math.Min(corner.X, along.X), Math.Min(down.X, fourthX)) - pad),
                                (int)Math.Floor(Math.Min(Math.Min(corner.Y, along.Y), Math.Min(down.Y, fourthY)) - pad),
                                (int)Math.Ceiling(Math.Max(Math.Max(corner.X, along.X), Math.Max(down.X, fourthX)) + pad),
                                (int)Math.Ceiling(Math.Max(Math.Max(corner.Y, along.Y), Math.Max(down.Y, fourthY)) + pad)));
                    }
        }

        private static void Gather(List<Finder> found, float x, float y, float module)
        {
            foreach (Finder finder in found)
                if (Math.Abs(x - finder.X) < module * 1.7F && Math.Abs(y - finder.Y) < module * 1.7F)
                {
                    int count = ++finder.Hits;
                    finder.X += (x - finder.X) / count; finder.Y += (y - finder.Y) / count;
                    finder.Module += (module - finder.Module) / count;
                    return;
                }
            if (found.Count < 48) found.Add(new Finder { X = x, Y = y, Module = module });
        }

        private static bool Ratio(int[] runs)
        {
            float unit = runs.Sum() / 7F;
            return unit >= 1 && runs.All(x => x > 0) && Math.Abs(runs[0] - unit) <= .72F * unit &&
                Math.Abs(runs[1] - unit) <= .72F * unit && Math.Abs(runs[2] - 3 * unit) <= 1.05F * unit &&
                Math.Abs(runs[3] - unit) <= .72F * unit && Math.Abs(runs[4] - unit) <= .72F * unit;
        }

        private static bool Cross(Luma image, int x, int y, int limit, out float center, out float module)
        {
            center = module = 0;
            if (image.At(x, y) >= 128) return false;
            var runs = new int[5];
            int up = y, down = y + 1;
            for (int i = 2; i >= 0; i--)
                while (up >= 0 && runs[i] < limit && (image.At(x, up) < 128) == (i != 1)) { runs[i]++; up--; }
            int centralDown = 0;
            while (down < image.Height && centralDown < limit && image.At(x, down) < 128) { down++; centralDown++; }
            runs[2] += centralDown;
            for (int i = 3; i < 5; i++)
                while (down < image.Height && runs[i] < limit && (image.At(x, down) < 128) == (i == 4)) { runs[i]++; down++; }
            center = down - runs[4] - runs[3] - runs[2] / 2F;
            module = runs.Sum() / 7F;
            return Ratio(runs) && Math.Abs(runs.Sum() - limit) < limit * .45F;
        }

        private static IEnumerable<Rectangle> Avatars(Luma image, Size original)
        {
            for (int side = 0; side < 2; side++)
            {
                List<Rectangle> best = new List<Rectangle>();
                int step = Math.Max(2, image.Width / 180);
                for (int size = Math.Max(12, image.Width / 24); size <= image.Width / 7; size += Math.Max(3, image.Width / 100))
                {
                    for (int margin = 2; margin <= image.Width / 11; margin += step * 2)
                    {
                        int x = side == 0 ? margin : image.Width - margin - size;
                        if (x < 2 || x + size >= image.Width - 2) continue;
                        var matches = new List<Rectangle>();
                        for (int y = size + 2; y < image.Height - size - 2; y += step)
                        {
                            if (AvatarLike(image, x, y, size))
                            {
                                matches.Add(new Rectangle(x, y, size, size));
                                y += size - step;
                            }
                        }
                        if (matches.Count > best.Count) best = matches;
                    }
                }
                if (best.Count < 3 || best.Count > 32) continue;
                foreach (Rectangle r in best)
                    yield return Rectangle.FromLTRB(r.Left * original.Width / image.Width, r.Top * original.Height / image.Height,
                        (r.Right * original.Width + image.Width - 1) / image.Width,
                        (r.Bottom * original.Height + image.Height - 1) / image.Height);
            }
        }

        private static bool AvatarLike(Luma image, int x, int y, int size)
        {
            int top = 0, bottom = 0, left = 0, right = 0, contrast = 0, samples = 0, rangeMin = 255, rangeMax = 0;
            for (int k = size / 4; k < size * 3 / 4; k += 3)
            {
                top += Math.Abs(image.At(x + k, y + 2) - image.At(x + k, y - 2));
                bottom += Math.Abs(image.At(x + k, y + size - 2) - image.At(x + k, y + size + 1));
                left += Math.Abs(image.At(x + 2, y + k) - image.At(x - 2, y + k));
                right += Math.Abs(image.At(x + size - 2, y + k) - image.At(x + size + 1, y + k));
                int a = image.At(x + k, y + size / 2);
                int b = image.At(x + size / 2, y + k);
                rangeMin = Math.Min(rangeMin, Math.Min(a, b)); rangeMax = Math.Max(rangeMax, Math.Max(a, b));
                contrast += Math.Abs(a - b); samples++;
            }
            int edge = top + bottom + left + right;
            return samples > 0 && Math.Min(Math.Min(top, bottom), Math.Min(left, right)) >= 14 * samples &&
                edge / (4 * samples) >= 23 && (rangeMax - rangeMin > 22 || edge / (4 * samples) > 51) &&
                (contrast / samples > 7 || edge / (4 * samples) > 42);
        }
    }
}
