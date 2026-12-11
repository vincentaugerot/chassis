using System.Text;
using Chassis.Images;
using SkiaSharp;

namespace Chassis.Images.Tests;

public sealed class ImageNormalizerTests
{
    private static readonly ImageNormalizer Normalizer = new();

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // The chunks of a PNG written again: its header, its pixels, its end, and at most how to read its colors and their bits.
    private static readonly string[] PixelChunks = ["IHDR", "PLTE", "tRNS", "sBIT", "sRGB", "gAMA", "cHRM", "iCCP", "IDAT", "IEND"];

    [Theory]
    [InlineData(SKEncodedImageFormat.Png, ImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg, ImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp, ImageFormat.WebP)]
    public void Writes_each_admitted_format_again_as_a_png_of_the_same_pixels(SKEncodedImageFormat sent, ImageFormat format)
    {
        var png = Normalizer.ToPng(TestImages.Encode(sent), maxSide: 512);

        png.Source.ShouldBe(format);
        png.Content.AsSpan().StartsWith(PngSignature).ShouldBeTrue();
        (png.Width, png.Height).ShouldBe((40, 20));
        // The left half red, the right half blue, within the losses of a JPEG or a WebP.
        var left = TestImages.PixelOf(png.Content, 5, 10);
        var right = TestImages.PixelOf(png.Content, 35, 10);
        left.Red.ShouldBeGreaterThan((byte)200);
        left.Blue.ShouldBeLessThan((byte)60);
        right.Blue.ShouldBeGreaterThan((byte)200);
        right.Red.ShouldBeLessThan((byte)60);
    }

