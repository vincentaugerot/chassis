# VincentAugerot.Chassis.Qr

Renders a QR code as SVG, for a page or a sheet of labels that the browser prints, and as PNG, for a document or a download. Error correction level Q, a quiet zone of 4 modules, one unit per module in the `viewBox` of the SVG. Built on QRCoder, without System.Drawing.

```csharp
using Chassis.Qr;

var renderer = new QrCodeRenderer();
string svg = renderer.RenderSvg("https://app.example.com/s/7KQ2M9XC");
byte[] png = renderer.RenderPng("https://app.example.com/s/7KQ2M9XC", pixelsPerModule: 8);
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
