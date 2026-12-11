using System.Text;
using QRCoder;

namespace Chassis.Qr;

// Renders a QR code, with QRCoder (MIT): its content, such as the address of a page, at the level of error
// correction Q, which still reads with a quarter of the code damaged, a label scratched or stained in a workshop, and with the quiet
// zone of 4 modules around it that a reader needs. Dark modules on white, whatever the theme: a printed label is read on paper.
public sealed class QrCodeRenderer
{
    // The longest content, in characters: an address of 300 characters already makes a dense code, hard to read on a label of 3 cm.
    public const int MaxContentLength = 300;

    // The side of a module of the PNG, in pixels, by default: 10, so a code of 45 modules, quiet zone included, is 450 pixels wide.
    public const int DefaultPixelsPerModule = 10;

    // The largest side of a module of the PNG, in pixels.
    public const int MaxPixelsPerModule = 40;

    // The SVG of the code, scalable: its viewBox counts one unit per module, so that a page sizes it as it wants, sharp at any size and
    // in print. It holds no script, no text and no external reference.
    public string RenderSvg(string content)
    {
        using var data = Encode(content);
        return new SvgQRCode(data).GetGraphic(
            new System.Drawing.Size(data.ModuleMatrix.Count, data.ModuleMatrix.Count), "#000000", "#ffffff", drawQuietZones: true,
            SvgQRCode.SizingMode.ViewBoxAttribute);
    }

    // The SVG as UTF-8 bytes, as an HTTP response sends it.
    public byte[] RenderSvgBytes(string content) => Encoding.UTF8.GetBytes(RenderSvg(content));

    // The PNG of the code, black and white, each module a square of pixelsPerModule pixels.
    public byte[] RenderPng(string content, int pixelsPerModule = DefaultPixelsPerModule)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixelsPerModule, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pixelsPerModule, MaxPixelsPerModule);
        using var data = Encode(content);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule, drawQuietZones: true);
    }

    private static QRCodeData Encode(string content)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);
        if (content.Length > MaxContentLength)
            throw new ArgumentException($"The content of a QR code holds {MaxContentLength} characters at most.", nameof(content));
        return QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.Q);
    }
}
