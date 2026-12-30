using System.Runtime.InteropServices;
using SnipShot.Core.Geometry;
using SnipShot.Native;

namespace SnipShot.Services;

internal static class MonitorService
{
    /// <summary>All monitors in PHYSICAL pixels (requires the PerMonitorV2 manifest). Primary first, then left-to-right.</summary>
    public static IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var list = new List<MonitorInfo>();

        NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdc, ref NativeMethods.RECT rect, IntPtr data) =>
        {
            var info = new NativeMethods.MONITORINFOEX { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>() };
            if (!NativeMethods.GetMonitorInfo(hMonitor, ref info)) return true;

            double scale = 1.0;
            if (NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0)
                scale = dpiX / 96.0;

            list.Add(new MonitorInfo(
                info.szDevice ?? string.Empty,
                ToRect(info.rcMonitor),
                ToRect(info.rcWork),
                scale,
                (info.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0));
            return true;
        };

        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);

        return list.OrderByDescending(m => m.IsPrimary).ThenBy(m => m.Bounds.X).ThenBy(m => m.Bounds.Y).ToList();
    }

    private static PixelRect ToRect(NativeMethods.RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
}
