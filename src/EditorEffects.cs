using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class GlassSlider : Control
    {
        private int minimum = 1, maximum = 16, value = 4;
        internal event EventHandler Changed;

        internal GlassSlider()
        {
            Size = new Size(122, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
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
            minimum = min; maximum = max; Value = initial; Invalidate();
        }

        private int TrackWidth(float unit) { return Math.Max(2, Width - (int)(44 * unit)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int dpi = WindowMetrics.For(this);
            float u = dpi / 96F;
            using (var brush = new SolidBrush(Theme.Surface)) g.FillRectangle(brush, ClientRectangle);
            GlassPaint.Quality(g);
            var outline = new Rectangle(0, (int)(2 * u), Width, Height - (int)(4 * u));
            GlassPaint.Surface(g, outline, 9 * u, u, true);
            float start = 10 * u, track = TrackWidth(u), y = Height * .5F;
            float end = start + (track - 10 * u) * (value - minimum) / Math.Max(1, maximum - minimum);
            GlassPaint.Fill(g, new RectangleF(start, y - 2 * u, track - 10 * u, 4 * u), 2 * u, Theme.Hover);
            if (end > start) GlassPaint.Fill(g, new RectangleF(start, y - 2 * u, end - start, 4 * u), 2 * u, Theme.Accent);
            using (var brush = new SolidBrush(Theme.Text)) g.FillEllipse(brush, end - 5 * u, y - 5 * u, 10 * u, 10 * u);
            TextRenderer.DrawText(g, value.ToString(), Look.Font(11, dpi, true, true),
                new Rectangle(Width - (int)(37 * u), 0, (int)(31 * u), Height), Theme.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, outline);
        }

        private void Adjust(int x)
        {
            float u = WindowMetrics.For(this) / 96F;
            Value = minimum + (int)Math.Round((x - 10 * u) * (maximum - minimum) / Math.Max(1, TrackWidth(u) - 10 * u));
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
    }

    internal static class EffectPaint
    {
        internal static bool Applies(Tool tool) { return tool == Tool.Mosaic || tool == Tool.Blur; }

        internal static Bitmap Prepare(Bitmap source, Tool tool, int intensity, CancellationToken token)
        {
            var effect = Imaging.Cut(source, new Rectangle(Point.Empty, source.Size));
            try
            {
                Build(effect, tool, intensity, token);
                return effect;
            }
            catch { effect.Dispose(); throw; }
        }

        internal static void Build(Bitmap bitmap, Tool tool, int intensity, CancellationToken token)
        {
            var bounds = new Rectangle(Point.Empty, bitmap.Size);
            if (tool == Tool.Mosaic) Imaging.Mosaic(bitmap, bounds, intensity, token);
            else Imaging.Blur(bitmap, bounds, intensity, token);
        }

        internal static void Draw(Graphics g, Bitmap effect, Mark mark)
        {
            GraphicsState state = g.Save();
            try
            {
                if (mark.Points != null && mark.BrushRadius > 0)
                {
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
                else g.SetClip(mark.Area, CombineMode.Intersect);

                Rectangle pixels = Rectangle.Intersect(new Rectangle(Point.Empty, effect.Size), Rectangle.Ceiling(g.VisibleClipBounds));
                if (!pixels.IsEmpty) g.DrawImage(effect, pixels, pixels, GraphicsUnit.Pixel);
            }
            finally { g.Restore(state); }
        }
    }

    internal sealed class EffectCache : IDisposable
    {
        private readonly System.Windows.Forms.Timer pending = new System.Windows.Forms.Timer { Interval = 100 };
        private Func<Bitmap> current;
        private Tool tool;
        private int strength;
        private int revision;
        private bool working, disposed;
        private CancellationTokenSource active;
        internal Bitmap Image { get; private set; }
        internal event EventHandler Updated;
        internal event Action<Exception> Failed;

        internal EffectCache() { pending.Tick += delegate { pending.Stop(); Build(); }; }

        internal void Request(Func<Bitmap> source, Tool next, int amount)
        {
            current = source;
            tool = next;
            strength = amount;
            revision++;
            if (active != null) active.Cancel();
            Clear();
            pending.Stop();
            if (EffectPaint.Applies(tool)) pending.Start();
        }

        private async void Build()
        {
            if (disposed || working || current == null || !EffectPaint.Applies(tool)) return;
            int generation = revision;
            Tool target = tool;
            int amount = strength;
            working = true;
            var cancel = new CancellationTokenSource();
            active = cancel;
            Bitmap snapshot = null;
            try
            {
                Bitmap input = current();
                snapshot = Imaging.Cut(input, new Rectangle(Point.Empty, input.Size));
                await Task.Run(() => EffectPaint.Build(snapshot, target, amount, cancel.Token));
                if (disposed || cancel.IsCancellationRequested || generation != revision) return;
                Image = snapshot;
                snapshot = null;
                var notify = Updated;
                if (notify != null) notify(this, EventArgs.Empty);
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                if (!disposed && generation == revision)
                {
                    var notify = Failed;
                    if (notify != null) notify(error);
                }
            }
            finally
            {
                if (snapshot != null) snapshot.Dispose();
                active = null;
                cancel.Dispose();
                working = false;
                if (!disposed && generation != revision && EffectPaint.Applies(tool)) pending.Start();
            }
        }

        private void Clear()
        {
            if (Image == null) return;
            Image.Dispose();
            Image = null;
            var notify = Updated;
            if (notify != null) notify(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            disposed = true;
            pending.Dispose();
            if (active != null) active.Cancel();
            Clear();
        }
    }
}
