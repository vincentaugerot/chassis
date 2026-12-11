using Chassis.Pdf;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;
using Chassis.Images.Tests;

namespace Chassis.Pdf.Tests;

public sealed class PdfRendererTests
{
    private static readonly PdfRenderer Renderer = new();

    private static readonly PdfColumn[] Columns =
    [
        new("Désignation", 4),
        new("Quantité", 1, PdfAlignment.Right),
        new("Montant", 1.5, PdfAlignment.Right),
    ];

    [Fact]
    public void Writes_the_header_the_blocks_the_table_its_total_and_the_footer()
    {
        var pdf = Renderer.Render(Model(
            [
                new PdfFields([new("Client", "Garage Martin"), new("Ville", "Rouen")], "Client"),
                new PdfParagraph("Matériel rendu propre.\nMerci de votre confiance.", "Conditions"),
                new PdfTable(Columns, [["Mini-pelle 1,5 t", "2", "360,00 €"], ["Remorque", "1", "45,00 €"]],
                    new PdfTotal("Total TTC", "405,00 €"), "Lignes"),
            ],
            footer: "Location Lefebvre SARL, SIRET 123 456 789 00012\nRCS Rouen"));

        pdf.AsSpan(0, 5).SequenceEqual("%PDF-"u8).ShouldBeTrue();
        var pages = PdfText.Pages(pdf);
        pages.Count.ShouldBe(1);
        pages[0].ShouldContain("Location Lefebvre");
        pages[0].ShouldContain("12 rue des Lilas");
        pages[0].ShouldContain("Bon de location");
        pages[0].ShouldContain("N° BL-00042");
        pages[0].ShouldContain("9 décembre 2026");
        pages[0].ShouldContain("Client Garage Martin");
        pages[0].ShouldContain("Ville Rouen");
        pages[0].ShouldContain("Matériel rendu propre.");
        pages[0].ShouldContain("Merci de votre confiance.");
        pages[0].ShouldContain("Désignation Quantité Montant");
        pages[0].ShouldContain("Mini-pelle 1,5 t 2 360,00 €");
        pages[0].ShouldContain("Remorque 1 45,00 €");
        pages[0].ShouldContain("Total TTC 405,00 €");
        pages[0].ShouldContain("SIRET 123 456 789 00012");
        pages[0].ShouldContain("RCS Rouen");
        pages[0].ShouldContain("Page 1 sur 1");
    }

    // A table longer than a page goes on the next one, its head repeated, and every page says its number and their count.
    [Fact]
    public void Numbers_each_page_of_a_long_table_and_repeats_its_head()
    {
        var rows = Enumerable.Range(1, 80).Select(line => (IReadOnlyList<string>)[$"Ligne {line}", "1", "10,00 €"]).ToList();

        var pages = PdfText.Pages(Renderer.Render(Model([new PdfTable(Columns, rows, new PdfTotal("Total", "800,00 €"))])));

        pages.Count.ShouldBeGreaterThan(1);
        for (var page = 1; page <= pages.Count; page++)
        {
            pages[page - 1].ShouldContain($"Page {page} sur {pages.Count}");
            pages[page - 1].ShouldContain("Désignation Quantité Montant");
        }
        pages[^1].ShouldContain("Ligne 80");
        pages[^1].ShouldContain("Total 800,00 €");
    }

    [Fact]
    public void Says_the_number_of_the_page_as_the_footer_asks()
    {
        var model = Model([]) with { Footer = new PdfFooter(null, "{page}/{pages}") };

        PdfText.Pages(Renderer.Render(model))[0].Split(' ').ShouldContain("1/1");
    }

    // The logo stands for the name of the company, which is then not written.
    [Fact]
    public void Draws_the_logo_instead_of_the_name()
    {
        var model = Model([]) with
        {
            Header = Header() with { Logo = TestImages.Encode(SKEncodedImageFormat.Png, 300, 60) },
        };

        using var document = PdfDocument.Open(Renderer.Render(model));
        var page = document.GetPage(1);
        page.GetImages().Count().ShouldBe(1);
        PdfText.Of(page).ShouldNotContain("Location Lefebvre");
        PdfText.Of(page).ShouldContain("12 rue des Lilas");
    }

    // A name outside the characters of WinAnsi, such as a Polish one, is written with the glyphs of Inter, never replaced.
    [Fact]
    public void Writes_the_letters_outside_winansi()
    {
        var pdf = Renderer.Render(Model([new PdfFields([new("Client", "Łukasz Wałęsa, Dvořák")])]));

        PdfText.Pages(pdf)[0].ShouldContain("Client Łukasz Wałęsa, Dvořák");
    }

    [Fact]
    public void Refuses_a_line_that_does_not_fill_the_columns()
    {
        var refused = Should.Throw<ArgumentException>(() =>
            Renderer.Render(Model([new PdfTable(Columns, [["Mini-pelle", "1", "180,00 €"], ["Remorque", "1"]])])));

        refused.Message.ShouldContain("The line 2 of the table has 2 texts for 3 columns.");
    }

    [Theory]
    [InlineData("orange")]
    [InlineData("#c2410")]
    [InlineData("")]
    public void Refuses_an_accent_color_that_is_no_hex_color(string color)
    {
        Should.Throw<ArgumentException>(() => Renderer.Render(Model([]) with { Header = Header() with { AccentColor = color } }));
    }

    private static PdfHeader Header() =>
        new("Location Lefebvre", ["12 rue des Lilas\n76000 Rouen", "02 32 00 00 00"], null, "Bon de location", "N° BL-00042",
            "9 décembre 2026", "#c2410c");

    private static PdfDocumentModel Model(IReadOnlyList<PdfBlock> blocks, string? footer = null) =>
        new(Header(), blocks, new PdfFooter(footer));
}

// The text of each page of a PDF, its words in the order of their drawing, separated by a space.
public static class PdfText
{
    public static IReadOnlyList<string> Pages(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return [.. document.GetPages().Select(Of)];
    }

    // The words as the nearest neighbour of each letter groups them: the default grouping of PdfPig joins two words that a narrow space
    // of Inter separates.
    public static string Of(UglyToad.PdfPig.Content.Page page) =>
        string.Join(" ", page.GetWords(NearestNeighbourWordExtractor.Instance).Select(word => word.Text));
}
