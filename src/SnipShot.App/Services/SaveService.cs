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

    /// <summary>Writes to an explicit path ("Save As"). The format follows the file extension.</summary>
    public static void SaveAs(PixelBuffer image, string path, int jpegQuality)
    {
        string extension = Path.GetExtension(path);
        var format = extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            ? ImageFileFormat.Jpeg
            : ImageFileFormat.Png;
        File.WriteAllBytes(path, ImageEncoding.Encode(image, format, jpegQuality));
    }
}
