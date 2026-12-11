using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using SkiaSharp;

namespace Chassis.Images.Tests;

// The images that the tests of Chassis.Images send: encoded by SkiaSharp, then given the metadata that a phone or an editor writes.
public static class TestImages
{
    // A latitude written in the GPS of a photo, which no PNG written again may hold.
    public const string GpsMarker = "N48.8566-GPS-SECRET";

    public const string CommentMarker = "Commentaire de l'auteur";

    // An image of width x height pixels, its left half red and its right half blue, in the format given.
    public static byte[] Encode(SKEncodedImageFormat format, int width = 40, int height = 20)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            using var red = new SKPaint { Color = SKColors.Red };
            using var blue = new SKPaint { Color = SKColors.Blue };
            canvas.DrawRect(0, 0, width / 2f, height, red);
            canvas.DrawRect(width / 2f, 0, width - width / 2f, height, blue);
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90) ?? throw new InvalidOperationException($"SkiaSharp does not encode {format}.");
        return data.ToArray();
    }

    // A JPEG with the EXIF of a photo of a phone: its orientation, and a GPS directory whose latitude reference carries GpsMarker.
    public static byte[] JpegWithExif(int orientation, int width = 40, int height = 20)
    {
        var jpeg = Encode(SKEncodedImageFormat.Jpeg, width, height);
        var marker = Encoding.ASCII.GetBytes(GpsMarker + "\0");

        // TIFF in big endian: IFD0 at offset 8 with two entries (Orientation, GPSInfo), then the GPS IFD with one entry, then its text.
        var tiff = new List<byte>();
        tiff.AddRange("MM"u8.ToArray());
        tiff.AddRange(BigEndian16(42));
        tiff.AddRange(BigEndian32(8));
        const int ifd0Length = 2 + 2 * 12 + 4;
        const int gpsOffset = 8 + ifd0Length;
        const int gpsLength = 2 + 12 + 4;
        const int textOffset = gpsOffset + gpsLength;
        tiff.AddRange(BigEndian16(2));
        tiff.AddRange(Entry(0x0112, 3, 1, (uint)orientation << 16));
        tiff.AddRange(Entry(0x8825, 4, 1, gpsOffset));
        tiff.AddRange(BigEndian32(0));
        tiff.AddRange(BigEndian16(1));
        tiff.AddRange(Entry(0x0001, 2, (uint)marker.Length, textOffset));
        tiff.AddRange(BigEndian32(0));
        tiff.AddRange(marker);

        var payload = "Exif\0\0"u8.ToArray().Concat(tiff).ToArray();
        var segment = new List<byte> { 0xFF, 0xE1 };
        segment.AddRange(BigEndian16((ushort)(payload.Length + 2)));
        segment.AddRange(payload);

        // Right after the marker SOI, where a camera writes it.
        return [.. jpeg[..2], .. segment, .. jpeg[2..]];
    }

    // A PNG with a text chunk, as an editor writes the author or a comment, before its pixels.
    public static byte[] PngWithText()
    {
        var png = Encode(SKEncodedImageFormat.Png);
        var ihdrEnd = 8 + 4 + 4 + 13 + 4;
        var text = Chunk("tEXt", Encoding.Latin1.GetBytes("Comment\0" + CommentMarker));
        return [.. png[..ihdrEnd], .. text, .. png[ihdrEnd..]];
    }

    // A valid PNG header announcing width x height pixels, with the first row of its pixels only: a small file that decoding would
    // make huge.
    public static byte[] PngHeader(int width, int height)
    {
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr, width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), height);
        ihdr[8] = 8;
        ihdr[9] = 6;
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal))
            zlib.Write(new byte[1 + 4 * width]);
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Chunk("IHDR", ihdr), .. Chunk("IDAT", compressed.ToArray()), .. Chunk("IEND", [])];
    }

    // The types of the chunks of a PNG, in their order.
    public static IReadOnlyList<string> ChunksOf(byte[] png)
    {
        var chunks = new List<string>();
        var offset = 8;
        while (offset + 8 <= png.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            chunks.Add(Encoding.ASCII.GetString(png, offset + 4, 4));
            offset += 12 + length;
        }
        return chunks;
    }

    // The color of the pixel (x, y) of a PNG.
    public static SKColor PixelOf(byte[] png, int x, int y)
    {
        using var bitmap = SKBitmap.Decode(png);
        return bitmap.GetPixel(x, y);
    }

    private static byte[] Entry(ushort tag, ushort type, uint count, uint value) =>
        [.. BigEndian16(tag), .. BigEndian16(type), .. BigEndian32(count), .. BigEndian32(value)];

    private static byte[] BigEndian16(ushort value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] BigEndian32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        var typed = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        return [.. BigEndian32((uint)data.Length), .. typed, .. BigEndian32(Crc32(typed))];
    }

    // The CRC of a PNG chunk (ISO 3309), over its type and its data.
    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return crc ^ 0xFFFFFFFFu;
    }
}
