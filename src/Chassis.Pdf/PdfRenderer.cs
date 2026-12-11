using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace Chassis.Pdf;

// Renders a document model as a PDF.
public interface IPdfRenderer
{
    // The bytes of the PDF, A4, in the font of PdfFonts. Throws ArgumentException for a model that cannot be laid out, such as a line
    // of a table that has more or fewer texts than the table has columns, or an accent color that is no #rrggbb.
    byte[] Render(PdfDocumentModel model);
}

// IPdfRenderer with MigraDoc, which lays the model out on pages, and PDFsharp, which writes them, without any service of the system:
// it needs no font installed, nor any native library. Without state: one instance serves every document of the process.
public sealed partial class PdfRenderer : IPdfRenderer
{
    // A4, its margins of 2 cm on the sides: the width that the body shares between the columns of a table.
    private const double PageWidth = 21.0;

    private const double SideMargin = 2.0;

    private const double BodyWidth = PageWidth - 2 * SideMargin;

    // The largest logo in the header, in centimeters: it keeps its proportions inside this box.
    private const double LogoMaxWidth = 6.0;

    private const double LogoMaxHeight = 1.8;

    private static readonly Color Muted = new(0x52, 0x52, 0x5b);

    private static readonly Color Rule = new(0xd4, 0xd4, 0xd8);

    private static readonly Color White = new(0xff, 0xff, 0xff);

    public PdfRenderer() => PdfFonts.Install();

    public byte[] Render(PdfDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var accent = ColorOf(model.Header.AccentColor);

        var document = new Document();
        document.Info.Title = model.Header.Title;
        document.Info.Author = model.Header.CompanyName;
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = PdfFonts.FamilyName;
        normal.Font.Size = 10;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.PageWidth = Unit.FromCentimeter(PageWidth);
        section.PageSetup.PageHeight = Unit.FromCentimeter(29.7);
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(SideMargin);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.8);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(3.0);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(1.0);

