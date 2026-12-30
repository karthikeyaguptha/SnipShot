using System.Diagnostics;
using SnipShot.Core;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Core.Settings;
using SnipShot.Native;
using SnipShot.Services;
using SnipShot.UI;

namespace SnipShot.Shell;

/// <summary>Runs the capture flows: full capture (M1) with floating thumbnail (M2); region = M0 spike overlay (selection arrives in M3).</summary>
internal sealed class CaptureCoordinator
{
    private readonly Func<AppSettings> _getSettings;
    private readonly TrayIconController _tray;
    private readonly ThumbnailManager _thumbnails;
    private readonly List<RegionOverlayWindow> _overlays = new();

    public CaptureCoordinator(Func<AppSettings> getSettings, TrayIconController tray, ThumbnailManager thumbnails)
    {
        _thumbnails = thumbnails;
        _getSettings = getSettings;
        _tray = tray;
    }

    public bool IsRegionSessionActive => _overlays.Count > 0;

    // ------------------------------------------------------------------ full screen
    public void CaptureFull()
    {
        if (IsRegionSessionActive) return;

        try
        {
            var settings = _getSettings();
            var timer = Stopwatch.StartNew();

            var monitors = MonitorService.GetMonitors();
            if (monitors.Count == 0) throw new InvalidOperationException("No monitors were found.");

            PixelRect area;
            string source;
            if (settings.FullCaptureAllMonitors)
            {
                area = ScreenLayout.VirtualBounds(monitors);
                source = "all monitors";
            }
            else
            {
                NativeMethods.GetCursorPos(out var cursor);
                var monitor = ScreenLayout.MonitorAt(monitors, cursor.X, cursor.Y)!;
                area = monitor.Bounds;
                source = monitor.DeviceName;
            }

            PixelBuffer image = ScreenCaptureService.Capture(area);
            Logger.Info($"Full capture {image.Width}x{image.Height} from {source} in {timer.ElapsedMilliseconds} ms");

            Deliver(image, settings, "Full screenshot");
        }
        catch (Exception ex)
        {
            Logger.Error("Full capture failed", ex);
            _tray.ShowBalloon(AppInfo.Name, "Capture failed: " + ex.Message);
        }
    }

    private void Deliver(PixelBuffer image, AppSettings settings, string title)
    {
        var actions = new List<string>();
        string? savedPath = null;

        // Never throw a capture away: with no thumbnail and both options off, still copy it.
        bool copy = settings.AutoCopy || (!settings.AutoSave && !settings.ShowThumbnail);
        if (copy)
        {
            ClipboardService.SetImage(image);
            actions.Add("copied to clipboard");
        }

        if (settings.AutoSave)
        {
            savedPath = SaveService.SaveToFolder(image, settings, DateTime.Now);
            Logger.Info("Saved " + savedPath);
            actions.Add("saved to " + savedPath);
        }

        if (settings.ShowThumbnail)
        {
            try
            {
                _thumbnails.Show(image, savedPath, settings);
                return;   // a notification would pop up in the same corner and cover the thumbnail
            }
            catch (Exception ex)
            {
                Logger.Error("Could not show the thumbnail", ex);
                if (!copy && savedPath is null)
                {
                    ClipboardService.SetImage(image);
                    actions.Add("copied to clipboard");
                }
            }
        }

        if (settings.ShowNotification)
            _tray.ShowBalloon(title, $"{image.Width} × {image.Height} px — {string.Join(", ", actions)}");
    }

    // ------------------------------------------------------------------ region (M0 spike)
    public void CaptureRegion()
    {
        if (IsRegionSessionActive) return;

        try
        {
            var monitors = MonitorService.GetMonitors();
            if (monitors.Count == 0) throw new InvalidOperationException("No monitors were found.");

            // 1) Freeze: capture every monitor BEFORE any overlay window exists, so we never capture ourselves.
            var frames = new List<(MonitorInfo Monitor, PixelBuffer Frame)>();
            foreach (var monitor in monitors)
                frames.Add((monitor, ScreenCaptureService.Capture(monitor.Bounds)));

            Logger.Info("Region spike: " + string.Join(" | ", monitors.Select(m =>
                $"{m.DeviceName} {m.Bounds.Width}x{m.Bounds.Height}@({m.Bounds.X},{m.Bounds.Y}) scale {m.DpiScale:0.00}")));

            _thumbnails.SetSuspended(true);   // thumbnails must not sit on top of the overlay

            // 2) One topmost overlay per monitor.
            foreach (var (monitor, frame) in frames)
            {
                var window = new RegionOverlayWindow(monitor, frame, CloseOverlays);
                window.Closed += (_, _) =>
                {
                    _overlays.Remove(window);
                    if (_overlays.Count == 0) _thumbnails.SetSuspended(false);
                };
                _overlays.Add(window);
                window.Show();
            }

            _overlays[0].Activate();
        }
        catch (Exception ex)
        {
            Logger.Error("Region capture failed", ex);
            CloseOverlays();
            _tray.ShowBalloon(AppInfo.Name, "Capture failed: " + ex.Message);
        }
    }

    private void CloseOverlays()
    {
        foreach (var window in _overlays.ToList())
            window.Close();
        _overlays.Clear();
        _thumbnails.SetSuspended(false);
    }
}
