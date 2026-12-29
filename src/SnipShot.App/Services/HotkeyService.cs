using System.Windows.Interop;
using SnipShot.Core.Hotkeys;
using SnipShot.Native;

namespace SnipShot.Services;

internal enum HotkeyAction
{
    CaptureRegion = 1,
    CaptureFull = 2,
}

/// <summary>Global hotkeys via RegisterHotKey on a hidden message-only window. Events fire on the UI thread.</summary>
internal sealed class HotkeyService : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, HotkeyAction> _registered = new();

    public event Action<HotkeyAction>? HotkeyPressed;

    public HotkeyService()
    {
        var parameters = new HwndSourceParameters("SnipShotHotkeyWindow")
        {
            ParentWindow = NativeMethods.HWND_MESSAGE,   // message-only window: invisible, no taskbar entry
            Width = 0,
            Height = 0,
            WindowStyle = 0,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    /// <summary>Registers (or re-registers) an action. On failure returns false with a human-readable reason.</summary>
    public bool TryRegister(HotkeyAction action, HotkeyGesture gesture, out string? error)
    {
        Unregister(action);

        int id = (int)action;
        uint modifiers = (uint)gesture.Modifiers | NativeMethods.MOD_NOREPEAT;
        if (NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, (uint)gesture.VirtualKey))
        {
            _registered[id] = action;
            error = null;
            return true;
        }

        int code = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        error = code == NativeMethods.ERROR_HOTKEY_ALREADY_REGISTERED
            ? "already in use by Windows or another application. Choose a different combination."
            : $"could not be registered (Windows error {code}).";
        return false;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered.Keys.ToList())
            NativeMethods.UnregisterHotKey(_source.Handle, id);
        _registered.Clear();
    }

    public void Unregister(HotkeyAction action)
    {
        int id = (int)action;
        if (_registered.Remove(id))
            NativeMethods.UnregisterHotKey(_source.Handle, id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && _registered.TryGetValue(wParam.ToInt32(), out var action))
        {
            handled = true;
            HotkeyPressed?.Invoke(action);
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
