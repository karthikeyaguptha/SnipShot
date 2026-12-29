using SnipShot.Core.Hotkeys;
using SnipShot.Core.Output;

namespace SnipShot.Core.Settings;

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;

    // Hotkeys (text form so the JSON file is human-editable)
    public string RegionHotkey { get; set; } = AppInfo.DefaultRegionHotkey;
    public string FullHotkey { get; set; } = AppInfo.DefaultFullHotkey;

    // Saving
    public string SaveFolder { get; set; } = DefaultSaveFolder();
    public ImageFileFormat Format { get; set; } = ImageFileFormat.Png;
    public int JpegQuality { get; set; } = 90;
    public string FilenameTemplate { get; set; } = FilenameFormatter.DefaultTemplate;

    // Behaviour
    public bool AutoCopy { get; set; } = true;
    public bool AutoSave { get; set; } = false;
    public bool FullCaptureAllMonitors { get; set; } = false;
    public bool ShowNotification { get; set; } = true;
    public bool RunAtStartup { get; set; } = false;

    // Floating thumbnail (implemented in milestone M2; stored now so the file format stays stable)
    public bool ShowThumbnail { get; set; } = true;
    public int ThumbnailSeconds { get; set; } = 6;

    public static string DefaultSaveFolder()
    {
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (string.IsNullOrWhiteSpace(pictures))
            pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
        return Path.Combine(pictures, AppInfo.Name);
    }

    public AppSettings Clone() => (AppSettings)MemberwiseClone();

    /// <summary>Repairs anything invalid (hand-edited JSON, old versions) by falling back to defaults / clamping.</summary>
    public void Normalize()
    {
        RegionHotkey = NormalizeHotkey(RegionHotkey, AppInfo.DefaultRegionHotkey);
        FullHotkey = NormalizeHotkey(FullHotkey, AppInfo.DefaultFullHotkey);

        if (string.Equals(RegionHotkey, FullHotkey, StringComparison.OrdinalIgnoreCase))
        {
            FullHotkey = AppInfo.DefaultFullHotkey;
            if (string.Equals(RegionHotkey, FullHotkey, StringComparison.OrdinalIgnoreCase))
                RegionHotkey = AppInfo.DefaultRegionHotkey;
        }

        JpegQuality = Math.Clamp(JpegQuality, 1, 100);
        ThumbnailSeconds = Math.Clamp(ThumbnailSeconds, 1, 60);
        if (!Enum.IsDefined(Format)) Format = ImageFileFormat.Png;
        if (string.IsNullOrWhiteSpace(SaveFolder)) SaveFolder = DefaultSaveFolder();
        if (string.IsNullOrWhiteSpace(FilenameTemplate)) FilenameTemplate = FilenameFormatter.DefaultTemplate;
    }

    private static string NormalizeHotkey(string? text, string fallback)
    {
        if (HotkeyGesture.TryParse(text, out var gesture) && gesture.TryValidate(out _))
            return gesture.ToString();
        return fallback;
    }
}
