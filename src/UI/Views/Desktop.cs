using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

[assembly: System.Reflection.AssemblyTitle("Joshie Still")]
[assembly: System.Reflection.AssemblyProduct("Joshie Still")]
[assembly: System.Reflection.AssemblyCopyright("© 2026 Joshie")]
[assembly: System.Reflection.AssemblyVersion(JoshieStill.L.AssemblyVersion)]
[assembly: System.Reflection.AssemblyFileVersion(JoshieStill.L.AssemblyVersion)]
[assembly: System.Reflection.AssemblyInformationalVersion(JoshieStill.L.Version)]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]

namespace JoshieStill
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Preferences.Load();
            Theme.Refresh();
            Application.AddMessageFilter(new WheelRouter());
            bool first;
            using (var instance = new Mutex(true, "Local\\JoshieStill.Capture.1", out first))
            {
                if (!first)
                {
                    Toast.ShowAt(null, L.T("Joshie Still 已在运行，可从托盘打开。", "Joshie Still is already running. Open it from the tray."));
                    using (var wait = new Timer { Interval = 1650 })
                    {
                        wait.Tick += delegate { wait.Stop(); Application.ExitThread(); };
                        wait.Start();
                        Application.Run();
                    }
                    Look.DisposeFonts();
                    return;
                }
                try { using (var home = new Home()) Application.Run(home); }
                finally { Look.DisposeFonts(); }
            }
        }
    }

    internal static class Native
    {
        internal const int HotkeyMessage = 0x0312;

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool BitBlt(IntPtr dest, int dx, int dy, int width, int height,
            IntPtr src, int sx, int sy, uint rasterOperation);

        internal static void CopyDesktop(Graphics graphics, Rectangle area)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                IntPtr destination = graphics.GetHdc();
                try
                {
                    const uint sourceCopy = 0x00CC0020;
                    const uint captureLayered = 0x40000000;
                    if (!BitBlt(destination, 0, 0, area.Width, area.Height, screen, area.X, area.Y,
                        sourceCopy | captureLayered))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                finally { graphics.ReleaseHdc(destination); }
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }
    }

    internal sealed class Home : GlassWindow
    {
        private readonly Hotkeys hotkeys = new Hotkeys();
        private readonly List<Editor> editors = new List<Editor>();
        private readonly List<PinWindow> pins = new List<PinWindow>();
        private readonly NotifyIcon tray;
        private readonly Icon appIcon;
        private readonly GlassCard regionCard, longCard, stitchCard;
        private readonly GlassButton regionButton, longButton, stitchButton, openButton, aboutButton, closeButton;
        private readonly TrayMenu trayMenu;
        private readonly PrivacyBadge privacyBadge;
        private readonly GlassHints privacyHint = new GlassHints();
        private Icon trayIcon;
        private bool trayWasDark, refreshPending, cleanedUp;
        private int traySize;
        private SettingsDialog about;
        private StitchStudio studio;
        private bool busy, quitting;
        private LongCapture session;
        private List<Form> hidden;
        private Form origin;

        internal Home() : base(32)
        {
            Text = L.Brand;
            ShowInTaskbar = true;
            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
            Icon = appIcon;
            regionCard = new GlassCard { Radius = 16 };
            longCard = new GlassCard { Radius = 16 };
            stitchCard = new GlassCard { Radius = 16 };
            stitchCard.Paint += delegate(object sender, PaintEventArgs e) {
                DrawLabel(e.Graphics, L.Stitch, 13, 10, 280, 26, 17, true, Theme.Text);
                DrawLabel(e.Graphics, L.T("导入多图，调整接缝与设备栏", "Import images and adjust seams and device bars"),
                    13, 39, 369, 19, 12, false, Theme.Muted);
                // v1.2.1: complete the A / L / S keycap sequence under the studio button.
                string[] caps = hotkeys.Get(ShortcutAction.Stitch).Caps(false);
                int kx = Math.Max(S(8), stitchCard.Width - S(12) - Keycaps.Width(caps, Dpi, true));
                Keycaps.Draw(e.Graphics, caps, kx, S(45), Dpi, true);
            };
            stitchButton = Look.Button(() => L.T("打开拼接工作台", "Open Studio"), delegate { OpenStudio(); }, false);
            stitchButton.MiniGlyph = "StitchV";
            stitchCard.Controls.Add(stitchButton);
            hotkeys.Invoked += OnShortcut;
            regionCard.Paint += delegate(object sender, PaintEventArgs e) {
                DrawCard(e.Graphics, L.T("框选截图", "Region capture"),
                    L.T("框选后复制、贴图或编辑", "Select, then copy, pin, or edit"), ShortcutAction.Region, regionCard.Width);
            };
            longCard.Paint += delegate(object sender, PaintEventArgs e) {
                DrawCard(e.Graphics, L.T("滚动长截图", "Scrolling capture"),
                    L.T("自动或手动滚动拼接", "Stitch with automatic or manual scrolling"), ShortcutAction.Scroll, longCard.Width);
            };
            regionButton = Look.Button(() => L.T("开始框选", "Select Region"), delegate { StartCapture(false, this); }, true);
            longButton = Look.Button(() => L.T("开始长截图", "Start Scrolling Capture"), delegate { ToggleLong(); }, false);
            openButton = Look.Button(() => L.Open, delegate { OpenImage(this); }, false);
            aboutButton = Look.Button(() => L.T("设置", "Settings"), delegate { ShowSettings(0); }, false);
            closeButton = Look.Button("", delegate { Close(); }, false);
            closeButton.Glyph = "Close";
            closeButton.Round = true;
            regionCard.Controls.Add(regionButton);
            longCard.Controls.Add(longButton);
            Controls.AddRange(new Control[] { regionCard, longCard, stitchCard, openButton, aboutButton, closeButton });

            privacyBadge = new PrivacyBadge();
            Controls.Add(privacyBadge);
            privacyHint.Add(privacyBadge, () => L.T("截屏、脱敏和拼接均在本地运行。仅手动检查更新会联网。",
                "Capture and editing stay local. Update checks run only when requested."));
            trayMenu = new TrayMenu();
            trayMenu.Add(() => L.T("打开 Joshie Still", "Open Joshie Still"), ShowHome);
            MenuShortcut(ShortcutAction.Region, () => L.T("框选截图", "Region Capture"), () => StartCapture(false, this));
            MenuShortcut(ShortcutAction.Scroll, () => L.T("滚动长截图", "Scrolling Capture"), ToggleLong);
            MenuShortcut(ShortcutAction.ClipboardPin, () => L.T("剪贴板贴图", "Pin Clipboard Image"), PinClipboard);
            var cancelScroll = MenuShortcut(ShortcutAction.CancelScroll, () => L.T("取消长截图", "Cancel Scroll Capture"), () => { if (session != null) session.Cancel(); });
            MenuShortcut(ShortcutAction.Stitch, () => L.T("图片拼接", "Image Stitching"), OpenStudio);
            trayMenu.Opening += delegate { cancelScroll.Enabled = session != null; };
            trayMenu.Add(() => L.Open, delegate { OpenImage(this); });
            trayMenu.Add(() => L.Stitch, OpenStudio);
            trayMenu.Items.Add(new ToolStripSeparator());
            var appearance = trayMenu.Add(() => L.T("外观", "Appearance"), null);
            trayMenu.AddChoice(appearance, () => L.T("跟随系统", "Follow System"), () => Preferences.Theme == "system", () => Preferences.SetTheme("system"));
            trayMenu.AddChoice(appearance, () => L.T("深色烟熏玻璃", "Dark Glass"), () => Preferences.Theme == "dark", () => Preferences.SetTheme("dark"));
            trayMenu.AddChoice(appearance, () => L.T("浅色霜白玻璃", "Light Glass"), () => Preferences.Theme == "light", () => Preferences.SetTheme("light"));
            var language = trayMenu.Add(() => L.T("语言", "Language"), null);
            trayMenu.AddChoice(language, () => "简体中文", () => L.Chinese, () => Preferences.SetLanguage("zh-CN"));
            trayMenu.AddChoice(language, () => "English", () => !L.Chinese, () => Preferences.SetLanguage("en-US"));
            trayMenu.Add(() => L.T("设置", "Settings"), () => ShowSettings(0));
            trayMenu.Add(() => L.T("快捷键设置", "Shortcut Settings"), () => ShowSettings(1));
            trayMenu.Add(() => L.About + " " + L.Brand, () => ShowSettings(2));
            trayMenu.Add(() => L.Disclaimer, () => ShowSettings(3));
            trayMenu.Add(() => L.CheckUpdates, () => UpdateChecker.Check(this));
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Add(() => L.T("退出", "Quit"), Quit);
            tray = new NotifyIcon { Text = L.Brand + " " + L.Version, ContextMenuStrip = trayMenu };
            tray.DoubleClick += delegate { ShowHome(); };
            tray.Visible = true;
            Preferences.SaveFailed += ReportPreferenceError;
            Look.Bind(this, delegate {
                closeButton.AccessibleName = L.Close;
                RefreshTrayIcon();
                if (IsHandleCreated) MeasureLayout();
            });
            OpenAt(new Size(584, 441), Screen.FromPoint(Cursor.Position).WorkingArea, null);
        }

        protected override bool DragAnywhere { get { return true; } }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // One silent update check, 3s after the window first appears (v1.2.1 bridge).
            var updateTimer = new System.Windows.Forms.Timer { Interval = 3000 };
            updateTimer.Tick += delegate
            {
                updateTimer.Stop();
                updateTimer.Dispose();
                if (!IsDisposed && !quitting) UpdateChecker.CheckSilent(this);
            };
            updateTimer.Start();
            if (!Preferences.PrivacyAcknowledged)
                BeginInvoke((MethodInvoker)delegate {
                    if (IsDisposed || Preferences.PrivacyAcknowledged || busy || quitting) return;
                    using (var notice = new PrivacyNotice(true)) notice.Present(this);
                });
        }

        protected override void MeasureLayout()
        {
            Place(regionCard, 16, 92, 270, 150);
            Place(longCard, 298, 92, 270, 150);
            Place(regionButton, 12, 69, 246, 34);
            Place(longButton, 12, 69, 246, 34);
            Place(stitchCard, 16, 251, 552, 68);
            Place(stitchButton, 388, 10, 152, 34);
            Place(openButton, 16, 330, 122, 34);
            Place(aboutButton, 145, 330, 78, 34);
            Place(closeButton, 532, 22, 34, 32);
            Place(privacyBadge, 16, 402, 295, 21);
            foreach (Control button in new[] { regionButton, longButton, stitchButton, openButton, aboutButton, closeButton })
                button.Font = Look.Font(13, Dpi, true, false);
        }

        private void DrawCard(Graphics g, string title, string caption, ShortcutAction action, int width)
        {
            DrawLabel(g, title, 13, 12, 245, 26, 17, true, Theme.Text);
            DrawLabel(g, caption, 13, 40, 247, 19, 12, false, Theme.Muted);
            string[] caps = hotkeys.Get(action).Caps(false);
            int x = Math.Max(S(8), width - S(12) - Keycaps.Width(caps, Dpi, true));
            Keycaps.Draw(g, caps, x, S(115), Dpi, true);
        }

        private ToolStripMenuItem MenuShortcut(ShortcutAction action, Func<string> label, Action activate)
        {
            var item = trayMenu.Add(label, activate);
            Look.Bind(trayMenu, () => item.ShortcutKeyDisplayString = hotkeys.Label(action));
            return item;
        }

        private void DrawLabel(Graphics g, string text, int x, int y, int width, int height, int size, bool bold, Color color)
        {
            TextRenderer.DrawText(g, text, Look.Font(size, Dpi, bold, false),
                new Rectangle(S(x), S(y), S(width), S(height)), color, TextFormatFlags.NoPadding |
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.PreserveGraphicsTranslateTransform);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            BrandMark.Draw(e.Graphics, new Rectangle(S(24), S(22), S(48), S(48)), false, true);
            DrawLabel(e.Graphics, L.Brand, 83, 19, 356, 35, 29, true, Theme.Text);
            // v1.2.1 PREVIEW badge: ice-blue capsule right after the brand title.
            // Look.Font hands out cache-owned fonts (released centrally by Look.DisposeFonts).
            // Never wrap them in using: disposing a cached font makes the next MeasureText throw.
            Font titleFont = Look.Font(29, Dpi, true, false);
            Font badgeFont = Look.Font(11, Dpi, true, true);
            {
                string badge = L.Version + " · PREVIEW";
                int titleWidth = TextRenderer.MeasureText(L.Brand, titleFont).Width;
                int badgeWidth = TextRenderer.MeasureText(badge, badgeFont).Width + S(16);
                var badgeRect = new RectangleF(S(83) + titleWidth + S(10), S(26), badgeWidth, S(22));
                using (var path = GlassPaint.Round(badgeRect, S(11)))
                using (var fill = new SolidBrush(Color.FromArgb(31, Theme.Rgb(0x38BDF8))))
                    e.Graphics.FillPath(fill, path);
                TextRenderer.DrawText(e.Graphics, badge, badgeFont, Rectangle.Round(badgeRect),
                    Theme.Dark ? Theme.Rgb(0x38BDF8) : Theme.Rgb(0x0284C7),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            DrawLabel(e.Graphics, L.T("截图、标注、贴图", "Capture, annotate, and pin"), 84, 54, 345, 20, 13, false, Theme.Muted);
            string text = hotkeys.Unavailable == 0
                ? L.T("剪贴板贴图", "Pin clipboard image") + (hotkeys.Get(ShortcutAction.ClipboardPin).Disabled ? "" :
                    "   ·   " + hotkeys.Label(ShortcutAction.ClipboardPin))
                : L.T("部分快捷键被占用，可在设置中更改。", "Some shortcuts are unavailable. Change them in Settings.");
            DrawLabel(e.Graphics, text, 18, 373, 460, 23, 12, false, Theme.Muted);
            TextRenderer.DrawText(e.Graphics, L.Version, Look.Font(11, Dpi, false, true), new Rectangle(S(475), S(373), S(85), S(23)),
                Theme.Muted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private void RefreshTrayIcon()
        {
            int size = WindowMetrics.TrayIconSize();
            if (trayIcon != null && trayWasDark == Theme.TrayDark && traySize == size) return;
            Icon old = trayIcon;
            trayWasDark = Theme.TrayDark;
            traySize = size;
            trayIcon = BrandMark.TrayIcon(size, trayWasDark);
            tray.Icon = trayIcon;
            if (old != null) old.Dispose();
        }

        private void ReportPreferenceError(Exception error)
        {
            Look.Error(Visible ? this : null, L.T("无法保存偏好设置", "Could not save preferences"), error);
        }

        private void ShowSettings(int page)
        {
            if (busy || quitting) return;
            if (about == null || about.IsDisposed)
            {
                about = new SettingsDialog(hotkeys, page);
                about.Present(Screen.FromPoint(Cursor.Position));
            }
            else
            {
                about.SelectPage(page);
                about.Activate();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            hotkeys.Attach(Handle);
            Invalidate();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            hotkeys.Detach();
            base.OnHandleDestroyed(e);
        }

        private void OnShortcut(ShortcutAction action)
        {
            switch (action)
            {
                case ShortcutAction.Region: StartCapture(false, ActiveForm); break;
                case ShortcutAction.Scroll: ToggleLong(); break;
                case ShortcutAction.ClipboardPin: PinClipboard(); break;
                case ShortcutAction.CancelScroll: if (session != null) session.Cancel(); break;
                case ShortcutAction.Stitch: OpenStudio(); break;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Native.HotkeyMessage) hotkeys.Dispatch(message.WParam);
            if ((message.Msg == 0x001A || message.Msg == 0x007E || message.Msg == 0x0015)
                && IsHandleCreated && !refreshPending && !quitting)
            {
                refreshPending = true;
                BeginInvoke((MethodInvoker)delegate {
                    refreshPending = false;
                    if (!IsDisposed && !quitting) Preferences.Refresh();
                });
            }
            base.WndProc(ref message);
        }

        private void ToggleLong()
        {
            if (session != null) session.Complete();
            else StartCapture(true, ActiveForm);
        }

        private void ShowHome()
        {
            if (busy || quitting) return;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }

        private void Quit()
        {
            quitting = true;
            if (session != null) session.Cancel();
            foreach (Editor editor in editors.ToArray()) editor.Close();
            foreach (PinWindow pin in pins.ToArray()) pin.Close();
            if (about != null) about.Close();
            if (studio != null) studio.Close();
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !cleanedUp)
            {
                cleanedUp = true;
                Preferences.SaveFailed -= ReportPreferenceError;
                privacyHint.Dispose();
                if (session != null) { session.Dispose(); session = null; }
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
                if (trayMenu != null) trayMenu.Dispose();
                if (trayIcon != null) trayIcon.Dispose();
                if (about != null) about.Dispose();
                if (studio != null) studio.Dispose();
                hotkeys.Dispose();
                foreach (PinWindow pin in pins.ToArray()) pin.Dispose();
                foreach (Editor editor in editors.ToArray()) editor.Dispose();
                if (appIcon != null) appIcon.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OpenStudio()
        {
            if (busy || quitting) return;
            if (studio != null && !studio.IsDisposed) { studio.Show(); studio.Activate(); return; }
            studio = new StitchStudio(ShowEditor);
            studio.Icon = appIcon;
            studio.Present();
        }

        internal void OpenImage(Form owner)
        {
            if (busy || quitting) return;
            using (var dialog = new OpenFileDialog { Title = L.Open,
                Filter = L.T("图片", "Images") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|" + L.T("所有文件", "All files") + "|*.*" })
            {
                if (dialog.ShowDialog(owner.Visible ? owner : null) != DialogResult.OK) return;
                try { ShowEditor(Imaging.Read(dialog.FileName)); }
                catch (Exception error) { Look.Error(owner, L.T("无法打开图片", "Could not open the image"), error); }
            }
        }

        private void ShowEditor(Bitmap bitmap)
        {
            Editor editor = null;
            try
            {
                editor = new Editor(bitmap, appIcon, StartCapture, OpenImage, PinImage, PinClipboard, hotkeys, OpenStudio);
                editors.Add(editor);
                editor.FormClosed += delegate { editors.Remove(editor); };
                editor.Show();
                editor.Activate();
            }
            catch
            {
                if (editor != null)
                {
                    editors.Remove(editor);
                    editor.Dispose();
                }
                else bitmap.Dispose();
                throw;
            }
        }

        private void PinImage(Bitmap snapshot)
        {
            PinWindow pin = null;
            try
            {
                pin = new PinWindow(snapshot, ShowEditor);
                pins.Add(pin);
                pin.FormClosed += delegate { pins.Remove(pin); };
                pin.Show();
            }
            catch (Exception error)
            {
                if (pin != null) { pins.Remove(pin); pin.Dispose(); }
                else snapshot.Dispose();
                Look.Error(ActiveForm, L.T("无法创建贴图", "Could not pin the image"), error);
            }
        }

        private void PinClipboard()
        {
            if (busy || quitting) return;
            try
            {
                Bitmap snapshot = Imaging.ClipboardImage();
                if (snapshot == null) Toast.ShowAt(ActiveForm, L.T("剪贴板中没有图像", "No image on the clipboard"));
                else PinImage(snapshot);
            }
            catch (Exception error) { Look.Error(ActiveForm, L.T("无法读取剪贴板图像", "Could not read the clipboard image"), error); }
        }

        private async void StartCapture(bool longMode, Form requestedOrigin)
        {
            if (busy || quitting) return;
            busy = true;
            Toast.Dismiss();
            hidden = new List<Form>();
            origin = requestedOrigin;
            if (Visible) hidden.Add(this);
            foreach (Editor editor in editors)
                if (editor.Visible) hidden.Add(editor);
            foreach (PinWindow pin in pins) if (pin.Visible) hidden.Add(pin);
            if (about != null && about.Visible) hidden.Add(about);
            if (studio != null && studio.Visible) hidden.Add(studio);
            foreach (Form form in hidden) form.Hide();
            Bitmap result = null;
            CaptureAction action = CaptureAction.Edit;
            try
            {
                await Task.Delay(180);
                if (quitting) return;
                Rectangle desktop = SystemInformation.VirtualScreen;
                using (Bitmap view = Imaging.Capture(desktop))
                using (var selector = new RegionSelector(view, desktop, longMode))
                {
                    if (selector.ShowDialog() != DialogResult.OK) return;
                    action = selector.Action;
                    Rectangle region = selector.Selection;
                    if (!longMode && action == CaptureAction.Copy) return;
                    result = selector.TakeImage();
                    region.Offset(desktop.Location);
                    if (longMode)
                    {
                        session = new LongCapture(region, result, CompleteCapture);
                        session.Start();
                        result.Dispose();
                        result = null;
                        return;
                    }
                }
            }
            catch (Exception error)
            {
                if (session != null)
                {
                    session.Dispose();
                    session = null;
                }
                if (result != null) { result.Dispose(); result = null; }
                Look.Error(null, L.T("截图失败", "Capture failed"), error);
            }
            finally
            {
                if (session == null) FinishSelection(result, action);
            }
        }

        private void FinishSelection(Bitmap image, CaptureAction action)
        {
            if (image == null || action == CaptureAction.Edit || quitting) { CompleteCapture(image, null); return; }
            CompleteCapture(null, null);
            try
            {
                switch (action)
                {
                    case CaptureAction.Pin:
                        PinImage(image);
                        image = null;
                        break;
                    case CaptureAction.Save:
                        string path;
                        if (Imaging.SaveDialog(ActiveForm, image, out path))
                            Toast.ShowAt(ActiveForm, L.T("已保存 ", "Saved ") + System.IO.Path.GetFileName(path));
                        break;
                }
            }
            catch (Exception error) { Look.Error(ActiveForm, L.T("无法处理截图", "Could not process the capture"), error); }
            finally { if (image != null) image.Dispose(); }
        }

        private void CompleteCapture(Bitmap image, Exception error)
        {
            if (session != null)
            {
                session.Dispose();
                session = null;
            }
            if (busy)
            {
                busy = false;
                if (!quitting)
                {
                    foreach (Form form in hidden)
                        if (!form.IsDisposed) form.Show();
                    if (origin != null && origin.Visible && !origin.IsDisposed) origin.Activate();
                }
                hidden = null;
                origin = null;
            }
            if (quitting)
            {
                if (image != null) image.Dispose();
                return;
            }
            if (error != null) Look.Error(Visible ? this : null, L.T("长截图失败", "Scrolling capture failed"), error);
            if (image == null) return;
            try { ShowEditor(image); }
            catch (Exception openError) { Look.Error(Visible ? this : null, L.T("无法打开编辑器", "Could not open the editor"), openError); }
        }
    }

}