        AddHeader(section, model.Header, accent);
        foreach (var block in model.Blocks)
            AddBlock(section, block, accent);
        AddFooter(section, model.Footer);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, false);
        return output.ToArray();
    }

    private static void AddHeader(Section section, PdfHeader header, Color accent)
    {
        var table = section.AddTable();
        table.Borders.Visible = false;
        table.AddColumn(Unit.FromCentimeter(BodyWidth * 0.55));
        table.AddColumn(Unit.FromCentimeter(BodyWidth * 0.45));
        var row = table.AddRow();

        var company = row.Cells[0];
        if (header.Logo is { Length: > 0 } logo)
        {
            var image = company.AddParagraph().AddImage("base64:" + Convert.ToBase64String(logo));
            image.LockAspectRatio = true;
            if (PngSize(logo) is { } size && (double)size.Width / size.Height > LogoMaxWidth / LogoMaxHeight)
                image.Width = Unit.FromCentimeter(LogoMaxWidth);
            else
                image.Height = Unit.FromCentimeter(LogoMaxHeight);
            company.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);
        }
        else
        {
            var name = company.AddParagraph(header.CompanyName);
            name.Format.Font.Size = 14;
            name.Format.Font.Bold = true;
            name.Format.SpaceAfter = Unit.FromPoint(4);
        }

        foreach (var line in header.CompanyLines.Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            var paragraph = company.AddParagraph();
            AddLines(paragraph, line);
            paragraph.Format.Font.Size = 8.5;
            paragraph.Format.Font.Color = Muted;
            paragraph.Format.SpaceAfter = 0;
        }

        var heading = row.Cells[1];
        heading.Format.Alignment = ParagraphAlignment.Right;
        var title = heading.AddParagraph(header.Title);
        title.Format.Font.Size = 16;
        title.Format.Font.Bold = true;
        title.Format.Font.Color = accent;
        title.Format.SpaceAfter = Unit.FromPoint(4);
        foreach (var detail in new[] { header.Number, header.Date }.Where(detail => !string.IsNullOrWhiteSpace(detail)))
            heading.AddParagraph(detail!).Format.Font.Color = Muted;

        var rule = section.AddParagraph();
        rule.Format.SpaceBefore = Unit.FromPoint(10);
        rule.Format.SpaceAfter = Unit.FromPoint(6);
        rule.Format.Borders.Bottom.Width = Unit.FromPoint(1.5);
        rule.Format.Borders.Bottom.Color = accent;
    }

    private static void AddBlock(Section section, PdfBlock block, Color accent)
    {
        if (!string.IsNullOrWhiteSpace(block.Heading))
        {
            var heading = section.AddParagraph(block.Heading);
            heading.Format.Font.Bold = true;
            heading.Format.Font.Size = 11;
            heading.Format.Font.Color = accent;
            heading.Format.SpaceBefore = Unit.FromPoint(12);
            heading.Format.SpaceAfter = Unit.FromPoint(4);
            heading.Format.KeepWithNext = true;
        }

        switch (block)
        {
            case PdfFields fields:
                AddFields(section, fields);
                break;
            case PdfParagraph paragraph:
                AddLines(section.AddParagraph(), paragraph.Text);
                break;
            case PdfTable table:
                AddTable(section, table, accent);
                break;
            default:
                throw new ArgumentException($"Chassis.Pdf does not lay out the block {block.GetType().Name}.", nameof(block));
        }
    }

    private static void AddFields(Section section, PdfFields fields)
    {
        var table = section.AddTable();
        table.Borders.Visible = false;
        table.AddColumn(Unit.FromCentimeter(4.5));
        table.AddColumn(Unit.FromCentimeter(BodyWidth - 4.5));
        foreach (var field in fields.Fields)
        {
            var row = table.AddRow();
            row.TopPadding = row.BottomPadding = Unit.FromPoint(1.5);
            var label = row.Cells[0].AddParagraph(field.Label);
            label.Format.Font.Color = Muted;
            AddLines(row.Cells[1].AddParagraph(), field.Value);
        }
    }

    private static void AddTable(Section section, PdfTable block, Color accent)
    {
        var count = block.Columns.Count;
        if (count == 0)
            throw new ArgumentException("A table has at least one column.", nameof(block));
        if (block.Columns.Any(column => !(column.Width > 0)))
            throw new ArgumentException("The width of each column of a table is a share greater than 0.", nameof(block));
        var line = block.Rows.Select((cells, index) => (cells, index)).FirstOrDefault(row => row.cells.Count != count);
        if (line.cells is not null)
            throw new ArgumentException(
                $"The line {line.index + 1} of the table has {line.cells.Count} texts for {count} columns.", nameof(block));

        var shares = block.Columns.Sum(column => column.Width);
        var table = section.AddTable();
        table.Borders.Visible = false;
        table.LeftPadding = table.RightPadding = Unit.FromPoint(4);
        foreach (var column in block.Columns)
            table.AddColumn(Unit.FromCentimeter(BodyWidth * column.Width / shares));

        var head = table.AddRow();
        head.HeadingFormat = true;
        head.Shading.Color = accent;
        head.TopPadding = head.BottomPadding = Unit.FromPoint(3);
        for (var index = 0; index < count; index++)
        {
            var label = head.Cells[index].AddParagraph(block.Columns[index].Label);
            label.Format.Font.Bold = true;
            label.Format.Font.Color = White;
            label.Format.Alignment = AlignmentOf(block.Columns[index].Alignment);
        }

        foreach (var cells in block.Rows)
        {
            var row = table.AddRow();
            row.TopPadding = row.BottomPadding = Unit.FromPoint(3);
            row.Borders.Bottom.Width = Unit.FromPoint(0.5);
            row.Borders.Bottom.Color = Rule;
            for (var index = 0; index < count; index++)
            {
                var paragraph = row.Cells[index].AddParagraph();
                AddLines(paragraph, cells[index]);
                paragraph.Format.Alignment = AlignmentOf(block.Columns[index].Alignment);
            }
        }

        if (block.Total is { } total)
        {
            var row = table.AddRow();
            row.TopPadding = row.BottomPadding = Unit.FromPoint(4);
            row.Borders.Top.Width = Unit.FromPoint(1);
            row.Borders.Top.Color = accent;
            if (count == 1)
            {
                var both = row.Cells[0].AddParagraph($"{total.Label} {total.Value}");
                both.Format.Font.Bold = true;
                both.Format.Alignment = ParagraphAlignment.Right;
            }
            else
            {
                row.Cells[0].MergeRight = count - 2;
                var label = row.Cells[0].AddParagraph(total.Label);
                label.Format.Font.Bold = true;
                label.Format.Alignment = ParagraphAlignment.Right;
                var value = row.Cells[count - 1].AddParagraph(total.Value);
                value.Format.Font.Bold = true;
                value.Format.Alignment = AlignmentOf(block.Columns[count - 1].Alignment);
            }
        }

        section.AddParagraph().Format.SpaceAfter = Unit.FromPoint(4);
    }

    private static void AddFooter(Section section, PdfFooter footer)
    {
        var primary = section.Footers.Primary;
        if (!string.IsNullOrWhiteSpace(footer.Text))
        {
            var text = primary.AddParagraph();
            AddLines(text, footer.Text);
            text.Format.Alignment = ParagraphAlignment.Center;
            text.Format.Font.Size = 7.5;
            text.Format.Font.Color = Muted;
            text.Format.SpaceAfter = Unit.FromPoint(3);
        }

        var page = primary.AddParagraph();
        page.Format.Alignment = ParagraphAlignment.Right;
        page.Format.Font.Size = 8;
        page.Format.Font.Color = Muted;
        foreach (var part in PageLabelParts().Split(footer.PageLabel).Where(part => part.Length > 0))
        {
            switch (part)
            {
                case "{page}":
                    page.AddPageField();
                    break;
                case "{pages}":
                    page.AddNumPagesField();
                    break;
                default:
                    page.AddText(part);
                    break;
            }
        }
    }

    // Each line of the text on a line of its own: MigraDoc reads a line feed as a space.
    private static void AddLines(Paragraph paragraph, string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
                paragraph.AddLineBreak();
            if (lines[index].Length > 0)
                paragraph.AddText(lines[index]);
        }
    }

    private static ParagraphAlignment AlignmentOf(PdfAlignment alignment) => alignment switch
    {
        PdfAlignment.Center => ParagraphAlignment.Center,
        PdfAlignment.Right => ParagraphAlignment.Right,
        _ => ParagraphAlignment.Left,
    };

    private static Color ColorOf(string? hex)
    {
        if (hex is null || !HexColor().IsMatch(hex))
            throw new ArgumentException($"'{hex}' is no color #rrggbb.", nameof(hex));
        var rgb = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Color((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    // The size in pixels that the header of a PNG declares, or null for another format: the logo keeps its proportions in its box.
    private static (int Width, int Height)? PngSize(byte[] image)
    {
        ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (image.Length < 24 || !image.AsSpan(0, 8).SequenceEqual(signature))
            return null;
        var width = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(image.AsSpan(20, 4));
        return width > 0 && height > 0 ? (width, height) : null;
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant)]
    private static partial Regex HexColor();

    [GeneratedRegex(@"(\{page\}|\{pages\})", RegexOptions.CultureInvariant)]
    private static partial Regex PageLabelParts();
}
