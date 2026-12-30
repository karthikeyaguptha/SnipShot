using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Core.Output;
using SnipShot.Core.Settings;
using SnipShot.Native;
using SnipShot.Services;

namespace SnipShot.UI;

/// <summary>A capture kept on screen: always on top, draggable, closed with Esc or the ✕ button.</summary>
public partial class PinWindow : Window
{
    private readonly PixelBuffer _image;
    private readonly AppSettings _settings;

    internal PinWindow(PixelBuffer image, PixelRect bounds, AppSettings settings)
    {
        InitializeComponent();
        _image = image;
        _settings = settings;
        Preview.Source = ImageEncoding.ToBitmapSource(image);

        SourceInitialized += (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            WindowEffects.RoundCorners(hwnd);
            WindowEffects.SetPhysicalBounds(hwnd, bounds);
        };
        // A second pass after load, in case moving to another monitor rescaled the window.
        Loaded += (_, _) => WindowEffects.SetPhysicalBounds(new WindowInteropHelper(this).Handle, bounds);
    }

    internal event Action<string>? Failed;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        CloseButton.Visibility = Visibility.Visible;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        CloseButton.Visibility = Visibility.Collapsed;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close();
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) Copy();
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control) Save();
    }

    private void OnCopy(object sender, RoutedEventArgs e) => Copy();
    private void OnSave(object sender, RoutedEventArgs e) => Save();
    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void Copy()
    {
        try { ClipboardService.SetImage(_image); }
        catch (Exception ex) { Report("Copy failed", ex); }
    }

    private void Save()
    {
        try { Logger.Info("Saved " + SaveService.SaveToFolder(_image, _settings, DateTime.Now)); }
        catch (Exception ex) { Report("Save failed", ex); }
    }

    private void OnSaveAs(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_settings.SaveFolder);
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                InitialDirectory = _settings.SaveFolder,
                FileName = FilenameFormatter.Format(_settings.FilenameTemplate, DateTime.Now),
                Filter = "PNG image|*.png|JPEG image|*.jpg",
                FilterIndex = _settings.Format == ImageFileFormat.Jpeg ? 2 : 1,
                DefaultExt = _settings.Format.Extension(),
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) == true)
                SaveService.SaveAs(_image, dialog.FileName, _settings.JpegQuality);
        }
        catch (Exception ex) { Report("Save failed", ex); }
    }

    private void Report(string what, Exception ex)
    {
        Logger.Error(what, ex);
        Failed?.Invoke($"{what}: {ex.Message}");
    }
}
