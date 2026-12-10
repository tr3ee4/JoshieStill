using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JoshieStill
{
    // Installed only while a recorder or a scroll capture is active.
    internal sealed class KeyListener : IDisposable
    {
        private delegate IntPtr HookProc(int code, IntPtr kind, IntPtr packet);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int type, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr kind, IntPtr packet);
        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        private readonly HookProc callback;
        private IntPtr hook;

        internal KeyListener(Func<Keys, bool, bool> route, bool includeInjected = false)
        {
            callback = delegate(int code, IntPtr kind, IntPtr packet) {
                if (code >= 0 && (includeInjected || (Marshal.ReadInt32(packet, 8) & 0x10) == 0))
                {
                    int message = kind.ToInt32();
                    Keys key = (Keys)Marshal.ReadInt32(packet);
                    if (route(key, message == 0x100 || message == 0x104)) return (IntPtr)1;
                }
                return CallNextHookEx(hook, code, kind, packet);
            };
            hook = SetWindowsHookEx(13, callback, GetModuleHandle(null), 0);
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        }
    }

    internal static class Keycaps
    {
        internal static int Width(string[] keys, int dpi, bool compact)
        {
            int width = 0;
            foreach (string key in keys) width += Size(key, dpi, compact).Width + WindowMetrics.Scale(4, dpi);
            return Math.Max(0, width - WindowMetrics.Scale(4, dpi));
        }

        private static Size Size(string label, int dpi, bool compact)
        {
            Font font = Look.Font(compact ? 10 : 11, dpi, true, true);
            return new Size(TextRenderer.MeasureText(label, font).Width + WindowMetrics.Scale(compact ? 7 : 11, dpi),
                WindowMetrics.Scale(compact ? 21 : 26, dpi));
        }

        internal static void Draw(Graphics graphics, string[] labels, int x, int y, int dpi,
            bool compact, float alpha = 1F, Func<string, float> scale = null)
        {
            if (alpha <= .01F) return;
            float unit = dpi / 96F;
            Font font = Look.Font(compact ? 10 : 11, dpi, true, true);
            foreach (string key in labels)
            {
                Size size = Size(key, dpi, compact);
                float zoom = scale == null ? 1F : scale(key);
                var box = new Rectangle(x + (int)(size.Width * (1 - zoom) / 2), y + (int)(size.Height * (1 - zoom) / 2),
                    (int)(size.Width * zoom), (int)(size.Height * zoom));
                var shadow = box;
                shadow.Offset(0, (int)(2 * unit));
                GlassPaint.Fill(graphics, shadow, 5 * unit, Color.FromArgb((int)(65 * alpha), Color.Black));
                GlassPaint.Fill(graphics, box, 5 * unit, Color.FromArgb((int)(255 * alpha), Theme.Button));
                if (alpha > .9F) GlassPaint.Surface(graphics, box, 5 * unit, unit, false);
                using (var ink = new SolidBrush(Color.FromArgb((int)(alpha * 255), Theme.Text)))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    graphics.DrawString(key, font, ink, box, format);
                x += size.Width + WindowMetrics.Scale(4, dpi);
            }
        }
    }

    internal sealed class HotkeyRecorder : Control
    {
        private readonly Hotkeys hotkeys;
        private readonly ShortcutAction action;
        private readonly Motion hoverMotion = new Motion(), renderMotion = new Motion();
        private readonly Stopwatch clock = new Stopwatch();
        private readonly HashSet<Keys> held = new HashSet<Keys>();
        private readonly Dictionary<Modifiers, double> pressed = new Dictionary<Modifiers, double>();
        private readonly Dictionary<Modifiers, double> released = new Dictionary<Modifiers, double>();
        private KeyListener listener;
        private Shortcut previous;
        private ShortcutResult error;
        private double started, effectAt = -1000;
        private float hover;
        private bool recording, success, updateQueued;
        internal event Action<string> Updated;

        internal HotkeyRecorder(Hotkeys hotkeys, ShortcutAction action)
        {
            this.hotkeys = hotkeys;
            this.action = action;
            Cursor = Cursors.Hand;
            ImeMode = ImeMode.Disable;
            AccessibleRole = AccessibleRole.PushButton;
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            clock.Start();
        }

        internal static string Description(ShortcutAction action)
        {
            switch (action)
            {
                case ShortcutAction.Region: return L.T("区域截图", "Region capture");
                case ShortcutAction.Scroll: return L.T("开始 / 完成长截图", "Start / finish scroll capture");
                case ShortcutAction.ClipboardPin: return L.T("剪贴板贴图", "Pin clipboard image");
                case ShortcutAction.Stitch: return L.T("图片拼接工作台", "Stitch studio");
                default: return L.T("取消长截图", "Cancel scroll capture");
            }
        }

        private double Now { get { return clock.Elapsed.TotalMilliseconds; } }

        internal void Begin()
        {
            if (recording) return;
            Focus();
            previous = hotkeys.Get(action);
            recording = true;
            error = ShortcutResult.Ok;
            success = false;
            started = Now;
            effectAt = -1000;
            hotkeys.BeginRecording();
            listener = new KeyListener(Input, true);
            renderMotion.Run(delegate { Invalidate(); return recording || Now - effectAt < 280; });
            Invalidate();
        }

        internal void Stop()
        {
            if (!recording) return;
            recording = false;
            if (listener != null) { listener.Dispose(); listener = null; }
            held.Clear();
            pressed.Clear();
            released.Clear();
            updateQueued = false;
            hotkeys.StopRecording();
            Invalidate();
        }

        internal void ClearBinding()
        {
            if (!recording) Begin();
            Accept(new Shortcut());
        }

        private Modifiers HeldModifiers()
        {
            Modifiers result = 0;
            foreach (Keys key in held) result |= Shortcut.ModifierFor(key);
            return result;
        }

        private bool Input(Keys key, bool down)
        {
            if (!recording || !Focused) return false;
            Modifiers before = HeldModifiers();
            if (!down) held.Remove(key);
            else if (!held.Add(key)) return true;
            Modifiers modifier = Shortcut.ModifierFor(key);
            if (modifier != Modifiers.None)
            {
                if (down && (before & modifier) == 0) { pressed[modifier] = Now; released.Remove(modifier); }
                if (!down && (HeldModifiers() & modifier) == 0) released[modifier] = Now;
                return true;
            }
            if (!down || updateQueued) return true;
            updateQueued = true;
            Modifiers captured = HeldModifiers();
            BeginInvoke((MethodInvoker)delegate {
                updateQueued = false;
                if (!recording) return;
                if (captured == 0 && key == Keys.Escape)
                {
                    error = ShortcutResult.Ok;
                    Stop();
                    return;
                }
                Accept(captured == 0 && (key == Keys.Back || key == Keys.Delete)
                    ? new Shortcut() : new Shortcut(captured, key));
            });
            return true;
        }

        private void Accept(Shortcut value)
        {
            error = hotkeys.Change(action, value);
            effectAt = Now;
            success = error == ShortcutResult.Ok;
            AccessibleDescription = success ? L.T("快捷键已更新", "Shortcut updated") : ErrorText(error);
            AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
            if (success)
            {
                Stop();
                var handler = Updated;
                if (handler != null) handler(L.T("快捷键已更新", "Shortcut updated"));
            }
            renderMotion.Run(delegate { Invalidate(); return recording || Now - effectAt < 280; });
            Invalidate();
        }

        internal static string ErrorText(ShortcutResult result)
        {
            switch (result)
            {
                case ShortcutResult.Invalid: return L.T("请使用修饰键组合、功能键或 PrintScreen。", "Use modifiers, a function key, or PrintScreen.");
                case ShortcutResult.Duplicate: return L.T("此快捷键已用于另一项操作。", "Another Joshie Still action uses this shortcut.");
                case ShortcutResult.Occupied: return L.T("已被其他应用或系统占用，请换一组按键。", "In use by another app or Windows. Try another shortcut.");
                case ShortcutResult.Unavailable: return L.T("Windows 拒绝注册该快捷键，请换一组。", "Windows rejected this shortcut. Try a different one.");
                case ShortcutResult.StorageError: return L.T("无法保存，已保留原设置。", "Could not save. Your previous settings were kept.");
                default: return "";
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (recording && key == Keys.Escape) { error = ShortcutResult.Ok; Stop(); return true; }
            if (recording && (key == Keys.Back || key == Keys.Delete)) { Accept(new Shortcut()); return true; }
            return base.ProcessCmdKey(ref msg, key);
        }

        protected override bool IsInputKey(Keys key)
        {
            return recording || key == Keys.Space || key == Keys.Enter || base.IsInputKey(key);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!recording && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.SuppressKeyPress = true;
                Begin();
            }
            else if (recording)
            {
                Input(e.KeyCode, true);
                e.SuppressKeyPress = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (recording) Input(e.KeyCode, false);
            base.OnKeyUp(e);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Begin(); }
        protected override void OnLostFocus(EventArgs e) { Stop(); base.OnLostFocus(e); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Hover(1); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hover(0); }
        private void Hover(float end)
        {
            float start = hover;
            hoverMotion.Tween(120, t => { hover = start + (end - start) * Motion.EaseOutCubic(t); Invalidate(); });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int dpi = WindowMetrics.For(this);
            float u = dpi / 96F;
            double age = Now - effectAt;
            var window = Parent as GlassWindow;
            if (window != null && window.NativeSurface) g.FillRectangle(Brushes.Black, e.ClipRectangle);
            else if (Parent != null && Parent.Height > 0)
            {
                using (var backing = new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Rectangle(0, -Top, Width, Parent.Height), Theme.Layer, Theme.Surface,
                    System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                    g.FillRectangle(backing, e.ClipRectangle);
            }
            else
                using (var backing = new SolidBrush(Theme.Surface)) g.FillRectangle(backing, e.ClipRectangle);
            GlassPaint.Quality(g);
            float wobble = error == ShortcutResult.Ok || !Theme.Animate ? 0 : 6 * u * Motion.DampedShake(Motion.Ratio(age, 280));
            var r = new RectangleF((int)(8 * u) + wobble, (int)(4 * u), Width - (int)(16 * u), 36 * u);
            GlassPaint.Fill(g, r, 11 * u, Theme.Layer);
            GlassPaint.Surface(g, Rectangle.Round(r), 11 * u, u, false);
            Color edge = recording ? Theme.Rgb(0x0A84FF) : Theme.Accent;
            int strength = recording ? (int)(105 + 120 * (Theme.Animate ? Motion.PulseSine(Now - started) : .6F)) : (int)(95 * hover);
            if (success && age < 180) { edge = Theme.Rgb(0x30D158); strength = (int)(220 * (1F - Motion.Ratio(age, 180))); }
            if (error != ShortcutResult.Ok && (age < 280 || recording))
            {
                edge = Theme.Rgb(error == ShortcutResult.Duplicate ? 0xFF453A : 0xFF9F0A);
                strength = recording ? 220 : (int)(220 * (1 - Motion.Ratio(age, 280)));
            }
            if (Focused && ShowFocusCues) strength = Math.Max(strength, 180);
            var outline = r;
            outline.Inflate(-u * .5F, -u * .5F);
            using (var path = GlassPaint.Round(outline, 11 * u))
            using (var pen = new Pen(Color.FromArgb(strength, edge), (recording ? 1.7F : 1F) * u))
                g.DrawPath(pen, path);
            if (success && Theme.Animate && age < 180)
            {
                float t = Motion.Ratio(age, 180);
                float band = 55 * u;
                var sweep = new RectangleF(r.Left - band + (r.Width + band * 2) * t, r.Top, band, r.Height);
                using (var path = GlassPaint.Round(r, 11 * u))
                using (var glow = new LinearGradientBrush(sweep, Color.Transparent, Color.Transparent, LinearGradientMode.Horizontal))
                {
                    glow.InterpolationColors = new ColorBlend { Positions = new[] { 0F, .48F, 1F },
                        Colors = new[] { Color.Transparent, Color.FromArgb(55, Theme.Rgb(0x30D158)), Color.Transparent } };
                    var state = g.Save();
                    g.SetClip(path, CombineMode.Intersect);
                    g.FillRectangle(glow, sweep);
                    g.Restore(state);
                }
            }
            int x = (int)(r.Left + 8 * u);
            int y = (int)(r.Top + 5 * u);
            if (recording)
            {
                float oldAlpha = Theme.Animate ? 1F - Motion.Ratio(Now - started, 115) : 0;
                if (oldAlpha > 0) Keycaps.Draw(g, previous.Caps(true), x, y, dpi, false, oldAlpha);
                Modifiers display = HeldModifiers();
                foreach (var entry in released)
                    if (Now - entry.Value < 105) display |= entry.Key;
                if (display == 0 && oldAlpha < .3F)
                    Caption(g, L.T("按下新快捷键…", "Press shortcut…"), x, y, dpi, Theme.Text);
                else if (display != 0)
                    Keycaps.Draw(g, new Shortcut(display, Keys.None).Caps(true), x, y, dpi, false, 1, CapScale);
            }
            else
            {
                Shortcut current = hotkeys.Get(action);
                if (current.Disabled) Caption(g, L.T("已禁用", "Disabled"), x, y, dpi, Theme.Muted);
                else Keycaps.Draw(g, current.Caps(true), x, y, dpi, false, 1,
                    success && Theme.Animate ? (Func<string, float>)(_ => .88F + .12F * Motion.EaseOutBack(Motion.Ratio(age, 140), 3.6F)) : null);
            }
            if (error != ShortcutResult.Ok)
            {
                float show = Theme.Animate ? Motion.EaseOutCubic(Motion.Ratio(age, 160)) : 1;
                Caption(g, ErrorText(error), x, (int)((45 - 4 * (1 - show)) * u), dpi, Theme.Muted);
            }
            else if (!recording && !hotkeys.Ready(action))
                Caption(g, L.T("快捷键未就绪", "Shortcut unavailable"), x, (int)(45 * u), dpi, Theme.Muted);
        }

        private float CapScale(string key)
        {
            Modifiers modifier = key.EndsWith("Ctrl") ? Modifiers.Ctrl : key.EndsWith("Alt") ? Modifiers.Alt :
                key.EndsWith("Shift") ? Modifiers.Shift : Modifiers.Win;
            double changed;
            if (released.TryGetValue(modifier, out changed)) return 1F - .22F * Motion.EaseOutCubic(Motion.Ratio(Now - changed, 105));
            return pressed.TryGetValue(modifier, out changed) ? .88F + .12F * Motion.EaseOutBack(Motion.Ratio(Now - changed, 140), 3.6F) : 1;
        }

        private void Caption(Graphics g, string text, int x, int y, int dpi, Color ink)
        {
            TextRenderer.DrawText(g, text, Look.Font(11, dpi, true, false),
                new Rectangle(x, y, Math.Max(1, Width - x - 6), WindowMetrics.Scale(18, dpi)), ink,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Stop(); renderMotion.Dispose(); hoverMotion.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
