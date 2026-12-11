namespace Chassis.Images;

// Why an image is refused, for the application to say it in the language of its users.
public enum ImageRefusal
{
    // Not a PNG, a JPEG nor a WebP, as its content says: an SVG, a GIF, a document...
    Format,

    // A PNG, a JPEG or a WebP by its first bytes, which does not decode whole: truncated or corrupted.
    Unreadable,

    // Larger than ImageNormalizer.MaxPixels, which decoding would hold in memory.
    Dimensions,

    // A photo heavier than PhotoLimits.MaxBytes as received.
    TooLarge,
}

// An image that Chassis.Images does not read, with the reason.
public sealed class ImageRefusedException(ImageRefusal reason, string message) : Exception(message)
{
    public ImageRefusal Reason { get; } = reason;
}
