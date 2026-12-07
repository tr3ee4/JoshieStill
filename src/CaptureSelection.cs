using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JoshieStill
{
    internal enum CaptureAction { Edit, Copy, Pin, Save }

    internal static class SizeHandles
    {
        internal static Point[] Points(Rectangle r)
        {
            int x = r.Left + r.Width / 2, y = r.Top + r.Height / 2;
            return new[] { r.Location, new Point(x, r.Top), new Point(r.Right, r.Top),
                new Point(r.Right, y), new Point(r.Right, r.Bottom), new Point(x, r.Bottom),
                new Point(r.Left, r.Bottom), new Point(r.Left, y) };
        }

        internal static int Hit(Rectangle r, Point point, int range)
        {
            Point[] points = Points(r);
            for (int i = 0; i < points.Length; i++)
                if (Math.Abs(point.X - points[i].X) <= range && Math.Abs(point.Y - points[i].Y) <= range) return i;
            return -1;
        }

        internal static Cursor CursorFor(int handle)
        {
            switch (handle)
            {
                case 0: case 4: return Cursors.SizeNWSE;
                case 2: case 6: return Cursors.SizeNESW;
                case 1: case 5: return Cursors.SizeNS;
                case 3: case 7: return Cursors.SizeWE;
                default: return Cursors.Cross;
            }
        }

        internal static Rectangle Resize(Rectangle r, int handle, Point point, Rectangle limit, Size min)
        {
            int l = r.Left, t = r.Top, right = r.Right, bottom = r.Bottom;
            if (handle == 0 || handle == 6 || handle == 7) l = Math.Min(right - min.Width, Math.Max(limit.Left, point.X));
            if (handle == 0 || handle == 1 || handle == 2) t = Math.Min(bottom - min.Height, Math.Max(limit.Top, point.Y));
            if (handle == 2 || handle == 3 || handle == 4) right = Math.Max(l + min.Width, Math.Min(limit.Right, point.X));
            if (handle == 4 || handle == 5 || handle == 6) bottom = Math.Max(t + min.Height, Math.Min(limit.Bottom, point.Y));
            return Rectangle.FromLTRB(l, t, right, bottom);
        }

        internal static void Draw(Graphics g, Rectangle r, float scale)
        {
            float d = Math.Max(4, 6 * scale);
            foreach (Point point in Points(r))
            {
                var rect = new RectangleF(point.X - d / 2, point.Y - d / 2, d, d);
                using (var border = new Pen(Theme.Accent, Math.Max(1F, scale)))
                {
                    g.FillEllipse(Brushes.White, rect);
                    g.DrawEllipse(border, rect);
                }
            }
        }
    }

    internal sealed class RegionSelector : Form
    {
        private readonly Bitmap desktop;
        private readonly Rectangle screenBounds;
        private readonly bool longMode;
        private readonly GlassCard bar;
        private readonly GlassButton[] choices;
        private Point start;
        private Rectangle before;
        private bool dragging, finalized;
        private int handle = -1;
        private int previousClick = Int32.MinValue;
        private Point clickPoint;
        internal Rectangle Selection { get; private set; }
        internal CaptureAction Action { get; private set; }

        internal RegionSelector(Bitmap desktop, Rectangle screenBounds, bool longMode)
        {
            this.desktop = desktop;
            this.screenBounds = screenBounds;
            this.longMode = longMode;
            TopMost = true;
            KeyPreview = true;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Bounds = screenBounds;
            Cursor = Cursors.Cross;
            bar = new GlassCard { Visible = false, Radius = 13 };
            choices = new[] {
                Look.Button(() => L.T("复制", "Copy"), delegate { Choose(CaptureAction.Copy); }, true),
                Look.Button(() => L.T("贴图", "Pin"), delegate { Choose(CaptureAction.Pin); }, false),
                Look.Button(() => L.T("保存", "Save"), delegate { Choose(CaptureAction.Save); }, false),
                Look.Button(() => L.T("编辑", "Edit"), delegate { Choose(CaptureAction.Edit); }, false),
                Look.Button(() => L.Cancel, delegate { DialogResult = DialogResult.Cancel; }, false) };
            bar.Controls.AddRange(choices);
            Controls.Add(bar);
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Bounds = screenBounds; Activate(); }

        private void Choose(CaptureAction action)
        {
            if (Selection.IsEmpty) return;
            Action = action;
            DialogResult = DialogResult.OK;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
            if (keyData == Keys.Enter && finalized && !bar.ContainsFocus) { Choose(CaptureAction.Edit); return true; }
            if (keyData == (Keys.Control | Keys.C) && finalized) { Choose(CaptureAction.Copy); return true; }
            if (keyData == Keys.C && !longMode)
            {
                try
                {
                    Point pixel = Clamp(PointToClient(Cursor.Position));
                    Color color = desktop.GetPixel(pixel.X, pixel.Y);
                    string hex = String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
                    Clipboard.SetDataObject(hex, true, 4, 65);
                    Toast.ShowAt(this, L.T("已复制 ", "Copied ") + hex);
                }
                catch (Exception error) { Look.Error(this, L.T("无法复制色值", "Could not copy the color"), error); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
            if (e.Button != MouseButtons.Left) return;
            int dpi = WindowMetrics.At(Cursor.Position);
            handle = finalized ? SizeHandles.Hit(Selection, e.Location, WindowMetrics.Scale(9, dpi)) : -1;
            // Keep the first click inside a completed selection so a second click can copy it.
            if (finalized && handle < 0 && Selection.Contains(e.Location))
            {
                int elapsed = unchecked(Environment.TickCount - previousClick);
                if (elapsed >= 0 && elapsed <= SystemInformation.DoubleClickTime &&
                    Math.Abs(clickPoint.X - e.X) <= SystemInformation.DoubleClickSize.Width &&
                    Math.Abs(clickPoint.Y - e.Y) <= SystemInformation.DoubleClickSize.Height)
                { Choose(CaptureAction.Copy); return; }
                previousClick = Environment.TickCount;
                clickPoint = e.Location;
                handle = 8; // Move the complete selection.
            }
            start = Clamp(e.Location);
            before = Selection;
            if (handle < 0) { Selection = Rectangle.Empty; finalized = false; }
            dragging = true;
            Capture = true;
            bar.Visible = false;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                if (handle == 8)
                {
                    var next = before;
                    next.Offset(e.X - start.X, e.Y - start.Y);
                    Selection = GlassPaint.Contain(next, ClientRectangle);
                }
                else if (handle >= 0) Selection = SizeHandles.Resize(before, handle, e.Location, ClientRectangle, new Size(3, 3));
                else Selection = Imaging.RectangleFrom(start, Clamp(e.Location), true);
            }
            else if (finalized)
            {
                int hit = SizeHandles.Hit(Selection, e.Location, WindowMetrics.Scale(9, WindowMetrics.At(Cursor.Position)));
                Cursor = hit >= 0 ? SizeHandles.CursorFor(hit) : Selection.Contains(e.Location) ? Cursors.SizeAll : Cursors.Cross;
            }
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !dragging) return;
            OnMouseMove(e);
            dragging = false;
            Capture = false;
            if (Selection.Width < (longMode ? 96 : 3) || Selection.Height < (longMode ? 120 : 3))
            {
                Selection = Rectangle.Empty;
                finalized = false;
            }
            else if (longMode) { Choose(CaptureAction.Edit); return; }
            else { finalized = true; PlaceBar(); }
            Invalidate();
        }

        private Point Clamp(Point point)
        {
            return new Point(Math.Max(0, Math.Min(desktop.Width - 1, point.X)), Math.Max(0, Math.Min(desktop.Height - 1, point.Y)));
        }

        private Rectangle Work()
        {
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            work.Offset(-screenBounds.Left, -screenBounds.Top);
            return work;
        }

        private void PlaceBar()
        {
            int dpi = WindowMetrics.At(Cursor.Position);
            int margin = WindowMetrics.Scale(8, dpi);
            int w = WindowMetrics.Scale(62, dpi), h = WindowMetrics.Scale(34, dpi), pad = WindowMetrics.Scale(5, dpi);
            int total = w * 5 + pad * 6;
            Rectangle work = Work();
            int y = Selection.Bottom + margin;
            if (y + h + pad * 2 > work.Bottom) y = Selection.Top - margin - h - pad * 2;
            if (y < work.Top) y = work.Bottom - h - pad * 2 - margin;
            bar.Bounds = GlassPaint.Contain(new Rectangle(Selection.Right - total, y, total, h + pad * 2), work);
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].AutoSize = false;
                choices[i].Font = Look.Font(12, dpi, true, false);
                choices[i].Bounds = new Rectangle(pad + i * (w + pad), pad, w, h);
            }
            bar.Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.DrawImageUnscaled(desktop, 0, 0);
            using (var shade = new SolidBrush(Color.FromArgb(97, 0, 0, 0))) graphics.FillRectangle(shade, e.ClipRectangle);
            Rectangle work = Work();
            int dpi = WindowMetrics.At(Cursor.Position);
            if (!Selection.IsEmpty)
            {
                graphics.DrawImage(desktop, Selection, Selection, GraphicsUnit.Pixel);
                using (var border = new Pen(Theme.Dark ? Color.White : Theme.Accent))
                    graphics.DrawRectangle(border, Selection.Left, Selection.Top, Selection.Width - 1, Selection.Height - 1);
                int top = Selection.Top - WindowMetrics.Scale(37, dpi);
                Caption(graphics, Selection.Width + " × " + Selection.Height + " px", Selection.Left, top, work, dpi, true);
                if (finalized) { GlassPaint.Quality(graphics); SizeHandles.Draw(graphics, Selection, dpi / 96F); }
            }
            else
            {
                int inset = WindowMetrics.Scale(20, dpi);
                string hint = longMode ? L.T("框选滚动内容  ·  Esc 取消", "Select scrolling content  ·  Esc to cancel") :
                    L.T("拖动框选  ·  C 复制指针色值  ·  Esc 取消", "Drag to select  ·  C copies the pointer color  ·  Esc cancels");
                Caption(graphics, hint, work.Left + inset, work.Top + inset, work, dpi, false);
            }
            if (!longMode && (!finalized || dragging || Selection.Contains(PointToClient(Cursor.Position))))
                DrawLoupe(graphics, work, dpi);
        }

        private void DrawLoupe(Graphics g, Rectangle work, int dpi)
        {
            Point pointer = Clamp(PointToClient(Cursor.Position));
            int size = WindowMetrics.Scale(107, dpi), gap = WindowMetrics.Scale(25, dpi);
            int x = pointer.X + size + gap <= work.Right ? pointer.X + gap : pointer.X - size - gap;
            int y = pointer.Y + size + gap <= work.Bottom ? pointer.Y + gap : pointer.Y - size - gap;
            Rectangle box = GlassPaint.Contain(new Rectangle(x, y, size, size), work);
            var source = new Rectangle(pointer.X - 8, pointer.Y - 8, 17, 17);
            Color color = desktop.GetPixel(pointer.X, pointer.Y);
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(box);
                var state = g.Save();
                g.SetClip(circle, CombineMode.Intersect);
                g.FillRectangle(Brushes.Black, box);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(desktop, box, source, GraphicsUnit.Pixel);
                int mark = Math.Max(3, size / 17);
                g.DrawRectangle(Pens.White, box.Left + (size - mark) / 2, box.Top + (size - mark) / 2, mark, mark);
                g.Restore(state);
                GlassPaint.Quality(g);
                using (var outline = new Pen(Theme.Text, Math.Max(1, dpi / 96F))) g.DrawPath(outline, circle);
            }
            Caption(g, String.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B), box.Left, box.Bottom - gap, work, dpi, true);
        }

        private static void Caption(Graphics graphics, string text, int x, int y, Rectangle work, int dpi, bool mono)
        {
            Font font = Look.Font(12, dpi, true, mono);
            int width = TextRenderer.MeasureText(graphics, text, font).Width + WindowMetrics.Scale(22, dpi);
            Rectangle bounds = GlassPaint.Contain(new Rectangle(x, y, width, WindowMetrics.Scale(29, dpi)), work);
            GlassPaint.Surface(graphics, bounds, WindowMetrics.Scale(11, dpi), dpi / 96F, true);
            TextRenderer.DrawText(graphics, text, font, bounds, Theme.Text, TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
