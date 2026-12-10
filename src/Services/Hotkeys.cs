using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JoshieStill
{
    internal enum ShortcutAction { Region, Scroll, ClipboardPin, CancelScroll, Stitch }

    [Flags]
    internal enum Modifiers { None = 0, Alt = 1, Ctrl = 2, Shift = 4, Win = 8 }

    internal struct Shortcut : IEquatable<Shortcut>
    {
        internal readonly Modifiers Mods;
        internal readonly Keys Key;
        internal Shortcut(Modifiers mods, Keys key) { Mods = mods; Key = key; }
        internal bool Disabled { get { return Key == Keys.None; } }
        internal bool Allowed
        {
            get
            {
                int key = (int)Key;
                if (Disabled) return Mods == 0;
                if ((Mods & ~(Modifiers)15) != 0) return false;
                if (Key >= Keys.F1 && Key <= Keys.F12 || Key == Keys.PrintScreen) return true;
                return Mods != 0 && key >= 0x08 && key <= 0xFE &&
                    Key != Keys.Packet && ModifierFor(Key) == Modifiers.None;
            }
        }

        internal static Modifiers ModifierFor(Keys key)
        {
            switch (key)
            {
                case Keys.ControlKey: case Keys.LControlKey: case Keys.RControlKey: return Modifiers.Ctrl;
                case Keys.Menu: case Keys.LMenu: case Keys.RMenu: return Modifiers.Alt;
                case Keys.ShiftKey: case Keys.LShiftKey: case Keys.RShiftKey: return Modifiers.Shift;
                case Keys.LWin: case Keys.RWin: return Modifiers.Win;
                default: return Modifiers.None;
            }
        }

        internal string[] Caps(bool symbols)
        {
            var keys = new List<string>();
            if ((Mods & Modifiers.Ctrl) != 0) keys.Add(symbols ? "⌃ Ctrl" : "Ctrl");
            if ((Mods & Modifiers.Alt) != 0) keys.Add(symbols ? "⌥ Alt" : "Alt");
            if ((Mods & Modifiers.Shift) != 0) keys.Add(symbols ? "⇧ Shift" : "Shift");
            if ((Mods & Modifiers.Win) != 0) keys.Add(symbols ? "⊞ Win" : "Win");
            if (!Disabled) keys.Add(KeyName(Key));
            return keys.ToArray();
        }

        private static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)key - (int)Keys.D0).ToString();
            switch (key)
            {
                case Keys.PrintScreen: return "PrintScreen";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.Oemplus: return "+";
                case Keys.OemMinus: return "-";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.OemPipe: return "\\";
                case Keys.OemQuotes: return "'";
                case Keys.OemSemicolon: return ";";
                case Keys.Oemtilde: return "\u0060";
                default: return key.ToString();
            }
        }

        public override string ToString() { return String.Join("+", Caps(false)); }
        internal string Serialize()
        {
            if (Disabled) return "Disabled";
            string[] mods = new Shortcut(Mods, Keys.None).Caps(false);
            return String.Join("+", mods.Concat(new[] { Key == Keys.PrintScreen ? "PrintScreen" : Key.ToString() }));
        }

        internal static bool TryParse(string text, out Shortcut shortcut)
        {
            shortcut = new Shortcut();
            if (text == "Disabled") return true;
            if (String.IsNullOrWhiteSpace(text)) return false;
            string[] parts = text.Trim().Split('+');
            Modifiers mods = 0;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                Modifiers flag;
                if (!Enum.TryParse(parts[i].Trim(), true, out flag) ||
                    !Enum.IsDefined(typeof(Modifiers), flag) || flag == 0 || (mods & flag) != 0) return false;
                mods |= flag;
            }
            Keys key;
            if (!Enum.TryParse(parts[parts.Length - 1].Trim(), true, out key) || !Enum.IsDefined(typeof(Keys), key) ||
                key == Keys.None) return false;
            shortcut = new Shortcut(mods, key);
            return shortcut.Allowed;
        }

        public bool Equals(Shortcut other) { return Mods == other.Mods && Key == other.Key; }
        public override bool Equals(object value) { return value is Shortcut && Equals((Shortcut)value); }
        public override int GetHashCode() { return ((int)Mods << 16) ^ (int)Key; }
    }

    internal enum ShortcutResult { Ok, Invalid, Duplicate, Occupied, Unavailable, StorageError }

    internal sealed class Hotkeys : IDisposable
    {
        private const int FirstId = 200, FlagsNoRepeat = 0x4000;
        private const string ValueName = "GlobalShortcuts";
        internal static readonly ShortcutAction[] Actions = (ShortcutAction[])Enum.GetValues(typeof(ShortcutAction));
        private Shortcut[] shortcuts = Preset(0);
        private readonly bool[] registered = new bool[Actions.Length], priorStatus = new bool[Actions.Length];
        private readonly Func<IntPtr, int, Shortcut, int> register;
        private readonly Action<IntPtr, int> unregister;
        private readonly Action<string> save;
        private IntPtr window;
        private int nativeError;
        private bool recording;
        internal event Action<ShortcutAction> Invoked;

        internal Hotkeys() : this(RegisterWindows, (window, id) => Native.UnregisterHotKey(window, id),
            ReadRegistry, WriteRegistry) { }

        internal Hotkeys(Func<IntPtr, int, Shortcut, int> register, Action<IntPtr, int> unregister,
            Func<string> load, Action<string> save)
        {
            this.register = register;
            this.unregister = unregister;
            this.save = save;
            try
            {
                Shortcut[] loaded;
                if (TryRead(load(), out loaded)) shortcuts = loaded;
            }
            catch (Exception error) { if (!SettingsError(error)) throw; }
        }

        private static string ReadRegistry()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(Preferences.Store))
                return key == null ? null : key.GetValue(ValueName) as string;
        }

        private static void WriteRegistry(string value)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Preferences.Store))
                key.SetValue(ValueName, value, RegistryValueKind.String);
        }

        internal Shortcut Get(ShortcutAction action) { return shortcuts[(int)action]; }
        internal string Label(ShortcutAction action) { return Get(action).ToString(); }
        internal bool Ready(ShortcutAction action) { return Get(action).Disabled || (recording ? priorStatus : registered)[(int)action]; }
        internal int Unavailable { get { return Actions.Count(action => !Ready(action)); } }

        internal void Attach(IntPtr handle) { Detach(); window = handle; Restore(); }
        internal void Detach() { Release(); window = IntPtr.Zero; recording = false; }

        internal void Dispatch(IntPtr id)
        {
            long index = id.ToInt64() - FirstId;
            if (recording || index < 0 || index >= shortcuts.Length || !registered[(int)index]) return;
            var invoked = Invoked;
            if (invoked != null) invoked((ShortcutAction)index);
        }

        internal void BeginRecording()
        {
            if (recording) return;
            Array.Copy(registered, priorStatus, registered.Length);
            recording = true;
            Release();
        }

        internal void StopRecording()
        {
            if (!recording) return;
            recording = false;
            Restore();
            Preferences.Refresh();
        }

        internal ShortcutResult Change(ShortcutAction action, Shortcut shortcut)
        {
            if (recording)
            {
                // A rejected candidate leaves the recorder free to listen again.
                ShortcutResult check = CheckCandidate(action, shortcut);
                if (check != ShortcutResult.Ok) return check;
            }
            var next = (Shortcut[])shortcuts.Clone();
            next[(int)action] = shortcut;
            return Replace(next, (int)action);
        }

        private ShortcutResult CheckCandidate(ShortcutAction action, Shortcut candidate)
        {
            if (!candidate.Allowed) return ShortcutResult.Invalid;
            if (candidate.Disabled) return ShortcutResult.Ok;
            foreach (ShortcutAction other in Actions)
                if (other != action && candidate.Equals(Get(other))) return ShortcutResult.Duplicate;
            if (!Register(FirstId + (int)action, candidate)) return RegistrationError();
            unregister(window, FirstId + (int)action);
            return ShortcutResult.Ok;
        }

        internal ShortcutResult UsePreset(int preset) { return Replace(Preset(preset), -1); }

        private ShortcutResult Replace(Shortcut[] next, int changed)
        {
            if (next.Any(item => !item.Allowed)) return ShortcutResult.Invalid;
            if (next.Where(item => !item.Disabled).Distinct().Count() != next.Count(item => !item.Disabled))
                return ShortcutResult.Duplicate;

            // Register the proposed set before persisting it. An edit to one action
            // tolerates an unrelated, already-unavailable binding.
            Release();
            for (int i = 0; i < next.Length; i++)
            {
                if (next[i].Disabled) continue;
                registered[i] = Register(FirstId + i, next[i]);
                if (!registered[i] && (changed == -1 || i == changed))
                    return RollBack(RegistrationError());
            }
            try
            {
                save(Serialize(next));
            }
            catch (Exception error)
            {
                if (!SettingsError(error)) throw;
                return RollBack(ShortcutResult.StorageError);
            }
            shortcuts = next;
            recording = false;
            Preferences.Refresh();
            return ShortcutResult.Ok;
        }

        private ShortcutResult RollBack(ShortcutResult result)
        {
            Release();
            if (!recording) { Restore(); Preferences.Refresh(); }
            return result;
        }

        private void Restore()
        {
            if (recording || window == IntPtr.Zero) return;
            for (int i = 0; i < shortcuts.Length; i++)
                if (!shortcuts[i].Disabled) registered[i] = Register(FirstId + i, shortcuts[i]);
        }

        private bool Register(int id, Shortcut value)
        {
            nativeError = window == IntPtr.Zero ? 5 : register(window, id, value);
            return nativeError == 0;
        }

        private ShortcutResult RegistrationError()
        {
            return nativeError == 1409 ? ShortcutResult.Occupied : ShortcutResult.Unavailable;
        }

        private static int RegisterWindows(IntPtr window, int id, Shortcut value)
        {
            return Native.RegisterHotKey(window, id, FlagsNoRepeat | (uint)value.Mods, (uint)value.Key)
                ? 0 : System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        }

        private void Release()
        {
            for (int i = 0; i < registered.Length; i++)
            {
                if (registered[i] && window != IntPtr.Zero) unregister(window, FirstId + i);
                registered[i] = false;
            }
        }

        internal static Shortcut[] Preset(int index)
        {
            if (index == 1) return Create(Modifiers.Alt, Keys.Q, Keys.W, Keys.E, Keys.R, Keys.T);
            if (index == 2) return Create(Modifiers.None, Keys.F1, Keys.F2, Keys.F3, Keys.F4, Keys.F5);
            return Create(Modifiers.Ctrl | Modifiers.Alt, Keys.A, Keys.L, Keys.P, Keys.K, Keys.S);
        }

        private static Shortcut[] Create(Modifiers mods, params Keys[] keys)
        {
            return keys.Select(key => new Shortcut(mods, key)).ToArray();
        }

        internal static string Serialize(Shortcut[] values)
        {
            return String.Join("\r\n", Actions.Select(action => action + "=" + values[(int)action].Serialize()));
        }

        internal static bool TryRead(string raw, out Shortcut[] values)
        {
            values = new Shortcut[Actions.Length];
            if (String.IsNullOrEmpty(raw)) return false;
            var seen = new HashSet<ShortcutAction>();
            foreach (string line in raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] entry = line.Split('=');
                ShortcutAction action;
                Shortcut chord;
                if (entry.Length != 2 || !Enum.TryParse(entry[0], out action) || !Enum.IsDefined(typeof(ShortcutAction), action) ||
                    !seen.Add(action) || !Shortcut.TryParse(entry[1], out chord)) return false;
                values[(int)action] = chord;
            }
            // Migration: settings written before the Stitch action existed hold only 4 entries;
            // accept them and fill Stitch with its preset default instead of discarding all bindings.
            if (seen.Count == Actions.Length - 1 && !seen.Contains(ShortcutAction.Stitch))
                values[(int)ShortcutAction.Stitch] = Preset(0)[(int)ShortcutAction.Stitch];
            else if (seen.Count != Actions.Length) return false;
            var active = values.Where(chord => !chord.Disabled).ToArray();
            return active.Distinct().Count() == active.Length;
        }

        private static bool SettingsError(Exception error)
        {
            return error is UnauthorizedAccessException || error is System.Security.SecurityException || error is System.IO.IOException;
        }

        public void Dispose() { Detach(); }
    }
}