    // An SVG can carry script: refused by its content, whatever its name or the type announced.
    [Fact]
    public void Refuses_an_svg()
    {
        var svg = Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><script>alert(1)</script></svg>""");

        var refused = Should.Throw<ImageRefusedException>(() => Normalizer.ToPng(svg, 512));

        refused.Reason.ShouldBe(ImageRefusal.Format);
        ImageFormats.Detect(svg).ShouldBeNull();
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Gif)]
    [InlineData(SKEncodedImageFormat.Bmp)]
    public void Refuses_another_format_of_image(SKEncodedImageFormat format)
    {
        // SkiaSharp encodes neither: their signature is enough, the content read never goes further.
        byte[] content = format == SKEncodedImageFormat.Gif ? [.. "GIF89a"u8, 1, 0, 1, 0, 0, 0, 0] : [.. "BM"u8, 0, 0, 0, 0, 0, 0, 0, 0];

        Should.Throw<ImageRefusedException>(() => Normalizer.ToPng(content, 512)).Reason.ShouldBe(ImageRefusal.Format);
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void Refuses_a_truncated_file(SKEncodedImageFormat format)
    {
        var whole = TestImages.Encode(format, 200, 200);

        var refused = Should.Throw<ImageRefusedException>(() => Normalizer.ToPng(whole[..(whole.Length / 2)], 512));

        refused.Reason.ShouldBe(ImageRefusal.Unreadable);
    }

    [Fact]
    public void Refuses_a_file_that_starts_as_an_image_and_holds_something_else()
    {
        byte[] content = [0xFF, 0xD8, 0xFF, .. Encoding.ASCII.GetBytes("pas une image du tout, seulement du texte")];

        Should.Throw<ImageRefusedException>(() => Normalizer.ToPng(content, 512)).Reason.ShouldBe(ImageRefusal.Unreadable);
    }

    [Fact]
    public void Refuses_an_image_too_large_to_decode_before_decoding_it()
    {
        var refused = Should.Throw<ImageRefusedException>(() => Normalizer.ToPng(TestImages.PngHeader(5000, 5000), 512));

        refused.Reason.ShouldBe(ImageRefusal.Dimensions);
    }

    // The EXIF of a photo, its GPS position included, never reaches the PNG; its orientation is applied to the pixels instead.
    [Fact]
    public void Removes_the_exif_of_a_photo_and_applies_its_orientation()
    {
        var photo = TestImages.JpegWithExif(orientation: 6);
        Encoding.ASCII.GetString(photo).ShouldContain(TestImages.GpsMarker);

        var png = Normalizer.ToPng(photo, 512);

        var text = Encoding.Latin1.GetString(png.Content);
        text.ShouldNotContain(TestImages.GpsMarker);
        text.ShouldNotContain("Exif");
        TestImages.ChunksOf(png.Content).ShouldAllBe(chunk => PixelChunks.Contains(chunk));
        // Turned a quarter clockwise: 40 x 20 becomes 20 x 40, the red left half now at the top.
        (png.Width, png.Height).ShouldBe((20, 40));
        TestImages.PixelOf(png.Content, 10, 5).Red.ShouldBeGreaterThan((byte)200);
        TestImages.PixelOf(png.Content, 10, 35).Blue.ShouldBeGreaterThan((byte)200);
    }

    [Fact]
    public void Removes_the_text_chunks_of_a_png()
    {
        var sent = TestImages.PngWithText();
        TestImages.ChunksOf(sent).ShouldContain("tEXt");

        var png = Normalizer.ToPng(sent, 512);

        TestImages.ChunksOf(png.Content).ShouldAllBe(chunk => PixelChunks.Contains(chunk));
        Encoding.Latin1.GetString(png.Content).ShouldNotContain(TestImages.CommentMarker);
    }

    [Fact]
    public void Reduces_a_larger_image_to_its_longest_side_without_enlarging_a_smaller_one()
    {
        var reduced = Normalizer.ToPng(TestImages.Encode(SKEncodedImageFormat.Png, 1000, 250), maxSide: 200);
        var kept = Normalizer.ToPng(TestImages.Encode(SKEncodedImageFormat.Png, 100, 50), maxSide: 200);

        (reduced.Width, reduced.Height).ShouldBe((200, 50));
        (kept.Width, kept.Height).ShouldBe((100, 50));
    }

    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    [Theory]
    [InlineData(SKEncodedImageFormat.Png, ImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg, ImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp, ImageFormat.WebP)]
    public void Writes_each_admitted_format_of_photo_again_as_a_jpeg_with_its_thumbnail(SKEncodedImageFormat sent, ImageFormat format)
    {
        var photo = Normalizer.ToPhoto(TestImages.Encode(sent));

        photo.Source.ShouldBe(format);
        photo.Photo.ContentType.ShouldBe("image/jpeg");
        photo.Photo.Content.AsSpan().StartsWith(JpegSignature).ShouldBeTrue();
        photo.Thumbnail.Content.AsSpan().StartsWith(JpegSignature).ShouldBeTrue();
        (photo.Photo.Width, photo.Photo.Height).ShouldBe((40, 20));
        (photo.Thumbnail.Width, photo.Thumbnail.Height).ShouldBe((40, 20));
        TestImages.PixelOf(photo.Photo.Content, 5, 10).Red.ShouldBeGreaterThan((byte)200);
        TestImages.PixelOf(photo.Photo.Content, 35, 10).Blue.ShouldBeGreaterThan((byte)200);
    }

    // A photo that the browser did not reduce: 1,600 pixels on its longest side, its thumbnail 320, their proportions kept.
    [Fact]
    public void Reduces_a_photo_to_1600_pixels_and_its_thumbnail_to_320()
    {
        var photo = Normalizer.ToPhoto(TestImages.Encode(SKEncodedImageFormat.Jpeg, 4000, 3000));

        (photo.Photo.Width, photo.Photo.Height).ShouldBe((PhotoLimits.MaxSide, 1200));
        (photo.Thumbnail.Width, photo.Thumbnail.Height).ShouldBe((PhotoLimits.ThumbnailSide, 240));
        using var stored = SKBitmap.Decode(photo.Photo.Content);
        (stored.Width, stored.Height).ShouldBe((1600, 1200));
        using var thumbnail = SKBitmap.Decode(photo.Thumbnail.Content);
        (thumbnail.Width, thumbnail.Height).ShouldBe((320, 240));
    }

    // The EXIF of a phone, its GPS position included, never reaches the JPEG written again; its orientation turns the pixels instead.
    [Fact]
    public void Removes_the_exif_of_a_photo_and_applies_its_orientation_to_the_jpeg()
    {
        var photo = Normalizer.ToPhoto(TestImages.JpegWithExif(orientation: 6));

        foreach (var image in new[] { photo.Photo, photo.Thumbnail })
        {
            var text = Encoding.Latin1.GetString(image.Content);
            text.ShouldNotContain(TestImages.GpsMarker);
            text.ShouldNotContain("Exif");
            (image.Width, image.Height).ShouldBe((20, 40));
        }
        TestImages.PixelOf(photo.Photo.Content, 10, 5).Red.ShouldBeGreaterThan((byte)200);
        TestImages.PixelOf(photo.Photo.Content, 10, 35).Blue.ShouldBeGreaterThan((byte)200);
    }

    // A JPEG holds no transparency: a transparent PNG turns white, never black.
    [Fact]
    public void Turns_the_transparent_part_of_a_photo_white()
    {
        using var bitmap = new SKBitmap(new SKImageInfo(10, 10, SKColorType.Rgba8888, SKAlphaType.Premul));
        bitmap.Erase(SKColors.Transparent);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);

        var photo = Normalizer.ToPhoto(png.ToArray());

        var pixel = TestImages.PixelOf(photo.Photo.Content, 5, 5);
        (pixel.Red, pixel.Green, pixel.Blue).ShouldBe(((byte)255, (byte)255, (byte)255));
    }

    [Fact]
    public void Refuses_a_photo_heavier_than_15_MB_before_reading_it()
    {
        var content = new byte[PhotoLimits.MaxBytes + 1];
        TestImages.Encode(SKEncodedImageFormat.Jpeg).CopyTo(content, 0);

        Should.Throw<ImageRefusedException>(() => Normalizer.ToPhoto(content)).Reason.ShouldBe(ImageRefusal.TooLarge);
    }

    // The HEIC of an iPhone, an ISO box ftyp of brand heic: SkiaSharp does not decode it on Linux, so its first
    // bytes refuse it, and the browser converts it before sending.
    [Fact]
    public void Refuses_a_heic_photo_by_its_content()
    {
        byte[] heic = [0, 0, 0, 0x18, .. "ftypheic"u8, 0, 0, 0, 0, .. "mif1heic"u8, .. new byte[64]];

        ImageFormats.Detect(heic).ShouldBeNull();
        Should.Throw<ImageRefusedException>(() => Normalizer.ToPhoto(heic)).Reason.ShouldBe(ImageRefusal.Format);
    }

    [Fact]
    public void Refuses_a_photo_too_large_to_decode()
    {
        Should.Throw<ImageRefusedException>(() => Normalizer.ToPhoto(TestImages.PngHeader(5000, 5000))).Reason.ShouldBe(ImageRefusal.Dimensions);
    }
}
