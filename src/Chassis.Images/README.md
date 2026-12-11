# VincentAugerot.Chassis.Images

Reads an image sent by a person, PNG, JPEG or WebP only, as its content says (never its name), and writes it again without its metadata (EXIF, GPS position, comments, ICC profile), its orientation applied and its colors in sRGB: a logo as a PNG, a photo as a JPEG of 1,600 pixels at most with its thumbnail of 320, 15 MB at most as received. Anything else is refused with an `ImageRefusedException` and its reason. Built on SkiaSharp; HEIC is not decoded on Linux, so the browser converts it before sending.

```csharp
using Chassis.Images;

var normalizer = new ImageNormalizer();
var logo = normalizer.ToPng(uploadedBytes, maxSide: 512);
var photo = normalizer.ToPhoto(uploadedBytes);
// photo.Photo.Content and photo.Thumbnail.Content are JPEG bytes, ready for a file store.
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
