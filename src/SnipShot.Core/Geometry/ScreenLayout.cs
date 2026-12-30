namespace SnipShot.Core.Geometry;

public static class ScreenLayout
{
    /// <summary>Bounding box of all monitors (the "virtual screen").</summary>
    public static PixelRect VirtualBounds(IReadOnlyList<MonitorInfo> monitors)
    {
        PixelRect result = default;
        foreach (var m in monitors) result = result.Union(m.Bounds);
        return result;
    }

    /// <summary>Monitor containing the point, otherwise the nearest one. Null only if there are no monitors.</summary>
    public static MonitorInfo? MonitorAt(IReadOnlyList<MonitorInfo> monitors, int x, int y)
    {
        if (monitors.Count == 0) return null;

        foreach (var m in monitors)
            if (m.Bounds.Contains(x, y)) return m;

        MonitorInfo best = monitors[0];
        long bestDistance = long.MaxValue;
        foreach (var m in monitors)
        {
            int cx = Math.Clamp(x, m.Bounds.X, Math.Max(m.Bounds.X, m.Bounds.Right - 1));
            int cy = Math.Clamp(y, m.Bounds.Y, Math.Max(m.Bounds.Y, m.Bounds.Bottom - 1));
            long dx = x - cx, dy = y - cy;
            long d = dx * dx + dy * dy;
            if (d < bestDistance) { bestDistance = d; best = m; }
        }
        return best;
    }
}
