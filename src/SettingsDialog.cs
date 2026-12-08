using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class SettingsDialog : GlassWindow
    {
        private readonly Hotkeys hotkeys;
        private readonly GlassButton language, close, copy, mail, privacyInfo, checkUpdate;
        private readonly GlassButton[] tabs = new GlassButton[4], themes = new GlassButton[3],
            languages = new GlassButton[2], presets = new GlassButton[4], clear = new GlassButton[4];
        private readonly HotkeyRecorder[] recorders = new HotkeyRecorder[4];
        private readonly TermsView terms;
        private readonly Motion tabMotion = new Motion(), healthMotion = new Motion();
        private int page;
        private float selectedTab, healthGlow;
        private string presetError = "";

        internal SettingsDialog(Hotkeys hotkeys, int page) : base(24)
        {
            this.hotkeys = hotkeys;
            this.page = page;
            selectedTab = page;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Button(() => TabName(index), () => SelectPage(index));
                tabs[i].Quiet = true;
            }
            language = Button(() => "中 / EN", () => Preferences.SetLanguage(L.Chinese ? "en-US" : "zh-CN"));
            close = Button(() => "", Close);
            close.Glyph = "Close";
            close.Round = true;
            string[] themeValues = { "system", "dark", "light" };
            for (int i = 0; i < themes.Length; i++)
            {
                int index = i;
                themes[i] = Button(() => ThemeName(index), () => Preferences.SetTheme(themeValues[index]));
            }
            languages[0] = Button(() => "简体中文", () => Preferences.SetLanguage("zh-CN"));
            languages[1] = Button(() => "English", () => Preferences.SetLanguage("en-US"));
            for (int i = 0; i < recorders.Length; i++)
            {
                int index = i;
                var action = (ShortcutAction)i;
                recorders[i] = new HotkeyRecorder(hotkeys, action);
                recorders[i].Updated += message => Toast.ShowAt(this, message);
                Controls.Add(recorders[i]);
                clear[i] = Button(() => "", () => recorders[index].ClearBinding());
                clear[i].Glyph = "Close";
                presets[i] = Button(() => PresetName(index), () => ApplyPreset(index));
            }
            terms = new TermsView();
            Controls.Add(terms);
            copy = Button(() => L.Contact, CopyEmail);
            copy.Round = true;
            mail = Button(() => "", OpenEmail);
            mail.Glyph = "Mail";
            mail.Round = true;
            privacyInfo = Button(() => L.T("隐私承诺", "Privacy promise"), () => {
                using (var notice = new PrivacyNotice(false)) notice.Present(this);
            });
            checkUpdate = Button(() => L.CheckUpdates, () => UpdateChecker.Check(this));
            Look.Bind(this, delegate {
                Text = L.Brand + " · " + L.T("设置", "Settings");
                language.AccessibleName = L.T("切换到英语", "Switch to Simplified Chinese");
                close.AccessibleName = L.Close;
                mail.AccessibleName = L.T("打开默认邮件应用", "Open default mail app");
                copy.AccessibleName = L.Contact + L.T("，点击复制", ", click to copy");
                for (int i = 0; i < recorders.Length; i++)
                {
                    var action = (ShortcutAction)i;
                    recorders[i].AccessibleName = HotkeyRecorder.Description(action) + " " + hotkeys.Label(action);
                    clear[i].AccessibleName = L.T("清除快捷键：", "Clear shortcut for ") + HotkeyRecorder.Description(action);
                    recorders[i].Invalidate();
                }
                for (int i = 0; i < themes.Length; i++) themes[i].Selected = Preferences.Theme == themeValues[i];
                languages[0].Selected = L.Chinese;
                languages[1].Selected = !L.Chinese;
                terms.RefreshTerms();
                if (IsHandleCreated) MeasureLayout();
                RefreshHealth();
                Invalidate(true);
            });
            ShowPage();
        }

        private GlassButton Button(Func<string> label, Action action)
        {
            var button = Look.Button(label, delegate { action(); }, false);
            Controls.Add(button);
            return button;
        }

        private static string TabName(int tab)
        {
            switch (tab)
            {
                case 0: return L.T("常规", "General");
                case 1: return L.T("快捷键", "Shortcuts");
                case 2: return L.About;
                default: return L.Disclaimer;
            }
        }

        private static string ThemeName(int index)
        {
            switch (index)
            {
                case 0: return L.T("跟随系统", "Follow System");
                case 1: return L.T("深色烟熏玻璃", "Dark Glass");
                default: return L.T("浅色霜白玻璃", "Light Glass");
            }
        }

        private static string PresetName(int index)
        {
            switch (index)
            {
                case 0: return L.T("经典 Ctrl + Alt", "Classic Ctrl + Alt");
                case 1: return L.T("左手 Alt + Q/W/E", "Left Hand Alt + Q/W/E");
                case 2: return L.T("功能键 F1/F2/F3", "Function Keys F1/F2/F3");
                default: return L.T("恢复默认", "Reset Defaults");
            }
        }

        private void ApplyPreset(int index)
        {
            foreach (HotkeyRecorder recorder in recorders) recorder.Stop();
            ShortcutResult result = hotkeys.UsePreset(index == 3 ? 0 : index);
            presetError = HotkeyRecorder.ErrorText(result);
            if (result == ShortcutResult.Ok) Toast.ShowAt(this, L.T("快捷键已更新", "Shortcuts updated"));
            Invalidate();
        }

        protected override bool DragAnywhere { get { return true; } }

        internal void Present(Screen screen)
        {
            OpenAt(new Size(570, 508), screen.WorkingArea, null);
            Show();
        }

        internal void SelectPage(int next)
        {
            if (page == next) return;
            foreach (HotkeyRecorder recorder in recorders) recorder.Stop();
            page = next;
            ShowPage();
            float from = selectedTab;
            tabMotion.Tween(160, t => { selectedTab = from + (next - from) * Motion.EaseOutBack(t); Invalidate(true); });
        }

        private void ShowPage()
        {
            foreach (Control item in themes) item.Visible = page == 0;
            foreach (Control item in languages) item.Visible = page == 0;
            foreach (Control item in presets) item.Visible = page == 1;
            foreach (Control item in clear) item.Visible = page == 1;
            foreach (Control item in recorders) item.Visible = page == 1;
            terms.Visible = page == 3;
            copy.Visible = mail.Visible = page >= 2;
            privacyInfo.Visible = checkUpdate.Visible = page == 2;
            RefreshHealth();
            Invalidate(true);
        }

        private void RefreshHealth()
        {
            if (page == 1 && hotkeys.Unavailable > 0 && Theme.Animate)
                healthMotion.Run(ms => { healthGlow = Motion.PulseSine(ms); Invalidate(Box(20, 67, 530, 35)); return true; });
            else { healthMotion.Stop(); healthGlow = .8F; }
        }

        protected override void MeasureLayout()
        {
            foreach (Control child in Controls) child.Font = Look.Font(12, Dpi, true, false);
            for (int i = 0; i < tabs.Length; i++) Place(tabs[i], 21 + i * 105, 15, 105, 40);
            Place(language, 451, 17, 60, 35);
            Place(close, 518, 17, 33, 35);
            for (int i = 0; i < themes.Length; i++) Place(themes[i], 35 + 166 * i, 147, 156, 41);
            for (int i = 0; i < languages.Length; i++) Place(languages[i], 35 + 166 * i, 284, 156, 41);
            for (int i = 0; i < recorders.Length; i++)
            {
                Place(presets[i], 21 + i * 133, 112, 129, 36);
                Place(recorders[i], 187, 164 + i * 72, 319, 68);
                Place(clear[i], 515, 170 + i * 72, 34, 34);
            }
            Place(terms, 30, 81, 510, 342);
            Place(copy, 130, 444, 268, 34);
            Place(mail, 405, 444, 36, 34);
            Place(privacyInfo, 115, 394, 162, 33);
            Place(checkUpdate, 287, 394, 162, 33);
        }

        private void CopyEmail()
        {
            try
            {
                CaptureClipboard.CopyText(L.Email);
                Toast.ShowAt(this, L.T("已复制邮箱", "Email copied"));
            }
            catch (Exception error) { Look.Error(this, L.T("无法复制邮箱", "Could not copy the email address"), error); }
        }

        private void OpenEmail()
        {
            try { Process.Start(new ProcessStartInfo("mailto:" + L.Email) { UseShellExecute = true }); }
            catch (Exception error) { Look.Error(this, L.T("无法打开邮件应用", "Could not open the mail app"), error); }
        }

        private Rectangle Box(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            PaintTrack(g);
            if (page == 0)
            {
                GlassPaint.Surface(g, Box(20, 84, 530, 129), S(16), Dpi / 96F, true);
                GlassPaint.Surface(g, Box(20, 221, 530, 129), S(16), Dpi / 96F, true);
                Draw(g, L.T("外观", "Appearance"), Box(35, 99, 488, 29), 18, true, Theme.Text, false, false);
                Draw(g, L.T("语言", "Language"), Box(35, 237, 488, 29), 18, true, Theme.Text, false, false);
            }
            if (page == 1)
            {
                int unavailable = hotkeys.Unavailable;
                string status = unavailable == 0 ? L.T("全局快捷键就绪", "Global shortcuts ready") :
                    L.T(unavailable + " 项快捷键未就绪", unavailable + " shortcuts unavailable");
                GlassPaint.Fill(g, Box(20, 72, 530, 29), S(12), Theme.Layer);
                using (var dot = new SolidBrush(unavailable == 0 ? Theme.Rgb(0x30D158) :
                    Color.FromArgb((int)(120 + 135 * healthGlow), Theme.Rgb(0xFF9F0A))))
                    g.FillEllipse(dot, Box(34, 82, 9, 9));
                Draw(g, status, Box(51, 72, 480, 29), 12, true, Theme.Text, false, false);
                for (int i = 0; i < recorders.Length; i++)
                    Draw(g, HotkeyRecorder.Description((ShortcutAction)i), Box(25, 166 + i * 72, 154, 36),
                        13, true, Theme.Text, false, true);
                if (!String.IsNullOrEmpty(presetError))
                    Draw(g, presetError, Box(23, 469, 525, 25), 12, false, Theme.Muted, false, false);
            }
            if (page == 2)
            {
                BrandMark.Draw(g, Box(234, 87, 102, 102), false, true);
                Font heading = Look.Font(34, Dpi, true, false), version = Look.Font(12, Dpi, false, true);
                const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
                int brandWidth = TextRenderer.MeasureText(g, L.Brand, heading, Size.Empty, flags).Width;
                int versionWidth = TextRenderer.MeasureText(g, L.Version, version, Size.Empty, flags).Width;
                int left = S(285) - (brandWidth + versionWidth + S(13)) / 2;
                TextRenderer.DrawText(g, L.Brand, heading, new Rectangle(left, S(208), brandWidth + S(2), S(43)), Theme.Text, flags);
                TextRenderer.DrawText(g, L.Version, version, new Rectangle(left + brandWidth + S(13), S(216), versionWidth + S(2), S(43)),
                    Theme.Muted, flags);
                Draw(g, "Still Joshie.", Box(20, 284, 530, 28), 15, false, Theme.Muted, true, false);
                Draw(g, L.Description, Box(96, 319, 378, 62), 14, false, Theme.Text, true, true);
                Draw(g, L.Copyright, Box(20, 480, 530, 20), 11, false, Theme.Muted, true, false);
            }
        }

        private void PaintTrack(Graphics g)
        {
            GlassPaint.Quality(g);
            GlassPaint.Fill(g, Box(17, 15, 428, 40), S(14), Theme.Hover);
            GlassPaint.Fill(g, Box(21 + (int)Math.Round(selectedTab * 105), 19, 105, 32), S(10), Theme.EditorSegment);
        }

        internal void PaintButtonBacking(Graphics g, Control child, Rectangle clip)
        {
            float scale = Dpi / 96F;
            if (NativeSurface) g.FillRectangle(Brushes.Black, clip);
            else GlassPaint.MatchFill(g, new Rectangle(-child.Left, -child.Top, Width, Height), clip, scale);
            Rectangle card = Rectangle.Empty;
            if (page == 0 && Array.IndexOf(themes, child) >= 0) card = Box(20, 84, 530, 129);
            if (page == 0 && Array.IndexOf(languages, child) >= 0) card = Box(20, 221, 530, 129);
            if (!card.IsEmpty)
            {
                card.Offset(-child.Left, -child.Top);
                GlassPaint.MatchFill(g, card, clip, scale);
            }
            if (Array.IndexOf(tabs, child) < 0) return;
            var state = g.Save();
            g.TranslateTransform(-child.Left, -child.Top);
            PaintTrack(g);
            g.Restore(state);
        }

        private void Draw(Graphics g, string value, Rectangle bounds, int size, bool bold, Color color, bool center, bool wrap)
        {
            TextRenderer.DrawText(g, value, Look.Font(size, Dpi, bold, false), bounds, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping |
                TextFormatFlags.PreserveGraphicsTranslateTransform | (center ? TextFormatFlags.HorizontalCenter : 0) |
                (wrap ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis));
        }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key == Keys.Escape) { Close(); return true; }
            if (key == (Keys.Control | Keys.Tab)) { SelectPage((page + 1) % 4); return true; }
            return base.ProcessCmdKey(ref m, key);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tabMotion.Dispose(); healthMotion.Dispose(); }
            base.Dispose(disposing);
        }
    }
    internal sealed class TermsView : Control
    {
        private string[] paragraphs;
        private int offset, maximum, dragAt, dragStart;
        private Rectangle thumb, track;
        internal TermsView()
        {
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.SupportsTransparentBackColor |
                ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
        }

        internal void RefreshTerms()
        {
            string name = L.Disclaimer;
            if (AccessibleName == name) return;
            var terms = L.Terms;
            paragraphs = new string[terms.Length + 1];
            paragraphs[0] = L.PrivacyPromise;
            Array.Copy(terms, 0, paragraphs, 1, terms.Length);
            AccessibleName = name;
            AccessibleDescription = String.Join(Environment.NewLine + Environment.NewLine, paragraphs);
            offset = 0;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (paragraphs == null) return;
            var g = e.Graphics;
            int dpi = WindowMetrics.For(this);
            int gap = WindowMetrics.Scale(12, dpi);
            int width = Math.Max(1, Width - WindowMetrics.Scale(15, dpi));
            var faces = Look.Font(13, dpi, false, false);
            var flags = TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;
            int leading = Look.Leading(13, dpi), height = 0;
            var lines = new System.Collections.Generic.List<string>[paragraphs.Length];
            for (int i = 0; i < paragraphs.Length; i++)
            {
                lines[i] = new System.Collections.Generic.List<string>();
                string remaining = paragraphs[i];
                while (remaining.Length > 0)
                {
                    int lo = 1, hi = remaining.Length;
                    while (lo < hi)
                    {
                        int middle = (lo + hi + 1) / 2;
                        if (TextRenderer.MeasureText(g, remaining.Substring(0, middle), faces, Size.Empty, flags).Width <= width) lo = middle;
                        else hi = middle - 1;
                    }
                    int length = lo;
                    if (!L.Chinese && lo < remaining.Length)
                    {
                        int word = remaining.LastIndexOf(' ', lo - 1);
                        if (word > 0) length = word;
                    }
                    lines[i].Add(remaining.Substring(0, length));
                    remaining = remaining.Substring(length).TrimStart();
                }
                height += lines[i].Count * leading + gap;
            }
            maximum = Math.Max(0, height - gap - Height);
            offset = Math.Min(offset, maximum);
            int y = -offset;
            foreach (var paragraph in lines)
            {
                foreach (string line in paragraph)
                {
                    TextRenderer.DrawText(g, line, faces, new Rectangle(0, y, width, leading), Theme.Text, flags);
                    y += leading;
                }
                y += gap;
            }

            if (maximum > 0)
            {
                int thickness = WindowMetrics.Scale(4, dpi);
                track = new Rectangle(Width - thickness - 1, 1, thickness, Height - 2);
                int length = Math.Max(gap, Height * track.Height / height);
                thumb = new Rectangle(track.X, track.Y + (track.Height - length) * offset / maximum, thickness, length);
                GlassPaint.Quality(g);
                GlassPaint.Fill(g, track, thickness / 2F, Theme.Line);
                GlassPaint.Fill(g, thumb, thickness / 2F, Theme.Muted);
            }
            else thumb = track = Rectangle.Empty;
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
        }

        private void ScrollTo(int next)
        {
            offset = Math.Max(0, Math.Min(maximum, next));
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollTo(offset - e.Delta * WindowMetrics.Scale(42, WindowMetrics.For(this)) / 120);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button != MouseButtons.Left || track.IsEmpty || e.X < track.X - 5) return;
            if (e.Y < thumb.Top || e.Y >= thumb.Bottom) ScrollTo(offset + (e.Y < thumb.Top ? -Height : Height));
            else { dragAt = e.Y; dragStart = offset; Capture = true; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (Capture && maximum > 0)
                ScrollTo(dragStart + (e.Y - dragAt) * maximum / Math.Max(1, track.Height - thumb.Height));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Capture = false;
        }

        protected override bool IsInputKey(Keys key)
        {
            return key == Keys.Up || key == Keys.Down || key == Keys.Home || key == Keys.End ||
                key == Keys.PageUp || key == Keys.PageDown || base.IsInputKey(key);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up: ScrollTo(offset - WindowMetrics.Scale(22, WindowMetrics.For(this))); break;
                case Keys.Down: ScrollTo(offset + WindowMetrics.Scale(22, WindowMetrics.For(this))); break;
                case Keys.PageUp: ScrollTo(offset - Height); break;
                case Keys.PageDown: ScrollTo(offset + Height); break;
                case Keys.Home: ScrollTo(0); break;
                case Keys.End: ScrollTo(maximum); break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
        }
    }
}
