using System.IO;
using SnipShot.Core.Imaging;
using SnipShot.Core.Output;
using SnipShot.Core.Settings;

namespace SnipShot.Services;

internal static class SaveService
{
    /// <summary>Writes the image into the configured folder using the filename template. Returns the full path.</summary>
    public static string SaveToFolder(PixelBuffer image, AppSettings settings, DateTime now)
    {
        Directory.CreateDirectory(settings.SaveFolder);

        string baseName = FilenameFormatter.Format(settings.FilenameTemplate, now);
        string path = FilenameFormatter.GetUniquePath(settings.SaveFolder, baseName, settings.Format.Extension(), File.Exists);

        File.WriteAllBytes(path, ImageEncoding.Encode(image, settings.Format, settings.JpegQuality));
        return path;
    }
}
