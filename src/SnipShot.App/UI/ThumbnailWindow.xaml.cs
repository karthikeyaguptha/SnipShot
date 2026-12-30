using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Core.Settings;
using SnipShot.Core.Thumbnails;
using SnipShot.Native;
using SnipShot.Services;

namespace SnipShot.UI;

/// <summary>The floating preview shown after a capture. Never takes focus and never appears in screenshots.</summary>
public partial class ThumbnailWindow : Window
{
    private readonly AppSettings _settings;
    private readonly DateTime _capturedAt = DateTime.Now;
    private string? _savedPath;
    private PixelRect _bounds;
    private Point? _dragStart;
    private bool _hovered;
    private bool _dragging;

    internal ThumbnailWindow(PixelBuffer image, string? savedPath, MonitorInfo monitor, AppSettings settings)
    {
        InitializeComponent();

        Image = image;
        Monitor = monitor;
        _settings = settings;
        _savedPath = savedPath;
        Countdown = new DismissCountdown(TimeSpan.FromSeconds(settings.ThumbnailSeconds));
        Preview.Source = ImageEncoding.ToBitmapSource(image);
        UpdateSaveState();

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => ApplyBounds();
    }

    internal PixelBuffer Image { get; }
    internal MonitorInfo Monitor { get; }
    internal AppSettings Settings => _settings;
    internal DismissCountdown Countdown { get; }

    internal event Action<ThumbnailWindow>? PinRequested;
    internal event Action<string>? Failed;

    internal void MoveTo(PixelRect bounds)
    {
        _bounds = bounds;
        ApplyBounds();
    }

    private void ApplyBounds()
    {
        if (!_bounds.IsEmpty)
            WindowEffects.SetPhysicalBounds(new WindowInteropHelper(this).Handle, _bounds);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        WindowEffects.MakeNoActivateToolWindow(hwnd);
        if (!WindowEffects.ExcludeFromCapture(hwnd)) Logger.Warn("Thumbnail could not be excluded from screen capture.");
        WindowEffects.RoundCorners(hwnd);
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        ApplyBounds();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WindowEffects.WM_MOUSEACTIVATE)
        {
            handled = true;
            return new IntPtr(WindowEffects.MA_NOACTIVATE);   // clicking a button must not steal focus
        }
        return IntPtr.Zero;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(new Action(ApplyBounds));
    }

    // ------------------------------------------------------------ hover
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Actions.Visibility = Visibility.Visible;
        UpdatePause();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _dragStart = null;
        Actions.Visibility = Visibility.Collapsed;
        UpdatePause();
    }

    private void UpdatePause() => Countdown.SetPaused(_hovered || _dragging);

    // ------------------------------------------------------------ drag into other apps
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);            // buttons handle their own clicks, so this is the preview area
        _dragStart = e.GetPosition(this);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragStart is not { } start || _dragging) return;
        if (e.LeftButton != MouseButtonState.Pressed) { _dragStart = null; return; }

        Vector moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _dragStart = null;
        _dragging = true;
        UpdatePause();
        try
        {
            string path = DragExport.CreateFile(Image, _settings, _capturedAt);
            var data = new DataObject();
            data.SetFileDropList(new StringCollection { path });          // Explorer, Slack, Teams
            data.SetImage(ImageEncoding.ToBitmapSource(Image));           // apps that want a picture
            DragDrop.DoDragDrop(this, data, DragDropEffects.Copy);
        }
        catch (Exception ex)
        {
            Report("Drag failed", ex);
        }
        finally
        {
            _dragging = false;
            _hovered = IsMouseOver;
            UpdatePause();
        }
    }

    // ------------------------------------------------------------ buttons
    private void OnCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            ClipboardService.SetImage(Image);
            CopyButton.Content = "Copied ✓";
        }
        catch (Exception ex) { Report("Copy failed", ex); }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        try
        {
            _savedPath = SaveService.SaveToFolder(Image, _settings, _capturedAt);
            Logger.Info("Saved " + _savedPath);
            UpdateSaveState();
        }
        catch (Exception ex) { Report("Save failed", ex); }
    }

    private void UpdateSaveState()
    {
        bool saved = _savedPath is not null;
        SaveButton.Content = saved ? "Saved ✓" : "Save";
        SaveButton.IsEnabled = !saved;
        FolderButton.Visibility = saved ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_savedPath}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { Report("Could not open the folder", ex); }
    }

    private void OnPin(object sender, RoutedEventArgs e) => PinRequested?.Invoke(this);

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void Report(string what, Exception ex)
    {
        Logger.Error(what, ex);
        Failed?.Invoke($"{what}: {ex.Message}");
    }
}
