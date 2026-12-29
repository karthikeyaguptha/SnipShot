using SnipShot.Core.Geometry;

namespace SnipShot.Core.Imaging;

/// <summary>Raw 32-bit BGRA pixels, top-down, tightly packed. Platform-neutral so logic is unit-testable.</summary>
public sealed class PixelBuffer
{
    public int Width { get; }
    public int Height { get; }
    public int Stride => Width * 4;
    public byte[] Pixels { get; }

    public PixelBuffer(int width, int height, byte[]? pixels = null)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        long length = (long)width * height * 4;
        if (length > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(width), "Image too large.");

        if (pixels is null)
        {
            Pixels = new byte[length];
        }
        else
        {
            if (pixels.Length != length) throw new ArgumentException("Pixel array length does not match width*height*4.", nameof(pixels));
            Pixels = pixels;
        }
        Width = width;
        Height = height;
    }

    /// <summary>GDI BitBlt leaves alpha at 0. Without this, PNGs/clipboard data can come out transparent.</summary>
    public void ForceOpaque()
    {
        for (int i = 3; i < Pixels.Length; i += 4) Pixels[i] = 255;
    }

    public (byte B, byte G, byte R, byte A) GetPixel(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) throw new ArgumentOutOfRangeException();
        int i = y * Stride + x * 4;
        return (Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]);
    }

    /// <summary>Copies the part of <paramref name="area"/> that lies inside this buffer. Throws if nothing overlaps.</summary>
    public PixelBuffer Crop(PixelRect area)
    {
        var clipped = area.Intersect(new PixelRect(0, 0, Width, Height));
        if (clipped.IsEmpty) throw new ArgumentException("Crop area is outside the image.", nameof(area));

        var result = new PixelBuffer(clipped.Width, clipped.Height);
        int rowBytes = clipped.Width * 4;
        for (int row = 0; row < clipped.Height; row++)
        {
            int src = (clipped.Y + row) * Stride + clipped.X * 4;
            int dst = row * result.Stride;
            Buffer.BlockCopy(Pixels, src, result.Pixels, dst, rowBytes);
        }
        return result;
    }
}
