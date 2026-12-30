// Build-time MSBuild task: combines the PNGs in assets/icons into a multi-size Windows .ico.
// Written in C# 7.3 / netstandard2.0 (what RoslynCodeTaskFactory compiles). No NuGet packages, no System.Drawing.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

public class PngToIco : Task
{
    private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };

    [Required] public string SourceFolder { get; set; }
    [Required] public string Destination { get; set; }

    public override bool Execute()
    {
        try
        {
            if (!Directory.Exists(SourceFolder))
            {
                Log.LogError("Icon folder not found: " + SourceFolder);
                return false;
            }

            // File names don't matter: each PNG is used for its actual pixel size.
            var files = new List<string>();
            foreach (string file in Directory.GetFiles(SourceFolder))
                if (string.Equals(Path.GetExtension(file), ".png", StringComparison.OrdinalIgnoreCase))
                    files.Add(file);
            files.Sort(StringComparer.OrdinalIgnoreCase);

            var sources = new SortedDictionary<int, byte[]>();
            var names = new Dictionary<int, string>();
            var opaque = new List<string>();
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                int width, height;
                byte[] pixels;
                try { pixels = Decode(File.ReadAllBytes(file), out width, out height); }
                catch (Exception ex) { Log.LogError("Icon file " + name + ": " + ex.Message); return false; }

                if (width != height)
                {
                    Log.LogError(string.Format("Icon file {0} must be square; it is {1}x{2}.", name, width, height));
                    return false;
                }
                if (sources.ContainsKey(width))
                {
                    Log.LogError(string.Format("Two icon files are {0}x{0}: {1} and {2}. Keep only one.", width, names[width], name));
                    return false;
                }
                if (pixels[3] > 16 && pixels[(width - 1) * 4 + 3] > 16) opaque.Add(name);
                sources.Add(width, pixels);
                names.Add(width, name);
            }

            int largest = 0;
            foreach (int size in sources.Keys) largest = size;
            if (largest < 256)
            {
                Log.LogError("The icon folder needs at least one square PNG of 256x256 or larger: " + SourceFolder);
                return false;
            }
            if (opaque.Count > 0)
                Log.LogWarning("These icon files have opaque corners and will look like solid squares: " + string.Join(", ", opaque.ToArray()));

            var images = new List<byte[]>();
            foreach (int size in Sizes)
            {
                byte[] pixels;
                if (!sources.TryGetValue(size, out pixels))
                {
                    // No file of exactly this size: shrink the next larger one.
                    foreach (var pair in sources)
                        if (pair.Key > size) { pixels = Resize(pair.Value, pair.Key, size); break; }
                }
                images.Add(size >= 256 ? EncodePng(pixels, size) : EncodeDib(pixels, size));
            }

            byte[] ico = BuildIco(images);
            // Only touch the file when the content changed, so unchanged icons don't force a recompile.
            if (!File.Exists(Destination) || !SameBytes(File.ReadAllBytes(Destination), ico))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Destination)));
                File.WriteAllBytes(Destination, ico);
                Log.LogMessage(MessageImportance.High, "Generated app icon from " + SourceFolder);
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.LogError("Could not build the icon from " + SourceFolder + ": " + ex.Message);
            return false;
        }
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    // ---------------------------------------------------------------- PNG decoding
    private static int ReadInt(byte[] d, int i)
    {
        return (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
    }

    private static byte[] Decode(byte[] data, out int width, out int height)
    {
        byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (data.Length < 33) throw new InvalidDataException("Not a PNG file.");
        for (int i = 0; i < 8; i++)
            if (data[i] != signature[i]) throw new InvalidDataException("Not a PNG file (a renamed JPEG will not work).");

        width = height = 0;
        int depth = 0, colorType = 0, interlace = 0;
        byte[] palette = null, transparency = null;
        var idat = new MemoryStream();

        int pos = 8;
        while (pos + 8 <= data.Length)
        {
            int length = ReadInt(data, pos);
            string type = Encoding.ASCII.GetString(data, pos + 4, 4);
            int start = pos + 8;
            if (length < 0 || start + length > data.Length) throw new InvalidDataException("Truncated PNG.");

            if (type == "IHDR")
            {
                width = ReadInt(data, start);
                height = ReadInt(data, start + 4);
                depth = data[start + 8];
                colorType = data[start + 9];
                interlace = data[start + 12];
            }
            else if (type == "PLTE") { palette = new byte[length]; Array.Copy(data, start, palette, 0, length); }
            else if (type == "tRNS") { transparency = new byte[length]; Array.Copy(data, start, transparency, 0, length); }
            else if (type == "IDAT") idat.Write(data, start, length);
            else if (type == "IEND") break;

            pos = start + length + 4;   // skip CRC
        }

        if (interlace != 0) throw new InvalidDataException("Interlaced PNG is not supported; re-export without interlacing.");
        if (depth != 8 && depth != 16) throw new InvalidDataException("Use an 8-bit (or 16-bit) per channel PNG.");
        if (width <= 0 || height <= 0 || width > 8192 || height > 8192) throw new InvalidDataException("Unsupported image size.");

        int channels;
        switch (colorType)
        {
            case 0: channels = 1; break;
            case 2: channels = 3; break;
            case 3: channels = 1; break;
            case 4: channels = 2; break;
            case 6: channels = 4; break;
            default: throw new InvalidDataException("Unsupported PNG color type.");
        }
        if (colorType == 3 && (palette == null || depth != 8)) throw new InvalidDataException("Unsupported palette PNG.");

        int bytesPerChannel = depth / 8;
        int bpp = channels * bytesPerChannel;
        int stride = width * bpp;

        byte[] compressed = idat.ToArray();
        var raw = new MemoryStream();
        // skip the 2-byte zlib header; DeflateStream handles the rest
        using (var deflate = new DeflateStream(new MemoryStream(compressed, 2, compressed.Length - 2), CompressionMode.Decompress))
            deflate.CopyTo(raw);
        byte[] filtered = raw.ToArray();
        if (filtered.Length < (stride + 1) * height) throw new InvalidDataException("Truncated PNG data.");

        var previous = new byte[stride];
        var current = new byte[stride];
        var rgba = new byte[width * height * 4];

        for (int y = 0; y < height; y++)
        {
            int offset = y * (stride + 1);
            int filter = filtered[offset];
            Array.Copy(filtered, offset + 1, current, 0, stride);

            for (int x = 0; x < stride; x++)
            {
                int a = x >= bpp ? current[x - bpp] : 0;
                int b = previous[x];
                int c = x >= bpp ? previous[x - bpp] : 0;
                int add;
                switch (filter)
                {
                    case 0: add = 0; break;
                    case 1: add = a; break;
                    case 2: add = b; break;
                    case 3: add = (a + b) / 2; break;
                    case 4:
                        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                        add = (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
                        break;
                    default: throw new InvalidDataException("Bad PNG filter.");
                }
                current[x] = (byte)(current[x] + add);
            }

            for (int x = 0; x < width; x++)
            {
                int s = x * bpp;                  // for 16-bit the first byte of each channel is the high byte
                int t = (y * width + x) * 4;
                byte r, g, bl, al = 255;
                if (colorType == 2 || colorType == 6)
                {
                    r = current[s];
                    g = current[s + bytesPerChannel];
                    bl = current[s + 2 * bytesPerChannel];
                    if (colorType == 6) al = current[s + 3 * bytesPerChannel];
                }
                else if (colorType == 3)
                {
                    int index = current[s];
                    r = palette[index * 3]; g = palette[index * 3 + 1]; bl = palette[index * 3 + 2];
                    if (transparency != null && index < transparency.Length) al = transparency[index];
                }
                else
                {
                    r = g = bl = current[s];
                    if (colorType == 4) al = current[s + bytesPerChannel];
                }
                rgba[t] = r; rgba[t + 1] = g; rgba[t + 2] = bl; rgba[t + 3] = al;
            }

            var swap = previous; previous = current; current = swap;
        }
        return rgba;
    }

    // ---------------------------------------------------------------- area-average downscale (alpha-aware)
    private static byte[] Resize(byte[] source, int sourceSize, int size)
    {
        var result = new byte[size * size * 4];
        double scale = (double)sourceSize / size;

        for (int y = 0; y < size; y++)
        {
            double y0 = y * scale, y1 = (y + 1) * scale;
            for (int x = 0; x < size; x++)
            {
                double x0 = x * scale, x1 = (x + 1) * scale;
                double r = 0, g = 0, b = 0, a = 0, area = 0;

                for (int sy = (int)y0; sy < y1 && sy < sourceSize; sy++)
                {
                    double wy = Math.Min(y1, sy + 1) - Math.Max(y0, sy);
                    for (int sx = (int)x0; sx < x1 && sx < sourceSize; sx++)
                    {
                        double weight = wy * (Math.Min(x1, sx + 1) - Math.Max(x0, sx));
                        int i = (sy * sourceSize + sx) * 4;
                        double alpha = source[i + 3] * weight;
                        r += source[i] * alpha;
                        g += source[i + 1] * alpha;
                        b += source[i + 2] * alpha;
                        a += alpha;
                        area += weight;
                    }
                }

                int t = (y * size + x) * 4;
                if (a > 0)
                {
                    result[t] = Clamp(r / a);
                    result[t + 1] = Clamp(g / a);
                    result[t + 2] = Clamp(b / a);
                    result[t + 3] = Clamp(a / area);
                }
            }
        }
        return result;
    }

    private static byte Clamp(double value)
    {
        return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(value)));
    }

    // ---------------------------------------------------------------- encoders
    /// <summary>Classic 32-bit bitmap entry (used below 256px for maximum compatibility).</summary>
    private static byte[] EncodeDib(byte[] rgba, int size)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        writer.Write(40);                 // BITMAPINFOHEADER
        writer.Write(size);
        writer.Write(size * 2);           // colour + mask
        writer.Write((short)1);
        writer.Write((short)32);
        writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);

        for (int y = size - 1; y >= 0; y--)
            for (int x = 0; x < size; x++)
            {
                int i = (y * size + x) * 4;
                writer.Write(rgba[i + 2]); writer.Write(rgba[i + 1]); writer.Write(rgba[i]); writer.Write(rgba[i + 3]);
            }

        int maskStride = (size + 31) / 32 * 4;
        for (int y = size - 1; y >= 0; y--)
        {
            var row = new byte[maskStride];
            for (int x = 0; x < size; x++)
                if (rgba[(y * size + x) * 4 + 3] == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
            writer.Write(row);
        }
        writer.Flush();
        return stream.ToArray();
    }

    private static byte[] EncodePng(byte[] rgba, int size)
    {
        var raw = new MemoryStream();
        for (int y = 0; y < size; y++)
        {
            raw.WriteByte(0);             // filter: none
            raw.Write(rgba, y * size * 4, size * 4);
        }
        byte[] plain = raw.ToArray();

        var zlib = new MemoryStream();
        zlib.WriteByte(0x78); zlib.WriteByte(0x9C);
        using (var deflate = new DeflateStream(zlib, CompressionLevel.Optimal, true))
            deflate.Write(plain, 0, plain.Length);
        uint s1 = 1, s2 = 0;
        foreach (byte value in plain) { s1 = (s1 + value) % 65521; s2 = (s2 + s1) % 65521; }
        WriteBigEndian(zlib, (s2 << 16) | s1);

        var header = new MemoryStream();
        WriteBigEndian(header, (uint)size);
        WriteBigEndian(header, (uint)size);
        header.Write(new byte[] { 8, 6, 0, 0, 0 }, 0, 5);

        var png = new MemoryStream();
        png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
        WriteChunk(png, "IHDR", header.ToArray());
        WriteChunk(png, "IDAT", zlib.ToArray());
        WriteChunk(png, "IEND", new byte[0]);
        return png.ToArray();
    }

    private static void WriteBigEndian(Stream stream, uint value)
    {
        stream.WriteByte((byte)(value >> 24));
        stream.WriteByte((byte)(value >> 16));
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        byte[] name = Encoding.ASCII.GetBytes(type);
        WriteBigEndian(stream, (uint)data.Length);
        stream.Write(name, 0, name.Length);
        stream.Write(data, 0, data.Length);

        uint crc = 0xFFFFFFFF;
        foreach (var part in new[] { name, data })
            foreach (byte value in part)
            {
                crc ^= value;
                for (int k = 0; k < 8; k++)
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        WriteBigEndian(stream, crc ^ 0xFFFFFFFF);
    }

    private static byte[] BuildIco(List<byte[]> images)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        writer.Write((short)0);
        writer.Write((short)1);                       // type: icon
        writer.Write((short)images.Count);

        int offset = 6 + 16 * images.Count;
        for (int i = 0; i < images.Count; i++)
        {
            int size = Sizes[i];
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(images[i].Length);
            writer.Write(offset);
            offset += images[i].Length;
        }
        foreach (var image in images) writer.Write(image);
        writer.Flush();
        return stream.ToArray();
    }
}
