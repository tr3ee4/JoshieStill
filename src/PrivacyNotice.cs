using System;
using System.Drawing;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class PrivacyNotice : GlassWindow
    {
        private readonly GlassButton accept;
        internal PrivacyNotice(bool onboarding) : base(24)
        {
            accept = Look.Button(() => onboarding ? L.T("我已了解", "Got it") : L.Close, delegate {
                if (onboarding) Preferences.AcknowledgePrivacy();
                DialogResult = DialogResult.OK;
                Close();
            }, true);
            Controls.Add(accept);
            AcceptButton = accept;
            Look.Bind(this, () => { Text = L.PrivacyBadge; Invalidate(true); });
        }

        internal DialogResult Present(Form owner)
        {
            Screen screen = owner == null ? Screen.FromPoint(Cursor.Position) : Screen.FromControl(owner);
            OpenAt(new Size(535, 314), screen.WorkingArea, null);
            return owner == null ? ShowDialog() : ShowDialog(owner);
        }

        protected override void MeasureLayout()
        {
            Place(accept, 371, 253, 139, 36);
            accept.Font = Look.Font(13, Dpi, true, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var green = new SolidBrush(Theme.Rgb(0x34C759)))
                e.Graphics.FillEllipse(green, new Rectangle(S(25), S(33), S(10), S(10)));
            TextRenderer.DrawText(e.Graphics, L.PrivacyBadge, Look.Font(22, Dpi, true, false),
                new Rectangle(S(44), S(20), S(467), S(36)), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, L.PrivacyPromise, Look.Font(14, Dpi, false, false),
                new Rectangle(S(25), S(76), S(485), S(157)), Theme.Text,
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
        }

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            if (key == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref message, key);
        }
    }

    internal sealed class PrivacyBadge : Control
    {
        internal PrivacyBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Look.Bind(this, () => { AccessibleName = L.PrivacyBadge; Invalidate(); });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int dpi = WindowMetrics.For(this);
            int size = WindowMetrics.Scale(7, dpi);
            int left = WindowMetrics.Scale(2, dpi);
            int gap = WindowMetrics.Scale(8, dpi);
            GlassPaint.Quality(g);
            using (var brush = new SolidBrush(Theme.Rgb(0x34C759)))
                g.FillEllipse(brush, left, (Height - size) / 2, size, size);
            int text = left + size + gap;
            TextRenderer.DrawText(g, L.PrivacyBadge, Look.Font(12, dpi, false, false),
                new Rectangle(text, 0, Math.Max(1, Width - text), Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
