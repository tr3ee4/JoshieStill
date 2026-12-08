using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JoshieStill
{
    internal static class Theme
    {
        private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        internal static bool Dark { get; private set; }
        internal static bool TrayDark { get; private set; }
        internal static bool Transparency { get; private set; }
        internal static bool Animate { get { return SystemInformation.UIEffectsEnabled && !SystemInformation.HighContrast; } }
        internal static Color Surface { get { return Resolve(0x1C1C1E, 0xF5F5F7, SystemColors.Window); } }
        internal static Color Layer { get { return Resolve(0x28282C, 0xFFFFFF, SystemColors.Control); } }
        internal static Color Canvas { get { return Resolve(0x141416, 0xE6E7EB, SystemColors.AppWorkspace); } }
        internal static Color Text { get { return Resolve(0xF5F5F7, 0x1D1D1F, SystemColors.WindowText); } }
        internal static Color Muted { get { return Resolve(0x98989D, 0x6E6E73, SystemColors.WindowText); } }
        internal static Color Accent { get { return Resolve(0x0A84FF, 0x007AFF, SystemColors.Highlight); } }
        internal static Color Button { get { return Resolve(0x343439, 0xE8E8EC, SystemColors.Control); } }
        internal static Color AccentText { get { return Resolve(0xFFFFFF, 0xFFFFFF, SystemColors.HighlightText); } }
        internal static Color Hover { get { return Dark ? Color.FromArgb(26, Color.White) : Color.FromArgb(15, Color.Black); } }
        internal static Color Line { get { return Dark ? Color.FromArgb(31, Color.White) : Color.FromArgb(20, Color.Black); } }
        internal static Color Inner { get { return Color.FromArgb(Dark ? 41 : 191, Color.White); } }
        internal static Color Outer { get { return Color.FromArgb(107, Color.Black); } }
        internal static Color Selection { get { return Resolve(0x36475D, 0xDCEBFF, SystemColors.Highlight); } }

        internal static Color EditorGlass { get { return Resolve(0x29292E, 0xFFFFFF, SystemColors.Control); } }
        internal static Color EditorTrack { get { return Resolve(0x3B3B42, 0xE6E6EB, SystemColors.ControlDark); } }
        internal static Color EditorSegment { get { return Resolve(0x5A5A65, 0xFFFFFF, SystemColors.ControlLightLight); } }
        internal static Color EditorDivider { get { return Dark ? Color.FromArgb(31, Color.White) : Color.FromArgb(26, Color.Black); } }

        internal static Color Rgb(int rgb) { return Color.FromArgb(rgb | unchecked((int)0xFF000000)); }

        private static Color Resolve(int dark, int light, Color highContrast)
        {
            return SystemInformation.HighContrast ? highContrast : Rgb(Dark ? dark : light);
        }

        internal static void Refresh()
        {
            bool appsDark = false;
            TrayDark = true;
            Transparency = false;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Personalize))
                {
                    if (key != null)
                    {
                        appsDark = (int)key.GetValue("AppsUseLightTheme", 1) == 0;
                        TrayDark = (int)key.GetValue("SystemUsesLightTheme", 0) == 0;
                        Transparency = (int)key.GetValue("EnableTransparency", 1) != 0;
                    }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (InvalidCastException) { }
            Dark = Preferences.Theme == "dark" || Preferences.Theme == "system" && appsDark;
            Transparency = Transparency && !SystemInformation.HighContrast && !SystemInformation.TerminalServerSession;
        }
    }

    internal static class Look
    {
        private static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();
        internal static Font Body { get { return Font(13, 96, false, false); } }
        internal static Font Small { get { return Font(12, 96, false, false); } }
        internal static Font Bold { get { return Font(13, 96, true, false); } }
        internal static Color Background { get { return Theme.Surface; } }
        internal static Color Paper { get { return Theme.Layer; } }
        internal static Color Ink { get { return Theme.Text; } }
        internal static Color Muted { get { return Theme.Muted; } }
        internal static Color Canvas { get { return Theme.Canvas; } }
        internal static Color Line { get { return Theme.Rgb(Theme.Dark ? 0x515157 : 0xC9C9CE); } }

        internal static Font Font(int pixels, int dpi, bool bold, bool mono)
        {
            string key = String.Format("{0}/{1}/{2}/{3}/{4}", pixels, dpi, bold, mono, L.Chinese);
            Font font;
            if (Fonts.TryGetValue(key, out font)) return font;

            // Unified cross-script stack (calibrated 2026-12-08): HarmonyOS Sans SC first so Latin
            // and CJK share one typeface with aligned baselines where installed; Segoe UI Variable
            // was dropped — variable fonts render soft under GDI+ and its Latin cap height steps
            // against CJK face boxes. Titles (>= 20px) and bold text take the Semibold weight.
            string[] families = mono ? new[] { "Cascadia Mono", "Consolas", "Courier New" } :
                new[] { "HarmonyOS Sans SC", "MiSans", "Microsoft YaHei UI", "PingFang SC", "Source Han Sans SC", "Segoe UI" };
            foreach (string family in families)
            {

                if ((bold || pixels >= 20) && !mono)
                {
                    font = new Font(family + " Semibold", pixels * dpi / 96F, FontStyle.Regular, GraphicsUnit.Pixel);
                    if (font.Name.Equals(family + " Semibold", StringComparison.OrdinalIgnoreCase)) return Fonts[key] = font;
                    font.Dispose();
                }
                font = new Font(family, pixels * dpi / 96F, FontStyle.Regular, GraphicsUnit.Pixel);
                if (font.Name.StartsWith(family, StringComparison.OrdinalIgnoreCase) || family == families[families.Length - 1])
                    return Fonts[key] = font;
                font.Dispose();
            }
            throw new InvalidOperationException();
        }

        internal static int Leading(int pixels, int dpi) { return (int)Math.Ceiling(pixels * 1.45F * dpi / 96F); }

        internal static void DisposeFonts()
        {
            foreach (Font font in Fonts.Values) font.Dispose();
            Fonts.Clear();
        }

        internal static GlassButton Button(string text, EventHandler click, bool primary)
        {
            var button = new GlassButton { Text = text, Primary = primary, Font = Bold, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 0, 10, 0), Margin = new Padding(2) };
            if (click != null) button.Click += click;
            return button;
        }

        internal static GlassButton Button(Func<string> label, EventHandler click, bool primary)
        {
            var button = Button(label(), click, primary);
            Bind(button, delegate { button.Text = label(); });
            return button;
        }

        internal static void Bind(Control control, Action update)
        {
            EventHandler refresh = delegate { if (!control.IsDisposed) update(); };
            Preferences.Changed += refresh;
            control.Disposed += delegate { Preferences.Changed -= refresh; };
            update();
        }

        internal static Label Label(string text, Font font, Color color)
        {
            return new Label { Text = text, Font = font, ForeColor = color, AutoSize = true,
                Margin = new Padding(0), UseMnemonic = false };
        }

        internal static FlowLayoutPanel Row(bool rightToLeft)
        {
            return new BufferedRow { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false, Dock = DockStyle.Fill, Margin = new Padding(0),
                FlowDirection = rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight };
        }

        internal static void Error(IWin32Window window, string action, Exception error)
        {
            Toast.ShowAt(window as Form, action + " · " + error.Message);
        }
    }

    internal static class GlassPaint
    {
        internal static GraphicsPath Round(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return path;
            float d = 2 * Math.Min(radius, Math.Min(r.Width, r.Height) / 2);
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static void Quality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }

        internal static void Fill(Graphics g, RectangleF r, float radius, Color color)
        {
            using (var path = Round(r, radius))
            using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
        }

        internal static void Surface(Graphics g, Rectangle bounds, float radius, float unit, bool fill)
        {
            if (bounds.Width <= 4 * unit || bounds.Height <= 4 * unit) return;
            Quality(g);
            var r = new RectangleF(bounds.X + unit * 0.5F, bounds.Y + unit * 0.5F,
                bounds.Width - unit, bounds.Height - unit);
            if (fill)
            {
                using (var path = Round(r, radius))
                using (var brush = new LinearGradientBrush(r, Theme.Layer, Theme.Surface, LinearGradientMode.Vertical))
                    g.FillPath(brush, path);
            }
            using (var path = Round(r, radius))
            using (var pen = new Pen(Theme.Outer, unit)) g.DrawPath(pen, path);
            r.Inflate(-unit, -unit);
            using (var path = Round(r, radius - unit))

            using (var rim = new LinearGradientBrush(r, Color.FromArgb(Theme.Dark ? 56 : 224, Color.White),
                Color.FromArgb(Theme.Dark ? 10 : 71, Color.White), LinearGradientMode.Vertical))
            using (var pen = new Pen(rim, unit)) g.DrawPath(pen, path);
        }

        internal static void MatchFill(Graphics g, Rectangle area, Rectangle clip, float unit)
        {
            var inside = new RectangleF(area.X + unit * .5F, area.Y + unit * .5F, Math.Max(1, area.Width - unit),
                Math.Max(1, area.Height - unit));
            using (var fill = new LinearGradientBrush(inside, Theme.Layer, Theme.Surface, LinearGradientMode.Vertical))
                g.FillRectangle(fill, clip);
        }

        internal static Rectangle Contain(Rectangle r, Rectangle work)
        {
            r.X = Math.Max(work.Left, Math.Min(r.X, work.Right - r.Width));
            r.Y = Math.Max(work.Top, Math.Min(r.Y, work.Bottom - r.Height));
            return r;
        }
    }
}
