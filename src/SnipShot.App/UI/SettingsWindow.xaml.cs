using System.Windows;
using System.Windows.Controls;
using SnipShot.Core.Output;
using SnipShot.Core.Settings;

namespace SnipShot.UI;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _working;
    private readonly Func<AppSettings, IReadOnlyList<string>> _apply;
    private readonly bool _ready;

    internal SettingsWindow(AppSettings settings, Func<AppSettings, IReadOnlyList<string>> apply)
    {
        InitializeComponent();
        _working = settings;
        _apply = apply;

        RegionBox.SetGesture(settings.RegionHotkey);
        FullBox.SetGesture(settings.FullHotkey);

        FolderBox.Text = settings.SaveFolder;
        FormatCombo.ItemsSource = new[] { "PNG", "JPEG" };
        FormatCombo.SelectedIndex = settings.Format == ImageFileFormat.Jpeg ? 1 : 0;
        QualitySlider.Value = settings.JpegQuality;
        TemplateBox.Text = settings.FilenameTemplate;

        AutoCopyCheck.IsChecked = settings.AutoCopy;
        AutoSaveCheck.IsChecked = settings.AutoSave;
        AllMonitorsCheck.IsChecked = settings.FullCaptureAllMonitors;
        ThumbnailCheck.IsChecked = settings.ShowThumbnail;
        SecondsSlider.Value = settings.ThumbnailSeconds;
        NotifyCheck.IsChecked = settings.ShowNotification;
        StartupCheck.IsChecked = settings.RunAtStartup;

        _ready = true;
        UpdateQualityUi();
        UpdatePreview();
        UpdateSecondsLabel();
    }

    private ImageFileFormat SelectedFormat => FormatCombo.SelectedIndex == 1 ? ImageFileFormat.Jpeg : ImageFileFormat.Png;

    private void UpdateQualityUi()
    {
        QualitySlider.IsEnabled = SelectedFormat == ImageFileFormat.Jpeg;
        QualityLabel.Text = ((int)QualitySlider.Value).ToString();
    }

    private void UpdatePreview()
    {
        string name = FilenameFormatter.Format(TemplateBox.Text, DateTime.Now) + SelectedFormat.Extension();
        PreviewText.Text = "Example: " + name;
    }

    private void OnFormatChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        UpdateQualityUi();
        UpdatePreview();
    }

    private void OnQualityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_ready) return;
        UpdateQualityUi();
    }

    private void UpdateSecondsLabel() => SecondsLabel.Text = $"{(int)SecondsSlider.Value} seconds";

    private void OnSecondsChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_ready) return;
        UpdateSecondsLabel();
    }

    private void OnTemplateChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready) return;
        UpdatePreview();
    }

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Choose the folder for saved screenshots",
            InitialDirectory = FolderBox.Text,
        };
        if (dialog.ShowDialog(this) == true)
            FolderBox.Text = dialog.FolderName;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var errors = new List<string>();

        if (!RegionBox.IsValid(out string? regionError)) errors.Add("Region hotkey: " + regionError);
        if (!FullBox.IsValid(out string? fullError)) errors.Add("Full-screen hotkey: " + fullError);
        if (errors.Count == 0 && RegionBox.Gesture == FullBox.Gesture) errors.Add("The two hotkeys must be different.");
        if (string.IsNullOrWhiteSpace(FolderBox.Text)) errors.Add("Choose a save folder.");

        if (errors.Count > 0)
        {
            ShowWarnings(errors);
            return;
        }

        var s = _working;
        s.RegionHotkey = RegionBox.Gesture!.Value.ToString();
        s.FullHotkey = FullBox.Gesture!.Value.ToString();
        s.SaveFolder = FolderBox.Text.Trim();
        s.Format = SelectedFormat;
        s.JpegQuality = (int)QualitySlider.Value;
        s.FilenameTemplate = TemplateBox.Text;
        s.AutoCopy = AutoCopyCheck.IsChecked == true;
        s.AutoSave = AutoSaveCheck.IsChecked == true;
        s.FullCaptureAllMonitors = AllMonitorsCheck.IsChecked == true;
        s.ShowThumbnail = ThumbnailCheck.IsChecked == true;
        s.ThumbnailSeconds = (int)SecondsSlider.Value;
        s.ShowNotification = NotifyCheck.IsChecked == true;
        s.RunAtStartup = StartupCheck.IsChecked == true;

        IReadOnlyList<string> problems = _apply(s);
        if (problems.Count == 0)
        {
            Close();
        }
        else
        {
            // Settings were saved, but a hotkey could not be registered: stay open so the user can pick another one.
            ShowWarnings(problems);
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private void ShowWarnings(IEnumerable<string> messages)
    {
        WarningText.Text = string.Join(Environment.NewLine, messages);
        WarningText.Visibility = Visibility.Visible;
    }
}
