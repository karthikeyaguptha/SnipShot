using SnipShot.Core.Geometry;
using SnipShot.Core.Thumbnails;

namespace SnipShot.Core.Tests;

public class ThumbnailLayoutTests
{
    private static readonly PixelRect Work = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(10, 10, 1.0, 240, 130)]      // tiny capture: minimum size
    [InlineData(100, 5000, 1.0, 240, 180)]   // very tall
    [InlineData(5000, 100, 1.0, 280, 130)]   // very wide
    [InlineData(4000, 2000, 1.5, 420, 210)]  // scales with the monitor DPI
    public void ThumbnailSize_StaysWithinLimits(int w, int h, double scale, int expectedW, int expectedH)
    {
        var size = ThumbnailLayout.ThumbnailSize(w, h, scale);
        Assert.Equal(expectedW, size.Width);
        Assert.Equal(expectedH, size.Height);
    }

    [Fact]
    public void ThumbnailSize_RejectsEmptyImage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThumbnailLayout.ThumbnailSize(0, 10, 1));
    }

    [Fact]
    public void Stack_GrowsUpwardFromBottomRight()
    {
        var rects = ThumbnailLayout.Stack(Work, new[] { (280, 160), (240, 130) }, margin: 16, gap: 10);
        Assert.Equal(new PixelRect(1624, 864, 280, 160), rects[0]);
        Assert.Equal(new PixelRect(1664, 724, 240, 130), rects[1]);
    }

    [Fact]
    public void Stack_WorksOnMonitorWithNegativeCoordinates()
    {
        var rects = ThumbnailLayout.Stack(new PixelRect(-1280, 100, 1280, 984), new[] { (240, 130) }, 16, 10);
        Assert.Equal(new PixelRect(-256, 938, 240, 130), rects[0]);
    }

    [Fact]
    public void Overflow_LimitsTheNumberShown()
    {
        var six = Enumerable.Repeat((240, 130), 6).ToList();
        Assert.Equal(2, ThumbnailLayout.OverflowCount(Work, six, 16, 10));
    }

    [Fact]
    public void Overflow_DropsOldestWhenScreenIsShort()
    {
        var four = Enumerable.Repeat((240, 160), 4).ToList();
        Assert.Equal(2, ThumbnailLayout.OverflowCount(new PixelRect(0, 0, 800, 400), four, 16, 10));
    }

    [Fact]
    public void Overflow_AlwaysKeepsTheNewest()
    {
        Assert.Equal(0, ThumbnailLayout.OverflowCount(new PixelRect(0, 0, 800, 100), new[] { (240, 500) }, 16, 10));
    }

    [Fact]
    public void Pin_SmallImageKeepsRealSizeAndIsCentred()
    {
        Assert.Equal(new PixelRect(760, 370, 400, 300), ThumbnailLayout.PinBounds(Work, 400, 300, 0));
        Assert.Equal(new PixelRect(792, 402, 400, 300), ThumbnailLayout.PinBounds(Work, 400, 300, 1));
    }

    [Fact]
    public void Pin_LargeImageIsShrunkToEightyPercent()
    {
        var r = ThumbnailLayout.PinBounds(Work, 3840, 2160, 0);
        Assert.Equal(832, r.Height);
        Assert.Equal(1479, r.Width);
    }
}

public class DismissCountdownTests
{
    private static TimeSpan Seconds(double s) => TimeSpan.FromSeconds(s);

    [Fact]
    public void ExpiresAfterDuration()
    {
        var c = new DismissCountdown(Seconds(6));
        Assert.False(c.Advance(Seconds(5)));
        Assert.True(c.Advance(Seconds(1)));
    }

    [Fact]
    public void DoesNotRunWhilePaused()
    {
        var c = new DismissCountdown(Seconds(6));
        c.SetPaused(true);
        Assert.False(c.Advance(Seconds(100)));
        Assert.Equal(Seconds(6), c.Remaining);
    }

    [Fact]
    public void ResumeGivesAtLeastTwoSeconds()
    {
        var c = new DismissCountdown(Seconds(6));
        c.Advance(Seconds(5.5));
        c.SetPaused(true);
        c.SetPaused(false);
        Assert.Equal(Seconds(2), c.Remaining);
    }

    [Fact]
    public void ShortDurationsAreNotExtended()
    {
        var c = new DismissCountdown(Seconds(1));
        c.SetPaused(true);
        c.SetPaused(false);
        Assert.Equal(Seconds(1), c.Remaining);
    }
}
