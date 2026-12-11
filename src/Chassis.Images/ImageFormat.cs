namespace Chassis.Images;

// The formats that Chassis.Images reads: the formats of photos and logos that every browser shows. Never SVG, which can carry script,
// nor GIF, BMP or ICO.
public enum ImageFormat
{
    Png,
    Jpeg,
    WebP,
}

// The format of an image as its first bytes say, never its name nor the type that its sender announces.
public static class ImageFormats
{
    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    private static ReadOnlySpan<byte> Riff => "RIFF"u8;

    private static ReadOnlySpan<byte> WebP => "WEBP"u8;

    // The format of the content, or null for any other: an SVG, a GIF, a text, a PDF...
    public static ImageFormat? Detect(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(PngSignature))
            return ImageFormat.Png;
        if (content.StartsWith(JpegSignature))
            return ImageFormat.Jpeg;
        if (content.Length >= 12 && content.StartsWith(Riff) && content[8..12].SequenceEqual(WebP))
            return ImageFormat.WebP;
        return null;
    }
}

// What a photo may be: its weight as received, its longest side once written again, that of its thumbnail, and
// the quality of their JPEG. The browser already reduces a photo to MaxSide pixels before sending it; the server imposes it when it
// did not.
public static class PhotoLimits
{
    // 15 MB as received: beyond, the photo is refused before it is decoded.
    public const int MaxBytes = 15 * 1024 * 1024;

    public const int MaxSide = 1600;

    public const int ThumbnailSide = 320;

    // The quality of the JPEG of SkiaSharp, from 0 to 100.
    public const int Quality = 85;

    public const string ContentType = "image/jpeg";
}
