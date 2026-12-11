using System.Globalization;
using System.Text;

namespace Chassis.Csv;

// Writes a CSV that Excel in French opens with a double click, each value in its column:
// - UTF-8 with its BOM, without which Excel reads the accents in Windows-1252;
// - the separator ;, as the French settings of Windows list it, and CRLF between the lines (RFC 4180);
// - a cell between double quotes when it holds ;, a double quote, a line break or spaces around it, each double quote doubled;
// - a date dd/MM/yyyy, an instant dd/MM/yyyy HH:mm in the time zone given, a number with a decimal comma and no group separator, a
//   boolean Oui or Non, so that Excel reads them as dates and numbers;
// - a text that starts with =, +, -, @, a tab or a carriage return prefixed with ', so that Excel shows it and never runs it as a
//   formula (CSV injection, OWASP). A number stays a number: only a text is neutralized;
// - a code of digits alone, given as CsvText, such as a postal code, ="01000", so that Excel keeps it as a text.
// The rows are written as they come, never all in memory, then the writer flushes; it never closes the stream.
public static class CsvWriter
{
    public const char Separator = ';';

    public const string LineBreak = "\r\n";

    // The prefix of a text that would start a formula.
    public const char FormulaGuard = '\'';

    public const string MediaType = "text/csv; charset=utf-8";

    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    // The numbers in French: a decimal comma, no group separator, which Excel would read as a text, and the minus sign of ASCII.
    private static readonly NumberFormatInfo FrenchNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "",
        NegativeSign = "-",
    };

    // Writes the header, then each row, to output, as UTF-8 with its BOM. timeZone: that of the instants, such as Europe/Paris, UTC by
    // default. Asynchronous only: a response of ASP.NET Core refuses a synchronous write.
    public static async Task WriteAsync<TRow>(Stream output, IReadOnlyList<CsvColumn<TRow>> columns, IAsyncEnumerable<TRow> rows,
        TimeZoneInfo? timeZone = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        if (columns.Count == 0)
            throw new ArgumentException("A CSV has one column at least.", nameof(columns));
        var zone = timeZone ?? TimeZoneInfo.Utc;

        await output.WriteAsync(Bom, cancellationToken);
        await using var writer = new StreamWriter(output, Utf8WithoutBom, bufferSize: 16 * 1024, leaveOpen: true);
        await writer.WriteAsync(Line(columns.Select(column => column.Header)).AsMemory(), cancellationToken);
        await foreach (var row in rows.WithCancellation(cancellationToken))
            await writer.WriteAsync(Line(columns.Select(column => column.Value(row)), zone).AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }

    // One line, its cells separated by ; and ended by CRLF.
    public static string Line(IEnumerable<object?> values, TimeZoneInfo? timeZone = null)
    {
        var zone = timeZone ?? TimeZoneInfo.Utc;
        return string.Join(Separator, values.Select(value => Cell(value, zone))) + LineBreak;
    }

    // One cell, formatted, neutralized when it is a text that would start a formula, then quoted when it needs it.
    public static string Cell(object? value, TimeZoneInfo? timeZone = null) =>
        Quoted(value switch
        {
            null => "",
            string text => Neutralized(text),
            CsvText { IsDigitsAlone: true } code => $"=\"{code.Value}\"",
            CsvText code => Neutralized(code.Value ?? ""),
            DateOnly date => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            TimeOnly time => time.ToString("HH:mm", CultureInfo.InvariantCulture),
            DateTimeOffset instant => TimeZoneInfo.ConvertTime(instant, timeZone ?? TimeZoneInfo.Utc)
                .ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
            bool flag => flag ? "Oui" : "Non",
            byte or sbyte or short or ushort or int or uint or long or ulong or decimal or double or float =>
                ((IFormattable)value).ToString(null, FrenchNumbers),
            IFormattable formattable => Neutralized(formattable.ToString(null, CultureInfo.InvariantCulture)),
            _ => Neutralized(value.ToString() ?? ""),
        });

    // A text that would start a formula, prefixed with ', which Excel shows as it is.
    public static string Neutralized(string text) =>
        text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? FormulaGuard + text : text;

    // The cell between double quotes, each double quote doubled, when it holds the separator, a double quote, a line break, or spaces
    // around it, which a reader would trim.
    private static string Quoted(string cell) =>
        cell.AsSpan().IndexOfAny(";\"\r\n") >= 0 || (cell.Length > 0 && (char.IsWhiteSpace(cell[0]) || char.IsWhiteSpace(cell[^1])))
            ? "\"" + cell.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : cell;
}
