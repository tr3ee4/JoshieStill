using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class GlassSlider : Control
    {
        private int minimum = 1, maximum = 16, value = 4;
        internal event EventHandler Changed;

        internal GlassSlider()
        {
            Size = new Size(150, 30);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.Slider;
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        }

        internal int Value
        {
            get { return value; }
            set
            {
                int next = Math.Max(minimum, Math.Min(maximum, value));
                if (this.value == next) return;
                this.value = next;
                Invalidate();
                var handler = Changed;
                if (handler != null) handler(this, EventArgs.Empty);
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }

        internal void Configure(int min, int max, int initial)
        {
            minimum = min;
            maximum = max;
            Value = initial;
            Invalidate();
        }

        private float TrackSpan(float u) { return Math.Max(1F, Width - 58 * u); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int dpi = WindowMetrics.For(this);
            float u = dpi / 96F;
            using (var brush = new SolidBrush(Parent == null ? Theme.EditorGlass : Parent.BackColor))
                g.FillRectangle(brush, e.ClipRectangle);
            GlassPaint.Quality(g);
            float start = 9 * u, span = TrackSpan(u), y = Height * .5F;
            float end = start + span * (value - minimum) / Math.Max(1, maximum - minimum);
            GlassPaint.Fill(g, new RectangleF(start, y - 2 * u, span, 4 * u), 2 * u, Theme.EditorTrack);
            if (end - start > .1F)
                GlassPaint.Fill(g, new RectangleF(start, y - 2 * u, end - start, 4 * u), 2 * u, Theme.Accent);
            using (var shade = new SolidBrush(Color.FromArgb(42, Color.Black)))
            using (var edge = new Pen(Color.FromArgb(34, Color.Black), u))
            {
                g.FillEllipse(shade, end - 7.5F * u, y - 5.6F * u, 15 * u, 15 * u);
                var thumb = new RectangleF(end - 7 * u, y - 7 * u, 14 * u, 14 * u);
                g.FillEllipse(Brushes.White, thumb);
                g.DrawEllipse(edge, thumb);
                if (Focused && ShowFocusCues)
                    using (var focus = new Pen(Theme.Accent, u))
                    {
                        thumb.Inflate(2 * u, 2 * u);
                        g.DrawEllipse(focus, thumb);
                    }
            }
            TextRenderer.DrawText(g, value + " px", Look.Font(11, dpi, true, true),
                new Rectangle(Width - (int)(42 * u), 0, (int)(42 * u), Height), Theme.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void Adjust(int x)
        {
            float u = WindowMetrics.For(this) / 96F;
            Value = minimum + (int)Math.Round((x - 9 * u) * (maximum - minimum) / TrackSpan(u));
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); Capture = true; Adjust(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { if (Capture) Adjust(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Capture = false; }
        protected override bool IsInputKey(Keys key)
        {
            return key == Keys.Left || key == Keys.Right || key == Keys.Home || key == Keys.End || base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left: Value--; break;
                case Keys.Right: Value++; break;
                case Keys.Home: Value = minimum; break;
                case Keys.End: Value = maximum; break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new SliderAccess(this); }

        private sealed class SliderAccess : ControlAccessibleObject
        {
            private readonly GlassSlider slider;
            internal SliderAccess(GlassSlider slider) : base(slider) { this.slider = slider; }
            public override string Value
            {
                get { return slider.Value.ToString(); }
                set { int next; if (Int32.TryParse(value, out next)) slider.Value = next; }
            }
        }
    }

    internal static class EffectPaint
    {
        internal static bool Applies(Tool tool) { return tool == Tool.Mosaic || tool == Tool.Blur; }

        internal static Bitmap Prepare(Bitmap source, Tool tool, int intensity, CancellationToken token)
        {
            var effect = Imaging.Cut(source, new Rectangle(Point.Empty, source.Size));
            try
            {
                if (tool == Tool.Mosaic) Imaging.Mosaic(effect, new Rectangle(Point.Empty, effect.Size), intensity, token);
                else Imaging.Blur(effect, new Rectangle(Point.Empty, effect.Size), intensity, token);
                return effect;
            }
            catch { effect.Dispose(); throw; }
        }

        internal static Rectangle Bounds(Mark mark)
        {
            Rectangle bounds = mark.Area;
            if (mark.Points == null || mark.BrushRadius == 0) return bounds;
            int left = bounds.Left, top = bounds.Top, right = bounds.Right, bottom = bounds.Bottom;
            foreach (Point point in mark.Points)
            {
                left = Math.Min(left, point.X);
                top = Math.Min(top, point.Y);
                right = Math.Max(right, point.X + 1);
                bottom = Math.Max(bottom, point.Y + 1);
            }
            bounds = Rectangle.FromLTRB(left, top, right, bottom);
            bounds.Inflate(mark.BrushRadius + 1, mark.BrushRadius + 1);
            return bounds;
        }

        internal static void Clip(Graphics g, Mark mark)
        {
            if (mark.Points == null || mark.BrushRadius == 0)
            {
                g.SetClip(mark.Area, CombineMode.Intersect);
                return;
            }
            using (var mask = new GraphicsPath(FillMode.Winding))
            {
                float radius = mark.BrushRadius;
                Point[] points = mark.Points.ToArray();
                if (points.Length > 1)
                {
                    mask.AddLines(points);
                    using (var pen = new Pen(Color.Black, radius * 2) {
                        StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        mask.Widen(pen);
                }
                else mask.AddEllipse(points[0].X - radius, points[0].Y - radius, radius * 2, radius * 2);
                g.SetClip(mask, CombineMode.Intersect);
            }
        }

        internal static void Draw(Graphics g, Bitmap effect, Mark mark)
        {
            GraphicsState state = g.Save();
            try
            {
                Clip(g, mark);
                Rectangle pixels = Rectangle.Intersect(new Rectangle(Point.Empty, effect.Size), Rectangle.Ceiling(g.VisibleClipBounds));
                if (!pixels.IsEmpty) g.DrawImage(effect, pixels, pixels, GraphicsUnit.Pixel);
            }
            finally { g.Restore(state); }
        }
    }

    // Construct only the tiles touched by the mask. The dependency rectangle
    // covers whole mosaic blocks or the three blur radii on every edge.
    internal sealed class EffectCache : IDisposable
    {
        private const int TileSize = 128, TileLimit = 112;

        private sealed class Tile : IDisposable
        {
            internal Bitmap Image;
            internal Rectangle Samples, Dependency;
            public void Dispose() { Image.Dispose(); }
        }

        private readonly Dictionary<Point, LinkedListNode<KeyValuePair<Point, Tile>>> tiles =
            new Dictionary<Point, LinkedListNode<KeyValuePair<Point, Tile>>>();
        private readonly LinkedList<KeyValuePair<Point, Tile>> recent = new LinkedList<KeyValuePair<Point, Tile>>();
        private Bitmap source;
        private Tool tool;
        private int strength;

        internal void Use(Bitmap image, Tool next, int amount)
        {
            if (source == image && tool == next && strength == amount) return;
            Clear();
            source = image;
            tool = next;
            strength = amount;
        }

        internal void Draw(Graphics g, Bitmap image, Mark mark)
        {
            Use(image, mark.Tool, mark.Size);
            GraphicsState restore = g.Save();
            try
            {
                EffectPaint.Clip(g, mark);
                RectangleF clipBounds = g.VisibleClipBounds;
                var pixelClip = Rectangle.FromLTRB((int)Math.Floor(clipBounds.Left), (int)Math.Floor(clipBounds.Top),
                    (int)Math.Ceiling(clipBounds.Right), (int)Math.Ceiling(clipBounds.Bottom));
                var visible = Rectangle.Intersect(new Rectangle(Point.Empty, source.Size),
                    Rectangle.Intersect(EffectPaint.Bounds(mark), pixelClip));
                if (visible.Width <= 0 || visible.Height <= 0) return;
                for (int y = visible.Top / TileSize * TileSize; y < visible.Bottom; y += TileSize)
                    for (int x = visible.Left / TileSize * TileSize; x < visible.Right; x += TileSize)
                    {
                        var origin = new Point(x, y);
                        var core = Rectangle.Intersect(new Rectangle(origin, new Size(TileSize, TileSize)),
                            new Rectangle(Point.Empty, source.Size));
                        if (!g.IsVisible(core)) continue;
                        Tile tile = Get(origin, core);
                        GraphicsState clip = g.Save();
                        try
                        {
                            g.SetClip(core, CombineMode.Intersect);
                            g.DrawImage(tile.Image, tile.Samples, new Rectangle(Point.Empty, tile.Image.Size), GraphicsUnit.Pixel);
                        }
                        finally { g.Restore(clip); }
                    }
            }
            finally { g.Restore(restore); }
        }

        internal void Apply(Bitmap basis, Bitmap target, Mark mark)
        {
            Rectangle area = Rectangle.Intersect(EffectPaint.Bounds(mark), new Rectangle(Point.Empty, basis.Size));
            if (area.Width <= 0 || area.Height <= 0) return;
            // Read all needed source pixels before writing the patch back.
            using (var patch = Imaging.Cut(basis, area))
            {
                using (Graphics g = Graphics.FromImage(patch))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.TranslateTransform(-area.X, -area.Y);
                    Draw(g, basis, mark);
                }
                using (Graphics g = Graphics.FromImage(target))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(patch, area.Location);
                }
            }
            source = target;
            // The previous and next images are identical outside this patch.
            var node = recent.First;
            while (node != null)
            {
                var next = node.Next;
                if (node.Value.Value.Dependency.IntersectsWith(area)) Remove(node);
                node = next;
            }
        }

        private Tile Get(Point key, Rectangle core)
        {
            LinkedListNode<KeyValuePair<Point, Tile>> node;
            if (tiles.TryGetValue(key, out node))
            {
                recent.Remove(node);
                recent.AddFirst(node);
                return node.Value.Value;
            }
            Rectangle extent = new Rectangle(Point.Empty, source.Size);
            Rectangle samples = core;
            samples.Inflate(2, 2);
            samples.Intersect(extent);
            Rectangle dependency = samples;
            if (tool == Tool.Mosaic)
                dependency = Rectangle.FromLTRB(samples.Left / strength * strength, samples.Top / strength * strength,
                    (samples.Right + strength - 1) / strength * strength, (samples.Bottom + strength - 1) / strength * strength);
            else dependency.Inflate(3 * strength, 3 * strength);
            dependency.Intersect(extent);

            Tile result;
            using (Bitmap piece = Imaging.Cut(source, dependency))
            {
                Rectangle pieceBounds = new Rectangle(Point.Empty, piece.Size);
                if (tool == Tool.Mosaic) Imaging.Mosaic(piece, pieceBounds, strength);
                else Imaging.Blur(piece, pieceBounds, strength);
                var clip = samples;
                clip.Offset(-dependency.X, -dependency.Y);
                result = new Tile { Image = Imaging.Cut(piece, clip), Samples = samples, Dependency = dependency };
            }
            tiles.Add(key, recent.AddFirst(new KeyValuePair<Point, Tile>(key, result)));
            if (tiles.Count > TileLimit) Remove(recent.Last);
            return result;
        }

        private void Remove(LinkedListNode<KeyValuePair<Point, Tile>> node)
        {
            recent.Remove(node);
            tiles.Remove(node.Value.Key);
            node.Value.Value.Dispose();
        }

        private void Clear()
        {
            while (recent.First != null) Remove(recent.First);
        }

        internal void Reset() { Clear(); source = null; }
        public void Dispose() { Reset(); }
    }
}
