using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;

namespace SnipShot.Core.Tests;

public class PixelRectTests
{
    [Fact]
    public void FromPoints_NormalisesAnyDragDirection()
    {
        Assert.Equal(new PixelRect(5, 8, 5, 12), PixelRect.FromPoints(10, 20, 5, 8));
        Assert.Equal(new PixelRect(5, 8, 5, 12), PixelRect.FromPoints(5, 8, 10, 20));
    }

    [Fact]
    public void Contains_RightAndBottomAreExclusive()
    {
        var r = new PixelRect(10, 10, 5, 5);
        Assert.True(r.Contains(10, 10));
        Assert.True(r.Contains(14, 14));
        Assert.False(r.Contains(15, 14));
        Assert.False(r.Contains(14, 15));
        Assert.False(r.Contains(9, 10));
    }

    [Fact]
    public void Intersect_Overlap()
    {
        var result = new PixelRect(0, 0, 10, 10).Intersect(new PixelRect(5, 6, 10, 10));
        Assert.Equal(new PixelRect(5, 6, 5, 4), result);
    }

    [Fact]
    public void Intersect_NoOverlap_IsEmpty()
    {
        Assert.True(new PixelRect(0, 0, 10, 10).Intersect(new PixelRect(10, 0, 5, 5)).IsEmpty);
        Assert.True(new PixelRect(0, 0, 10, 10).Intersect(new PixelRect(50, 50, 5, 5)).IsEmpty);
    }

    [Fact]
    public void Union_IgnoresEmpty()
    {
        var a = new PixelRect(-5, 2, 10, 10);
        Assert.Equal(a, default(PixelRect).Union(a));
        Assert.Equal(a, a.Union(default));
        Assert.Equal(new PixelRect(-5, 0, 25, 12), a.Union(new PixelRect(10, 0, 10, 5)));
    }
}

public class ScreenLayoutTests
{
    private static readonly MonitorInfo Primary =
        new(@"\\.\DISPLAY1", new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1040), 1.0, true);
    private static readonly MonitorInfo Left =
        new(@"\\.\DISPLAY2", new PixelRect(-1280, 100, 1280, 1024), new PixelRect(-1280, 100, 1280, 1024), 1.5, false);

    [Fact]
    public void VirtualBounds_HandlesNegativeCoordinates()
    {
        Assert.Equal(new PixelRect(-1280, 0, 3200, 1124), ScreenLayout.VirtualBounds(new[] { Primary, Left }));
    }

    [Fact]
    public void MonitorAt_FindsContainingMonitor()
    {
        var monitors = new[] { Primary, Left };
        Assert.Same(Left, ScreenLayout.MonitorAt(monitors, -5, 150));
        Assert.Same(Primary, ScreenLayout.MonitorAt(monitors, 100, 100));
    }

    [Fact]
    public void MonitorAt_OutsideEverything_PicksNearest()
    {
        Assert.Same(Left, ScreenLayout.MonitorAt(new[] { Primary, Left }, -1500, 50));
        Assert.Same(Primary, ScreenLayout.MonitorAt(new[] { Primary, Left }, 5000, 5000));
    }

    [Fact]
    public void MonitorAt_NoMonitors_ReturnsNull()
    {
        Assert.Null(ScreenLayout.MonitorAt(Array.Empty<MonitorInfo>(), 0, 0));
    }
}

public class PixelBufferTests
{
    // Pixel (x,y) = B:x, G:y, R:x+y, A:0
    private static PixelBuffer Pattern(int w, int h)
    {
        var b = new PixelBuffer(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * b.Stride + x * 4;
                b.Pixels[i] = (byte)x;
                b.Pixels[i + 1] = (byte)y;
                b.Pixels[i + 2] = (byte)(x + y);
                b.Pixels[i + 3] = 0;
            }
        return b;
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PixelBuffer(0, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PixelBuffer(5, -1));
        Assert.Throws<ArgumentException>(() => new PixelBuffer(2, 2, new byte[15]));
    }

    [Fact]
    public void ForceOpaque_SetsAlphaOnly()
    {
        var b = Pattern(3, 2);
        b.ForceOpaque();
        Assert.Equal((byte)2, b.GetPixel(2, 1).B);
        Assert.Equal((byte)1, b.GetPixel(2, 1).G);
        Assert.Equal((byte)255, b.GetPixel(2, 1).A);
        Assert.Equal((byte)255, b.GetPixel(0, 0).A);
    }

    [Fact]
    public void Crop_CopiesTheRightPixels()
    {
        var crop = Pattern(4, 3).Crop(new PixelRect(1, 1, 2, 2));
        Assert.Equal(2, crop.Width);
        Assert.Equal(2, crop.Height);
        Assert.Equal((byte)1, crop.GetPixel(0, 0).B);   // source x=1
        Assert.Equal((byte)1, crop.GetPixel(0, 0).G);   // source y=1
        Assert.Equal((byte)2, crop.GetPixel(1, 0).B);   // source x=2
        Assert.Equal((byte)2, crop.GetPixel(0, 1).G);   // source y=2
        Assert.Equal((byte)4, crop.GetPixel(1, 1).R);   // x+y = 2+2... source (2,2)
    }

    [Fact]
    public void Crop_ClampsToImage()
    {
        var crop = Pattern(4, 3).Crop(new PixelRect(3, 2, 5, 5));
        Assert.Equal(1, crop.Width);
        Assert.Equal(1, crop.Height);
        Assert.Equal((byte)3, crop.GetPixel(0, 0).B);
    }

    [Fact]
    public void Crop_OutsideImage_Throws()
    {
        Assert.Throws<ArgumentException>(() => Pattern(4, 3).Crop(new PixelRect(10, 10, 2, 2)));
    }
}
