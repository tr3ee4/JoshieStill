using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JoshieStill
{
    internal static class ScrollInput
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int X, Y, Wheel;
            public uint Flags, Time;
            public UIntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint Type;
            public MouseInput Mouse;
        }

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint count, ref Input input, int size);
        [DllImport("user32.dll")]
        internal static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll")]
        internal static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);
        [DllImport("dwmapi.dll")]
        internal static extern int DwmFlush();

        internal static IntPtr RootAt(Point point)
        {
            IntPtr hwnd = WindowFromPoint(point);
            return hwnd == IntPtr.Zero ? IntPtr.Zero : GetAncestor(hwnd, 2);
        }

        internal static bool Exclude(IntPtr handle)
        {
            return GlassBackdrop.Build >= 19041 && SetWindowDisplayAffinity(handle, 0x11);
        }

        internal static bool Down(int amount)
        {
            var input = new Input { Mouse = new MouseInput { Wheel = -amount, Flags = 0x0800 } };
            return SendInput(1, ref input, Marshal.SizeOf(typeof(Input))) == 1;
        }
    }

    internal sealed class ScrollMouseWatcher : IDisposable
    {
        private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int type, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr kind, IntPtr packet);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);
        private IntPtr handle;
        private readonly HookProc callback;

        internal ScrollMouseWatcher(Action manual)
        {
            callback = delegate(int code, IntPtr message, IntPtr data) {
                int kind = message.ToInt32();
                if (code >= 0 && (kind == 0x020A || kind == 0x0201 || kind == 0x0204) && (Marshal.ReadInt32(data, 12) & 1) == 0)
                    manual();
                return CallNextHookEx(handle, code, message, data);
            };
            handle = SetWindowsHookEx(14, callback, GetModuleHandle(null), 0);
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) { UnhookWindowsHookEx(handle); handle = IntPtr.Zero; }
        }
    }

    internal sealed class LongCapture : IDisposable
    {
        private readonly Rectangle area;
        private readonly Stitch stitch;
        private readonly List<ScrollFrame> accepted = new List<ScrollFrame>();
        private readonly Timer timer = new Timer { Interval = 130 };
        private readonly Timer wheelPulse = new Timer { Interval = 38 };
        private int wheelLeft;
        private readonly Action<Bitmap, Exception> done;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private ScrollFrame observed;
        private bool attempted, ended, limited, automatic, needsSample, manualInput, spaceDown, escapeDown;
        private int stationaryWheels;
        private int footer;
        private long nextWheel;
        private Point automaticPointer;
        private IntPtr target;
        private CaptureBar bar;
        private ScrollOutline outline;
        private KeyListener keys;
        private ScrollMouseWatcher mouse;
        private bool barExcluded;
        private bool inside;

        internal LongCapture(Rectangle area, Bitmap initial, Action<Bitmap, Exception> completed)
        {
            this.area = area;
            done = completed;
            accepted.Add(new ScrollFrame(initial));
            stitch = new Stitch(initial);
            timer.Tick += Tick;
            wheelPulse.Tick += Pulse;
        }

        internal int Count { get { return stitch.Count; } }
        internal int Height { get { return stitch.Height; } }
        internal bool Automatic { get { return automatic; } }
        internal bool CanUndo { get { return accepted.Count > 1; } }

        internal void DrawPreview(Graphics g, Rectangle target)
        {
            float factor = Math.Min((float)target.Width / area.Width, (float)target.Height / stitch.Height);
            int w = Math.Max(2, (int)(area.Width * factor)), h = Math.Max(2, (int)(stitch.Height * factor));
            stitch.Draw(g, new Rectangle(target.Left + (target.Width - w) / 2, target.Top + (target.Height - h) / 2, w, h));
        }

        internal void Start()
        {
            bar = new CaptureBar(this);
            bar.Bounds = FindBarLocation();
            inside = bar.Bounds.IntersectsWith(area);
            outline = new ScrollOutline(area);
            outline.Show();
            bar.Show();
            barExcluded = ScrollInput.Exclude(bar.Handle);
            keys = new KeyListener(Shortcut);
            Status(() => L.T("向下滚动，或开启自动滚屏", "Scroll down or start Auto Scroll"));
            timer.Start();
        }

        private bool Shortcut(Keys key, bool down)
        {
            if (ended) return false;
            if (key == Keys.Escape)
            {
                if (down && !escapeDown) bar.BeginInvoke((MethodInvoker)Cancel);
                escapeDown = down;
                return true;
            }
            if (key != Keys.Space || (!spaceDown && !area.Contains(Cursor.Position))) return false;
            if (down && !spaceDown) bar.BeginInvoke((MethodInvoker)Snapshot);
            spaceDown = down;
            return true;
        }

        private Rectangle FindBarLocation()
        {
            Screen first = Screen.FromRectangle(area);
            var screens = new List<Screen> { first };
            foreach (Screen screen in Screen.AllScreens)
                if (screen.Bounds != first.Bounds) screens.Add(screen);

            foreach (Screen screen in screens)
            {
                Rectangle work = screen.WorkingArea;
                int dpi = WindowMetrics.At(new Point(work.Left + work.Width / 2, work.Top + work.Height / 2));
                int m = WindowMetrics.Scale(9, dpi);
                work.Inflate(-m, -m);
                Size size = new Size(WindowMetrics.Scale(360, dpi), WindowMetrics.Scale(156, dpi));
                int x = Math.Max(work.Left, Math.Min(area.Left, work.Right - size.Width));
                int y = Math.Max(work.Top, Math.Min(area.Top, work.Bottom - size.Height));
                var locations = new[] { new Point(area.Right + m, y), new Point(area.Left - size.Width - m, y),
                    new Point(x, area.Bottom + m), new Point(x, area.Top - m - size.Height),
                    new Point(work.Left, work.Top), new Point(work.Right - size.Width, work.Bottom - size.Height) };
                foreach (Point point in locations)
                {
                    var bounds = new Rectangle(point, size);
                    if (work.Contains(bounds) && !area.IntersectsWith(bounds)) return bounds;
                }
            }

            Rectangle safe = first.WorkingArea;
            int scale = WindowMetrics.At(new Point(safe.Left + safe.Width / 2, safe.Top + safe.Height / 2));
            int pad = WindowMetrics.Scale(10, scale);
            Size compact = new Size(Math.Min(safe.Width, WindowMetrics.Scale(360, scale)),
                Math.Min(safe.Height, WindowMetrics.Scale(156, scale)));
            int left = Cursor.Position.X > safe.Left + safe.Width / 2 ? safe.Left + pad : safe.Right - compact.Width - pad;
            return GlassPaint.Contain(new Rectangle(left, safe.Bottom - compact.Height - pad, compact.Width, compact.Height), safe);
        }

        private Bitmap ReadFrame()
        {
            bool obscure = inside && !barExcluded && bar.Visible;
            if (obscure) { bar.Hide(); ScrollInput.DwmFlush(); }
            try { return Imaging.Capture(area); }
            finally { if (obscure && !ended) bar.Show(); }
        }

        internal void ToggleAuto()
        {
            if (ended || limited) return;
            if (automatic) { StopAuto(L.T("已切换至手动", "Manual scrolling")); return; }
            Point middle = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
            Point point = area.Contains(Cursor.Position) && !bar.Bounds.Contains(Cursor.Position) ? Cursor.Position : middle;
            if (bar.Bounds.Contains(point))
                point = new Point(area.Left + area.Width / 2, Math.Min(area.Bottom - 1, area.Top + area.Height / 5));
            target = ScrollInput.RootAt(point);
            if (target == IntPtr.Zero || target == bar.Handle || target == outline.Handle)
            { StopAuto(L.T("请将鼠标移到要滚动的内容上", "Move the pointer over the content to scroll")); return; }
            ScrollInput.SetForegroundWindow(target);
            Cursor.Position = point;
            automaticPointer = point;
            automatic = true;
            manualInput = false;
            stationaryWheels = 0;
            nextWheel = clock.ElapsedMilliseconds + 420;
            mouse = new ScrollMouseWatcher(delegate { manualInput = true; });
            Status(() => L.T("自动滚屏中 · 手动操作可接管", "Auto scrolling · Use mouse to take over"));
        }

        private void StopAuto(string message)
        {
            automatic = false;
            wheelPulse.Stop();
            wheelLeft = 0;
            if (mouse != null) { mouse.Dispose(); mouse = null; }
            Status(() => message);
        }

        internal void Snapshot()
        {
            if (ended || limited) return;
            if (automatic) StopAuto(L.T("手动补拍", "Manual snapshot"));
            needsSample = true;
            attempted = false;
            Tick(null, EventArgs.Empty);
        }

        internal void Undo()
        {
            if (ended || !stitch.Undo()) return;
            accepted.RemoveAt(accepted.Count - 1);
            if (accepted.Count == 1) footer = 0;
            limited = false;
            observed = null;
            attempted = false;
            StopAuto(L.T("已退回上一帧 · 可滚回后继续", "Previous frame restored · Scroll back to continue"));
        }

        private void Tick(object sender, EventArgs e)
        {
            if (ended || limited) return;
            try
            {
                if (automatic && (manualInput || ScrollInput.GetForegroundWindow() != target ||
                    !area.Contains(Cursor.Position) || Math.Abs(automaticPointer.X - Cursor.Position.X) > 18 ||
                    Math.Abs(automaticPointer.Y - Cursor.Position.Y) > 18))
                    StopAuto(L.T("已手动接管", "Manual control resumed"));

                using (var bitmap = ReadFrame())
                {
                    var current = new ScrollFrame(bitmap);
                    bool stable = observed != null && observed.SameView(current);
                    if (!stable) { observed = current; attempted = false; }
                    if ((!attempted && stable) || needsSample)
                    {
                        needsSample = false;
                        attempted = true;
                        Accept(bitmap, current);
                    }
                    if (automatic && stable && clock.ElapsedMilliseconds >= nextWheel)
                    {
                        if (stationaryWheels >= 3)
                            StopAuto(L.T("页面已到底或无法继续滚动", "End of page or no further movement"));
                        else
                        {
                            stationaryWheels++;
                            nextWheel = clock.ElapsedMilliseconds + 510;
                            wheelLeft = 3;
                            Pulse(null, EventArgs.Empty);
                            if (wheelLeft > 0) wheelPulse.Start();
                        }
                    }
                }
            }
            catch (Exception error) { End(null, error); }
        }

        private void Pulse(object sender, EventArgs args)
        {
            if (!automatic || wheelLeft == 0) { wheelPulse.Stop(); return; }
            if (manualInput || ScrollInput.RootAt(Cursor.Position) != target || !ScrollInput.Down(40))
            {
                StopAuto(L.T("已切换为手动滚屏", "Switched to manual scrolling"));
                return;
            }
            if (--wheelLeft == 0) wheelPulse.Stop();
        }

        private void Accept(Bitmap bitmap, ScrollFrame current)
        {
            ScrollFrame last = accepted[accepted.Count - 1];
            if (last.SameView(current)) return;
            int top, bottom;
            int shift = last.ForwardShift(current, out top, out bottom);
            if (shift <= 0)
            {
                if (automatic) StopAuto(L.T("无法对齐 · 请退回并小幅手动滚动", "Could not align · Go back and scroll a shorter step"));
                else Status(() => L.T("无法对齐 · 请缩小滚动步幅", "Could not align · Use a shorter scroll step"));
                return;
            }
            if (accepted.Count == 1) footer = bottom;
            if (!stitch.Append(bitmap, shift, footer))
            {
                limited = true;
                StopAuto(L.T("已达尺寸上限，可结束并编辑", "Size limit reached. Finish to edit"));
                return;
            }
            accepted.Add(current);
            stationaryWheels = 0;
            Status(() => L.T(Height + " px 高", Height + " px tall"));
        }

        private void Status(Func<string> text) { if (bar != null) bar.SetStatus(text); }

        internal void Complete()
        {
            if (ended) return;
            try
            {
                if (!limited && observed != null)
                    using (Bitmap bitmap = ReadFrame())
                    {
                        var last = new ScrollFrame(bitmap);
                        if (observed.SameView(last)) Accept(bitmap, last);
                    }
                End(stitch.Finish(), null);
            }
            catch (Exception error) { End(null, error); }
        }

        internal void Cancel() { End(null, null); }

        private void End(Bitmap image, Exception error)
        {
            if (ended) { if (image != null) image.Dispose(); return; }
            ended = true;
            timer.Stop();
            done(image, error);
        }

        public void Dispose()
        {
            ended = true;
            timer.Dispose();
            wheelPulse.Dispose();
            if (keys != null) keys.Dispose();
            if (mouse != null) mouse.Dispose();
            if (bar != null) bar.Dispose();
            if (outline != null) outline.Dispose();
            stitch.Dispose();
        }
    }

    internal sealed class ScrollOutline : Form
    {
        private readonly Rectangle capture;

        internal ScrollOutline(Rectangle area)
        {
            capture = area;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = TransparencyKey = Color.Fuchsia;
            area.Inflate(3, 3);
            Bounds = area;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x080800A0; return cp; }
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); ScrollInput.Exclude(Handle); }

        protected override void OnPaint(PaintEventArgs e)
        {
            // The stroke stays outside the captured pixels even on older Windows.
            var r = new Rectangle(capture.Left - Left - 2, capture.Top - Top - 2, capture.Width + 3, capture.Height + 3);
            using (var pen = new Pen(Theme.Accent)) e.Graphics.DrawRectangle(pen, r);
        }
    }

    internal sealed class CaptureBar : GlassWindow
    {
        private readonly LongCapture capture;
        private readonly GlassButton auto, finish, cancel, undo, snap;
        private Func<string> detail = () => "";

        internal CaptureBar(LongCapture capture) : base(16)
        {
            this.capture = capture;
            TopMost = true;
            auto = Look.Button(() => capture.Automatic ? L.T("暂停自动", "Pause Auto") : L.T("自动滚屏", "Auto Scroll"),
                delegate { capture.ToggleAuto(); }, true);
            finish = Look.Button(() => L.T("结束并编辑", "Finish & Edit"), delegate { capture.Complete(); }, false);
            cancel = Look.Button(() => L.Cancel, delegate { capture.Cancel(); }, false);
            undo = Look.Button(() => L.T("退回", "Undo Frame"), delegate { capture.Undo(); }, false);
            snap = Look.Button(() => L.T("补拍", "Snapshot"), delegate { capture.Snapshot(); }, false);
            Controls.AddRange(new Control[] { auto, finish, cancel, undo, snap });
        }

        protected override bool Reveal { get { return false; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x08000080; return cp; }
        }

        protected override void MeasureLayout()
        {
            foreach (Control control in Controls) control.Font = Look.Font(11, Dpi, true, false);
            Place(auto, 12, 68, 111, 31);
            Place(finish, 128, 68, 110, 31);
            Place(undo, 12, 105, 76, 30);
            Place(snap, 92, 105, 76, 30);
            Place(cancel, 172, 105, 66, 30);
        }

        internal void SetStatus(Func<string> text)
        {
            detail = text;
            undo.Enabled = capture.CanUndo;
            auto.Text = capture.Automatic ? L.T("暂停自动", "Pause Auto") : L.T("自动滚屏", "Auto Scroll");
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            Rectangle preview = new Rectangle(S(252), S(12), S(96), S(132));
            GlassPaint.Fill(g, preview, S(9), Theme.Canvas);
            preview.Inflate(-S(5), -S(5));
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            capture.DrawPreview(g, preview);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g, L.T("已收集 " + capture.Count + " 帧", capture.Count + (capture.Count == 1 ? " frame" : " frames")),
                Look.Font(14, Dpi, true, false), new Rectangle(S(13), S(12), S(222), S(24)), Theme.Text, flags);
            TextRenderer.DrawText(g, detail(), Look.Font(11, Dpi, false, false),
                new Rectangle(S(13), S(37), S(222), S(23)), Theme.Muted, flags);
        }
    }
}
