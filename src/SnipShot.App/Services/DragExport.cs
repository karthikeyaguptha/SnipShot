using System.IO;
using SnipShot.Core;
using SnipShot.Core.Imaging;
using SnipShot.Core.Output;
using SnipShot.Core.Settings;

namespace SnipShot.Services;

/// <summary>Temporary files used when a thumbnail is dragged into another app. Removed at start and exit.</summary>
internal static class DragExport
{
    private static string Folder => Path.Combine(Path.GetTempPath(), AppInfo.Name, "drag");

    public static string CreateFile(PixelBuffer image, AppSettings settings, DateTime capturedAt)
    {
        Directory.CreateDirectory(Folder);
        string name = FilenameFormatter.Format(settings.FilenameTemplate, capturedAt);
        string path = FilenameFormatter.GetUniquePath(Folder, name, settings.Format.Extension(), File.Exists);
        File.WriteAllBytes(path, ImageEncoding.Encode(image, settings.Format, settings.JpegQuality));
        return path;
    }

    public static void Cleanup()
    {
        try
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, recursive: true);
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not remove temporary drag files: " + ex.Message);
        }
    }
}
