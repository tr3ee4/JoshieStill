using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JoshieStill
{
    internal static class GlassBackdrop
    {
        private const int CornerPreference = 33, ImmersiveDark = 20, BorderColor = 34, BackdropType = 38;
        private const int Round = 2, NoBorder = -2, TransientWindow = 3, NoBackdrop = 1;
        private const int AccentPolicyAttribute = 19, Acrylic = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins { public int Left, Right, Top, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy { public int State, Flags, GradientColor, Animation; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CompositionData { public int Attribute; public IntPtr Data; public IntPtr Size; }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeVersion
        {
            public int Size, Major, Minor, Build, Platform;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string ServicePack;
        }

        [DllImport("ntdll.dll", CharSet = CharSet.Unicode)]
        private static extern int RtlGetVersion(ref NativeVersion version);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);
        [DllImport("dwmapi.dll")]
        private static extern int DwmIsCompositionEnabled(out bool enabled);
        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr window, ref CompositionData value);

        internal static readonly int Build = GetBuild();

        private static int GetBuild()
        {
            var version = new NativeVersion { Size = Marshal.SizeOf(typeof(NativeVersion)) };
            return RtlGetVersion(ref version) == 0 ? version.Build : Environment.OSVersion.Version.Build;
        }

        private static bool Set(IntPtr window, int attribute, int value)
        {
            return DwmSetWindowAttribute(window, attribute, ref value, sizeof(int)) == 0;
        }

        internal static void MatchChrome(IntPtr window)
        {
            int dark = Theme.Dark && !SystemInformation.HighContrast ? 1 : 0;
            if (!Set(window, ImmersiveDark, dark) && Build >= 17763) Set(window, 19, dark);
            if (Build >= 22000) Set(window, CornerPreference, Round);
        }

        internal static unsafe bool Apply(IntPtr window, bool allowMaterial)
        {
            MatchChrome(window);
            if (Build >= 22000) Set(window, BorderColor, NoBorder);
            bool composition;
            bool material = allowMaterial && Theme.Transparency &&
                DwmIsCompositionEnabled(out composition) == 0 && composition;
            if (Build >= 22621)
            {
                var margins = new Margins();
                if (material) margins.Left = margins.Right = margins.Top = margins.Bottom = -1;
                return Set(window, BackdropType, material ? TransientWindow : NoBackdrop) &&
                    DwmExtendFrameIntoClientArea(window, ref margins) == 0 && material;
            }

            if (Build >= 17134)
            {
                int tint = Theme.Dark ? unchecked((int)0xB51E1C1C) : unchecked((int)0xB5F7F5F5);
                var policy = new AccentPolicy { State = material ? Acrylic : 0, GradientColor = tint };
                var data = new CompositionData { Attribute = AccentPolicyAttribute,
                    Data = (IntPtr)(&policy), Size = (IntPtr)Marshal.SizeOf(typeof(AccentPolicy)) };
                try { return SetWindowCompositionAttribute(window, ref data) != 0 && material; }
                catch (EntryPointNotFoundException) { }
            }
            return false;
        }
    }

    internal static class WindowMetrics
    {
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll")]
        internal static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        internal static extern IntPtr SendMessage(IntPtr window, int message, IntPtr first, IntPtr second);

        internal static int At(Point point)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(point, 2), 0, out x, out y) == 0 && x > 0)
                    return (int)x;
            }
            catch (EntryPointNotFoundException) { }
            return 96;
        }

        internal static int For(Control control)
        {
            if (control.IsHandleCreated)
            {
                try
                {
                    uint dpi = GetDpiForWindow(control.Handle);
                    if (dpi > 0) return (int)dpi;
                }
                catch (EntryPointNotFoundException) { }
            }
            return At(Cursor.Position);
        }

        internal static int TrayIconSize()
        {
            IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
            int size = 16;
            try
            {
                if (taskbar != IntPtr.Zero) size = Scale(16, (int)GetDpiForWindow(taskbar));
            }
            catch (EntryPointNotFoundException) { }
            return Math.Max(16, Math.Min(32, size));
        }

        internal static int Scale(int value, int dpi) { return (int)Math.Round(value * dpi / 96F); }

        internal static void Drag(Form form)
        {
            ReleaseCapture();
            SendMessage(form.Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
        }
    }
}
