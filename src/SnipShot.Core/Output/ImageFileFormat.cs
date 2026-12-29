namespace SnipShot.Core.Output;

public enum ImageFileFormat
{
    Png,
    Jpeg,
}

public static class ImageFileFormatExtensions
{
    public static string Extension(this ImageFileFormat format)
        => format == ImageFileFormat.Jpeg ? ".jpg" : ".png";
}
