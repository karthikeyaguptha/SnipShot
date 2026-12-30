using SnipShot.Core.Geometry;

namespace SnipShot.Core.Thumbnails;

/// <summary>Size and position maths for floating thumbnails and pinned images. Everything is in physical pixels.</summary>
public static class ThumbnailLayout
{
    public const int MaxVisible = 4;

    // Limits in DPI-independent units; multiplied by the monitor scale.
    private const double MinWidth = 240, MaxWidth = 280, MinHeight = 130, MaxHeight = 180;

    public static (int Width, int Height) ThumbnailSize(int imageWidth, int imageHeight, double dpiScale)
    {
        if (imageWidth <= 0) throw new ArgumentOutOfRangeException(nameof(imageWidth));
        if (imageHeight <= 0) throw new ArgumentOutOfRangeException(nameof(imageHeight));
        if (dpiScale <= 0) dpiScale = 1;

        double maxW = MaxWidth * dpiScale, maxH = MaxHeight * dpiScale;
        double fit = Math.Min(1.0, Math.Min(maxW / imageWidth, maxH / imageHeight));

        // The minimum keeps the hover buttons usable even for tiny or very narrow captures.
        int width = (int)Math.Round(Math.Clamp(imageWidth * fit, MinWidth * dpiScale, maxW));
        int height = (int)Math.Round(Math.Clamp(imageHeight * fit, MinHeight * dpiScale, maxH));
        return (width, height);
    }

    /// <summary>Bottom-right stack. Index 0 (oldest) sits in the corner; newer ones are placed above it.</summary>
    public static IReadOnlyList<PixelRect> Stack(PixelRect workArea, IReadOnlyList<(int Width, int Height)> oldestFirst, int margin, int gap)
    {
        var result = new List<PixelRect>(oldestFirst.Count);
        int bottom = workArea.Bottom - margin;
        foreach (var (width, height) in oldestFirst)
        {
            result.Add(new PixelRect(workArea.Right - margin - width, bottom - height, width, height));
            bottom -= height + gap;
        }
        return result;
    }

    /// <summary>How many of the oldest thumbnails must go so the rest respect the limit and fit on screen. The newest always stays.</summary>
    public static int OverflowCount(PixelRect workArea, IReadOnlyList<(int Width, int Height)> oldestFirst, int margin, int gap, int maxVisible = MaxVisible)
    {
        int count = oldestFirst.Count;
        int drop = Math.Max(0, count - maxVisible);
        int available = workArea.Height - 2 * margin;

        while (count - drop > 1)
        {
            int total = gap * (count - drop - 1);
            for (int i = drop; i < count; i++) total += oldestFirst[i].Height;
            if (total <= available) break;
            drop++;
        }
        return drop;
    }

    /// <summary>Pinned image: real size, shrunk to at most 80% of the work area, centred with a small cascade.</summary>
    public static PixelRect PinBounds(PixelRect workArea, int imageWidth, int imageHeight, int cascadeIndex)
    {
        double fit = Math.Min(1.0, Math.Min(workArea.Width * 0.8 / imageWidth, workArea.Height * 0.8 / imageHeight));
        int width = Math.Max(80, (int)Math.Round(imageWidth * fit));
        int height = Math.Max(60, (int)Math.Round(imageHeight * fit));

        int offset = cascadeIndex % 8 * 32;
        int x = workArea.X + (workArea.Width - width) / 2 + offset;
        int y = workArea.Y + (workArea.Height - height) / 2 + offset;

        x = Math.Max(workArea.X, Math.Min(x, workArea.Right - width));
        y = Math.Max(workArea.Y, Math.Min(y, workArea.Bottom - height));
        return new PixelRect(x, y, width, height);
    }
}
