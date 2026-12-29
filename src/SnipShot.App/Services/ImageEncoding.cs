using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnipShot.Core.Imaging;
using SnipShot.Core.Output;

namespace SnipShot.Services;

internal static class ImageEncoding
{
    /// <summary>Wraps raw BGRA pixels as a frozen WPF bitmap. The dpi arguments only affect on-screen size, not pixel data.</summary>
    public static BitmapSource ToBitmapSource(PixelBuffer buffer, double dpiX = 96, double dpiY = 96)
    {
        var bitmap = BitmapSource.Create(buffer.Width, buffer.Height, dpiX, dpiY, PixelFormats.Bgr32, null, buffer.Pixels, buffer.Stride);
        bitmap.Freeze();
        return bitmap;
    }

    public static byte[] Encode(PixelBuffer buffer, ImageFileFormat format, int jpegQuality)
    {
        BitmapEncoder encoder = format == ImageFileFormat.Jpeg
            ? new JpegBitmapEncoder { QualityLevel = Math.Clamp(jpegQuality, 1, 100) }
            : new PngBitmapEncoder();

        encoder.Frames.Add(BitmapFrame.Create(ToBitmapSource(buffer)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }
}
