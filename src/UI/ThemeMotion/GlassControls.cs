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
            motion.Tween(120, t => { shine = before + (1 - before) * Motion.EaseOutCubic(t); Invalidate(true); });
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Invalidate(true); }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            float before = shine;
            motion.Tween(120, t => { shine = before * (1 - Motion.EaseOutCubic(t)); Invalidate(true); });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            float unit = WindowMetrics.For(this) / 96F;
            GlassPaint.Surface(e.Graphics, ClientRectangle, Radius * unit, unit, true);
            PaintShine(e.Graphics, unit);
            base.OnPaint(e);
        }

        internal void PaintButtonBacking(Graphics g, Control child, Rectangle clip)
        {
            float unit = WindowMetrics.For(this) / 96F;
            GlassPaint.MatchFill(g, new Rectangle(-child.Left, -child.Top, Width, Height), clip, unit);
            var state = g.Save();
            g.TranslateTransform(-child.Left, -child.Top);
            PaintShine(g, unit);
            g.Restore(state);
        }

        private void PaintShine(Graphics g, float unit)
        {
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
                        var state = g.Save();
                        g.SetClip(edge, CombineMode.Intersect);
                        g.FillEllipse(light, disk);
                        g.Restore(state);
                    }
                }
            }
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
        internal float PrimaryReveal = 1F;
        internal bool Quiet { get; set; }
        internal bool Round { get; set; }
        internal bool Segment { get; set; }
        internal string Glyph { get; set; }
        internal bool EditorStyle { get; set; }
        internal string MiniGlyph { get; set; }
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
            Size text = String.IsNullOrEmpty(Text) ? Size.Empty : TextRenderer.MeasureText(Text, Font,
                new Size(32000, 32000), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            return new Size(Math.Max(WindowMetrics.Scale(32, dpi), text.Width + Padding.Horizontal + (String.IsNullOrEmpty(MiniGlyph) ? 0 : WindowMetrics.Scale(25, dpi))),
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
            var settings = Parent as SettingsDialog;
            if (settings != null) { settings.PaintButtonBacking(e.Graphics, this, e.ClipRectangle); return; }
            if (EditorStyle)
            {
                var selector = Parent as EffectModeSwitch;
                if (selector != null) selector.PaintButtonBacking(e.Graphics, this);
                else using (var brush = new SolidBrush(Parent == null ? Theme.EditorGlass : Parent.BackColor))
                    e.Graphics.FillRectangle(brush, e.ClipRectangle);
                return;
            }

            var card = Parent as GlassCard;
            if (card != null) { card.PaintButtonBacking(e.Graphics, this, e.ClipRectangle); return; }
            var window = Parent as GlassWindow;
            if (window != null && window.NativeSurface)
            {
                e.Graphics.FillRectangle(Brushes.Black, e.ClipRectangle);
            }
            else if (window != null && Parent.Height > 1)
            {
                GlassPaint.MatchFill(e.Graphics, new Rectangle(-Left, -Top, Parent.Width, Parent.Height),
                    e.ClipRectangle, WindowMetrics.For(this) / 96F);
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
            float unit = WindowMetrics.For(this) / 96F;
            float radius = Round ? Height * 0.48F : 9F * unit;
            if (Width <= 4 || Height <= 4) return;
            var bounds = new RectangleF(unit, unit, Width - unit * 2, Height - unit * 2);
            bounds.Inflate(-Width * pressure * .015F, -Height * pressure * .015F);
            GlassPaint.Quality(g);
            Color ink = Enabled ? Theme.Text : EditorStyle ? Color.FromArgb(82, Theme.Text) : Theme.Muted;
            if (Primary && Enabled)
            {
                GlassPaint.Fill(g, bounds, radius, Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, PrimaryReveal))), Theme.Accent));
                ink = PrimaryReveal >= .5F ? Theme.AccentText : Theme.Text;
            }
            else if (selectionAmount > 0F && EditorStyle && Enabled)
            {
                GlassPaint.Fill(g, bounds, radius, Color.FromArgb(Theme.Dark ? 56 : 36, Theme.Accent));
                using (var edge = GlassPaint.Round(bounds, radius))
                using (var pen = new Pen(Color.FromArgb(Theme.Dark ? 100 : 72, Theme.Accent), unit))
                    g.DrawPath(pen, edge);
                ink = Theme.Dark ? Color.White : Theme.Accent;
            }
            else if (selectionAmount > 0F)
                GlassPaint.Fill(g, bounds, radius, Color.FromArgb((int)(255 * selectionAmount), Theme.Selection));
            else if (!Quiet)
                GlassPaint.Fill(g, bounds, radius, Theme.Button);

            if (Enabled && highlight > 0)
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

            if (!String.IsNullOrEmpty(MiniGlyph))
            {
                const TextFormatFlags style = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping;
                int gap = (int)Math.Round(5 * unit), icon = (int)Math.Round(16 * unit);
                int width = TextRenderer.MeasureText(Text, Font, new Size(32000, 32000),
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                int left = String.IsNullOrEmpty(Text) ? (Width - icon) / 2 :
                    Math.Max((int)(5 * unit), (Width - width - icon - gap) / 2);
                SecondarySymbols.Draw(g, MiniGlyph, new RectangleF(left, (Height - icon) / 2F, icon, icon), ink);
                if (Text.Length > 0)
                    TextRenderer.DrawText(g, Text, Font, new Rectangle(left + icon + gap, 0,
                        Math.Max(1, Width - left - icon - gap - (int)(4 * unit)), Height), ink, style);
            }
            else if (!String.IsNullOrEmpty(Glyph))
            {
                float side = (EditorStyle ? 20 : 16) * unit;
                var icon = new RectangleF((Width - side) / 2F, (Height - side) / 2F, side, side);
                if (EditorStyle) Symbols.Draw(g, Glyph, icon, ink);
                else Symbols.DrawWindowGlyph(g, Glyph, icon, ink);
            }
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
        internal static void DrawWindowGlyph(Graphics g, string symbol, RectangleF bounds, Color color)
        {
            var state = g.Save();
            g.TranslateTransform(bounds.X, bounds.Y);
            g.ScaleTransform(bounds.Width / 16F, bounds.Height / 16F);
            try
            {
                using (var pen = new Pen(color, 1.5F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (symbol == "Close")
                    {
                        Lines(g, pen, 4, 4, 12, 12);
                        Lines(g, pen, 4, 12, 12, 4);
                    }
                    else if (symbol == "Mail")
                    {
                        g.DrawRectangle(pen, 1.5F, 3.5F, 13, 9);
                        Lines(g, pen, 2, 4, 8, 9, 14, 4);
                    }
                }
            }
            finally { g.Restore(state); }
        }

        internal static void Draw(Graphics g, string symbol, RectangleF bounds, Color color)
        {
            var saved = g.Save();
            GlassPaint.Quality(g);
            g.TranslateTransform(bounds.Left, bounds.Top);
            g.ScaleTransform(bounds.Width / 20F, bounds.Height / 20F);
            try
            {
                using (var pen = new Pen(color, 1.6F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    switch (symbol)
                    {
                        case "Arrow":
                            Lines(g, pen, 4, 16, 16, 4, 16, 11);
                            Lines(g, pen, 9, 4, 16, 4);
                            break;
                        case "Rectangle":
                            Outline(g, pen, 2.5F, 4.5F, 15, 11, 1.5F);
                            break;
                        case "Ellipse":
                            g.DrawEllipse(pen, 2.5F, 4, 15, 12);
                            break;
                        case "Pen":
                            Lines(g, pen, 11.6F, 3.9F, 14.3F, 6.6F, 8.2F, 12.7F, 4.1F, 14.2F, 5.5F, 10.0F,
                                12.8F, 2.7F, 15.5F, 5.4F, 14.3F, 6.6F);
                            g.DrawBezier(pen, 4.1F, 14.2F, 1.2F, 17.2F, 8.1F, 18.0F, 11.9F, 15.4F);
                            break;
                        case "Highlight":
                            GlassPaint.Fill(g, new RectangleF(2.5F, 14.7F, 15F, 3.3F), 1.5F, Alpha(color, .32F));
                            Lines(g, pen, 3.5F, 12.7F, 5.0F, 9.7F, 12.0F, 2.7F, 16.7F, 7.4F, 9.7F, 14.2F, 6.8F, 14.3F, 3.5F, 12.7F);
                            Lines(g, pen, 5.1F, 10, 9.1F, 14);
                            break;
                        case "Text":
                            Lines(g, pen, 3.4F, 6.5F, 3.4F, 4.2F, 16.6F, 4.2F, 16.6F, 6.5F);
                            Lines(g, pen, 10, 4.2F, 10, 16.4F);
                            Lines(g, pen, 7.0F, 16.4F, 13.0F, 16.4F);
                            break;
                        case "Badge":
                            g.DrawEllipse(pen, 2.6F, 2.6F, 14.8F, 14.8F);
                            Lines(g, pen, 8.2F, 8.3F, 10.3F, 6.7F, 10.3F, 13.3F);
                            Lines(g, pen, 8.4F, 13.3F, 12.1F, 13.3F);
                            break;
                        case "Mosaic":
                            PixelGrid(g, color);
                            break;
                        case "Blur":
                            Drop(g, pen, color);
                            break;
                        case "Cover":
                            Outline(g, pen, 2.5F, 4.8F, 15, 10.4F, 2.4F);
                            Lines(g, pen, 5.3F, 11.9F, 8.4F, 8.1F);
                            Lines(g, pen, 8.6F, 11.9F, 11.7F, 8.1F);
                            Lines(g, pen, 11.9F, 11.9F, 15, 8.1F);
                            break;
                        case "Crop":
                            Lines(g, pen, 5, 2.1F, 5, 14.9F, 17.9F, 14.9F);
                            Lines(g, pen, 2.1F, 5, 14.9F, 5, 14.9F, 17.9F);
                            break;
                        case "Pan":
                            Hand(g, pen);
                            break;
                        case "Undo":
                        case "Redo":
                            if (symbol == "Redo") { g.TranslateTransform(20, 0); g.ScaleTransform(-1, 1); }
                            Lines(g, pen, 7.5F, 3.8F, 3.1F, 8.2F, 7.5F, 12.5F);
                            g.DrawBezier(pen, 3.1F, 8.2F, 10.5F, 7.8F, 17.8F, 7.6F, 16.4F, 15.6F);
                            break;
                        case "Capture":
                            Corners(g, pen);
                            g.DrawEllipse(pen, 8.1F, 8.1F, 3.8F, 3.8F);
                            break;
                        case "ScrollCapture":
                            Outline(g, pen, 5, 2.5F, 10, 15, 2);
                            Lines(g, pen, 10, 5.4F, 10, 13.6F);
                            Lines(g, pen, 7.7F, 11.5F, 10, 13.8F, 12.3F, 11.5F);
                            break;
                        case "Open":
                            Lines(g, pen, 3.1F, 15.8F, 3.1F, 5.4F, 8.2F, 5.4F, 10.0F, 7.5F, 16.6F, 7.5F);
                            Lines(g, pen, 3.1F, 15.8F, 6.4F, 9.9F, 17.8F, 9.9F, 14.4F, 15.8F, 3.1F, 15.8F);
                            break;
                        case "Copy":
                            Outline(g, pen, 6.7F, 6.7F, 9.4F, 10, 1.8F);
                            Lines(g, pen, 3.9F, 13.3F, 3.9F, 3.6F, 12.8F, 3.6F);
                            break;
                        case "Save":
                            Lines(g, pen, 10, 3.1F, 10, 12.3F);
                            Lines(g, pen, 6.8F, 9.3F, 10, 12.5F, 13.2F, 9.3F);
                            Lines(g, pen, 3.6F, 13.1F, 3.6F, 16.7F, 16.4F, 16.7F, 16.4F, 13.1F);
                            break;
                        case "Clipboard":
                            Outline(g, pen, 4.2F, 4.8F, 11.6F, 12.5F, 2);
                            Outline(g, pen, 7.2F, 2.7F, 5.6F, 3.8F, 1.3F);
                            Lines(g, pen, 8.0F, 11.4F, 10, 13.6F, 13.0F, 10.7F);
                            break;
                        case "Close": Lines(g, pen, 5, 5, 15, 15); Lines(g, pen, 5, 15, 15, 5); break;
                        case "Check": Lines(g, pen, 4.6F, 10.1F, 8.1F, 13.8F, 15.6F, 6.1F); break;
                        case "Pin":
                            Lines(g, pen, 10, 12.6F, 10, 17.6F);
                            Lines(g, pen, 6.4F, 3.1F, 13.6F, 3.1F, 12.4F, 8.3F, 15, 12.5F, 5, 12.5F, 7.6F, 8.3F, 6.4F, 3.1F);
                            break;
                    }
                }
            }
            finally { g.Restore(saved); }
        }

        private static Color Alpha(Color color, float amount) { return Color.FromArgb((int)Math.Round(color.A * amount), color); }

        private static void PixelGrid(Graphics g, Color color)
        {
            float[] alpha = { .95F, .48F, .18F, .48F, .95F, .48F, .18F, .48F, .95F };
            for (int i = 0; i < alpha.Length; i++)
                GlassPaint.Fill(g, new RectangleF(3.15F + (i % 3) * 4.7F, 3.15F + (i / 3) * 4.7F, 4.1F, 4.1F),
                    .75F, Alpha(color, alpha[i]));
        }

        private static void Drop(Graphics g, Pen pen, Color color)
        {
            using (var drop = new GraphicsPath())
            {
                drop.AddBezier(10, 2.3F, 10.7F, 4.7F, 15.6F, 8.9F, 15.6F, 12.4F);
                drop.AddBezier(15.6F, 12.4F, 15.6F, 19.5F, 4.4F, 19.5F, 4.4F, 12.4F);
                drop.AddBezier(4.4F, 12.4F, 4.4F, 8.9F, 9.3F, 4.7F, 10, 2.3F);
                drop.CloseFigure();
                var restore = g.Save();
                g.SetClip(drop, CombineMode.Intersect);
                using (var haze = new LinearGradientBrush(new RectangleF(4, 3, 12, 15),
                    Alpha(color, .03F), Alpha(color, .28F), 35F))
                    g.FillRectangle(haze, 10, 3, 6, 15);
                g.Restore(restore);
                g.DrawPath(pen, drop);
            }
        }

        private static void Hand(Graphics g, Pen pen)
        {
            using (var path = new GraphicsPath())
            {
                path.AddLine(7, 12, 7, 6);
                path.AddBezier(7, 6, 7, 4.55F, 9.05F, 4.55F, 9.05F, 6);
                path.AddLine(9.05F, 6, 9.05F, 4);
                path.AddBezier(9.05F, 4, 9.05F, 2.4F, 11.2F, 2.4F, 11.2F, 4);
                path.AddLine(11.2F, 4, 11.2F, 6.3F);
                path.AddBezier(11.2F, 6.3F, 11.2F, 4.8F, 13.25F, 4.8F, 13.25F, 6.3F);
                path.AddLine(13.25F, 6.3F, 13.25F, 7.5F);
                path.AddBezier(13.25F, 7.5F, 13.25F, 6.15F, 15.4F, 6.15F, 15.4F, 7.5F);
                path.AddLine(15.4F, 7.5F, 15.4F, 12.7F);
                path.AddBezier(15.4F, 12.7F, 15.4F, 17.3F, 12, 17.7F, 10.55F, 17.7F);
                path.AddBezier(10.55F, 17.7F, 7.3F, 17.7F, 6.15F, 15.7F, 4.1F, 13);
                path.AddBezier(4.1F, 13, 2.75F, 11.25F, 4.65F, 10.2F, 5.75F, 11.2F);
                path.CloseFigure();
                g.DrawPath(pen, path);
            }
        }

        private static void Corners(Graphics g, Pen pen)
        {
            Lines(g, pen, 3, 7.5F, 3, 3, 7.5F, 3);
            Lines(g, pen, 12.5F, 3, 17, 3, 17, 7.5F);
            Lines(g, pen, 17, 12.5F, 17, 17, 12.5F, 17);
            Lines(g, pen, 7.5F, 17, 3, 17, 3, 12.5F);
        }

        private static void Outline(Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (var frame = GlassPaint.Round(new RectangleF(x, y, w, h), r)) g.DrawPath(pen, frame);
        }

        private static void Lines(Graphics g, Pen p, params float[] coordinates)
        {
            var points = new PointF[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(coordinates[2 * i], coordinates[2 * i + 1]);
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
