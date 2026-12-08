using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class PrivacyReview : BufferedRow
    {
        private readonly GlassButton[] categories = new GlassButton[5], styles = new GlassButton[4];
        private readonly GlassButton apply, cancel;
        private readonly Label summary;
        private readonly bool[] shown = { true, true, true, true, true };
        private readonly Action refresh;
        private bool scanning, hasReport;
        private int languages;
        private List<PrivacyBox> boxes;
        internal PrivacyStyle Style { get; private set; }

        internal PrivacyReview(Action applyAction, Action cancelAction, Action refresh)
        {
            this.refresh = refresh;
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            WrapContents = true;
            summary = Look.Label("", Look.Small, Theme.Muted);
            Controls.Add(summary);
            for (int i = 0; i < categories.Length; i++)
            {
                int index = i;
                categories[i] = Item(() => Category(index), new[] { "ClipboardSmall", "Rect", "Privacy", "MosaicSmall", "Trim" }[i],
                    () => { shown[index] = !shown[index]; UpdateState(); refresh(); });
            }
            for (int i = 0; i < styles.Length; i++)
            {
                int index = i;
                styles[i] = Item(() => StyleName(index), new[] { "MosaicSmall", "BlurSmall", "Frost", "Background" }[i],
                    () => { Style = (PrivacyStyle)index; UpdateState(); refresh(); });
            }
            cancel = Item(() => L.Cancel, "Dismiss", cancelAction);
            apply = Item(() => L.T("应用脱敏", "Apply redactions"), "Apply", applyAction);
            apply.Primary = true;
            Style = PrivacyStyle.Frost;
            Look.Bind(this, UpdateState);
            Visible = false;
        }

        private GlassButton Item(Func<string> label, string icon, Action action)
        {
            var b = Look.Button(label, delegate { action(); }, false);
            b.EditorStyle = true;
            b.MiniGlyph = icon;
            Controls.Add(b);
            return b;
        }

        internal static string Category(int i)
        {
            switch ((PrivacyCategory)i)
            {
                case PrivacyCategory.Contact: return L.T("通信 / 邮箱", "Contact");
                case PrivacyCategory.Identity: return L.T("证件 / 金融", "ID / finance");
                case PrivacyCategory.Credentials: return L.T("密钥 / IP", "Secrets / IP");
                case PrivacyCategory.Visual: return L.T("二维码 / 头像", "QR / avatars");
                default: return L.T("系统栏", "System bars");
            }
        }

        private static string StyleName(int i)
        {
            return new[] { L.T("马赛克", "Mosaic"), L.T("高斯模糊", "Gaussian blur"), L.T("磨砂遮盖", "Frost"),
                L.T("背景填充", "Background") }[i];
        }

        internal bool Shows(PrivacyBox box) { return shown[(int)box.Category]; }

        internal Rectangle[] Selected()
        {
            return boxes == null ? new Rectangle[0] : boxes.Where(b => b.Selected && Shows(b)).Select(b => b.Bounds).ToArray();
        }

        internal void Start()
        {
            scanning = true; hasReport = false; boxes = null;
            for (int i = 0; i < shown.Length; i++) shown[i] = true;
            Visible = true;
            UpdateState();
        }

        internal void Set(PrivacyReport report)
        {
            scanning = false; hasReport = true;
            boxes = report.Boxes;
            languages = report.OcrLanguages;
            UpdateState();
        }

        internal void UpdateState()
        {
            int dpi = WindowMetrics.For(this);
            BackColor = Theme.EditorGlass;
            Padding = new Padding(WindowMetrics.Scale(12, dpi), WindowMetrics.Scale(4, dpi), WindowMetrics.Scale(8, dpi), WindowMetrics.Scale(4, dpi));
            summary.ForeColor = Theme.Muted;
            summary.Font = Look.Font(12, dpi, false, false);
            summary.Margin = new Padding(0, WindowMetrics.Scale(8, dpi), WindowMetrics.Scale(8, dpi), 0);
            foreach (Control item in Controls)
                if (item != summary) item.Font = Look.Font(12, dpi, true, false);
            foreach (GlassButton item in styles) item.Visible = !scanning;
            foreach (GlassButton item in categories) item.Visible = !scanning;
            for (int i = 0; i < styles.Length; i++) styles[i].Selected = i == (int)Style;
            for (int i = 0; i < categories.Length; i++) categories[i].Selected = shown[i];
            int count = Selected().Length;
            apply.Visible = !scanning;
            apply.Enabled = count > 0;
            summary.Text = scanning ? L.T("正在本地扫描…", "Scanning locally…") : !hasReport ? "" :
                L.T("已选 " + count + " 处", count + " selected") + (languages == 0 ?
                L.T(" · OCR 不可用，仅视觉检测", " · OCR unavailable; visual scan only") : languages == 1 ?
                L.T(" · 单语言 OCR", " · One OCR language") : "");
            Invalidate(true);
        }
    }

    internal static class PrivacyPaint
    {
        internal static void Apply(Bitmap basis, Bitmap target, IEnumerable<Rectangle> boxes, PrivacyStyle style)
        {
            using (var g = Graphics.FromImage(target))
            using (var cache = new EffectCache())
            {
                foreach (Rectangle box in boxes)
                {
                    if (style == PrivacyStyle.Mosaic || style == PrivacyStyle.Blur)
                    {
                        var mark = new Mark { Tool = style == PrivacyStyle.Mosaic ? Tool.Mosaic : Tool.Blur,
                            Start = box.Location, End = new Point(box.Right - 1, box.Bottom - 1),
                            Size = Math.Max(style == PrivacyStyle.Mosaic ? 9 : 12, Math.Min(48, box.Height / 3)) };
                        cache.Draw(g, basis, mark);
                        continue;
                    }
                    if (style == PrivacyStyle.Frost)
                    {
                        using (var fill = new LinearGradientBrush(box, Color.FromArgb(77, 85, 98), Color.FromArgb(42, 47, 57), LinearGradientMode.Vertical))
                            g.FillRectangle(fill, box);
                    }
                    else using (var fill = new SolidBrush(Neighbor(basis, box))) g.FillRectangle(fill, box);
                }
            }
        }

        private static Color Neighbor(Bitmap image, Rectangle box)
        {
            var red = new List<int>();
            var green = new List<int>();
            var blue = new List<int>();
            for (int i = 0; i < 17; i++)
            {
                int x = Math.Min(image.Width - 1, box.Left + box.Width * i / 17);
                int y = Math.Min(image.Height - 1, box.Top + box.Height * i / 17);
                foreach (Point p in new[] { new Point(x, box.Top - 2), new Point(x, box.Bottom + 1),
                    new Point(box.Left - 2, y), new Point(box.Right + 1, y) })
                {
                    if (p.X < 0 || p.X >= image.Width || p.Y < 0 || p.Y >= image.Height) continue;
                    Color color = image.GetPixel(p.X, p.Y);
                    red.Add(color.R); green.Add(color.G); blue.Add(color.B);
                }
            }
            if (red.Count == 0) return Color.White;
            red.Sort(); green.Sort(); blue.Sort();
            int median = red.Count / 2;
            return Color.FromArgb(red[median], green[median], blue[median]);
        }
    }
}
