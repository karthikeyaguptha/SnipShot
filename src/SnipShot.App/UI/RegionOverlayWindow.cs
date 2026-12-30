using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Native;
using SnipShot.Services;

namespace SnipShot.UI;

/// <summary>
/// M0 SPIKE (replaced by the real selection overlay in M3).
/// One borderless topmost window per monitor, placed in PHYSICAL pixels, showing the frozen screen 1:1, dimmed.
/// The info panel proves (or disproves) that placement, DPI and cursor maths are exact on mixed-DPI setups.
/// </summary>
internal sealed class RegionOverlayWindow : Window
{
    private readonly MonitorInfo _monitor;
    private readonly PixelBuffer _frame;
    private readonly Action _closeAll;
    private readonly Image _image;
    private readonly TextBlock _info;
    private double _imageDpi;

    public RegionOverlayWindow(MonitorInfo monitor, PixelBuffer frame, Action closeAll)
    {
        _monitor = monitor;
        _frame = frame;
        _closeAll = closeAll;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        AllowsTransparency = false;
        Background = Brushes.Black;
        WindowStartupLocation = WindowStartupLocation.Manual;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Cursor = Cursors.Cross;

        _image = new Image
        {
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            SnapsToDevicePixels = true,
        };
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.NearestNeighbor);

        var dim = new Border { Background = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0)), IsHitTestVisible = false };
        var frameBorder = new Border { BorderBrush = Brushes.Red, BorderThickness = new Thickness(2), IsHitTestVisible = false };

        _info = new TextBlock
        {
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0)),
            FontFamily = new FontFamily("Consolas"),
            FontSize = 14,
            Padding = new Thickness(10),
            Margin = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
        };

        var root = new Grid();
        root.Children.Add(_image);
        root.Children.Add(dim);
        root.Children.Add(frameBorder);
        root.Children.Add(_info);
        Content = root;

        SourceInitialized += (_, _) => ForcePlacement();
        Loaded += (_, _) => Refresh();
        ContentRendered += (_, _) => Refresh();

        KeyDown += (_, e) => { if (e.Key == Key.Escape) _closeAll(); };
        MouseRightButtonDown += (_, _) => _closeAll();
    }

    /// <summary>WPF positions windows in DPI-scaled units and "helpfully" resizes on DPI change; force exact physical pixels.</summary>
    private void ForcePlacement()
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        var b = _monitor.Bounds;
        if (NativeMethods.GetWindowRect(hwnd, out var r) &&
            r.Left == b.X && r.Top == b.Y && r.Right - r.Left == b.Width && r.Bottom - r.Top == b.Height)
            return;

        NativeMethods.SetWindowPos(hwnd, NativeMethods.HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, NativeMethods.SWP_NOACTIVATE);
    }

    private void Refresh()
    {
        ForcePlacement();
        UpdateImage();
        UpdateInfo(null);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(new Action(Refresh), DispatcherPriority.Loaded);
    }

    private void UpdateImage()
    {
        double dpi = 96.0 * VisualTreeHelper.GetDpi(this).DpiScaleX;
        if (Math.Abs(dpi - _imageDpi) < 0.01 && _image.Source is not null) return;

        _imageDpi = dpi;
        _image.Source = ImageEncoding.ToBitmapSource(_frame, dpi, dpi);   // bitmap dpi == window dpi => exactly 1 pixel per pixel
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        UpdateInfo(e);
    }

    private void UpdateInfo(MouseEventArgs? e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        var dpi = VisualTreeHelper.GetDpi(this);
        var b = _monitor.Bounds;

        NativeMethods.RECT rect = default;
        uint win32Dpi = 0;
        if (hwnd != IntPtr.Zero)
        {
            NativeMethods.GetWindowRect(hwnd, out rect);
            win32Dpi = NativeMethods.GetDpiForWindow(hwnd);
        }

        bool placementOk = rect.Left == b.X && rect.Top == b.Y && rect.Right - rect.Left == b.Width && rect.Bottom - rect.Top == b.Height;

        var sb = new StringBuilder();
        sb.AppendLine("SnipShot — M0 DPI spike overlay   (Esc / right-click closes all)");
        sb.AppendLine($"Monitor        : {_monitor.DeviceName}{(_monitor.IsPrimary ? " (primary)" : "")}");
        sb.AppendLine($"Bounds (px)    : X={b.X} Y={b.Y}  {b.Width}x{b.Height}");
        sb.AppendLine($"Monitor scale  : {_monitor.DpiScale:P0}");
        sb.AppendLine($"Window DPI     : WPF {dpi.PixelsPerInchX:0} ({dpi.DpiScaleX:P0}) | Win32 {win32Dpi}");
        sb.AppendLine($"Window rect    : X={rect.Left} Y={rect.Top}  {rect.Right - rect.Left}x{rect.Bottom - rect.Top}  => {(placementOk ? "OK" : "MISMATCH")}");
        sb.AppendLine($"Frozen frame   : {_frame.Width}x{_frame.Height} px");

        if (e is not null && hwnd != IntPtr.Zero)
        {
            Point p = e.GetPosition(this);                       // WPF units relative to window
            double wpfX = rect.Left + p.X * dpi.DpiScaleX;       // converted back to physical screen pixels
            double wpfY = rect.Top + p.Y * dpi.DpiScaleY;
            NativeMethods.GetCursorPos(out var cursor);
            sb.AppendLine($"Cursor Win32   : {cursor.X}, {cursor.Y}");
            sb.AppendLine($"Cursor via WPF : {wpfX:0.0}, {wpfY:0.0}   delta = {wpfX - cursor.X:0.0}, {wpfY - cursor.Y:0.0}");
        }
        else
        {
            sb.AppendLine("Move the mouse over this screen to compare cursor positions.");
        }

        _info.Text = sb.ToString().TrimEnd();
    }
}
