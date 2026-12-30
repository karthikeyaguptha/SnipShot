using System.Runtime.InteropServices;
using SnipShot.Core.Geometry;

namespace SnipShot.Native;

/// <summary>Window behaviours WPF does not expose: no-focus tool window, capture exclusion, rounded corners, exact pixels.</summary>
internal static class WindowEffects
{
    public const int WM_MOUSEACTIVATE = 0x0021;
    public const int MA_NOACTIVATE = 3;

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOOLWINDOW = 0x00000080;     // not listed in Alt-Tab
    private const long WS_EX_NOACTIVATE = 0x08000000;     // never takes keyboard focus
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void MakeNoActivateToolWindow(IntPtr hwnd)
    {
        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
    }

    /// <summary>Keeps the window out of screenshots and screen sharing.</summary>
    public static bool ExcludeFromCapture(IntPtr hwnd) => SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);

    public static void RoundCorners(IntPtr hwnd)
    {
        int preference = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
    }

    /// <summary>Places a topmost window at an exact rectangle in physical pixels, without activating it.</summary>
    public static void SetPhysicalBounds(IntPtr hwnd, PixelRect r)
    {
        if (hwnd == IntPtr.Zero) return;
        if (NativeMethods.GetWindowRect(hwnd, out var now) &&
            now.Left == r.X && now.Top == r.Y && now.Right - now.Left == r.Width && now.Bottom - now.Top == r.Height)
            return;

        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, r.X, r.Y, r.Width, r.Height, NativeMethods.SWP_NOACTIVATE);
    }
}
