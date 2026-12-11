using System.Reflection;
using PdfSharp.Fonts;

namespace Chassis.Pdf;

// The fonts of the documents: Inter, regular and bold, embedded in this assembly (SIL Open Font License 1.1, Fonts/OFL.txt). PDFsharp 6
// reads no font of the system without Windows, and the image of the API has none: every family that a document asks for is answered with
// Inter, italic simulated by slanting. Installed once for the process by PdfRenderer, before its first document.
public sealed class PdfFonts : IFontResolver
{
    public const string FamilyName = "Inter";

    private const string Regular = "Inter-Regular";

    private const string Bold = "Inter-Bold";

    private static readonly Lock InstallLock = new();

    private PdfFonts()
    {
    }

    // Sets the resolver of PDFsharp to this one, once: PDFsharp refuses a change after its first font.
    public static void Install()
    {
        lock (InstallLock)
        {
            if (GlobalFontSettings.FontResolver is PdfFonts)
                return;
            GlobalFontSettings.FontResolver = new PdfFonts();
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? Bold : Regular, mustSimulateBold: false, mustSimulateItalic: isItalic);

    public byte[] GetFont(string faceName)
    {
        var name = $"Chassis.Pdf.Fonts.{faceName}.ttf";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The font {name} is not embedded in Chassis.Pdf.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
