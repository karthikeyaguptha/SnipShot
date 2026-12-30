using System.Diagnostics;
using System.Windows.Threading;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Core.Settings;
using SnipShot.Core.Thumbnails;
using SnipShot.Native;
using SnipShot.Services;

namespace SnipShot.UI;

/// <summary>Owns the thumbnail stack (one per monitor), their auto-dismiss timer and pinned windows.</summary>
internal sealed class ThumbnailManager
{
    private const int Margin = 16;   // DPI-independent units
    private const int Gap = 10;

    private readonly Action<string> _reportError;
    private readonly List<ThumbnailWindow> _items = new();   // oldest first
    private readonly List<PinWindow> _pins = new();
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private bool _suspended;

    public ThumbnailManager(Action<string> reportError)
    {
        _reportError = reportError;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += OnTick;
    }

    public void Show(PixelBuffer image, string? savedPath, AppSettings settings)
    {
        var monitors = MonitorService.GetMonitors();
        NativeMethods.GetCursorPos(out var cursor);
        MonitorInfo monitor = ScreenLayout.MonitorAt(monitors, cursor.X, cursor.Y)
                              ?? throw new InvalidOperationException("No monitors were found.");

        var window = new ThumbnailWindow(image, savedPath, monitor, settings.Clone());
        window.Failed += _reportError;
        window.PinRequested += Pin;
        window.Closed += (_, _) =>
        {
            _items.Remove(window);
            Layout(window.Monitor);
            if (_items.Count == 0) _timer.Stop();
        };

        _items.Add(window);
        Layout(monitor);              // sets the position before the window becomes visible
        if (!_suspended) window.Show();

        if (!_timer.IsEnabled)
        {
            _clock.Restart();
            _timer.Start();
        }
    }

    /// <summary>Hide everything (and stop counting down) while the region overlay is open.</summary>
    public void SetSuspended(bool suspended)
    {
        if (_suspended == suspended) return;
        _suspended = suspended;

        foreach (var window in _items.ToList())
        {
            if (suspended) window.Hide();
            else window.Show();
        }
        if (!suspended)
        {
            foreach (var monitor in _items.Select(w => w.Monitor).DistinctBy(m => m.DeviceName).ToList())
                Layout(monitor);
        }
        _clock.Restart();
    }

    public void CloseAll()
    {
        foreach (var window in _items.ToList()) window.Close();
        foreach (var pin in _pins.ToList()) pin.Close();
        _timer.Stop();
    }

    private void Pin(ThumbnailWindow source)
    {
        try
        {
            PixelRect bounds = ThumbnailLayout.PinBounds(source.Monitor.WorkArea, source.Image.Width, source.Image.Height, _pins.Count);
            var pin = new PinWindow(source.Image, bounds, source.Settings);
            pin.Failed += _reportError;
            pin.Closed += (_, _) => _pins.Remove(pin);
            _pins.Add(pin);
            source.Close();
            pin.Show();
            pin.Activate();           // so Esc works straight away
        }
        catch (Exception ex)
        {
            Logger.Error("Pin failed", ex);
            _reportError("Pin failed: " + ex.Message);
        }
    }

    private void Layout(MonitorInfo monitor)
    {
        var group = _items.Where(w => w.Monitor.DeviceName == monitor.DeviceName).ToList();
        if (group.Count == 0) return;

        double scale = monitor.DpiScale;
        int margin = (int)Math.Round(Margin * scale);
        int gap = (int)Math.Round(Gap * scale);

        var sizes = group.Select(w => ThumbnailLayout.ThumbnailSize(w.Image.Width, w.Image.Height, scale)).ToList();
        int drop = ThumbnailLayout.OverflowCount(monitor.WorkArea, sizes, margin, gap);
        if (drop > 0)
        {
            foreach (var old in group.Take(drop).ToList())
                old.Close();          // the Closed handler lays the rest out again
            return;
        }

        var rects = ThumbnailLayout.Stack(monitor.WorkArea, sizes, margin, gap);
        for (int i = 0; i < group.Count; i++)
            group[i].MoveTo(rects[i]);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        TimeSpan elapsed = _clock.Elapsed;
        _clock.Restart();
        if (_suspended) return;

        foreach (var window in _items.ToList())
            if (window.Countdown.Advance(elapsed))
                window.Close();
    }
}
