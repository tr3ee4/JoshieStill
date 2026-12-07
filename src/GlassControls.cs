using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JoshieStill
{
    internal class BufferedRow : FlowLayoutPanel { internal BufferedRow() { DoubleBuffered = true; } }
    internal class BufferedTable : TableLayoutPanel { internal BufferedTable() { DoubleBuffered = true; } }
    internal class BufferedPanel : Panel { internal BufferedPanel() { DoubleBuffered = true; } }

    internal class GlassWindow : Form
    {
        private readonly Motion entrance = new Motion();
        private Point finalPosition;
        private bool entering;
        private bool native, dragging;
        private int dpi = 96;
        private readonly float radius;
        protected virtual bool Reveal { get { return true; } }
        protected virtual bool DragAnywhere { get { return false; } }
        protected int Dpi { get { return dpi; } }

        internal GlassWindow(float radius = 16F)
        {
            this.radius = radius;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Look.Bind(this, RefreshAppearance);
        }

        protected int S(int logical) { return WindowMetrics.Scale(logical, dpi); }

        protected void Place(Control child, int x, int y, int w, int h)
        {
            child.AutoSize = false;
            child.Bounds = new Rectangle(S(x), S(y), S(w), S(h));
        }

        protected void OpenAt(Size logical, Rectangle work, Point? topLeft)
        {
            int current = WindowMetrics.At(topLeft ?? new Point(work.Left + work.Width / 2, work.Top + work.Height / 2));
            Size pixels = new Size(WindowMetrics.Scale(logical.Width, current), WindowMetrics.Scale(logical.Height, current));
            var location = topLeft ?? new Point(work.Left + (work.Width - pixels.Width) / 2, work.Top + (work.Height - pixels.Height) / 2);
            Bounds = GlassPaint.Contain(new Rectangle(location, pixels), work);
        }

        protected override void OnHandleCreated(EventArgs args)
        {
            base.OnHandleCreated(args);
            dpi = WindowMetrics.For(this);
            RefreshAppearance();
            MeasureLayout();
            UpdateRegion();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (IsHandleCreated) UpdateRegion();
        }

        protected virtual void MeasureLayout() { }

        private void UpdateRegion()
        {
            // A region is needed for corners on Windows 10. On Windows 11 a region
            // prevents DWM from applying its native rounded corners and shadow.
            if (GlassBackdrop.Build >= 22000 || ClientSize.Width < 1 || ClientSize.Height < 1) return;
            using (var path = GlassPaint.Round(ClientRectangle, radius * dpi / 96F))
            {
                Region previous = Region;
                Region = new Region(path);
                if (previous != null) previous.Dispose();
            }
        }

        private void RefreshAppearance()
        {
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            native = IsHandleCreated && GlassBackdrop.Apply(Handle, !dragging && !entering && Opacity >= 1);
            Invalidate(true);
        }

        internal bool NativeSurface { get { return native; } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (var brush = new SolidBrush(native ? Color.Black : Theme.Surface))
                e.Graphics.FillRectangle(brush, e.ClipRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            GlassPaint.Surface(e.Graphics, ClientRectangle, radius * dpi / 96F, dpi / 96F, !native);
            base.OnPaint(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!Reveal || !Theme.Animate) return;
            finalPosition = Location;
            Rectangle work = Screen.FromRectangle(Bounds).WorkingArea;
            int distance = Math.Min(S(6), work.Bottom - Bottom);
            distance = Math.Max(0, distance);
            entering = true;
            RefreshAppearance();
            entrance.Tween(160, t => {
                float progress = Motion.EaseOutCubic(t);
                Top = finalPosition.Y + (int)Math.Round(distance * (1 - progress));
                Opacity = .58 + .42 * progress;
            }, EndEntrance);
        }

        private void EndEntrance()
        {
            if (!entering) return;
            entering = false;
            entrance.Stop();
            Location = finalPosition;
            Opacity = 1;
            RefreshAppearance();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            EndEntrance();
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && DragAnywhere) WindowMetrics.Drag(this);
        }

        protected override void WndProc(ref Message m)
        {
            const int EnterMove = 0x0231, ExitMove = 0x0232, DpiChanged = 0x02E0;
            if (m.Msg == DpiChanged)
            {
                EndEntrance();
                dpi = (int)(m.WParam.ToInt64() & 0xFFFF);
                var r = (NativeRect)Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
                Bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                MeasureLayout();
                UpdateRegion();
                Invalidate(true);
                return;
            }
            if (m.Msg == EnterMove && GlassBackdrop.Build < 22621)
            {
                dragging = true;
                RefreshAppearance();
            }
            if (m.Msg == ExitMove && dragging)
            {
                dragging = false;
                RefreshAppearance();
            }
            if (m.Msg == 0x031E) RefreshAppearance(); // WM_DWMCOMPOSITIONCHANGED
            base.WndProc(ref m);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                entrance.Dispose();
                Region previous = Region;
                if (previous != null) { Region = null; previous.Dispose(); }
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class GlassCard : BufferedPanel
    {
        private readonly Motion motion = new Motion();
        private float shine;
        internal int Radius = 16;

        internal GlassCard()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            float before = shine;
            motion.Tween(120, t => { shine = before + (1 - before) * Motion.EaseOutCubic(t); Invalidate(); });
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Invalidate(); }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            float before = shine;
            motion.Tween(120, t => { shine = before * (1 - Motion.EaseOutCubic(t)); Invalidate(); });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int dpi = WindowMetrics.For(this);
            float unit = dpi / 96F;
            GlassPaint.Surface(e.Graphics, ClientRectangle, Radius * unit, unit, true);
            if (shine > .01F && Width > 3 && Height > 3)
            {
                var point = PointToClient(Cursor.Position);
                var disk = new RectangleF(point.X - 110 * unit, point.Y - 110 * unit, 220 * unit, 220 * unit);
                using (var ellipse = new GraphicsPath())
                using (var edge = GlassPaint.Round(ClientRectangle, Radius * unit))
                {
                    ellipse.AddEllipse(disk);
                    using (var light = new PathGradientBrush(ellipse))
                    {
                        light.CenterColor = Color.FromArgb((int)(20 * shine), Color.White);
                        light.SurroundColors = new[] { Color.FromArgb(0, Color.White) };
                        var state = e.Graphics.Save();
                        e.Graphics.SetClip(edge, CombineMode.Intersect);
                        e.Graphics.FillEllipse(light, disk);
                        e.Graphics.Restore(state);
                    }
                }
            }
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) motion.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class GlassButton : Button
    {
        private float highlight, pressure;
        private readonly Motion hoverMotion = new Motion(), pressMotion = new Motion(), segmentMotion = new Motion();
        private bool selected;
        private float selectionAmount;
        internal bool Primary { get; set; }
        internal bool Quiet { get; set; }
        internal bool Round { get; set; }
        internal bool Segment { get; set; }
        internal string Glyph { get; set; }
        internal Color? Swatch { get; set; }
        internal bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                float start = selectionAmount, end = value ? 1F : 0F;
                if (Segment && IsHandleCreated && Visible)
                    segmentMotion.Tween(135, t => { selectionAmount = start + (end - start) * Motion.EaseOutCubic(t); Invalidate(); });
                else { selectionAmount = end; Invalidate(); }
            }
        }

        internal GlassButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque |
                ControlStyles.ResizeRedraw, true);
            UseVisualStyleBackColor = false;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int dpi = WindowMetrics.For(this);
            Size text = String.IsNullOrEmpty(Text) ? Size.Empty : TextRenderer.MeasureText(Text, Font);
            return new Size(Math.Max(WindowMetrics.Scale(32, dpi), text.Width + Padding.Horizontal),
                Math.Max(WindowMetrics.Scale(32, dpi), text.Height + Padding.Vertical));
        }

        private void HoverTo(float value)
        {
            float start = highlight;
            hoverMotion.Tween(120, t => { highlight = start + (value - start) * Motion.EaseOutCubic(t); Invalidate(); });
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); HoverTo(1F); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); HoverTo(0F); Press(0); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Press(1); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Press(0); }

        private void Press(float end)
        {
            float start = pressure;
            pressMotion.Tween(105, t => { pressure = start + (end - start) * Motion.EaseOutCubic(t); Invalidate(); });
        }

        private void PaintBacking(PaintEventArgs e)
        {
            // Paint only this child. WinForms simulated transparency repaints the
            // parent and can copy neighboring child pixels into buffered buttons.
            var window = Parent as GlassWindow;
            if (window != null && window.NativeSurface)
            {
                e.Graphics.FillRectangle(Brushes.Black, e.ClipRectangle);
            }
            else if ((window != null || Parent is GlassCard || Parent is EditorToolbar) && Parent.Height > 1)
            {
                var gradient = new Rectangle(0, -Top, Math.Max(1, Width), Parent.Height);
                using (var brush = new LinearGradientBrush(gradient, Theme.Layer, Theme.Surface, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(brush, e.ClipRectangle);
            }
            else
            {
                using (var brush = new SolidBrush(Theme.Surface))
                    e.Graphics.FillRectangle(brush, e.ClipRectangle);
            }
            if (Segment)
            {
                using (var brush = new SolidBrush(Theme.Hover))
                    e.Graphics.FillRectangle(brush, e.ClipRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintBacking(e);
            Graphics g = e.Graphics;
            var settings = Parent as SettingsDialog;
            if (settings != null) settings.PaintTab(g, this);
            float unit = WindowMetrics.For(this) / 96F;
            float radius = Round ? Height * 0.48F : 9F * unit;
            if (Width <= 4 || Height <= 4) return;
            var bounds = new RectangleF(unit, unit, Width - unit * 2, Height - unit * 2);
            bounds.Inflate(-Width * pressure * .015F, -Height * pressure * .015F);
            GlassPaint.Quality(g);
            Color ink = Enabled ? Theme.Text : Theme.Muted;
            if (Swatch.HasValue)
            {
                GlassPaint.Fill(g, bounds, radius, Swatch.Value);
                using (var path = GlassPaint.Round(bounds, radius))
                using (var pen = new Pen(Selected ? Theme.Accent : Theme.Outer, unit * (Selected ? 2F : 1F)))
                    g.DrawPath(pen, path);
            }
            else if (Primary && Enabled)
            {
                GlassPaint.Fill(g, bounds, radius, Theme.Accent);
                ink = Theme.AccentText;
            }
            else if (selectionAmount > 0F)
                GlassPaint.Fill(g, bounds, radius, Color.FromArgb((int)(255 * selectionAmount), Theme.Selection));
            else if (!Quiet)
                GlassPaint.Fill(g, bounds, radius, Theme.Button);

            if (Enabled && highlight > 0 && !Swatch.HasValue)
            {
                Color hover = Primary ? Color.White : Theme.Hover;
                GlassPaint.Fill(g, bounds, radius, Color.FromArgb((int)(highlight * (Primary ? 36 : hover.A)), hover));
            }
            if (Focused && ShowFocusCues)
            {
                bounds.Inflate(-unit, -unit);
                using (var path = GlassPaint.Round(bounds, radius))
                using (var pen = new Pen(Primary ? ink : Theme.Accent, unit) { DashStyle = DashStyle.Dot })
                    g.DrawPath(pen, path);
            }

            if (!String.IsNullOrEmpty(Glyph))
                Symbols.Draw(g, Glyph, new RectangleF((Width - 16 * unit) / 2F, (Height - 16 * unit) / 2F, 16 * unit, 16 * unit), ink);
            else
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { hoverMotion.Dispose(); pressMotion.Dispose(); segmentMotion.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal static class Symbols
    {
        internal static void Draw(Graphics g, string symbol, RectangleF bounds, Color color)
        {
            var saved = g.Save();
            g.TranslateTransform(bounds.Left, bounds.Top);
            g.ScaleTransform(bounds.Width / 16F, bounds.Height / 16F);
            try
            {
                using (var pen = new Pen(color, 1.5F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    switch (symbol)
                    {
                        case "Arrow": Lines(g, pen, 2, 13, 13, 3, 13, 8); Lines(g, pen, 8, 3, 13, 3); break;
                        case "Rectangle": g.DrawRectangle(pen, 2, 3, 12, 10); break;
                        case "Ellipse": g.DrawEllipse(pen, 2, 3, 12, 10); break;
                        case "Pen": Lines(g, pen, 3, 10, 11, 2, 14, 5, 6, 13, 2, 14, 3, 10); break;
                        case "Highlight": Lines(g, pen, 4, 9, 11, 2, 14, 5, 7, 12, 4, 9); Lines(g, pen, 2, 14, 6, 14); break;
                        case "Text": Lines(g, pen, 3, 4, 13, 4); Lines(g, pen, 8, 4, 8, 13); Lines(g, pen, 6, 13, 10, 13); break;
                        case "Badge": g.DrawEllipse(pen, 1.5F, 1.5F, 13, 13); Lines(g, pen, 6, 7, 8, 5, 8, 11); break;
                        case "Mosaic":
                            for (int y = 2; y < 13; y += 5)
                                for (int x = 2; x < 13; x += 5)
                                    if ((x + y) % 2 == 0 || y == 7) g.DrawRectangle(pen, x, y, 2, 2);
                            break;
                        case "Blur": g.DrawEllipse(pen, 3, 3, 10, 10); g.DrawEllipse(pen, 6, 6, 4, 4); break;
                        case "Cover":
                            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, 2, 4, 12, 8);
                            break;
                        case "Crop": Lines(g, pen, 4, 1, 4, 12, 15, 12); Lines(g, pen, 1, 4, 12, 4, 12, 15); break;
                        case "Pan":
                            Lines(g, pen, 8, 1, 8, 15); Lines(g, pen, 1, 8, 15, 8);
                            Lines(g, pen, 5, 4, 8, 1, 11, 4); Lines(g, pen, 5, 12, 8, 15, 11, 12);
                            Lines(g, pen, 4, 5, 1, 8, 4, 11); Lines(g, pen, 12, 5, 15, 8, 12, 11);
                            break;
                        case "Undo":
                        case "Redo":
                            if (symbol == "Redo") { g.TranslateTransform(16, 0); g.ScaleTransform(-1, 1); }
                            Lines(g, pen, 6, 2, 2, 6, 6, 10);
                            g.DrawBezier(pen, 2, 6, 10, 5, 15, 7, 13, 13);
                            break;
                        case "Close": Lines(g, pen, 4, 4, 12, 12); Lines(g, pen, 4, 12, 12, 4); break;
                        case "Mail": g.DrawRectangle(pen, 1.5F, 3.5F, 13, 9); Lines(g, pen, 2, 4, 8, 9, 14, 4); break;
                        case "Pin": Lines(g, pen, 8, 10, 8, 15); Lines(g, pen, 5, 2, 11, 2, 10, 6, 12, 10, 4, 10, 6, 6, 5, 2); break;
                    }
                }
            }
            finally { g.Restore(saved); }
        }

        private static void Lines(Graphics g, Pen p, params int[] coordinates)
        {
            var points = new Point[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Point(coordinates[2 * i], coordinates[2 * i + 1]);
            g.DrawLines(p, points);
        }
    }

    internal sealed class GlassHint : GlassWindow
    {
        private string caption = "", shortcut = "";
        protected override bool Reveal { get { return false; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        internal GlassHint() : base(10F) { TopMost = true; }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x08000080; return cp; }
        }

        internal void Pop(Control anchor, string text, string keys)
        {
            caption = text;
            shortcut = keys;
            Rectangle target = anchor.RectangleToScreen(anchor.ClientRectangle);
            Rectangle work = Screen.FromRectangle(target).WorkingArea;
            int dpi = WindowMetrics.At(target.Location);
            int label = TextRenderer.MeasureText(text, Look.Font(12, dpi, false, false)).Width;
            int key = String.IsNullOrEmpty(keys) ? 0 : TextRenderer.MeasureText(keys, Look.Font(11, dpi, true, true)).Width + WindowMetrics.Scale(12, dpi);
            int height = WindowMetrics.Scale(34, dpi);
            int margin = WindowMetrics.Scale(6, dpi);
            int y = target.Bottom + height + margin <= work.Bottom ? target.Bottom + margin : target.Top - height - margin;
            Bounds = GlassPaint.Contain(new Rectangle(target.Left, y, label + key + 4 * margin, height), work);
            if (!Visible) Show(anchor.FindForm());
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var rect = ClientRectangle;
            rect.Inflate(-S(10), 0);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (!String.IsNullOrEmpty(shortcut))
            {
                Font keyFont = Look.Font(11, Dpi, true, true);
                int width = TextRenderer.MeasureText(e.Graphics, shortcut, keyFont, rect.Size, flags).Width + S(12);
                var badge = new Rectangle(rect.Right - width, S(6), width, rect.Height - S(12));
                GlassPaint.Fill(e.Graphics, badge, S(5), Theme.Hover);
                TextRenderer.DrawText(e.Graphics, shortcut, keyFont, badge, Theme.Text, flags | TextFormatFlags.HorizontalCenter);
                rect.Width -= width + S(8);
            }
            TextRenderer.DrawText(e.Graphics, caption, Look.Font(12, Dpi, false, false), rect, Theme.Text, flags);
        }
    }

    internal sealed class GlassHints : IDisposable
    {
        private readonly Timer delay = new Timer { Interval = 420 };
        private GlassHint hint;
        private Control anchor;
        private Func<string> label;
        private Func<string> keys;

        internal GlassHints()
        {
            Preferences.Changed += RefreshHint;
            delay.Tick += delegate {
                delay.Stop();
                if (anchor == null || anchor.IsDisposed || !anchor.Visible) return;
                if (hint == null || hint.IsDisposed) hint = new GlassHint();
                hint.Pop(anchor, label(), keys());
            };
        }

        private void RefreshHint(object sender, EventArgs e)
        {
            if (hint != null && !hint.IsDisposed && hint.Visible && anchor != null && !anchor.IsDisposed)
                hint.Pop(anchor, label(), keys());
        }

        internal void Add(Control control, Func<string> text, string shortcut = "") { Add(control, text, () => shortcut); }

        internal void Add(Control control, Func<string> text, Func<string> shortcut)
        {
            control.MouseEnter += delegate { anchor = control; label = text; keys = shortcut; delay.Start(); };
            control.MouseLeave += delegate { Hide(); };
            control.MouseDown += delegate { Hide(); };
            control.VisibleChanged += delegate { if (anchor == control && !control.Visible) Hide(); };
        }

        internal void Hide()
        {
            delay.Stop();
            anchor = null;
            if (hint != null && !hint.IsDisposed) hint.Hide();
        }

        public void Dispose()
        {
            Preferences.Changed -= RefreshHint;
            delay.Dispose();
            if (hint != null) hint.Dispose();
        }
    }
}
