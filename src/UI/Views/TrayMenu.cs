using System;
using System.Drawing;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class TrayMenu : ContextMenuStrip
    {
        internal TrayMenu()
        {
            ShowImageMargin = false;
            Renderer = new TrayRenderer();
            Look.Bind(this, delegate { RefreshStyle(this); });
            Opening += delegate { RefreshStyle(this); };
            Opened += delegate { RoundPopup(this); };
        }

        internal ToolStripMenuItem Add(Func<string> text, Action click, string shortcut = "")
        {
            var item = new ToolStripMenuItem { ShortcutKeyDisplayString = shortcut };
            if (click != null) item.Click += delegate { click(); };
            Items.Add(item);
            Look.Bind(this, delegate { item.Text = text(); });
            return item;
        }

        internal void AddChoice(ToolStripMenuItem parent, Func<string> text, Func<bool> active, Action click)
        {
            var item = new ToolStripMenuItem();
            item.Click += delegate { click(); };
            parent.DropDownItems.Add(item);
            if (parent.DropDownItems.Count == 1)
            {
                var popup = (ToolStripDropDownMenu)parent.DropDown;
                popup.ShowImageMargin = false;
                popup.ShowCheckMargin = true;
                popup.Renderer = Renderer;
                parent.DropDownOpening += delegate { RefreshStyle(popup); };
                parent.DropDownOpened += delegate { RoundPopup(popup); };
            }
            Look.Bind(this, delegate { item.Text = text(); item.Checked = active(); });
        }

        private static void RefreshStyle(ToolStripDropDown popup)
        {
            int dpi = popup.Visible ? WindowMetrics.For(popup) : WindowMetrics.At(Cursor.Position);
            popup.Padding = new Padding(WindowMetrics.Scale(5, dpi));
            popup.AutoSize = true;
            popup.Font = Look.Font(13, dpi, false, false);
            popup.ForeColor = Theme.Text;
            foreach (ToolStripItem item in popup.Items)
            {
                item.ForeColor = Theme.Text;
                item.Padding = new Padding(WindowMetrics.Scale(6, dpi), WindowMetrics.Scale(4, dpi),
                    WindowMetrics.Scale(6, dpi), WindowMetrics.Scale(4, dpi));
            }
            popup.Invalidate();
        }

        private static void RoundPopup(ToolStripDropDown popup)
        {
            float radius = WindowMetrics.Scale(12, WindowMetrics.For(popup));
            using (var path = GlassPaint.Round(popup.ClientRectangle, radius))
            {
                Region old = popup.Region;
                popup.Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (ToolStripItem entry in Items)
                {
                    var item = entry as ToolStripMenuItem;
                    if (item != null && item.HasDropDownItems) ReleaseRegion(item.DropDown);
                }
                ReleaseRegion(this);
            }
            base.Dispose(disposing);
        }

        private static void ReleaseRegion(ToolStripDropDown popup)
        {
            if (popup == null) return;
            Region region = popup.Region;
            if (region != null) { popup.Region = null; region.Dispose(); }
        }

        private sealed class TrayRenderer : ToolStripProfessionalRenderer
        {
            internal TrayRenderer() { RoundedEdges = false; }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                float unit = WindowMetrics.For(e.ToolStrip) / 96F;
                e.Graphics.Clear(Theme.Surface);
                GlassPaint.Surface(e.Graphics, e.ToolStrip.ClientRectangle, 12 * unit, unit, true);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected && !e.Item.Pressed) return;
                GlassPaint.Quality(e.Graphics);
                var r = new Rectangle(Point.Empty, e.Item.Size);
                r.Inflate(-2, -1);
                GlassPaint.Fill(e.Graphics, r, WindowMetrics.Scale(7, WindowMetrics.For(e.ToolStrip)), Theme.Selection);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Muted;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Theme.Muted;
                base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle r = e.ImageRectangle;
                GlassPaint.Quality(e.Graphics);
                using (var pen = new Pen(Theme.Accent, Math.Max(1.5F, 1.5F * WindowMetrics.For(e.ToolStrip) / 96F)))
                    e.Graphics.DrawLines(pen, new[] { new PointF(r.Left + r.Width * .22F, r.Top + r.Height * .55F),
                        new PointF(r.Left + r.Width * .43F, r.Top + r.Height * .73F),
                        new PointF(r.Left + r.Width * .79F, r.Top + r.Height * .32F) });
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int inset = WindowMetrics.Scale(8, WindowMetrics.For(e.ToolStrip));
                using (var pen = new Pen(Theme.Line))
                    e.Graphics.DrawLine(pen, inset, e.Item.Height / 2, e.Item.Width - inset, e.Item.Height / 2);
            }
        }
    }

}
