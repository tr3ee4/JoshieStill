using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class PinWindow : Form
    {
        private readonly Bitmap snapshot;
        private double scale;
        private readonly Action<Bitmap> openEditor;
        private readonly TrayMenu menu;
        private Point dragFrom, original;
        private bool dragging;

        internal PinWindow(Bitmap image, Action<Bitmap> openEditor)
        {
            snapshot = image;
            this.openEditor = openEditor;
            TopMost = true;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Surface;
            Cursor = Cursors.SizeAll;
            Look.Bind(this, delegate {
                Text = L.Brand + " · " + L.T("桌面贴图", "Pinned Capture");
                AccessibleDescription = L.T("拖动移动，滚轮缩放，Ctrl+滚轮调整透明度，双击编辑，右键打开菜单。",
                    "Drag to move, scroll to resize, Ctrl+wheel sets opacity, double-click to edit, and right-click for the menu.");
                if (IsHandleCreated) GlassBackdrop.MatchChrome(Handle);
                Invalidate();
            });
            menu = new TrayMenu();
            menu.Add(() => L.T("编辑贴图", "Edit Pin"), EditPin);
            menu.Add(() => L.T("复制图像", "Copy Image"), delegate {
                try { Imaging.Copy(snapshot); Toast.ShowAt(this, L.T("已复制图像", "Image copied")); }
                catch (Exception error) { Look.Error(this, L.T("无法复制图片", "Could not copy the image"), error); }
            });
            menu.Add(() => L.T("恢复不透明", "Reset Opacity"), delegate { Opacity = 1; });
            menu.Items.Add(new ToolStripSeparator());
            menu.Add(() => L.T("关闭贴图", "Close Pin"), Close, "Esc");
            ContextMenuStrip = menu;
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            scale = Math.Min(1.0, Math.Min((work.Width * .50) / snapshot.Width, (work.Height * .58) / snapshot.Height));
            Size size = DisplaySize();
            Bounds = new Rectangle(work.Right - size.Width - 24, work.Top + 24, size.Width, size.Height);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            GlassBackdrop.MatchChrome(Handle);
        }

        private Size DisplaySize()
        {
            return new Size(Math.Max(3, (int)Math.Round(snapshot.Width * scale)) + 2,
                Math.Max(3, (int)Math.Round(snapshot.Height * scale)) + 2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = scale > 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(snapshot, new Rectangle(1, 1, Width - 2, Height - 2));
            GlassPaint.Surface(e.Graphics, ClientRectangle, WindowMetrics.Scale(8, WindowMetrics.For(this)),
                WindowMetrics.For(this) / 96F, false);
        }

        private void EditPin()
        {
            try { openEditor(Imaging.Cut(snapshot, new Rectangle(Point.Empty, snapshot.Size))); }
            catch (Exception error) { Look.Error(this, L.T("无法打开编辑器", "Could not open the editor"), error); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            dragFrom = Cursor.Position;
            original = Location;
            dragging = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging || !Capture) return;
            Point point = Cursor.Position;
            int dx = point.X - dragFrom.X, dy = point.Y - dragFrom.Y;
            if (Location != original || Math.Abs(dx) + Math.Abs(dy) >= 4)
                Location = new Point(original.X + dx, original.Y + dy);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { dragging = false; Capture = false; }
            base.OnMouseUp(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left) EditPin();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if ((ModifierKeys & Keys.Control) != 0)
            {
                Opacity = Math.Max(.20, Math.Min(1, Opacity + e.Delta / 120.0 * .08));
                Toast.ShowAt(this, L.T("透明度 ", "Opacity ") + Math.Round(Opacity * 100) + "%");
                return;
            }
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            double max = Math.Min(4.0, Math.Min((double)(work.Width - 16) / snapshot.Width, (double)(work.Height - 16) / snapshot.Height));
            double min = Math.Min(max, 32.0 / Math.Max(snapshot.Width, snapshot.Height));
            scale = Math.Max(min, Math.Min(max, scale * Math.Pow(1.15, e.Delta / 120.0)));
            Size next = DisplaySize();
            int x = Left + e.X - e.X * next.Width / Width;
            int y = Top + e.Y - e.Y * next.Height / Height;
            Bounds = GlassPaint.Contain(new Rectangle(x, y, next.Width, next.Height), work);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { menu.Dispose(); snapshot.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
