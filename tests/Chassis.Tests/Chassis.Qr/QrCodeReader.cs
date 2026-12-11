using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace Chassis.Qr.Tests;

// Reads back a QR code that Chassis.Qr renders, with ZXing.Net (Apache-2.0), as a phone reads the image: the PNG decoded by SkiaSharp,
// the SVG drawn from its rectangles and its path, one unit per module, then decoded the same way.
internal static partial class QrCodeReader
{
    // The pixels of each unit of the SVG drawn: a reader needs a few pixels per module.
    private const int Scale = 8;

    public static string ReadPng(byte[] png)
    {
        using var bitmap = SKBitmap.Decode(png) ?? throw new InvalidOperationException("The PNG does not decode.");
        var gray = new byte[bitmap.Width * bitmap.Height];
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                gray[(y * bitmap.Width) + x] = (byte)((pixel.Red + pixel.Green + pixel.Blue) / 3);
            }
        }

        return Decode(gray, bitmap.Width, bitmap.Height);
    }

    // The SVG as QRCoder writes it: a viewBox, a white rectangle under the code, and one path of the dark modules, made of rectangles
    // "Mx yhWv1h-Wz". Anything else in it fails the reading, so that a change of its shape shows here.
    public static string ReadSvg(string svg)
    {
        var root = XDocument.Parse(svg).Root ?? throw new InvalidOperationException("The SVG is empty.");
        var viewBox = ((string?)root.Attribute("viewBox") ?? throw new InvalidOperationException("The SVG has no viewBox."))
            .Split(' ').Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray();
        var (width, height) = (viewBox[2], viewBox[3]);
        var gray = new byte[width * Scale * height * Scale];
        Array.Fill(gray, (byte)255);

        var path = root.Elements().Single(element => element.Name.LocalName == "path");
        ((string?)path.Attribute("fill")).ShouldBe("#000000");
        var data = (string?)path.Attribute("d") ?? throw new InvalidOperationException("The path has no data.");
        var matches = Rectangle().Matches(data);
        string.Concat(matches.Select(match => match.Value)).ShouldBe(data);
        foreach (Match match in matches)
        {
            var x = int.Parse(match.Groups["x"].Value, CultureInfo.InvariantCulture);
            var y = int.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture);
            var w = int.Parse(match.Groups["w"].Value, CultureInfo.InvariantCulture);
            var h = int.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
            for (var row = y * Scale; row < (y + h) * Scale; row++)
                Array.Fill(gray, (byte)0, (row * width * Scale) + (x * Scale), w * Scale);
        }

        return Decode(gray, width * Scale, height * Scale);
    }

    private static string Decode(byte[] gray, int width, int height)
    {
        var source = new RGBLuminanceSource(gray, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
        var result = new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(source)),
            new Dictionary<DecodeHintType, object> { [DecodeHintType.PURE_BARCODE] = false, [DecodeHintType.TRY_HARDER] = true });
        return result?.Text ?? throw new InvalidOperationException("No QR code was read.");
    }

    [GeneratedRegex(@"M(?<x>\d+) (?<y>\d+)h(?<w>\d+)v(?<h>\d+)h-\k<w>z")]
    private static partial Regex Rectangle();
}
