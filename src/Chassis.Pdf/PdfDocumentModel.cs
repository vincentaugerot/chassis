namespace Chassis.Pdf;

// A document as Chassis.Pdf renders it, deliberately small: a header in the colors of the company, blocks of
// fields, paragraphs and tables of lines, then a footer on every page with its text and « page x sur y ». What does not fit in it waits
// until a second document needs it. Every text is shown as given: the application formats its dates, numbers and amounts itself.
public sealed record PdfDocumentModel(PdfHeader Header, IReadOnlyList<PdfBlock> Blocks, PdfFooter Footer);

// The top of the first page. On the left, the logo of the company, a PNG or a JPEG, or its name without logo, then the lines of its
// details (address, phone, e-mail...); on the right, the title of the document, its number and its date, each one shown when given.
// AccentColor, #rrggbb, colors the title, the headings and the head of the tables.
public sealed record PdfHeader(
    string CompanyName,
    IReadOnlyList<string> CompanyLines,
    byte[]? Logo,
    string Title,
    string? Number,
    string? Date,
    string AccentColor);

// A part of the body, under the header, in the order of the model, each one under its optional heading.
public abstract record PdfBlock(string? Heading);

// Pairs of a label and a value, such as « Client : Garage Martin », one per line.
public sealed record PdfFields(IReadOnlyList<PdfField> Fields, string? Heading = null) : PdfBlock(Heading);

public sealed record PdfField(string Label, string Value);

// A text, its line breaks kept.
public sealed record PdfParagraph(string Text, string? Heading = null) : PdfBlock(Heading);

// A table of lines: its columns, each line one text per column, and an optional total under the last column. Its head repeats on
// each page that it spans.
public sealed record PdfTable(
    IReadOnlyList<PdfColumn> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    PdfTotal? Total = null,
    string? Heading = null) : PdfBlock(Heading);

// Width: the share of the width of the page that the column takes, against the others, such as 3 for a label and 1 for an amount.
public sealed record PdfColumn(string Label, double Width = 1, PdfAlignment Alignment = PdfAlignment.Left);

public enum PdfAlignment
{
    Left,
    Center,
    Right,
}

// Label: such as « Total TTC », in the columns before the last one; Value: under the last column.
public sealed record PdfTotal(string Label, string Value);

// The bottom of every page: its text, such as the legal notice of the company, on one line or several, then the number of the page,
// PageLabel with {page} and {pages} in it, « Page {page} sur {pages} » by default.
public sealed record PdfFooter(string? Text, string PageLabel = PdfFooter.DefaultPageLabel)
{
    public const string DefaultPageLabel = "Page {page} sur {pages}";
}
