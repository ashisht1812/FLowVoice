using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace FlowVoice.App.Services;

public class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private readonly Dictionary<int, Action> _hotkeyActions = new();
    private int _currentId = 1;
    private IntPtr _hwnd;

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;
    public event EventHandler<HotkeyFailedEventArgs>? HotkeyFailed;

    public void Initialize(IntPtr hwnd)
    {
        _hwnd = hwnd;
        HwndSource source = HwndSource.FromHwnd(hwnd);
        source.AddHook(WndProc);
    }

    public HotkeyRegistration? RegisterHotkey(string hotkeyString, Action action, string? hotkeyName = null)
    {
        if (!TryParseHotkey(hotkeyString, out var modifiers, out var key))
        {
            System.Diagnostics.Debug.WriteLine($"Failed to parse hotkey: {hotkeyString}");
            HotkeyFailed?.Invoke(this, new HotkeyFailedEventArgs
            {
                HotkeyString = hotkeyString,
                HotkeyName = hotkeyName ?? hotkeyString,
                Reason = HotkeyFailureReason.InvalidFormat
            });
            return null;
        }

        int id = _currentId++;
        uint win32Modifiers = ConvertToWin32Modifiers(modifiers);
        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);

        if (RegisterHotKey(_hwnd, id, win32Modifiers, vk))
        {
            _hotkeyActions[id] = action;
            return new HotkeyRegistration(id, this);
        }

        // Registration failed - likely conflict with another app
        System.Diagnostics.Debug.WriteLine($"Failed to register hotkey: {hotkeyString} (conflict or invalid)");
        HotkeyFailed?.Invoke(this, new HotkeyFailedEventArgs
        {
            HotkeyString = hotkeyString,
            HotkeyName = hotkeyName ?? hotkeyString,
            Reason = HotkeyFailureReason.AlreadyRegistered
        });
        return null;
    }

    public void UnregisterAll()
    {
        foreach (var id in _hotkeyActions.Keys.ToList())
        {
            UnregisterHotkey(id);
        }
    }

    public void UnregisterHotkey(int id)
    {
        UnregisterHotKey(_hwnd, id);
        _hotkeyActions.Remove(id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (_hotkeyActions.TryGetValue(id, out var action))
            {
                action?.Invoke();
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    private bool TryParseHotkey(string hotkeyString, out ModifierKeys modifiers, out Key key)
    {
        modifiers = ModifierKeys.None;
        key = Key.None;

        var parts = hotkeyString.Split('+');
        if (parts.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < parts.Length - 1; i++)
        {
            var part = parts[i].Trim();
            modifiers |= part.ToLowerInvariant() switch
            {
                "ctrl" or "control" => ModifierKeys.Control,
                "alt" => ModifierKeys.Alt,
                "shift" => ModifierKeys.Shift,
                "win" or "windows" => ModifierKeys.Windows,
                _ => ModifierKeys.None
            };
        }

        var keyString = parts[^1].Trim();
        if (Enum.TryParse<Key>(keyString, true, out key))
        {
            return true;
        }

        return false;
    }

    private static uint ConvertToWin32Modifiers(ModifierKeys modifiers)
    {
        // Win32 MOD_ constants
        const uint MOD_ALT = 0x0001;
        const uint MOD_CONTROL = 0x0002;
        const uint MOD_SHIFT = 0x0004;
        const uint MOD_WIN = 0x0008;

        uint result = 0;
        if ((modifiers & ModifierKeys.Alt) != 0) result |= MOD_ALT;
        if ((modifiers & ModifierKeys.Control) != 0) result |= MOD_CONTROL;
        if ((modifiers & ModifierKeys.Shift) != 0) result |= MOD_SHIFT;
        if ((modifiers & ModifierKeys.Windows) != 0) result |= MOD_WIN;

        return result;
    }

    public void Dispose()
    {
        foreach (var id in _hotkeyActions.Keys.ToList())
        {
            UnregisterHotkey(id);
        }
    }

    #region Win32 API

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    #endregion
}

public class HotkeyRegistration : IDisposable
{
    private readonly int _id;
    private readonly HotkeyManager _manager;

    public HotkeyRegistration(int id, HotkeyManager manager)
    {
        _id = id;
        _manager = manager;
    }

    public void Dispose()
    {
        _manager.UnregisterHotkey(_id);
    }
}

public class HotkeyPressedEventArgs : EventArgs
{
    public string HotkeyName { get; set; } = "";
}

public class HotkeyFailedEventArgs : EventArgs
{
    public string HotkeyString { get; set; } = "";
    public string HotkeyName { get; set; } = "";
    public HotkeyFailureReason Reason { get; set; }
}

public enum HotkeyFailureReason
{
    InvalidFormat,
    AlreadyRegistered
}
