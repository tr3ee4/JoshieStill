using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class StitchPreview : Control
    {
        private readonly IList<Bitmap> images;
        private readonly Action<int, int> changed;
        private StitchPlan plan;
        private int dragging = -1, initial;
        private Point pointer, start, pan;
        private float zoom = 1, dragScale;
        private bool moving;
        internal bool SeamsVisible = true;
        internal StitchPreview(IList<Bitmap> images, Action<int, int> changed)
        {
            this.images = images; this.changed = changed;
            TabStop = true;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Look.Bind(this, () => AccessibleName = L.T("拼接预览，滚轮缩放，拖动接缝圆点微调。", "Stitch preview. Scroll to zoom, drag a seam handle to adjust."));
        }

        internal void Set(StitchPlan value, bool reset = true)
        {
            plan = value;
            if (reset) { zoom = 1; pan = Point.Empty; }
            Invalidate();
        }

        private float Scale()
        {
            return zoom * Math.Max(.005F, Math.Min((Width - 30F) / plan.Size.Width, (Height - 30F) / plan.Size.Height));
        }

        private PointF Origin(float z) { return new PointF((Width - plan.Size.Width * z) / 2 + pan.X, (Height - plan.Size.Height * z) / 2 + pan.Y); }

        private PointF SeamPoint(int i, PointF origin, float z)
        {
            Rectangle seam = plan.Visible[i];
            return plan.Horizontal ? new PointF(origin.X + seam.Left * z, origin.Y + seam.Top * z) :
                new PointF(origin.X + seam.Right * z, origin.Y + seam.Top * z);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var paper = new SolidBrush(Theme.Canvas)) g.FillRectangle(paper, ClientRectangle);
            if (plan == null)
            {
                TextRenderer.DrawText(g, L.T("拖入图像以预览拼接", "Drop images to preview a stitch"), Font, ClientRectangle,
                    Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            float z = Scale(), unit = WindowMetrics.For(this) / 96F;
            PointF origin = Origin(z);
            var state = g.Save();
            g.TranslateTransform(origin.X, origin.Y); g.ScaleTransform(z, z);
            g.FillRectangle(Brushes.White, new Rectangle(Point.Empty, plan.Size));
            plan.Draw(g, images);
            if (dragging > 0)
            {
                Rectangle view = plan.Visible[dragging];
                Rectangle full = plan.Full[dragging];
                var ghost = plan.Horizontal ? new Rectangle(view.Left - 32, full.Top, 64, full.Height) :
                    new Rectangle(full.Left, view.Top - 32, full.Width, 64);
                const float alpha = .46F;
                var matrix = new ColorMatrix { Matrix33 = alpha };
                var overlay = g.Save();
                g.SetClip(ghost, CombineMode.Intersect);
                using (var tint = new ImageAttributes())
                {
                    tint.SetColorMatrix(matrix);
                    Rectangle r = plan.Source[dragging];
                    g.DrawImage(images[dragging], full, r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel, tint);
                }
                g.Restore(overlay);
            }
            g.Restore(state);
            GlassPaint.Quality(g);
            for (int i = 1; SeamsVisible && i < plan.Visible.Length; i++)
            {
                PointF p = SeamPoint(i, origin, z);
                bool focused = i == dragging;
                using (var line = new Pen(Color.FromArgb(focused ? 230 : 110, Theme.Accent), unit) { DashStyle = DashStyle.Dash })
                    if (plan.Horizontal) g.DrawLine(line, p.X, p.Y, p.X, p.Y + plan.Visible[i].Height * z);
                    else g.DrawLine(line, p.X - plan.Visible[i].Width * z, p.Y, p.X, p.Y);
                using (var dot = new SolidBrush(plan.LowConfidence[i] ? Color.FromArgb(244, 170, 57) : Theme.Accent))
                    g.FillEllipse(dot, p.X - 6 * unit, p.Y - 6 * unit, 12 * unit, 12 * unit);
                SecondarySymbols.Draw(g, "Seam", new RectangleF(p.X - 5 * unit, p.Y - 5 * unit, 10 * unit, 10 * unit), Color.White);
            }
            if (dragging > 0)
            {
                Rectangle label = GlassPaint.Contain(new Rectangle(pointer.X + 12, pointer.Y + 12, 100, 25), ClientRectangle);
                GlassPaint.Fill(g, label, 8 * unit, Theme.EditorGlass);
                TextRenderer.DrawText(g, plan.Overlaps[dragging] + " px", Font, label, Theme.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private int Hit(Point location)
        {
            if (plan == null || !SeamsVisible) return -1;
            float z = Scale(), threshold = 13 * WindowMetrics.For(this) / 96F;
            PointF origin = Origin(z);
            int chosen = -1;
            float best = threshold * threshold;
            for (int i = 1; i < plan.Visible.Length; i++)
            {
                PointF handle = SeamPoint(i, origin, z);
                float dx = location.X - handle.X, dy = location.Y - handle.Y, distance = dx * dx + dy * dy;
                if (distance < best) { best = distance; chosen = i; }
            }
            return chosen;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (plan == null) return;
            Focus();
            if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Right)
            { moving = true; Capture = true; start = e.Location; return; }
            if (e.Button != MouseButtons.Left) return;
            int i = Hit(e.Location);
            if (i < 0) return;
            dragging = i; start = pointer = e.Location; dragScale = Scale(); initial = plan.Overlaps[i]; Capture = true; Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = moving ? Cursors.SizeAll : dragging > 0 || Hit(e.Location) > 0 ?
                plan.Horizontal ? Cursors.SizeWE : Cursors.SizeNS : Cursors.Default;
            if (moving)
            {
                pan.Offset(e.X - start.X, e.Y - start.Y); start = e.Location;
                Invalidate(); return;
            }
            if (dragging < 1) return;
            pointer = e.Location;
            int amount = (int)Math.Round((plan.Horizontal ? e.X - start.X : e.Y - start.Y) / dragScale);
            int next = initial - amount;
            if (plan.Overlaps[dragging] != next) changed(dragging, next);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            moving = false; dragging = -1; Capture = false; Invalidate();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) { moving = false; dragging = -1; Invalidate(); }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (plan == null || dragging > 0) return;
            float old = Scale(); PointF before = Origin(old);
            zoom = Math.Max(1, Math.Min(14, zoom * (float)Math.Pow(1.22, e.Delta / 120.0)));
            float next = Scale(); PointF after = Origin(next);
            pan.Offset((int)Math.Round(e.X - after.X - (e.X - before.X) / old * next),
                (int)Math.Round(e.Y - after.Y - (e.Y - before.Y) / old * next));
            Invalidate();
        }
    }
}
