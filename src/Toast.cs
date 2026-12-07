using System;
using System.Drawing;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class Toast : GlassWindow
    {
        private static Toast visible;
        private readonly string message;
        private readonly Motion life = new Motion();
        private int target;

        private Toast(string message) : base(13)
        {
            this.message = message;
            TopMost = true;
        }

        protected override bool Reveal { get { return false; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x080000A0; return cp; }
        }

        internal static void Dismiss() { if (visible != null) visible.Close(); }

        internal static void ShowAt(Form owner, string message)
        {
            Dismiss();
            var toast = new Toast(message);
            visible = toast;
            Rectangle anchor = owner != null && !owner.IsDisposed && owner.Visible ? owner.Bounds :
                Screen.FromPoint(Cursor.Position).WorkingArea;
            Rectangle work = Screen.FromRectangle(anchor).WorkingArea;
            int dpi = WindowMetrics.At(new Point(anchor.Left + anchor.Width / 2, anchor.Top + anchor.Height / 2));
            int h = WindowMetrics.Scale(38, dpi);
            int w = Math.Min(work.Width, Math.Max(WindowMetrics.Scale(148, dpi),
                TextRenderer.MeasureText(message, Look.Font(12, dpi, true, false)).Width + WindowMetrics.Scale(38, dpi)));
            var box = new Rectangle(anchor.Left + (anchor.Width - w) / 2, anchor.Bottom - h - WindowMetrics.Scale(27, dpi), w, h);
            toast.Bounds = GlassPaint.Contain(box, work);
            toast.target = toast.Top;
            if (owner != null && !owner.IsDisposed && owner.Visible) toast.Show(owner);
            else toast.Show();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            life.Run(ms => {
                if (ms > 1400 && (!Theme.Animate || ms >= 1560))
                {
                    BeginInvoke((MethodInvoker)Close);
                    return false;
                }
                if (Theme.Animate)
                {
                    float enter = Motion.EaseOutCubic(Motion.Ratio(ms, 160));
                    float exit = Motion.EaseOutCubic(Motion.Ratio(ms - 1400, 160));
                    Opacity = Math.Max(.02, (.65 + .35 * enter) * (1 - exit));
                    Top = target + (int)Math.Round(S(6) * (1 - enter - exit));
                }
                return true;
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Toasts stay legible while their layered-window opacity animates.
            GlassPaint.Surface(e.Graphics, ClientRectangle, S(13), Dpi / 96F, true);
            var r = ClientRectangle;
            r.Inflate(-S(14), 0);
            TextRenderer.DrawText(e.Graphics, message, Look.Font(12, Dpi, true, false), r, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { if (visible == this) visible = null; life.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
