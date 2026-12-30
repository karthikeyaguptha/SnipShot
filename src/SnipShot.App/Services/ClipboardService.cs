using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using SnipShot.Core.Imaging;
using SnipShot.Core.Output;

namespace SnipShot.Services;

internal static class ClipboardService
{
    /// <summary>
    /// Puts the image on the clipboard as BOTH a PNG stream and a standard bitmap so Slack, Teams, Office,
    /// browsers and Paint all paste correctly. Must be called on the UI (STA) thread.
    /// </summary>
    public static void SetImage(PixelBuffer buffer)
    {
        byte[] png = ImageEncoding.Encode(buffer, ImageFileFormat.Png, 100);

        var data = new DataObject();
        data.SetData("PNG", new MemoryStream(png));
        data.SetImage(ImageEncoding.ToBitmapSource(buffer));

        // The clipboard can be briefly locked by another app (CLIPBRD_E_CANT_OPEN); retry a few times.
        const int attempts = 8;
        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(data, copy: true);   // copy:true keeps data after SnipShot exits
                return;
            }
            catch (COMException) when (attempt < attempts)
            {
                Thread.Sleep(60);
            }
        }
    }
}
