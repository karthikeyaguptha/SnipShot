namespace SnipShot.Core.Geometry;

/// <param name="DeviceName">Windows device name, e.g. \\.\DISPLAY1</param>
/// <param name="Bounds">Monitor bounds in virtual-screen physical pixels (can have negative X/Y).</param>
/// <param name="WorkArea">Bounds minus taskbar, same coordinate space.</param>
/// <param name="DpiScale">1.0 = 100%, 1.25 = 125%, ...</param>
public sealed record MonitorInfo(string DeviceName, PixelRect Bounds, PixelRect WorkArea, double DpiScale, bool IsPrimary);
