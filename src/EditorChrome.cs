using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class EditorCommandBar : BufferedPanel
    {
        private readonly List<Rectangle> separators = new List<Rectangle>();
        private readonly Control[] tools;
        private readonly Control file, export;
        private int dpi = 96;

        internal EditorCommandBar(Control file, Control[] tools, Control export)
        {
            this.file = file;
            this.tools = tools;
            this.export = export;
            Dock = DockStyle.Top;
            Height = 50;
            Controls.Add(file);
            Controls.AddRange(tools);
            Controls.Add(export);
        }

        internal void RefreshMetrics(int dpi)
        {
            this.dpi = dpi;
            foreach (Control group in Controls)
            {
                group.BackColor = Theme.EditorGlass;
                foreach (Control item in group.Controls)
                {
                    item.Size = new Size(S(28), S(30));
                    item.Margin = new Padding(S(1), 0, S(1), 0);
                    item.Font = Look.Font(12, dpi, true, false);
                }
            }
            Arrange();
        }

        private int S(int n) { return WindowMetrics.Scale(n, dpi); }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (tools != null) Arrange();
        }

        private void Arrange()
        {
            if (ClientSize.Width <= 1) return;
            int margin = S(8), row = S(35), gap = S(10), left = S(18), right = ClientSize.Width - left;
            int files = GroupWidth(file);
            int exports = GroupWidth(export);
            int[] widths = new int[tools.Length];
            int middle = -gap;
            for (int i = 0; i < tools.Length; i++)
            {
                widths[i] = GroupWidth(tools[i]);
                middle += widths[i] + gap;
            }
            separators.Clear();
            int y = margin;
            Place(file, left, y, files);
            Place(export, Math.Max(left + files + gap, right - exports), y, exports);

            if (right - left >= files + middle + exports + S(12))
                PlaceTools(0, tools.Length, widths, Math.Max(left + files + S(6),
                    Math.Min((ClientSize.Width - middle) / 2, right - exports - S(6) - middle)), y);
            else
            {
                int limit = tools.Length;
                int history = widths[limit - 1];
                if (middle > right - left && middle - history - gap <= right - left &&
                    right - left >= files + exports + history + S(12))
                {
                    Place(tools[--limit], Math.Max(left + files + S(6),
                        Math.Min((ClientSize.Width - history) / 2, right - exports - S(6) - history)), y, history);
                }
                y += row;
                int start = 0;
                while (start < limit)
                {
                    int end = start + 1, used = widths[start];
                    while (end < limit && used + widths[end] + gap <= right - left)
                        used += widths[end++] + gap;
                    PlaceTools(start, end, widths, Math.Max(left, (ClientSize.Width - used) / 2), y);
                    start = end;
                    if (start < limit) y += row;
                }
            }
            int height = y + S(38);
            if (Height != height) Height = height;
            Invalidate();
        }

        private void PlaceTools(int first, int end, int[] widths, int x, int y)
        {
            for (int i = first; i < end; i++)
            {
                Place(tools[i], x, y, widths[i]);
                x += widths[i];
                if (i < end - 1)
                {
                    int gap = S(10), line = Math.Max(1, S(1));
                    separators.Add(new Rectangle(x + (gap - line) / 2, y + S(7), line, S(16)));
                    x += gap;
                }
            }
        }

        private static int GroupWidth(Control group)
        {
            int width = 0;
            foreach (Control item in group.Controls) width += item.Width + item.Margin.Horizontal;
            return width;
        }

        private void Place(Control control, int x, int y, int w)
        {
            control.Bounds = new Rectangle(x, y, w, S(30));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var bounds = new Rectangle(S(10), S(3), Width - S(20), Height - S(6));
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                GlassPaint.Quality(e.Graphics);
                GlassPaint.Fill(e.Graphics, bounds, S(15), Theme.EditorGlass);
                GlassPaint.Surface(e.Graphics, bounds, S(15), dpi / 96F, false);
                using (var ink = new SolidBrush(Theme.EditorDivider))
                    foreach (Rectangle separator in separators) e.Graphics.FillRectangle(ink, separator);
            }
            base.OnPaint(e);
        }

        internal static FlowLayoutPanel Group()
        {
            return new BufferedRow { WrapContents = false, BackColor = Theme.EditorGlass,
                Margin = Padding.Empty, Padding = Padding.Empty };
        }
    }

    internal sealed class EditorProperties : BufferedPanel
    {
        private readonly FlowLayoutPanel content;
        private int dpi = 96, laidOutWidth;

        internal EditorProperties(FlowLayoutPanel content)
        {
            this.content = content;
            content.AutoSize = false;
            content.WrapContents = true;
            Dock = DockStyle.Top;
            Controls.Add(content);
        }

        internal void RefreshMetrics(int dpi)
        {
            this.dpi = dpi;
            BackColor = Theme.Surface;
            content.BackColor = Theme.EditorGlass;
            ArrangeContent();
        }

        protected override void OnSizeChanged(EventArgs args)
        {
            base.OnSizeChanged(args);
            if (content != null && Width != laidOutWidth) ArrangeContent();
        }

        private void ArrangeContent()
        {
            laidOutWidth = Width;
            int x = WindowMetrics.Scale(20, dpi);
            int y = WindowMetrics.Scale(4, dpi);
            int usable = Math.Max(1, Width - 2 * x);
            content.Location = new Point(x, y);
            Size desired = content.GetPreferredSize(new Size(usable, 0));
            content.Size = new Size(Math.Min(usable, desired.Width), desired.Height);
            content.PerformLayout();
            Height = Math.Max(WindowMetrics.Scale(43, dpi), content.Height + WindowMetrics.Scale(12, dpi));
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int dpi = WindowMetrics.For(this);
            int inset = WindowMetrics.Scale(10, dpi), radius = WindowMetrics.Scale(14, dpi);
            var box = new Rectangle(inset, 0, Math.Min(Width - 2 * inset, content.Width + 2 * inset), Height - WindowMetrics.Scale(4, dpi));
            if (box.Width > 0 && box.Height > 0)
            {
                GlassPaint.Quality(e.Graphics);
                GlassPaint.Fill(e.Graphics, box, radius, Theme.EditorGlass);
                GlassPaint.Surface(e.Graphics, box, radius, dpi / 96F, false);
            }
            base.OnPaint(e);
        }
    }

    internal sealed class EffectModeSwitch : BufferedPanel
    {
        private readonly GlassButton rect, brush;
        private readonly Motion motion = new Motion();
        private bool brushing;
        private float slide;

        internal EffectModeSwitch(Action<bool> change)
        {
            rect = Make(() => L.T("矩形", "Rect"), () => change(false));
            brush = Make(() => L.T("画笔", "Brush"), () => change(true));
            Look.Bind(this, RefreshDescriptions);
            ResizeRedraw = true;
        }

        internal Control RectButton { get { return rect; } }
        internal Control BrushButton { get { return brush; } }

        private GlassButton Make(Func<string> text, Action click)
        {
            var button = Look.Button(text, (sender, e) => click(), false);
            button.AutoSize = false;
            button.EditorStyle = true;
            button.MiniGlyph = Controls.Count == 0 ? "Rect" : "Brush";
            button.Quiet = true;
            Controls.Add(button);
            return button;
        }

        internal void SetBrush(bool next)
        {
            if (next == brushing) return;
            brushing = next;
            RefreshDescriptions();
            float start = slide, end = next ? 1F : 0F;
            if (!IsHandleCreated || !Visible) { slide = end; Invalidate(true); return; }
            motion.Tween(140, t => { slide = start + (end - start) * Motion.EaseOutCubic(t); Invalidate(true); });
        }

        private void RefreshDescriptions()
        {
            string chosen = L.T("已选中", "Selected");
            rect.AccessibleDescription = brushing ? "" : chosen;
            brush.AccessibleDescription = brushing ? chosen : "";
        }

        internal void RefreshMetrics(int dpi)
        {
            Size = new Size(WindowMetrics.Scale(148, dpi), WindowMetrics.Scale(30, dpi));
            BackColor = Theme.EditorGlass;
            Margin = new Padding(0, 0, WindowMetrics.Scale(10, dpi), 0);
            rect.Bounds = new Rectangle(0, 0, Width / 2, Height);
            brush.Bounds = new Rectangle(Width / 2, 0, Width - Width / 2, Height);
            rect.Font = brush.Font = Look.Font(12, dpi, true, false);
        }

        protected override void OnPaint(PaintEventArgs e) { PaintTrack(e.Graphics); }

        internal void PaintButtonBacking(Graphics g, Control child)
        {
            var state = g.Save();
            g.TranslateTransform(-child.Left, -child.Top);
            PaintTrack(g);
            g.Restore(state);
        }

        private void PaintTrack(Graphics g)
        {
            float u = WindowMetrics.For(this) / 96F;
            GlassPaint.Quality(g);
            using (var paper = new SolidBrush(Theme.EditorGlass)) g.FillRectangle(paper, ClientRectangle);
            GlassPaint.Fill(g, new RectangleF(0, 0, Width, Height), 14 * u, Theme.EditorTrack);
            var thumb = new RectangleF(4 * u + slide * (Width / 2F - 4 * u), 4 * u, Width / 2F - 4 * u, Height - 8 * u);
            RectangleF shadow = thumb;
            shadow.Offset(0, u);
            GlassPaint.Fill(g, shadow, 10 * u, Color.FromArgb(24, Color.Black));
            GlassPaint.Fill(g, thumb, 10 * u, Theme.EditorSegment);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) motion.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class PaletteDot : Button
    {
        private readonly Motion hover = new Motion(), ring = new Motion();
        private bool selected;
        private float glow, phase;
        internal Color Tint { get; private set; }

        internal PaletteDot(Color color)
        {
            Tint = color;
            AccessibleRole = AccessibleRole.RadioButton;
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Margin = Padding.Empty;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Opaque | ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        internal bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                float before = phase, end = value ? 1 : 0;
                if (!IsHandleCreated || !Visible) { ring.Stop(); phase = end; Invalidate(); }
                else ring.Tween(155, t => {
                    phase = before + (end - before) * (value ? Motion.EaseOutBack(t) : Motion.EaseOutCubic(t));
                    Invalidate();
                });
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); HoverTo(1); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); HoverTo(0); }

        private void HoverTo(float end)
        {
            float start = glow;
            hover.Tween(120, t => { glow = start + (end - start) * Motion.EaseOutCubic(t); Invalidate(); });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float u = WindowMetrics.For(this) / 96F;
            using (var fill = new SolidBrush(Theme.EditorGlass)) g.FillRectangle(fill, e.ClipRectangle);
            GlassPaint.Quality(g);
            float d = (18 + glow * 1.5F * (1 - Math.Min(1, phase))) * u;
            var dot = new RectangleF((Width - d) / 2, (Height - d) / 2, d, d);
            using (var fill = new SolidBrush(Tint)) g.FillEllipse(fill, dot);
            if (!Theme.Dark && Tint == Color.White)
                using (var edge = new Pen(Color.FromArgb(46, Color.Black), u)) g.DrawEllipse(edge, dot);
            if (Theme.Dark && Tint.ToArgb() == Theme.Rgb(0x1C1C1E).ToArgb())
                using (var boundary = new Pen(Color.FromArgb(68, Color.White), u)) g.DrawEllipse(boundary, dot);
            if (phase > .01F)
            {
                var outline = dot;
                // The inner edge of the ring is two logical pixels from the dot.
                outline.Inflate((2.9F + (phase - 1F) * 1.5F) * u, (2.9F + (phase - 1F) * 1.5F) * u);
                Color ink = Tint == Color.White ? Theme.Muted : Tint;
                if (Tint.ToArgb() == Theme.Rgb(0x1C1C1E).ToArgb() && Theme.Dark) ink = Theme.Rgb(0x8E8E93);
                using (var border = new Pen(Color.FromArgb((int)(255 * Math.Min(1, phase)), ink), 1.8F * u))
                    g.DrawEllipse(border, outline);
            }
            if (Focused && ShowFocusCues)
                using (var focus = new Pen(Theme.Accent, u) { DashStyle = DashStyle.Dot })
                {
                    var outline = dot;
                    outline.Inflate(2.8F * u, 2.8F * u);
                    g.DrawEllipse(focus, outline);
                }
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new DotAccess(this); }

        private sealed class DotAccess : ControlAccessibleObject
        {
            private readonly PaletteDot dot;
            internal DotAccess(PaletteDot dot) : base(dot) { this.dot = dot; }
            public override AccessibleRole Role { get { return AccessibleRole.RadioButton; } }
            public override string DefaultAction { get { return L.T("选择", "Select"); } }
            public override void DoDefaultAction() { dot.PerformClick(); }
            public override AccessibleStates State { get { return base.State | (dot.selected ? AccessibleStates.Checked : 0); } }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { hover.Dispose(); ring.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal sealed class EffectActions : BufferedPanel
    {
        internal readonly GlassButton Apply, Cancel;
        private bool disposed;

        internal EffectActions(Action apply, Action cancel)
        {
            Apply = Make("Check", () => L.T("应用选区", "Apply selection"), apply);
            Cancel = Make("Close", () => L.T("取消选区", "Cancel selection"), cancel);
            Visible = false;
        }

        private GlassButton Make(string glyph, Func<string> label, Action click)
        {
            var item = Look.Button("", (sender, e) => click(), false);
            item.AutoSize = false;
            item.Quiet = true;
            item.EditorStyle = true;
            item.MiniGlyph = glyph == "Check" ? "Apply" : "Dismiss";
            Look.Bind(item, () => item.AccessibleName = label());
            Controls.Add(item);
            return item;
        }

        internal void RefreshMetrics(int dpi)
        {
            int side = WindowMetrics.Scale(25, dpi), pad = WindowMetrics.Scale(3, dpi);
            Size = new Size(2 * side + 2 * pad, side + 2 * pad);
            BackColor = Theme.EditorGlass;
            Apply.Bounds = new Rectangle(pad, pad, side, side);
            Cancel.Bounds = new Rectangle(pad + side, pad, side, side);
            using (GraphicsPath outline = GlassPaint.Round(ClientRectangle, Height / 2F))
            {
                Region before = Region;
                Region = new Region(outline);
                if (before != null) before.Dispose();
            }
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            GlassPaint.Surface(e.Graphics, ClientRectangle, Height / 2F, WindowMetrics.For(this) / 96F, false);
            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                Region previous = Region;
                Region = null;
                if (previous != null) previous.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
