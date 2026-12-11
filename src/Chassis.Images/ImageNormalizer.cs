using SkiaSharp;

namespace Chassis.Images;

// An image written again as a PNG: its content, its size in pixels and the format it was sent in.
public sealed record PngImage(byte[] Content, int Width, int Height, ImageFormat Source);

// An image encoded again: its content, its size in pixels and its media type, such as image/jpeg.
public sealed record EncodedImage(byte[] Content, int Width, int Height, string ContentType);

// A photo written again: the photo, its thumbnail for the lists, and the format it was sent in.
public sealed record NormalizedPhoto(EncodedImage Photo, EncodedImage Thumbnail, ImageFormat Source);

// Writes an image sent by a person again, as a PNG for a logo or as a JPEG for a photo, with SkiaSharp (MIT): only its pixels pass, never its
// metadata, such as the EXIF of a photo and its GPS position, its comments or its ICC profile, its colors converted to sRGB. The
// orientation that the EXIF of a photo of a phone gives is applied first, so that the image shows the right way up without it. Only
// the first frame of an animated image is kept. HEIC, the format of the photos of an iPhone, is not read: SkiaSharp does not decode
// it on Linux (checked with SkiaSharp 4.159), and the browser converts it before sending.
public sealed class ImageNormalizer
{
    // The largest image decoded, 16 million pixels, 64 MB in memory: beyond, a small file, such as a PNG of one color, could ask
    // gigabytes of the server.
    public const long MaxPixels = 16_000_000;

    // content: the bytes received. maxSide: the longest side of the PNG, in pixels: a larger image is reduced to it, never enlarged.
    public PngImage ToPng(ReadOnlySpan<byte> content, int maxSide)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSide, 1);
        using var oriented = Decode(content, out var format);
        using var reduced = Reduced(oriented, maxSide);
        using var image = SKImage.FromBitmap(reduced);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("SkiaSharp did not encode the image as PNG.");
        return new PngImage(png.ToArray(), reduced.Width, reduced.Height, format);
    }

    // A photo sent by a person written again as a JPEG: PhotoLimits.MaxBytes at most as received, reduced to
    // PhotoLimits.MaxSide pixels when the browser did not, with its thumbnail of PhotoLimits.ThumbnailSide pixels for the lists. A
    // transparent part, which a JPEG cannot hold, turns white.
    public NormalizedPhoto ToPhoto(ReadOnlySpan<byte> content)
    {
        if (content.Length > PhotoLimits.MaxBytes)
            throw new ImageRefusedException(ImageRefusal.TooLarge,
                $"The photo weighs {content.Length} bytes: {PhotoLimits.MaxBytes} at most.");

        using var oriented = Decode(content, out var format);
        using var photo = Reduced(oriented, PhotoLimits.MaxSide);
        using var thumbnail = Reduced(photo, PhotoLimits.ThumbnailSide);
        return new NormalizedPhoto(Jpeg(photo), Jpeg(thumbnail), format);
    }

    // The pixels of the image, the right way up, in sRGB: only the first frame of an animated image.
    private static SKBitmap Decode(ReadOnlySpan<byte> content, out ImageFormat format)
    {
        format = ImageFormats.Detect(content)
            ?? throw new ImageRefusedException(ImageRefusal.Format, "The content is not a PNG, a JPEG nor a WebP image.");

        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data) ?? throw Unreadable(format);
        // The decoder reads the content too: a file that starts as one format and decodes as another is refused.
        if (FormatOf(codec.EncodedFormat) != format)
            throw Unreadable(format);

        var size = codec.Info;
        if (size.Width < 1 || size.Height < 1 || (long)size.Width * size.Height > MaxPixels)
            throw new ImageRefusedException(ImageRefusal.Dimensions,
                $"The image is {size.Width} x {size.Height} pixels: {MaxPixels} pixels at most.");

        using var colorSpace = SKColorSpace.CreateSrgb();
        var decoded = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace);
        using var pixels = new SKBitmap(decoded);
        // Incomplete input fills the rest with nothing: a truncated file is refused, not stored half grey.
        if (codec.GetPixels(decoded, pixels.GetPixels()) != SKCodecResult.Success)
            throw Unreadable(format);

        return Oriented(pixels, codec.EncodedOrigin);
    }

    // The pixels as a JPEG of PhotoLimits.Quality, on white, without any metadata.
    private static EncodedImage Jpeg(SKBitmap source)
    {
        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Rgba8888, SKAlphaType.Opaque, source.ColorSpace);
        using var surface = SKSurface.Create(info)
            ?? throw new InvalidOperationException("SkiaSharp did not create the surface of the JPEG.");
        surface.Canvas.Clear(SKColors.White);
        using (var image = SKImage.FromBitmap(source))
            surface.Canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        using var snapshot = surface.Snapshot();
        using var jpeg = snapshot.Encode(SKEncodedImageFormat.Jpeg, PhotoLimits.Quality)
            ?? throw new InvalidOperationException("SkiaSharp did not encode the image as JPEG.");
        return new EncodedImage(jpeg.ToArray(), source.Width, source.Height, PhotoLimits.ContentType);
    }

    private static ImageRefusedException Unreadable(ImageFormat format) =>
        new(ImageRefusal.Unreadable, $"The {format} image is truncated or corrupted.");

    private static ImageFormat? FormatOf(SKEncodedImageFormat format) => format switch
    {
        SKEncodedImageFormat.Png => ImageFormat.Png,
        SKEncodedImageFormat.Jpeg => ImageFormat.Jpeg,
        SKEncodedImageFormat.Webp => ImageFormat.WebP,
        _ => null,
    };

    // The pixels the right way up: each EXIF orientation maps a pixel (x, y) of the stored image to its place in the shown one.
    private static SKBitmap Oriented(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width, h = source.Height;
        SKMatrix? matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => null,
        };
        if (matrix is not { } transform)
            return source.Copy();

        var swapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var target = new SKBitmap(swapped ? source.Info.WithSize(source.Height, source.Width) : source.Info);
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(transform);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        return target;
    }

    // The image whose longest side is maxSide at most, its proportions kept.
    private static SKBitmap Reduced(SKBitmap source, int maxSide)
    {
        var longest = Math.Max(source.Width, source.Height);
        if (longest <= maxSide)
            return source.Copy();

        var scale = (double)maxSide / longest;
        var size = source.Info.WithSize(
            Math.Max(1, (int)Math.Round(source.Width * scale)),
            Math.Max(1, (int)Math.Round(source.Height * scale)));
        // Beyond half, the cubic filter alone skips pixels: the mipmaps average them first.
        var sampling = scale < 0.5
            ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
            : new SKSamplingOptions(SKCubicResampler.Mitchell);
        return source.Resize(size, sampling)
            ?? throw new InvalidOperationException("SkiaSharp did not reduce the image.");
    }
}
