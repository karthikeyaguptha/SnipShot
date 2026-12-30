using SnipShot.Core.Output;
using SnipShot.Core.Settings;

namespace SnipShot.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("snipshot-tests-").FullName;
    private string FilePath => Path.Combine(_dir, "settings.json");

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* ignore */ }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var settings = new SettingsStore(FilePath).Load(out var warning);
        Assert.Null(warning);
        Assert.Equal("Ctrl+Shift+X", settings.RegionHotkey);
        Assert.Equal("Ctrl+Shift+F", settings.FullHotkey);
        Assert.True(settings.AutoCopy);
        Assert.False(settings.AutoSave);
        Assert.Equal(ImageFileFormat.Png, settings.Format);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new SettingsStore(FilePath);
        var settings = new AppSettings
        {
            Format = ImageFileFormat.Jpeg,
            JpegQuality = 75,
            AutoSave = true,
            FullCaptureAllMonitors = true,
            RegionHotkey = "Ctrl+Alt+R",
            SaveFolder = Path.Combine(_dir, "pics"),
        };
        store.Save(settings);

        var loaded = store.Load(out var warning);
        Assert.Null(warning);
        Assert.Equal(ImageFileFormat.Jpeg, loaded.Format);
        Assert.Equal(75, loaded.JpegQuality);
        Assert.True(loaded.AutoSave);
        Assert.True(loaded.FullCaptureAllMonitors);
        Assert.Equal("Ctrl+Alt+R", loaded.RegionHotkey);
        Assert.Equal(Path.Combine(_dir, "pics"), loaded.SaveFolder);
        Assert.Contains("\"Jpeg\"", File.ReadAllText(FilePath));   // enums stored as readable text
    }

    [Fact]
    public void Load_CorruptFile_FallsBackAndKeepsCopy()
    {
        File.WriteAllText(FilePath, "{ this is not json");
        var settings = new SettingsStore(FilePath).Load(out var warning);

        Assert.NotNull(warning);
        Assert.Equal("Ctrl+Shift+X", settings.RegionHotkey);
        Assert.True(File.Exists(FilePath + ".corrupt"));
    }

    [Fact]
    public void Load_InvalidValues_AreRepaired()
    {
        File.WriteAllText(FilePath, "{ \"JpegQuality\": 500, \"RegionHotkey\": \"banana\", \"ThumbnailSeconds\": 0 }");
        var settings = new SettingsStore(FilePath).Load(out var warning);

        Assert.Null(warning);
        Assert.Equal(100, settings.JpegQuality);
        Assert.Equal("Ctrl+Shift+X", settings.RegionHotkey);
        Assert.Equal(1, settings.ThumbnailSeconds);
    }

    [Fact]
    public void Normalize_DuplicateHotkeys_AreSeparated()
    {
        var settings = new AppSettings { RegionHotkey = "Ctrl+Shift+X", FullHotkey = "ctrl+shift+x" };
        settings.Normalize();
        Assert.NotEqual(settings.RegionHotkey, settings.FullHotkey);
        Assert.Equal("Ctrl+Shift+F", settings.FullHotkey);
    }

    [Fact]
    public void Normalize_BlankTemplateAndFolder_GetDefaults()
    {
        var settings = new AppSettings { FilenameTemplate = " ", SaveFolder = "" };
        settings.Normalize();
        Assert.Equal(FilenameFormatter.DefaultTemplate, settings.FilenameTemplate);
        Assert.False(string.IsNullOrWhiteSpace(settings.SaveFolder));
    }
}
