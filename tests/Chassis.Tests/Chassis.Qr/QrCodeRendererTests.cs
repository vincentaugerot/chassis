using System.Xml.Linq;
using global::Chassis.Qr;

namespace Chassis.Qr.Tests;

public sealed class QrCodeRendererTests
{
    private const string Address = "https://app.lefebvre-location.example/s/7KQ2M9XC";

    private readonly QrCodeRenderer _renderer = new();

    [Fact]
    public void Its_PNG_reads_back_as_the_content()
    {
        QrCodeReader.ReadPng(_renderer.RenderPng(Address)).ShouldBe(Address);
    }

    [Fact]
    public void Its_SVG_reads_back_as_the_content()
    {
        QrCodeReader.ReadSvg(_renderer.RenderSvg(Address)).ShouldBe(Address);
    }

    [Fact]
    public void Its_SVG_bytes_are_the_SVG_in_UTF8()
    {
        System.Text.Encoding.UTF8.GetString(_renderer.RenderSvgBytes(Address)).ShouldBe(_renderer.RenderSvg(Address));
    }

    [Fact]
    public void Its_SVG_scales_by_its_view_box_and_holds_no_script_nor_text()
    {
        var root = XDocument.Parse(_renderer.RenderSvg(Address)).Root!;

        root.Attribute("width").ShouldBeNull();
        root.Attribute("viewBox")!.Value.ShouldBe("0 0 45 45");
        root.Descendants().Select(element => element.Name.LocalName).Distinct().Order().ShouldBe(["path", "rect"]);
    }

    [Fact]
    public void Its_PNG_has_the_quiet_zone_and_the_size_of_its_modules()
    {
        using var bitmap = SkiaSharp.SKBitmap.Decode(_renderer.RenderPng(Address, pixelsPerModule: 4));

        bitmap.Width.ShouldBe(45 * 4);
        bitmap.GetPixel(0, 0).ShouldBe(SkiaSharp.SKColors.White);
        bitmap.GetPixel(4 * 4, 4 * 4).ShouldBe(SkiaSharp.SKColors.Black);
    }

    [Fact]
    public void A_short_code_reads_back_too()
    {
        QrCodeReader.ReadPng(_renderer.RenderPng("7KQ2M9XC")).ShouldBe("7KQ2M9XC");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(QrCodeRenderer.MaxPixelsPerModule + 1)]
    public void Refuses_a_module_out_of_its_sizes(int pixelsPerModule)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => _renderer.RenderPng(Address, pixelsPerModule));
    }

    [Fact]
    public void Refuses_an_empty_content_or_one_too_long()
    {
        Should.Throw<ArgumentException>(() => _renderer.RenderSvg(""));
        Should.Throw<ArgumentException>(() => _renderer.RenderPng(new string('a', QrCodeRenderer.MaxContentLength + 1)))
            .Message.ShouldStartWith("The content of a QR code holds 300 characters at most.");
    }
}
