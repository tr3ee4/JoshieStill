using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace JoshieStill
{
    // Callers keep one in-memory snapshot for the lifetime of a region selection.
    internal sealed class CaptureClipboard : IDisposable
    {
        private const uint BitmapFormat = 2, Dib = 8, Unicode = 13, DibV5 = 17;
        private const uint Text = 1, OemText = 7;
        private const int BackupLimit = 194 * 1024 * 1024;
        private readonly IntPtr owner;
        private readonly bool keepSnapshot;
        private Dictionary<uint, byte[]> prior;
        private uint lastWrite;
        private uint originalSequence;

        [DllImport("user32.dll", SetLastError = true)] private static extern bool OpenClipboard(IntPtr window);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool CloseClipboard();
        [DllImport("user32.dll", SetLastError = true)] private static extern bool EmptyClipboard();
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetClipboardData(uint format);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetClipboardData(uint format, IntPtr data);
        [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] private static extern int CountClipboardFormats();
        [DllImport("user32.dll")] private static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint RegisterClipboardFormat(string name);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr memory);
        [DllImport("kernel32.dll")] private static extern UIntPtr GlobalSize(IntPtr memory);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);

        internal CaptureClipboard(IntPtr owner) : this(owner, true) { }

        private CaptureClipboard(IntPtr owner, bool keepSnapshot)
        {
            this.owner = owner;
            this.keepSnapshot = keepSnapshot;
            if (!keepSnapshot || !TryOpen()) return;
            try { Remember(); }
            finally { CloseClipboard(); }
        }

        internal static void CopyImage(Bitmap bitmap) { WithOwner(transport => transport.Image(bitmap)); }

        internal static void CopyText(string text) { WithOwner(transport => transport.Color(text)); }

        private static void WithOwner(Action<CaptureClipboard> copy)
        {
            Form form = Form.ActiveForm;
            if (form != null && !form.IsDisposed)
            {
                using (var clipboard = new CaptureClipboard(form.Handle, false)) copy(clipboard);
                return;
            }
            var window = new NativeWindow();
            window.CreateHandle(new CreateParams { Caption = "Joshie Still" });
            try { using (var clipboard = new CaptureClipboard(window.Handle, false)) copy(clipboard); }
            finally { window.DestroyHandle(); }
        }

        internal bool OwnsCurrent { get { return lastWrite != 0 && GetClipboardOwner() == owner; } }

        private bool TryOpen()
        {
            for (int i = 0; i < 5; i++)
            {
                if (OpenClipboard(owner)) return true;
                if (i < 4) Thread.Sleep(12);
            }
            return false;
        }

        private void Remember()
        {
            var copy = new Dictionary<uint, byte[]>();
            int left = BackupLimit;
            uint png = RegisterClipboardFormat("PNG");
            bool available = CountClipboardFormats() > 0;
            foreach (uint type in new[] { Unicode, Text, OemText, Dib, DibV5, png })
            {
                if (type == 0 || !IsClipboardFormatAvailable(type)) continue;
                IntPtr handle = GetClipboardData(type);
                if (handle == IntPtr.Zero) continue;
                ulong length = GlobalSize(handle).ToUInt64();
                if (length == 0 || length > (uint)left) continue;
                IntPtr bytes = GlobalLock(handle);
                if (bytes == IntPtr.Zero) continue;
                try
                {
                    var value = new byte[(int)length];
                    Marshal.Copy(bytes, value, 0, value.Length);
                    copy[type] = value;
                    left -= value.Length;
                }
                finally { GlobalUnlock(handle); }
            }
            prior = available && copy.Count == 0 ? null : copy;
            originalSequence = GetClipboardSequenceNumber();
        }

        internal void Image(Bitmap bitmap)
        {
            Write(new Dictionary<uint, byte[]> { { Dib, EncodeDib(bitmap) } }, false, bitmap);
        }

        internal void Color(string hex)
        {
            Write(new Dictionary<uint, byte[]> { { Unicode, System.Text.Encoding.Unicode.GetBytes(hex + "\0") } }, false);
        }

        internal bool Rollback()
        {
            if (lastWrite == 0) return true;
            if (prior == null) return !OwnsCurrent;
            try { return Write(prior, true); }
            catch (Win32Exception) { return false; }
        }

        private bool Write(Dictionary<uint, byte[]> items, bool restoring, Bitmap bitmap = null)
        {
            var buffers = new List<KeyValuePair<uint, IntPtr>>();
            try
            {
                if (items.Count > 0)
                {
                    // Windows receives pixels for the current clipboard only.
                    // Opt out of the Windows clipboard history and cloud clipboard.
                    byte[] no = BitConverter.GetBytes(0);
                    Add(buffers, RegisterClipboardFormat("CanIncludeInClipboardHistory"), no);
                    Add(buffers, RegisterClipboardFormat("CanUploadToCloudClipboard"), no);
                    Add(buffers, RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"), BitConverter.GetBytes(1));
                    if (bitmap != null)
                        buffers.Add(new KeyValuePair<uint, IntPtr>(BitmapFormat, bitmap.GetHbitmap()));
                    foreach (var item in items) Add(buffers, item.Key, item.Value);
                }
                if (!TryOpen()) throw new Win32Exception();
                bool changed = false;
                try
                {
                    uint seq = GetClipboardSequenceNumber();
                    if (restoring && !OwnsCurrent) return true;
                    if (keepSnapshot && !restoring && (lastWrite == 0 ? seq != originalSequence : !OwnsCurrent)) Remember();
                    if (!EmptyClipboard()) throw new Win32Exception();
                    changed = true;
                    for (int i = 0; i < buffers.Count; i++)
                    {
                        var buffer = buffers[i];
                        if (SetClipboardData(buffer.Key, buffer.Value) == IntPtr.Zero) throw new Win32Exception();
                        buffers[i] = new KeyValuePair<uint, IntPtr>(buffer.Key, IntPtr.Zero);
                    }
                    return true;
                }
                finally
                {
                    if (restoring) lastWrite = 0;
                    else if (changed) lastWrite = GetClipboardSequenceNumber();
                    CloseClipboard();
                }
            }
            finally
            {
                foreach (var buffer in buffers)
                    if (buffer.Value != IntPtr.Zero)
                    {
                        if (buffer.Key == BitmapFormat) DeleteObject(buffer.Value);
                        else GlobalFree(buffer.Value);
                    }
            }
        }

        private static void Add(List<KeyValuePair<uint, IntPtr>> buffers, uint format, byte[] data)
        {
            if (format == 0) throw new Win32Exception();
            IntPtr item = GlobalAlloc(2, (UIntPtr)(uint)data.Length);
            if (item == IntPtr.Zero) throw new Win32Exception();
            buffers.Add(new KeyValuePair<uint, IntPtr>(format, item));
            IntPtr bytes = GlobalLock(item);
            if (bytes == IntPtr.Zero) throw new Win32Exception();
            try { Marshal.Copy(data, 0, bytes, data.Length); }
            finally { GlobalUnlock(item); }
        }

        internal static byte[] EncodeDib(Bitmap bitmap)
        {
            int stride = checked(bitmap.Width * 4);
            int size = checked(stride * bitmap.Height);
            var bytes = new byte[checked(40 + size)];
            using (var data = new MemoryStream(bytes, true))
            using (var header = new BinaryWriter(data))
            {
                header.Write(40);
                header.Write(bitmap.Width);
                header.Write(bitmap.Height);
                header.Write((ushort)1);
                header.Write((ushort)32);
                header.Write(0);
                header.Write(size);
            }
            var bounds = new Rectangle(Point.Empty, bitmap.Size);
            BitmapData source = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            try
            {
                for (int y = 0; y < bitmap.Height; y++)
                    Marshal.Copy(IntPtr.Add(source.Scan0, source.Stride * y), bytes, 40 + stride * (bitmap.Height - 1 - y), stride);
            }
            finally { bitmap.UnlockBits(source); }
            return bytes;
        }

        public void Dispose() { prior = null; }
    }
}
